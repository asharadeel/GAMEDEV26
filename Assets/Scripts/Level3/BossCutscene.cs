// ============================================================
// Title:       BossCutscene
// Version:     1.1
// Written by:  cthullu96
// Updated by:  Ashar (beating the boss saves Level 2 as finished, for the white hub portal)
//              cthullu96 (v1.1: the boss drops the level 3 shard)
// Description: the boss room's opening scene and what happens after
//              the fight. walk into the room and:
//              1. bars rise behind you, you can't move, the camera
//                 pulls back to show the throne
//              2. the "king" on the throne (Sobekhet) talks, stands
//                 up and walks down towards you, still talking
//              3. mid sentence the torches gutter, a sand pit opens
//                 behind him and the real boss rises out of it
//              4. it dashes straight through him in slow motion, red
//                 slash, flash, the king is cut in half and crumbles
//                 into sand
//              5. it turns to you: "...And you are?", its name comes
//                 up and the fight starts (SandWraithBoss.StartFight)
//              6. when it dies: the bars drop, a portal to the Hub
//                 rises out of the floor, "Level 3 complete"
//              SkipToFight() jumps straight to the fight (checkpoint
//              after dying, or the admin panel).
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public static class SandWraithKingLines
{
    public const string Name = "Sobekhet";
    public static readonly string[] Lines =
    {
        "Well, well... a visitor. How long has it been? A hundred years? Two hundred?",
        "I am Sobekhet the Magnificent, Golden King of the Sunken Halls, master of every grain of sand above your head!",
        "You stole my keys. You broke my guardians. You scuffed my beautiful floors...",
        "Kneel before your king, worm, and perhaps I shall make your end a quick one. Now, prepare to face the wrath of the great and terrible Sob-",
    };
}

public class BossCutscene : MonoBehaviour
{
    [Header("Who")]
    public SandWraithBoss boss;
    public Transform fakeKing;          //root, walks
    public Transform kingUpper;         //top half, falls off when he's cut
    public Transform kingLower;         //legs, folded up while sitting
    public Transform kingWalkTo;        //where he walks to before he's interrupted
    public Transform bossRise;          //where the boss comes out of the sand, behind the king
    public Transform bossLand;          //where its dash through the king ends
    public Transform sandPit;           //swirl that opens under the boss

    [Header("Room")]
    public Vector3 triggerSize = new Vector3(10f, 4f, 4f);  //walking into this starts it
    public Transform gate;              //bars over the way in
    public float gateDrop = 4.6f;
    public GameObject returnPortal;     //rises out of the floor when the boss dies
    public GameObject shardModel;       //the level 3 shard model, dropped when the boss dies
    public float cutsceneZoom = 15f;

    [Header("Text")]
    public string bossLine = "...And you are?";

    public bool Started { get; private set; }
    public bool FightActive { get; private set; }
    public bool Finished { get; private set; }

    private Transform player;
    private Vector3 gateUp;
    private Vector3 portalUp;
    private Vector3 kingStart;
    private Quaternion kingStartRotation;

