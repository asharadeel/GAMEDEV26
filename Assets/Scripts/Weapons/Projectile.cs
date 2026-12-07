// ============================================================
// Title:       Projectile
// Version:     1.5
// Written by:  Ashar
// Updated by:  Ali (v1.4: pierce, shots that go through mobs,
//              v1.5: raygun shots can show a LazerBolt with hit effects)
// Description: Moves a fired lazer/special and deals damage on hit.
//              Player shots hit everything except the player.
//              Enemy shots (fromEnemy) hit the player and pass
//              through mobs.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//radius 0 = hits one thing, radius > 0 = explodes
public class Projectile : MonoBehaviour
{
    //shot stats
    private float damage;
    private float speed;
    private float radius;
    private float maxDistance;
    private float travelled;
    private bool fromEnemy;
    private int pierce;
    private Vector3 direction;
    private readonly HashSet<Mob> hitMobs = new HashSet<Mob>();   //multi-collider mobs only get hit once
    private LazerBolt bolt;          //raygun shots only, see AttachBolt

    //SPAWN
    //used by the player and shooter mobs, pierce is player shots only
    public static Projectile Spawn(GameObject model, Vector3 position, Vector3 direction, float size, Vector3 rotationOffset,
                                   float speed, float damage, float distance, float radius, bool fromEnemy, int pierce = 0)
    {
        if (model == null)
            return null;

        Quaternion rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(rotationOffset);
        GameObject obj = Instantiate(model, position, rotation);
        obj.transform.localScale *= size;

        //triggers + kinematic rb so it detects hits without being pushed
        foreach (Collider c in obj.GetComponentsInChildren<Collider>())
            c.isTrigger = true;

        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb == null)
            rb = obj.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        Projectile p = obj.AddComponent<Projectile>();
        p.direction = direction;
        p.speed = speed;
        p.damage = damage;
        p.maxDistance = distance;
        p.radius = radius;
        p.fromEnemy = fromEnemy;
        p.pierce = pierce;
        return p;
    }

    //raygun shots: hide the lazer's model (its collider still hits) and show a
    //glowing bolt with a trail in the lazer's colour, plus effects when it hits
    public void AttachBolt(Color colour, float size)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
        bolt = LazerBolt.Create(colour, size, transform.position, direction);
    }

    //MOVEMENT
    void Update()
    {
        float step = speed * Time.deltaTime;
        transform.position += direction * step;
        if (bolt != null)
            bolt.Follow(transform.position);

        travelled += step;
        if (travelled >= maxDistance)
        {
            if (bolt != null)
                LazerImpact.Spawn(LazerImpact.Kind.Fizzle, transform.position, direction, bolt.Colour, bolt.Size);
            Destroy(gameObject);
        }
    }

    //the bolt's trail fades out on its own once the shot is gone
    void OnDestroy()
    {
        if (bolt != null)
            bolt.End();
    }

    //where it hit and which way that surface faces
    Vector3 HitPoint(Collider other, out Vector3 normal)
    {
        normal = -direction;
        float back = speed * Time.deltaTime + 1f;
        if (other.Raycast(new Ray(transform.position - direction * back, direction), out RaycastHit hit, back + 1f))
        {
            normal = hit.normal;
            return hit.point;
        }
        return transform.position;
    }

    //hit effect for raygun shots (nothing for other projectiles)
    void ShowHit(LazerImpact.Kind kind, Collider other)
    {
        if (bolt == null)
            return;
        Vector3 point = HitPoint(other, out Vector3 normal);
        if (kind == LazerImpact.Kind.Mob)
            normal = -direction;   //sparks spray back towards the shooter
        LazerImpact.Spawn(kind, point, normal, bolt.Colour, bolt.Size);
    }

    //HITS
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<Projectile>() != null)
            return;

        if (fromEnemy)
        {
            //enemy shots pass through mobs
            if (other.GetComponentInParent<Mob>() != null)
                return;
            if (other.CompareTag("Player"))
                Damage.Hit(other, damage);
            Destroy(gameObject);
            return;
        }

        if (other.CompareTag("Player"))
            return;

        if (radius > 0f)
        {
            Damage.HitArea(transform.position, radius, damage);
            ShowHit(LazerImpact.Kind.Blast, other);
            Destroy(gameObject);
            return;
        }

        Mob mob = other.GetComponentInParent<Mob>();
        if (mob != null && !hitMobs.Add(mob))
            return;   //already hit another part of this mob

        Damage.Hit(other, damage);
        //mobs and other triggers get sparks, walls get a ring and a scorch mark
        ShowHit(mob != null || other.isTrigger ? LazerImpact.Kind.Mob : LazerImpact.Kind.Wall, other);

        //pierce goes through mobs, walls still stop it
        if (mob != null && pierce > 0)
        {
            pierce--;
            return;
        }
        Destroy(gameObject);
    }
}
