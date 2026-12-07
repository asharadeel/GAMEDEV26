// ============================================================
// Title:       FoodSpawner
// Version:     1.0
// Written by:  Ashar
// Description: Puts basic food and drink on the ground in a level
//              by itself. Every Interval seconds it picks a random
//              consumable from the ItemDatabase that has Spawns In
//              Levels on (bread, milk, juice, beans, water, soda...
//              not meat or steak, those drop from mobs) and drops a
//              Pickup on clear ground near the player, somewhere
//              they can walk to. Never more than Max Alive at once.
//              One per level scene.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public class FoodSpawner : MonoBehaviour
{
    public float interval = 20f;         // seconds between spawns
    public int maxAlive = 5;             // most spawned food lying around at once
    public float minDistance = 6f;       // how near the player it can appear
    public float maxDistance = 14f;      // how far
    public float lifetime = 60f;         // seconds before an untouched one disappears

    public static bool spawning = true;  // admin panel

    private readonly List<Pickup> alive = new List<Pickup>();
    private readonly List<ConsumableData> choices = new List<ConsumableData>();
    private Transform player;
    private float next;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;

        ItemDatabase db = ItemDatabase.Instance;
        if (db != null)
        {
            foreach (ConsumableData c in db.food)
                if (c != null && c.spawnsInLevels)
                    choices.Add(c);
            foreach (ConsumableData c in db.drinks)
                if (c != null && c.spawnsInLevels)
                    choices.Add(c);
        }
        next = Time.time + interval * 0.5f;
    }

    void Update()
    {
        if (!spawning || player == null || Time.time < next)
            return;
        next = Time.time + interval;
        SpawnOne();
    }

    public int AliveCount
    {
        get
        {
            alive.RemoveAll(p => p == null);
            return alive.Count;
        }
    }

    // also called by the admin panel. false = nowhere clear to put it, or already at Max Alive
    public bool SpawnOne()
    {
        if (player == null || choices.Count == 0 || AliveCount >= maxAlive)
            return false;

        for (int tries = 0; tries < 16; tries++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            float dist = Random.Range(minDistance, maxDistance);
            Vector3 spot = player.position + new Vector3(dir.x, 0f, dir.y) * dist;

            // flat ground near the player's height
            RaycastHit hit;
            if (!Physics.Raycast(spot + Vector3.up * 3f, Vector3.down, out hit, 10f, ~0, QueryTriggerInteraction.Ignore))
                continue;
            if (hit.normal.y < 0.7f || Mathf.Abs(hit.point.y - player.position.y) > 3f)
                continue;
            // nothing standing there, and no wall between it and the player
            Vector3 at = hit.point + Vector3.up * 0.6f;
            if (Physics.CheckSphere(at, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                continue;
            if (Physics.Linecast(player.position + Vector3.up * 0.3f, at, ~0, QueryTriggerInteraction.Ignore))
                continue;

            Pickup pickup = Pickup.Spawn(hit.point, choices[Random.Range(0, choices.Count)]);
            if (pickup != null)
            {
                pickup.lifetime = lifetime;
                alive.Add(pickup);
            }
            return true;
        }
        return false;
    }
}
