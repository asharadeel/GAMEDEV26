// ============================================================
// Title:       DialogueBox
// Version:     1.0
// Written by:  cthullu96
// Description: a speech box along the bottom of the screen for
//              cutscenes: the speaker's name on top and their line
//              typed out letter by letter. made in code on the
//              scene's Canvas the first time it's used.
//              yield return DialogueBox.Say("Name", "line") from a
//              coroutine waits until the line is typed and has been
//              read. Say(..., cutOffAt) stops typing part way, for
//              someone being interrupted.
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public static class DialogueBox
{
    public static float lettersPerSecond = 40f;

    private static GameObject panel;
    private static Text nameText;
    private static Text bodyText;

    //types the line, then waits holdTime (scaled by how long the line is)
    public static IEnumerator Say(string speaker, string line, float holdTime = 1.2f, int cutOffAt = -1, Color? nameColour = null)
    {
        if (!Make())
            yield break;

        panel.SetActive(true);
        nameText.text = speaker;
        nameText.color = nameColour ?? new Color(1f, 0.82f, 0.4f);
        bodyText.text = "";

        int end = cutOffAt >= 0 ? Mathf.Min(cutOffAt, line.Length) : line.Length;
        float shown = 0f;
        while (shown < end)
        {
            shown += lettersPerSecond * Time.unscaledDeltaTime;
            bodyText.text = line.Substring(0, Mathf.Min(end, (int)shown));
            yield return null;
        }
        bodyText.text = line.Substring(0, end) + (cutOffAt >= 0 ? "-" : "");

        if (cutOffAt < 0)
            yield return new WaitForSecondsRealtime(holdTime + line.Length * 0.02f);
    }

    public static void Hide()
    {
        if (panel != null)
            panel.SetActive(false);
    }

    static bool Make()
    {
        if (panel != null)
            return true;

        Canvas canvas = ScreenMessage.FindCanvas();
        if (canvas == null)
            return false;

        panel = new GameObject("DialogueBox", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        panel.transform.SetAsLastSibling();
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 150f);
        rt.sizeDelta = new Vector2(1100f, 170f);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.05f, 0.03f, 0.88f);
        bg.raycastTarget = false;
        Outline edge = panel.AddComponent<Outline>();
        edge.effectColor = new Color(0.85f, 0.65f, 0.25f, 0.9f);
        edge.effectDistance = new Vector2(3f, -3f);

        nameText = MakeText("Name", new Vector2(30f, -14f), 30, TextAnchor.UpperLeft);
        bodyText = MakeText("Line", new Vector2(30f, -58f), 28, TextAnchor.UpperLeft);
        bodyText.color = Color.white;
        return true;
    }

    static Text MakeText(string name, Vector2 offset, int size, TextAnchor anchor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = new Vector2(-60f, 100f);
        Text t = go.AddComponent<Text>();
        Text any = panel.GetComponentInParent<Canvas>().GetComponentInChildren<Text>(true);
        t.font = any != null && any != t && any.font != null ? any.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
