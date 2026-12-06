// ============================================================
// Title:       KeySlot
// Version:     1.0
// Written by:  cthullu96
// Description: a keyhole pedestal next to a DungeonDoor. walk up
//              to it while carrying a key and the key goes in
//              (shows the key model, lights up). the door opens
//              when all of its slots are filled, so keys can go in
//              one at a time or both at once, any order.
// ============================================================

using UnityEngine;

public class KeySlot : MonoBehaviour
{
    public GameObject keyModel;         //hidden until a key is placed
    public Light glow;
    public float radius = 2.2f;
    public float filledIntensity = 2.5f;

    public bool Filled { get; private set; }

    private Transform player;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
        if (keyModel != null)
            keyModel.SetActive(false);
    }

    void Update()
    {
        if (Filled || player == null)
            return;

        Vector3 d = player.position - transform.position;
        float height = Mathf.Abs(d.y);
        d.y = 0f;
        if (d.magnitude <= radius && height < 2.5f && DungeonKeys.Take())
            Fill();
    }

    public void Fill()
    {
        Filled = true;
        if (keyModel != null)
            keyModel.SetActive(true);
        if (glow != null)
            glow.intensity = filledIntensity;
        FloatingText.Show(transform.position + Vector3.up * 1.5f, "Key placed");
        Level3Effects.Burst(Level3Effects.BurstKind.Coins, transform.position + Vector3.up * 1.2f);
    }
}
