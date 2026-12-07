// ============================================================
// Title:       BlurBackground
// Version:     1.0
// Written by:  Ashar
// Description: Put on a RawImage that fills the screen (a menu's
//              Frame). Shows what the main camera sees, blurred,
//              so the game is still visible behind the menu. The
//              RawImage's colour tints/darkens it. Works by drawing
//              the camera small and shrinking/growing it a few
//              times, no special shader needed.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class BlurBackground : MonoBehaviour
{
    [Range(2, 8)] public int downsample = 4;   // first shrink (bigger = blurrier, cheaper)
    [Range(1, 4)] public int passes = 3;       // extra shrink steps (more = blurrier)

    private RawImage image;
    private RenderTexture source;    // the camera, small
    private RenderTexture blurred;   // what the RawImage shows

    void OnEnable()
    {
        image = GetComponent<RawImage>();
    }

    void OnDisable()
    {
        Release();
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        int w = Mathf.Max(16, Screen.width / downsample);
        int h = Mathf.Max(16, Screen.height / downsample);
        if (source == null || source.width != w || source.height != h)
        {
            Release();
            source = new RenderTexture(w, h, 16);
            blurred = new RenderTexture(w, h, 0);
            image.texture = blurred;
        }

        // draw the camera into the small texture
        RenderTexture before = cam.targetTexture;
        cam.targetTexture = source;
        cam.Render();
        cam.targetTexture = before;
        cam.ResetAspect();

        // shrink it step by step, then grow it back: the smoothing is the blur
        RenderTexture current = source;
        RenderTexture[] steps = new RenderTexture[passes];
        for (int i = 0; i < passes; i++)
        {
            w = Mathf.Max(4, w / 2);
            h = Mathf.Max(4, h / 2);
            steps[i] = RenderTexture.GetTemporary(w, h, 0);
            steps[i].filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, steps[i]);
            current = steps[i];
        }
        for (int i = passes - 2; i >= 0; i--)
        {
            Graphics.Blit(current, steps[i]);
            current = steps[i];
        }
        Graphics.Blit(current, blurred);
        foreach (RenderTexture step in steps)
            RenderTexture.ReleaseTemporary(step);
    }

    void Release()
    {
        if (image != null && image.texture == blurred)
            image.texture = null;
        if (source != null) { source.Release(); Destroy(source); source = null; }
        if (blurred != null) { blurred.Release(); Destroy(blurred); blurred = null; }
    }
}
