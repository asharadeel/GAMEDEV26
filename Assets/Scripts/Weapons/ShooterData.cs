// ============================================================
// Title:       ShooterData
// Version:     3.1
// Written by:  Ashar
// Updated by:  Ali (v3.0: separate upgrade bars instead of levels)
//              Ashar (v3.1: ammo name and spin up time, for guns that fire bullets)
// Description: Slot 1 gun (e.g. EM Raygun). Each part of the gun
//              is upgraded on its own bar in the shop:
//              Lazer (which lazer it fires, from the Lazers list),
//              Damage, Fire Rate, Bullet Speed and Reload Time.
//              Fires magazineSize shots, then reloads.
//              Model = the gun prefab the player holds (Models/Guns, has a
//              GunView). Empty = the raygun, which is built in code.
//              Create > Game > Weapons > Shooter
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//upgrade bars in shop order
public enum ShooterStat { Lazer, Damage, FireRate, BulletSpeed, ReloadTime }

//value is start + perLevel for each upgrade
[System.Serializable]
public class ShooterUpgrade
{
    public float start;
    public float perLevel;           //negative to go down
    public int firstCost = 20;       //cost goes 20, 40, 60
}

[CreateAssetMenu(fileName = "NewShooter", menuName = "Game/Weapons/Shooter")]
public class ShooterData : WeaponData
{
    public const int MaxUpgrades = 5;

    [Header("Magazine")]
    public int magazineSize = 20;

    [Header("Firing")]
    [Tooltip("Seconds of holding attack before the first shot, while the barrels spin up. 0 = fires straight away")]
    public float spinUp = 0f;
    [Tooltip("Name of the first upgrade bar, for what it fires")]
    public string ammoName = "Lazer";

    [Header("Upgrade bars (value with 0 upgrades + change per upgrade)")]
    public ShooterUpgrade damage = new ShooterUpgrade { start = 10f, perLevel = 3f };
    public ShooterUpgrade fireRate = new ShooterUpgrade { start = 4f, perLevel = 0.8f };       //shots per second
    public ShooterUpgrade bulletSpeed = new ShooterUpgrade { start = 20f, perLevel = 4f };
    public ShooterUpgrade reloadTime = new ShooterUpgrade { start = 2f, perLevel = -0.3f };    //seconds

    [Header("Lazer / bullet bar (1st = starting one, each next one costs its Coin Cost)")]
    public List<LazerData> lazers = new List<LazerData>();

    //bar info
    public new int MaxLevel(ShooterStat stat)  
    {
        if (stat == ShooterStat.Lazer)
            return Mathf.Max(0, lazers.Count - 1);
        return MaxUpgrades;
    }

    public int UpgradeCost(ShooterStat stat, int toLevel)
    {
        if (stat == ShooterStat.Lazer)
            return lazers[Mathf.Clamp(toLevel, 0, lazers.Count - 1)].coinCost;
        return Upgrade(stat).firstCost * toLevel;
    }

    //not for the lazer bar
    public float Value(ShooterStat stat, int level)
    {
        ShooterUpgrade u = Upgrade(stat);
        return u.start + u.perLevel * level;
    }

    public LazerData LazerAt(int level)
    {
        if (lazers.Count == 0)
            return null;
        return lazers[Mathf.Clamp(level, 0, lazers.Count - 1)];
    }

    ShooterUpgrade Upgrade(ShooterStat stat)
    {
        switch (stat)
        {
            case ShooterStat.Damage: return damage;
            case ShooterStat.FireRate: return fireRate;
            case ShooterStat.BulletSpeed: return bulletSpeed;
            default: return reloadTime;
        }
    }
}
