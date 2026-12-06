// ============================================================
// Title:       AreaMessage
// Version:     1.0
// Written by:  cthullu96
// Description: shows a banner message the first time the player
//              walks into a box around this object, e.g. "three
//              paths split ahead" at the corridor crossing.
// ============================================================

using UnityEngine;

public class AreaMessage : MonoBehaviour
{
    [TextArea] public string message = "Something happens";
    public Vector3 size = new Vector3(6f, 4f, 6f);
    public bool onlyOnce = true;

    private Transform player;
    private bool inside;
    private bool shown;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
    }

    void Update()
    {
        if (player == null || (shown && onlyOnce))
            return;

        Vector3 local = transform.InverseTransformPoint(player.position);
        bool now = Mathf.Abs(local.x) <= size.x / 2f && Mathf.Abs(local.z) <= size.z / 2f && Mathf.Abs(local.y) <= size.y;
        if (now && !inside)
        {
            Level3Manager.Banner(message);
            shown = true;
        }
        inside = now;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
