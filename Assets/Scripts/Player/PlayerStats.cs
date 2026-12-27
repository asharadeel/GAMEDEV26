// ============================================================
// Title:       PlayerStats
// Version:     2.1
// Written by:  Ashar
// Updated by:  Davud Jabiyev (v1.4: counts eating and drinking for achievements)
//              Ashar (v1.5: armour takes damage before health, v1.6: +1 health a second while hunger is above 90,
//              v1.7: dying shows the death screen and keeps what was picked up)
//              Ashar (v1.8: invincible flag for the admin panel)
//              cthullu96 (v1.9: can't be hurt while dodging, set by the dash in PlayerController)
//              Ashar (v2.0: health, stamina, food and thirst are full again at the start of every level)
//              Davud Jabiyev (v2.1: blocking cuts damage before armour and pauses stamina regen, see PlayerDefend)
//              ai use: claude opus 5.6 (claude code) used for planning, small code examples and debugging, owner Davud Jabiyev
// Description: Survival: hunger, thirst, stamina, health and death.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

//goes on the Player. all stats go 0-100
public class PlayerStats : MonoBehaviour
{
    [Header("Hunger / Thirst")]
    public float hungerDropEvery = 5f;   //seconds per -1
    public float thirstDropEvery = 5f;   //seconds per -1
    public float lowLevel = 25f;         //at or below this, health drops

    [Header("Health")]
    public float healthDropEvery = 8f;   //seconds per -1 while hungry/thirsty
    public float wellFedLevel = 90f;     //hunger above this regens health
    public float regenEvery = 1f;        //seconds per +1 health while well fed

    [Header("Stamina (per second)")]
    public float sprintCost = 20f;
    public float staminaRegen = 15f;

    [Header("Live profile (read/edit while playing)")]
    [SerializeField] private PlayerProfile profile;

    public PlayerProfile Profile
    {
        get { return profile; }
    }

    public bool IsSprinting { get; set; }

    //no damage taken while true (set by the admin panel, testing only)
    [HideInInspector] public bool invincible;
    [HideInInspector] public float dodgeUntil;  //dashing: hits before this time miss

    //every level starts with full health, stamina, food and thirst (not the Hub or Main Menu). admin panel can switch it off
    public static bool refillOnLevelStart = true;

    //timers
    private float hungerTimer;
    private float thirstTimer;
    private float healthTimer;
    private float regenTimer;
    private PlayerArmor armor;
    private PlayerDefend defend;
    private bool dead;

    //STARTING PROCEDURES
    void Awake()
    {
        profile = ProfileManager.Profile;   //same object, shown for the Inspector

        string scene = SceneManager.GetActiveScene().name;
        if (refillOnLevelStart && profile != null && scene != "Hub" && scene != "Main Menu")
            profile.RefillAll();

        armor = GetComponent<PlayerArmor>();
        if (armor == null)
            armor = gameObject.AddComponent<PlayerArmor>();
            
        defend = GetComponent<PlayerDefend>();
        if (defend == null)
            defend = gameObject.AddComponent<PlayerDefend>();
    }

    //SURVIVAL
    void Update()
    {
        if (dead)
            return;

        float dt = Time.deltaTime;

        if (Tick(ref hungerTimer, hungerDropEvery))
            profile.Hunger -= 1f;
        if (Tick(ref thirstTimer, thirstDropEvery))
            profile.Thirst -= 1f;

        bool low = profile.Hunger <= lowLevel || profile.Thirst <= lowLevel;
        if (!low)
            healthTimer = 0f; //restart once fed/watered
        else if (Tick(ref healthTimer, healthDropEvery))
            profile.Health -= 1f;

        //well fed: +1 health a second
        if (profile.Hunger <= wellFedLevel)
            regenTimer = 0f;
        else if (Tick(ref regenTimer, regenEvery))
            profile.Health += 1f;

        if (IsSprinting)
            profile.Stamina -= sprintCost * dt;
        else if (!defend.IsBlocking)
            profile.Stamina += staminaRegen * dt;

        if (profile.Health <= 0f)
            Die();
    }

    //true (and resets) each time it passes the interval
    bool Tick(ref float timer, float interval)
    {
        timer += Time.deltaTime;
        if (timer < interval)
            return false;

        timer -= interval;
        return true;
    }

    //DAMAGE AND ITEMS
    //called via Damage.Hit / SendMessage
    public void TakeDamage(float amount)
    {
        if (invincible)
            return;
        if (Time.time < dodgeUntil)
        {
            FloatingText.Show(transform.position + Vector3.up * 0.5f, "Dodged!");
            return;
        }
        amount = armor.Absorb( defend.ReduceDamage(amount) ); // defend key first, then shield, the rest hits health
        profile.Health -= amount;
    }

    public void Consume(ConsumableData item)
    {
        profile.Hunger += item.hunger;
        profile.Thirst += item.thirst;
        profile.Stamina += item.stamina;
        profile.Health += item.health;

        //achievements
        AchievementManager.Add(AchievementStat.ItemsConsumed, 1);
        if (item.thirst > 0)
            AchievementManager.Add(AchievementStat.DrinksConsumed, 1);
        if (item.hunger > 0)
            AchievementManager.Add(AchievementStat.FoodEaten, 1);
    }

    //DEATH AND SAVING
    void Die()
    {
        Debug.Log("Player died");
        dead = true;
        profile.RefillAll();     //stats back to full, everything picked up stays
        ProfileManager.Save();

        if (DeathScreen.Instance != null)
            DeathScreen.Instance.Show();
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    //save when leaving the scene too
    void OnDestroy()
    {
        ProfileManager.Save();
    }

    //TESTING
    [ContextMenu("Save Now")]
    void SaveNow()
    {
        ProfileManager.Save();
        Debug.Log("Saved the profile.");
    }

    [ContextMenu("Delete Save")]
    void DeleteSave()
    {
        ProfileManager.Delete();
        profile = ProfileManager.Profile;
        Debug.Log("Deleted the save.");
    }
}
