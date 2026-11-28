// ============================================================
// Title:       AdminPanelSections
// Version:     1.0
// Written by:  Claude (Anthropic), for Ashar
//              ai use: written by claude (anthropic) with claude code, owner Ashar
// Description: TESTING ONLY. Every control on the admin panel, one
//              method per section. The panel is rebuilt on every
//              scene load, so sections can check what the scene has
//              (player, day/night, mobs...).
//
//              ADDING A CONTROL: when you add something that can be
//              tuned (a player stat, camera setting, currency, item,
//              world setting), add a row to the matching section
//              here, or a new section method called from
//              BuildSections(). Row helpers (in AdminPanel.cs):
//                Header("Title")                    section title
//                Info(() => "text")                 live grey text
//                Note("text")                       fixed grey text
//                Buttons(("Label", () => ...), ...) row of buttons
//                SliderRow(label, min, max, get, set, format, whole)
//                ToggleRow(label, get, set)
//                FieldRow(label, get, apply, contentType)
//              Then list it in PROJECT_NOTES.md (Admin Panel).
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class AdminPanel
{
    const float DefaultSpeed = 5f;   // PlayerProfile's starting speed

    //scene objects (found again on every scene load)
    private PlayerController player;
    private Rigidbody rb;
    private Collider col;
    private PlayerStats stats;
    private DayNight dayNight;

    //cheats (kept across scenes)
    private bool noclip;
    private float noclipSpeed = 10f;
    private bool invincible;
    private bool freezeSurvival;
    private bool snapSpeed;
    private bool clickTeleport;
    private Vector3? savedSpot;
    private float fps;

    //the scene's own camera values, for Reset camera
    private PlayerController.CameraSettings cameraDefaults;

    static PlayerProfile P
    {
        get { return ProfileManager.Profile; }
    }

    PlayerController.CameraSettings C
    {
        get { return player.cameraSettings; }
    }

    //SECTIONS (top to bottom on the panel)
    void BuildSections()
    {
        InfoSection();
        PlayerSection();
        CheatSection();
        SurvivalSection();
        PositionSection();
        CameraSection();
        CurrencySection();
        ItemSection();
        WorldSection();
        SceneSection();
    }

    void InfoSection()
    {
        Header("Info");
        Info(() => "Scene: " + SceneManager.GetActiveScene().name);
        Info(() => ProfileManager.HasProfile
            ? "Profile: " + P.PlayerName + " (slot " + (ProfileManager.CurrentSlot + 1) + ")"
            : "Profile: none picked (testing save, profile.json)");
        Info(() => "FPS: " + Mathf.RoundToInt(fps));
    }

    void PlayerSection()
    {
        Header("Player");
        if (player == null)
        {
            Note("No player in this scene");
            return;
        }

        SliderRow("Speed", 0f, 30f, () => P.Speed, v => P.Speed = snapSpeed ? Mathf.Round(v) : v, "0.0");
        FieldRow("Exact speed", () => Num(P.Speed), s =>
        {
            if (TryNumber(s, out float v))
                P.Speed = v;
        });
        ToggleRow("Snap speed to whole numbers", () => snapSpeed, v =>
        {
            snapSpeed = v;
            if (v)
                P.Speed = Mathf.Round(P.Speed);
        });
        Buttons(("Round speed", () => P.Speed = Mathf.Round(P.Speed)),
                ("Reset (" + DefaultSpeed + ")", () => P.Speed = DefaultSpeed));
        SliderRow("Sprint x", 1f, 5f, () => player.sprintMultiplier, v => player.sprintMultiplier = v, "0.0");
        SliderRow("Jump force", 0f, 30f, () => player.jumpForce, v => player.jumpForce = v, "0.0");
        Info(() =>
        {
            Vector3 v = rb != null ? rb.velocity : Vector3.zero;
            return "Moving at " + Num(new Vector2(v.x, v.z).magnitude, "0.0") + " (vertical " + Num(v.y, "0.0") + ")";
        });
    }

    void CheatSection()
    {
        Header("Collision and stats");
        if (player == null)
        {
            Note("No player in this scene");
            return;
        }

        ToggleRow("No collision (fly: Space up, Ctrl down)", () => noclip, v => noclip = v);
        SliderRow("Fly speed", 1f, 40f, () => noclipSpeed, v => noclipSpeed = v, "0");
        ToggleRow("Invincible (no damage)", () => invincible, v => invincible = v);
        ToggleRow("Freeze hunger, thirst, stamina", () => freezeSurvival, v => freezeSurvival = v);
        SliderRow("Health", 0f, PlayerProfile.MaxStat, () => P.Health, v => P.Health = v, "0");
        SliderRow("Stamina", 0f, PlayerProfile.MaxStat, () => P.Stamina, v => P.Stamina = v, "0");
        SliderRow("Hunger", 0f, PlayerProfile.MaxStat, () => P.Hunger, v => P.Hunger = v, "0");
        SliderRow("Thirst", 0f, PlayerProfile.MaxStat, () => P.Thirst, v => P.Thirst = v, "0");
        Buttons(("Refill all", () => P.RefillAll()),
                ("Kill player", () =>
                {
                    invincible = false;   // or it would heal straight back
                    P.Health = 0f;
                }));
    }

    //PlayerStats' drain/regen rates, damage tests and the armour shield
    void SurvivalSection()
    {
        Header("Survival");
        if (stats == null)
        {
            Note("No player in this scene");
            return;
        }

        FieldRow("Exact health", () => Num(P.Health), s =>
        {
            if (TryNumber(s, out float v))
                P.Health = v;
        });
        Buttons(("Hit 10", () => stats.TakeDamage(10f)), ("Hit 25", () => stats.TakeDamage(25f)),
                ("Heal 25", () => P.Health += 25f), ("Health 1", () => P.Health = 1f));
        Note("Hits go through armour first, like a mob's (not while invincible)");
        Buttons(("Hunger/thirst to 20", () =>
                {
                    P.Hunger = 20f;   // below Low level: health starts draining
                    P.Thirst = 20f;
                }),
                ("Stamina 0", () => P.Stamina = 0f));

        Note("Rates (seconds per -1 or +1)");
        SliderRow("Hunger drop", 0.1f, 30f, () => stats.hungerDropEvery, v => stats.hungerDropEvery = v, "0.0");
        SliderRow("Thirst drop", 0.1f, 30f, () => stats.thirstDropEvery, v => stats.thirstDropEvery = v, "0.0");
        SliderRow("Health drop", 0.1f, 30f, () => stats.healthDropEvery, v => stats.healthDropEvery = v, "0.0");
        SliderRow("Health regen", 0.1f, 10f, () => stats.regenEvery, v => stats.regenEvery = v, "0.0");
        Note("Levels");
        SliderRow("Low level", 0f, PlayerProfile.MaxStat, () => stats.lowLevel, v => stats.lowLevel = v, "0");
        SliderRow("Well fed level", 0f, PlayerProfile.MaxStat, () => stats.wellFedLevel, v => stats.wellFedLevel = v, "0");
        Note("Stamina (per second)");
        SliderRow("Sprint cost", 0f, 100f, () => stats.sprintCost, v => stats.sprintCost = v, "0");
        SliderRow("Stamina regen", 0f, 100f, () => stats.staminaRegen, v => stats.staminaRegen = v, "0");

        Note("Armour shield (worn armour)");
        Info(() =>
        {
            ArmorData worn = ProfileManager.GetEquippedArmor();
            return worn == null ? "No armour worn" : worn.displayName + ": " + Num(P.ArmorShield, "0") + " / " + Num(worn.healthBonus, "0");
        });
        SliderRow("Shield", 0f, 200f, () => P.ArmorShield, v =>
        {
            ArmorData worn = ProfileManager.GetEquippedArmor();
            P.ArmorShield = worn != null ? Mathf.Min(v, worn.healthBonus) : 0f;
        }, "0");
    }

    void PositionSection()
    {
        Header("Position");
        if (player == null)
        {
            Note("No player in this scene");
            return;
        }

        Info(() => "Now at " + FormatPos(player.transform.position));

        Transform row = Row();
        Label(row, "X Y Z", 0.55f);
        InputField fx = Field(row, "x", InputField.ContentType.DecimalNumber, 1f);
        InputField fy = Field(row, "y", InputField.ContentType.DecimalNumber, 1f);
        InputField fz = Field(row, "z", InputField.ContentType.DecimalNumber, 1f);
        System.Action useCurrent = () =>
        {
            Vector3 p = player.transform.position;
            fx.text = Num(p.x, "0.0");
            fy.text = Num(p.y, "0.0");
            fz.text = Num(p.z, "0.0");
        };
        fieldRefreshers.Add(useCurrent);

        Buttons(("Use current", useCurrent),
                ("Teleport", () =>
                {
                    Vector3 p = player.transform.position;
                    if (TryNumber(fx.text, out float x)) p.x = x;
                    if (TryNumber(fy.text, out float y)) p.y = y;
                    if (TryNumber(fz.text, out float z)) p.z = z;
                    TeleportTo(p);
                }));
        Buttons(("Save spot", () => savedSpot = player.transform.position),
                ("Go to saved", () =>
                {
                    if (savedSpot.HasValue)
                        TeleportTo(savedSpot.Value);
                }));
        Info(() => savedSpot.HasValue ? "Saved spot: " + FormatPos(savedSpot.Value) : "Saved spot: none");

        //shortcuts to known spots, only the ones in this scene show
        List<Transform> spots = new List<Transform>();
        foreach (string name in new[] { "PlayerSpawn", "LandingSpot", "HelperSpot", "DoorSpawn" })
        {
            GameObject go = GameObject.Find(name);
            if (go != null)
                spots.Add(go.transform);
        }
        for (int i = 0; i < spots.Count; i += 2)
        {
            Transform a = spots[i];
            if (i + 1 < spots.Count)
            {
                Transform b = spots[i + 1];
                Buttons(("To " + a.name, () => TeleportTo(a.position + Vector3.up)),
                        ("To " + b.name, () => TeleportTo(b.position + Vector3.up)));
            }
            else
            {
                Buttons(("To " + a.name, () => TeleportTo(a.position + Vector3.up)));
            }
        }

        ToggleRow("Middle click teleports to the mouse", () => clickTeleport, v => clickTeleport = v);
    }

    void CameraSection()
    {
        Header("Camera");
        if (player == null || C.camera == null)
        {
            Note("No player camera in this scene");
            return;
        }

        ToggleRow("Orthographic (off = perspective)", () => C.orthographic, v => C.orthographic = v);
        SliderRow("Ortho size", 2f, 60f, () => C.orthographicSize, v => C.orthographicSize = v, "0.0");
        SliderRow("FOV", 10f, 120f, () => C.fieldOfView, v => C.fieldOfView = v, "0");
        SliderRow("Distance", 5f, 150f, () => C.distance, v => C.distance = v, "0");
        SliderRow("Pitch", 0f, 90f, () => C.pitch, v => C.pitch = v, "0");
        SliderRow("Yaw", 0f, 360f, () => C.yaw, v => C.yaw = v, "0");
        SliderRow("Roll", -180f, 180f, () => C.roll, v => C.roll = v, "0");
        SliderRow("Rotate speed", 0.5f, 15f, () => C.rotateSpeed, v => C.rotateSpeed = v, "0.0");
        Note("Scroll zooms Ortho size, or FOV in perspective");
        Buttons(("Top-down", () => C.pitch = 90f),
                ("Reset camera", () => ResetCamera()));
    }

    void CurrencySection()
    {
        Header("Coins and XP");
        Info(() => "Coins " + P.Coins + "   Level " + P.Level + "   XP " + P.Xp + " / " + P.XpToNextLevel);
        FieldRow("Coins", () => P.Coins.ToString(), s =>
        {
            if (int.TryParse(s, out int v))
                P.Coins = v;
        }, InputField.ContentType.IntegerNumber);
        Buttons(("+100", () => P.Coins += 100), ("+1000", () => P.Coins += 1000),
                ("-100", () => P.Coins -= 100), ("0", () => P.Coins = 0));
        FieldRow("Level", () => P.Level.ToString(), s =>
        {
            if (int.TryParse(s, out int v))
                P.Level = v;
        }, InputField.ContentType.IntegerNumber);
        Buttons(("+250 XP", () => P.AddXp(250)),
                ("+1 level", () => P.AddXp(P.XpToNextLevel - P.Xp)));
    }

    void ItemSection()
    {
        Header("Items");
        ItemDatabase db = ItemDatabase.Instance;
        if (db == null)
        {
            Note("No ItemDatabase found");
            return;
        }

        Buttons(("Unlock all weapons", () =>
                {
                    foreach (WeaponData w in db.GetAll<WeaponData>())
                        P.AddOwned(w.id);
                }),
                ("Unlock all skills", () =>
                {
                    foreach (AbilityData a in db.GetAll<AbilityData>())
                        for (int i = 0; i < a.nodes.Count; i++)
                            P.AddSkillNode(a.NodeId(i));
                }));

        Note("Ores");
        foreach (OreData ore in db.GetAll<OreData>())
        {
            OreData o = ore;
            CountRow(() => o.displayName + ": " + P.GetOreCount(o.id),
                     ("+1", () => P.AddOre(o.id, 1)),
                     ("+10", () => P.AddOre(o.id, 10)),
                     ("0", () => P.TakeOre(o.id, P.GetOreCount(o.id))));
        }

        Note("Stored food and drink (Hub backpack tab)");
        foreach (ConsumableData item in db.GetAll<ConsumableData>())
        {
            ConsumableData c = item;
            CountRow(() => c.displayName + ": " + P.GetStoredFood(c.id),
                     ("+1", () => P.AddStoredFood(c.id, 1)),
                     ("+5", () => P.AddStoredFood(c.id, 5)),
                     ("0", () =>
                     {
                         while (P.TakeStoredFood(c.id)) { }
                     }));
        }

        Note("Armour");
        foreach (ArmorData armor in db.GetAll<ArmorData>())
        {
            ArmorData a = armor;
            CountRow(() => a.displayName + ": " + P.GetArmorCount(a.id) + (ProfileManager.IsArmorEquipped(a) ? " (worn)" : ""),
                     ("+1", () => P.AddArmor(a.id, 1)),
                     ("Wear", () => ProfileManager.EquipArmor(a)));
        }
        Buttons(("Repair worn armour", () =>
        {
            ArmorData worn = ProfileManager.GetEquippedArmor();
            if (worn != null)
                P.ArmorShield = worn.healthBonus;
        }));
    }

    void WorldSection()
    {
        Header("World");
        SliderRow("Time scale", 0f, 4f, () => Time.timeScale, v => Time.timeScale = v, "0.00");
        Buttons(("Pause", () => Time.timeScale = 0f), ("1x", () => Time.timeScale = 1f),
                ("2x", () => Time.timeScale = 2f));

        if (dayNight != null)
        {
            SliderRow("Time of day", 0f, 1f, () => dayNight.timeOfDay, v => dayNight.timeOfDay = v, "0.00");
            SliderRow("Day length (s)", 10f, 600f, () => dayNight.dayLength, v => dayNight.dayLength = v, "0");
            Buttons(("Sunrise", () => dayNight.timeOfDay = 0.25f), ("Noon", () => dayNight.timeOfDay = 0.5f),
                    ("Midnight", () => dayNight.timeOfDay = 0f));
        }
        else
        {
            Note("No day/night cycle in this scene");
        }

        Info(() => "Mobs alive: " + FindObjectsByType<Mob>(FindObjectsSortMode.None).Length);
        Buttons(("Kill all mobs", () =>
        {
            foreach (Mob m in FindObjectsByType<Mob>(FindObjectsSortMode.None))
                m.TakeDamage(1e9f);   // big enough to get through the boss's pillar shield
        }));
    }

    void SceneSection()
    {
        Header("Scenes and save");
        int count = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < count; i += 2)
        {
            int a = i;
            if (i + 1 < count)
            {
                int b = i + 1;
                Buttons((SceneName(a), () => LoadScene(a)), (SceneName(b), () => LoadScene(b)));
            }
            else
            {
                Buttons((SceneName(a), () => LoadScene(a)));
            }
        }
        Buttons(("Reload scene", () => LoadScene(SceneManager.GetActiveScene().buildIndex)),
                ("Save profile now", () => ProfileManager.Save()));
        Note("Testing only. To add controls see CLAUDE.md");
    }

    //HELPERS

    // live label + small buttons on one row, e.g. "Iron Ore: 3  [+1] [+10] [0]"
    void CountRow(System.Func<string> text, params (string label, System.Action onClick)[] buttons)
    {
        Transform row = Row();
        Text t = Label(row, "", 1.6f);
        refreshers.Add(() => t.text = text());
        foreach (var b in buttons)
            Btn(row, b.label, b.onClick, 0.5f);
    }

    void FindSceneObjects()
    {
        player = FindFirstObjectByType<PlayerController>();
        dayNight = FindFirstObjectByType<DayNight>();
        if (player == null)
            return;

        rb = player.GetComponent<Rigidbody>();
        col = player.GetComponent<Collider>();
        stats = player.GetComponent<PlayerStats>();

        if (cameraDefaults == null || cameraDefaults.camera != player.cameraSettings.camera)
        {
            cameraDefaults = new PlayerController.CameraSettings();
            CopyCamera(player.cameraSettings, cameraDefaults);
        }
    }

    void ResetCamera()
    {
        if (cameraDefaults == null)
            return;
        CopyCamera(cameraDefaults, C);
    }

    static void CopyCamera(PlayerController.CameraSettings from, PlayerController.CameraSettings to)
    {
        to.camera = from.camera;
        to.pitch = from.pitch;
        to.yaw = from.yaw;
        to.roll = from.roll;
        to.distance = from.distance;
        to.orthographicSize = from.orthographicSize;
        to.orthographic = from.orthographic;
        to.fieldOfView = from.fieldOfView;
        to.rotateSpeed = from.rotateSpeed;
    }

    void TeleportTo(Vector3 position)
    {
        if (player == null)
            return;
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.position = position;
        }
        player.transform.position = position;
        Physics.SyncTransforms();
    }

    void LoadScene(int buildIndex)
    {
        ProfileManager.Save();
        Time.timeScale = 1f;
        SceneManager.LoadScene(buildIndex);
    }

    static string SceneName(int buildIndex)
    {
        return System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));
    }

    static string FormatPos(Vector3 p)
    {
        return Num(p.x, "0.0") + ", " + Num(p.y, "0.0") + ", " + Num(p.z, "0.0");
    }

    //CHEATS (run every frame, panel open or not)
    void UpdateCheats()
    {
        fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.1f);

        if (player == null)
            return;

        if (stats != null)
            stats.invincible = invincible;
        if (invincible)
            P.Health = PlayerProfile.MaxStat;   // starving hits health without TakeDamage
        if (freezeSurvival)
        {
            P.Hunger = PlayerProfile.MaxStat;
            P.Thirst = PlayerProfile.MaxStat;
            P.Stamina = PlayerProfile.MaxStat;
        }

        //no collision: collider off, no gravity, FixedUpdate does the flying
        if (col != null && col.enabled == noclip)
            col.enabled = !noclip;
        if (rb != null && rb.useGravity == noclip)
            rb.useGravity = !noclip;

        if (clickTeleport && !PlayerController.uiEnabled && Mouse.current != null
            && Mouse.current.middleButton.wasPressedThisFrame && C.camera != null)
        {
            Ray ray = C.camera.ScreenPointToRay(GameInput.PointerPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f, ~0, QueryTriggerInteraction.Ignore))
                TeleportTo(hit.point + Vector3.up);
        }
    }

    void FixedUpdate()
    {
        if (!noclip || rb == null)
            return;

        float up = 0f;
        Keyboard k = Keyboard.current;
        if (k != null && !PlayerController.uiEnabled)
        {
            if (k.spaceKey.isPressed) up += 1f;
            if (k.leftCtrlKey.isPressed) up -= 1f;
        }
        //PlayerController keeps y and sets x/z, so only y is set here
        Vector3 v = rb.velocity;
        v.y = up * noclipSpeed;
        rb.velocity = v;
    }
}
