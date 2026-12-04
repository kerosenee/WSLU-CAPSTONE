using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Halftone > Add Outlines To Open Scene
/// Appends the outline material to every renderer in the open scene(s) that uses the
/// HalftoneToon shader and doesn't already have an outline. Undoable (Ctrl/Cmd+Z).
/// </summary>
public static class HalftoneOutlineTool
{
    const string ToonShader = "Shader Graphs/HalftoneToon";
    const string OutlineShader = "Shader Graphs/HalftoneToonOutline";
    const string OutlineMatPath = "Assets/Materials/Halftone_Outline_Mat.mat";

    [MenuItem("Tools/Halftone/Add Outlines To Open Scene")]
    static void AddOutlines()
    {
        var outline = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
        if (outline == null)
        {
            Debug.LogError($"Outline material not found at {OutlineMatPath}");
            return;
        }

        int added = 0, skipped = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
            var mats = r.sharedMaterials;
            if (mats.Any(m => m && m.shader && m.shader.name == OutlineShader)) { skipped++; continue; }
            if (!mats.Any(m => m && m.shader && m.shader.name == ToonShader)) continue;

            var mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh
                     : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
            if (mesh && mesh.subMeshCount > 1)
                Debug.LogWarning($"'{r.name}' has {mesh.subMeshCount} submeshes; the outline only covers the last one.", r);

            Undo.RecordObject(r, "Add Halftone Outlines");
            r.sharedMaterials = mats.Append(outline).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            added++;
        }

        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"Halftone outlines: added to {added} renderer(s), {skipped} already had one. Save the scene to keep it.");
    }

    [MenuItem("Tools/Halftone/Remove Outlines From Open Scene")]
    static void RemoveOutlines()
    {
        int removed = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mats = r.sharedMaterials;
            var kept = mats.Where(m => !(m && m.shader && m.shader.name == OutlineShader)).ToArray();
            if (kept.Length == mats.Length) continue;
            Undo.RecordObject(r, "Remove Halftone Outlines");
            r.sharedMaterials = kept;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            removed++;
        }
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"Halftone outlines: removed from {removed} renderer(s).");
    }
}
