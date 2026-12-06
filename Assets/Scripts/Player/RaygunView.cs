// ============================================================
// Title:       RaygunView
// Version:     1.0
// Written by:  Ali
// Description: The raygun the player holds while the shooter (slot 1)
//              is selected. PlayerCombat makes it when the scene starts.
//              The model is built here from low-poly flat-shaded parts
//              in the MODELS.md style, so there's no model file: a dark
//              gunmetal body with rust armour plates and gold trim, two
//              glass energy tubes on top, a pressure dial on the back,
//              a hex barrel with gold coil rings, three emitter prongs
//              with glowing tips, glowing vent slits and capacitor beads.
//              A small hand holds it at the player's side and it turns
//              to follow the aim.
//              Animations (all in code): equip / put away, idle bob and
//              walking sway, recoil kick on every shot with the coil
//              rings spinning up, and a reload where the tubes drain,
//              the gun rolls round venting steam with the dial whirring,
//              then the tubes refill. The tubes and the dial's needle
//              show the ammo left.
//              Particles: muzzle sparks + light flash on each shot,
//              energy motes off the tubes, steam and sparks on reload.
//              Everything that glows takes the equipped lazer's colour.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RaygunView : MonoBehaviour
{
    //COLOURS (MODELS.md: saturated but earthy, bright accents on small parts)
    static readonly Color MetalLight = new Color32(0xA8, 0xA8, 0xA0, 0xFF);
    static readonly Color MetalDark = new Color32(0x3A, 0x3B, 0x3D, 0xFF);
    static readonly Color AccentRed = new Color32(0xB8, 0x40, 0x2F, 0xFF);
    static readonly Color Gold = new Color32(0xD4, 0xA5, 0x37, 0xFF);
    static readonly Color Grip = new Color32(0x3A, 0x2C, 0x22, 0xFF);
    static readonly Color Rust = new Color32(0x7A, 0x33, 0x28, 0xFF);

    //HOLD POSE (relative to the player, in metres, ball = 1 m)
    const float Size = 1.12f;           //whole model scale
    const float SideOffset = 0.66f;     //out to the player's right
    const float ForwardOffset = 0.1f;
    const float HeightOffset = -0.05f;
    const float TurnSharpness = 18f;    //how fast it follows the aim

    //ANIMATION
    const float EquipTime = 0.25f;
    const float PutAwayTime = 0.15f;
    const float RecoilKick = 0.14f;     //metres back per shot
    const float RecoilPitch = 14f;      //degrees muzzle-up per shot
    const float RecoilReturn = 14f;     //how fast it settles

    //who's holding it
    private PlayerCombat combat;
    private Rigidbody playerBody;
    private float playerRadius = 0.5f;

    //parts
    private Transform pose;             //root of everything that animates
    private Transform rings;            //coil rings, spin when firing
    private Transform[] tubes;          //glow inside the energy tubes, length = ammo left
    private Transform needle;           //pressure dial needle, drops with ammo, whirs on reload
    private Transform muzzleTip;        //glow at the end of the barrel
    private Transform muzzle;           //where shots come from
    private Material glowMat;
    private Light flash;

    //particles
    private ParticleSystem sparks;
    private ParticleSystem motes;
    private ParticleSystem steam;
    private ParticleSystem reloadSparks;

    //state
    private bool equipped;
    private float equipAmount;          //0 put away, 1 in hand
    private Quaternion aim = Quaternion.identity;
    private float recoil;               //1 just fired, settles to 0
    private float ringSpin;             //degrees per second
    private float ringAngle;
    private float dialWhirl;
    private float flashAmount;
    private float tipPop;
    private bool reloading;
    private float reloadStart;
    private float reloadLength = 1f;
    private bool reloadSparked;
    private float ammo = 1f;            //0-1, shown by the tubes and dial
    private Color glow = Color.red;

    static Material particleMat;

    //MAKING IT
    public static RaygunView Create(PlayerCombat owner)
    {
        GameObject go = new GameObject("Raygun");
        RaygunView view = go.AddComponent<RaygunView>();
        view.combat = owner;
        view.playerBody = owner.GetComponent<Rigidbody>();
        Collider col = owner.GetComponent<Collider>();
        if (col != null)
            view.playerRadius = col.bounds.extents.x;
        view.Build();
        return view;
    }

    void Build()
    {
        pose = new GameObject("Pose").transform;
        pose.SetParent(transform, false);

        const float Y = 0.07f;   //height of the barrel line
        Vector3 bore = new Vector3(0f, Y, 0f);

        //BODY: one mesh, one submesh per colour, flat shaded
        //colours: 0 light metal, 1 dark gunmetal, 2 rust armour, 3 gold, 4 grip
        LowPolyMesh body = new LowPolyMesh(5);

        //receiver core and top rail
        body.Box(new Vector3(0f, 0.07f, 0f), new Vector3(0.17f, 0.16f, 0.46f), Quaternion.identity, 1);
        body.Box(new Vector3(0f, 0.165f, 0f), new Vector3(0.13f, 0.03f, 0.42f), Quaternion.identity, 1);

        //rust armour plates down both sides, an angled nose plate and gold trim
        foreach (float side in new[] { -1f, 1f })
        {
            body.Box(new Vector3(side * 0.095f, 0.08f, -0.03f), new Vector3(0.025f, 0.13f, 0.3f), Quaternion.identity, 2);
            body.Box(new Vector3(side * 0.092f, 0.06f, 0.16f), new Vector3(0.022f, 0.09f, 0.11f), Quaternion.Euler(25f, 0f, 0f), 2);
            body.Box(new Vector3(side * 0.109f, 0.02f, -0.03f), new Vector3(0.01f, 0.022f, 0.3f), Quaternion.identity, 3);
        }

        //rear housing for the pressure dial, gold rim, light dial face
        Vector3 dialCentre = new Vector3(0f, 0.08f, 0f);
        body.Prism(8, 0.1f, 0.1f, -0.27f, -0.22f, dialCentre, 2, 22.5f);
        body.Ring(8, 0.085f, 0.112f, -0.285f, -0.265f, dialCentre, 3, 22.5f);
        body.Prism(8, 0.085f, 0.085f, -0.277f, -0.27f, dialCentre, 0, 22.5f);

        //energy tubes: dark end caps and three clamps across them (the glow is a separate part)
        foreach (float x in new[] { -0.042f, 0.042f })
        {
            body.Prism(6, 0.037f, 0.037f, -0.19f, -0.17f, new Vector3(x, 0.205f, 0f), 1);
            body.Prism(6, 0.037f, 0.037f, 0.17f, 0.19f, new Vector3(x, 0.205f, 0f), 1);
        }
        foreach (float z in new[] { -0.11f, 0f, 0.11f })
            body.Box(new Vector3(0f, 0.2f, z), new Vector3(0.155f, 0.065f, 0.022f), Quaternion.identity, 1);

        //ring sight on a post at the front of the rail
        body.Box(new Vector3(0f, 0.215f, 0.2f), new Vector3(0.018f, 0.06f, 0.018f), Quaternion.identity, 1);
        body.Ring(8, 0.026f, 0.04f, 0.195f, 0.205f, new Vector3(0f, 0.27f, 0f), 3, 22.5f);

        //grip (tilted like a pistol) with finger grooves, trigger and guard
        Quaternion gripTilt = Quaternion.Euler(18f, 0f, 0f);
        Vector3 gripCentre = new Vector3(0f, -0.13f, -0.12f);
        body.Box(gripCentre, new Vector3(0.1f, 0.27f, 0.13f), gripTilt, 4);
        foreach (float y in new[] { 0.06f, -0.01f, -0.08f })
            body.Box(gripCentre + gripTilt * new Vector3(0f, y, 0.066f), new Vector3(0.104f, 0.028f, 0.02f), gripTilt, 1);
        body.Box(gripCentre + gripTilt * new Vector3(0f, -0.14f, 0f), new Vector3(0.11f, 0.025f, 0.15f), gripTilt, 1);
        body.Box(new Vector3(0f, -0.085f, 0.06f), new Vector3(0.035f, 0.022f, 0.15f), Quaternion.identity, 1);
        body.Box(new Vector3(0f, -0.05f, 0.125f), new Vector3(0.035f, 0.07f, 0.022f), Quaternion.identity, 1);
        body.Box(new Vector3(0f, -0.04f, 0.04f), new Vector3(0.018f, 0.055f, 0.018f), Quaternion.Euler(20f, 0f, 0f), 3);

        //barrel: hex tube, collars either end, capacitor housing underneath
        body.Prism(6, 0.062f, 0.058f, 0.23f, 0.54f, bore, 0);
        body.Prism(8, 0.095f, 0.095f, 0.21f, 0.26f, bore, 1, 22.5f);
        body.Prism(8, 0.08f, 0.1f, 0.52f, 0.58f, bore, 1, 22.5f);
        body.Box(new Vector3(0f, -0.005f, 0.36f), new Vector3(0.07f, 0.05f, 0.2f), Quaternion.identity, 1);

        //emitter prongs: three around the muzzle, splayed outwards
        List<Vector3> prongTips = new List<Vector3>();
        for (int k = 0; k < 3; k++)
        {
            float ang = (90f + k * 120f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
            Vector3 splay = (Vector3.forward + dir * 0.28f).normalized;
            Vector3 root = bore + new Vector3(0f, 0f, 0.56f) + dir * 0.07f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.forward, splay) * Quaternion.Euler(0f, 0f, 90f + k * 120f);
            body.Box(root + splay * 0.085f, new Vector3(0.022f, 0.036f, 0.17f), rot, 2);
            prongTips.Add(root + splay * 0.175f);
        }

        Material[] bodyMats = { Lit(MetalLight), Lit(MetalDark), Lit(Rust), Lit(Gold), Lit(Grip) };
        MakePart("Body", pose, body, bodyMats);

        //COIL RINGS around the barrel (spin when firing)
        rings = new GameObject("CoilRings").transform;
        rings.SetParent(pose, false);
        rings.localPosition = bore;
        LowPolyMesh ringMesh = new LowPolyMesh(1);
        foreach (float z in new[] { 0.31f, 0.39f, 0.47f })
            ringMesh.Ring(6, 0.066f, 0.09f, z - 0.012f, z + 0.012f, Vector3.zero, 0, 30f);
        MakePart("Rings", rings, ringMesh, new[] { Lit(Gold) });

        //HAND holding the grip
        LowPolyMesh hand = new LowPolyMesh(1);
        hand.Ico(new Vector3(0f, -0.11f, -0.11f), 0.1f, 0);
        MakePart("Hand", pose, hand, new[] { Lit(combat.fistColour) });

        //GLOWING PARTS: unlit so they read as light, all share one material that takes the lazer colour
        glowMat = new Material(ParticleShader());
        glowMat.color = glow;

        //glow inside each tube, pivot at the back so it shrinks forwards to back as ammo runs out
        tubes = new Transform[2];
        float[] tubeX = { -0.042f, 0.042f };
        for (int i = 0; i < 2; i++)
        {
            tubes[i] = new GameObject("TubeGlow").transform;
            tubes[i].SetParent(pose, false);
            tubes[i].localPosition = new Vector3(tubeX[i], 0.205f, -0.17f);
            LowPolyMesh tube = new LowPolyMesh(1);
            tube.Prism(6, 0.03f, 0.03f, 0f, 0.34f, Vector3.zero, 0);
            MakePart("Glow", tubes[i], tube, new[] { glowMat });
        }

        //prong tips, vent slits and capacitor beads
        LowPolyMesh lights = new LowPolyMesh(1);
        foreach (Vector3 tip in prongTips)
            lights.Ico(tip, 0.024f, 0);
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
                lights.Box(new Vector3(side * 0.109f, 0.1f, -0.11f + i * 0.045f), new Vector3(0.006f, 0.05f, 0.022f), Quaternion.identity, 0);
        foreach (float z in new[] { 0.3f, 0.36f, 0.42f })
            lights.Ico(new Vector3(0f, -0.035f, z), 0.022f, 0);
        MakePart("Lights", pose, lights, new[] { glowMat });

        //pressure dial needle, pivot in the middle of the dial
        needle = new GameObject("DialNeedle").transform;
        needle.SetParent(pose, false);
        needle.localPosition = new Vector3(0f, 0.08f, -0.28f);
        LowPolyMesh needleMesh = new LowPolyMesh(1);
        needleMesh.Box(new Vector3(0f, 0.032f, -0.004f), new Vector3(0.012f, 0.064f, 0.006f), Quaternion.identity, 0);
        needleMesh.Ico(new Vector3(0f, 0f, -0.006f), 0.014f, 0);
        MakePart("Needle", needle, needleMesh, new[] { Lit(AccentRed) });

        //muzzle glow in the middle of the prongs
        muzzleTip = new GameObject("MuzzleTip").transform;
        muzzleTip.SetParent(pose, false);
        muzzleTip.localPosition = bore + new Vector3(0f, 0f, 0.575f);
        LowPolyMesh tipMesh = new LowPolyMesh(1);
        tipMesh.Prism(6, 0.06f, 0.035f, 0f, 0.03f, Vector3.zero, 0);
        MakePart("Tip", muzzleTip, tipMesh, new[] { glowMat });

        muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(pose, false);
        muzzle.localPosition = bore + new Vector3(0f, 0f, 0.76f);

        //light flash on each shot
        flash = muzzle.gameObject.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.range = 5f;
        flash.intensity = 0f;
        flash.shadows = LightShadows.None;
        flash.enabled = false;

        //PARTICLES
        sparks = MakeParticles("MuzzleSparks", muzzle, Vector3.zero);
        {
            var m = sparks.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.03f;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        }

        motes = MakeParticles("TubeMotes", pose, new Vector3(0f, 0.23f, 0f));
        {
            var m = motes.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.04f);
            m.gravityModifier = -0.05f;   //drift up
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.12f, 0.04f, 0.34f);
            var e = motes.emission;
            e.rateOverTime = 4f;
        }

        steam = MakeParticles("ReloadSteam", pose, new Vector3(0f, 0.12f, -0.07f));
        {
            var m = steam.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            m.startColor = new Color(0.85f, 0.85f, 0.82f, 0.8f);
            m.gravityModifier = -0.15f;
            var shape = steam.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);   //vents upwards out of the side slits
            var size = steam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2f));
        }

        reloadSparks = MakeParticles("ReloadSparks", pose, new Vector3(0f, 0.22f, 0f));
        {
            var m = reloadSparks.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            m.gravityModifier = 0.6f;
            var shape = reloadSparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.06f;
        }

        pose.localScale = Vector3.zero;
        pose.gameObject.SetActive(false);
    }

    //EVENTS FROM PLAYERCOMBAT
    public void OnFire(Color lazerColour, float timeBetweenShots)
    {
        SetGlow(lazerColour);
        recoil = 1f;
        tipPop = 1f;
        flashAmount = 1f;
        //fast guns don't kick as hard, so the gun doesn't shake to bits
        ringSpin = Mathf.Min(ringSpin + 540f, 1800f);

        var m = sparks.main;
        m.startColor = new ParticleSystem.MinMaxGradient(lazerColour, Color.Lerp(lazerColour, Color.white, 0.6f));
        sparks.Emit(Mathf.Clamp(Mathf.RoundToInt(10f * Mathf.Clamp01(timeBetweenShots * 3f)) + 4, 4, 12));
    }

    public void OnReload(float seconds)
    {
        reloading = true;
        reloadStart = Time.time;
        reloadLength = Mathf.Max(0.3f, seconds);
        reloadSparked = false;
    }

    //called every frame by PlayerCombat
    public void SetState(bool show, Vector3 aimDirection, float ammoLeft, Color lazerColour)
    {
        equipped = show;
        ammo = Mathf.Clamp01(ammoLeft);
        SetGlow(lazerColour);
        if (aimDirection.sqrMagnitude > 0.001f && equipAmount <= 0f)
            aim = Quaternion.LookRotation(aimDirection);   //put away: snap, so it comes out facing the right way
        targetAim = aimDirection;
    }

    private Vector3 targetAim = Vector3.forward;

    //where shots should start: the muzzle, at the player's height so they fly flat
    public bool Ready
    {
        get { return pose != null && pose.gameObject.activeSelf && equipAmount > 0.6f && !reloading; }
    }

    public Vector3 MuzzlePoint(float height)
    {
        Vector3 p = muzzle.position;
        p.y = height;
        return p;
    }

    //ANIMATION
    void LateUpdate()
    {
        if (combat == null)
        {
            Destroy(gameObject);
            return;
        }

        float dt = Time.deltaTime;
        Transform player = combat.transform;

        //equip / put away
        float target = equipped ? 1f : 0f;
        float speed = 1f / (equipped ? EquipTime : PutAwayTime);
        equipAmount = Mathf.MoveTowards(equipAmount, target, speed * dt);
        bool visible = equipAmount > 0f;
        if (pose.gameObject.activeSelf != visible)
        {
            pose.gameObject.SetActive(visible);
            if (visible)
                foreach (ParticleSystem ps in new[] { sparks, motes, steam, reloadSparks })
                    ps.Play();
        }
        if (!visible)
        {
            flash.enabled = false;
            return;
        }

        //follow the aim smoothly
        if (targetAim.sqrMagnitude > 0.001f)
            aim = Quaternion.Slerp(aim, Quaternion.LookRotation(targetAim), 1f - Mathf.Exp(-TurnSharpness * dt));

        Vector3 forward = aim * Vector3.forward;
        Vector3 right = aim * Vector3.right;

        //walking sway and idle bob
        Vector3 vel = playerBody != null ? playerBody.velocity : Vector3.zero;
        vel.y = 0f;
        float moving = Mathf.Clamp01(vel.magnitude / 6f);
        float t = Time.time;
        float bob = Mathf.Sin(t * (1.6f + moving * 6f)) * (0.015f + moving * 0.03f);
        float sway = Mathf.Sin(t * (0.8f + moving * 3f)) * (1.5f + moving * 4f);

        //recoil settles back
        recoil = Mathf.MoveTowards(recoil, 0f, RecoilReturn * dt * Mathf.Max(recoil, 0.15f));
        float kick = EaseOut(recoil);

        //coil rings spin up when firing and slow down after
        ringSpin = Mathf.MoveTowards(ringSpin, 90f, 900f * dt);
        ringAngle = Mathf.Repeat(ringAngle + ringSpin * dt, 360f);
        rings.localRotation = Quaternion.Euler(0f, 0f, ringAngle);

        //reload
        Vector3 reloadOffset = Vector3.zero;
        Quaternion reloadTurn = Quaternion.identity;
        float cellOut = 0f;
        float cellFill = ammo;
        if (reloading)
            UpdateReload(ref reloadOffset, ref reloadTurn, ref cellOut, ref cellFill);

        //equip pops up from below with a flip
        float eq = EaseOutBack(equipAmount);
        Vector3 equipOffset = new Vector3(0f, -0.5f, -0.2f) * (1f - eq);
        Quaternion equipTurn = Quaternion.Euler(70f * (1f - eq), 0f, -90f * (1f - eq));

        //place it
        Vector3 hold = player.position + right * (playerRadius + SideOffset - 0.5f) + forward * ForwardOffset
                       + Vector3.up * (HeightOffset + bob);
        transform.position = hold;
        transform.rotation = aim;
        transform.localScale = Vector3.one;

        pose.localPosition = equipOffset + reloadOffset + new Vector3(0f, kick * 0.03f, -kick * RecoilKick);
        pose.localRotation = equipTurn * reloadTurn * Quaternion.Euler(-kick * RecoilPitch, sway, sway * 0.5f);
        pose.localScale = Vector3.one * Size * Mathf.Max(0.01f, Mathf.Lerp(0.3f, 1f, eq));

        //energy tubes: glow length shows the ammo left, flickers while venting
        float flicker = cellOut > 0f ? 0.6f + 0.4f * Mathf.PerlinNoise(t * 20f, 0f) : 1f;
        foreach (Transform tube in tubes)
            tube.localScale = new Vector3(1f, 1f, Mathf.Max(0.04f, cellFill * flicker));

        //dial needle: right = full, left = empty, whirs round while venting
        dialWhirl = cellOut > 0f
            ? Mathf.Repeat(dialWhirl + cellOut * 900f * dt, 360f)
            : Mathf.MoveTowardsAngle(dialWhirl, 0f, 720f * dt);
        needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(110f, -110f, cellFill) - dialWhirl);
        float pulse = 0.85f + 0.15f * Mathf.Sin(t * 5f);
        Color cellColour = Color.Lerp(glow * 0.35f, Color.Lerp(glow, Color.white, 0.25f), cellFill) * pulse;
        cellColour.a = 1f;
        glowMat.color = cellColour;

        //muzzle tip pops on each shot
        tipPop = Mathf.MoveTowards(tipPop, 0f, dt * 10f);
        muzzleTip.localScale = Vector3.one * (1f + tipPop * 0.8f);

        //light flash
        flashAmount = Mathf.MoveTowards(flashAmount, 0f, dt * 14f);
        flash.color = glow;
        flash.intensity = flashAmount * 4f;
        flash.enabled = flashAmount > 0.01f;

        //motes only while it has charge
        var e = motes.emission;
        e.rateOverTime = reloading ? 0f : 2f + 6f * ammo;
    }

    //reload: tilt and drain the tubes, roll round venting steam (dial whirs), tubes refill, click
    void UpdateReload(ref Vector3 offset, ref Quaternion turn, ref float cellOut, ref float cellFill)
    {
        float p = (Time.time - reloadStart) / reloadLength;
        if (p >= 1f)
        {
            reloading = false;
            var se = steam.emission;
            se.rateOverTime = 0f;
            return;
        }

        float tilt;
        float spin = 0f;
        if (p < 0.2f)
        {
            //tilt down, tubes drain
            float k = EaseOut(p / 0.2f);
            tilt = k;
            cellOut = k;
            cellFill = Mathf.Lerp(ammo, 0f, k);
        }
        else if (p < 0.7f)
        {
            //full roll round while venting
            float k = (p - 0.2f) / 0.5f;
            tilt = 1f;
            spin = EaseInOut(k) * 360f;
            cellOut = 1f;
            cellFill = 0f;
        }
        else if (p < 0.9f)
        {
            //tubes refill
            float k = EaseOut((p - 0.7f) / 0.2f);
            tilt = 1f - k * 0.5f;
            cellOut = 1f - k;
            cellFill = k;
        }
        else
        {
            //back to aiming, click
            float k = EaseOut((p - 0.9f) / 0.1f);
            tilt = 0.5f * (1f - k);
            cellOut = 0f;
            cellFill = 1f;
            if (!reloadSparked)
            {
                reloadSparked = true;
                var m = reloadSparks.main;
                m.startColor = new ParticleSystem.MinMaxGradient(glow, Color.white);
                reloadSparks.Emit(14);
                flashAmount = 0.6f;
                tipPop = 0.5f;
            }
        }

        var e = steam.emission;
        e.rateOverTime = p > 0.1f && p < 0.75f ? 28f : 0f;

        offset = new Vector3(0f, -0.06f * tilt, -0.05f * tilt);
        turn = Quaternion.Euler(22f * tilt, 0f, 35f * tilt + spin);
    }

    void SetGlow(Color c)
    {
        c.a = 1f;
        glow = c;
    }

    //HELPERS
    static float EaseOut(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - (1f - x) * (1f - x);
    }

    static float EaseInOut(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    static float EaseOutBack(float x)
    {
        x = Mathf.Clamp01(x);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    static Material Lit(Color c)
    {
        Material m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", 0.15f);
        return m;
    }

    //unlit, uses vertex colour: Sprites/Default is always in the build (Graphics settings)
    static Shader ParticleShader()
    {
        return Shader.Find("Sprites/Default");
    }

    static void MakePart(string name, Transform parent, LowPolyMesh mesh, Material[] mats)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh.ToMesh(name);
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }

    static ParticleSystem MakeParticles(string name, Transform parent, Vector3 localPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   //stays behind as the gun moves
        main.maxParticles = 100;
        main.startColor = Color.white;

        var emission = ps.emission;
        emission.rateOverTime = 0f;   //bursts come from Emit()

        //fade out
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        if (particleMat == null)
            particleMat = new Material(ParticleShader());
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = particleMat;   //square particles, fits the low-poly look
        r.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
        return ps;
    }

    //LOW-POLY MESH BUILDER
    //every face gets its own vertices so it's flat shaded, one submesh per colour
    class LowPolyMesh
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<int>[] tris;

        public LowPolyMesh(int colours)
        {
            tris = new List<int>[colours];
            for (int i = 0; i < colours; i++)
                tris[i] = new List<int>();
        }

        //triangle facing away from 'inside'
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int colour)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f)
            {
                Vector3 s = b;
                b = c;
                c = s;
                n = -n;
            }
            n.Normalize();
            int start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            normals.Add(n);
            normals.Add(n);
            normals.Add(n);
            tris[colour].Add(start);
            tris[colour].Add(start + 1);
            tris[colour].Add(start + 2);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, int colour)
        {
            Tri(a, b, c, inside, colour);
            Tri(a, c, d, inside, colour);
        }

        public void Box(Vector3 centre, Vector3 size, Quaternion rot, int colour)
        {
            Vector3 h = size * 0.5f;
            Vector3[] c = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                c[i] = centre + rot * corner;
            }
            Quad(c[0], c[1], c[3], c[2], centre, colour);   //back
            Quad(c[4], c[5], c[7], c[6], centre, colour);   //front
            Quad(c[0], c[1], c[5], c[4], centre, colour);   //bottom
            Quad(c[2], c[3], c[7], c[6], centre, colour);   //top
            Quad(c[0], c[2], c[6], c[4], centre, colour);   //left
            Quad(c[1], c[3], c[7], c[5], centre, colour);   //right
        }

        //n-sided tube along z from z0 (radius r0) to z1 (radius r1), capped
        public void Prism(int sides, float r0, float r1, float z0, float z1, Vector3 offset, int colour, float spinDeg = 0f)
        {
            Vector3 axisMid = offset + new Vector3(0f, 0f, (z0 + z1) * 0.5f);
            Vector3 c0 = offset + new Vector3(0f, 0f, z0);
            Vector3 c1 = offset + new Vector3(0f, 0f, z1);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a0 = RingPoint(i, sides, r0, z0, offset, spinDeg);
                Vector3 b0 = RingPoint(i + 1, sides, r0, z0, offset, spinDeg);
                Vector3 a1 = RingPoint(i, sides, r1, z1, offset, spinDeg);
                Vector3 b1 = RingPoint(i + 1, sides, r1, z1, offset, spinDeg);
                Quad(a0, b0, b1, a1, axisMid, colour);
                Tri(c0, a0, b0, c0 + Vector3.forward, colour);   //back cap faces -z
                Tri(c1, a1, b1, c1 - Vector3.forward, colour);   //front cap faces +z
            }
        }

        //flat ring (washer) around z between inner and outer radius
        public void Ring(int sides, float inner, float outer, float z0, float z1, Vector3 offset, int colour, float spinDeg = 0f)
        {
            Vector3 mid = offset + new Vector3(0f, 0f, (z0 + z1) * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                Vector3 o0a = RingPoint(i, sides, outer, z0, offset, spinDeg), o0b = RingPoint(i + 1, sides, outer, z0, offset, spinDeg);
                Vector3 o1a = RingPoint(i, sides, outer, z1, offset, spinDeg), o1b = RingPoint(i + 1, sides, outer, z1, offset, spinDeg);
                Vector3 i0a = RingPoint(i, sides, inner, z0, offset, spinDeg), i0b = RingPoint(i + 1, sides, inner, z0, offset, spinDeg);
                Vector3 i1a = RingPoint(i, sides, inner, z1, offset, spinDeg), i1b = RingPoint(i + 1, sides, inner, z1, offset, spinDeg);
                Quad(o0a, o0b, o1b, o1a, mid, colour);                          //outside
                Vector3 innerFace = (i0a + i0b + i1a + i1b) * 0.25f;
                Quad(i0a, i0b, i1b, i1a, innerFace + (innerFace - mid), colour); //inside, faces the axis
                Quad(o0a, o0b, i0b, i0a, mid + Vector3.forward, colour);       //back face
                Quad(o1a, o1b, i1b, i1a, mid - Vector3.forward, colour);       //front face
            }
        }

        //20-face icosphere (subdivision 0), slightly lumpy hand
        public void Ico(Vector3 centre, float radius, int colour)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] v =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            for (int i = 0; i < v.Length; i++)
                v[i] = centre + v[i].normalized * radius;
            for (int i = 0; i < f.Length; i += 3)
                Tri(v[f[i]], v[f[i + 1]], v[f[i + 2]], centre, colour);
        }

        static Vector3 RingPoint(int i, int sides, float r, float z, Vector3 offset, float spinDeg)
        {
            float a = (spinDeg + i * 360f / sides) * Mathf.Deg2Rad;
            return offset + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
        }

        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.subMeshCount = tris.Length;
            for (int i = 0; i < tris.Length; i++)
                m.SetTriangles(tris[i], i);
            m.RecalculateBounds();
            return m;
        }
    }
}
