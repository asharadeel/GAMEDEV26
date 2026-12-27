// ============================================================
// Title:       SandWraithBoss
// Version:     1.1
// Written by:  cthullu96
// Updated by:  Davud Jabiyev (v1.1: killing it gives weapon mastery xp)
//              ai use: claude opus 5.6 (claude code) used for planning, small code examples and debugging, owner Davud Jabiyev
// Description: Sekhara, Wraith of the Dunes, the level 3 boss.
//              a hooded skull in a sand robe with four arms and four
//              curved blades. it floats, glides round the player and
//              uses quick attacks, every one shown first by a red
//              shape on the floor (AttackTelegraph) that fills up,
//              the hit lands when it's full:
//              - dash slash: a red strip from the boss through the
//                player, then it dashes along it
//              - triple dash: three quick dashes, re-aiming each time
//              - sweep: a red cone in front, then all four blades swing
//              - sand ambush: sinks into the sand, a red circle follows
//                the player, stops, then it bursts up out of it
//              under half health it's enraged: faster warnings, shorter
//              rests, the sweep becomes a full spin.
//              double tap shift (dash) gets you out of the red.
//              does nothing until StartFight() (BossCutscene calls it).
//              health comes from its MobData (low for testing).
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SandWraithBoss : Mob
{
    [Header("Setup")]
    public MobData bossData;
    public Transform arenaCentre;
    public Vector2 arenaHalfSize = new Vector2(13f, 12f);
    public string bossName = "Sekhara";
    public string bossTitle = "Wraith of the Dunes";

    [Header("Model")]
    public Transform model;             //everything you see, floats and leans
    public Transform[] arms;            //shoulder pivots: upper left, upper right, lower left, lower right
    public Transform cape;
    public Light eyeLight;

    [Header("Moving")]
    public float glideSpeed = 4.5f;
    public float turnSpeed = 540f;
    public float hoverHeight = 0.35f;

    [Header("Dash slash")]
    public float dashDamage = 20f;
    public float dashSpeed = 38f;
    public float dashWidth = 2f;
    public float dashWarning = 0.75f;

    [Header("Sweep")]
    public float sweepDamage = 25f;
    public float sweepRadius = 5.5f;
    public float sweepAngle = 150f;
    public float sweepWarning = 0.7f;

    [Header("Sand ambush")]
    public float ambushDamage = 30f;
    public float ambushRadius = 2.8f;
    public float ambushFollow = 1.2f;   //seconds the circle follows you
    public float ambushLock = 0.45f;    //seconds it sits still before the hit

    [Header("Rests")]
    public float restTime = 0.9f;
    public float enragedSpeedUp = 0.72f;    //warnings and rests x this when enraged

    public bool Fighting { get; private set; }
    public bool IsDead { get; private set; }
    public bool Enraged { get; private set; }
    public float MaxHealth { get; private set; }

    //pose the arms and body are blending towards
    private enum Pose { Idle, Windup, Slash, Dash, Spin }
    private Pose pose = Pose.Idle;
    private Quaternion[] armRest;
    private float lean;
    private float spinAngle;
    private bool hidden;                //sunk into the sand for the ambush
    private Collider[] colliders;
    private readonly List<AttackTelegraph> warnings = new List<AttackTelegraph>();
    private int lastAttack = -1;

    //health bar
    private GameObject barRoot;
    private RectTransform barFill;
    private Text barName;

    //STARTING PROCEDURES
    void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();
        armRest = new Quaternion[arms.Length];
        for (int i = 0; i < arms.Length; i++)
            armRest[i] = arms[i].localRotation;
    }

    //BossCutscene calls this once the boss has said its line
    public void StartFight()
    {
        if (Fighting || IsDead)
            return;
        Init(bossData, null);
        MaxHealth = health;
        Fighting = true;
        MakeBar();
        StartCoroutine(Brain());
    }

    //LISTENERS
    void Update()
    {
        Animate();
        if (Fighting && !IsDead)
            UpdateBar();
    }

    //the boss picks what to do next
    IEnumerator Brain()
    {
        yield return new WaitForSeconds(0.6f);
        while (!IsDead)
        {
            yield return Glide(Speed(restTime));

            float d = DistanceToPlayer();
            int pick;
            int roll = Random.Range(0, 100);
            if (d > 7f)
                pick = roll < 50 ? 0 : roll < 80 ? 1 : 3;
            else
                pick = roll < 50 ? 2 : roll < 75 ? 0 : 3;
            if (pick == lastAttack)
                pick = (pick + 1 + Random.Range(0, 3)) % 4;
            lastAttack = pick;

            switch (pick)
            {
                case 0: yield return DashSlash(Speed(dashWarning), 1f); break;
                case 1: yield return TripleDash(); break;
                case 2: yield return Sweep(); break;
                case 3: yield return Ambush(); break;
            }
            pose = Pose.Idle;
        }
    }

    //drifts towards the player, or round them when it's close
    IEnumerator Glide(float seconds)
    {
        float t = 0f;
        float side = Random.value < 0.5f ? -1f : 1f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            if (player == null)
                yield break;
            Vector3 to = DirectionToPlayer();
            Vector3 move = DistanceToPlayer() > 5f ? to : Vector3.Cross(Vector3.up, to) * side;
            MoveTo(transform.position + move * glideSpeed * Time.deltaTime);
            TurnTowards(to);
            yield return null;
        }
    }

    //ATTACKS
    //red strip from the boss through the player, then a dash along it
    IEnumerator DashSlash(float warning, float damageScale)
    {
        Vector3 start = Flat(transform.position);
        Vector3 dir = Flat(player.position) - start;
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.forward;
        dir.Normalize();
        Vector3 end = ClampArena(Flat(player.position) + dir * 3.5f);
        transform.rotation = Quaternion.LookRotation(dir);

        AttackTelegraph warn = Warn(AttackTelegraph.Line(start, end, dashWidth, warning));
        pose = Pose.Windup;
        yield return new WaitForSeconds(warning);
        Done(warn);

        pose = Pose.Dash;
        float length = Vector3.Distance(start, end);
        float time = length / (dashSpeed * (Enraged ? 1.15f : 1f));
        float t = 0f;
        bool hit = false;
        float nextPuff = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            MoveTo(Vector3.Lerp(start, end, Mathf.Clamp01(t / time)));
            if (!hit && NearLine(start, end, dashWidth / 2f))
            {
                hit = true;
                HitPlayer(dashDamage * damageScale);
            }
            if (t >= nextPuff)
            {
                nextPuff = t + 0.05f;
                Level3Effects.Burst(Level3Effects.BurstKind.Sand, transform.position);
            }
            yield return null;
        }
        pose = Pose.Slash;
        Level3Effects.Burst(Level3Effects.BurstKind.Slash, transform.position + Vector3.up * 2f);
        yield return new WaitForSeconds(0.35f);
    }

    IEnumerator TripleDash()
    {
        for (int i = 0; i < 3; i++)
        {
            yield return DashSlash(Speed(i == 0 ? 0.6f : 0.42f), 0.8f);
            yield return new WaitForSeconds(0.1f);
        }
        yield return new WaitForSeconds(0.3f);
    }

    //red cone (or a full circle when enraged), then all four blades swing round
    IEnumerator Sweep()
    {
        Vector3 to = DirectionToPlayer();
        if (to.sqrMagnitude < 0.01f)
            to = transform.forward;
        transform.rotation = Quaternion.LookRotation(to);
        float angle = Enraged ? 360f : sweepAngle;
        float radius = Enraged ? sweepRadius * 0.85f : sweepRadius;
        float warning = Speed(sweepWarning);

        AttackTelegraph warn = Warn(AttackTelegraph.Cone(transform.position, to, radius, angle, warning));
        pose = Pose.Windup;
        yield return new WaitForSeconds(warning);
        Done(warn);

        pose = Pose.Spin;
        Level3Effects.Burst(Level3Effects.BurstKind.Slash, transform.position + Vector3.up * 1.5f);
        PlayerController.Shake(0.15f, 0.2f);
        if (InCone(transform.position, to, radius, angle))
            HitPlayer(sweepDamage);

        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            spinAngle = t / 0.3f * 360f;
            yield return null;
        }
        spinAngle = 0f;
        pose = Pose.Slash;
        yield return new WaitForSeconds(0.45f);
    }

    //sinks into the sand, a red circle follows the player, then it bursts up under them
    IEnumerator Ambush()
    {
        pose = Pose.Windup;
        Level3Effects.Burst(Level3Effects.BurstKind.Sand, transform.position);
        yield return Sink(true);

        AttackTelegraph warn = Warn(AttackTelegraph.Circle(player.position, ambushRadius, Speed(ambushFollow) + Speed(ambushLock)));
        warn.Follow(player);
        yield return new WaitForSeconds(Speed(ambushFollow));
        warn.Lock();
        yield return new WaitForSeconds(Speed(ambushLock));
        Vector3 spot = ClampArena(Flat(warn.transform.position));
        Done(warn);

        MoveTo(spot);
        if (player != null)
            transform.rotation = Quaternion.LookRotation(Flat(player.position) - spot + transform.forward * 0.01f);
        pose = Pose.Slash;
        Level3Effects.Burst(Level3Effects.BurstKind.Sand, spot);
        Level3Effects.Burst(Level3Effects.BurstKind.Slash, spot + Vector3.up);
        PlayerController.Shake(0.3f, 0.3f);
        if (player != null && Vector3.Distance(Flat(player.position), spot) <= ambushRadius)
            HitPlayer(ambushDamage);
        yield return Sink(false);
        yield return new WaitForSeconds(0.5f);
    }

    //hides in the sand (shrinks down, can't be hit) or comes back up
    IEnumerator Sink(bool down)
    {
        hidden = down;
        if (down)
            SetColliders(false);
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.35f);
            float s = down ? 1f - k : k;
            model.localScale = new Vector3(Mathf.Lerp(0.3f, 1f, s), s, Mathf.Lerp(0.3f, 1f, s));
            yield return null;
        }
        model.localScale = down ? Vector3.zero : Vector3.one;
        if (!down)
            SetColliders(true);
    }

    //DAMAGE
    public override void TakeDamage(float amount)
    {
        if (!Fighting || IsDead || hidden)
            return;

        health -= amount;
        StartCoroutine(Flinch());
        if (health <= 0f)
        {
            health = 0f;
            StartCoroutine(Die());
            return;
        }
        if (!Enraged && health <= MaxHealth / 2f)
        {
            Enraged = true;
            Level3Manager.Banner(bossName + " is enraged!");
            if (eyeLight != null)
                eyeLight.intensity *= 2f;
        }
    }

    IEnumerator Flinch()
    {
        Vector3 s = model.localScale;
        model.localScale = s * 1.08f;
        if (eyeLight != null)
            eyeLight.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        if (!hidden)
            model.localScale = Vector3.one;
        if (eyeLight != null)
            eyeLight.color = new Color(1f, 0.15f, 0.05f);
    }

    void HitPlayer(float amount)
    {
        if (player == null)
            return;
        player.SendMessage("TakeDamage", amount, SendMessageOptions.DontRequireReceiver);
    }

    //DEATH
    IEnumerator Die()
    {
        IsDead = true;
        Fighting = false;
        foreach (AttackTelegraph w in warnings)
            if (w != null)
                Destroy(w.gameObject);
        warnings.Clear();
        if (barRoot != null)
            Destroy(barRoot);
        SetColliders(false);
        model.localScale = Vector3.one;
        
        //rewards and counting, the same as any other mob
        if (onDied != null)
        {
            onDied();
            onDied = null;
        }
        if (data != null)
        {
            LootDropper.Drop(data, Flat(transform.position));
            SessionTracker.AddKill(data.displayName);
        }
        AchievementManager.Add(AchievementStat.MobsKilled, 1);
        WeaponMastery.AddKill(transform.position);
        BossReward.Give(transform.position);
        
        //slow motion while it comes apart into sand
        Time.timeScale = 0.3f;
        PlayerController.Shake(0.5f, 1.2f);
        Level3Manager.Banner(bossName + " has fallen!");
        pose = Pose.Windup;
        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.unscaledDeltaTime;
            if (Random.value < 0.3f)
                Level3Effects.Burst(Level3Effects.BurstKind.Sand, transform.position + Random.insideUnitSphere * 1.2f + Vector3.up * 2f);
            yield return null;
        }
        Time.timeScale = 1f;

        t = 0f;
        while (t < 1.5f)
        {
            t += Time.deltaTime;
            float k = t / 1.5f;
            model.localScale = new Vector3(1f + k * 0.4f, 1f - k, 1f + k * 0.4f);
            if (eyeLight != null)
                eyeLight.intensity = Mathf.Lerp(eyeLight.intensity, 0f, k);
            if (Random.value < 0.25f)
                Level3Effects.Burst(Level3Effects.BurstKind.Sand, transform.position + Vector3.up * (2f - k * 2f));
            yield return null;
        }
        model.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
    }

    //ANIMATION
    //floats, leans and moves the arms towards the current pose
    void Animate()
    {
        if (model == null)
            return;
        float time = Time.time;
        if (!hidden && !IsDead)
            model.localPosition = new Vector3(0f, hoverHeight + Mathf.Sin(time * 2f) * 0.12f, 0f);

        float leanTarget = pose == Pose.Dash ? 22f : pose == Pose.Windup ? -10f : 0f;
        lean = Mathf.Lerp(lean, leanTarget, Time.deltaTime * 12f);
        model.localRotation = Quaternion.Euler(lean, spinAngle, 0f);

        for (int i = 0; i < arms.Length; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float upper = i < 2 ? 1f : 0.7f;
            float pitch, yaw;
            switch (pose)
            {
                case Pose.Windup: pitch = -120f * upper; yaw = -35f * side; break;
                case Pose.Slash: pitch = -25f; yaw = 70f * side; break;
                case Pose.Dash: pitch = 55f; yaw = 25f * side; break;
                case Pose.Spin: pitch = -80f; yaw = -10f * side; break;
                default: pitch = Mathf.Sin(time * 1.6f + i) * 10f - 15f; yaw = Mathf.Sin(time * 1.1f + i) * 8f; break;
            }
            Quaternion target = armRest[i] * Quaternion.Euler(pitch, yaw, 0f);
            float speed = pose == Pose.Slash || pose == Pose.Spin ? 30f : 10f;
            arms[i].localRotation = Quaternion.Slerp(arms[i].localRotation, target, Time.deltaTime * speed);
        }

        if (cape != null)
            cape.localRotation = Quaternion.Euler(-15f - lean * 0.8f + Mathf.Sin(time * 3f) * 6f, Mathf.Sin(time * 1.7f) * 5f, 0f);
    }

    //HELPERS
    float Speed(float seconds)
    {
        return Enraged ? seconds * enragedSpeedUp : seconds;
    }

    AttackTelegraph Warn(AttackTelegraph w)
    {
        warnings.Add(w);
        return w;
    }

    void Done(AttackTelegraph w)
    {
        warnings.Remove(w);
        if (w != null)
            w.Finish();
    }

    void MoveTo(Vector3 p)
    {
        p = ClampArena(p);
        transform.position = new Vector3(p.x, arenaCentre != null ? arenaCentre.position.y : transform.position.y, p.z);
    }

    void TurnTowards(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.001f)
            return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
    }

    Vector3 ClampArena(Vector3 p)
    {
        if (arenaCentre == null)
            return p;
        Vector3 local = arenaCentre.InverseTransformPoint(p);
        local.x = Mathf.Clamp(local.x, -arenaHalfSize.x, arenaHalfSize.x);
        local.z = Mathf.Clamp(local.z, -arenaHalfSize.y, arenaHalfSize.y);
        local.y = 0f;
        return arenaCentre.TransformPoint(local);
    }

    bool NearLine(Vector3 a, Vector3 b, float halfWidth)
    {
        if (player == null)
            return false;
        Vector3 p = Flat(player.position);
        Vector3 ab = b - a;
        float k = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        //only the part of the line the boss has already covered counts
        Vector3 boss = Flat(transform.position);
        float covered = ab.sqrMagnitude > 0.0001f ? Vector3.Dot(boss - a, ab) / ab.sqrMagnitude : 1f;
        if (k > covered + 0.05f)
            return false;
        return Vector3.Distance(p, a + ab * k) <= halfWidth + playerRadius;
    }

    bool InCone(Vector3 origin, Vector3 facing, float radius, float angle)
    {
        if (player == null)
            return false;
        Vector3 to = Flat(player.position) - Flat(origin);
        if (to.magnitude > radius + playerRadius)
            return false;
        return angle >= 360f || Vector3.Angle(Flat(facing), to) <= angle / 2f;
    }

    void SetColliders(bool on)
    {
        foreach (Collider c in colliders)
            if (c != null)
                c.enabled = on;
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    //HEALTH BAR (top of the screen)
    void MakeBar()
    {
        Canvas canvas = ScreenMessage.FindCanvas();
        if (canvas == null)
            return;
        barRoot = new GameObject("BossBar", typeof(RectTransform));
        barRoot.transform.SetParent(canvas.transform, false);
        RectTransform rt = barRoot.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -110f);
        rt.sizeDelta = new Vector2(820f, 26f);
        Image bg = barRoot.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.04f, 0.03f, 0.85f);
        bg.raycastTarget = false;

        GameObject fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(barRoot.transform, false);
        barFill = fill.GetComponent<RectTransform>();
        barFill.anchorMin = new Vector2(0f, 0f);
        barFill.anchorMax = new Vector2(1f, 1f);
        barFill.offsetMin = new Vector2(3f, 3f);
        barFill.offsetMax = new Vector2(-3f, -3f);
        Image f = fill.AddComponent<Image>();
        f.color = new Color(0.85f, 0.15f, 0.08f);
        f.raycastTarget = false;

        barName = ScreenMessage.MakeText("BossName", new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(820f, 40f), 28);
        if (barName != null)
        {
            barName.text = bossName + ", " + bossTitle;
            barName.color = new Color(1f, 0.82f, 0.45f);
            barName.transform.SetParent(barRoot.transform, true);
        }
    }

    void UpdateBar()
    {
        if (barFill == null)
            return;
        float k = MaxHealth > 0f ? Mathf.Clamp01(health / MaxHealth) : 0f;
        barFill.anchorMax = new Vector2(k, 1f);
        barRoot.SetActive(!PlayerController.uiEnabled);
    }
}
