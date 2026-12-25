// ============================================================
// Title:       PlayerLook
// Version:     1.1
// Written by:  Ashar
// Updated by:  Ashar (v1.1: Wear picks one by id, everyone showing the
//              look updates by themselves, for the Customise menu)
// Description: What the professor looks like: hair colour, glasses,
//              shirt colour, lab coat colour and backpack.
//              Everything is a list on the Player_Model prefab, so a
//              new colour or model is a new row there, no code.
//              The choices are saved on the profile by id. The shirt
//              takes the profile's colour.
//              Wear(...) picks one (the Hub's Customise menu, CustomiseUI),
//              Next(...) goes to the next one (the admin panel).
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

//one hair or coat colour
[Serializable]
public class LookColour
{
    public string id;
    public string displayName;
    public Color colour = Color.white;
}

//one pair of glasses or backpack
[Serializable]
public class LookModel
{
    public string id;
    public string displayName;
    public GameObject model;     //empty wears nothing
    public Color colour = Color.white;
}

public enum LookPart
{
    Hair,
    Glasses,
    Coat,
    Backpack
}

public class PlayerLook : MonoBehaviour
{
    [Header("Options")]
    public LookColour[] hair;
    public LookModel[] glasses;
    public LookColour[] coats;
    public LookModel[] backpacks;

    [Header("Materials that change colour")]
    public Material hairMaterial;
    public Material glassesMaterial;
    public Material shirtMaterial;
    public Material coatMaterial;

    //copies so the material files dont change
    private readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

    //every PlayerLook and the customise menu listen to this
    public static event Action Changed;

    //starting procedures
    void OnEnable()
    {
        Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        Changed -= Apply;
    }

    void OnDestroy()
    {
        foreach (Material copy in copies.Values)
            Destroy(copy);
    }

    //puts on what the profile has picked
    public void Apply()
    {
        PlayerProfile p = ProfileManager.Profile;
        Tint(hairMaterial, Find(hair, p.GetLook(LookPart.Hair)).colour);
        Tint(coatMaterial, Find(coats, p.GetLook(LookPart.Coat)).colour);
        Tint(glassesMaterial, Show(glasses, p.GetLook(LookPart.Glasses)).colour);
        Show(backpacks, p.GetLook(LookPart.Backpack));
        if (ProfileManager.HasProfile)
            Tint(shirtMaterial, p.BallColour);
    }

    //wear one and save it
    public static void Wear(LookPart part, string id)
    {
        ProfileManager.Profile.SetLook(part, id);
        ProfileManager.Save();
        Changed?.Invoke();
    }

    public void SetShirt(Color colour)
    {
        ProfileManager.Profile.BallColour = colour;
        Tint(shirtMaterial, colour);
    }

    //next option, loops back to the first
    public void Next(LookPart part)
    {
        PlayerProfile p = ProfileManager.Profile;
        List<string> ids = Ids(part);
        if (ids.Count == 0)
            return;
        Wear(part, ids[(ids.IndexOf(p.GetLook(part)) + 1) % ids.Count]);
    }

    public string NameOf(LookPart part)
    {
        return NameOf(part, ProfileManager.Profile.GetLook(part));
    }

    public string NameOf(LookPart part, string id)
    {
        switch (part)
        {
            case LookPart.Hair: return Find(hair, id).displayName;
            case LookPart.Coat: return Find(coats, id).displayName;
            case LookPart.Glasses: return Find(glasses, id).displayName;
            default: return Find(backpacks, id).displayName;
        }
    }

    public Color ColourOf(LookPart part, string id)
    {
        switch (part)
        {
            case LookPart.Hair: return Find(hair, id).colour;
            case LookPart.Coat: return Find(coats, id).colour;
            case LookPart.Glasses: return Find(glasses, id).colour;
            default: return Find(backpacks, id).colour;
        }
    }

    public List<string> Ids(LookPart part)
    {
        List<string> ids = new List<string>();
        if (part == LookPart.Hair || part == LookPart.Coat)
            foreach (LookColour c in part == LookPart.Hair ? hair : coats)
                ids.Add(c.id);
        else
            foreach (LookModel m in part == LookPart.Glasses ? glasses : backpacks)
                ids.Add(m.id);
        return ids;
    }

    //uses the first option if the id isnt found
    static LookColour Find(LookColour[] options, string id)
    {
        foreach (LookColour c in options)
            if (c.id == id)
                return c;
        return options.Length > 0 ? options[0] : new LookColour();
    }

    static LookModel Find(LookModel[] options, string id)
    {
        foreach (LookModel m in options)
            if (m.id == id)
                return m;
        return options.Length > 0 ? options[0] : new LookModel();
    }

    static LookModel Show(LookModel[] options, string id)
    {
        LookModel picked = Find(options, id);
        foreach (LookModel m in options)
            if (m.model != null)
                m.model.SetActive(m == picked);
        return picked;
    }

    void Tint(Material original, Color colour)
    {
        if (original == null)
            return;
        if (!copies.TryGetValue(original, out Material copy))
        {
            copy = new Material(original);
            copies[original] = copy;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == original)
                    {
                        mats[i] = copy;
                        changed = true;
                    }
                if (changed)
                    r.sharedMaterials = mats;
            }
        }
        copy.color = colour;
    }
}
