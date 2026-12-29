using UnityEngine;
using System.IO;
using UnityEngine.UI;
public class NuevaPartida : MonoBehaviour
{
    public Button boton_continuar;
    public string saveFileName = "saveData.json";

    public void Init()
    {
        string path = Path.Combine(Application.persistentDataPath, saveFileName);
        File.Delete(path + ".bak");
        File.Delete(path);
        if (boton_continuar) boton_continuar.interactable = false;

        PlayerPrefs.SetInt("PrimerArranque", 1);
        PlayerPrefs.Save();
    }
}
