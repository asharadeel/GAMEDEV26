// ============================================================
// Title:       OverlayUI
// Version:     1.1
// Written by:  Ashar
// Updated by:  Ali (v1.1: menus opened by walking onto a circle let you walk off again)
// Description: Put on a menu's Frame. While the Frame is showing,
//              PlayerController.uiEnabled is true and the player
//              can't move, jump, attack, eat, rotate or zoom the
//              camera (so scrolling a menu doesn't zoom the camera).
//              Counts open overlays, so two menus open at once works.
//              Menus opened by a RadiusUI circle are "walk away" menus:
//              WASD still moves the player, so they can walk off the
//              circle, which closes the menu.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OverlayUI : MonoBehaviour
{
    [Tooltip("Set by RadiusUI: the player can still walk while this is open")]
    public bool walkAway;

    private static int openCount;       // how many overlays are showing right now
    private static int blockingCount;   // how many of them stop the player walking
    private bool countedBlocking;

    // true while a menu that isn't a walk away menu is open
    public static bool BlocksMovement
    {
        get { return blockingCount > 0; }
    }

    //OVERLAY COUNT
    void OnEnable()
    {
        openCount++;
        countedBlocking = !walkAway;
        if (countedBlocking)
            blockingCount++;
        PlayerController.uiEnabled = true;
    }

    void OnDisable()
    {
        openCount = Mathf.Max(0, openCount - 1);
        if (countedBlocking)
            blockingCount = Mathf.Max(0, blockingCount - 1);
        countedBlocking = false;
        PlayerController.uiEnabled = openCount > 0;
    }
}
