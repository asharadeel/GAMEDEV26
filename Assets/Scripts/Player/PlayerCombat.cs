// ============================================================
// Title:       PlayerCombat
// Version:     2.3
// Written by:  Ashar
// Updated by:  cthullu96 (v1.7: capsule fist shows while punch is selected)
//              Ali (v1.9: shooter magazine + reload, shooter upgrade bars,
//              v2.0: special slot removed (abilities on Q/E), aim shared with PlayerAbilities)
//              cthullu96 (v2.1: input system package)
//              ai use: input system change written with claude (anthropic), owner cthullu96
//              Ali (v2.2: the player holds an animated raygun (RaygunView), shots come out of its muzzle,
//              v2.3: shots show as glowing LazerBolts)
// Description: Aiming, weapon slots and attacking. Each weapon
//              uses the stats of its current upgrade level.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

//goes on the Player. slot 1 shooter, slot 2 melee
[RequireComponent(typeof(PlayerStats))]
public class PlayerCombat : MonoBehaviour
{
    public Camera cam;

    [Header("Aim Arrow")]
    public Transform aimArrow;          //optional
    public float arrowDistance = 1f;
    public float arrowHeight = -0.45f;  //negative = near the floor
    public float arrowSpin = 0f;        //extra turn if the image doesn't point up

    [Header("Punch")]
    public Color fistColour = new Color(0.85f, 0.7f, 0.55f);

    //combat state
    private PlayerStats stats;
    private GameObject fist;
    private RaygunView raygun;
    private float punchTime = -10f;
    private Vector3 aimDirection = Vector3.forward;
    private float nextAttackTime;

    //magazine
    private ShooterData loadedGun;
    private int shotsLeft;
    private float reloadDoneTime;
    private float reloadLength;

    public bool Reloading
    {
        get { return Time.time < reloadDoneTime; }
    }

    //STARTING PROCEDURES
    void Start()
    {
        stats = GetComponent<PlayerStats>();
        if (cam == null)
            cam = Camera.main;

        MakeFist();
        raygun = RaygunView.Create(this);
    }

    //INPUT
    void Update()
    {
        aimDirection = GetAimDirection();
        UpdateArrow();
        UpdateFist();
        UpdateRaygun();

        //no switching or attacking while a menu is open
        if (PlayerController.uiEnabled)
            return;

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

        //clicking on UI shouldn't also shoot
        bool clickOnUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (GameInput.Attack.IsPressed() && !clickOnUI)
            Attack();
    }

    //ATTACK
    public void Attack()
    {
        if (Time.time < nextAttackTime)
            return;

        ItemDatabase db = ItemDatabase.Instance;
        PlayerProfile p = stats.Profile;

        if (p.SelectedWeapon == 0)
        {
            //shooter
            ShooterData gun = db.Get<ShooterData>(p.EquippedShooter);
            LazerData lazer = GetLazer(gun);
            if (lazer == null)
                return;

            CheckMagazine(gun);
            if (Reloading)
                return;

            shotsLeft--;
            nextAttackTime = Time.time + 1f / ProfileManager.GetStat(gun, ShooterStat.FireRate);
            Fire(lazer.model, lazer.size, lazer.rotationOffset, ProfileManager.GetStat(gun, ShooterStat.BulletSpeed),
                 ProfileManager.GetStat(gun, ShooterStat.Damage), lazer.distance, 0f, lazer.pierce, LazerColour(lazer));
            if (raygun != null)
                raygun.OnFire(LazerColour(lazer), 1f / ProfileManager.GetStat(gun, ShooterStat.FireRate));

            if (shotsLeft <= 0)
                Reload(gun);
        }
        else
        {
            //melee
            MeleeData melee = db.Get<MeleeData>(p.EquippedMelee);
            if (!ProfileManager.Owns(melee))
                return;

            MeleeLevel m = melee.AtLevel(ProfileManager.GetLevel(melee));
            nextAttackTime = Time.time + 1f / m.fireRate;
            Swing(m);
        }
    }

    //AIM / WEAPON INFO
    public Vector3 AimDirection
    {
        get { return aimDirection; }
    }

    public Vector3 ShotOrigin()
    {
        return transform.position + aimDirection * (PlayerRadius() + 0.3f);
    }

    //null if the gun isn't owned
    public static LazerData GetLazer(ShooterData shooter)
    {
        if (!ProfileManager.Owns(shooter))
            return null;
        return shooter.LazerAt(ProfileManager.GetLevel(shooter, ShooterStat.Lazer));
    }

    //HUD ammo text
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

