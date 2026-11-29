// ============================================================
// Title:       HubObjective
// Version:     1.0
// Written by:  cthullu96
// Description: tells the player what to do next in the Hub, as
//              playtesters felt lost there. a line of text at the
//              top of the screen and a spinning yellow marker over
//              the place to go:
//              1. welcome stall (until it's been read)
//              2. Level 1 portal (until the boss shard is picked up)
//              3. after that, spend coins (no marker)
//              goes on PlayerInfo under the Canvas, builds its own
//              text and marker when the scene starts.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

public class HubObjective : MonoBehaviour
{
    [Header("Places")]   //left empty = found by name when the scene starts
    public Transform welcomeStall;
    public Transform level1Portal;

    [Header("Look")]
    public bool showText = true;
    public bool showMarker = true;
    public float markerHeight = 1.5f;   //gap above the top of the place it points at
    public Color markerColour = new Color(1f, 0.85f, 0.1f);

    private Text label;
    private Transform marker;
    private Material markerMat;
    private int step = -1;
    private Vector3 markerSpot;

    //STARTING PROCEDURES
    void Start()
    {
        if (welcomeStall == null)
            welcomeStall = FindByName("IntroWall");
        if (level1Portal == null)
            level1Portal = FindByName("Level1Portal");

        MakeLabel();
        MakeMarker();
    }

    //LISTENERS
    void Update()
    {
        PlayerProfile p = ProfileManager.Profile;

        int now = !p.WelcomeSeen ? 0 : p.ShardCount == 0 ? 1 : 2;
        if (now != step)
        {
            step = now;
            label.text = StepText(step);
            if (StepTarget(step) != null)
                markerSpot = TopOf(StepTarget(step));
        }

        //hidden while a menu is open so it doesn't sit over the window
        label.gameObject.SetActive(showText && !PlayerController.uiEnabled);

        Transform target = StepTarget(step);
        bool markerOn = showMarker && target != null && target.gameObject.activeInHierarchy;
        marker.gameObject.SetActive(markerOn);
        if (markerOn)
        {
            float bob = Mathf.Sin(Time.time * 2f) * 0.4f;
            marker.position = markerSpot + Vector3.up * (markerHeight + bob);
            marker.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            markerMat.color = markerColour;
        }
    }

    string StepText(int s)
    {
        if (s == 0)
            return "Walk up to the Welcome stall (yellow marker) to learn how to play";
        if (s == 1)
            return "Go to the Level 1 portal (yellow marker) to start the level";
        return "Shard collected! Spend your coins at the Shop, Skill Tree and Blacksmith";
    }

    Transform StepTarget(int s)
    {
        if (s == 0)
            return welcomeStall;
        if (s == 1)
            return level1Portal;
        return null;
    }

    //INTERFACE
    void MakeLabel()
    {
        //sits on the canvas just after PlayerInfo, so menus still draw over it
        Transform canvas = transform.parent != null ? transform.parent : transform;

        GameObject go = new GameObject("ObjectiveText", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        go.transform.SetSiblingIndex(transform.GetSiblingIndex() + 1);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -30f);
        rt.sizeDelta = new Vector2(760f, 70f);

        label = go.AddComponent<Text>();
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = 26;
        label.color = Color.white;
        label.raycastTarget = false;

        //same font as the name in the top left
        HubHUD hud = GetComponent<HubHUD>();
        if (hud != null && hud.nameText != null)
            label.font = hud.nameText.font;
        if (label.font == null)
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    //a yellow diamond, flat colour so it stands out in the dark cave
    void MakeMarker()
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "ObjectiveMarker";
        Destroy(go.GetComponent<Collider>());

        marker = go.transform;
        marker.localScale = Vector3.one * 0.8f;
        marker.rotation = Quaternion.Euler(45f, 0f, 45f);

        Renderer rend = go.GetComponent<Renderer>();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        markerMat = new Material(Shader.Find("Sprites/Default"));
        rend.sharedMaterial = markerMat;

        go.SetActive(false);
    }

    //top middle of everything drawn under the place
    Vector3 TopOf(Transform t)
    {
        Renderer[] rends = t.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0)
            return t.position + Vector3.up * 4f;

        Bounds b = rends[0].bounds;
        foreach (Renderer r in rends)
            b.Encapsulate(r.bounds);
        return new Vector3(b.center.x, b.max.y, b.center.z);
    }

    Transform FindByName(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        return go != null ? go.transform : null;
    }

    void OnDestroy()
    {
        if (markerMat != null)
            Destroy(markerMat);
    }
}
