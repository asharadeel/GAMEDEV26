// ============================================================
// Title:       PlayerCombat
// Version:     2.8
// Written by:  Ashar
// Updated by:  cthullu96 (v1.7: capsule fist shows while punch is selected)
//              Ali (v1.9: shooter magazine + reload, shooter upgrade bars,
//              v2.0: special slot removed (abilities on Q/E), aim shared with PlayerAbilities)
//              cthullu96 (v2.1: input system package)
//              ai use: input system change written with claude (anthropic), owner cthullu96
//              Ali (v2.2: the player holds an animated raygun (RaygunView), shots come out of its muzzle,
//              v2.3: shots show as glowing LazerBolts)
//              Ashar (v2.4: red glow round the player on each shot, lazer colour comes from its data,
//              v2.5: the professor holds the gun, punches, kicks and swings, no more floating fist,
//              v2.6: guns with their own model (AK67, Deathmachine), barrels that spin up
//              before they fire, bullets as well as lazers)
//              Davud Jabiyev (v2.7: no attacking while blocking, v2.8: weapon mastery adds damage)
//              ai use: claude opus 5.6 (claude code) used for planning, small code examples and debugging, owner Davud Jabiyev
// Description: Aiming, weapon slots and attacking. Each weapon
//              uses the stats of its current upgrade level.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

//goes on the player, slot 1 shooter, slot 2 melee
[RequireComponent(typeof(PlayerStats))]
public class PlayerCombat : MonoBehaviour
{
    public Camera cam;

    [Header("Aim Arrow")]
    public Transform aimArrow;
    public float arrowDistance = 1f;
    public float arrowHeight = -0.45f;  //negative is nearer the floor
    public float arrowSpin = 0f;        //extra turn if the image doesnt point up

    private PlayerStats stats;
    private PlayerDefend defend;
    private PlayerModel body;
    private HeldGun heldGun;                 //gun in use
    private readonly Dictionary<ShooterData, HeldGun> guns = new Dictionary<ShooterData, HeldGun>();
    private Vector3 aimDirection = Vector3.forward;
    private float nextAttackTime;

    private ShooterData loadedGun;
    private int shotsLeft;
    private float reloadDoneTime;
    private float reloadLength;

    //barrel spin, 0 still, 1 full speed
    private float spin;

    //for the admin panel
    public static bool endlessAmmo = false;
    public static float spinUpScale = 1f;    //0 fires straight away

    public bool Reloading
    {
        get { return Time.time < reloadDoneTime; }
    }

    //starting procedures
    void Start()
    {
        stats = GetComponent<PlayerStats>();
        defend = GetComponent<PlayerDefend>();
        if (cam == null)
            cam = Camera.main;

        body = GetComponentInChildren<PlayerModel>();
    }

    //input
    void Update()
    {
        aimDirection = GetAimDirection();
        UpdateArrow();
        UpdateGun();

        //no attacking while a menu is open
        if (PlayerController.uiEnabled)
        {
            UpdateSpin(false);
            return;
        }

        if (GameInput.Weapon1.WasPressedThisFrame()) stats.Profile.SelectedWeapon = 0;
        if (GameInput.Weapon2.WasPressedThisFrame()) stats.Profile.SelectedWeapon = 1;

        if (GameInput.Reload.WasPressedThisFrame() && stats.Profile.SelectedWeapon == 0)
        {
            ShooterData gun = ItemDatabase.Instance.Get<ShooterData>(stats.Profile.EquippedShooter);
            if (GetLazer(gun) != null)
            {
                CheckMagazine(gun);
                Reload(gun);
            }
        }

        //dont shoot when clicking ui
        bool clickOnUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool attacking = GameInput.Attack.IsPressed() && !clickOnUI && !defend.IsBlocking;
        UpdateSpin(attacking);
        if (attacking)
            Attack();
    }

