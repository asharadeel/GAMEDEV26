// ============================================================
// Title:       Effects
// Version:     1.1
// Written by:  Ashar
// Updated by:  Ashar (v1.1: fast guns keep the red glow going instead of restarting it every shot,
//              bullet trails fade out too)
// Description: Plays the effect prefabs in Models/Effects. The looks
//              (animation, particles, light) are all on the prefabs,
//              this only puts them in the right place:
//              Play     - one-off effect (explosion, strike) that
//                         removes itself
//              AddGlow  - the green / purple glow on a drop, with its
//                         ring on the floor under it
//              Release  - the red glow round the player on a shot
//              LetFade  - lets a shot's particles die out after it
//                         has gone, instead of vanishing
//              itemGlow / releaseGlow switch them off (admin panel).
// ============================================================

using UnityEngine;

public static class Effects
{
    public static bool itemGlow = true;
    public static bool releaseGlow = true;

    private static GameObject release;   //one per scene
    private static float releasedAt;
    const float ReleaseGap = 0.2f;       //seconds between restarts

    //plays an effect once
    public static GameObject Play(GameObject effect, Vector3 position, Quaternion rotation, float scale, float seconds)
    {
        if (effect == null)
            return null;
        GameObject go = Object.Instantiate(effect, position, rotation);
        go.transform.localScale = effect.transform.localScale * scale;
        Object.Destroy(go, seconds);
        return go;
    }

    //glow on drops
    public static void AddGlow(GameObject drop, ItemData item)
    {
        ItemDatabase db = ItemDatabase.Instance;
        if (!itemGlow || db == null)
            return;
        GameObject prefab = item is OreData ? db.oreGlow : item is ConsumableData ? db.foodGlow : null;
        if (prefab == null)
            return;
        GameObject glow = Object.Instantiate(prefab, drop.transform.position, Quaternion.identity);
        glow.transform.SetParent(drop.transform, true);
        Transform floor = glow.transform.Find("Floor");
        if (floor != null)
            floor.position = Ground(drop.transform.position) + Vector3.up * 0.03f;
    }

    //red glow round the player on a shot
    public static void Release(Transform player)
    {
        ItemDatabase db = ItemDatabase.Instance;
        if (!releaseGlow || db == null || db.releaseGlow == null)
            return;
        if (release != null && Time.time - releasedAt < ReleaseGap)
            return;
        releasedAt = Time.time;
        if (release == null)
        {
            release = Object.Instantiate(db.releaseGlow, player.position, Quaternion.identity);
            release.transform.SetParent(player, true);
            return;   //plays by itself the first time
        }
        release.GetComponent<Animator>().Play(0, 0, 0f);
        foreach (ParticleSystem ps in release.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            ps.Play(false);
        }
    }

    //lets trails and particles fade after a shot
    public static void LetFade(GameObject shot)
    {
        foreach (ParticleSystem ps in shot.GetComponentsInChildren<ParticleSystem>())
        {
            ps.transform.SetParent(null, true);
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Object.Destroy(ps.gameObject, 1.5f);
        }
        foreach (TrailRenderer trail in shot.GetComponentsInChildren<TrailRenderer>())
        {
            trail.transform.SetParent(null, true);
            trail.emitting = false;
            Object.Destroy(trail.gameObject, trail.time + 0.1f);
        }
    }

    //finds the floor under a point
    public static Vector3 Ground(Vector3 from)
    {
        Vector3 floor = from;
        float nearest = Mathf.Infinity;
        foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= nearest || hit.collider.CompareTag("Player") || hit.collider.GetComponentInParent<Mob>() != null)
                continue;
            nearest = hit.distance;
            floor = hit.point;
        }
        return floor;
    }
}