    //STARTING PROCEDURES
    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
        if (gate != null)
        {
            gateUp = gate.localPosition;
            gate.localPosition = gateUp + Vector3.down * gateDrop;
        }
        if (returnPortal != null)
        {
            portalUp = returnPortal.transform.localPosition;
            returnPortal.SetActive(false);
        }
        if (sandPit != null)
            sandPit.gameObject.SetActive(false);
        if (boss != null)
            boss.gameObject.SetActive(false);
        if (fakeKing != null)
        {
            kingStart = fakeKing.position;
            kingStartRotation = fakeKing.rotation;
        }
        SetSitting(1f);
    }

    //LISTENERS
    void Update()
    {
        if (Started || player == null)
            return;
        Vector3 local = transform.InverseTransformPoint(player.position);
        if (Mathf.Abs(local.x) <= triggerSize.x / 2f && Mathf.Abs(local.z) <= triggerSize.z / 2f && Mathf.Abs(local.y) <= triggerSize.y)
        {
            Started = true;
            StartCoroutine(Run());
        }
    }

    //THE SCENE
    IEnumerator Run()
    {
        PlayerController.cutsceneLock = true;
        PlayerController.cutsceneZoom = cutsceneZoom;
        StartCoroutine(MoveGate(true));
        Focus(fakeKing.position);
        yield return new WaitForSeconds(1.0f);

        string[] lines = SandWraithKingLines.Lines;
        yield return DialogueBox.Say(SandWraithKingLines.Name, lines[0]);

        //stands up, then walks down off the dais towards the player while talking
        StartCoroutine(StandUp());
        yield return DialogueBox.Say(SandWraithKingLines.Name, lines[1]);
        StartCoroutine(Walk(kingWalkTo.position, 5f));
        yield return DialogueBox.Say(SandWraithKingLines.Name, lines[2]);
        yield return DialogueBox.Say(SandWraithKingLines.Name, lines[3], 0f, lines[3].Length - 1);

        //THE INTERRUPTION
        walking = false;
        yield return Reveal();

        //the boss looks at the player
        DialogueBox.Hide();
        Focus(Vector3.Lerp(boss.transform.position, player.position, 0.5f));
        yield return TurnBossTo(player.position, 0.9f);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return DialogueBox.Say("???", bossLine, 1.0f, -1, new Color(1f, 0.25f, 0.15f));
        DialogueBox.Hide();

        Title(boss.bossName.ToUpper() + "\n" + boss.bossTitle);
        PlayerController.Shake(0.25f, 0.5f);
        yield return new WaitForSecondsRealtime(1.2f);
        BeginFight();
    }

    //the sand opens, the boss rises, cuts the king in half
    IEnumerator Reveal()
    {
        DialogueBox.Hide();

        //torches gutter, the ground shakes
        StartCoroutine(Torches(0.3f, 0.6f));
        PlayerController.Shake(0.2f, 1.6f);
        sandPit.gameObject.SetActive(true);
        sandPit.localScale = new Vector3(0f, sandPit.localScale.y, 0f);
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float s = Mathf.Lerp(0f, 5f, t / 0.8f);
            sandPit.localScale = new Vector3(s, sandPit.localScale.y, s);
            sandPit.Rotate(0f, 300f * Time.deltaTime, 0f, Space.World);
            if (Random.value < 0.3f)
                Level3Effects.Burst(Level3Effects.BurstKind.Sand, sandPit.position);
            yield return null;
        }

        //the king half turns to look
        StartCoroutine(TurnKing(bossRise.position, 0.4f));

        //boss rises out of the pit
        boss.gameObject.SetActive(true);
        boss.transform.position = bossRise.position;
        boss.transform.rotation = Quaternion.LookRotation(Flat(fakeKing.position - bossRise.position));
        Level3Effects.Burst(Level3Effects.BurstKind.Sand, bossRise.position);
        Level3Effects.Burst(Level3Effects.BurstKind.Sand, bossRise.position + Vector3.up);
        Transform model = boss.model;
        t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.6f);
            model.localScale = new Vector3(Mathf.Lerp(0.4f, 1f, k), k, Mathf.Lerp(0.4f, 1f, k));
            sandPit.Rotate(0f, 300f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }
        model.localScale = Vector3.one;
        yield return new WaitForSeconds(0.35f);

        //the slash: a red streak through the king, slow motion, a flash
        Vector3 from = bossRise.position;
        Vector3 to = bossLand.position;
        AttackTelegraph streak = AttackTelegraph.Line(from, to, 1.2f, 0.12f);
        yield return new WaitForSeconds(0.12f);
        streak.Finish(0.4f);
        Time.timeScale = 0.25f;
        Image flash = ScreenMessage.MakeFade("SlashFlash", new Color(1f, 0.85f, 0.75f, 0.7f));
        Level3Effects.Burst(Level3Effects.BurstKind.Slash, fakeKing.position + Vector3.up * 1.5f);
        Level3Effects.Burst(Level3Effects.BurstKind.Slash, fakeKing.position + Vector3.up * 2.2f);
        t = 0f;
        while (t < 0.18f)
        {
            t += Time.unscaledDeltaTime;
            boss.transform.position = Vector3.Lerp(from, to, t / 0.18f);
            yield return null;
        }
        boss.transform.position = to;
        PlayerController.Shake(0.45f, 0.6f);
        t = 0f;
        while (t < 0.6f)
        {
            t += Time.unscaledDeltaTime;
            if (flash != null)
                flash.color = new Color(1f, 0.85f, 0.75f, 0.7f * (1f - t / 0.6f));
            sandPit.localScale = Vector3.Lerp(sandPit.localScale, new Vector3(0f, sandPit.localScale.y, 0f), Time.unscaledDeltaTime * 4f);
            yield return null;
        }
        if (flash != null)
            Destroy(flash.gameObject);
        Time.timeScale = 1f;
        sandPit.gameObject.SetActive(false);

        //a moment of stillness, then his top half slides off and he crumbles
        yield return new WaitForSeconds(0.45f);
        yield return Crumble();
        StartCoroutine(Torches(0.75f, 1.2f));
    }

    IEnumerator Crumble()
    {
        Vector3 upperStart = kingUpper.localPosition;
        Quaternion upperRot = kingUpper.localRotation;
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            float k = t / 0.6f;
            kingUpper.localPosition = upperStart + new Vector3(0.6f * k, -0.5f * k * k, 0.3f * k);
            kingUpper.localRotation = upperRot * Quaternion.Euler(0f, 0f, -70f * k * k);
            yield return null;
        }
        //both halves fall apart into sand
        PlayerController.Shake(0.2f, 0.3f);
        for (int i = 0; i < 3; i++)
            Level3Effects.Burst(Level3Effects.BurstKind.Sand, fakeKing.position + Vector3.up * (0.5f + i * 0.7f));
        t = 0f;
        Vector3 scale = fakeKing.localScale;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float k = t / 0.8f;
            fakeKing.localScale = new Vector3(scale.x * (1f + k * 0.3f), scale.y * (1f - k), scale.z * (1f + k * 0.3f));
            yield return null;
        }
        fakeKing.gameObject.SetActive(false);
    }

    void BeginFight()
    {
        PlayerController.cutsceneLock = false;
        PlayerController.cutsceneFocus = null;
        PlayerController.cutsceneZoom = 0f;
        FightActive = true;
        Level3Manager.ReachedBoss();
        boss.StartFight();
        Level3Manager.Banner("Double tap Shift to dash through its attacks!");
        StartCoroutine(WaitForEnd());
    }

    //straight to the fight: the king's already gone, the boss is waiting
    public void SkipToFight()
    {
        if (FightActive || Finished)
            return;
        StopAllCoroutines();
        Started = true;
        DialogueBox.Hide();
        Time.timeScale = 1f;
        if (fakeKing != null)
            fakeKing.gameObject.SetActive(false);
        if (sandPit != null)
            sandPit.gameObject.SetActive(false);
        if (gate != null)
            gate.localPosition = gateUp;
        boss.gameObject.SetActive(true);
        boss.transform.position = bossLand.position;
        if (player != null)
            boss.transform.rotation = Quaternion.LookRotation(Flat(player.position - bossLand.position) + Vector3.forward * 0.001f);
        boss.model.localScale = Vector3.one;
        StartCoroutine(Torches(0.75f, 0.1f));
        BeginFight();
    }

    //AFTER THE FIGHT
    //drops the shard where the boss fell, away from the portal
    void DropShard()
    {
        Vector3 at = boss.transform.position;
        at.y = bossLand.position.y;
        if (returnPortal != null)
        {
            Vector3 portal = returnPortal.transform.parent.TransformPoint(portalUp);
            Vector3 away = Flat(at - portal);
            if (away.magnitude < 4f)
                at = new Vector3(portal.x, at.y, portal.z) + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * 4f;
        }
        Vector3 centre = boss.arenaCentre != null ? boss.arenaCentre.position : bossLand.position;
        Vector3 off = at - centre;
        off.x = Mathf.Clamp(off.x, -boss.arenaHalfSize.x + 2f, boss.arenaHalfSize.x - 2f);
        off.z = Mathf.Clamp(off.z, -boss.arenaHalfSize.y + 2f, boss.arenaHalfSize.y - 2f);
        at = new Vector3(centre.x + off.x, at.y, centre.z + off.z);
        BossShard.Spawn(shardModel, at);
    }

    IEnumerator WaitForEnd()
    {
        while (!boss.IsDead)
            yield return null;
        FightActive = false;
        yield return new WaitForSecondsRealtime(3f);
        Finished = true;
        if (ProfileManager.Profile != null)
        {
            ProfileManager.Profile.Level2Complete = true;   // its hub portal turns white
            ProfileManager.Save();
        }
        StartCoroutine(MoveGate(false));
        StartCoroutine(Torches(1f, 2f));
        Title("LEVEL 2 COMPLETE");
        DropShard();
        Level3Manager.Banner("Sekhara dropped a shard. A portal back to the Hub has opened");
        if (returnPortal != null)
        {
            returnPortal.SetActive(true);
            float t = 0f;
            while (t < 1.5f)
            {
                t += Time.deltaTime;
                float k = t / 1.5f;
                returnPortal.transform.localPosition = portalUp + Vector3.down * 4.5f * (1f - k * (2f - k));
                yield return null;
            }
            returnPortal.transform.localPosition = portalUp;
        }
    }

    //HELPERS
    bool walking;

    IEnumerator StandUp()
    {
        float t = 0f;
        Vector3 start = fakeKing.position;
        while (t < 0.9f)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.9f);
            SetSitting(1f - k);
            fakeKing.position = start + Vector3.up * 0.6f * k;
            yield return null;
        }
    }

    //waddles to a spot, stepping down off the dais on the way
    IEnumerator Walk(Vector3 target, float seconds)
    {
        walking = true;
        Vector3 start = fakeKing.position;
        Vector3 flat = Flat(target - start);
        if (flat.sqrMagnitude > 0.01f)
            fakeKing.rotation = Quaternion.LookRotation(flat);
        float t = 0f;
        while (t < seconds && walking)
        {
            t += Time.deltaTime;
            float k = t / seconds;
            Vector3 p = Vector3.Lerp(start, target, k);
            p.y = Mathf.Lerp(start.y, target.y, Mathf.Clamp01(k * 3f)) + Mathf.Abs(Mathf.Sin(t * 7f)) * 0.08f;
            fakeKing.position = p;
            kingUpper.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 5f);
            if (Started && !FightActive)
                Focus(Vector3.Lerp(fakeKing.position, player.position, 0.5f));
            yield return null;
        }
        walking = false;
    }

    IEnumerator TurnKing(Vector3 lookAt, float seconds)
    {
        Quaternion from = fakeKing.rotation;
        Quaternion to = Quaternion.LookRotation(Flat(lookAt - fakeKing.position) + Vector3.forward * 0.001f);
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            fakeKing.rotation = Quaternion.Slerp(from, to, t / seconds * 0.6f);
            yield return null;
        }
    }

    IEnumerator TurnBossTo(Vector3 lookAt, float seconds)
    {
        Quaternion from = boss.transform.rotation;
        Quaternion to = Quaternion.LookRotation(Flat(lookAt - boss.transform.position) + Vector3.forward * 0.001f);
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            boss.transform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
    }

    //0 = standing, 1 = sitting (legs folded forward)
    void SetSitting(float amount)
    {
        if (kingLower != null)
            kingLower.localRotation = Quaternion.Euler(-80f * amount, 0f, 0f);
    }

    IEnumerator MoveGate(bool up)
    {
        if (gate == null)
            yield break;
        Vector3 target = up ? gateUp : gateUp + Vector3.down * gateDrop;
        while ((gate.localPosition - target).sqrMagnitude > 0.0001f)
        {
            gate.localPosition = Vector3.MoveTowards(gate.localPosition, target, 6f * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator Torches(float to, float seconds)
    {
        float from = TorchFlicker.brightness;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            TorchFlicker.brightness = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        TorchFlicker.brightness = to;
    }

    void Focus(Vector3 point)
    {
        //never too far from the player, or the camera snaps when the scene ends
        if (player != null && Vector3.Distance(point, player.position) > 12f)
            point = player.position + (point - player.position).normalized * 12f;
        PlayerController.cutsceneFocus = point;
    }

    void Title(string text)
    {
        if (Level3Manager.Instance != null)
            Level3Manager.Instance.ShowTitle(text);
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
        PlayerController.cutsceneLock = false;
        PlayerController.cutsceneFocus = null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up * triggerSize.y / 2f, triggerSize);
    }
}