    //attack
    public void Attack()
    {
        if (Time.time < nextAttackTime)
            return;

        ItemDatabase db = ItemDatabase.Instance;
        PlayerProfile p = stats.Profile;

        if (p.SelectedWeapon == 0)
        {
            ShooterData gun = db.Get<ShooterData>(p.EquippedShooter);
            LazerData lazer = GetLazer(gun);
            if (lazer == null)
                return;

            CheckMagazine(gun);
            if (Reloading || !SpunUp(gun))
                return;

            if (!endlessAmmo)
                shotsLeft--;

            //counts from when the shot was due so fast guns dont lose shots
            float interval = 1f / ProfileManager.GetStat(gun, ShooterStat.FireRate);
            nextAttackTime = Mathf.Max(nextAttackTime, Time.time - Time.deltaTime) + interval;
            Fire(lazer, ProfileManager.GetStat(gun, ShooterStat.BulletSpeed), ProfileManager.GetStat(gun, ShooterStat.Damage) * WeaponMastery.DamageMultiplier(gun.id));
            Effects.Release(transform);
            if (heldGun != null)
                heldGun.OnFire(LazerColour(lazer), interval);

            if (shotsLeft <= 0)
                Reload(gun);
        }
        else
        {
            MeleeData melee = db.Get<MeleeData>(p.EquippedMelee);
            if (!ProfileManager.Owns(melee))
                return;

            MeleeLevel m = melee.AtLevel(ProfileManager.GetLevel(melee));
            nextAttackTime = Time.time + 1f / m.fireRate;
            Swing(melee, m);
        }
    }

    //aim and weapon info
    public Vector3 AimDirection
    {
        get { return aimDirection; }
    }

    public Vector3 ShotOrigin()
    {
        return ShotCentre + aimDirection * (PlayerRadius() + 0.3f);
    }

    //height shots fly at
    Vector3 ShotCentre
    {
        get { return transform.position + Vector3.up * PlayerModel.GunHold.y; }
    }

    //melee weapon in use, null if the gun is out
    public MeleeData SelectedMelee
    {
        get
        {
            if (stats == null || stats.Profile.SelectedWeapon != 1 || ItemDatabase.Instance == null)
                return null;
            MeleeData melee = ItemDatabase.Instance.Get<MeleeData>(stats.Profile.EquippedMelee);
            return ProfileManager.Owns(melee) ? melee : null;
        }
    }

    //null if the gun isnt owned
    public static LazerData GetLazer(ShooterData shooter)
    {
        if (!ProfileManager.Owns(shooter))
            return null;
        return shooter.LazerAt(ProfileManager.GetLevel(shooter, ShooterStat.Lazer));
    }

    //hud ammo text
    public string AmmoLabel()
    {
        if (stats == null || stats.Profile.SelectedWeapon != 0)
            return "";

        ShooterData gun = ItemDatabase.Instance.Get<ShooterData>(stats.Profile.EquippedShooter);
        if (GetLazer(gun) == null)
            return "";

        CheckMagazine(gun);
        return Reloading ? "Reloading..." : shotsLeft + " / " + gun.magazineSize;
    }

    //new gun starts with a full magazine
    void CheckMagazine(ShooterData gun)
    {
        if (gun == loadedGun)
            return;
        loadedGun = gun;
        shotsLeft = gun.magazineSize;
        reloadDoneTime = 0f;
    }

    void Reload(ShooterData gun)
    {
        if (Reloading || shotsLeft >= gun.magazineSize)
            return;
        float seconds = Mathf.Max(0f, ProfileManager.GetStat(gun, ShooterStat.ReloadTime));
        reloadDoneTime = Time.time + seconds;
        reloadLength = seconds;
        shotsLeft = gun.magazineSize;
        if (heldGun != null)
            heldGun.OnReload(seconds);
    }

    //barrels speed up while attack is held and slow down after
    void UpdateSpin(bool attacking)
    {
        ShooterData gun = SelectedGun();
        if (gun == null || gun.spinUp <= 0f)
        {
            spin = 0f;
            return;
        }

        float seconds = Mathf.Max(0.01f, gun.spinUp * spinUpScale);
        if (attacking && !Reloading)
            spin = Mathf.MoveTowards(spin, 1f, Time.deltaTime / seconds);
        else
            spin = Mathf.MoveTowards(spin, 0f, Time.deltaTime / (gun.spinUp * 1.5f));
        if (heldGun != null)
            heldGun.SetSpin(spin);
    }

    bool SpunUp(ShooterData gun)
    {
        return gun.spinUp <= 0f || spin >= 1f;
    }

