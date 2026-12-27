// ============================================================
// Title:       LevelBag
// Version:     1.0
// Written by:  cthullu96
// Description: the bag in levels, opened with i or the bag button.
//              shows your stored food and drink. pack moves one to the
//              hotbar, eat uses one, pressing a hotbar slot puts it back.
//              the game pauses while it's open. made by PlayerInventory
//              from the prefabs linked in Resources/UI/LevelBag.
//              not in the hub (it has its own inventory).
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelBag : MonoBehaviour
{
    [Header("Prefabs (Assets/UI)")]
    public GameObject windowPrefab;      //GeneralTextWindow, the bag's window
    public GameObject foodCardPrefab;    //FoodCard, one per food and drink
    public GameObject buttonPrefab;      //GeneralButton, for the slots and the bag button

    [Header("Layout")]
    public Vector2 cardSize = new Vector2(300f, 400f);
    public float cardSpacing = 20f;
    public Vector2 slotSize = new Vector2(150f, 96f);
    public bool pauseWhileOpen = true;

    public static LevelBag Instance { get; private set; }
    public bool IsOpen { get { return frame != null && frame.activeSelf; } }

    private GameObject frame;
    private RectTransform grid;
    private LayoutElement gridSize;
    private PlayerStats stats;
    private int cardCount;
    private bool wasOpen;
    private float savedTimeScale = 1f;
    private readonly List<KeyValuePair<ConsumableData, Button>> eatButtons = new List<KeyValuePair<ConsumableData, Button>>();

    //called by PlayerInventory
    public static void Create(PlayerInventory inventory)
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Hub" || scene == "Main Menu" || Instance != null)
            return;

        LevelBag prefab = Resources.Load<LevelBag>("UI/LevelBag");
        if (prefab == null)
        {
            Debug.LogWarning("LevelBag: Resources/UI/LevelBag is missing, no bag in this level");
            return;
        }
        LevelBag bag = Instantiate(prefab);
        bag.name = "LevelBag";
        bag.Build(inventory);
    }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (wasOpen && pauseWhileOpen)
            Time.timeScale = savedTimeScale;
    }

    //building
    void Build(PlayerInventory inventory)
    {
        stats = inventory.GetComponent<PlayerStats>();
        Canvas canvas = FindCanvas(inventory);
        if (canvas == null || windowPrefab == null || foodCardPrefab == null || buttonPrefab == null)
        {
            Debug.LogWarning("LevelBag: no Canvas in the scene or a prefab link is empty");
            return;
        }

        //container stays on, the frame inside it is shown and hidden
        GameObject container = new GameObject("BagMenu", typeof(RectTransform));
        container.SetActive(false);   //off until it's all set up
        RectTransform c = (RectTransform)container.transform;
        c.SetParent(canvas.transform, false);
        Stretch(c);
        Transform death = canvas.transform.Find("DeathScreen");
        if (death != null)
            c.SetSiblingIndex(death.GetSiblingIndex());   //death screen stays on top

        frame = Instantiate(windowPrefab, c);
        frame.name = "Frame";
        InactiveOnStart hider = frame.GetComponent<InactiveOnStart>();
        if (hider != null)
            DestroyImmediate(hider);   //hidden below instead

        SetText(frame.transform.Find("Title/Label"), "Bag");
        Transform content = frame.transform.Find("Scroll View/Viewport/Content");
        Transform heading = content != null ? content.Find("Title1") : null;
        Transform body = content != null ? content.Find("Context") : null;
        SetText(heading, "Hotbar");
        SetText(body, "Food and drink you pick up while the hotbar (4-9) is full goes in here.\n" +
                      "<b>PACK 1</b> moves one into a free hotbar slot, <b>EAT</b> uses one straight away.\n" +
                      "Press a hotbar slot to put it back in the bag. Press <b>I</b> to close.");

        if (content != null)
        {
            BuildHotbar(content, body != null ? body.GetSiblingIndex() + 1 : content.childCount);
            if (heading != null)
            {
                Transform second = Instantiate(heading.gameObject, content).transform;
                second.name = "Title2";
                SetText(second, "Food and drink in the bag");
            }
            BuildCards(content);
        }

        frame.SetActive(false);
        container.SetActive(true);
        BuildBagButton(inventory, canvas);
    }

    //the six hotbar slots, run by a BackpackBox
    void BuildHotbar(Transform content, int index)
    {
        GameObject row = new GameObject("Hotbar", typeof(RectTransform));
        row.transform.SetParent(content, false);
        row.transform.SetSiblingIndex(index);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        row.AddComponent<LayoutElement>().preferredHeight = slotSize.y + 10f;

        BackpackBox box = row.AddComponent<BackpackBox>();
        int count = box.slots.Length;
        box.labels = new Text[count];
        for (int i = 0; i < count; i++)
        {
            GameObject b = Instantiate(buttonPrefab, row.transform);
            b.name = "Slot " + (i + 4);
            ((RectTransform)b.transform).sizeDelta = slotSize;
            box.slots[i] = b.GetComponent<Button>();
            box.labels[i] = b.GetComponentInChildren<Text>(true);
        }
    }

    //a card for every food and drink, with an eat button added
    void BuildCards(Transform content)
    {
        GameObject g = new GameObject("Items", typeof(RectTransform));
        g.transform.SetParent(content, false);
        grid = (RectTransform)g.transform;
        GridLayoutGroup layout = g.AddComponent<GridLayoutGroup>();
        layout.cellSize = cardSize;
        layout.spacing = Vector2.one * cardSpacing;
        layout.childAlignment = TextAnchor.UpperCenter;
        gridSize = g.AddComponent<LayoutElement>();

        ItemDatabase db = ItemDatabase.Instance;
        if (db == null)
            return;
        List<ConsumableData> all = new List<ConsumableData>(db.food);
        all.AddRange(db.drinks);
        foreach (ConsumableData item in all)
        {
            if (item == null)
                continue;
            GameObject cardObject = Instantiate(foodCardPrefab, grid);
            cardObject.name = item.displayName;
            FoodCard card = cardObject.GetComponent<FoodCard>();
            card.item = item;
            cardCount++;

            if (card.actionButton == null)
                continue;
            GameObject eat = Instantiate(card.actionButton.gameObject, card.actionButton.transform.parent);
            eat.name = "EatButton";
            SetText(eat.transform, "EAT");
            Button eatButton = eat.GetComponent<Button>();
            ConsumableData food = item;
            eatButton.onClick.AddListener(() => Eat(food));
            eatButtons.Add(new KeyValuePair<ConsumableData, Button>(item, eatButton));
        }
        SizeGrid();
    }

    //bag button, right of the inventory bar
    void BuildBagButton(PlayerInventory inventory, Canvas canvas)
    {
        Transform parent = inventory.inventoryPanel != null ? inventory.inventoryPanel.transform : canvas.transform;
        GameObject b = Instantiate(buttonPrefab, parent);
        b.name = "BagButton";
        b.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform r = (RectTransform)b.transform;
        bool besideBar = inventory.inventoryPanel != null;
        r.anchorMin = r.anchorMax = besideBar ? new Vector2(1f, 0.5f) : new Vector2(1f, 0f);
        r.pivot = besideBar ? new Vector2(0f, 0.5f) : new Vector2(1f, 0f);
        r.anchoredPosition = besideBar ? new Vector2(14f, 0f) : new Vector2(-20f, 200f);
        r.sizeDelta = new Vector2(150f, 70f);
        SetText(b.transform, "BAG  I");
        b.GetComponent<Button>().onClick.AddListener(Toggle);
    }

    //opening and closing
    void Update()
    {
        if (frame == null)
            return;

        if (GameInput.Inventory.WasPressedThisFrame())
        {
            if (IsOpen)
                Toggle();
            else if (!PlayerController.uiEnabled)
                Toggle();
        }

        //the window's close button hides it, catch that here
        if (wasOpen && !IsOpen)
            Closed();

        if (IsOpen)
        {
            foreach (KeyValuePair<ConsumableData, Button> e in eatButtons)
                e.Value.interactable = ProfileManager.Profile.GetStoredFood(e.Key.id) > 0;
            SizeGrid();
        }
    }

    public void Toggle()
    {
        if (frame == null)
            return;
        if (IsOpen)
        {
            frame.SetActive(false);
            Closed();
            return;
        }
        if (PlayerController.cutsceneLock)
            return;

        frame.SetActive(true);
        wasOpen = true;
        if (pauseWhileOpen)
        {
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
        }
        FoodCard.RefreshAll();
        BackpackBox.RefreshAll();
    }

    void Closed()
    {
        wasOpen = false;
        if (pauseWhileOpen && Time.timeScale == 0f)
            Time.timeScale = savedTimeScale;
    }

    //eating
    void Eat(ConsumableData item)
    {
        if (stats == null || !ProfileManager.Profile.TakeStoredFood(item.id))
            return;
        stats.Consume(item);
        FloatingText.Show(stats.transform.position + Vector3.up, item.displayName);
        FoodCard.RefreshAll();
        BackpackBox.RefreshAll();
    }

    //helpers
    //makes the grid as tall as its rows so it scrolls right
    void SizeGrid()
    {
        if (grid == null || gridSize == null)
            return;
        float width = grid.rect.width > 1f ? grid.rect.width : 1200f;
        int columns = Mathf.Max(1, Mathf.FloorToInt((width + cardSpacing) / (cardSize.x + cardSpacing)));
        int rows = Mathf.Max(1, Mathf.CeilToInt(cardCount / (float)columns));
        gridSize.preferredHeight = rows * cardSize.y + (rows - 1) * cardSpacing + 10f;
    }

    static Canvas FindCanvas(PlayerInventory inventory)
    {
        if (inventory.inventoryPanel != null)
        {
            Canvas c = inventory.inventoryPanel.GetComponentInParent<Canvas>(true);
            if (c != null)
                return c.rootCanvas;
        }
        GameObject named = GameObject.Find("Canvas");
        return named != null ? named.GetComponent<Canvas>() : null;
    }

    static void SetText(Transform t, string text)
    {
        if (t == null)
            return;
        Text label = t.GetComponent<Text>();
        if (label == null)
            label = t.GetComponentInChildren<Text>(true);
        if (label != null)
            label.text = text;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
