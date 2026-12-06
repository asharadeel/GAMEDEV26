// ============================================================
// Title:       FollowMob
// Version:     1.2
// Written by:  Ashar
// Updated by:  Ali (v1.1: finds its way round walls to the player instead of walking into them,
//              keeps off walls and slides along them instead of catching on edges)
//              cthullu96 (v1.2: gives up when the player is far away or on another level,
//              waits before trying again after a failed search, fixes the boss room freeze)
// Description: Mob that wanders around until the player comes within
//              chase range, then walks at them and hits them when
//              close. Uses a Rigidbody so walls block it.
//              Once it's after the player it doesn't give up: if a
//              wall is in the way it follows a path round it
//              (MobPathfinder), at its normal speed.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowMob : Mob
{
    [Header("Wander")]
    public float wanderSpeedMultiplier = 0.4f;
    public float wanderChangeEvery = 3f; //seconds

    //how often the checks run, spread out so lots of mobs stay cheap
    const float SightCheckEvery = 0.2f;
    const float RepathEvery = 0.5f;
    const float RepathIfPlayerMoved = 1.5f;
    const float RetryAfterFail = 2f;   //seconds before searching again when no path was found
    const int LookAhead = 8;           //path points ahead it tries to go straight to
    const float StuckAfter = 1f;       //seconds without moving before it re-plans
    const float WallMargin = 0.15f;    //extra gap kept from walls on top of its size
    const float AvoidReach = 0.4f;     //how close (past its edge) a wall has to be before it steers away

    static PhysicMaterial slippery;    //no friction, so it slides along a wall instead of sticking

    //movement details
    private Rigidbody rb;
    private Vector3 wanderDirection;
    private float nextWanderChange;
    private float nextAttackTime;

    //chasing
    private bool hunting;              //true once the player's been in chase range, it never gives up
    private bool seesPlayer;
    private float nextSightCheck;
    private readonly List<Vector3> path = new List<Vector3>();
    private int pathIndex;
    private bool hasPath;
    private float nextRepath;
    private Vector3 pathGoal;
    private float nextLookAhead;
    private Vector3 stuckCheckPos;
    private float stuckCheckTime;
    private float noShortcutsUntil;    //after being stuck, follow the path square by square for a bit
    private float bodyRadius;          //furthest its collider reaches from its middle, however it's turned
    private float pathClearance;       //the gap the current path was made with

    //STARTING PROCEDURES
    public override void Init(MobData mobData, GameObject healthBarPrefab)
    {
        base.Init(mobData, healthBarPrefab);

        rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();
        rb.freezeRotation = true; //Face() handles turning
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        bodyRadius = BodyRadius();
        pathClearance = Clearance;

        if (slippery == null)
            slippery = new PhysicMaterial("MobSlide")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicMaterialCombine.Minimum
            };
        foreach (Collider c in GetComponentsInChildren<Collider>())
            if (!c.isTrigger && c.sharedMaterial == null)
                c.sharedMaterial = slippery;

        //spread the checks so every mob doesn't search on the same frame
        nextSightCheck = Time.time + Random.value * SightCheckEvery;
        nextRepath = Time.time + Random.value * RepathEvery;
    }

    //how far from walls it keeps: its size when turned at an angle (a box's corners stick out
    //further than its sides) plus a margin, capped so it still fits down corridors
    float Clearance
    {
        get { return Mathf.Min(bodyRadius + WallMargin, 1.5f); }
    }

    //smaller gap, only used if no path fits with the full one (a narrow gap in the maze)
    float TightClearance
    {
        get { return Mathf.Clamp(myRadius * 0.85f, 0.2f, 1f); }
    }

    //furthest the collider reaches from the mob's middle (flat), measured from the corners of its box
    float BodyRadius()
    {
        float r = 0f;
        Vector3 c = transform.position;
        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            if (col.isTrigger)
                continue;
            Bounds b = col.bounds;
            foreach (float x in new[] { b.min.x, b.max.x })
                foreach (float z in new[] { b.min.z, b.max.z })
                    r = Mathf.Max(r, new Vector2(x - c.x, z - c.z).magnitude);
        }
        return r > 0f ? r : myRadius;
    }

    //MOVEMENT
    void FixedUpdate()
    {
        if (data == null || rb == null)
            return;

        float distance = DistanceToPlayer();
        Vector3 move;
        float speed = data.moveSpeed * SpeedMultiplier;

        if (!hunting && distance <= data.chaseRange)
            hunting = true;

        //player left (boss room, another level, too far): stop chasing and go back to wandering
        if (hunting && player != null && distance > Mathf.Max(MobPathfinder.giveUpDistance, data.chaseRange)
            || hunting && player != null && Mathf.Abs(player.position.y - transform.position.y) > MobPathfinder.maxHeightDifference)
        {
            hunting = false;
            hasPath = false;
        }

        if (hunting && player != null)
        {
            move = AvoidWalls(ChaseDirection());
            Face(move);

            //in range, stop and attack
            if (distance <= myRadius + playerRadius + data.attackRange)
            {
                Face(DirectionToPlayer());
                move = Vector3.zero;
                TryAttack();
            }
        }
        else
        {
            move = Wander();
            speed *= wanderSpeedMultiplier;
        }

        rb.velocity = new Vector3(move.x * speed, rb.velocity.y, move.z * speed);
    }

    //CHASE
    //straight at the player if nothing's in the way, otherwise along the path
    Vector3 ChaseDirection()
    {
        if (!MobPathfinder.usePathfinding)
            return DirectionToPlayer();

        if (Time.time >= nextSightCheck)
        {
            nextSightCheck = Time.time + SightCheckEvery;
            seesPlayer = !MobPathfinder.Blocked(Eye(), player.position, Clearance);
        }
        if (seesPlayer)
        {
            hasPath = false;
            ResetStuck();
            return DirectionToPlayer();
        }

        UpdatePath();
        if (!hasPath)
            return DirectionToPlayer();   //no way found (too far or shut in), best guess

        CheckStuck();

        //go straight to the furthest point ahead it can reach
        if (Time.time >= nextLookAhead && Time.time >= noShortcutsUntil)
        {
            nextLookAhead = Time.time + SightCheckEvery;
            int furthest = Mathf.Min(path.Count - 1, pathIndex + LookAhead);
            for (int i = furthest; i > pathIndex; i--)
            {
                if (!MobPathfinder.Blocked(Eye(), path[i], pathClearance + WallMargin))
                {
                    pathIndex = i;
                    break;
                }
            }
        }

        //reached this point, on to the next
        Vector3 to = path[pathIndex] - transform.position;
        to.y = 0f;
        while (to.magnitude < Mathf.Max(MobPathfinder.cellSize * 0.6f, 0.3f) && pathIndex < path.Count - 1)
        {
            pathIndex++;
            to = path[pathIndex] - transform.position;
            to.y = 0f;
        }
        return to.sqrMagnitude > 0.0001f ? to.normalized : DirectionToPlayer();
    }

    //plans a new path every so often, or sooner if the player has moved a lot
    void UpdatePath()
    {
        //waits for the timer, even with no path, otherwise a failed search runs again every physics step
        bool playerMoved = hasPath && (player.position - pathGoal).sqrMagnitude > RepathIfPlayerMoved * RepathIfPlayerMoved;
        if (Time.time < nextRepath && !playerMoved)
            return;

        nextRepath = Time.time + RepathEvery;
        pathGoal = player.position;
        pathClearance = Clearance;
        hasPath = MobPathfinder.FindPath(transform.position, player.position, pathClearance, player.position.y, path);
        if (!hasPath)
        {
            //too wide for the full gap somewhere, try squeezing through
            pathClearance = TightClearance;
            hasPath = MobPathfinder.FindPath(transform.position, player.position, pathClearance, player.position.y, path);
        }
        if (!hasPath)
            nextRepath = Time.time + RetryAfterFail;
        pathIndex = 0;
        nextLookAhead = 0f;
    }

    //steers away from walls it's getting close to, at its sides and front corners,
    //so it doesn't clip the edge of a wall going round it
    Vector3 AvoidWalls(Vector3 move)
    {
        if (!MobPathfinder.usePathfinding || move.sqrMagnitude < 0.0001f || player == null)
            return move;

        Vector3 e = Eye();
        Vector3 right = Vector3.Cross(Vector3.up, move).normalized;
        float reach = bodyRadius + AvoidReach;
        float push = Closeness(e, -right, reach) - Closeness(e, right, reach)
                   + Closeness(e, (move - right).normalized, reach * 1.3f) - Closeness(e, (move + right).normalized, reach * 1.3f);

        return (move + right * push * 0.6f).normalized;
    }

    //0 = no wall within reach, 1 = touching
    float Closeness(Vector3 from, Vector3 dir, float reach)
    {
        return 1f - MobPathfinder.WallDistance(from, dir, reach) / reach;
    }

    //hasn't moved for a second (caught on something): plan again and follow the squares exactly for a bit
    void CheckStuck()
    {
        if (Time.time - stuckCheckTime < StuckAfter)
            return;

        Vector3 moved = transform.position - stuckCheckPos;
        moved.y = 0f;
        if (moved.magnitude < 0.3f)
        {
            hasPath = false;
            nextRepath = 0f;
            UpdatePath();
            noShortcutsUntil = Time.time + 1.5f;
        }
        ResetStuck();
    }

    void ResetStuck()
    {
        stuckCheckPos = transform.position;
        stuckCheckTime = Time.time;
    }

    //where it "looks" from: its own spot at the player's middle height, so checks never touch the floor
    Vector3 Eye()
    {
        Vector3 e = transform.position;
        e.y = player.position.y;
        return e;
    }

    //WANDER
    Vector3 Wander()
    {
        if (Time.time >= nextWanderChange)
        {
            nextWanderChange = Time.time + wanderChangeEvery;
            Vector2 r = Random.insideUnitCircle;
            wanderDirection = Random.value < 0.3f ? Vector3.zero : new Vector3(r.x, 0f, r.y).normalized;
            Face(wanderDirection);
        }
        return wanderDirection;
    }

    //ATTACK
    void TryAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + data.attackCooldown;
        player.SendMessage("TakeDamage", data.attackDamage, SendMessageOptions.DontRequireReceiver);
    }

    //DEBUG
    void OnDrawGizmos()
    {
        if (!MobPathfinder.drawPaths || !hasPath || seesPlayer)
            return;

        Gizmos.color = Color.magenta;
        for (int i = Mathf.Max(1, pathIndex); i < path.Count; i++)
            Gizmos.DrawLine(path[i - 1], path[i]);
    }
}
