using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class LocalizedCardTitleOverlay : MonoBehaviour
{
    private GameObject overlay;
    private TMP_Text title;
    private Material maskMaterial;
    private RectTransform ribbon;
    private TMP_Text rule;
    private TMP_Text price;
    private readonly CardFaceDepth faceDepth = new CardFaceDepth();
    private readonly List<TMP_SubMeshUI> fallbacks = new List<TMP_SubMeshUI>();
    private Shader textShader;
    private readonly Dictionary<Material, Material> depthMaterials = new Dictionary<Material, Material>();

    private void Awake()
    {
        if (!CardLocalizationKeys.ShouldLocalizeTitle(gameObject)) return;
        // Card mechanics count direct children. Keep every visual object outside
        // the card hierarchy so stacking, fusion and selling see the original tree.
        overlay = new GameObject("Localized Card Title [" + name + "]", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasGroup));
        overlay.layer = Physics.IgnoreRaycastLayer;
        SceneManager.MoveGameObjectToScene(overlay, gameObject.scene);
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = false;
        CanvasGroup group = overlay.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        group.ignoreParentGroups = true;
        // Deliberately no GraphicRaycaster, PhysicsRaycaster or Collider.
        overlay.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 100f);

        GameObject maskObject = new GameObject("Title Mask", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        maskObject.layer = Physics.IgnoreRaycastLayer;
        maskObject.transform.SetParent(overlay.transform, false);
        RectTransform maskRect = maskObject.GetComponent<RectTransform>();
        maskRect.anchorMin = maskRect.anchorMax = maskRect.pivot = new Vector2(0.5f, 0.5f);
        // The original title occupies the +Z end of the card's top face.
        // With this canvas rotation, negative UI Y points toward that end.
        maskRect.anchoredPosition = new Vector2(0f, -38.5f);
        maskRect.sizeDelta = new Vector2(90f, 16.5f);
        UnityEngine.UI.Image mask = maskObject.GetComponent<UnityEngine.UI.Image>();
        mask.color = new Color(0.97f, 0.86f, 0.68f, 1f);
        mask.raycastTarget = false;
        maskMaterial = new Material(Resources.Load<Shader>("Shaders/CardFarmCardTitleMask"));
        mask.material = maskMaterial;
        textShader = Resources.Load<Shader>("Shaders/CardFarmCardTitle");

        GameObject textObject = new GameObject("Title", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.layer = Physics.IgnoreRaycastLayer;
        textObject.transform.SetParent(maskObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.localScale = new Vector3(1f, -1f, 1f);
        textRect.offsetMin = new Vector2(2f, 0f);
        textRect.offsetMax = new Vector2(-2f, 0f);
        title = textObject.GetComponent<TextMeshProUGUI>();
        title.font = LanguageManager.Instance != null && LanguageManager.Instance.CurrentFont != null
            ? LanguageManager.Instance.CurrentFont : TMP_Settings.defaultFontAsset;
        title.text = string.Empty;
        title.color = new Color32(108, 50, 35, 255);
        title.alignment = TextAlignmentOptions.Midline;
        title.fontStyle = FontStyles.Bold;
        title.enableAutoSizing = true;
        title.fontSize = title.fontSizeMax = GetComponent<IllustratedCard>() != null ? 27f : 20f;
        title.fontSizeMin = 3f;
        title.enableWordWrapping = false;
        title.overflowMode = TextOverflowModes.Masking;
        title.raycastTarget = false;

        InspectableObject inspectable = GetComponent<InspectableObject>();
        string fallback = CardLocalizationKeys.GetDisplayName(inspectable);
        if (string.IsNullOrEmpty(fallback))
            fallback = gameObject.name.Replace("(Clone)", string.Empty).Trim();
        textObject.AddComponent<LocalizedTextLabel>().Configure("Card Data",
            CardLocalizationKeys.TitleKey(gameObject), fallback, title);
        if (GetComponent<IllustratedCard>() != null)
            UseIllustration(inspectable, mask);
        ApplyDepthMaterials();
    }

    private void UseIllustration(InspectableObject item, UnityEngine.UI.Image mask)
    {
        // Match the source artwork's 240 x 332 grid. Keep the existing depth-tested canvas.
        ribbon = mask.rectTransform;
        mask.enabled = false;
        ribbon.sizeDelta = new Vector2(218, 48);
        ribbon.anchoredPosition = new Vector2(-2, 16.5f);
        title.rectTransform.offsetMin = new Vector2(18, 5);
        title.rectTransform.offsetMax = new Vector2(-18, -5);

        price = MakeLabel("Price", 95, -122, 29, 33, 22, title.color);
        price.text = (TryGetComponent(out DragAndDropController drag) ? drag.valorCarta : item.valor).ToString();
        rule = MakeLabel("Rule", -2, 85, 158, 85, 22, new Color32(255, 243, 216, 255));
        rule.lineSpacing = -7;
        rule.gameObject.AddComponent<LocalizedTextLabel>().Configure("Card Data",
            CardLocalizationKeys.DescriptionKey(gameObject) + ":Rule", item.description, rule);
    }

    private TMP_Text MakeLabel(string label, float x, float y, float width, float height, float size, Color tint)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.layer = Physics.IgnoreRaycastLayer;
        var text = obj.GetComponent<TextMeshProUGUI>();
        var rect = text.rectTransform;
        rect.SetParent(overlay.transform, false);
        rect.localScale = new Vector3(1, -1, 1);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        text.font = title.font;
        text.color = tint;
        text.alignment = TextAlignmentOptions.Midline;
        text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = true;
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = 6;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Masking;
        text.raycastTarget = false;
        return text;
    }

    public void SetRevealing(bool hidden)
    {
        if (overlay) overlay.SetActive(!hidden && isActiveAndEnabled);
    }

    private void OnEnable()
    {
        if (overlay == null) return;
        faceDepth.Register(transform);
        overlay.SetActive(true);
        FollowCard();
    }
    private void OnDisable()
    {
        faceDepth.Unregister();
        if (overlay != null) overlay.SetActive(false);
    }
    private void LateUpdate()
    {
        FollowCard();
        ApplyDepthMaterials();
    }

    private void OnDestroy()
    {
        faceDepth.Dispose();
        if (overlay != null) Destroy(overlay);
        if (maskMaterial != null) Destroy(maskMaterial);
        foreach (Material material in depthMaterials.Values) if (material != null) Destroy(material);
    }

    private Material WithDepthTest(Material source)
    {
        if (source == null || source.shader == textShader) return source;
        if (!depthMaterials.TryGetValue(source, out Material material))
        {
            material = new Material(source) { shader = textShader, name = source.name + " (Card Depth)" };
            material.SetFloat("_OutlineWidth", 0f);
            if (ribbon != null) material.SetFloat("_FaceDilate", 0.095f);
            depthMaterials.Add(source, material);
        }
        return material;
    }

    private void ApplyDepthMaterials()
    {
        if (title == null || textShader == null) return;
        UpdateTextDepth(title);
        if (rule != null)
        {
            UpdateTextDepth(rule);
            UpdateTextDepth(price);
        }
    }

    private void UpdateTextDepth(TMP_Text label)
    {
        Material current = label.fontSharedMaterial;
        Material depth = WithDepthTest(current);
        if (depth != current) label.fontSharedMaterial = depth;
        // Fallback glyphs and extra font atlases have their own materials.
        if (label.transform.childCount == 0) return;
        label.GetComponentsInChildren(true, fallbacks);
        foreach (TMP_SubMeshUI subMesh in fallbacks)
        {
            current = subMesh.sharedMaterial;
            depth = WithDepthTest(current);
            if (depth != current) subMesh.sharedMaterial = depth;
        }
    }

    private void FollowCard()
    {
        if (overlay == null) return;
        Transform visual = overlay.transform;
        // Keep all labels just above their own artwork and below the next face.
        Vector3 face = transform.TransformPoint(0f, 0.5f, 0f);
        float lift = faceDepth.Offset;
        visual.SetPositionAndRotation(face + Vector3.up * (lift + 0.00025f),
            transform.rotation * Quaternion.Euler(-90f, 0f, 0f));
        Vector3 scale = transform.lossyScale;
        if (ribbon == null)
        {
            visual.localScale = new Vector3(scale.x, scale.z, scale.y) * 0.01f;
            return;
        }
        visual.localScale = new Vector3(scale.x / 240f, scale.z / 332f, scale.y / 332f);
    }
}

