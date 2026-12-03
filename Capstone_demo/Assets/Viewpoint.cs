using UnityEngine;

// A spot on the floor the player can click to walk to
public class Viewpoint : MonoBehaviour
{
    public float eyeHeight = 1.6f;

    public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

    // Hides the marker you're standing on
    public void SetAvailable(bool value)
    {
        foreach (Collider c in GetComponents<Collider>()) c.enabled = value;
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = value;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(EyePosition, 0.1f);
        Gizmos.DrawLine(transform.position, EyePosition);
        Gizmos.DrawRay(EyePosition, transform.forward * 0.5f);
    }
}