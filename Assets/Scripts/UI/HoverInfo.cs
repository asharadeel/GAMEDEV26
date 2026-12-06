// ============================================================
// Title:       HoverInfo
// Version:     1.0
// Written by:  Ashar
// Description: The little panel in the top right that says what the
//              mouse is over (a stall, portal or door) with a short
//              description. RadiusUI calls Show while its circle is
//              hovered; the panel stays for Linger seconds after the
//              mouse leaves, and goes straight away when the player
//              walks up (the real UI opens) or a menu is open.
//              Goes on the HoverInfo container in the Canvas, Frame =
//              the Assets/UI/HoverInfoPanel copy under it (it slides in
//              with its own Animator).
// ============================================================

using UnityEngine;
using UnityEngine.UI;

public class HoverInfo : MonoBehaviour
{
    public GameObject frame;            // the HoverInfoPanel copy
    public Text title;                  // empty = the Text called Title in the Frame
    public Text description;            // empty = the Text called Description in the Frame

    public static float linger = 1.5f;  // seconds it stays after the mouse leaves (admin panel)

    private static HoverInfo instance;
    private Object owner;
    private float lastShown = -99f;

    void Awake()
    {
        instance = this;
        if (frame == null)
            return;
        if (title == null)
            title = FindText("Title");
        if (description == null)
            description = FindText("Description");
        frame.SetActive(false);
    }

    Text FindText(string childName)
    {
        foreach (Text text in frame.GetComponentsInChildren<Text>(true))
            if (text.name == childName)
                return text;
        return null;
    }

    // keep showing this while it's hovered (call it every frame)
    public static void Show(Object who, string name, string text)
    {
        if (instance == null || instance.frame == null)
            return;
        instance.lastShown = Time.time;
        if (instance.owner == who && instance.frame.activeSelf)
            return;
        instance.owner = who;
        if (instance.title != null)
            instance.title.text = name;
        if (instance.description != null)
        {
            instance.description.text = text;
            instance.description.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }
        instance.frame.SetActive(false);   // re-enable so the slide-in plays for the new thing
        instance.frame.SetActive(true);
    }

    // hide it now, but only if it's showing this one
    public static void Hide(Object who)
    {
        if (instance == null || instance.owner != who || instance.frame == null)
            return;
        instance.frame.SetActive(false);
        instance.owner = null;
    }

    void Update()
    {
        if (frame == null || !frame.activeSelf)
            return;
        if (Time.time - lastShown > linger || PlayerController.uiEnabled)
        {
            frame.SetActive(false);
            owner = null;
        }
    }
}
