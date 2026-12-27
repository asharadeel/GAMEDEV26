// ============================================================
// Title:       AchievementData
// Version:     1.1
// Written by:  Davud Jabiyev
// Updated by:  Davud Jabiyev (v1.1: weapon mastery stats)
//              ai use: claude opus 5.6 (claude code) wrote the two mastery stat lines, owner Davud Jabiyev
// Description: One achievement: a name, a description and a goal.
//              The goal is reached when the matching stat
//              (AchievementStat) gets to goal or higher.
// ============================================================

// A stat that we track
public enum AchievementStat
{
    MobsKilled,         // mobs the player killed
    ItemsPickedUp,      // loot picked up from the ground
    ItemsConsumed,      // anything eaten or drunk
    DrinksConsumed,     // only drinks consumed
    FoodEaten,          // only food consumed
    DropsMissed,        // tries to pick up with a full inventory
    BossesKilled,       // bosses the player defeated
    MasteryLevels,      // mastery levels foreach weapon
    WeaponsMastered     // weapons at max level mastery
}

// An achievement entry
public class AchievementData
{
    public string id;                    // unique name
    public string title;                 // user facing, e.g. "First Blood"
    public string description;           // e.g. "Kill 1 mob"
    public AchievementStat stat;         // which stat this watches
    public int goal;                     // count needed to unlock

    public AchievementData(string id, string title, string description, AchievementStat stat, int goal)
    {
        this.id = id;
        this.title = title;
        this.description = description;
        this.stat = stat;
        this.goal = goal;
    }
}
