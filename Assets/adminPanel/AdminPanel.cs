// ============================================================
// Title:       AdminPanel
// Version:     1.1
// Written by:  Ashar
// Description: TESTING ONLY. A side panel (right 20% of the screen)
//              that P opens/closes in every scene. It's spawned by
//              itself from Resources/AdminPanel, nothing needs to be
//              placed in a scene, and it survives scene changes.
//              This file is the core: spawning, the P key, the
//              Canvas/Frame/Panel/scroll view and the small helpers
//              that make rows (dropdown sections, buttons, sliders,
//              toggles, fields). The controls themselves are in
//              AdminPanelSections.cs, add new ones there.
// ============================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class AdminPanel : MonoBehaviour
{
    [Header("Built-in UI look (set in the prefab)")]
    public Font font;
    public Sprite uiSprite;          // UISprite: buttons
    public Sprite background;        // Background: slider/scrollbar track, toggle box
    public Sprite inputBackground;   // InputFieldBackground
    public Sprite knob;              // Knob: slider handle
    public Sprite checkmark;         // Checkmark: toggles

    [Header("Panel")]
    [Range(0.1f, 0.5f)] public float widthPercent = 0.2f;   // share of the screen width
    public bool startOpen = false;
    [Tooltip("Off = only spawns in the editor, not in builds (WebGL / exe)")]
    public bool includeInBuilds = true;

    //layout
    const int FontSize = 15;
    const float RowHeight = 30f;
    static readonly Color PanelColour = new Color(0.07f, 0.08f, 0.1f, 0.94f);
    static readonly Color TitleColour = new Color(0.55f, 0.1f, 0.1f, 1f);
    static readonly Color HeaderColour = new Color(1f, 0.8f, 0.3f, 1f);
    static readonly Color TextColour = new Color(0.92f, 0.92f, 0.92f, 1f);
    static readonly Color DimTextColour = new Color(0.65f, 0.68f, 0.72f, 1f);
    static readonly Color ButtonColour = new Color(0.22f, 0.25f, 0.3f, 1f);
    static readonly Color AccentColour = new Color(0.3f, 0.6f, 1f, 1f);

    static AdminPanel instance;

    //true once the panel has spawned (the version label shows "P for admin panel" then)
    public static bool IsRunning
    {
        get { return instance != null; }
    }

    //ui
    private GameObject frame;
    private RectTransform panel;
    private RectTransform content;
    private GameObject inputBlocker;   // has OverlayUI: freezes the player while typing / hovering the panel
    private readonly List<Action> refreshers = new List<Action>();        // labels, sliders, toggles: kept live
    private readonly List<Action> fieldRefreshers = new List<Action>();   // input fields: only on open / scene load
    private float refreshTimer;

    //dropdown sections
    class Section
    {
        public string title;
        public GameObject body;
        public Text arrow;
    }
    private readonly List<Section> sections = new List<Section>();
    private Transform currentParent;   // rows go here: the open section's body
    private GameObject currentBody;
    static readonly Dictionary<string, bool> expanded = new Dictionary<string, bool>();   // kept across scene loads
    const string ArrowOpen = "▼";     // ▼
    const string ArrowClosed = "►";   // ►

    //SPAWNING
    //runs once when the game starts, whatever scene it starts in
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Spawn()
    {
        if (instance != null)
            return;

        GameObject prefab = Resources.Load<GameObject>("AdminPanel");
        if (prefab == null)
            return;

        AdminPanel settings = prefab.GetComponent<AdminPanel>();
        if (settings == null || (!Application.isEditor && !settings.includeInBuilds))
            return;

        GameObject go = Instantiate(prefab);
        go.name = "AdminPanel";
        DontDestroyOnLoad(go);
    }

    //STARTING PROCEDURES
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);   // one is already running (e.g. a copy was also put in a scene)
            return;
        }
        instance = this;

        BuildShell();
        frame.SetActive(startOpen);
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureEventSystem();
        FindSceneObjects();
        RebuildContent();
    }

    //the panel's buttons need an EventSystem, every scene has one but just in case
    void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;
        GameObject es = new GameObject("EventSystem (AdminPanel)");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    //LISTENERS
    void Update()
    {
        bool typing = IsTyping();

        if (!typing && GameInput.AdminPanel.WasPressedThisFrame())
            SetOpen(!frame.activeSelf);

        //freeze the player while typing in a field or with the mouse over the panel,
        //so typing "5" doesn't eat food, WASD doesn't move and clicks don't shoot
        bool block = frame.activeSelf && (typing || PointerOverPanel());
        if (inputBlocker.activeSelf != block)
            inputBlocker.SetActive(block);

        UpdateCheats();

        if (frame.activeSelf)
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.1f;
                Refresh();
            }
        }
    }

    void SetOpen(bool open)
    {
        frame.SetActive(open);
        if (open)
        {
            FindSceneObjects();
            RefreshFields();
            Refresh();
        }
    }

    bool PointerOverPanel()
    {
        return RectTransformUtility.RectangleContainsScreenPoint(panel, GameInput.PointerPosition, null);
    }

    static bool IsTyping()
    {
        EventSystem es = EventSystem.current;
        if (es == null || es.currentSelectedGameObject == null)
            return false;
        InputField field = es.currentSelectedGameObject.GetComponent<InputField>();
        return field != null && field.isFocused;
    }

    void Refresh()
    {
        foreach (Action a in refreshers)
            a();
    }

    void RefreshFields()
    {
        foreach (Action a in fieldRefreshers)
            a();
    }

    //SHELL
    //AdminPanel (container, always on) > Frame (toggled by P) > Panel (right side) > Title + Scroll View
    void BuildShell()
    {
        RectTransform root = GetComponent<RectTransform>();
        if (root == null)
            root = gameObject.AddComponent<RectTransform>();

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;   // above every scene's own UI

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        frame = Stretch(NewRect("Frame", transform)).gameObject;

        inputBlocker = new GameObject("InputBlocker");
        inputBlocker.transform.SetParent(transform, false);
        inputBlocker.SetActive(false);
        inputBlocker.AddComponent<OverlayUI>();

        //panel: right side, widthPercent of the screen
        panel = NewRect("Panel", frame.transform);
        panel.anchorMin = new Vector2(1f - widthPercent, 0f);
        panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = PanelColour;

        //title bar
        RectTransform title = NewRect("Title", panel);
        title.anchorMin = new Vector2(0f, 1f);
        title.anchorMax = Vector2.one;
        title.pivot = new Vector2(0.5f, 1f);
        title.sizeDelta = new Vector2(0f, 44f);
        title.gameObject.AddComponent<Image>().color = TitleColour;
        HorizontalLayoutGroup th = title.gameObject.AddComponent<HorizontalLayoutGroup>();
        th.padding = new RectOffset(10, 6, 6, 6);
        th.childControlWidth = true;
        th.childControlHeight = true;
        th.childForceExpandWidth = false;
        Text titleText = Label(title, "ADMIN PANEL  <size=12>(testing only, P)</size>", 1f);
        titleText.fontSize = 18;
        titleText.fontStyle = FontStyle.Bold;
        titleText.supportRichText = true;
        Btn(title, "X", () => SetOpen(false), 0.15f);

        //scroll view
        RectTransform scroll = NewRect("Scroll View", panel);
        Stretch(scroll);
        scroll.offsetMax = new Vector2(0f, -44f);
        ScrollRect sr = scroll.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 35f;

        RectTransform viewport = NewRect("Viewport", scroll);
        Stretch(viewport);
        viewport.offsetMax = new Vector2(-14f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);   // something to drag on

        content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(8, 8, 8, 20);
        v.spacing = 6f;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject bar = DefaultControls.CreateScrollbar(Res);
        bar.name = "Scrollbar";
        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.SetParent(scroll, false);
        barRect.anchorMin = new Vector2(1f, 0f);
        barRect.anchorMax = Vector2.one;
        barRect.pivot = new Vector2(1f, 0.5f);
        barRect.sizeDelta = new Vector2(12f, 0f);
        barRect.anchoredPosition = Vector2.zero;
        Scrollbar scrollbar = bar.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        bar.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
        scrollbar.handleRect.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.35f);

        sr.viewport = viewport;
        sr.content = content;
        sr.verticalScrollbar = scrollbar;
        sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
    }

    void RebuildContent()
    {
        refreshers.Clear();
        fieldRefreshers.Clear();
        sections.Clear();
        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);

        currentParent = content;
        currentBody = null;
        Buttons(("Expand all", () => SetAllSections(true)), ("Collapse all", () => SetAllSections(false)));

        BuildSections();   // AdminPanelSections.cs
        RefreshFields();
        Refresh();
    }

    //ROW HELPERS (used by AdminPanelSections.cs)

    DefaultControls.Resources Res
    {
        get
        {
            return new DefaultControls.Resources
            {
                standard = uiSprite, background = background, inputField = inputBackground,
                knob = knob, checkmark = checkmark
            };
        }
    }

    Font UIFont
    {
        get
        {
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // starts a dropdown section: a header bar that opens/closes it, every row after it goes inside
    // (until the next Header). openByDefault is only used the first time, then it remembers
    void Header(string title, bool openByDefault = false)
    {
        RectTransform root = NewRect("Section " + title, content);
        VerticalLayoutGroup rv = root.gameObject.AddComponent<VerticalLayoutGroup>();
        rv.spacing = 4f;
        rv.childControlWidth = true;
        rv.childControlHeight = true;
        rv.childForceExpandWidth = true;
        rv.childForceExpandHeight = false;

        //header bar
        GameObject bar = DefaultControls.CreateButton(Res);
        bar.name = "Header";
        bar.transform.SetParent(root, false);
        LayoutElement le = bar.AddComponent<LayoutElement>();
        le.minHeight = 32f;
        le.preferredHeight = 32f;
        bar.GetComponent<Image>().color = Color.white;
        Button button = bar.GetComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cb = button.colors;
        cb.normalColor = new Color(0.13f, 0.15f, 0.19f, 1f);
        cb.selectedColor = cb.normalColor;
        cb.highlightedColor = new Color(0.19f, 0.22f, 0.28f, 1f);
        cb.pressedColor = new Color(0.25f, 0.3f, 0.38f, 1f);
        button.colors = cb;

        Text arrow = bar.GetComponentInChildren<Text>();
        StyleText(arrow, "", HeaderColour);
        arrow.fontSize = 16;
        arrow.fontStyle = FontStyle.Bold;
        arrow.alignment = TextAnchor.MiddleLeft;
        arrow.rectTransform.offsetMin = new Vector2(10f, 0f);

        //body: the section's rows
        RectTransform body = NewRect("Body", root);
        VerticalLayoutGroup bv = body.gameObject.AddComponent<VerticalLayoutGroup>();
        bv.padding = new RectOffset(4, 0, 2, 6);
        bv.spacing = 4f;
        bv.childControlWidth = true;
        bv.childControlHeight = true;
        bv.childForceExpandWidth = true;
        bv.childForceExpandHeight = false;

        Section s = new Section { title = title, body = body.gameObject, arrow = arrow };
        sections.Add(s);
        if (!expanded.ContainsKey(title))
            expanded[title] = openByDefault;
        SetSection(s, expanded[title]);
        button.onClick.AddListener(() =>
        {
            SetSection(s, !s.body.activeSelf);
            Deselect();
            Refresh();
        });

        currentParent = body;
        currentBody = body.gameObject;
    }

    void SetSection(Section s, bool open)
    {
        expanded[s.title] = open;
        s.body.SetActive(open);
        s.arrow.text = (open ? ArrowOpen : ArrowClosed) + "  " + s.title.ToUpper();
    }

    void SetAllSections(bool open)
    {
        foreach (Section s in sections)
            SetSection(s, open);
    }

    // keeps something up to date while its section is open
    void Live(Action refresh)
    {
        GameObject body = currentBody;
        refreshers.Add(() =>
        {
            if (body == null || body.activeInHierarchy)
                refresh();
        });
    }

    // grey line of text that stays up to date
    void Info(Func<string> text)
    {
        Transform row = Row(22f);
        Text t = Label(row, "", 1f);
        t.color = DimTextColour;
        t.fontSize = 13;
        Live(() => t.text = text());
    }

    // small sub-heading inside a section
    void SubHeader(string text)
    {
        Transform row = Row(24f);
        Text t = Label(row, text, 1f);
        t.color = HeaderColour * 0.85f;
        t.fontSize = 13;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.LowerLeft;
    }

    // one line of grey text, e.g. "No player in this scene"
    void Note(string text)
    {
        Transform row = Row(22f);
        Text t = Label(row, text, 1f);
        t.color = DimTextColour;
        t.fontSize = 13;
        t.fontStyle = FontStyle.Italic;
    }

    // a row of buttons side by side, e.g. Buttons(("+100", () => ...), ("+1000", () => ...))
    void Buttons(params (string label, Action onClick)[] buttons)
    {
        Transform row = Row();
        foreach (var b in buttons)
            Btn(row, b.label, b.onClick, 1f);
    }

    // label | slider | field (drag the slider, or type an exact value and press Enter / click away.
    // a typed value can go above the slider's top end, never below its bottom end)
    void SliderRow(string label, float min, float max, Func<float> get, Action<float> set, string format = "0.0", bool whole = false)
    {
        Transform row = Row();
        Label(row, label, 1f);

        GameObject go = DefaultControls.CreateSlider(Res);
        go.name = "Slider " + label;
        go.transform.SetParent(row, false);
        Flex(go, 1.4f);
        Slider s = go.GetComponent<Slider>();
        s.minValue = min;
        s.maxValue = max;
        s.wholeNumbers = whole;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        go.transform.Find("Background").GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = AccentColour;

        InputField value = Field(row, "", whole ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber, 0.6f);
        value.textComponent.alignment = TextAnchor.MiddleRight;

        s.onValueChanged.AddListener(v =>
        {
            set(v);
            value.text = Num(v, format);
        });
        value.onEndEdit.AddListener(text =>
        {
            if (TryNumber(text, out float typed))
                set(Mathf.Max(min, whole ? Mathf.Round(typed) : typed));
            float now = get();
            s.SetValueWithoutNotify(now);
            value.text = Num(now, format);
        });
        Live(() =>
        {
            float current = get();
            if (!Dragging(go))
                s.SetValueWithoutNotify(current);
            if (!value.isFocused)
                value.text = Num(current, format);
        });
    }

    // checkbox
    void ToggleRow(string label, Func<bool> get, Action<bool> set)
    {
        Transform row = Row();
        GameObject go = DefaultControls.CreateToggle(Res);
        go.name = "Toggle " + label;
        go.transform.SetParent(row, false);
        Flex(go, 1f);

        RectTransform box = (RectTransform)go.transform.Find("Background");
        box.anchorMin = box.anchorMax = new Vector2(0f, 0.5f);
        box.anchoredPosition = new Vector2(10f, 0f);
        Text t = go.transform.Find("Label").GetComponent<Text>();
        StyleText(t, label, TextColour);
        t.alignment = TextAnchor.MiddleLeft;
        RectTransform tr = t.rectTransform;
        tr.offsetMin = new Vector2(28f, 0f);
        tr.offsetMax = Vector2.zero;

        Toggle toggle = go.GetComponent<Toggle>();
        toggle.navigation = new Navigation { mode = Navigation.Mode.None };
        toggle.onValueChanged.AddListener(v =>
        {
            set(v);
            Deselect();
        });
        Live(() => toggle.SetIsOnWithoutNotify(get()));
    }

    // label | field | Set (Enter in the field works too)
    void FieldRow(string label, Func<string> get, Action<string> apply, InputField.ContentType type = InputField.ContentType.DecimalNumber)
    {
        Transform row = Row();
        Label(row, label, 1f);
        InputField f = Field(row, "", type, 1f);
        Action submit = () =>
        {
            apply(f.text);
            f.text = get();   // only this field, so other fields keep what's typed in them
        };
        Btn(row, "Set", submit, 0.45f);
        f.onEndEdit.AddListener(_ =>
        {
            if (EnterPressed())
                submit();
        });
        fieldRefreshers.Add(() =>
        {
            if (!f.isFocused)
                f.text = get();
        });
    }

    InputField Field(Transform parent, string placeholder, InputField.ContentType type, float flex)
    {
        GameObject go = DefaultControls.CreateInputField(Res);
        go.name = "Field";
        go.transform.SetParent(parent, false);
        Flex(go, flex);
        InputField f = go.GetComponent<InputField>();
        f.contentType = type;
        f.navigation = new Navigation { mode = Navigation.Mode.None };
        StyleText(f.textComponent, "", new Color(0.1f, 0.1f, 0.1f));
        StyleText((Text)f.placeholder, placeholder, new Color(0.4f, 0.4f, 0.4f));
        return f;
    }

    Button Btn(Transform parent, string label, Action onClick, float flex)
    {
        GameObject go = DefaultControls.CreateButton(Res);
        go.name = "Button " + label;
        go.transform.SetParent(parent, false);
        Flex(go, flex);
        go.GetComponent<Image>().color = Color.white;
        StyleText(go.GetComponentInChildren<Text>(), label, TextColour);

        Button b = go.GetComponent<Button>();
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cb = b.colors;
        cb.normalColor = ButtonColour;
        cb.selectedColor = ButtonColour;
        cb.highlightedColor = ButtonColour * 1.45f;
        cb.pressedColor = AccentColour;
        cb.colorMultiplier = 1f;
        b.colors = cb;
        b.onClick.AddListener(() =>
        {
            onClick();
            Deselect();   // so Enter/Space later doesn't press it again
            Refresh();
        });
        return b;
    }

    Transform Row(float height = RowHeight)
    {
        RectTransform r = NewRect("Row", currentParent != null ? currentParent : content);
        HorizontalLayoutGroup h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 4f;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
        LayoutElement le = r.gameObject.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        return r;
    }

    Text Label(Transform parent, string text, float flex)
    {
        RectTransform r = NewRect("Label", parent);
        Text t = r.gameObject.AddComponent<Text>();
        StyleText(t, text, TextColour);
        t.alignment = TextAnchor.MiddleLeft;
        t.raycastTarget = false;
        Flex(r.gameObject, flex);
        return t;
    }

    void StyleText(Text t, string text, Color colour)
    {
        t.font = UIFont;
        t.fontSize = FontSize;
        t.color = colour;
        t.text = text;
        t.resizeTextForBestFit = false;   // inside a scroll view, see UI POLICY
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
    }

    // share of the row's width (widths are only shared out by flex)
    static void Flex(GameObject go, float flex)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null)
            le = go.AddComponent<LayoutElement>();
        le.minWidth = 0f;
        le.preferredWidth = 0f;
        le.flexibleWidth = flex;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(parent, false);
        return r;
    }

    static RectTransform Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        return r;
    }

    static bool Dragging(GameObject go)
    {
        EventSystem es = EventSystem.current;
        return es != null && es.currentSelectedGameObject == go && Mouse.current != null && Mouse.current.leftButton.isPressed;
    }

    static void Deselect()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    static bool EnterPressed()
    {
        Keyboard k = Keyboard.current;
        return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
    }

    // numbers typed in fields, "." as the decimal point
    static bool TryNumber(string text, out float value)
    {
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    static string Num(float value, string format = "0.##")
    {
        return value.ToString(format, CultureInfo.InvariantCulture);
    }
}
