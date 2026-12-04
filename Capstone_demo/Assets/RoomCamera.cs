using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class RoomCamera : MonoBehaviour
{
    [Header("Start")]
    public Viewpoint startViewpoint;

    [Header("Look")]
    public float dragSensitivity = 0.15f;
    [Tooltip("On: you drag the room, like a 360 photo. Off: view follows the mouse.")]
    public bool grabTheWorld = true;
    public float minPitch = -40f;
    public float maxPitch = 60f;
    [Tooltip("How far you can look around while zoomed on a place")]
    public float focusLookLimit = 12f;

    [Header("View distance")]
    public float nearClip = 0.1f;
    public float farClip = 5000f;

    [Header("Zoom")]
    public float defaultFov = 60f;
    public float minFov = 35f;
    public float maxFov = 70f;
    public float zoomStep = 5f;

    [Header("Motion")]
    public float lookSmoothing = 14f;
    public float moveSmoothing = 6f;

    [Header("Inspect")]
    public float rotateSensitivity = 0.4f;

    [Header("Clicking")]
    public LayerMask clickMask = ~0;
    public float clickMaxPixels = 6f;
    public float clickDistance = 100f;
    public Texture2D hoverCursor;
    public Vector2 hoverHotspot;

    [Header("Back button")]
    public bool showBackButton = true;
    public Vector2 backButtonSize = new Vector2(140f, 50f);

    // Bottom left corner, measured from the top left of the screen
    Rect BackButtonRect => new Rect(20f, Screen.height - backButtonSize.y - 20f,
                                    backButtonSize.x, backButtonSize.y);

    void OnGUI()
    {
        if (showBackButton && CanGoBack) GUI.Box(BackButtonRect, "Back");
    }

    struct View
    {
        public Vector3 position;
        public float yaw, pitch, fov;
        public FocusObject focus;
    }

    Camera cam;
    View current;                       // where the camera is heading
    readonly Stack<View> history = new Stack<View>();
    Viewpoint standingAt;
    InspectItem held;

    Vector3 position;
    float yaw, pitch, fov;

    Vector2 pressPos;
    bool pressing, dragging, hovering;

    public bool IsFocused => current.focus != null;
    public bool IsInspecting => held != null;
    public bool CanGoBack => IsInspecting || history.Count > 0;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = false;
        cam.nearClipPlane = nearClip;
        cam.farClipPlane = farClip;

        current.position = transform.position;
        current.yaw = transform.eulerAngles.y;
        current.pitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
        current.fov = defaultFov;
    }

    void Start()
    {
        if (startViewpoint != null)
        {
            MoveTo(startViewpoint);
            current.yaw = startViewpoint.transform.eulerAngles.y;
        }

        position = current.position;
        yaw = current.yaw;
        pitch = current.pitch;
        fov = current.fov;
        Apply();
    }

    void LateUpdate()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null) HandleInput(mouse);

        float look = Damp(lookSmoothing);
        float move = Damp(moveSmoothing);
        position = Vector3.Lerp(position, current.position, move);
        yaw = Mathf.LerpAngle(yaw, current.yaw, look);
        pitch = Mathf.Lerp(pitch, current.pitch, look);
        fov = Mathf.Lerp(fov, current.fov, move);
        Apply();
    }

    static float Damp(float speed) =>
        speed <= 0f ? 1f : 1f - Mathf.Exp(-speed * Time.deltaTime);

    void Apply()
    {
        transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, 0f));
        cam.fieldOfView = fov;
    }

    void HandleInput(Mouse mouse)
    {
        Keyboard keyboard = Keyboard.current;
        if (mouse.rightButton.wasPressedThisFrame ||
            (keyboard != null && keyboard.escapeKey.wasPressedThisFrame))
        {
            Back();
            return;
        }

        Vector2 pointer = mouse.position.ReadValue();
        // Mouse positions start at the bottom of the screen, GUI positions at the top
        bool overUI = showBackButton && CanGoBack &&
                      BackButtonRect.Contains(new Vector2(pointer.x, Screen.height - pointer.y));

        if (overUI && mouse.leftButton.wasPressedThisFrame)
        {
            Back();
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame && !overUI)
        {
            pressing = true;
            dragging = false;
            pressPos = pointer;
        }

        if (pressing && Vector2.Distance(pressPos, pointer) > clickMaxPixels)
            dragging = true;

        if (pressing && dragging)
            Drag(mouse.delta.ReadValue());

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f && !overUI)
        {
            if (IsInspecting)
                held.Zoom(Mathf.Sign(scroll));
            else if (!IsFocused)
                current.fov = Mathf.Clamp(current.fov - Mathf.Sign(scroll) * zoomStep, minFov, maxFov);
        }

        UpdateHover(pointer, overUI);

        if (pressing && mouse.leftButton.wasReleasedThisFrame)
        {
            pressing = false;
            if (!dragging) Click(pointer);
        }

        if (!mouse.leftButton.isPressed) pressing = false;
    }

    void Drag(Vector2 delta)
    {
        if (IsInspecting)
        {
            held.Rotate(delta * rotateSensitivity, transform);
            return;
        }

        // Slower look when zoomed in, so it feels the same at every zoom level
        float s = dragSensitivity * (current.fov / defaultFov) * (grabTheWorld ? -1f : 1f);
        current.yaw += delta.x * s;
        current.pitch = Mathf.Clamp(current.pitch - delta.y * s, minPitch, maxPitch);

        if (IsFocused)
        {
            View home = FocusView(current.focus, history.Peek().position);
            current.yaw = home.yaw + Mathf.Clamp(Mathf.DeltaAngle(home.yaw, current.yaw), -focusLookLimit, focusLookLimit);
            current.pitch = Mathf.Clamp(current.pitch, home.pitch - focusLookLimit, home.pitch + focusLookLimit);
        }
    }

    Component FindTarget(Vector2 pointer)
    {
        Ray ray = cam.ScreenPointToRay(pointer);
        if (!Physics.Raycast(ray, out RaycastHit hit, clickDistance, clickMask)) return null;

        // The closest script up the hierarchy wins
        for (Transform t = hit.collider.transform; t != null; t = t.parent)
        {
            if (t.TryGetComponent(out InspectItem item)) return item;
            if (t.TryGetComponent(out FocusObject focus))
                return focus == current.focus ? null : focus;
            if (t.TryGetComponent(out Viewpoint spot))
                return history.Count == 0 && spot != standingAt ? spot : null;
        }
        return null;
    }

    void Click(Vector2 pointer)
    {
        if (IsInspecting) return;

        // Debug: shows in the Console what the click hit. Delete once it works.
        if (Physics.Raycast(cam.ScreenPointToRay(pointer), out RaycastHit info, clickDistance, clickMask))
            Debug.Log($"Clicked: {info.collider.name}, distance {info.distance:F1}", info.collider);
        else
            Debug.Log("Clicked: nothing with a collider within Click Distance");

        switch (FindTarget(pointer))
        {
            case InspectItem item: Inspect(item); break;
            case FocusObject focus: FocusOn(focus); break;
            case Viewpoint spot: MoveTo(spot); break;
        }
    }

    void UpdateHover(Vector2 pointer, bool overUI)
    {
        if (hoverCursor == null) return;
        bool now = !overUI && !IsInspecting && !dragging && FindTarget(pointer) != null;
        if (now == hovering) return;
        hovering = now;
        Cursor.SetCursor(now ? hoverCursor : null, now ? hoverHotspot : Vector2.zero, CursorMode.Auto);
    }

    public void MoveTo(Viewpoint spot)
    {
        if (standingAt != null) standingAt.SetAvailable(true);
        standingAt = spot;
        spot.SetAvailable(false);
        current.position = spot.EyePosition;
    }

    public void FocusOn(FocusObject obj)
    {
        history.Push(current);
        current = FocusView(obj, current.position);
        obj.SetClickable(false);   // lets clicks reach the things on or inside it
    }

    View FocusView(FocusObject obj, Vector3 from)
    {
        Vector3 lookAt = obj.FocusPosition;
        Vector3 eye = obj.CameraPosition(from);
        Vector3 angles = Quaternion.LookRotation(lookAt - eye).eulerAngles;

        return new View
        {
            position = eye,
            yaw = angles.y,
            pitch = Mathf.DeltaAngle(0f, angles.x),
            fov = obj.focusFov,
            focus = obj
        };
    }

    void Inspect(InspectItem item)
    {
        held = item;
        item.PickUp(cam);
    }

    // Goes back one step. Can also be called from a UI "Back" button.
    public void Back()
    {
        pressing = false;

        if (IsInspecting)
        {
            held.PutBack();
            held = null;
        }
        else if (history.Count > 0)
        {
            if (current.focus != null) current.focus.SetClickable(true);
            current = history.Pop();
        }
    }
}