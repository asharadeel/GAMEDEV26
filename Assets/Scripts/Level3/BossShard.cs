// ============================================================
// Title:       BossShard
// Version:     1.0
// Written by:  cthullu96
// Description: the shard the desert boss drops. it rises out of the
//              sand where he fell. walk onto it to get the level 3
//              shard, which opens the level 3 portal in the hub.
// ============================================================

using System.Collections;
using UnityEngine;

public class BossShard : MonoBehaviour
{
    public float pickupRadius = 2.2f;
    public float riseTime = 1.6f;
    public float spinSpeed = 70f;
    public float hover = 0.6f;           //how high it floats
    public Color glow = new Color(0.72f, 0.35f, 1f);

    public bool Collected { get; private set; }
    public static BossShard Current { get; private set; }

    private Transform model;
    private Light shine;
    private Transform player;
    private bool risen;

    //makes the shard at position (uses a purple block if there's no model)
    public static BossShard Spawn(GameObject modelPrefab, Vector3 position)
    {
        if (Current != null)
            Destroy(Current.gameObject);

        GameObject root = new GameObject("Level 3 Shard");
        root.transform.position = position;
        BossShard shard = root.AddComponent<BossShard>();

        GameObject m;
        if (modelPrefab != null)
            m = Instantiate(modelPrefab, root.transform);
        else
        {
            m = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(m.GetComponent<Collider>());
            m.transform.SetParent(root.transform, false);
            m.transform.localScale = new Vector3(0.5f, 1.6f, 0.5f);
            m.transform.localRotation = Quaternion.Euler(0f, 45f, 20f);
            Renderer r = m.GetComponent<Renderer>();
            r.material.color = shard.glow;
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", shard.glow * 1.5f);
        }
        m.name = "Model";
        foreach (Collider c in m.GetComponentsInChildren<Collider>())
            c.enabled = false;
        shard.model = m.transform;
        Current = shard;
        return shard;
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;

        GameObject l = new GameObject("Glow");
        l.transform.SetParent(transform, false);
        l.transform.localPosition = Vector3.up * 1.4f;
        shine = l.AddComponent<Light>();
        shine.type = LightType.Point;
        shine.color = glow;
        shine.range = 7f;
        shine.intensity = 0f;
        shine.renderMode = LightRenderMode.ForcePixel;

        StartCoroutine(Rise());
    }

    //rises out of the sand
    IEnumerator Rise()
    {
        Level3Effects.Burst(Level3Effects.BurstKind.Sand, transform.position + Vector3.up * 0.2f);
        PlayerController.Shake(0.15f, 0.5f);
        float t = 0f;
        while (t < riseTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / riseTime);
            float ease = 1f - (1f - k) * (1f - k);
            model.localPosition = Vector3.up * Mathf.Lerp(-1.8f, hover, ease);
            shine.intensity = 2.5f * ease;
            yield return null;
        }
        Level3Effects.Burst(Level3Effects.BurstKind.Coins, transform.position + Vector3.up * (hover + 0.8f));
        risen = true;
    }

    void Update()
    {
        if (Collected || model == null)
            return;

        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        if (risen)
        {
            model.localPosition = Vector3.up * (hover + Mathf.Sin(Time.time * 2f) * 0.2f);
            shine.intensity = 2.2f + Mathf.Sin(Time.time * 3f) * 0.4f;
        }

        if (!risen || player == null)
            return;
        Vector3 d = player.position - transform.position;
        if (new Vector2(d.x, d.z).magnitude <= pickupRadius && Mathf.Abs(d.y) < 3f)
            Collect();
    }

    public void Collect()
    {
        if (Collected)
            return;
        Collected = true;

        PlayerProfile p = ProfileManager.Profile;
        string message;
        if (p != null && !p.Portal3Open)
        {
            p.HasLevel3Shard = true;
            ProfileManager.Save();
            message = "Level 3 shard! The Level 3 portal in the Hub can open now";
        }
        else
            message = "Level 3 shard! (the Level 3 portal is already open)";

        FloatingText.Show(transform.position + Vector3.up * 2f, "Level 3 shard!");
        Level3Manager.Banner(message);
        Level3Effects.Burst(Level3Effects.BurstKind.Coins, model.position);
        model.gameObject.SetActive(false);
        if (shine != null)
            shine.enabled = false;
    }
}
