using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class BotonContinuar : MonoBehaviour
{
    void OnEnable()
    {
        string path = Path.Combine(Application.persistentDataPath, "saveData.json");
        GetComponent<Button>().interactable = File.Exists(path) || File.Exists(path + ".bak");
    }
}
