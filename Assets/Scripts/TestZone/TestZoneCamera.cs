// ============================================================
// Title:       TestZoneCamera
// Version:     1.0
// Written by:  Ashar
// Description: The free camera in the testZone scene (there's no
//              player there). Hold right click and move the mouse
//              to look, WASD to fly, Space / Ctrl up and down,
//              scroll to move forward and back, Shift to go faster.
//              FocusOn(target) glides over to a prefab (the
//              buttons in the prefab list call it), Overview()
//              goes back to where the camera started.
// ============================================================

using UnityEngine;
using UnityEngine.InputSystem;

public class TestZoneCamera : MonoBehaviour
{
    public static float flySpeed = 15f;       // metres a second (admin panel)
    public float lookSpeed = 0.15f;           // degrees per pixel of mouse movement
    public float glideTime = 0.6f;            // seconds to glide to a prefab

    public static TestZoneCamera Instance { get; private set; }

    private Vector3 startPos;
    private Quaternion startRot;
    private float yaw, pitch;
    private Vector3 glideFrom, glideTo;
    private Quaternion glideFromRot, glideToRot;
    private float glideT = 1f;

    void Awake()
    {
        Instance = this;
        startPos = transform.position;
        startRot = transform.rotation;
        ReadAngles();
    }

    void ReadAngles()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
    }

    void Update()
    {
        // gliding to a prefab
        if (glideT < 1f)
        {
            glideT = Mathf.Min(1f, glideT + Time.unscaledDeltaTime / glideTime);
            float k = Mathf.SmoothStep(0f, 1f, glideT);
            transform.position = Vector3.Lerp(glideFrom, glideTo, k);
            transform.rotation = Quaternion.Slerp(glideFromRot, glideToRot, k);
            if (glideT >= 1f)
                ReadAngles();
            return;
        }

        // look around while right click is held
        if (GameInput.RotateCamera.IsPressed())
        {
            Vector2 look = GameInput.Look.ReadValue<Vector2>();
            yaw += look.x * lookSpeed;
            pitch = Mathf.Clamp(pitch - look.y * lookSpeed, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        // fly
        Vector2 move = GameInput.Move.ReadValue<Vector2>();
        float up = 0f;
        if (GameInput.Jump.IsPressed())
            up += 1f;
        if (Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed)
            up -= 1f;
        float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
        float speed = flySpeed * (GameInput.Sprint.IsPressed() ? 3f : 1f);
        Vector3 dir = transform.forward * move.y + transform.right * move.x + Vector3.up * up;
        transform.position += dir * speed * Time.unscaledDeltaTime + transform.forward * scroll * speed * 0.2f;
    }

    // glide to a prefab in the zone and look at it
    public void FocusOn(Transform target)
    {
        if (target == null)
            return;

        Bounds b = BoundsOf(target);
        bool board = target is RectTransform;
        float size = Mathf.Max(b.size.x, b.size.y, b.size.z, 1f);
        Vector3 from = board ? new Vector3(0f, 0.05f, -1f) : new Vector3(0f, 0.5f, -1f);
        Vector3 pos = b.center + from.normalized * (size * (board ? 1.1f : 1.6f) + 2f);
        Glide(pos, Quaternion.LookRotation(b.center - pos));
    }

    // back to where the camera started
    public void Overview()
    {
        Glide(startPos, startRot);
    }

    void Glide(Vector3 pos, Quaternion rot)
    {
        glideFrom = transform.position;
        glideFromRot = transform.rotation;
        glideTo = pos;
        glideToRot = rot;
        glideT = 0f;
    }

    static Bounds BoundsOf(Transform t)
    {
        RectTransform rt = t as RectTransform;
        if (rt != null)
        {
            Vector3[] c = new Vector3[4];
            rt.GetWorldCorners(c);
            Bounds rb = new Bounds(c[0], Vector3.zero);
            foreach (Vector3 p in c)
                rb.Encapsulate(p);
            return rb;
        }

        Renderer[] rends = t.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0)
            return new Bounds(t.position, Vector3.one);
        Bounds b = rends[0].bounds;
        foreach (Renderer r in rends)
            b.Encapsulate(r.bounds);
        return b;
    }
}
