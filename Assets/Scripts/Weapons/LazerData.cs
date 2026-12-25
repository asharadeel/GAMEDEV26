// ============================================================
// Title:       LazerData
// Version:     2.2
// Written by:  Ashar
// Updated by:  Ali (v2.0: lazers are a look + perk, the gun's
//              upgrade bars decide damage, fire rate and speed)
//              Ashar (v2.1: colour, used to come from the model's material,
//              v2.2: bullets)
// Description: What a shooter fires: the model and its perks
//              (bigger shots, passing through enemies).
//              Add it to a shooter's Lazers list to use it.
//              Create > Game > Weapons > Lazer
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewLazer", menuName = "Game/Weapons/Lazer")]
public class LazerData : WeaponData
{
    [Header("Lazer")]
    [Tooltip("Ticked = a bullet: just its model and the trail on its prefab, no lazer glow round it")]
    public bool bullet = false;
    public Color colour = new Color(1f, 0.2f, 0.2f);   //glow, trail and sparks
    public float distance = 50f;     //how far it goes
    public float size = 1f;          //model scale
    public int pierce = 0;           //enemies it goes through
    public Vector3 rotationOffset = new Vector3(90f, 0f, 0f); //turns the model to face forward

    public string PerkText
    {
        get
        {
            string text = "";
            if (size > 1f)
                text = "Bigger shots";
            if (pierce > 0)
                text += (text == "" ? "Goes" : ", goes") + " through " + pierce + (pierce == 1 ? " enemy" : " enemies");
            return text;
        }
    }
}