// The board uses identical unit cubes. Separate coincident faces in the render mesh
// alone so their depth-tested text cannot bleed onto a neighbour. This also handles
// the older Standard materials, without changing collision, saves or stack order.
internal sealed class CardFaceDepth
{
    private static readonly List<CardFaceDepth> active = new List<CardFaceDepth>();
    private static bool dirty;
    private static int frame = -1;
    private Transform owner;
    private MeshFilter filter;
    private Mesh original, visual;
    private Vector3[] vertices;
    private Vector3 position;
    private int height;
    private float offset;
    private bool registered;

    internal void Register(Transform card)
    {
        if (registered || !card.TryGetComponent(out filter)) return;
        owner = card;
        if (visual == null)
        {
            original = filter.sharedMesh;
            if (original == null || !original.isReadable) return;
            visual = Object.Instantiate(original);
            visual.hideFlags = HideFlags.DontSave;
            vertices = visual.vertices;
        }
        filter.sharedMesh = visual;
        registered = true;
        active.Add(this);
        dirty = true;
    }

    internal void Unregister()
    {
        if (!registered) return;
        if (filter != null && filter.sharedMesh == visual) filter.sharedMesh = original;
        active.Remove(this);
        registered = false;
        dirty = true;
    }

    internal void Dispose()
    {
        Unregister();
        if (visual != null) Object.Destroy(visual);
    }

