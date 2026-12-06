// ============================================================
// Title:       DungeonChest
// Version:     1.0
// Written by:  cthullu96
// Description: a chest that opens when the player walks up to it.
//              the lid swings open, gold sparkles burst out and
//              the player gets coins (saved straight away). opens
//              once each time the scene loads.
// ============================================================

using UnityEngine;

public class DungeonChest : MonoBehaviour
{
    public Transform lid;               //pivots on its back edge
    public float openRadius = 2f;
    public float openAngle = -75f;      //how far the lid tips back
    public int coins = 50;
    public Light glow;                  //optional, brightens when it opens

    private bool opened;
    private float openT;
    private Transform player;
    private Quaternion closedRotation;
    private Quaternion openRotation;

    //STARTING PROCEDURES
    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
        if (lid != null)
        {
            closedRotation = lid.localRotation;
            openRotation = closedRotation * Quaternion.Euler(openAngle, 0f, 0f);
        }
    }

    //LISTENERS
    void Update()
    {
        if (!opened && player != null)
        {
            Vector3 d = player.position - transform.position;
            float height = d.y;
            d.y = 0f;
            if (d.magnitude <= openRadius && Mathf.Abs(height) < 1.5f)
                Open();
        }

        if (opened && openT < 1f)
        {
            openT = Mathf.Min(1f, openT + Time.deltaTime * 2.5f);
            float k = 1f - (1f - openT) * (1f - openT);   //quick then eases to a stop
            if (lid != null)
                lid.localRotation = Quaternion.Slerp(closedRotation, openRotation, k);
            if (glow != null)
                glow.intensity = Mathf.Lerp(glow.intensity, 2.5f, k);
        }
    }

    //OPEN
    public void Open()
    {
        if (opened)
            return;
        opened = true;

        if (ProfileManager.HasProfile)
        {
            ProfileManager.Profile.Coins += coins;
            ProfileManager.Save();
        }
        FloatingText.Show(transform.position + Vector3.up * 1.2f, "+" + coins + " coins");
        Level3Effects.Burst(Level3Effects.BurstKind.Coins, transform.position + Vector3.up * 0.8f);
    }
}
