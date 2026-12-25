// ============================================================
// Title:       TestZoneBrowser
// Version:     1.0
// Written by:  Ashar
// Description: The prefab browser in the testZone scene. You walk
//              round the baseplate as the player, and H (or the
//              OPEN BROWSER button in the top left corner) opens
//              the browser over the screen.
//              The browser is a border round the screen: the list
//              of every prefab on the left, the name, previous /
//              next and ROAM (close) along the top, zoom along the
//              bottom, and the UI prefab you picked in the middle
//              at its real size. Scroll or drag to move round it,
//              Ctrl + scroll to zoom. ALL BUTTONS shows every
//              button template and action button.
//              Previews are for looks only: the prefab's scripts are
//              taken off, so its buttons don't do anything.
//              World prefabs in the list take you to the copy on
//              the baseplate and close the browser.
//              The list and the pages are made when the scene
//              starts, so they always show the latest version of
//              each prefab. New UI prefab: add it to UI Prefabs (or
//              right click this component > Find all prefabs). New
//              world prefab: drop a copy in a group under
//              World Prefabs.
// ============================================================

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TestZoneBrowser : MonoBehaviour
{
    public static TestZoneBrowser Instance { get; private set; }

    [Header("Parts")]
    public GameObject frame;            // the browser, has OverlayUI so the player stops while it's open
    public GameObject openButton;       // top left while you're roaming
    public GameObject roamHint;         // controls along the bottom while you're roaming

    [Header("List")]
    public RectTransform listContent;
    public Button listButtonTemplate;   // switched off, copied for each prefab
    public Text listHeaderTemplate;     // switched off, copied for each group name

    [Header("Viewer")]
    public Text pageName;
    public ScrollRect viewer;
    public Text zoomText;
    public Text sectionTemplate;        // switched off, copied for Templates / Actions on the buttons page
    public Text captionTemplate;        // switched off, copied for the names under the buttons
    public Color screenColour = new Color(0.33f, 0.36f, 0.42f);   // behind each prefab, the size of the game screen

    [Header("Prefabs")]
    public GameObject[] uiPrefabs;
    public GameObject[] buttonTemplates;
    public GameObject[] actionButtons;
    public Transform worldPrefabs;      // World Prefabs: one child per group, the copies inside

    [Header("Player")]
    public Transform player;
    public Transform startPoint;

    static readonly Vector2 ScreenSize = new Vector2(1920f, 1080f);   // the size every menu is made for
    static readonly Vector2 CardSize = new Vector2(300f, 400f);       // what the shop and inventory grids give a card
    const float MinZoom = 0.2f, MaxZoom = 4f, MaxFit = 2.5f;
    const float Margin = 40f;           // space round the page in the viewer

    int page = -1;                      // 0 = all buttons, 1 and up = uiPrefabs
    RectTransform pageRoot;             // what's showing, inside the viewer's content
    Vector2 pageSize;
    float zoom = 1f, fitZoom = 1f;

    public bool IsOpen
    {
        get { return frame != null && frame.activeSelf; }
    }

    int PageCount
    {
        get { return 1 + (uiPrefabs != null ? uiPrefabs.Length : 0); }
    }

    //STARTING PROCEDURES
    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        listButtonTemplate.gameObject.SetActive(false);
        listHeaderTemplate.gameObject.SetActive(false);
        sectionTemplate.gameObject.SetActive(false);
        captionTemplate.gameObject.SetActive(false);
        BuildList();
        SetOpen(true);
    }

    //LISTENERS
    void Update()
    {
        if (GameInput.HideUI.WasPressedThisFrame())
            SetOpen(!IsOpen);
        if (!IsOpen)
            return;

        //Ctrl + scroll zooms instead of scrolling
        bool ctrl = Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;
        viewer.scrollSensitivity = ctrl ? 0f : 40f;
        if (ctrl && Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (scroll != 0f)
                SetZoom(zoom * (scroll > 0f ? 1.15f : 1f / 1.15f));
        }
    }

    //OPEN AND CLOSE
    public void SetOpen(bool open)
    {
        frame.SetActive(open);
        if (openButton != null)
            openButton.SetActive(!open);
        if (roamHint != null)
            roamHint.SetActive(!open);
        if (open && page < 0)
            Show(0);
        Deselect();
    }

    public void Open()
    {
        SetOpen(true);
    }

    public void Roam()
    {
        SetOpen(false);
    }

    //a selected button would be pressed again by Space (jump)
    void Deselect()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    //LIST
    void BuildList()
    {
        AddHeader("Buttons", 30);
        AddEntry("All buttons", () => Show(0));

        AddHeader("UI Prefabs", 30);
        for (int i = 0; i < PageCount - 1; i++)
        {
            int p = i + 1;
            if (uiPrefabs[i] != null)
                AddEntry(uiPrefabs[i].name, () => Show(p));
        }

        if (worldPrefabs == null)
            return;
        AddHeader("World Prefabs", 30);
        foreach (Transform group in worldPrefabs)
        {
            if (group.name == "Labels" || group.childCount == 0)
                continue;
            AddHeader(group.name, 24);
            foreach (Transform t in group)
            {
                Transform target = t;
                AddEntry(t.name, () => GoTo(target));
            }
        }
    }

    void AddHeader(string text, int size)
    {
        Text h = Instantiate(listHeaderTemplate, listContent);
        h.gameObject.SetActive(true);
        h.name = text + " Header";
        h.text = text;
        h.fontSize = size;
    }

    void AddEntry(string label, UnityEngine.Events.UnityAction onClick)
    {
        Button b = Instantiate(listButtonTemplate, listContent);
        b.gameObject.SetActive(true);
        b.name = label;
        Text t = b.GetComponentInChildren<Text>();
        t.text = Clean(label).ToUpper();
        t.resizeTextForBestFit = false;   //no Best Fit inside a scroll view
        t.fontSize = 18;
        b.onClick.AddListener(onClick);
    }

    //TypoGraphica (demo) has no punctuation and a thin space
    static string Clean(string s)
    {
        foreach (char c in "_-()[]/.,:'")
            s = s.Replace(c, ' ');
        return s.Trim().Replace(" ", "  ");
    }

    //PAGES
    public void Next()
    {
        Show((page + 1) % PageCount);
    }

    public void Previous()
    {
        Show((page - 1 + PageCount) % PageCount);
    }

    public void Show(int index)
    {
        if (index < 0 || index >= PageCount)
            return;
        if (pageRoot != null)
            Destroy(pageRoot.gameObject);
        page = index;

        pageRoot = new GameObject("Page", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RectTransform>();
        pageRoot.SetParent(viewer.content, false);
        pageRoot.anchorMin = pageRoot.anchorMax = pageRoot.pivot = new Vector2(0.5f, 0.5f);
        pageRoot.GetComponent<RawImage>().color = screenColour;

        if (index == 0)
        {
            pageName.text = Clean("All buttons").ToUpper();
            BuildButtonsPage();
        }
        else
        {
            GameObject prefab = uiPrefabs[index - 1];
            pageName.text = Clean(prefab.name).ToUpper();
            ShowPrefab(prefab);
        }

        pageRoot.sizeDelta = pageSize;
        Canvas.ForceUpdateCanvases();
        Rect v = viewer.viewport.rect;
        float fitWidth = (v.width - Margin * 2f) / pageSize.x;
        float fitHeight = (v.height - Margin * 2f) / pageSize.y;
        fitZoom = Mathf.Clamp(index == 0 ? fitWidth : Mathf.Min(fitWidth, fitHeight), MinZoom, MaxFit);
        SetZoom(fitZoom);
        viewer.velocity = Vector2.zero;
        viewer.normalizedPosition = new Vector2(0.5f, 1f);
        Deselect();
    }

    //a UI prefab at its real size: menus that fill the screen get a 1920x1080 page, smaller things a page round them
    void ShowPrefab(GameObject prefab)
    {
        pageSize = ScreenSize;
        pageRoot.sizeDelta = pageSize;

        //made switched off, so the prefab's own scripts are gone before they can run
        pageRoot.gameObject.SetActive(false);
        GameObject inst = Instantiate(prefab, pageRoot);
        inst.name = prefab.name;

        //menus keep their Frame hidden until they're opened: show it so there's something to look at
        foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            if (t.name == "Frame" || t.GetComponent<InactiveOnStart>() != null)
                t.gameObject.SetActive(true);
        RemoveScripts(inst);

        RectTransform r = inst.GetComponent<RectTransform>();
        if (r.localScale.x < 0.1f)
            r.localScale = Vector3.one;   //made to float in the world (MobHealthBar)
        if (r.anchorMin == r.anchorMax)
        {
            if (r.sizeDelta.x < 1f || r.sizeDelta.y < 1f)
                r.sizeDelta = CardSize;   //cards saved with no size, their grid normally gives it
            Vector2 size = r.sizeDelta;
            pageSize = new Vector2(Mathf.Max(size.x + 160f, 480f), Mathf.Max(size.y + 160f, 320f));
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.Scale(r.pivot - new Vector2(0.5f, 0.5f), size);   //centred
        }
        pageRoot.gameObject.SetActive(true);
    }

    //the browser only shows what a prefab looks like: without its scripts (ours have no namespace, Unity's do)
    //QUIT GAME or RETURN TO HUB can't go off, and cards don't need an item. Buttons still react to the mouse
    static void RemoveScripts(GameObject inst)
    {
        MonoBehaviour[] scripts = inst.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = scripts.Length - 1; i >= 0; i--)
            if (scripts[i] != null && string.IsNullOrEmpty(scripts[i].GetType().Namespace))
                DestroyImmediate(scripts[i]);
        foreach (Button b in inst.GetComponentsInChildren<Button>(true))
            b.onClick = new Button.ButtonClickedEvent();
    }

    const int Columns = 5;
    const float CellWidth = 340f, CellHeight = 130f, Pad = 60f;

    //every button template, then every action button, in rows of five with their names under them
    void BuildButtonsPage()
    {
        float y = -Pad;
        y = ButtonSection("Templates", buttonTemplates, y);
        y = ButtonSection("Actions", actionButtons, y - 30f);
        pageSize = new Vector2(Columns * CellWidth + Pad * 2f, -y + Pad);
    }

    float ButtonSection(string title, GameObject[] prefabs, float y)
    {
        Text h = Instantiate(sectionTemplate, pageRoot);
        h.gameObject.SetActive(true);
        h.text = title;
        Place(h.rectTransform, new Vector2(Pad, y), new Vector2(800f, 70f), new Vector2(0f, 1f));
        y -= 80f;
        if (prefabs == null)
            return y;

        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] == null)
                continue;
            Vector2 cell = new Vector2(Pad + (i % Columns) * CellWidth, y - (i / Columns) * CellHeight);

            GameObject b = Instantiate(prefabs[i], pageRoot);
            b.name = prefabs[i].name;
            RectTransform br = (RectTransform)b.transform;   //no Scale: the button's Animator sets it
            br.anchorMin = br.anchorMax = new Vector2(0f, 1f);
            br.anchoredPosition = cell + new Vector2(CellWidth / 2f, -45f) + Vector2.Scale(br.pivot - new Vector2(0.5f, 0.5f), br.sizeDelta);

            Text c = Instantiate(captionTemplate, pageRoot);
            c.gameObject.SetActive(true);
            c.text = Clean(prefabs[i].name);
            Place(c.rectTransform, cell + new Vector2(0f, -88f), new Vector2(CellWidth, 34f), new Vector2(0f, 1f));
        }
        return y - Mathf.CeilToInt(prefabs.Length / (float)Columns) * CellHeight;
    }

    //sizes a rect from the page's top left corner
    static void Place(RectTransform r, Vector2 position, Vector2 size, Vector2 pivot)
    {
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = pivot;
        r.sizeDelta = size;
        r.anchoredPosition = position;
    }

    //ZOOM
    public void SetZoom(float z)
    {
        if (pageRoot == null)
            return;
        zoom = Mathf.Clamp(z, MinZoom, MaxZoom);
        pageRoot.localScale = Vector3.one * zoom;
        viewer.content.sizeDelta = pageSize * zoom + Vector2.one * Margin * 2f;
        if (zoomText != null)
            zoomText.text = Mathf.RoundToInt(zoom * 100f) + "  PERCENT";
    }

    public void ZoomIn()
    {
        SetZoom(zoom * 1.25f);
    }

    public void ZoomOut()
    {
        SetZoom(zoom / 1.25f);
    }

    public void Fit()
    {
        SetZoom(fitZoom);
    }

    public void RealSize()
    {
        SetZoom(1f);
    }

    //WORLD
    //stands the player just in front of a world prefab and closes the browser
    public void GoTo(Transform target)
    {
        Bounds b = new Bounds(target.position, Vector3.one);
        bool first = true;
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer)
                continue;
            if (first)
                b = r.bounds;
            else
                b.Encapsulate(r.bounds);
            first = false;
        }
        MovePlayer(new Vector3(b.center.x, 1f, b.min.z - 3f));
        SetOpen(false);
    }

    public void BackToStart()
    {
        if (startPoint != null)
            MovePlayer(startPoint.position);
    }

    void MovePlayer(Vector3 position)
    {
        if (player == null)
            return;
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.position = position;
        }
        player.position = position;
    }

#if UNITY_EDITOR
    //right click the component > Find all prefabs: fills the three prefab lists from the project
    [ContextMenu("Find all prefabs")]
    void FindAllPrefabs()
    {
        var ui = new System.Collections.Generic.List<GameObject>();
        var templates = new System.Collections.Generic.List<GameObject>();
        var actions = new System.Collections.Generic.List<GameObject>();
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            GameObject go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null || go.GetComponent<RectTransform>() == null)
                continue;
            if (path.StartsWith("Assets/UI/Buttons/Actions/"))
                actions.Add(go);
            else if (path.StartsWith("Assets/UI/Buttons/"))
                templates.Add(go);
            else if (go.name != "AdminPanel")   //builds itself in every scene (P)
                ui.Add(go);
        }
        ui.Sort((a, b) => string.Compare(a.name, b.name));
        UnityEditor.Undo.RecordObject(this, "Find all prefabs");
        uiPrefabs = ui.ToArray();
        buttonTemplates = templates.ToArray();
        actionButtons = actions.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
