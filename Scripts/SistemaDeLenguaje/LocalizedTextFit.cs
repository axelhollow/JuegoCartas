using TMPro;
using UnityEngine;

// Keeps the original maximum font size, while allowing translations to fit the
// existing rectangle. This also covers texts driven by LocalizeStringEvent.
[DisallowMultipleComponent]
public sealed class LocalizedTextFit : MonoBehaviour
{
    private TMP_Text target;
    private float originalSize;
    private bool initialized;

    public static void Ensure(TMP_Text text)
    {
        if (text == null) return;
        LocalizedTextFit fit = text.GetComponent<LocalizedTextFit>();
        if (fit == null) fit = text.gameObject.AddComponent<LocalizedTextFit>();
        fit.Initialize();
        fit.Apply();
    }

    private void Awake() => Initialize();
    private void OnEnable() => Apply();

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        target = GetComponent<TMP_Text>();
        if (target != null)
        {
            originalSize = target.enableAutoSizing ? target.fontSizeMax : target.fontSize;
            // Several original button labels are stretched and have a rect
            // only a few units high. Fit against the actual button interior.
            var button = transform.parent != null
                ? transform.parent.GetComponent<UnityEngine.UI.Button>() : null;
            if (button != null)
            {
                RectTransform parentRect = button.GetComponent<RectTransform>();
                Vector3 scale = transform.localScale;
                originalSize = Mathf.Max(originalSize, parentRect.rect.height * 0.5f / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
                RectTransform rect = target.rectTransform;
                // Preserve the original scale: it compensates for the
                // non-uniform scale of the button's parent in these scenes.
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(parentRect.rect.width * 0.88f / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
                    parentRect.rect.height * 0.84f / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
                target.margin = Vector4.zero;
            }
        }
    }

    private void Apply()
    {
        if (target == null) return;
        target.enableAutoSizing = true;
        target.fontSizeMax = Mathf.Max(1f, originalSize);
        target.fontSizeMin = Mathf.Min(target.fontSizeMin, Mathf.Max(1f, originalSize * 0.25f));
        target.overflowMode = TextOverflowModes.Masking;
        // Short controls stay on one line; paragraphs retain their wrapping.
        if (target.GetComponentInParent<UnityEngine.UI.Button>() != null ||
            target.GetComponentInParent<UnityEngine.UI.Toggle>() != null ||
            target.GetComponentInParent<TMP_Dropdown>() != null)
            target.enableWordWrapping = false;
        target.ForceMeshUpdate();
    }
}
