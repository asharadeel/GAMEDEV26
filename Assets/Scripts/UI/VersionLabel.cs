// ============================================================
// Title:       VersionLabel
// Version:     1.0
// Written by:  Ashar
// Description: Version tracking. Small text in the bottom left
//              corner of every scene: "v1.0.1 | P for admin panel".
//              The number comes from Assets/Resources/Version.txt,
//              which goes up by one on every commit (.githooks/
//              pre-commit). Spawns by itself, nothing to place.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

public class VersionLabel : MonoBehaviour
{
    static VersionLabel instance;

    //the version from Version.txt, e.g. "1.0.1"
    public static string Version
    {
        get
        {
            TextAsset file = Resources.Load<TextAsset>("Version");
            return file != null ? file.text.Trim() : "?";
        }
    }

    //SPAWNING
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Spawn()
    {
        if (instance != null)
            return;

        GameObject go = new GameObject("VersionLabel");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VersionLabel>();
    }

    //STARTING PROCEDURES
    void Start()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;   // over the scene's UI, under the admin panel

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject label = new GameObject("Text", typeof(RectTransform));
        label.layer = LayerMask.NameToLayer("UI");
        RectTransform r = label.GetComponent<RectTransform>();
        r.SetParent(transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.zero;
        r.pivot = Vector2.zero;
        r.anchoredPosition = new Vector2(6f, 4f);
        r.sizeDelta = new Vector2(400f, 18f);

        Text t = label.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 12;
        t.color = new Color(1f, 1f, 1f, 0.6f);
        t.alignment = TextAnchor.LowerLeft;
        t.raycastTarget = false;
        t.text = "v" + Version + (AdminPanel.IsRunning ? "  |  P for admin panel" : "");

        Shadow shadow = label.AddComponent<Shadow>();   // readable on light floors too
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
    }
}
