// ============================================================
// Title:       CutawayWall
// Version:     1.0
// Written by:  cthullu96
// Description: goes on a piece of wall that faces one way (outward
//              = the side away from the room or corridor). when
//              that side faces the camera the wall is hidden (it
//              still casts shadows and still blocks), so the camera
//              looks into the room like a doll's house. works for
//              long corridors too, unlike WallHider which only
//              works for one room round a middle point. turning
//              the camera swaps which walls are hidden.
// ============================================================

using UnityEngine;
using UnityEngine.Rendering;

public class CutawayWall : MonoBehaviour
{
    public Vector3 outward = Vector3.back;  //world direction, away from the inside
    public float hideAngle = 70f;

    private Renderer[] renderers;
    private Camera cam;
    private bool hidden;
    private bool first = true;

    void Start()
    {
        renderers = GetComponentsInChildren<Renderer>();
        cam = Camera.main;
    }

    void LateUpdate()
    {
        if (cam == null)
            return;

        Vector3 toCamera = -cam.transform.forward;
        toCamera.y = 0f;
        Vector3 o = outward;
        o.y = 0f;
        bool hide = Vector3.Angle(o, toCamera) < hideAngle;
        if (hide == hidden && !first)
            return;

        first = false;
        hidden = hide;
        foreach (Renderer r in renderers)
            if (r != null)
                r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
    }
}
