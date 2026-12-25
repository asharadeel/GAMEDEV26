// ============================================================
// Title:       Projectile
// Version:     1.7
// Written by:  Ashar
// Updated by:  Ali (v1.4: pierce, shots that go through mobs,
//              v1.5: raygun shots can show a LazerBolt with hit effects)
//              Ashar (v1.6: hit effect, the fireball explodes. particles fade out after the shot ends,
//              raygun shots show the lazer's own model inside the glow,
//              v1.7: bullets, the same hit effects without the glow)
// Description: Moves a fired lazer/special and deals damage on hit.
//              Player shots hit everything except the player.
//              Enemy shots (fromEnemy) hit the player and pass
//              through mobs.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//radius 0 hits one thing, more than 0 explodes
public class Projectile : MonoBehaviour
{
    private float damage;
    private float speed;
    private float radius;
    private float maxDistance;
    private float travelled;
    private bool fromEnemy;
    private int pierce;
    private Vector3 direction;
    private readonly HashSet<Mob> hitMobs = new HashSet<Mob>();   //so each mob is only hit once
    private GameObject hitEffect;    //plays where it hits
    private LazerBolt bolt;          //raygun shots only
    private bool showHits;
    private Color hitColour;
    private float hitSize = 1f;

    //fires a shot, used by the player and mobs
    public static Projectile Spawn(GameObject model, Vector3 position, Vector3 direction, float size, Vector3 rotationOffset,
                                   float speed, float damage, float distance, float radius, bool fromEnemy, int pierce = 0)
    {
        if (model == null)
            return null;

        Quaternion rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(rotationOffset);
        GameObject obj = Instantiate(model, position, rotation);
        obj.transform.localScale *= size;

        //detects hits without being pushed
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

    //effect for when it lands
    public void SetHitEffect(GameObject effect)
    {
        hitEffect = effect;
    }

    //glow and trail for raygun shots
    public void AttachBolt(Color colour, float size)
    {
        bolt = LazerBolt.Create(colour, size, transform.position, direction);
        SetHitLook(colour, size);
    }

    //bullets only get sparks where they land
    public void SetHitLook(Color colour, float size)
    {
        showHits = true;
        hitColour = colour;
        hitSize = size;
    }

    //movement
    void Update()
    {
        float step = speed * Time.deltaTime;
        transform.position += direction * step;
        if (bolt != null)
            bolt.Follow(transform.position);

        travelled += step;
        if (travelled >= maxDistance)
        {
            if (showHits)
                LazerImpact.Spawn(LazerImpact.Kind.Fizzle, transform.position, direction, hitColour, hitSize);
            End();
        }
    }

    //ending
    void End()
    {
        Effects.LetFade(gameObject);
        Destroy(gameObject);
    }

    //lets the trail fade out
    void OnDestroy()
    {
        if (bolt != null)
            bolt.End();
    }

    //where it hit and which way the surface faces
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

    //hit effect for gun shots
    void ShowHit(LazerImpact.Kind kind, Collider other)
    {
        if (!showHits)
            return;
        Vector3 point = HitPoint(other, out Vector3 normal);
        if (kind == LazerImpact.Kind.Mob)
            normal = -direction;   //sparks fly back at the shooter
        LazerImpact.Spawn(kind, point, normal, hitColour, hitSize);
    }

    //hits
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<Projectile>() != null)
            return;

        if (fromEnemy)
        {
            if (other.GetComponentInParent<Mob>() != null)
                return;
            if (other.CompareTag("Player"))
                Damage.Hit(other, damage);
            End();
            return;
        }

        if (other.CompareTag("Player"))
            return;

        if (radius > 0f)
        {
            Damage.HitArea(transform.position, radius, damage);
            ShowHit(LazerImpact.Kind.Blast, other);
            Effects.Play(hitEffect, transform.position, Quaternion.identity, radius, 2f);
            End();
            return;
        }

        Mob mob = other.GetComponentInParent<Mob>();
        if (mob != null && !hitMobs.Add(mob))
            return;   //already hit this mob

        Damage.Hit(other, damage);
        ShowHit(mob != null || other.isTrigger ? LazerImpact.Kind.Mob : LazerImpact.Kind.Wall, other);

        //pierce goes through mobs but not walls
        if (mob != null && pierce > 0)
        {
            pierce--;
            return;
        }
        End();
    }
}
