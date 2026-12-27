// ============================================================
// Title:       AdminPanelSections
// Version:     1.6
// Written by:  Ashar
// Updated by:  Ashar (v1.2: Go to buttons, fall settings and portal shards for the Scene 1 sky islands,
//              v1.3: Level 1 section (islands, shards, boss, walls), scene buttons at the top,
//              sliders have a field to type an exact value, Hub start screen buttons,
//              food spawner and refill on level start,
//              v1.4: player look: hair, glasses, coat, backpack and shirt,
//              v1.5: spawn a mob, v1.6: guns)
// Description: TESTING ONLY. Every control on the admin panel, one
//              method per dropdown section. The panel is rebuilt on
//              every scene load, so sections can check what the
//              scene has (player, day/night, mobs, menus...).
//
//              ADDING A CONTROL: when you add something that can be
//              tuned (a player stat, camera setting, currency, item,
//              world setting), add a row to the matching section
//              here, or a new section method called from
//              BuildSections(). Row helpers (in AdminPanel.cs):
//                Header("Title", openByDefault)     starts a dropdown section
//                SubHeader("text")                  small heading inside one
//                Info(() => "text")                 live grey text
//                Note("text")                       fixed grey text
//                Buttons(("Label", () => ...), ...) row of buttons
//                SliderRow(label, min, max, get, set, format, whole)   slider + a field to type an exact value
//                ToggleRow(label, get, set)
//                FieldRow(label, get, apply, contentType)
//                CountRow(() => "name: n", ("+1", () => ...), ...)
//              Then list it in PROJECT_NOTES.md (adminPanel).
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class AdminPanel
{
    const float DefaultSpeed = 5f;   //starting speed
    const float Max = PlayerProfile.MaxStat;

    private PlayerController player;
    private Rigidbody rb;
    private Collider col;
    private PlayerStats stats;
    private DayNight dayNight;
    private HubObjective hubObjective;
    private Light[] bossLights;
    private float[] bossLightBase;
    private float bossLightScale = 1f;

    //cheats, kept across scenes
    private bool noclip;
    private float noclipSpeed = 10f;
    private bool invincible;
    private bool freezeSurvival;
    private bool snapSpeed;
    private bool clickTeleport;
    private Vector3? savedSpot;
    private float fps;

    //scene values for reset
    private PlayerController.CameraSettings cameraDefaults;

    private PlayerController defaultsFor;
    private float sprintDefault;
    private float jumpDefault;
    private float[] statDefaults;
    private DayNight dayLengthFor;
    private float dayLengthDefault;

    static PlayerProfile P
    {
        get { return ProfileManager.Profile; }
    }

    PlayerController.CameraSettings C
    {
        get { return player.cameraSettings; }
    }

    //sections in order
    void BuildSections()
    {
        InfoSection();
        SceneSection();
        Level1Section();
        TestZoneSection();
        PlayerSection();
        StatsSection();
        CollisionSection();
        PositionSection();
        CameraSection();
        SurvivalRatesSection();
        ArmourSection();
        CurrencySection();
        ItemSection();
        MenusSection();
        WorldSection();
        HubGuideSection();
        Level3Section();
        PortalSection();
    }

    //test zone only
    void TestZoneSection()
    {
        if (TestZoneBrowser.Instance == null)
            return;

        Header("Test zone", true);
        Info(() => "Walk round the prefabs. H: open/close the prefab browser");
        ToggleRow("Prefab browser open (H)", () => TestZoneBrowser.Instance.IsOpen, v => TestZoneBrowser.Instance.SetOpen(v));
        Buttons(("Back to the start", () => TestZoneBrowser.Instance.BackToStart()));
    }

    //opens the level 2 portal, or saves it for the next hub visit
    void TurnOnLevel2()
    {
        foreach (PortalSlot slot in FindObjectsOfType<PortalSlot>(true))
            if (slot.level == 2 && !P.Portal2Open)
            {
                slot.Place();
                return;
            }
        P.Portal2Open = true;
        P.HasLevel2Shard = false;
        ProfileManager.Save();
    }

    //portals, shards and the click circles
    void PortalSection()
    {
        Header("Portals and level shards");
        Info(() => "Level 2 shard: " + (P.Portal2Open ? "open" : P.HasLevel2Shard ? "have shard" : "locked"));
        Info(() => "Level 3 shard: " + (P.Portal3Open ? "open" : P.HasLevel3Shard ? "have shard" : "locked"));
        Buttons(("Turn on Level 2 now", TurnOnLevel2));
        Buttons(("Give Level 2 shard", () => { P.HasLevel2Shard = true; P.Portal2Open = false; ProfileManager.Save(); }),
                ("Give Level 3 shard", () => { P.HasLevel3Shard = true; P.Portal3Open = false; ProfileManager.Save(); }));
        Buttons(("Open both", () => { P.Portal2Open = true; P.Portal3Open = true; P.HasLevel2Shard = false; P.HasLevel3Shard = false; ProfileManager.Save(); }),
                ("Lock both", () => { P.Portal2Open = false; P.Portal3Open = false; P.HasLevel2Shard = false; P.HasLevel3Shard = false; ProfileManager.Save(); }));
        Note("Portals read the profile when the Hub loads: use Reload scene to see the change");
        SubHeader("Finished levels (white portals)");
        ToggleRow("Level 1 finished", () => P.HasPortalPiece, v => { P.HasPortalPiece = v; ProfileManager.Save(); });
        ToggleRow("Level 2 finished", () => P.Level2Complete, v => { P.Level2Complete = v; ProfileManager.Save(); });
        SubHeader("Hover and click circles");
        SliderRow("Hover area height", 0f, 10f, () => RadiusUI.hoverHeight, v => RadiusUI.hoverHeight = v, "0.0");
        SliderRow("Info panel stays (s)", 0f, 5f, () => HoverInfo.linger, v => HoverInfo.linger = v, "0.0");
    }

    //saves the boss lights starting brightness
    void FindBossLights()
    {
        GameObject group = GameObject.Find("BossRoomLights");
        Light[] found = group != null ? group.GetComponentsInChildren<Light>(true) : null;
        if (found != null && bossLights != null && found.Length == bossLights.Length && found.Length > 0 && found[0] == bossLights[0])
            return;

        bossLights = found;
        bossLightScale = 1f;
        bossLightBase = null;
        if (found == null)
            return;
        bossLightBase = new float[found.Length];
        for (int i = 0; i < found.Length; i++)
            bossLightBase[i] = found[i].intensity;
    }

    void SetBossLights(float scale)
    {
        bossLightScale = scale;
        for (int i = 0; i < bossLights.Length; i++)
            if (bossLights[i] != null)
                bossLights[i].intensity = bossLightBase[i] * scale;
    }

    //level 3 controls
    void Level3Section()
    {
        Header("Level 2 (desert)");
        Level3Manager level = Level3Manager.Instance;
        if (level == null)
        {
            Note("No Level3Manager in this scene (Scene 2 Desert only)");
            return;
        }

        Buttons(("Go to dungeon", () => level.EnterDungeon(true)),
                ("Back to desert", () => level.EnterDesert(true)));
        SandTrap trap = FindFirstObjectByType<SandTrap>(FindObjectsInactive.Include);
        if (trap != null)
        {
            Buttons(("Set off the sand trap", () => { if (!level.InDungeon) trap.Spring(); }));
            SliderRow("Sinking time (s)", 0.5f, 6f, () => trap.sinkTime, v => trap.sinkTime = v, "0.0");
            Note("Back to desert puts the treasure back so the trap works again");
        }
        SliderRow("Torch brightness (x)", 0f, 3f, () => TorchFlicker.brightness, v => TorchFlicker.brightness = v, "0.00");
        SliderRow("Desert thirst speed (x)", 0.1f, 5f, () => level.desertThirst, v =>
        {
            level.desertThirst = v;
            if (!level.InDungeon)
                PlayerStats.thirstMultiplier = v;
        }, "0.00");

        SubHeader("Dungeon");
        Info(() => "Keys held " + DungeonKeys.Held + ", found " + DungeonKeys.Found + "/" + level.keysNeeded);
        Buttons(("Block room", () => TeleportTo("BlockRoom", level)),
                ("Sun room", () => TeleportTo("BeamRoom", level)));
        Buttons(("Great door", () => TeleportTo("GreatDoor", level, -4f)),
                ("Boss room", () => TeleportTo("BossRoom", level)));
        Buttons(("Give a key", () => DungeonKeys.Add()),
                ("Kill room guardians", () => KillRoomGuardians()));
        Note("Kill room guardians: use it inside a room once its guardian has appeared, the puzzle then wakes up");

        SubHeader("Boss (Sekhara)");
        BossCutscene cutscene = level.bossCutscene;
        if (cutscene == null || cutscene.boss == null)
        {
            Note("No boss in this scene");
            return;
        }
        SandWraithBoss boss = cutscene.boss;
        Info(() => boss.IsDead ? "Boss: dead" : boss.Fighting ? "Boss health " + Mathf.CeilToInt(boss.health) + "/" + Mathf.CeilToInt(boss.MaxHealth) + (boss.Enraged ? " (enraged)" : "") : "Boss: not started");
        Buttons(("Skip to the fight", () =>
        {
            if (!level.InDungeon)
                level.EnterDungeon(false);
            level.MovePlayer(level.bossCheckpoint);
            if (level.bossDoor != null)
                level.bossDoor.OpenInstant();
            cutscene.SkipToFight();
        }),
                ("Kill boss", () => { if (boss.Fighting) boss.TakeDamage(1e9f); }));
        Buttons(("Boss health 10", () => { if (boss.Fighting) boss.health = 10f; }),
                ("Boss full health", () => { if (boss.Fighting) boss.health = boss.MaxHealth; }));
        Note("The cutscene starts when you walk into the boss room. Skip to the fight jumps past it");
        Info(() => BossShard.Current == null ? "Level 3 shard: not dropped yet" : BossShard.Current.Collected ? "Level 3 shard: picked up" : "Level 3 shard: on the floor");
        Buttons(("Drop the Level 3 shard here", () =>
        {
            if (stats != null)
                BossShard.Spawn(cutscene.shardModel, stats.transform.position + Vector3.forward * 3f + Vector3.down * 0.5f);
        }));
        Note("Sekhara drops it when he dies. Picking it up gives the shard, the Level 3 portal in the Hub opens with it (Portals section has the flags)");
    }

    //puts the player just inside a dungeon room
    void TeleportTo(string objectName, Level3Manager level, float zOffset = 0f)
    {
        GameObject target = GameObject.Find(objectName);
        if (target == null)
            return;
        if (!level.InDungeon)
            level.EnterDungeon(false);
        GameObject temp = new GameObject("TeleportSpot");
        temp.transform.position = target.transform.position + new Vector3(0f, 1f, zOffset);
        level.MovePlayer(temp.transform);
        Destroy(temp);
    }

    //spawns a mob in front of the player
    void SpawnMobRows()
    {
        ItemDatabase db = ItemDatabase.Instance;
        if (db == null || db.mobs.Count == 0 || player == null)
        {
            Note("Spawning a mob needs a player and mobs in the ItemDatabase");
            return;
        }
        for (int i = 0; i < db.mobs.Count; i += 3)
        {
            var row = new List<(string, Action)>();
            foreach (MobData mob in db.mobs.GetRange(i, Mathf.Min(3, db.mobs.Count - i)))
                row.Add(("+ " + mob.displayName, () => SpawnMob(mob, db.mobHealthBar)));
            Buttons(row.ToArray());
        }
    }

    void SpawnMob(MobData mob, GameObject healthBar)
    {
        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        Vector3 forward = combat != null ? combat.AimDirection : Vector3.forward;
        Vector3 spot = player.transform.position + forward * 6f;
        spot.y = player.transform.position.y - 0.5f;
        if (Physics.Raycast(spot + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
            spot.y = hit.point.y;
        MobSpawner.Make(mob, spot, healthBar);
    }

    //kills every mob in the scene
    void KillRoomGuardians()
    {
        foreach (Mob mob in FindObjectsByType<Mob>(FindObjectsSortMode.None))
            mob.TakeDamage(1e9f);
    }

    void HubGuideSection()
    {
        Header("Hub guide");
        if (hubObjective == null)
        {
            Note("No HubObjective in this scene (Hub only)");
            return;
        }

        ToggleRow("Objective text", () => hubObjective.showText, v => hubObjective.showText = v);
        ToggleRow("Yellow marker", () => hubObjective.showMarker, v => hubObjective.showMarker = v);
        SliderRow("Marker height", 0f, 10f, () => hubObjective.markerHeight, v => hubObjective.markerHeight = v, "0.0");
        Note("The step follows the profile: welcome read, then shard collected");
    }

    void InfoSection()
    {
        Header("Info", true);
        Buttons(("Reset all", () => ResetAll()),
                ("Reload scene", () => LoadScene(SceneManager.GetActiveScene().buildIndex)));
        Note("Reset all = every setting here back to the scene's values (not coins, items, stats or speed)");
        Info(() => "Scene: " + SceneManager.GetActiveScene().name);
        Info(() => ProfileManager.HasProfile
            ? "Profile: " + P.PlayerName + " (slot " + (ProfileManager.CurrentSlot + 1) + ")"
            : "Profile: none picked (testing save, profile.json)");
        Info(() => "FPS: " + Mathf.RoundToInt(fps) + "   Time scale: " + Num(Time.timeScale));
    }

    void PlayerSection()
    {
        Header("Player", true);
        if (!NeedPlayer())
            return;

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
        SubHeader("Dash (double tap Shift)");
        SliderRow("Dash speed", 5f, 60f, () => player.dashSpeed, v => player.dashSpeed = v, "0");
        SliderRow("Dash time (s)", 0.05f, 0.5f, () => player.dashTime, v => player.dashTime = v, "0.00");
        SliderRow("Dash stamina cost", 0f, 100f, () => player.dashCost, v => player.dashCost = v, "0");
        SliderRow("Dodge time (s)", 0f, 1f, () => player.dodgeTime, v => player.dodgeTime = v, "0.00");
        Note("Dodge time = how long you can't be hurt from the start of a dash");
        Info(() =>
        {
            Vector3 v = rb != null ? rb.velocity : Vector3.zero;
            return "Moving at " + Num(new Vector2(v.x, v.z).magnitude, "0.0") + " (vertical " + Num(v.y, "0.0") + ")";
        });
        LookRows();
    }

    //what the professor wears
    void LookRows()
    {
        SubHeader("Look (saved)");
        PlayerLook look = player.GetComponentInChildren<PlayerLook>();
        if (look == null)
        {
            Note("This player has no Player_Model");
            return;
        }

        void Row(string label, LookPart part)
        {
            CountRow(() => label + ": " + look.NameOf(part), ("Next", () => { look.Next(part); ProfileManager.Save(); }));
        }
        Row("Hair", LookPart.Hair);
        Row("Glasses", LookPart.Glasses);
        Row("Lab coat", LookPart.Coat);
        Row("Backpack", LookPart.Backpack);

        void Shirt(Color c)
        {
            look.SetShirt(c);
            ProfileManager.Save();
        }
        Note("Shirt (the profile's colour)");
        Buttons(("Red", () => Shirt(new Color32(0xC2, 0x46, 0x28, 0xFF))), ("Blue", () => Shirt(new Color32(0x3A, 0x6E, 0xA8, 0xFF))),
                ("Green", () => Shirt(new Color32(0x4F, 0x8A, 0x3A, 0xFF))), ("Purple", () => Shirt(new Color32(0x74, 0x46, 0xA0, 0xFF))),
                ("Mustard", () => Shirt(new Color32(0xD1, 0x9A, 0x2E, 0xFF))));
    }

    void StatsSection()
    {
        Header("Stats (0-100)", true);
        if (!NeedPlayer())
            return;

        SliderRow("Health", 0f, Max, () => P.Health, v => P.Health = v, "0", true);
        SliderRow("Food (hunger)", 0f, Max, () => P.Hunger, v => P.Hunger = v, "0", true);
        SliderRow("Thirst", 0f, Max, () => P.Thirst, v => P.Thirst = v, "0", true);
        SliderRow("Stamina", 0f, Max, () => P.Stamina, v => P.Stamina = v, "0", true);
        Buttons(("All 100", () => P.RefillAll()),
                ("All 50", () => SetAllStats(50f)),
                ("Food/thirst 20", () =>
                {
                    P.Hunger = 20f;   //low enough to drain health
                    P.Thirst = 20f;
                }),
                ("Food/thirst 0", () =>
                {
                    P.Hunger = 0f;    //empty, health drops
                    P.Thirst = 0f;
                }));

        SubHeader("Damage tests");
        Buttons(("Hit 10", () => stats.TakeDamage(10f)), ("Hit 25", () => stats.TakeDamage(25f)),
                ("Heal 25", () => P.Health += 25f), ("Health 1", () => P.Health = 1f));
        Note("Hits go through armour first, like a mob's");
        Buttons(("Kill player", () =>
        {
            invincible = false;   //or it would heal straight back
            P.Health = 0f;
        }));

        ToggleRow("Full health, stamina, food and thirst at the start of every level", () => PlayerStats.refillOnLevelStart, v => PlayerStats.refillOnLevelStart = v);
        SubHeader("Cheats");
        ToggleRow("Invincible (no damage)", () => invincible, v => invincible = v);
        ToggleRow("Freeze food, thirst, stamina at 100", () => freezeSurvival, v => freezeSurvival = v);
    }

    void CollisionSection()
    {
        Header("Collision");
        if (!NeedPlayer())
            return;

        ToggleRow("No collision (fly: Space up, Ctrl down)", () => noclip, v => noclip = v);
        ToggleRow("Smooth movement (off = the old jerky movement)", () => rb != null && rb.interpolation != RigidbodyInterpolation.None, v => { if (rb != null) rb.interpolation = v ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None; });
        SliderRow("Fly speed", 1f, 40f, () => noclipSpeed, v => noclipSpeed = v, "0");
        Note("Triggers don't fire while collision is off");
    }

    void PositionSection()
    {
        Header("Position");
        if (!NeedPlayer())
            return;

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

        //shortcuts to spots in this scene
        List<Transform> spots = new List<Transform>();
        foreach (string spot in new[] { "PlayerSpawn", "LandingSpot", "HelperSpot", "DoorSpawn" })
        {
            GameObject go = GameObject.Find(spot);
            if (go != null)
                spots.Add(go.transform);
        }
        if (spots.Count > 0)
            SubHeader("Go to");
        for (int i = 0; i < spots.Count; i += 2)
        {
            Transform a = spots[i];
            if (i + 1 < spots.Count)
            {
                Transform b = spots[i + 1];
                Buttons((a.name, () => TeleportTo(a.position + Vector3.up)),
                        (b.name, () => TeleportTo(b.position + Vector3.up)));
            }
            else
            {
                Buttons((a.name, () => TeleportTo(a.position + Vector3.up)));
            }
        }

        ToggleRow("Middle click teleports to the mouse", () => clickTeleport, v => clickTeleport = v);
    }

    //level 1 controls
    void Level1Section()
    {
        if (FindFirstObjectByType<FallCatcher>() == null && PortalShard.Count == 0)
            return;

        Header("Level 1 (sky islands)", true);
        if (!NeedPlayer())
            return;

        SubHeader("Teleport to");
        var places = new List<(string label, System.Action onClick)>();
        foreach (var (label, spot) in new[] { ("Island 1", "PlayerSpawn"), ("Island 2", "Island2Spot"), ("Island 3", "Island3Spot"),
                                              ("Island 4", "Island4Spot"), ("Boss room", "DoorSpawn") })
        {
            GameObject go = GameObject.Find(spot);
            if (go == null)
                continue;
            Transform t = go.transform;
            places.Add((label, () => TeleportTo(t.position + Vector3.up)));
        }
        for (int i = 0; i < places.Count; i += 3)
            Buttons(places.GetRange(i, Mathf.Min(3, places.Count - i)).ToArray());
        if (places.Count == 0)
            Note("No island spots in this scene");

        SubHeader("Portal shards (unlock the island portals)");
        if (PortalShard.Count > 0)
        {
            Info(() => "Shards collected: " + PortalShard.CollectedCount() + " / " + PortalShard.Count);
            foreach (PortalShard shard in PortalShard.All)
            {
                PortalShard s = shard;
                Buttons(("Unlock portal to " + s.portalName, () => s.Collect()),
                        ("Go to its shard", () => TeleportTo(s.transform.position + Vector3.up * 1.5f)));
            }
            Buttons(("Unlock all", () => PortalShard.CollectAll()), ("Lock all again", () => PortalShard.ResetAll()));
        }
        else
        {
            Note("No portal shards in this scene");
        }

        SubHeader("Level 2 shard (the boss's drop)");
        Info(() => "Level 2 shard: " + (P.Portal2Open ? "portal open" : P.HasLevel2Shard ? "have shard" : "not found"));
        Buttons(("Give Level 2 shard", () => { P.HasLevel2Shard = true; P.Portal2Open = false; ProfileManager.Save(); }),
                ("Take it away", () => { P.HasLevel2Shard = false; ProfileManager.Save(); }));

        SubHeader("Boss (Plains Guardian)");
        BossMob boss = FindFirstObjectByType<BossMob>();
        if (boss != null)
        {
            Info(() => boss == null ? "Boss: dead" : "Boss health " + Mathf.CeilToInt(boss.health));
            SliderRow("Boss health", 1f, 500f, () => boss != null ? boss.health : 0f, v => { if (boss != null) boss.health = Mathf.Max(1f, v); }, "0", true);
            Buttons(("Kill boss", () => { if (boss != null) boss.TakeDamage(1e9f); }));
        }
        else
        {
            Note("No boss in this scene");
        }

        SubHeader("Falling");
        ToggleRow("Catch falls", () => FallCatcher.catchFalls, v => FallCatcher.catchFalls = v);
        SliderRow("Fall damage", 0f, 100f, () => FallCatcher.fallDamage, v => FallCatcher.fallDamage = Mathf.Max(0f, v), "0", true);

        SubHeader("Walls and volcano");
        GameObject edgeWalls = GameObject.Find("EdgeWalls");
        if (edgeWalls != null)
            ToggleRow("Invisible island edge walls", () => edgeWalls.activeSelf, v => edgeWalls.SetActive(v));
        GameObject lavaBorder = GameObject.Find("Lava Border");
        if (lavaBorder != null)
            ToggleRow("Boss room lava border", () => lavaBorder.activeSelf, v => lavaBorder.SetActive(v));
        HideWhileInside reveal = FindFirstObjectByType<HideWhileInside>();
        if (reveal != null)
            ToggleRow("Hide the volcano cone in the boss room", () => reveal.enabled, v => reveal.enabled = v);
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
        SliderRow("Arrow key spin (deg/s)", 10f, 360f, () => C.keyRotateSpeed, v => C.keyRotateSpeed = v, "0");
        SliderRow("Arrow key zoom (steps/s)", 1f, 30f, () => C.keyZoomSpeed, v => C.keyZoomSpeed = v, "0");
        Note("Scroll / up+down arrows zoom Ortho size, or FOV in perspective");
        SubHeader("Follow");
        SliderRow("Follow delay (s)", 0f, 1f, () => C.followDelay, v => C.followDelay = v, "0.00");
        ToggleRow("Stay level when jumping", () => C.ignoreJumps, v => C.ignoreJumps = v);
        Note("Follow delay 0 = camera snaps to the player");
        Buttons(("Top-down", () => C.pitch = 90f),
                ("Isometric", () => { C.pitch = 35f; C.yaw = 45f; C.orthographic = true; }),
                ("Reset camera", () => ResetCamera()));
    }

    //drain and regen rates
    void SurvivalRatesSection()
    {
        Header("Survival rates");
        if (!NeedPlayer())
            return;

        SubHeader("Seconds per -1 / +1");
        SliderRow("Food drop", 0.1f, 30f, () => stats.hungerDropEvery, v => stats.hungerDropEvery = v, "0.0");
        SliderRow("Thirst drop", 0.1f, 30f, () => stats.thirstDropEvery, v => stats.thirstDropEvery = v, "0.0");
        SliderRow("Starving hit", 0.1f, 30f, () => stats.healthDropEvery, v => stats.healthDropEvery = v, "0.0");
        SliderRow("Health regen", 0.1f, 10f, () => stats.regenEvery, v => stats.regenEvery = v, "0.0");
        SliderRow("Starving damage", 0f, 20f, () => stats.starveDamage, v => stats.starveDamage = v, "0.0");
        Note("An empty food or thirst bar hits for Starving damage every Starving hit seconds (each empty bar counts), until you eat or drink");
        SubHeader("Using stamina and powers");
        SliderRow("Food per stamina", 0f, 0.5f, () => stats.hungerPerStamina, v => stats.hungerPerStamina = v, "0.00");
        SliderRow("Thirst per stamina", 0f, 0.5f, () => stats.thirstPerStamina, v => stats.thirstPerStamina = v, "0.00");
        SliderRow("Food per power", 0f, 20f, () => stats.powerHunger, v => stats.powerHunger = v, "0.0");
        SliderRow("Thirst per power", 0f, 20f, () => stats.powerThirst, v => stats.powerThirst = v, "0.0");
        SliderRow("Thirst speed (x, hot places)", 0.1f, 5f, () => PlayerStats.thirstMultiplier, v => PlayerStats.thirstMultiplier = v, "0.00");
        Note("Sprinting a full stamina bar costs about 4 food and 6 thirst. The desert sets the thirst speed to 1.5, the dungeon back to 1");
        SubHeader("Levels");
        SliderRow("Low level", 0f, Max, () => stats.lowLevel, v => stats.lowLevel = v, "0", true);
        SliderRow("Well fed level", 0f, Max, () => stats.wellFedLevel, v => stats.wellFedLevel = v, "0", true);
        Note("Food or thirst at Low level shows a warning, food above Well fed regens health");
        SubHeader("Stamina per second");
        SliderRow("Sprint cost", 0f, 100f, () => stats.sprintCost, v => stats.sprintCost = v, "0");
        SliderRow("Stamina regen", 0f, 100f, () => stats.staminaRegen, v => stats.staminaRegen = v, "0");
    }

    void ArmourSection()
    {
        Header("Armour");
        ItemDatabase db = ItemDatabase.Instance;
        if (db == null)
        {
            Note("No ItemDatabase found");
            return;
        }

        Info(() =>
        {
            ArmorData worn = ProfileManager.GetEquippedArmor();
            return worn == null ? "Worn: none" : "Worn: " + worn.displayName + ", shield " + Num(P.ArmorShield, "0") + " / " + Num(worn.healthBonus, "0");
        });
        SliderRow("Shield", 0f, 200f, () => P.ArmorShield, v =>
        {
            ArmorData worn = ProfileManager.GetEquippedArmor();
            P.ArmorShield = worn != null ? Mathf.Min(v, worn.healthBonus) : 0f;
        }, "0", true);
        Buttons(("Repair", () =>
                {
                    ArmorData worn = ProfileManager.GetEquippedArmor();
                    if (worn != null)
                        P.ArmorShield = worn.healthBonus;
                }),
                ("Break", () => P.ArmorShield = 0f),
                ("Take off", () => ProfileManager.UnequipArmor()));

        SubHeader("Owned pieces");
        foreach (ArmorData armor in db.GetAll<ArmorData>())
        {
            ArmorData a = armor;
            CountRow(() => a.displayName + ": " + P.GetArmorCount(a.id) + (ProfileManager.IsArmorEquipped(a) ? " (worn)" : ""),
                     ("+1", () => P.AddArmor(a.id, 1)),
                     ("Wear", () => ProfileManager.EquipArmor(a)));
        }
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

        SubHeader("Guns");
        foreach (ShooterData shooter in db.GetAll<ShooterData>())
        {
            ShooterData gun = shooter;
            CountRow(() => gun.displayName + ": " + (gun.LazerAt(ProfileManager.GetLevel(gun, ShooterStat.Lazer))?.displayName ?? "-")
                           + (P.EquippedShooter == gun.id ? " (equipped)" : ""),
                     ("Equip", () =>
                     {
                         P.AddOwned(gun.id);
                         P.EquippedShooter = gun.id;
                         P.SelectedWeapon = 0;
                     }),
                     ("Next " + gun.ammoName.ToLower().TrimEnd('s'), () =>
                         P.SetShooterLevel(gun.id, ShooterStat.Lazer,
                             (ProfileManager.GetLevel(gun, ShooterStat.Lazer) + 1) % Mathf.Max(1, gun.lazers.Count))),
                     ("Max", () =>
                     {
                         foreach (ShooterStat stat in System.Enum.GetValues(typeof(ShooterStat)))
                             P.SetShooterLevel(gun.id, stat, gun.MaxLevel(stat));
                     }),
                     ("Reset", () =>
                     {
                         foreach (ShooterStat stat in System.Enum.GetValues(typeof(ShooterStat)))
                             P.SetShooterLevel(gun.id, stat, 0);
                     }));
        }
        ToggleRow("Endless ammo", () => PlayerCombat.endlessAmmo, v => PlayerCombat.endlessAmmo = v);
        SliderRow("Barrel spin up time x", 0f, 2f, () => PlayerCombat.spinUpScale, v => PlayerCombat.spinUpScale = v);

        SubHeader("Drops and effects");
        Buttons(("Drop all food here", () => DropAll<ConsumableData>()), ("Drop all ores here", () => DropAll<OreData>()));
        ToggleRow("Glow on new drops (green food, purple ores)", () => Effects.itemGlow, v => Effects.itemGlow = v);
        ToggleRow("Red glow when shooting", () => Effects.releaseGlow, v => Effects.releaseGlow = v);

        SubHeader("Ores");
        foreach (OreData ore in db.GetAll<OreData>())
        {
            OreData o = ore;
            CountRow(() => o.displayName + ": " + P.GetOreCount(o.id),
                     ("+1", () => P.AddOre(o.id, 1)),
                     ("+10", () => P.AddOre(o.id, 10)),
                     ("0", () => P.TakeOre(o.id, P.GetOreCount(o.id))));
        }

        SubHeader("Stored food and drink (Hub backpack tab)");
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
    }

    //drops one of each in a ring round the player
    void DropAll<T>() where T : ItemData
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
            return;
        List<T> items = ItemDatabase.Instance.GetAll<T>();
        for (int i = 0; i < items.Count; i++)
            Pickup.Spawn(player.transform.position + Quaternion.Euler(0f, i * 360f / items.Count, 0f) * Vector3.forward * 3f, items[i]);
    }

    //open and close any menu in the scene
    void MenusSection()
    {
        Header("Scene menus");
        List<GameObject> menus = FindMenus();
        if (menus.Count == 0)
        {
            Note("No menus in this scene");
            return;
        }

        Buttons(("Close all menus", () =>
        {
            foreach (GameObject m in menus)
                if (m != null)
                    m.SetActive(false);
        }));
        foreach (GameObject menu in menus)
        {
            GameObject m = menu;
            ToggleRow(MenuName(m), () => m != null && m.activeSelf, v =>
            {
                if (m != null)
                    m.SetActive(v);
            });
        }
        Note("Ticked = showing. Menus with OverlayUI freeze the player");
    }

    void WorldSection()
    {
        Header("World");
        SliderRow("Time scale", 0f, 4f, () => Time.timeScale, v => Time.timeScale = v, "0.00");
        Buttons(("Pause", () => Time.timeScale = 0f), ("1x", () => Time.timeScale = 1f),
                ("2x", () => Time.timeScale = 2f));

        SubHeader("Boss room");
        if (bossLights != null && bossLights.Length > 0)
            SliderRow("Light brightness (x)", 0f, 3f, () => bossLightScale, v => SetBossLights(v), "0.00");
        else
            Note("No BossRoomLights in this scene (Plains only)");

        if (dayNight != null)
        {
            SubHeader("Day and night");
            SliderRow("Time of day", 0f, 1f, () => dayNight.timeOfDay, v => dayNight.timeOfDay = v, "0.00");
            SliderRow("Day length (s)", 10f, 600f, () => dayNight.dayLength, v => dayNight.dayLength = v, "0");
            Buttons(("Sunrise", () => dayNight.timeOfDay = 0.25f), ("Noon", () => dayNight.timeOfDay = 0.5f),
                    ("Midnight", () => dayNight.timeOfDay = 0f));
        }
        else
        {
            Note("No day/night cycle in this scene");
        }

        SubHeader("Food on the ground");
        FoodSpawner foodSpawner = FindFirstObjectByType<FoodSpawner>();
        if (foodSpawner != null)
        {
            Info(() => "Spawned food lying around: " + foodSpawner.AliveCount + " / " + foodSpawner.maxAlive);
            ToggleRow("Food spawns by itself", () => FoodSpawner.spawning, v => FoodSpawner.spawning = v);
            SliderRow("Seconds between spawns", 1f, 120f, () => foodSpawner.interval, v => foodSpawner.interval = Mathf.Max(1f, v), "0");
            SliderRow("Most at once", 0f, 30f, () => foodSpawner.maxAlive, v => foodSpawner.maxAlive = Mathf.RoundToInt(v), "0", true);
            Buttons(("Spawn one now", () => foodSpawner.SpawnOne()));
        }
        else
        {
            Note("No FoodSpawner in this scene (levels only)");
        }

        SubHeader("Mobs");
        Info(() => "Mobs alive: " + FindObjectsByType<Mob>(FindObjectsSortMode.None).Length);
        Buttons(("Kill all mobs", () =>
        {
            foreach (Mob m in FindObjectsByType<Mob>(FindObjectsSortMode.None))
                m.TakeDamage(1e9f);   //enough to get through the boss shield
        }));
        SpawnMobRows();
        ToggleRow("Find a way round walls (off = straight at you)", () => MobPathfinder.usePathfinding, v => MobPathfinder.usePathfinding = v);
        SliderRow("Path grid size", 0.25f, 2f, () => MobPathfinder.cellSize, v => MobPathfinder.cellSize = v, "0.00");
        SliderRow("Path search limit", 1000f, 30000f, () => MobPathfinder.maxSearch, v => MobPathfinder.maxSearch = Mathf.RoundToInt(v), "0", true);
        ToggleRow("Draw mob paths (Gizmos on)", () => MobPathfinder.drawPaths, v => MobPathfinder.drawPaths = v);
        SliderRow("Give up chasing past", 10f, 150f, () => MobPathfinder.giveUpDistance, v => MobPathfinder.giveUpDistance = v, "0");
        SliderRow("Max path distance", 10f, 150f, () => MobPathfinder.maxPathDistance, v => MobPathfinder.maxPathDistance = v, "0");
        Note("Far searches are slow: big values can freeze the game with lots of mobs");
        Buttons(("Forget walls (re-check)", () => MobPathfinder.ClearCache()));
        Note("Smaller grid = tighter paths, more work. Forget walls after moving any");
    }

    void SceneSection()
    {
        Header("Scenes and save", true);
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
        //hub start screen only shows once per run
        Info(() => "Hub start screen: " + (HubStartMenu.played ? "already played (hidden)" : "will show"));
        Buttons(("Show Hub start screen again", () =>
        {
            HubStartMenu.played = false;
            if (FindFirstObjectByType<HubStartMenu>() != null)
                LoadScene(SceneManager.GetActiveScene().buildIndex);
        }),
                ("Skip it", () =>
                {
                    HubStartMenu menu = FindFirstObjectByType<HubStartMenu>();
                    if (menu != null)
                        menu.Play();
                    HubStartMenu.played = true;
                }));
        HubStartMenu startMenu = FindFirstObjectByType<HubStartMenu>();
        if (startMenu != null)
            SliderRow("Start screen camera spin (deg/s)", 0f, 90f, () => startMenu.spinSpeed, v => startMenu.spinSpeed = v, "0");
        Note("Testing only. To add controls see CLAUDE.md");
    }

    //shows a note if there is no player
    bool NeedPlayer()
    {
        if (player != null && stats != null)
            return true;
        Note("No player in this scene");
        return false;
    }

    static void SetAllStats(float value)
    {
        P.Health = value;
        P.Hunger = value;
        P.Thirst = value;
        P.Stamina = value;
    }

    //label and small buttons on one row
    void CountRow(System.Func<string> text, params (string label, System.Action onClick)[] buttons)
    {
        Transform row = Row();
        Text t = Label(row, "", 1.6f);
        Live(() => t.text = text());
        foreach (var b in buttons)
            Btn(row, b.label, b.onClick, 0.5f);
    }

    //finds every menu in the scene
    List<GameObject> FindMenus()
    {
        HashSet<GameObject> found = new HashSet<GameObject>();
        foreach (InactiveOnStart c in FindObjectsByType<InactiveOnStart>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            found.Add(c.gameObject);
        foreach (OverlayUI c in FindObjectsByType<OverlayUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            found.Add(c.gameObject);
        foreach (EscapeMenu e in FindObjectsByType<EscapeMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (e.menu != null)
                found.Add(e.menu);

        List<GameObject> menus = new List<GameObject>();
        foreach (GameObject go in found)
        {
            if (!go.transform.IsChildOf(transform) && go.GetComponentInParent<Canvas>(true) != null)
                menus.Add(go);
        }
        menus.Sort((a, b) => string.CompareOrdinal(MenuName(a), MenuName(b)));
        return menus;
    }

    //uses the containers name
    static string MenuName(GameObject go)
    {
        Transform parent = go.transform.parent;
        bool generic = go.name == "Frame" || go.name.StartsWith("General");
        return generic && parent != null ? parent.name : go.name;
    }

    void FindSceneObjects()
    {
        player = FindFirstObjectByType<PlayerController>();
        dayNight = FindFirstObjectByType<DayNight>();
        hubObjective = FindFirstObjectByType<HubObjective>();
        FindBossLights();
        rb = null;
        col = null;
        stats = null;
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

        if (defaultsFor != player)
        {
            defaultsFor = player;
            sprintDefault = player.sprintMultiplier;
            jumpDefault = player.jumpForce;
            statDefaults = stats == null ? null : new float[]
            {
                stats.hungerDropEvery, stats.thirstDropEvery, stats.healthDropEvery, stats.regenEvery,
                stats.lowLevel, stats.wellFedLevel, stats.sprintCost, stats.staminaRegen
            };
        }
        if (dayNight != null && dayLengthFor != dayNight)
        {
            dayLengthFor = dayNight;
            dayLengthDefault = dayNight.dayLength;
        }
    }

    //puts every setting back, doesnt touch the save
    void ResetAll()
    {
        noclip = false;
        noclipSpeed = 10f;
        invincible = false;
        freezeSurvival = false;
        snapSpeed = false;
        clickTeleport = false;
        PlayerCombat.endlessAmmo = false;
        PlayerCombat.spinUpScale = 1f;

        Time.timeScale = 1f;
        if (bossLights != null && bossLights.Length > 0)
            SetBossLights(1f);
        if (dayNight != null && dayLengthFor == dayNight)
            dayNight.dayLength = dayLengthDefault;

        MobPathfinder.usePathfinding = true;
        MobPathfinder.cellSize = 0.5f;
        MobPathfinder.maxSearch = 8000;
        MobPathfinder.drawPaths = false;
        MobPathfinder.giveUpDistance = 45f;
        TorchFlicker.brightness = 1f;
        if (player != null)
        {
            player.dashSpeed = 26f;
            player.dashTime = 0.16f;
            player.dashCost = 25f;
            player.dodgeTime = 0.3f;
        }
        MobPathfinder.maxPathDistance = 60f;
        MobPathfinder.ClearCache();

        if (player == null)
            return;

        player.sprintMultiplier = sprintDefault;
        player.jumpForce = jumpDefault;
        ResetCamera();

        if (stats != null && statDefaults != null)
        {
            stats.hungerDropEvery = statDefaults[0];
            stats.thirstDropEvery = statDefaults[1];
            stats.healthDropEvery = statDefaults[2];
            stats.regenEvery = statDefaults[3];
            stats.lowLevel = statDefaults[4];
            stats.wellFedLevel = statDefaults[5];
            stats.sprintCost = statDefaults[6];
            stats.staminaRegen = statDefaults[7];
        }
    }

    void ResetCamera()
    {
        if (cameraDefaults != null)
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
        to.keyRotateSpeed = from.keyRotateSpeed;
        to.keyZoomSpeed = from.keyZoomSpeed;
        to.followDelay = from.followDelay;
        to.ignoreJumps = from.ignoreJumps;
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

    //cheats run every frame
    void UpdateCheats()
    {
        fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.1f);

        if (player == null)
            return;

        if (stats != null)
            stats.invincible = invincible;
        if (invincible)
            P.Health = Max;   //starving skips TakeDamage
        if (freezeSurvival)
        {
            P.Hunger = Max;
            P.Thirst = Max;
            P.Stamina = Max;
        }

        //no collision, FixedUpdate does the flying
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
        //PlayerController sets x and z
        Vector3 v = rb.velocity;
        v.y = up * noclipSpeed;
        rb.velocity = v;
    }
}
