// ============================================================
// Title:       HideWhileInside
// Version:     1.0
// Written by:  Ashar
// Description: Hides some renderers while the player is inside an
//              area, so the camera can see in. Used for the boss
//              room inside the volcano in Scene 1: the cone
//              (Volcano_Cone) is hidden while the player is within
//              Radius of Centre (flat distance) and below Max Height,
//              and comes back when they leave.
// ============================================================

using UnityEngine;

public class HideWhileInside : MonoBehaviour
{
    public Renderer[] hide;              // what to hide while inside
    public Transform centre;             // empty = this object
    public float radius = 45f;           // flat distance from Centre that counts as inside
    public float maxHeight = 10f;        // only inside when below Centre + this

    private Transform player;
    private bool inside;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
        if (centre == null)
            centre = transform;
        Set(false);
    }

    void Update()
    {
        if (player == null)
            return;
        Vector3 d = player.position - centre.position;
        bool now = new Vector2(d.x, d.z).magnitude < radius && d.y < maxHeight;
        if (now != inside)
            Set(now);
    }

    // switched off (admin panel): show everything again
    void OnDisable()
    {
        if (hide != null)
            Set(false);
    }

    void Set(bool value)
    {
        inside = value;
        foreach (Renderer r in hide)
            if (r != null)
                r.enabled = !value;
    }
}
