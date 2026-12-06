// ============================================================
// Title:       MobPathfinder
// Version:     1.1
// Written by:  Ali
// Updated by:  cthullu96 (v1.1: won't search for far away or different level players, remembered squares capped, fixes the boss room freeze)
// Description: Finds a way round walls for FollowMob (A* on a grid).
//              The grid isn't baked: each square is checked for walls
//              the first time a mob needs it, then remembered.
//              A square is open if a mob of that size fits there,
//              so paths keep a gap from the walls and mobs don't
//              catch on corners. Settings are static so the admin
//              panel can change them (World > Mobs).
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MobPathfinder
{
    //SETTINGS (admin panel > World > Mobs)
    public static bool usePathfinding = true;   //off = mobs walk straight at the player, like before
    public static float cellSize = 0.5f;        //grid square size, smaller = tighter paths but slower
    public static int maxSearch = 8000;         //most squares one search looks at before giving up
    public static bool drawPaths;               //shows each mob's path (Scene view / Game view with Gizmos on)
    public static float maxPathDistance = 60f;  //won't search for a player further than this (flat), the search can't get there anyway
    public static float maxHeightDifference = 6f; //or one on a different level (the boss room is 35 up)
    public static float giveUpDistance = 45f;   //a chasing mob stops chasing past this and goes back to wandering

    const int maxRemembered = 200000;           //remembered squares before they're forgotten, stops memory growing forever

    //remembered squares: (x, z, height, mob size) -> open or not
    static readonly Dictionary<(int, int, int, int), bool> openCache = new Dictionary<(int, int, int, int), bool>();
    static int cacheScene = -1;
    static float cacheCellSize;

    //search lists, reused so searches don't make garbage
    static readonly Dictionary<(int, int), float> cost = new Dictionary<(int, int), float>();
    static readonly Dictionary<(int, int), (int, int)> cameFrom = new Dictionary<(int, int), (int, int)>();
    static readonly List<(float f, int x, int z)> heap = new List<(float, int, int)>();
    static readonly List<Vector3> scratch = new List<Vector3>();
    static readonly Collider[] overlaps = new Collider[32];
    static readonly RaycastHit[] rayHits = new RaycastHit[16];

    static readonly int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

    //forget every square (walls moved, or settings changed)
    public static void ClearCache()
    {
        openCache.Clear();
    }

    //FIND A PATH
    //fills path with points from start to goal, false if there's no way there
    //height = the player's middle, the walls are checked at that height so the floor never counts
    public static bool FindPath(Vector3 start, Vector3 goal, float clearance, float height, List<Vector3> path)
    {
        path.Clear();
        CheckCache();

        //too far or on another level: no search, it would look at thousands of squares for nothing
        if (!InReach(start, goal))
            return false;

        int size = Mathf.RoundToInt(clearance * 10f);
        int h = Mathf.RoundToInt(height * 4f);
        (int, int) s = NearestOpen(ToCell(start), height, clearance, size, h);
        (int, int) g = NearestOpen(ToCell(goal), height, clearance, size, h);
        if (s.Item1 == int.MinValue || g.Item1 == int.MinValue)
            return false;

        cost.Clear();
        cameFrom.Clear();
        heap.Clear();
        cost[s] = 0f;
        Push(Heuristic(s, g), s.Item1, s.Item2);

        int searched = 0;
        bool found = false;
        while (heap.Count > 0 && searched < maxSearch)
        {
            (float f, int x, int z) cur = Pop();
            (int, int) c = (cur.x, cur.z);
            if (c == g)
            {
                found = true;
                break;
            }
            float cCost = cost[c];
            if (cur.f - Heuristic(c, g) > cCost + 0.001f)
                continue;   //old copy in the heap, a cheaper way here was found since
            searched++;

            for (int i = 0; i < 8; i++)
            {
                int nx = c.Item1 + dx[i], nz = c.Item2 + dz[i];
                if (!IsOpen(nx, nz, height, clearance, size, h))
                    continue;
                //diagonals only if both sides are open, so it doesn't cut a corner
                if (i >= 4 && (!IsOpen(c.Item1 + dx[i], c.Item2, height, clearance, size, h) ||
                               !IsOpen(c.Item1, c.Item2 + dz[i], height, clearance, size, h)))
                    continue;

                (int, int) n = (nx, nz);
                float nCost = cCost + (i >= 4 ? 1.4142f : 1f);
                float old;
                if (cost.TryGetValue(n, out old) && old <= nCost)
                    continue;
                cost[n] = nCost;
                cameFrom[n] = c;
                Push(nCost + Heuristic(n, g), nx, nz);
            }
        }

        if (!found)
            return false;

        //walk back from the goal
        scratch.Clear();
        (int, int) at = g;
        scratch.Add(goal);
        while (at != s)
        {
            at = cameFrom[at];
            scratch.Add(ToWorld(at, height));
        }
        for (int i = scratch.Count - 1; i >= 0; i--)
            path.Add(scratch[i]);
        return true;
    }

    //close enough, and on the same level, to be worth a search
    public static bool InReach(Vector3 from, Vector3 to)
    {
        if (Mathf.Abs(from.y - to.y) > maxHeightDifference)
            return false;
        from.y = 0f;
        to.y = 0f;
        return (from - to).sqrMagnitude <= maxPathDistance * maxPathDistance;
    }

    //true if a wall is between the points, using a box as wide as the mob
    //(so a straight line it says is clear, the mob actually fits through)
    //ignores the player, mobs and triggers
    public static bool Blocked(Vector3 from, Vector3 to, float clearance)
    {
        Vector3 dir = to - from;
        dir.y = 0f;
        float length = dir.magnitude;
        if (length < 0.01f)
            return false;
        dir /= length;
        to.y = from.y;

        foreach (RaycastHit hit in Physics.RaycastAll(from, dir, length, ~0, QueryTriggerInteraction.Ignore))
            if (IsWall(hit.collider))
                return true;

        Vector3 half = new Vector3(clearance, 0.15f, 0.05f);
        foreach (RaycastHit hit in Physics.BoxCastAll(from, half, dir, Quaternion.LookRotation(dir), length, ~0, QueryTriggerInteraction.Ignore))
            if (hit.distance > 0f && IsWall(hit.collider))
                return true;
        return false;
    }

    //GRID
    static bool IsOpen(int x, int z, float height, float clearance, int size, int h)
    {
        var key = (x, z, h, size);
        bool open;
        if (openCache.TryGetValue(key, out open))
            return open;

        Vector3 centre = ToWorld((x, z), height);
        float r = clearance + cellSize * 0.5f;
        open = true;
        int count = Physics.OverlapBoxNonAlloc(centre, new Vector3(r, 0.15f, r), overlaps, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (IsWall(overlaps[i]))
            {
                open = false;
                break;
            }
        }
        openCache[key] = open;
        return open;
    }

    //the start or goal square can be too close to a wall (mob or player hugging it), use the nearest open one
    static (int, int) NearestOpen((int, int) c, float height, float clearance, int size, int h)
    {
        for (int ring = 0; ring <= 4; ring++)
            for (int x = -ring; x <= ring; x++)
                for (int z = -ring; z <= ring; z++)
                {
                    if (Mathf.Abs(x) != ring && Mathf.Abs(z) != ring)
                        continue;
                    if (IsOpen(c.Item1 + x, c.Item2 + z, height, clearance, size, h))
                        return (c.Item1 + x, c.Item2 + z);
                }
        return (int.MinValue, int.MinValue);
    }

    //distance to the nearest wall along a ray (max if none), used to steer away from walls
    public static float WallDistance(Vector3 from, Vector3 dir, float max)
    {
        int count = Physics.RaycastNonAlloc(from, dir, rayHits, max, ~0, QueryTriggerInteraction.Ignore);
        float nearest = max;
        for (int i = 0; i < count; i++)
            if (rayHits[i].distance < nearest && IsWall(rayHits[i].collider))
                nearest = rayHits[i].distance;
        return nearest;
    }

    static bool IsWall(Collider c)
    {
        if (c.CompareTag("Player") || (c.attachedRigidbody != null && c.attachedRigidbody.CompareTag("Player")))
            return false;
        return c.GetComponentInParent<Mob>() == null;
    }

    //new scene or new square size: the old squares don't apply
    static void CheckCache()
    {
        int scene = SceneManager.GetActiveScene().handle;
        if (scene != cacheScene || cacheCellSize != cellSize || openCache.Count > maxRemembered)
        {
            openCache.Clear();
            cacheScene = scene;
            cacheCellSize = cellSize;
        }
    }

    static (int, int) ToCell(Vector3 p)
    {
        return (Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));
    }

    static Vector3 ToWorld((int, int) c, float height)
    {
        return new Vector3((c.Item1 + 0.5f) * cellSize, height, (c.Item2 + 0.5f) * cellSize);
    }

    //straight-and-diagonal distance in squares
    static float Heuristic((int, int) a, (int, int) b)
    {
        int x = Mathf.Abs(a.Item1 - b.Item1), z = Mathf.Abs(a.Item2 - b.Item2);
        return Mathf.Max(x, z) + 0.4142f * Mathf.Min(x, z);
    }

    //SMALLEST-FIRST HEAP
    static void Push(float f, int x, int z)
    {
        heap.Add((f, x, z));
        int i = heap.Count - 1;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (heap[parent].f <= heap[i].f)
                break;
            (heap[parent], heap[i]) = (heap[i], heap[parent]);
            i = parent;
        }
    }

    static (float f, int x, int z) Pop()
    {
        var top = heap[0];
        int last = heap.Count - 1;
        heap[0] = heap[last];
        heap.RemoveAt(last);
        int i = 0;
        while (true)
        {
            int l = i * 2 + 1, r = l + 1, smallest = i;
            if (l < heap.Count && heap[l].f < heap[smallest].f)
                smallest = l;
            if (r < heap.Count && heap[r].f < heap[smallest].f)
                smallest = r;
            if (smallest == i)
                break;
            (heap[smallest], heap[i]) = (heap[i], heap[smallest]);
            i = smallest;
        }
        return top;
    }
}
