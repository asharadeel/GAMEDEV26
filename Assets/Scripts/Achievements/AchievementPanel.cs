// ============================================================
// Title:       AchievementPanel
// Version:     1.2
// Written by:  Davud Jabiyev
// Updated by:  cthullu96 (v1.1: input system package)
//              ai use: input system change written with claude (anthropic), owner cthullu96
//              Davud Jabiyev (v1.2: makes a row for every achievement)
//              ai use: claude opus 5.6 (claude code) used for planning, small code examples and tidying up, owner Davud Jabiyev
// Description: A list of all achievements. J opens and closes it.
//              Each row shows [x] when unlocked and the progress,
//              e.g. "[ ] Slayer - Kill 10 mobs (7/10)".
//              Copies the first row until every achievement has one.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AchievementPanel : MonoBehaviour
{
    public GameObject panel;             // the UI panel to show / hide
    public Text[] rows;                  // the rows already in the scene
    public int fontSize = 20;

    private List<Text> allRows;          // scene rows + copies, one per achievement, in order

    // Future TODO: Event driven instead of hooking into Update()

    void Start()
    {
        // Make sure the list of all achievements is filled
        AchievementManager.Add(AchievementStat.MobsKilled, 0);

        // Add the missing rows (cloning an existing ui row)
        allRows = new List<Text>(rows);
        while (allRows.Count < AchievementManager.All.Count) {
            Text clone = Instantiate(rows[0], rows[0].transform.parent);
            allRows.Add(clone);
        }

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
        for (int i = 0; i < allRows.Count; i++)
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
            allRows[i].text = box + " " + a.title + " - " + a.description + " " + Bar(count, a.goal) + " " + count + "/" + a.goal;
            allRows[i].color = done ? Color.yellow : Color.white;
            allRows[i].fontSize = fontSize;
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
