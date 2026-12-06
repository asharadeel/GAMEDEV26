// ============================================================
// Title:       SandTrap
// Version:     1.0
// Written by:  cthullu96
// Description: the treasure in the desert is bait. walk up to it
//              and the sand opens into a spinning pit, the screen
//              shakes, the player and the treasure sink, the
//              screen fills with sand and the player wakes up in
//              the dungeon (Level3Manager.EnterDungeon).
//              the player can't move while it happens.
//              the sequence runs on the manager, because the
//              desert (and this object) is switched off half way.
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SandTrap : MonoBehaviour
{
    public static bool Sinking { get; private set; }

    [Header("Parts")]
    public Transform treasure;      //sinks with the player
    public Transform vortex;        //flat swirl that grows and spins under the player

    [Header("Timing")]
    public float triggerRadius = 2.6f;
    public float sinkTime = 2.4f;   //seconds from the sand opening to the screen being covered
    public float sinkDepth = 2.6f;
    public float holdTime = 0.7f;   //seconds the screen stays covered
    public float revealTime = 1.4f;

    [Header("Look")]
    public float vortexSize = 7f;
    public float vortexSpin = 220f; //degrees a second
    public float shake = 0.35f;
    public Color sandColour = new Color(0.86f, 0.71f, 0.47f);
    public string swallowedText = "The sand swallows you...";

    private bool sprung;
    private Transform player;
    private Vector3 treasureStart;

    //STARTING PROCEDURES
    //awake, so the treasure's spot is known before the manager's Start resets the trap
    void Awake()
    {
        if (treasure != null)
            treasureStart = treasure.localPosition;
        if (vortex != null)
            vortex.gameObject.SetActive(false);
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
    }

    //LISTENERS
    void Update()
    {
        if (sprung || player == null)
            return;
        if (Level3Manager.Instance == null || Level3Manager.Instance.InDungeon)
            return;

        Vector3 d = player.position - transform.position;
        d.y = 0f;
        if (d.magnitude <= triggerRadius && Mathf.Abs(player.position.y - transform.position.y) < 3f)
            Spring();
    }

    //TRAP
    public void Spring()
    {
        if (sprung || Level3Manager.Instance == null)
            return;
        sprung = true;
        Level3Manager.Instance.StartCoroutine(Sequence());
    }

    //puts the treasure back so it can go off again (admin panel, or coming back to the desert)
    public void ResetTrap()
    {
        sprung = false;
        if (treasure != null)
            treasure.localPosition = treasureStart;
        if (vortex != null)
            vortex.gameObject.SetActive(false);
    }

    IEnumerator Sequence()
    {
        Sinking = true;
        Level3Manager manager = Level3Manager.Instance;

        //freeze the player, the camera stops following so it watches them go under
        PlayerController controller = player.GetComponent<PlayerController>();
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (controller != null)
            controller.enabled = false;
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Camera cam = Camera.main;
        Vector3 camStart = cam != null ? cam.transform.position : Vector3.zero;
        Vector3 playerStart = player.position;
        Vector3 centre = transform.position;
        centre.y = playerStart.y;

        Level3Effects.Burst(Level3Effects.BurstKind.Sand, transform.position + Vector3.up * 0.2f);
        if (vortex != null)
        {
            vortex.gameObject.SetActive(true);
            vortex.localScale = new Vector3(0f, vortex.localScale.y, 0f);
        }

        Image fade = null;
        Text fadeText = null;
        float t = 0f;
        while (t < sinkTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / sinkTime);
            float eased = k * k;   //slow at first, then pulled under

            //the pit opens and spins
            if (vortex != null)
            {
                float size = vortexSize * Mathf.Clamp01(t / 0.6f);
                vortex.localScale = new Vector3(size, vortex.localScale.y, size);
                vortex.Rotate(0f, vortexSpin * Time.deltaTime, 0f, Space.World);
            }

            //dragged to the middle and down
            player.position = Vector3.Lerp(playerStart, centre, Mathf.Clamp01(k * 2f)) + Vector3.down * sinkDepth * eased;
            if (treasure != null)
                treasure.localPosition = treasureStart + Vector3.down * sinkDepth * Mathf.Clamp01(k * 1.4f);

            //shake, harder as it goes
            if (cam != null)
                cam.transform.position = camStart + Random.insideUnitSphere * shake * (0.3f + k);

            //sand covers the screen over the last second
            float cover = Mathf.Clamp01((t - (sinkTime - 1f)) / 1f);
            if (cover > 0f && fade == null)
            {
                fade = ScreenMessage.MakeFade("SandFade", new Color(sandColour.r, sandColour.g, sandColour.b, 0f));
                fadeText = ScreenMessage.MakeText("SandFadeText", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 120f), 40);
                if (fadeText != null)
                {
                    fadeText.text = swallowedText;
                    fadeText.transform.SetAsLastSibling();
                }
            }
            SetAlpha(fade, fadeText, cover);
            yield return null;
        }

        SetAlpha(fade, fadeText, 1f);
        if (cam != null)
            cam.transform.position = camStart;
        yield return new WaitForSeconds(holdTime);

        //down in the dungeon, give control back
        manager.EnterDungeon(true);
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.velocity = Vector3.down * 2f;
        }
        if (controller != null)
            controller.enabled = true;

        //sand clears
        t = 0f;
        while (t < revealTime)
        {
            t += Time.deltaTime;
            SetAlpha(fade, fadeText, 1f - t / revealTime);
            yield return null;
        }

        if (fade != null)
            Destroy(fade.gameObject);
        if (fadeText != null)
            Destroy(fadeText.gameObject);
        Sinking = false;
    }

    void SetAlpha(Image fade, Text text, float a)
    {
        if (fade != null)
        {
            Color c = fade.color;
            c.a = a;
            fade.color = c;
        }
        if (text != null)
        {
            Color c = text.color;
            c.a = a;
            text.color = c;
        }
    }

    //the trap's reach, shown when it's selected in the editor
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, triggerRadius);
    }
}
