// ============================================================
// Title:       HideUIToggle
// Version:     1.0
// Written by:  Ashar
// Description: Press H (GameInput.HideUI) to hide and show UI.
//              Goes on a menu's container (always on) and switches
//              its Targets (normally the menu's Frame) off and on.
//              Used by the testZone scene's prefab list.
// ============================================================

using UnityEngine;

public class HideUIToggle : MonoBehaviour
{
    public GameObject[] targets;          // what H hides and shows (the Frames)

    public static bool shown = true;      // admin panel can flip this too

    void Update()
    {
        if (GameInput.HideUI.WasPressedThisFrame())
            shown = !shown;

        foreach (GameObject t in targets)
            if (t != null && t.activeSelf != shown)
                t.SetActive(shown);
    }
}
