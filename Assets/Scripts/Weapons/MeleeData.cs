// ============================================================
// Title:       MeleeData
// Version:     2.1
// Written by:  Ashar
// Updated by:  Ashar (v2.1: Move, which animation the player attacks with)
// Description: Slot 2. Hits everything within a radius in front
//              of the player. Has 3 levels (1 = as bought, 2 and
//              3 = upgrades), each with its own model and stats.
//              Create > Game > Weapons > Melee
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//swing also puts the model in the hand
public enum MeleeMove
{
    Punch,
    Kick,
    Swing
}

[System.Serializable]
public class MeleeLevel
{
    public GameObject model;         //shown on a hit, can be empty
    public float damage = 5f;
    public float fireRate = 2f;      //hits per second
    public float radius = 1.5f;
}

[CreateAssetMenu(fileName = "NewMelee", menuName = "Game/Weapons/Melee")]
public class MeleeData : WeaponData
{
    public MeleeMove move = MeleeMove.Punch;

    [Header("Levels (1st = level 1, 2nd = level 2, 3rd = level 3)")]
    public MeleeLevel[] levels = { new MeleeLevel(), new MeleeLevel(), new MeleeLevel() };

    public MeleeLevel AtLevel(int level)
    {
        return levels[Mathf.Clamp(level - 1, 0, levels.Length - 1)];
    }
}
