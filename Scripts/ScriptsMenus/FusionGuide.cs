using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FusionGuide : MonoBehaviour
{
    static FusionGuide current;
    static int closedFrame = -1;
    public static bool ConsumesKeys => IsOpen || Time.frameCount == closedFrame;
    public static bool IsOpen => current && current.open;
    public static bool BlocksPointer => IsOpen || (current && current.launcher &&
        current.launcher.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(current.launcher, Input.mousePosition));

    static readonly string[] Groups = { "Crops", "Animals", "Cooking", "Workshop", "Fishing" };
    static readonly string[] Labels = { "Cultivos", "Animales", "Cocina", "Taller", "Pesca" };
    static readonly string[] Icons = { "Heno", "Gallina", "Cocina", "Engranaje", "Carpa" };
    readonly RawImage[] tabs = new RawImage[5];
    readonly List<FusionRecipes.Recipe> discovered = new();
    readonly Dictionary<string, Texture2D> textures = new();
    RectTransform launcher, shade, pageRoot, paper;
    DayCycleManager day;
    TMP_Text bookLabel;
    int group, page;
    bool open, previousPause;
    float previousSpeed;

    public static void Install(DayCycleManager owner)
    {
        if (current) return;
        var root = new GameObject("FusionGuide", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(owner.transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        current = root.AddComponent<FusionGuide>();
        current.day = owner;
        current.BindLauncher();
    }

    static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        t.SetParent(parent, false);
        t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 1);
        t.anchoredPosition = new Vector2(x, -y);
        t.sizeDelta = new Vector2(w, h);
        return t;
    }

    Texture2D Art(string id)
    {
        if (!textures.TryGetValue(id, out var texture))
            textures[id] = texture = Resources.Load<Texture2D>("Fusiones/" + id);
        return texture;
    }

    RawImage Picture(Transform parent, string id, float x, float y, float w, float h)
    {
        var image = Box(parent, id, x, y, w, h).gameObject.AddComponent<RawImage>();
        image.texture = Art(id);
        image.raycastTarget = false;
        return image;
    }

    static Color Tint(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        return color;
    }

    TextMeshProUGUI Label(Transform parent, string value, float x, float y, float w, float h,
        int size, string key = null, bool left = false, string color = "7D3926", bool wrap = false)
    {
        var t = Box(parent, key ?? value, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        t.raycastTarget = false;
        t.font = LanguageManager.Instance && LanguageManager.Instance.CurrentFont
            ? LanguageManager.Instance.CurrentFont : bookLabel ? bookLabel.font : TMP_Settings.defaultFontAsset;
        t.fontStyle = FontStyles.Bold;
        t.fontSize = t.fontSizeMax = size;
        t.fontSizeMin = 11;
        t.enableAutoSizing = true;
        t.enableWordWrapping = wrap;
        t.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
        t.color = Tint(color);
        t.text = value;
        if (key != null)
        {
            bool card = key.StartsWith("CardTitle:");
            t.gameObject.AddComponent<LocalizedTextLabel>().Configure(card ? "Card Data" : "UI String Table",
                card ? key : "Fusion." + key, value, t);
        }
        return t;
    }

    // Labels and illustrations are siblings of the hit area, so legacy button
    // auto-fit never stretches localized text over the icon.
    static void Pressable(RawImage image, UnityEngine.Events.UnityAction click)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color(1, .94f, .78f);
        colors.pressedColor = new Color(.86f, .77f, .63f);
        colors.fadeDuration = .07f;
        button.colors = colors;
        button.onClick.AddListener(click);
    }

    void BindLauncher()
    {
        if (day.recipeButton)
        {
            launcher = (RectTransform)day.recipeButton.transform;
            bookLabel = launcher.GetComponentInChildren<TMP_Text>(true);
            day.recipeButton.onClick.AddListener(Open);
            return;
        }

        // Fallback for boards created without a serialized HUD button.
        launcher = Box(transform, "OpenGuide", 0, 15, 210, 66);
        launcher.anchorMin = launcher.anchorMax = new Vector2(.29f, 1);
        launcher.pivot = new Vector2(.5f, 1);
        Pressable(Picture(launcher, "_book", 0, 0, 210, 66), Open);
        Label(launcher, "Recetas", 60, 6, 134, 46, 24, "Recipes");
    }

    void CreateWindow()
    {
        shade = Box(transform, "Dim", 0, 0, 0, 0);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.gameObject.AddComponent<Image>().color = Tint("1C2030A1");
        paper = Box(shade, "Guide", 0, 0, 1600, 900);
        paper.anchorMin = paper.anchorMax = paper.pivot = Vector2.one * .5f;
        Picture(paper, "_frame", 196, 110, 1224, 702);
        Label(paper, "Fusiones", 679, 137, 242, 64, 40, "Title", color: "FFF0C8");
        Label(paper, "Categorías", 234, 215, 260, 68, 29, "Categories", color: "724035");
        Pressable(Picture(paper, "_close", 1350, 117, 68, 72), Close);
        for (int i = 0; i < Groups.Length; i++)
        {
            int index = i, y = 332 + 89 * i;
            tabs[i] = Picture(paper, "_tab", 235, y - 42, 258, 86);
            tabs[i].name = Groups[i];
            Pressable(tabs[i], () => Select(index));
            Picture(paper, Icons[i], 244, y - 36, 72, 72);
            Label(paper, Labels[i], 322, y - 30, 134, 56, 25, Groups[i], true);
        }
    }

    bool Available => !FarmTutorial.IsOpen && !EscManager.IsOpen && day && day.canvasUI && day.canvasUI.gameObject.activeInHierarchy &&
        (!day.panelResumenDia || !day.panelResumenDia.activeInHierarchy) &&
        (!day.canvasDerrota || !day.canvasDerrota.gameObject.activeInHierarchy);

    void Update()
    {
        if (!open)
        {
            bool visible = Available;
            if (launcher.gameObject.activeSelf != visible) launcher.gameObject.SetActive(visible);
            if (visible && Input.GetKeyDown(KeyCode.F) && !Input.GetMouseButton(0)) Open();
            return;
        }
        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow)) Select((group + Groups.Length - 1) % Groups.Length);
        if (Input.GetKeyDown(KeyCode.DownArrow)) Select((group + 1) % Groups.Length);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.mouseScrollDelta.y > 0) Turn(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.mouseScrollDelta.y < 0) Turn(1);
    }

    void Open()
    {
        if (open || !Available) return;
        if (!shade) CreateWindow();
        previousSpeed = Time.timeScale;
        previousPause = GameManager.EstaPausado;
        open = true;
        Time.timeScale = 0f;
        GameManager.PausarJuego(true);
        launcher.gameObject.SetActive(false);
        shade.gameObject.SetActive(true);
        Select(group);
    }

    public static void Close()
    {
        if (!IsOpen) return;
        closedFrame = Time.frameCount;
        current.open = false;
        Time.timeScale = current.previousSpeed;
        GameManager.PausarJuego(current.previousPause);
        if (current.shade) current.shade.gameObject.SetActive(false);
        if (current.launcher) current.launcher.gameObject.SetActive(current.Available);
    }

    void OnDisable()
    {
        if (current == this) Close();
    }

    void OnDestroy()
    {
        if (day && day.recipeButton) day.recipeButton.onClick.RemoveListener(Open);
        if (current == this) current = null;
    }

    void Select(int index)
    {
        group = index;
        page = 0;
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].texture = Art(i == group ? "_active" : "_tab");
        discovered.Clear();
        total = 0;
        foreach (var recipe in FusionRecipes.All)
        {
            if (recipe.category != group) continue;
            total++;
            if (recipe.Known) discovered.Add(recipe);
        }
        Draw();
    }

    const int Capacity = 5;
    int total;
    int Hidden => total - discovered.Count;
    int Pages => (discovered.Count + (Hidden > 0 ? 1 : 0) + Capacity - 1) / Capacity;

    void Turn(int step)
    {
        if (page + step < 0 || page + step >= Pages) return;
        page += step;
        Draw();
    }

    void Draw()
    {
        if (pageRoot)
        {
            pageRoot.gameObject.SetActive(false);
            Destroy(pageRoot.gameObject);
        }
        pageRoot = Box(paper, "Recipes", 0, 0, 1600, 900);
        bool fish = group == 4;
        Label(pageRoot, fish ? "Pesca · Posibles capturas" : Labels[group], 542, 220,
            Pages > 1 ? 330 : 511, 61, 33, fish ? "Catches" : Groups[group], true);
        if (Pages > 1)
        {
            if (page > 0) PageButton(882, -1);
            Label(pageRoot, (page + 1) + " / " + Pages, 937, 231, 60, 39, 20);
            if (page + 1 < Pages) PageButton(1000, 1);
        }
        if (discovered.Count > 0)
        {
            var bar = Box(pageRoot, "Progress", 1072, 245, 152f * discovered.Count / total, 11);
            var fill = bar.gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            fill.color = Tint("70B061");
        }
        Label(pageRoot, discovered.Count + " / " + total, 1244, 231, 98, 39, 22, color: "386043");
        for (int row = 0; row < Capacity; row++)
        {
            int i = page * Capacity + row;
            int y = 337 + row * 88;
            if (i >= discovered.Count)
            {
                if (Hidden > 0)
                {
                    if (row == 0) y = 513;
                    Picture(pageRoot, "_lock", 529, y - 40, 830, 80);
                    string key = fish ? (Hidden == 1 ? "OneFish" : "HiddenFish") :
                        (Hidden == 1 ? "Locked" : "LockedMany");
                    Label(pageRoot, Hidden == 1 ? "Receta sin descubrir" : "Recetas sin descubrir",
                        628, y - 30, 610, 60, 25, key, true, "896349");
                    if (Hidden > 1) Label(pageRoot, Hidden.ToString(), 1252, y - 30, 82, 60, 25, color: "896349");
                }
                break;
            }
            var recipe = discovered[i];
            Picture(pageRoot, "_recipe", 529, y - 44, 830, 88);
            Card(recipe.station, 579, y, 628, 124, 1);
            Card(recipe.input, 846, y, 893, 130, recipe.inputs);
            Card(recipe.result, 1128, y, 1182, 170, recipe.outputs);
        }
    }

    void Card(string id, int x, int y, int textX, int w, int quantity)
    {
        Picture(pageRoot, id, x - 40, y - 40, 80, 80);
        Label(pageRoot, id, textX, y - 34, w, 68, 24, "CardTitle:" + id, true, wrap: true);
        if (quantity > 1)
        {
            Picture(pageRoot, "_badge", x + 7, y + 10, 39, 29);
            Label(pageRoot, "×" + quantity, x + 7, y + 10, 39, 29, 18);
        }
    }

    void PageButton(int x, int step)
    {
        var hit = Picture(pageRoot, "_page", x, 227, 52, 48);
        if (step < 0) hit.uvRect = new Rect(1, 0, -1, 1);
        Pressable(hit, () => Turn(step));
    }
}
