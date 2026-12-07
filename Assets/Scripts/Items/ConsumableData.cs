// ============================================================
// Title:       ConsumableData
// Version:     1.3
// Written by:  Ashar
// Description: Food or drink that restores stats when used.
//              Refunds for half its price. Model = what it looks like
//              when a mob drops it. Spawns In Levels = the FoodSpawner
//              can put it on the ground in a level (off for meat
//              and steak, which only drop from mobs).
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewConsumable", menuName = "Game/Consumable")]
public class ConsumableData : ItemData
{
    [Header("Dropped")]
    public GameObject model;   //Models/Consumables, empty = plain cube
    public bool spawnsInLevels = true;   //FoodSpawner can spawn it. off = only from mob drops / the shop

    [Header("Restores")]
    public float hunger = 0f;
    public float thirst = 0f;
    public float stamina = 0f;
    public float health = 0f;

    //half price, rounded up
    public int RefundValue
    {
        get { return Mathf.CeilToInt(coinCost / 2f); }
    }
}
