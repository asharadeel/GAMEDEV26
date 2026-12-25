// ============================================================
// Title:       ItemData
// Version:     1.3
// Written by:  Ashar
// Updated by:  Ali (v1.2: tokens renamed to coins)
//              Ashar (v1.3: icon)
// Description: Base for everything the player can own or buy.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public abstract class ItemData : ScriptableObject
{
    [Header("Item")]
    public string id = ""; //unique, saves use it
    public string displayName = "";
    [FormerlySerializedAs("tokenCost")]
    public int coinCost = 100;
    public int levelRequired = 1;
    public Sprite icon;       //shop and inventory picture
}
