// ============================================================
// Title:       AchievementPanel
// Version:     1.1
// Written by:  Davud Jabiyev
// Updated by:  cthullu96 (v1.1: input system package)
//              ai use: input system change written with claude (anthropic), owner cthullu96
// Description: A list of all achievements. J opens and closes it.
//              Each row shows [x] when unlocked and the progress,
//              e.g. "[ ] Slayer - Kill 10 mobs (7/10)".
// ============================================================

using UnityEngine;
using UnityEngine.UI;

public class AchievementPanel : MonoBehaviour
{
    public GameObject panel;             // the UI panel to show / hide
    public Text[] rows;                  // UI Text instances, one per achievement, in order
    
    // Future TODO: Event driven instead of hooking into Update()

    void Start()
    {
        // Make sure the list of all achievements is filled
        AchievementManager.Add(AchievementStat.MobsKilled, 0);

        // Start game with panel closed
        if (panel != null) {
            panel.SetActive(false);
        }
    }

    void Update()
    {
        // Open / Close toggle panel with the key
        if (GameInput.Achievements.WasPressedThisFrame() && panel != null) {
            panel.SetActive(!panel.activeSelf);
        }

        // Only update the text while it is visible
        if (panel != null && panel.activeSelf) {
            RefreshRows();
        }
    }

    void RefreshRows()
    {
        // Foreach row (UI Text instance)
        for (int i = 0; i < rows.Length; i++)
        {
            // Get achievement data by index
            AchievementData a = AchievementManager.All[i];
            bool done = AchievementManager.IsUnlocked(a.id);

            // Extract progress, but never more than the goal
            int count = AchievementManager.GetCount(a.stat);
            if (count > a.goal) {
                count = a.goal;
            }

            // "Render" Text
            string box = "[-]";
            if (done) {
                box = "[x]";
            }
            rows[i].text = box + " " + a.title + " - " + a.description + " " + Bar(count, a.goal) + " " + count + "/" + a.goal;
            rows[i].color = done ? Color.yellow : Color.white;
        }
    }

    // Progress bar, e.g. Bar(7, 10) = "[#######---]"
    string Bar(int count, int goal)
    {
        int length = 10;    // number of characters in a full bar
        int filled = Mathf.RoundToInt((float)count / goal * length);
        return "[" + new string('#', filled) + new string('-', length - filled) + "]";
    }
}