    //MAGAZINE
    //different gun starts with a full magazine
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
        if (raygun != null)
            raygun.OnReload(seconds);
    }

    //FIRE / SWING
    void Fire(GameObject model, float size, Vector3 rotationOffset, float speed, float damage, float distance, float radius, int pierce, Color colour)
    {
        Projectile shot = Projectile.Spawn(model, MuzzleOrigin(), aimDirection, size, rotationOffset, speed, damage, distance, radius, false, pierce);
        if (shot != null)
            shot.AttachBolt(colour, size);   //glowing bolt, trail and hit effects
    }

    //shots come out of the raygun's muzzle (at the player's height so they fly flat),
    //unless the gun is away or poking through a wall
    Vector3 MuzzleOrigin()
    {
        if (raygun == null || !raygun.Ready)
            return ShotOrigin();

        Vector3 muzzle = raygun.MuzzlePoint(transform.position.y);
        if (Physics.Linecast(transform.position, muzzle, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform))
            return ShotOrigin();
        return muzzle;
    }

    //RAYGUN
    //shows the gun while the shooter is selected and owned, with the ammo left on its energy cell
    void UpdateRaygun()
    {
        if (raygun == null || stats == null)
            return;

        PlayerProfile p = stats.Profile;
        ShooterData gun = p.SelectedWeapon == 0 ? ItemDatabase.Instance.Get<ShooterData>(p.EquippedShooter) : null;
        LazerData lazer = gun != null ? GetLazer(gun) : null;
        if (lazer == null)
        {
            raygun.SetState(false, aimDirection, 1f, Color.red);
            return;
        }

        CheckMagazine(gun);
        float ammo = Reloading
            ? 1f - (reloadDoneTime - Time.time) / Mathf.Max(0.01f, reloadLength)
            : (float)shotsLeft / Mathf.Max(1, gun.magazineSize);
        raygun.SetState(true, aimDirection, ammo, LazerColour(lazer));
    }

    //the lazer's own colour (from its model's material), for the gun's glow and sparks
    static Color LazerColour(LazerData lazer)
    {
        Renderer r = lazer != null && lazer.model != null ? lazer.model.GetComponentInChildren<Renderer>() : null;
        return r != null && r.sharedMaterial != null ? r.sharedMaterial.color : new Color(1f, 0.2f, 0.2f);
    }

    void Swing(MeleeLevel melee)
    {
        Vector3 centre = transform.position + aimDirection * (PlayerRadius() + melee.radius * 0.5f);

        Damage.HitArea(centre, melee.radius, melee.damage);

        punchTime = Time.time;   //fist jab

        //punch has no model
        if (melee.model != null)
            Destroy(Instantiate(melee.model, centre, Quaternion.LookRotation(aimDirection)), 0.15f);
    }

    float PlayerRadius()
    {
        Collider col = GetComponent<Collider>();
        return col != null ? col.bounds.extents.x : 0.5f;
    }

    //FIST
    void MakeFist()
    {
        fist = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        fist.name = "Fist";
        Destroy(fist.GetComponent<Collider>());
        fist.GetComponent<Renderer>().material.color = fistColour;
        fist.transform.SetParent(transform, false);

        //same size at any player scale
        float s = transform.lossyScale.x;
        fist.transform.localScale = new Vector3(0.35f, 0.4f, 0.35f) / s;
        fist.SetActive(false);
    }

    void UpdateFist()
    {
        if (fist == null || stats == null)
            return;

        PlayerProfile p = stats.Profile;
        bool show = p.SelectedWeapon == 1 && p.EquippedMelee == "punch";
        fist.SetActive(show);
        if (!show)
            return;

        float jab = Time.time - punchTime < 0.12f ? 0.6f : 0f;
        fist.transform.position = transform.position + aimDirection * (PlayerRadius() + 0.3f + jab);
        fist.transform.rotation = Quaternion.LookRotation(aimDirection) * Quaternion.Euler(90f, 0f, 0f);
    }

    //AIMING
    void UpdateArrow()
    {
        if (aimArrow == null)
            return;

        aimArrow.position = transform.position + aimDirection * arrowDistance + Vector3.up * arrowHeight;

        //flat on the ground, top pointing along the aim
        aimArrow.rotation = Quaternion.LookRotation(aimDirection) * Quaternion.Euler(90f, 0f, arrowSpin);
    }

    //mouse on a flat plane at the player's height
    Vector3 GetAimDirection()
    {
        Ray ray = cam.ScreenPointToRay(GameInput.PointerPosition);
        Plane ground = new Plane(Vector3.up, transform.position);

        if (ground.Raycast(ray, out float distance))
        {
            Vector3 dir = ray.GetPoint(distance) - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                return dir.normalized;
        }
        return aimDirection;
    }

    //TESTING
    [ContextMenu("Unlock All Weapons (testing)")]
    void UnlockAll()
    {
        foreach (WeaponData weapon in ItemDatabase.Instance.GetAll<WeaponData>())
            ProfileManager.Profile.AddOwned(weapon.id);
        Debug.Log("Unlocked all weapons.");
    }
}
