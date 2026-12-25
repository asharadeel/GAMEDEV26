// ============================================================
// Title:       ShooterMob
// Version:     1.2
// Written by:  Ashar
// Updated by:  Ashar (v1.1: shots glow and leave sparks like the raygun's,
//              v1.2: shots come out of its cannon)
// Description: Mob that stays still, turns to face the player when
//              they're in range and shoots at them.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShooterMob : Mob
{
    static readonly Color shotColour = new Color(1f, 0.08f, 0.05f);   //red like the lazer

    private float nextShotTime;

    //aim and fire
    void Update()
    {
        if (data == null || player == null)
            return;

        if (DistanceToPlayer() > data.shootRange)
            return;

        Vector3 dir = DirectionToPlayer();
        Face(dir);

        if (Time.time >= nextShotTime)
        {
            nextShotTime = Time.time + 1f / data.fireRate;
            Shoot(dir);
        }
    }

    //shooting
    void Shoot(Vector3 dir)
    {
        //players height so it flies flat
        Vector3 pos = transform.position + dir * (myRadius + 0.5f);
        pos.y = player.position.y;

        //from the cannon unless the player is too close
        if (look != null)
        {
            look.Attack();
            Vector3 fromMuzzle = look.muzzle != null ? player.position - look.muzzle.position : Vector3.zero;
            if (Vector3.Dot(fromMuzzle, dir) > 0.5f)
            {
                pos = look.muzzle.position;
                dir = fromMuzzle.normalized;
            }
        }

        Projectile shot = Projectile.Spawn(data.projectileModel, pos, dir, data.projectileSize, new Vector3(90f, 0f, 0f),
                                           data.projectileSpeed, data.attackDamage, data.shootRange + 10f, 0f, true);
        if (shot != null)
            shot.AttachBolt(shotColour, data.projectileSize);
    }
}
