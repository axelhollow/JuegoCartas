using UnityEngine;

public class LocalizedMaterial : MonoBehaviour
{
    public Renderer targetRenderer;

    [System.Serializable]
    public class MaterialByLanguage
    {
        public Language language;
        public Material material;
    }

    public MaterialByLanguage[] localizedMaterials;
    private bool subscribed;

    private void Start()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();
        if (LanguageManager.Instance != null)
        {
            LanguageManager.Instance.OnLanguageChanged += UpdateMaterial;
            subscribed = true;
        }
        UpdateMaterial();
    }

    private void OnDestroy()
    {
        if (subscribed && LanguageManager.Instance != null)
            LanguageManager.Instance.OnLanguageChanged -= UpdateMaterial;
    }

    private void UpdateMaterial()
    {
        if (targetRenderer == null || localizedMaterials == null)
            return;

        MaterialByLanguage selected = null;
        if (LanguageManager.Instance != null)
            selected = System.Array.Find(localizedMaterials, item => item != null && item.language == LanguageManager.Instance.CurrentLanguage && item.material != null);
        if (selected == null)
            selected = System.Array.Find(localizedMaterials, item => item != null && item.language == Language.Espanol && item.material != null);
        if (selected == null)
            selected = System.Array.Find(localizedMaterials, item => item != null && item.language == Language.Ingles && item.material != null);
        if (selected != null)
            targetRenderer.sharedMaterial = selected.material;
    }
}
