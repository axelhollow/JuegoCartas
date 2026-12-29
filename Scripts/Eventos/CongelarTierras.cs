using UnityEngine;

public class CongelarTierras : MonoBehaviour
{
    private bool winterState;
    private bool initialized;

    private void Update()
    {
        if (!DayCycleManager.SeasonsEnabled) return;
        bool isWinter = DayCycleManager.CurrentSeasonIndex == 4;
        if (initialized && winterState == isWinter)
            return;

        winterState = isWinter;
        initialized = true;
        foreach (GameObject obj in FindObjectsOfType<GameObject>())
        {
            if (!obj.name.Contains("FarmLand"))
                continue;
            Transform winterIndicator = obj.transform.Find("Canvas/Invierno");
            if (winterIndicator != null)
                winterIndicator.gameObject.SetActive(isWinter);
        }
    }
}
