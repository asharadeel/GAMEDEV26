// ============================================================
// Title:       ScreenMessage
// Version:     1.0
// Written by:  cthullu96
// Description: makes text and full screen fades on the scene's
//              Canvas from code, so level 3 doesn't need any
//              extra UI set up in the scene. uses the same font
//              as the rest of the UI.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

public static class ScreenMessage
{
    //text anchored somewhere on the screen, e.g. (0.5, 1) = top middle
    public static Text MakeText(string name, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
    {
        Canvas canvas = FindCanvas();
        if (canvas == null)
            return null;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;

        Text text = go.AddComponent<Text>();
        text.font = GameFont(canvas);
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = Color.white;
        text.raycastTarget = false;

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    //an image covering the whole screen, drawn over everything else
    public static Image MakeFade(string name, Color colour)
    {
        Canvas canvas = FindCanvas();
        if (canvas == null)
            return null;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image image = go.AddComponent<Image>();
        image.color = colour;
        image.raycastTarget = true;   //stops clicks on the hud while the screen is covered
        return image;
    }

    //the screen space canvas the hud lives on
    public static Canvas FindCanvas()
    {
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace)
                return c;
        return null;
    }

    //borrow the font the hud already uses, fall back to unity's built in one
    static Font GameFont(Canvas canvas)
    {
        Text existing = canvas.GetComponentInChildren<Text>(true);
        if (existing != null && existing.font != null)
            return existing.font;
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
