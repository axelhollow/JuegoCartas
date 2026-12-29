using TMPro;
using UnityEngine;

public class ObjectInfoPanel : MonoBehaviour
{
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI levelText;
    private RectTransform coinIcon;

    private void Awake() => ConfigureLayout();

    private void ConfigureLayout()
    {
        if (coinIcon == null)
            foreach (UnityEngine.UI.Image image in GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (image.transform.parent == transform) { coinIcon = image.rectTransform; break; }

        if (nameText != null)
        {
            RectTransform rect = nameText.rectTransform;
            rect.localScale = Vector3.one;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -16f);
            rect.sizeDelta = new Vector2(-36f, 40f);
            nameText.margin = Vector4.zero;
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.enableWordWrapping = false;
        }
        if (descriptionText != null)
        {
            RectTransform rect = descriptionText.rectTransform;
            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(18f, 88f);
            rect.offsetMax = new Vector2(-18f, -66f);
            descriptionText.margin = Vector4.zero;
            descriptionText.alignment = TextAlignmentOptions.TopLeft;
            descriptionText.enableWordWrapping = true;
        }
        if (coinIcon != null)
        {
            coinIcon.localScale = Vector3.one;
            coinIcon.anchorMin = coinIcon.anchorMax = new Vector2(0.5f, 0f);
            coinIcon.pivot = new Vector2(0.5f, 0.5f);
            coinIcon.anchoredPosition = new Vector2(-28f, 44f);
            coinIcon.sizeDelta = new Vector2(36f, 36f);
        }
        if (levelText != null)
        {
            RectTransform rect = levelText.rectTransform;
            rect.localScale = Vector3.one;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(27f, 44f);
            rect.sizeDelta = new Vector2(64f, 40f);
            levelText.alignment = TextAlignmentOptions.MidlineLeft;
            levelText.margin = Vector4.zero;
        }
    }

    public void ShowInfo(InspectableObject obj)
    {
        if (obj == null)
            return;

        ConfigureLayout();

        string fallbackName = CardLocalizationKeys.GetDisplayName(obj);
        if (CardLocalizationKeys.ShouldLocalizeInfoTitle(obj.gameObject))
            Bind(nameText, CardLocalizationKeys.TitleKey(obj.gameObject), fallbackName);
        else if (nameText != null)
        {
            LocalizedTextLabel label = nameText.GetComponent<LocalizedTextLabel>();
            if (label != null) label.ClearBinding();
            nameText.text = fallbackName;
            LocalizedTextFit.Ensure(nameText);
        }
        Bind(descriptionText, CardLocalizationKeys.DescriptionKey(obj.gameObject), obj.description);

        if (levelText != null)
            levelText.text = obj.valor.ToString();
        gameObject.SetActive(true);
    }

    private static void Bind(TMP_Text text, string key, string fallback)
    {
        if (text == null)
            return;
        LocalizedTextLabel localizer = text.GetComponent<LocalizedTextLabel>();
        if (localizer == null)
            localizer = text.gameObject.AddComponent<LocalizedTextLabel>();
        localizer.Configure("Card Data", key, fallback, text);
    }

    public void HideInfo() => gameObject.SetActive(false);
}
