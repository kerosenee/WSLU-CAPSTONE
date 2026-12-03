using UnityEngine;

public class FocusObject : MonoBehaviour
{
    [Tooltip("What the camera looks at. Empty = this object's pivot.")]
    public Transform focusPoint;

    [Tooltip("exact spot the camera moves to. Empty = automatic.")]
    public Transform cameraPoint;

    [Tooltip("Used when there is no camera point")]
    public float distance = 1.2f;

    [Tooltip("Smaller = closer zoom")]
    public float focusFov = 45f;

    Collider[] ownColliders;

    public Vector3 FocusPosition => focusPoint != null ? focusPoint.position : transform.position;

    void Awake() => ownColliders = GetComponents<Collider>();

    public Vector3 CameraPosition(Vector3 viewerPosition)
    {
        if (cameraPoint != null) return cameraPoint.position;
        Vector3 direction = (viewerPosition - FocusPosition).normalized;
        return FocusPosition + direction * distance;
    }

    public void SetClickable(bool value)
    {
        foreach (Collider c in ownColliders) c.enabled = value;
    }
}