    internal float Offset
    {
        get
        {
            if (!registered) return 0f;
            if (frame != Time.frameCount || dirty)
            {
                frame = Time.frameCount;
                foreach (var face in active)
                {
                    Vector3 next = face.owner.position;
                    if (next != face.position) dirty = true;
                    face.position = next;
                    // Reparenting introduces tiny differences at table height.
                    face.height = Mathf.RoundToInt(next.y * 1000f);
                }
                if (dirty) UpdateOrder();
            }
            return offset;
        }
    }

    private static int Compare(CardFaceDepth a, CardFaceDepth b)
    {
        int result = a.height.CompareTo(b.height);
        if (result != 0) return result;
        // The camera looks straight down. Lower on screen wins equal-height ties.
        result = b.position.z.CompareTo(a.position.z);
        if (result != 0) return result;
        result = a.position.x.CompareTo(b.position.x);
        return result != 0 ? result : a.owner.GetInstanceID().CompareTo(b.owner.GetInstanceID());
    }

    private static void UpdateOrder()
    {
        dirty = false;
        active.Sort(Compare);
        float previous = float.NegativeInfinity;
        foreach (var face in active)
        {
            // Reserve room for the label between faces. Physical stack gaps already
            // exceed this minimum, so no additional lift is needed in a normal stack.
            float y = Mathf.Max(face.position.y, previous + 0.001f);
            face.SetOffset(y - face.position.y);
            previous = y;
        }
    }

    private void SetOffset(float value)
    {
        if (Mathf.Abs(offset - value) < 0.00001f) return;
        Vector3 delta = owner.InverseTransformVector(Vector3.up * (value - offset));
        for (int i = 0; i < vertices.Length; i++) vertices[i] += delta;
        visual.vertices = vertices;
        visual.RecalculateBounds();
        offset = value;
    }
}