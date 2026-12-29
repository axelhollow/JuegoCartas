using UnityEngine;
using System.Collections.Generic;
using System.IO;
using TMPro;
using System.Globalization;
using UnityEngine.UI;
 
public class LoadSystem : MonoBehaviour
{


    public string saveFileName = "saveData.json";

    public GameObject panel_1_Tutorial;

    // Lista de prefabs disponibles. Aseg�rate de asignarlos desde el Inspector.
    public List<GameObject> prefabs;
    public TextMeshProUGUI monedas;
    public TextMeshProUGUI diaNumero;

    public TextMeshProUGUI textoEstacion;

    public Image ColorEstacion;
    public Slider barraDiaValor;

    public GameObject sobrePartidaNueva;

    public GameObject mercado;
    public GameObject packsemillas1;
    public GameObject packsemillas2;
public GameObject packsemillas3;
    public GameObject packsemillas4;

public GameObject hover_detector;
    private void Start()
    {
        Load();
    }
    public void Load()
    {
        var clock = DayCycleManager.Instance;
        string path = Path.Combine(Application.persistentDataPath, saveFileName);
        if (!File.Exists(path) && !File.Exists(path+".bak"))
        {
            ClearBoard();
            PackProgress.Instance.Restore(prefabs,0);
            monedas.text="10";
            clock.RestoreClock(1,0,1,1);
            GameManager.SetBoardSpeed(0);
            var starter=Instantiate(sobrePartidaNueva,new Vector3(2.27f,-.845f,0),Quaternion.identity);
            BoardEffects.Arrive(starter,starter.transform.position);
            panel_1_Tutorial.SetActive(true);
            return;
        }

        var catalog=new Dictionary<string,GameObject>();
        foreach(var prefab in prefabs) if(prefab) catalog[prefab.name]=prefab;
        SaveData data;
        try { data=SaveData.Read(path,catalog); }
        catch (System.Exception first)
        {
            Debug.LogWarning("CardFarm: " + first.Message);
            try
            {
                data=SaveData.Read(path+".bak",catalog);
                if (File.Exists(path)) File.Copy(path,path+".damaged",true);
                File.Copy(path+".bak",path,true);
            }
            catch (System.Exception e)
            {
                Debug.LogError("CardFarm: archivo no recuperable, se conserva la partida. " + e.Message);
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                return;
            }
        }
        ClearBoard();
        panel_1_Tutorial.SetActive(false);
        PackProgress.Instance.Restore(prefabs,data.lifetimeSales);
        monedas.text=data.coins.ToString();
        clock.RestoreClock(data.day,data.dayElapsed,data.season,data.seasonDay);
        data.Restore(catalog);
        foreach (var item in new[]{mercado,packsemillas1,packsemillas2,packsemillas3,packsemillas4,hover_detector})
            if (item) item.SetActive(true);
    }

    private void ClearBoard()
    {
        foreach (var tag in new[]{"Draggable","Sobre"})
            foreach (var obj in GameObject.FindGameObjectsWithTag(tag))
            {
                if (obj.transform.parent && obj.transform.parent.GetComponent<DragAndDropController>()) continue;
                obj.SetActive(false);
                Destroy(obj);
            }
    }
}
