// ============================================================
// Title:       DungeonKey
// Version:     1.0
// Written by:  cthullu96
// Description: a key that rises out of the floor when it's
//              switched on (PuzzleRoom does it when the room's
//              puzzle is solved), then spins and bobs until the
//              player walks into it. adds one to DungeonKeys.
// ============================================================

using UnityEngine;

public class DungeonKey : MonoBehaviour
{
    public float pickupRadius = 1.6f;
    public float riseHeight = 2f;       //starts this far down and rises up
    public float riseTime = 1.2f;
    public float spinSpeed = 120f;

    private Vector3 rest;
    private float t;
    private Transform player;

    //STARTING PROCEDURES
    void Awake()
    {
        rest = transform.localPosition;
    }

    void OnEnable()
    {
        t = 0f;
        transform.localPosition = rest + Vector3.down * riseHeight;
        Level3Effects.Burst(Level3Effects.BurstKind.Coins, transform.position + Vector3.up * riseHeight);
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
    }

    //LISTENERS
    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / riseTime);
        float eased = 1f - (1f - k) * (1f - k);
        float bob = k >= 1f ? Mathf.Sin((t - riseTime) * 2.2f) * 0.15f : 0f;
        transform.localPosition = rest + Vector3.down * riseHeight * (1f - eased) + Vector3.up * bob;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (player == null || k < 0.5f)
            return;
        Vector3 d = player.position - transform.position;
        float height = Mathf.Abs(d.y);
        d.y = 0f;
        if (d.magnitude <= pickupRadius && height < 2.5f)
            PickUp();
    }

    void PickUp()
    {
        DungeonKeys.Add();
        FloatingText.Show(transform.position, "+1 Key");
        Level3Effects.Burst(Level3Effects.BurstKind.Coins, transform.position);
        Level3Manager.Banner("You found a key! (" + DungeonKeys.Found + "/2)");
        gameObject.SetActive(false);
    }
}
