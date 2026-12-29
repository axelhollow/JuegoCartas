using UnityEngine;

public class InspectableObject : MonoBehaviour
{
    public string objectName;
    public string objectNameENG;
    public string description;
    public string descriptionENG;
    public int valor;

    private void Awake()
    {
        if (CardLocalizationKeys.ShouldLocalizeTitle(gameObject) && GetComponent<LocalizedCardTitleOverlay>() == null)
            gameObject.AddComponent<LocalizedCardTitleOverlay>();
    }
}