    //fire and swing
    void Fire(LazerData lazer, float speed, float damage)
    {
        Projectile shot = Projectile.Spawn(lazer.model, MuzzleOrigin(), aimDirection, lazer.size, lazer.rotationOffset,
                                           speed, damage, lazer.distance, 0f, false, lazer.pierce);
        if (shot == null)
            return;
        if (lazer.bullet)
            shot.SetHitLook(LazerColour(lazer), lazer.size);
        else
            shot.AttachBolt(LazerColour(lazer), lazer.size);
    }

    //shots start at the muzzle unless its away or in a wall
    Vector3 MuzzleOrigin()
    {
        if (heldGun == null || !heldGun.Ready)
            return ShotOrigin();

        Vector3 muzzle = heldGun.MuzzlePoint(ShotCentre.y);
        if (Physics.Linecast(ShotCentre, muzzle, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform))
            return ShotOrigin();
        return muzzle;
    }

    //equipped gun if slot 1 is selected and its owned
    ShooterData SelectedGun()
    {
        if (stats == null || stats.Profile.SelectedWeapon != 0 || ItemDatabase.Instance == null)
            return null;
        ShooterData gun = ItemDatabase.Instance.Get<ShooterData>(stats.Profile.EquippedShooter);
        return gun != null && GetLazer(gun) != null ? gun : null;
    }

    //makes a gun the first time its used, no model means the raygun
    HeldGun GunFor(ShooterData gun)
    {
        if (guns.TryGetValue(gun, out HeldGun made) && made != null)
            return made;
        GunView prefab = gun.model != null ? gun.model.GetComponent<GunView>() : null;
        if (prefab != null)
            made = GunView.Create(prefab, this);
        else
            made = RaygunView.Create(this);
        guns[gun] = made;
        return made;
    }

    //shows the selected gun and puts the others away
    void UpdateGun()
    {
        ShooterData gun = SelectedGun();
        HeldGun use = gun != null ? GunFor(gun) : null;
        foreach (HeldGun other in guns.Values)
            if (other != null && other != use)
                other.SetState(false, aimDirection, 1f, Color.red);
        if (use == null)
            return;

        if (use != heldGun)
        {
            heldGun = use;
            if (body != null)
                body.Hold(use);
        }

        CheckMagazine(gun);
        float ammo = Reloading
            ? 1f - (reloadDoneTime - Time.time) / Mathf.Max(0.01f, reloadLength)
            : (float)shotsLeft / Mathf.Max(1, gun.magazineSize);
        use.SetState(true, aimDirection, ammo, LazerColour(GetLazer(gun)));
    }

    static Color LazerColour(LazerData lazer)
    {
        return lazer != null ? lazer.colour : new Color(1f, 0.2f, 0.2f);
    }

    void Swing(MeleeData weapon, MeleeLevel melee)
    {
        Vector3 centre = transform.position + aimDirection * (PlayerRadius() + melee.radius * 0.5f);

        Damage.HitArea(centre, melee.radius, melee.damage * WeaponMastery.DamageMultiplier(weapon.id));

        if (body != null)
            body.Attack(weapon.move, melee.fireRate);

        //extra model shown on a hit
        if (melee.model != null)
            Destroy(Instantiate(melee.model, centre, Quaternion.LookRotation(aimDirection)), 0.15f);
    }

    float PlayerRadius()
    {
        Collider col = GetComponent<Collider>();
        return col != null ? col.bounds.extents.x : 0.5f;
    }

    //aiming
    void UpdateArrow()
    {
        if (aimArrow == null)
            return;

        aimArrow.position = transform.position + aimDirection * arrowDistance + Vector3.up * arrowHeight;

        //flat on the ground, pointing at the aim
        aimArrow.rotation = Quaternion.LookRotation(aimDirection) * Quaternion.Euler(90f, 0f, arrowSpin);
    }

    //where the mouse is at shot height
    Vector3 GetAimDirection()
    {
        Ray ray = cam.ScreenPointToRay(GameInput.PointerPosition);
        Plane ground = new Plane(Vector3.up, ShotCentre);

        if (ground.Raycast(ray, out float distance))
        {
            Vector3 dir = ray.GetPoint(distance) - ShotCentre;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                return dir.normalized;
        }
        return aimDirection;
    }

    //testing
    [ContextMenu("Unlock All Weapons (testing)")]
    void UnlockAll()
    {
        foreach (WeaponData weapon in ItemDatabase.Instance.GetAll<WeaponData>())
            ProfileManager.Profile.AddOwned(weapon.id);
        Debug.Log("Unlocked all weapons.");
    }
}
