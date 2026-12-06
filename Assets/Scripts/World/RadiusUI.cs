// ============================================================
// Title:       RadiusUI
// Version:     3.2
// Written by:  cthullu96 (as MenuZone)
// Updated by:  Ashar (v2.0: renamed to RadiusUI, made reusable as the
//              Models/ShowUIonApproach prefab, ring always flat and sized.
//              v2.1: flat marker disc showing where to go.
//              v3.0: glowing rune circle, hover shows a name, click opens it.
//              v3.1: glow and spin played by an Animator (Animations/Selector).
//              v3.2: name always shown above it and glows on hover, the
//              top-right HoverInfo panel describes it, no hover pop-up)
//              Ali (v2.2: the player can walk off while the UI is open)
// Description: Shows a UI when the player walks close and hides it
//              when they walk away. A glowing circle on the floor shows
//              the radius and gets brighter when the player is near or
//              the mouse is over it (the Animator's Idle/Active states).
//              Its name floats above the thing and glows while hovered
//              (Hovered), and the top-right HoverInfo panel shows the
//              name and Description. Clicking it (anywhere on screen)
//              opens the UI too.
//              WASD still works while the UI is open (OverlayUI
//              walkAway), so walking off closes it.
//              Easiest use: drop the Models/ShowUIonApproach prefab
//              next to a sign and drag the UI's Frame into "UI".
// ============================================================

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class RadiusUI : MonoBehaviour
{
    [Tooltip("The UI to show, normally a menu's Frame (see UI POLICY)")]
    [FormerlySerializedAs("menu")]
    public GameObject ui;

    public float radius = 3f;           // how close the player has to be to open it
    public float showRingWithin = 8f;   // the circle is brightest when the player is this close
    public GameObject radiusRing;       // glowing circle on the floor (1 unit wide, lying flat; its child mesh is animated)
    public GameObject marker;           // optional flat disc in the middle (half the circle's width)

    [Header("Hover and click")]
    [Tooltip("The name shown above it (in capitals) and in the top-right panel. Empty = no floating name, the panel uses the parent's name")]
    public string hoverText = "";
    [Tooltip("Short line shown under the name in the top-right panel while hovered")]
    [TextArea] public string description = "";
    public bool clickable = true;       // clicking it opens the UI from anywhere on screen
    [Tooltip("The floating name (NameLabel/Text). Move NameLabel to put the name above the stall")]
    public Text nameLabel;

    [Tooltip("Animator with the Selector controller: its Active bool brightens the circle and spins it faster")]
    public Animator animator;

    public static float hoverHeight = 4f;   // how tall the hover area is above the circle

    private Transform player;
    private bool wasInside;
    private bool openedByClick;
    private Vector3 clickSpot;

    private static readonly int ActiveParam = Animator.StringToHash("Active");
    private static readonly int HoveredParam = Animator.StringToHash("Hovered");

    // the circle under the mouse this frame (worked out once per frame for all of them)
    private static RadiusUI hovered;
    private static int hoveredFrame = -1;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;

        SetUpRing();
        SetUpMarker();
        if (animator == null)
            animator = GetComponent<Animator>();

        // floating name: only when Hover Text is set (otherwise it would show object names)
        if (nameLabel != null)
        {
            nameLabel.text = hoverText.ToUpper();
            GameObject labelRoot = nameLabel.canvas != null ? nameLabel.canvas.gameObject : nameLabel.gameObject;
            labelRoot.SetActive(!string.IsNullOrEmpty(hoverText));
        }

        if (ui != null)
        {
            // walk away menu: WASD still works while it's open, so the player can walk off and close it
            foreach (OverlayUI overlay in ui.GetComponentsInChildren<OverlayUI>(true))
                overlay.walkAway = true;
            ui.SetActive(false);
        }
    }

    void Update()
    {
        if (player == null)
            return;

        // Distance on the floor only, height doesn't matter
        float distance = FlatDistance(player.position);
        bool isHovered = clickable && Hovered() == this;
        bool inside = distance <= radius;

        // Just walked in: open
        if (inside && !wasInside && ui != null)
            ui.SetActive(true);

        // Just walked out: close
        if (!inside && wasInside && ui != null)
            ui.SetActive(false);

        // Clicked from a distance: open, and close again once the player walks off
        if (isHovered && ui != null && !ui.activeSelf && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            ui.SetActive(true);
            openedByClick = true;
            clickSpot = player.position;
        }
        if (openedByClick)
        {
            if (ui == null || !ui.activeSelf || inside)
                openedByClick = false;
            else if ((player.position - clickSpot).sqrMagnitude > 1.5f * 1.5f)
            {
                ui.SetActive(false);
                openedByClick = false;
            }
        }

        wasInside = inside;

        // top-right panel: while hovered (and a bit after), gone once the player is here
        bool uiOpen = ui != null && ui.activeSelf;
        if (isHovered && !inside && !uiOpen)
            HoverInfo.Show(this, HoverName(), description);
        else if (inside || uiOpen)
            HoverInfo.Hide(this);

        if (animator != null)
        {
            animator.SetBool(ActiveParam, isHovered || distance <= showRingWithin);
            animator.SetBool(HoveredParam, isHovered);
        }
    }

    float FlatDistance(Vector3 point)
    {
        Vector3 a = point;
        Vector3 b = transform.position;
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    public string HoverName()
    {
        if (!string.IsNullOrEmpty(hoverText))
            return hoverText;
        return transform.parent != null ? transform.parent.name : name;
    }

    // The clickable circle under the mouse, nearest the camera. The mouse is over a circle when the
    // ray from the camera passes over its floor area anywhere between the floor and hoverHeight
    static RadiusUI Hovered()
    {
        if (hoveredFrame == Time.frameCount)
            return hovered;
        hoveredFrame = Time.frameCount;
        hovered = null;

        Camera cam = Camera.main;
        if (cam == null || Mouse.current == null || PlayerController.uiEnabled)
            return null;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return null;   // over a menu or button

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        float best = float.MaxValue;
        foreach (RadiusUI zone in FindObjectsOfType<RadiusUI>())
        {
            if (!zone.clickable)
                continue;
            float baseY = zone.transform.position.y;
            for (int i = 0; i <= 4; i++)
            {
                float y = baseY + hoverHeight * i / 4f;
                if (Mathf.Abs(ray.direction.y) < 0.0001f)
                    break;
                float t = (y - ray.origin.y) / ray.direction.y;
                if (t <= 0f)
                    continue;
                Vector3 hit = ray.origin + ray.direction * t;
                if (zone.FlatDistance(hit) <= zone.radius && t < best)
                {
                    best = t;
                    hovered = zone;
                }
            }
        }
        return hovered;
    }

    // Lay the circle flat on the floor and make it exactly the radius wide,
    // whatever the parent's rotation or scale is
    void SetUpRing()
    {
        if (radiusRing == null)
            return;

        Transform ring = radiusRing.transform;
        ring.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);   // flat, turned with its stall
        ring.position = transform.position + Vector3.up * 0.02f;

        Vector3 parentScale = ring.parent != null ? ring.parent.lossyScale : Vector3.one;
        float size = radius * 2f;
        ring.localScale = new Vector3(size / Mathf.Max(parentScale.x, 0.0001f),
                                      1f / Mathf.Max(parentScale.y, 0.0001f),
                                      size / Mathf.Max(parentScale.z, 0.0001f));
    }

    // Flat disc on the floor in the middle of the zone, half the circle's width.
    // No collider, so it never blocks the player.
    void SetUpMarker()
    {
        if (marker == null)
            return;

        const float thickness = 0.03f;   // Unity's cylinder is 2 units tall, so scale y = thickness / 2
        Transform m = marker.transform;
        m.rotation = Quaternion.identity;
        Vector3 parentScale = m.parent != null ? m.parent.lossyScale : Vector3.one;
        m.localScale = new Vector3(radius / Mathf.Max(parentScale.x, 0.0001f),
                                   (thickness / 2f) / Mathf.Max(parentScale.y, 0.0001f),
                                   radius / Mathf.Max(parentScale.z, 0.0001f));
        m.position = transform.position + Vector3.up * (thickness / 2f);   // sits on the floor, just under the circle
    }

    // Shows the radius in the Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
