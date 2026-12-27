// ============================================================
// Title:       PlayerDefend
// Version:     1.1
// Written by:  Davud Jabiyev
//              ai use: claude opus 5.6 (claude code) used for planning, small code examples and debugging, owner Davud Jabiyev
// Description: Hold C (or the left trigger) to block. Blocking cuts
//              the damage taken, slows movement and uses up stamina,
//              and ends when the key is let go or stamina runs out.
//              PlayerStats adds this to the player by itself.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerDefend : MonoBehaviour
{
    public bool IsBlocking { get; private set; }
    public float damageMultiplier = 0.3f;
    public int staminaPerSecond = 20;
    public float moveMultiplier = 0.5f; // speed multiplier while blocking
    private PlayerStats stats;
    
    
    // Start is called before the first frame update
    void Start()
    {
        // getting stats for stamina
        stats = GetComponent<PlayerStats>();
    }

    // Update is called once per frame
    void Update()
    {
        if (GameInput.Defend.WasPressedThisFrame()) {
            IsBlocking = true;
        }
        
        if (!GameInput.Defend.IsPressed() || stats.Profile.Stamina <= 0) {
            IsBlocking = false;
        }
        
        if (IsBlocking) {
            stats.Profile.Stamina -= staminaPerSecond * Time.deltaTime;
        }
    }
    
    // Damage we take from damage given
    public float ReduceDamage(float damage) {
        if (IsBlocking) {
            return damageMultiplier*damage;
        }
        return damage;
    }
}
