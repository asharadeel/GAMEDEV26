// ============================================================
// Title:       WeaponMastery
// Version:     1.1
// Written by:  Davud Jabiyev
//              ai use: claude opus 5.6 (claude code) used for planning, a code outline to fill in and debugging, owner Davud Jabiyev
// Description: Weapons get better the more they're used. Every kill
//              gives 1 xp to the weapon in use, and enough xp raises
//              its mastery level and counts towards achievements.
//              DamageMultiplier gives the damage
//              bonus for that level. The xp is saved in PlayerProfile.
//              Separate from the upgrades bought with coins.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class WeaponMastery
{
    const int KillsPerLevel = 10;
    const int MaxLevel = 5;
    const float DamagePerLevel = 0.05f; // 5%
    
    public static int LevelFor(string weaponId)
    {
        int xp = ProfileManager.Profile.GetMasteryXP(weaponId);
        return Mathf.Min(MaxLevel, xp / KillsPerLevel);
    }
    
    public static float DamageMultiplier(string weaponId)
    {
        return 1 + (DamagePerLevel * LevelFor(weaponId));
    }
    
    // id of the weapon in use
    static string CurrentWeapon()
    {
        PlayerProfile p = ProfileManager.Profile;
        if (p.SelectedWeapon == 0) {
            return p.EquippedShooter;  // gun
        }
        return p.EquippedMelee;  // melee
    }
    
    // called when a mob dies
    public static void AddKill(Vector3 position)
    {
        string weapon = CurrentWeapon();
        int before = LevelFor(weapon);
        
        // Add 1 kill/xp
        ProfileManager.Profile.AddMasteryXP(weapon, 1);
        int after = LevelFor(weapon);
        
        // show level up message if leveled up
        if (after > before)
        {
            FloatingText.Show(position, "Weapon mastery "+after+"!");
            
            // increment mastery achievements
            AchievementManager.Add(AchievementStat.MasteryLevels, 1);
            if (after == MaxLevel)
            {
                AchievementManager.Add(AchievementStat.WeaponsMastered, 1);
            }
        }
    }
}
