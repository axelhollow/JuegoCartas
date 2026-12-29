using TMPro;
using UnityEngine;
using UnityEngine.Localization;

[DisallowMultipleComponent]
public class LocalizedTextLabel : MonoBehaviour
{
    [SerializeField] private string tableName = "UI String Table";
    [SerializeField] private string entryKey;
    [SerializeField] private string fallbackText;
    [SerializeField] private TMP_Text target;
    private LocalizedString localizedString;

    private void Awake()
    {
        if (target == null)
            target = GetComponent<TMP_Text>();
    }

    private void OnEnable() => Bind();

    private void OnDisable()
    {
        if (localizedString != null)
        {
            localizedString.StringChanged -= HandleLocalizedString;
            localizedString = null;
        }
    }

    public void Configure(string table, string key, string fallback, TMP_Text textTarget = null)
    {
        tableName = table;
        entryKey = key;
        fallbackText = fallback;
        if (textTarget != null)
            target = textTarget;
        if (isActiveAndEnabled)
            Bind();
    }

    public void ClearBinding()
    {
        OnDisable();
        entryKey = string.Empty;
    }

    private void Bind()
    {
        if (string.IsNullOrWhiteSpace(entryKey))
            return;
        if (target == null)
            target = GetComponent<TMP_Text>();
        if (target == null)
            return;

        LocalizedTextFit.Ensure(target);

        if (!string.IsNullOrEmpty(fallbackText))
            target.text = fallbackText;
        if (localizedString != null)
            localizedString.StringChanged -= HandleLocalizedString;
        localizedString = new LocalizedString(tableName, entryKey);
        localizedString.StringChanged += HandleLocalizedString;
        localizedString.RefreshString();
    }

    private void HandleLocalizedString(string value)
    {
        if (target != null && !string.IsNullOrEmpty(value))
            target.text = value;
    }
}
