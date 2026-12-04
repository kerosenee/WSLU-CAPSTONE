using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// On model import, bakes smoothed normals into UV3 for the HalftoneToonOutline shader so
/// hard-edged meshes get a closed, uniform outline (no gaps at sharp corners).
/// The smoothed normal is stored in tangent space so it also follows skinned/animated meshes.
/// Meshes that already use UV3 are left untouched.
/// </summary>
public class OutlineNormalsPostprocessor : AssetPostprocessor
{
    const int Channel = 3; // UV3 in Shader Graph

    // Bump this to force all models to reimport after changing the script.
    public override uint GetVersion() => 1;

    void OnPostprocessModel(GameObject root)
    {
        var meshes = new HashSet<Mesh>();
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh) meshes.Add(mf.sharedMesh);
        foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.sharedMesh) meshes.Add(smr.sharedMesh);

        foreach (var mesh in meshes)
            Bake(mesh);
    }

    static void Bake(Mesh mesh)
    {
        var existing = new List<Vector4>();
        mesh.GetUVs(Channel, existing);
        if (existing.Count > 0) return;

        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var tangents = new List<Vector4>();
        mesh.GetVertices(verts);
        mesh.GetNormals(normals);
        if (verts.Count == 0 || normals.Count != verts.Count) return;

        mesh.GetTangents(tangents);
        if (tangents.Count != verts.Count)
        {
            if (mesh.uv == null || mesh.uv.Length == 0) return; // can't build tangents without UVs
            mesh.RecalculateTangents();
            mesh.GetTangents(tangents);
        }

        // Accumulate angle-weighted face normals per unique position.
        var sums = new Dictionary<Vector3, Vector3>();
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
            var tris = mesh.GetTriangles(s);
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                Add(sums, a, n * Vector3.Angle(b - a, c - a));
                Add(sums, b, n * Vector3.Angle(c - b, a - b));
                Add(sums, c, n * Vector3.Angle(a - c, b - c));
            }
        }

        // Encode each smoothed normal in the vertex's own tangent space.
        var baked = new List<Vector3>(verts.Count);
        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 smooth = sums.TryGetValue(verts[i], out var sum) && sum != Vector3.zero
                ? sum.normalized : normals[i];
            Vector3 n = normals[i].normalized;
            Vector3 t = ((Vector3)tangents[i]).normalized;
            Vector3 bt = Vector3.Cross(n, t) * (tangents[i].w < 0 ? -1f : 1f);
            baked.Add(new Vector3(Vector3.Dot(smooth, t), Vector3.Dot(smooth, bt), Vector3.Dot(smooth, n)));
        }
        mesh.SetUVs(Channel, baked);
    }

    static void Add(Dictionary<Vector3, Vector3> sums, Vector3 key, Vector3 value)
    {
        sums.TryGetValue(key, out var current);
        sums[key] = current + value;
    }
}
