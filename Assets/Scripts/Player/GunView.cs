// ============================================================
// Title:       GunView
// Version:     1.0
// Written by:  Ashar
// Description: A gun with its own model that the player holds while
//              it's equipped (AK67, Deathmachine). Goes on the gun's
//              prefab (Models/Guns), and that prefab goes in the
//              Model box of its ShooterData. PlayerCombat makes it.
//              The gun's Animator (Animations/Guns) has the moving:
//              Equip, PutAway, Idle, Fire, Reload and Spin (barrels).
//              This only plays them, points the gun at the aim and
//              sets off the flash, sparks, casings and smoke.
//              The grips are bones, so the hands follow the gun, and
//              in Reload the left hand goes with the magazine.
// ============================================================

using UnityEngine;

public class GunView : HeldGun
{
    [Header("Holding")]
    public Vector3 holdOffset;           //right, up, forward
    public float turnSharpness = 18f;    //lower feels heavier

    [Header("Parts (bones of the model)")]
    public Animator animator;
    public Transform muzzle;
    public Transform rightGrip;
    public Transform leftGrip;

    [Header("Barrels (only guns that spin)")]
    public float turnsPerSecond = 0f;

    [Header("Effects")]
    public ParticleSystem flash;
    public ParticleSystem sparks;
    public ParticleSystem casings;
    public ParticleSystem smoke;         //after a long burst
    public Light flashLight;
    public float flashPower = 4f;

    //same length as the clips
    const float EquipTime = 0.25f;
    const float PutAwayTime = 0.15f;

    static readonly int ReloadRate = Animator.StringToHash("ReloadRate");
    static readonly int SpinRate = Animator.StringToHash("SpinRate");

    private PlayerCombat combat;
    private Rigidbody playerBody;
    private bool held;
    private bool equipped;
    private float equipAmount;
    private Vector3 targetAim = Vector3.forward;
    private Quaternion aim = Quaternion.identity;
    private float reloadDone;
    private float flashAmount;
    private float heat;                  //goes up with every shot
    private float lastShot;
    private Vector3 rightSpot;
    private Vector3 leftSpot;

    //making it
    public static GunView Create(GunView prefab, PlayerCombat owner)
    {
        GunView gun = Instantiate(prefab);
        gun.name = prefab.name;
        gun.combat = owner;
        gun.playerBody = owner.GetComponent<Rigidbody>();
        gun.held = true;
        gun.animator.gameObject.SetActive(false);
        return gun;
    }

    void Awake()
    {
        if (flashLight != null)
            flashLight.enabled = false;
    }

    //for the hands
    public override float InHand
    {
        get { return equipAmount; }
    }

    public override bool Steady
    {
        get { return true; }
    }

    public override Vector3 RightGrip
    {
        get { return rightSpot; }
    }

    public override Vector3 LeftGrip
    {
        get { return leftSpot; }
    }

    //for shooting
    public override bool Ready
    {
        get { return equipAmount > 0.6f && Time.time >= reloadDone; }
    }

    //muzzle position at a set height so shots fly flat
    public override Vector3 MuzzlePoint(float height)
    {
        Vector3 p = muzzle.position;
        p.y = height;
        return p;
    }

    public override void SetState(bool show, Vector3 aimDirection, float ammoLeft, Color shotColour)
    {
        if (aimDirection.sqrMagnitude > 0.001f)
            targetAim = aimDirection;
        if (show == equipped)
            return;

        equipped = show;
        if (show)
        {
            if (equipAmount <= 0f)
                aim = Quaternion.LookRotation(targetAim);
            reloadDone = 0f;
            heat = 0f;
            animator.gameObject.SetActive(true);
            animator.Play("Equip", 0, 0f);
        }
        else if (animator.gameObject.activeSelf)
            animator.Play("PutAway", 0, 0f);
    }

    public override void OnFire(Color shotColour, float timeBetweenShots)
    {
        if (!animator.gameObject.activeSelf)
            return;

        if (equipAmount >= 1f)
            animator.Play("Fire", 0, 0f);

        shotColour.a = 1f;
        flashAmount = 1f;
        heat = Mathf.Min(1f, heat + 0.05f);
        lastShot = Time.time;
        if (flashLight != null)
            flashLight.color = shotColour;
        Emit(flash, 1, Color.Lerp(shotColour, Color.white, 0.45f));
        Emit(sparks, 4, Color.Lerp(shotColour, Color.white, 0.3f));
        if (casings != null)
            casings.Emit(1);
    }

    static void Emit(ParticleSystem ps, int count, Color colour)
    {
        if (ps == null)
            return;
        var main = ps.main;
        main.startColor = colour;
        ps.Emit(count);
    }

    public override void OnReload(float seconds)
    {
        if (!animator.gameObject.activeSelf || seconds <= 0f)
            return;
        reloadDone = Time.time + seconds;
        animator.SetFloat(ReloadRate, 1f / seconds);   //clip is 1 second long
        animator.CrossFadeInFixedTime("Reload", 0.05f, 0, 0f);
    }

    public override void SetSpin(float amount)
    {
        if (turnsPerSecond > 0f && animator.gameObject.activeSelf)
            animator.SetFloat(SpinRate, amount * turnsPerSecond);
    }

    //following the player
    void LateUpdate()
    {
        if (!held)
            return;
        if (combat == null)
        {
            Destroy(gameObject);
            return;
        }

        float dt = Time.deltaTime;
        equipAmount = Mathf.MoveTowards(equipAmount, equipped ? 1f : 0f, dt / (equipped ? EquipTime : PutAwayTime));
        if (equipAmount <= 0f && !equipped)
        {
            if (animator.gameObject.activeSelf)
                animator.gameObject.SetActive(false);
            if (flashLight != null)
                flashLight.enabled = false;
            return;
        }

        aim = Quaternion.Slerp(aim, Quaternion.LookRotation(targetAim), 1f - Mathf.Exp(-turnSharpness * dt));

        Vector3 velocity = playerBody != null ? playerBody.velocity : Vector3.zero;
        velocity.y = 0f;
        float moving = Mathf.Clamp01(velocity.magnitude / 6f);
        float bob = Mathf.Sin(Time.time * 7.6f) * 0.014f * moving;
        float sway = Mathf.Sin(Time.time * 3.8f) * 4f * moving;

        transform.position = combat.transform.position + aim * (PlayerModel.GunHold + holdOffset) + Vector3.up * bob;
        transform.rotation = aim * Quaternion.Euler(0f, sway, sway * 0.5f);
        rightSpot = rightGrip.position - combat.transform.position;
        leftSpot = leftGrip.position - combat.transform.position;

        flashAmount = Mathf.MoveTowards(flashAmount, 0f, dt * 14f);
        if (flashLight != null)
        {
            flashLight.intensity = flashAmount * flashPower;
            flashLight.enabled = flashAmount > 0.01f;
        }

        //smokes once it stops firing
        bool firing = Time.time - lastShot < 0.25f;
        if (!firing)
            heat = Mathf.MoveTowards(heat, 0f, dt * 0.5f);
        if (smoke != null)
        {
            var emission = smoke.emission;
            emission.rateOverTime = firing || heat < 0.15f ? 0f : 22f * heat;
        }
    }
}
