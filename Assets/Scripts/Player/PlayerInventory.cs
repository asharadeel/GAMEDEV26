// ============================================================
// Title:       PlayerInventory
// Version:     1.8
// Written by:  Ashar
// Updated by:  Ali (v1.4: 3rd label shows the Q / E abilities)
//              cthullu96 (v1.5: input system package)
//              ai use: input system change written with claude (anthropic), owner cthullu96
//              Ashar (v1.6: the 0 slot shows the worn armour and can't be used)
//              cthullu96 (v1.7: the inventory bar is always on screen, I no longer hides it)
//              cthullu96 (v1.8: i or the bag button opens the bag in levels)
// Description: 10-slot inventory, always on screen, 4-9 to eat/drink,
//              0 shows the worn armour (not usable).
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//goes on the Player. weapon keys are handled by PlayerCombat
[RequireComponent(typeof(PlayerStats))]
public class PlayerInventory : MonoBehaviour
{
    //interface
    public GameObject inventoryPanel;
    public Text[] slotLabels = new Text[10];   //order 1,2,3,4,5,6,7,8,9,0

    private PlayerStats stats;

    //STARTING PROCEDURES
    void Start()
    {
        stats = GetComponent<PlayerStats>();

        //playtesters wanted to always see what they're carrying
        if (inventoryPanel != null)
            inventoryPanel.SetActive(true);

        //the bag, only in levels
        LevelBag.Create(this);
    }

    //LISTENERS
    void Update()
    {
        for (int i = 0; i < GameInput.UseSlot.Length && !PlayerController.uiEnabled; i++)
        {
            if (GameInput.UseSlot[i].WasPressedThisFrame())
                UseSlot(i);
        }

        if (inventoryPanel != null && inventoryPanel.activeSelf)
            RefreshLabels();
    }

    //USE ITEMS
    public void UseSlot(int index)
    {
        string id = stats.Profile.GetSlot(index);
        if (string.IsNullOrEmpty(id))
            return;

        ConsumableData item = ItemDatabase.Instance.Get<ConsumableData>(id);
        if (item == null)
            return;

        stats.Consume(item);
        stats.Profile.SetSlot(index, "");
        Debug.Log("Used an item.");
    }

    //INTERFACE
    void RefreshLabels()
    {
        PlayerProfile p = stats.Profile;
        ItemDatabase db = ItemDatabase.Instance;

        string shooter = NameOf(db.Get<ShooterData>(p.EquippedShooter));
        string lazer = NameOf(PlayerCombat.GetLazer(db.Get<ShooterData>(p.EquippedShooter)));
        SetLabel(0, "1", shooter + " - " + lazer, p.SelectedWeapon == 0);
        SetLabel(1, "2", NameOf(db.Get<MeleeData>(p.EquippedMelee)), p.SelectedWeapon == 1);
        SetLabel(2, "Q / E", NameOf(db.Get<AbilityData>(p.GetAbility(0))) + " / " + NameOf(db.Get<AbilityData>(p.GetAbility(1))), false);

        //food/drink slots 4-9
        for (int i = 0; i < PlayerProfile.MaxInventorySlots; i++)
            SetLabel(i + 3, (i + 4).ToString(), NameOf(db.Get<ConsumableData>(p.GetSlot(i))), false);

        //0 = armour slot
        ArmorData armor = ProfileManager.GetEquippedArmor();
        string worn = armor != null && p.GetArmorCount(armor.id) > 0 ? armor.displayName + " x" + p.GetArmorCount(armor.id) : "No armor";
        SetLabel(PlayerProfile.MaxInventorySlots + 3, "0", worn, false);
    }

    void SetLabel(int index, string key, string itemName, bool selected)
    {
        if (index >= slotLabels.Length || slotLabels[index] == null)
            return;

        slotLabels[index].text = key + "\n" + itemName;
        slotLabels[index].color = selected ? Color.yellow : Color.white;
    }

    string NameOf(ItemData item)
    {
        return item != null ? item.displayName : "";
    }
}
