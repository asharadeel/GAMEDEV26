// ============================================================
// Title:       Level3Manager
// Version:     1.1
// Written by:  cthullu96
// Updated by:  Ashar (the desert is Level 2 now: title and complete text)
//              cthullu96 (v1.1: the desert heat drains thirst faster, the dungeon is cool)
// Description: runs level 3 (the desert). the player starts in
//              the desert, the SandTrap pulls them under the sand
//              and EnterDungeon() moves them down to the dungeon.
//              each area has its own look: bright sun in the
//              desert, dark with torches in the dungeon (the sun
//              and DayNight are switched off down there).
//              also shows the objective text at the top and the
//              level title when you arrive in the dungeon.
//              in the dungeon the objective follows what you're
//              doing: the room you're in, or how many keys you have.
//              Banner() shows a message in the middle of the screen.
//              checkpoint: once you've reached the dungeon, dying
//              and restarting puts you back at the dungeon, not the
//              desert (until you leave the level). once the boss
//              fight has started, restarting goes straight back to it.
//              one per scene, Level3Manager.Instance.
// ============================================================

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Level3Manager : MonoBehaviour
{
    public static Level3Manager Instance { get; private set; }

    [Header("Areas")]
    public GameObject desertRoot;       //switched off while in the dungeon
    public GameObject dungeonRoot;
    public Transform desertSpawn;
    public Transform dungeonSpawn;      //above the sand pile, the player drops onto it

    [Header("Desert look")]
    public Light sun;
    public DayNight dayNight;
    public Color desertAmbient = new Color(0.62f, 0.55f, 0.45f);
    public Color desertBackground = new Color(0.82f, 0.72f, 0.55f);
    public float desertThirst = 1.5f;   //thirst drains faster in the desert

    [Header("Dungeon look")]
    public Color dungeonAmbient = new Color(0.16f, 0.13f, 0.11f);
    public Color dungeonBackground = new Color(0.02f, 0.015f, 0.01f);

    [Header("Text")]
    public string desertObjective = "Something glitters in the sand up ahead...";
    public string dungeonObjective = "Explore the Sunken Halls";
    public string levelTitle = "Level 2\nThe Sunken Halls";
    public float titleTime = 3.5f;

    [Header("Dungeon")]
    public DungeonDoor bossDoor;        //the two key door
    public int keysNeeded = 2;
    public string bossObjective = "Enter the chamber beyond the great door";
    public BossCutscene bossCutscene;
    public Transform bossCheckpoint;    //where you restart for the boss fight

    [Header("Testing")]
    public bool startInDungeon;         //skip the desert, straight to the room

    private static bool reachedDungeon; //checkpoints, cleared when another scene loads
    private static bool reachedBoss;
    private static string levelScene;

    public bool InDungeon { get; private set; }

    private Transform player;
    private Rigidbody rb;
    private Camera cam;
    private Text objective;
    private Text title;
    private float titleStart = -100f;
    private Text banner;
    private float bannerStart = -100f;
    private const float BannerTime = 3.2f;

    //STARTING PROCEDURES
    void Awake()
    {
        Instance = this;
        DungeonKeys.Reset();

        //a different scene since last time = the checkpoint doesn't count
        string scene = SceneManager.GetActiveScene().name;
        if (levelScene != scene)
        {
            reachedDungeon = false;
            reachedBoss = false;
        }
        levelScene = scene;
    }

    //leaving for another scene clears the checkpoint
    [RuntimeInitializeOnLoadMethod]
    static void WatchScenes()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (scene.name != levelScene)
            {
                reachedDungeon = false;
                reachedBoss = false;
                levelScene = null;
            }
        };
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            rb = p.GetComponent<Rigidbody>();
        }
        cam = Camera.main;

        objective = ScreenMessage.MakeText("ObjectiveText", new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760f, 60f), 26);
        title = ScreenMessage.MakeText("LevelTitle", new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(900f, 200f), 64);
        if (title != null)
            title.color = new Color(1f, 0.85f, 0.5f, 0f);
        banner = ScreenMessage.MakeText("BannerText", new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1000f, 80f), 34);
        if (banner != null)
            banner.color = new Color(1f, 0.93f, 0.75f, 0f);

        if (startInDungeon || reachedDungeon)
            EnterDungeon(true);
        else
            EnterDesert(false);
        if (reachedBoss)
            StartCoroutine(BackToBoss());
    }

    //the boss fight checkpoint: door already open, straight into the fight
    System.Collections.IEnumerator BackToBoss()
    {
        yield return null;   //everything else has started by now
        MovePlayer(bossCheckpoint);
        if (bossDoor != null)
            bossDoor.OpenInstant();
        if (bossCutscene != null)
            bossCutscene.SkipToFight();
    }

    public static void ReachedBoss()
    {
        reachedBoss = true;
    }

    //LISTENERS
    void Update()
    {
        if (objective != null)
        {
            objective.gameObject.SetActive(!PlayerController.uiEnabled && !SandTrap.Sinking && !PlayerController.cutsceneLock);
            if (InDungeon)
            {
                string text = DungeonObjective();
                if (objective.text != text)
                    objective.text = text;
            }
        }

        if (banner != null)
        {
            float bt = Time.time - bannerStart;
            Color bc = banner.color;
            bc.a = Mathf.Clamp01(bt / 0.3f) * Mathf.Clamp01((BannerTime - bt) / 0.6f);
            banner.color = bc;
        }

        //title fades in, stays, fades out
        if (title != null)
        {
            float t = Time.time - titleStart;
            float a = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((titleTime - t) / 0.8f);
            Color c = title.color;
            c.a = a;
            title.color = c;
        }
    }

    //AREAS
    public void EnterDesert(bool movePlayer)
    {
        InDungeon = false;
        if (desertRoot != null)
            desertRoot.SetActive(true);
        ApplyLook(false);
        if (movePlayer)
            MovePlayer(desertSpawn);
        if (objective != null)
            objective.text = desertObjective;

        //the trap can go off again
        foreach (SandTrap trap in FindObjectsByType<SandTrap>(FindObjectsSortMode.None))
            trap.ResetTrap();
    }

    public void EnterDungeon(bool movePlayer)
    {
        InDungeon = true;
        reachedDungeon = true;
        if (movePlayer)
            MovePlayer(dungeonSpawn);
        if (desertRoot != null)
            desertRoot.SetActive(false);
        if (dungeonRoot != null)
            dungeonRoot.SetActive(true);
        ApplyLook(true);
        if (objective != null)
            objective.text = dungeonObjective;
        ShowTitle();
    }

    //what to do next in the dungeon
    string DungeonObjective()
    {
        if (bossCutscene != null && bossCutscene.Started)
        {
            if (bossCutscene.Finished)
                return BossShard.Current != null && !BossShard.Current.Collected
                    ? "Pick up the Level 3 shard Sekhara dropped"
                    : "Level 2 complete! Take the portal back to the Hub";
            if (bossCutscene.FightActive && bossCutscene.boss != null)
                return "Defeat " + bossCutscene.boss.bossName + ", " + bossCutscene.boss.bossTitle;
            return "";
        }
        if (PuzzleRoom.Current != null)
        {
            string room = PuzzleRoom.Current.Objective();
            if (room != "")
                return room;
        }
        if (bossDoor != null && bossDoor.IsOpen)
            return bossObjective;
        if (DungeonKeys.Found == 0)
            return dungeonObjective + " and find the " + keysNeeded + " keys";
        if (DungeonKeys.Found < keysNeeded)
            return "Keys found: " + DungeonKeys.Found + "/" + keysNeeded + ", find the other one";
        return "Bring the keys to the great door at the end of the corridor";
    }

    //message in the middle of the screen that fades after a few seconds
    public static void Banner(string text)
    {
        if (Instance == null || Instance.banner == null)
            return;
        Instance.banner.text = text;
        Instance.bannerStart = Time.time;
    }

    public void ShowTitle()
    {
        ShowTitle(levelTitle);
    }

    public void ShowTitle(string text)
    {
        if (title != null)
            title.text = text;
        titleStart = Time.time;
    }

    public void MovePlayer(Transform to)
    {
        if (to == null || player == null)
            return;
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.position = to.position;
        }
        player.position = to.position;
    }

    //sun and sky for the desert, dark and torch lit for the dungeon
    void ApplyLook(bool dungeon)
    {
        PlayerStats.thirstMultiplier = dungeon ? 1f : desertThirst;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = dungeon ? dungeonAmbient : desertAmbient;

        if (sun != null)
            sun.enabled = !dungeon;
        if (dayNight != null)
            dayNight.enabled = !dungeon;

        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = dungeon ? dungeonBackground : desertBackground;
        }
    }
}
