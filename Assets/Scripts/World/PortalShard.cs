// ============================================================
// Title:       PortalShard
// Version:     1.2
// Written by:  Ashar
// Description: A Portal Shard on a sky island (Scene 1). The island's
//              portal stays locked (dim, slow spiral, no "Use portal?"
//              circle) until the player walks onto its shard. Picking
//              it up opens the portal: the LevelPortal animator's
//              Locked bool goes off and the approach circle (a
//              Models/ShowUIonApproach with the "Use portal?" pop-up)
//              turns on. The shard and its light disappear once picked
//              up. Not saved: shards reset each run. Use the
//              Models/PortalShard prefab.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public class PortalShard : MonoBehaviour
{
    public Animator portalAnimator;      // the portal's PortalFX animator (Animations/Portal/LevelPortal.controller)
    public GameObject approach;          // the ShowUIonApproach in front of the portal, turned on when collected
    public float pickupRadius = 1.6f;
    public string portalName = "Island 2";

    static readonly int LockedParam = Animator.StringToHash("Locked");
    static readonly List<PortalShard> all = new List<PortalShard>();

    private Transform player;
    private bool collected;

    public bool Collected { get { return collected; } }

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
        SetLocked(true);
    }

    void Update()
    {
        if (collected || player == null)
            return;
        Vector3 d = player.position - transform.position;
        if (new Vector2(d.x, d.z).magnitude < pickupRadius && Mathf.Abs(d.y) < 3f)
            Collect();
    }

    public void Collect()
    {
        if (collected)
            return;
        collected = true;
        SetLocked(false);
        FloatingText.Show(transform.position + Vector3.up, "Portal Shard! Portal to " + portalName + " open");
        // model and light both go
        foreach (Transform child in transform)
            child.gameObject.SetActive(false);
    }

    void SetLocked(bool locked)
    {
        if (portalAnimator != null)
            portalAnimator.SetBool(LockedParam, locked);
        if (approach != null)
            approach.SetActive(!locked);
    }

    // admin panel: put the shard back and lock its portal again
    public void ResetShard()
    {
        collected = false;
        foreach (Transform child in transform)
            child.gameObject.SetActive(true);
        SetLocked(true);
    }

    public static PortalShard[] All { get { return all.ToArray(); } }

    public static void ResetAll()
    {
        foreach (PortalShard s in all.ToArray())
            s.ResetShard();
    }

    // admin panel: open every portal in the scene
    public static void CollectAll()
    {
        foreach (PortalShard s in all.ToArray())
            s.Collect();
    }

    public static int CollectedCount()
    {
        int n = 0;
        foreach (PortalShard s in all)
            if (s.collected)
                n++;
        return n;
    }

    public static int Count { get { return all.Count; } }
}
