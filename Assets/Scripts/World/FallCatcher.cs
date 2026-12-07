// ============================================================
// Title:       FallCatcher
// Version:     1.0
// Written by:  Ashar
// Description: Catches the player when they fall off the sky
//              islands (or a tightrope). Remembers the last spot the
//              player stood on solid ground (not a rope), and when
//              they drop below Kill Below it puts them back there
//              and takes Fall Damage off their health.
//              One per scene, on the SkyIslands object in Scene 1.
// ============================================================

using UnityEngine;

public class FallCatcher : MonoBehaviour
{
    [Tooltip("World height. Falling below this sends the player back")]
    public float killBelow = -45f;

    public static float fallDamage = 15f;        // admin panel
    public static bool catchFalls = true;         // admin panel (off = fall forever)

    private Transform player;
    private Rigidbody body;
    private PlayerStats stats;
    private Vector3 safeSpot;
    private bool hasSafeSpot;
    private float nextCheck;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p == null)
            return;
        player = p.transform;
        body = p.GetComponent<Rigidbody>();
        stats = p.GetComponent<PlayerStats>();
        safeSpot = player.position;
        hasSafeSpot = true;
    }

    void Update()
    {
        if (player == null)
            return;

        // remember where the player last stood on solid ground (ropes don't count)
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + 0.25f;
            RaycastHit hit;
            if (Physics.Raycast(player.position + Vector3.up * 0.2f, Vector3.down, out hit, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.name.StartsWith("Rope"))
            {
                safeSpot = player.position + Vector3.up * 0.5f;
                hasSafeSpot = true;
            }
        }

        if (!catchFalls || player.position.y > killBelow || !hasSafeSpot)
            return;

        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.position = safeSpot;
        }
        player.position = safeSpot;
        if (stats != null && fallDamage > 0f)
            stats.TakeDamage(fallDamage);
        FloatingText.Show(safeSpot + Vector3.up, "You fell!");
    }
}
