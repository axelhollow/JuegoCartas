using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSystem : MonoBehaviour
{
    public string saveFileName = "saveData.json";
    public TextMeshProUGUI monedas;
    public TextMeshProUGUI diaNumero;
    public Slider barraDiaValor;
    public TextMeshProUGUI textoEstacion;

    public GameObject cicloDiaOBJ;

    public Image ColorEstacion;
    public bool TrySave()
    {
        try
        {
            DragAndDropController.CancelCurrent();
            var data = SaveData.Capture(cicloDiaOBJ.GetComponent<DayCycleManager>(), int.Parse(monedas.text));
            data.Write(Path.Combine(Application.persistentDataPath, saveFileName));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("CardFarm: no se pudo guardar la partida. " + e.Message);
            return false;
        }
    }

    public void Save() => TrySave();

    public void SaveAndExit()
    {
        if (TrySave()) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        else AudioManager.TryPlaySFX("Error");
    }
}
