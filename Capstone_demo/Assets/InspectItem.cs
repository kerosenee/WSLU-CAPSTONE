using UnityEngine;

[DefaultExecutionOrder(100)]  
public class InspectItem : MonoBehaviour
{
    public float holdDistance = 0.5f;
    [Range(0.2f, 1f)] public float screenFill = 0.6f;
    public float transitionTime = 0.4f;

    //public AudioClip item;
    public AudioSource itemPickup;
    public bool useViewRotation = false;
    public Vector3 viewRotation;

    Camera cam;
    Vector3 homePosition, homeScale, centerOffset;
    Quaternion homeRotation, spin;
    float blend, fitScale, zoom;
    bool isHeld, isAway;

    public void PickUp(Camera viewer)
    {
        cam = viewer;
        

        if (!isAway)
        {
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
            homeScale = transform.localScale;

            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            if (renderers.Length > 0)
            {
                bounds = renderers[0].bounds;
                foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            }

            centerOffset = Quaternion.Inverse(transform.rotation) * (bounds.center - transform.position);

            float radius = Mathf.Max(bounds.extents.magnitude, 0.001f);
            float visibleHalfHeight = holdDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            fitScale = visibleHalfHeight * screenFill / radius;

            itemPickup.Play();
            
        }

        spin = useViewRotation
            ? cam.transform.rotation * Quaternion.Euler(viewRotation)
            : transform.rotation;

        zoom = 1f;
        isHeld = isAway = true;
    }

    public void PutBack() => isHeld = false;

    public void Rotate(Vector2 delta, Transform view)
    {
        spin = Quaternion.AngleAxis(-delta.x, view.up) *
               Quaternion.AngleAxis(delta.y, view.right) * spin;
    }

    public void Zoom(float direction) => zoom = Mathf.Clamp(zoom + direction * 0.15f, 0.7f, 1.6f);

    void LateUpdate()
    {
        if (!isAway) return;

        blend = Mathf.MoveTowards(blend, isHeld ? 1f : 0f, Time.deltaTime / Mathf.Max(transitionTime, 0.01f));
        float t = Mathf.SmoothStep(0f, 1f, blend);

        Transform parent = transform.parent;
        Vector3 restPosition = parent != null ? parent.TransformPoint(homePosition) : homePosition;
        Quaternion restRotation = parent != null ? parent.rotation * homeRotation : homeRotation;

        Vector3 restCenter = restPosition + restRotation * centerOffset;
        Vector3 heldCenter = cam.transform.position + cam.transform.forward * holdDistance;

        float scale = Mathf.Lerp(1f, fitScale * zoom, t);
        Quaternion rotation = Quaternion.Slerp(restRotation, spin, t);
        Vector3 center = Vector3.Lerp(restCenter, heldCenter, t);

        transform.localScale = homeScale * scale;
        transform.SetPositionAndRotation(center - rotation * centerOffset * scale, rotation);

        if (!isHeld && blend <= 0f)
        {
            transform.localPosition = homePosition;
            transform.localRotation = homeRotation;
            transform.localScale = homeScale;
            isAway = false;
        }
    }
}