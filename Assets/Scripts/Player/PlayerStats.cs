// ============================================================
// Title:       PlayerStats
// Version:     2.2
// Written by:  Ashar
// Updated by:  Davud Jabiyev (v1.4: counts eating and drinking for achievements)
//              Ashar (v1.5: armour takes damage before health, v1.6: +1 health a second while hunger is above 90,
//              v1.7: dying shows the death screen and keeps what was picked up)
//              Ashar (v1.8: invincible flag for the admin panel)
//              cthullu96 (v1.9: can't be hurt while dodging, set by the dash in PlayerController)
//              Ashar (v2.0: health, stamina, food and thirst are full again at the start of every level)
//              cthullu96 (v2.1: faster food and thirst, stamina and powers use them up,
//              empty bars hurt you)
//              Davud Jabiyev (v2.2: blocking cuts damage before armour and pauses stamina regen, see PlayerDefend)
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
    public float hungerDropEvery = 2.5f; //seconds per -1
    public float thirstDropEvery = 2f;   //seconds per -1
    public float lowLevel = 25f;         //at or below this, health drops
    public float hungerPerStamina = 0.04f;   //food lost per stamina used
    public float thirstPerStamina = 0.06f;   //thirst lost per stamina used
    public float powerHunger = 3f;       //food lost per power used
    public float powerThirst = 2f;       //thirst lost per power used

    //thirst drains this much faster in hot places (the desert)
    public static float thirstMultiplier = 1f;

    [Header("Health")]
    public float healthDropEvery = 2f;   //seconds per -1 while hungry/thirsty
    public float starveDamage = 3f;      //health lost per hit, per empty bar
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
    private float lastStamina;
    private bool warnedHunger, warnedThirst;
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

        thirstMultiplier = 1f;
        if (profile != null)
            lastStamina = profile.Stamina;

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
        if (Tick(ref thirstTimer, thirstDropEvery / Mathf.Max(0.1f, thirstMultiplier)))
            profile.Thirst -= 1f;

        //empty bars hurt until you eat or drink
        int empty = (profile.Hunger <= 0f ? 1 : 0) + (profile.Thirst <= 0f ? 1 : 0);
        if (empty == 0)
            healthTimer = 0f; //restart once fed/watered
        else if (Tick(ref healthTimer, healthDropEvery) && !invincible)
        {
            profile.Health -= starveDamage * empty;
            FloatingText.Show(transform.position + Vector3.up, profile.Hunger <= 0f && profile.Thirst <= 0f ? "Starving and dehydrated!" : profile.Hunger <= 0f ? "Starving!" : "Dehydrated!");
        }
        Warn(ref warnedHunger, profile.Hunger, "Hungry! Eat something (4-9)");
        Warn(ref warnedThirst, profile.Thirst, "Thirsty! Drink something (4-9)");

        //well fed: +1 health a second
        if (profile.Hunger <= wellFedLevel || profile.Thirst <= lowLevel)
            regenTimer = 0f;
        else if (Tick(ref regenTimer, regenEvery))
            profile.Health += 1f;

        //stamina used this frame (dashing and sprinting)
        float used = Mathf.Max(0f, lastStamina - profile.Stamina);
        float before = profile.Stamina;
        if (IsSprinting)
            profile.Stamina -= sprintCost * dt;
        else if (!defend.IsBlocking)
            profile.Stamina += staminaRegen * dt;
        used += Mathf.Max(0f, before - profile.Stamina);
        lastStamina = profile.Stamina;
        if (used > 0f)
        {
            profile.Hunger -= used * hungerPerStamina;
            profile.Thirst -= used * thirstPerStamina * thirstMultiplier;
        }

        if (profile.Health <= 0f)
            Die();
    }

    //message once when a bar gets low
    void Warn(ref bool warned, float value, string message)
    {
        if (value > lowLevel)
            warned = false;
        else if (!warned)
        {
            warned = true;
            FloatingText.Show(transform.position + Vector3.up * 1.2f, message);
        }
    }

    //using a power costs food and thirst
    public void UsedPower()
    {
        profile.Hunger -= powerHunger;
        profile.Thirst -= powerThirst * thirstMultiplier;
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
        lastStamina = profile.Stamina;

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
