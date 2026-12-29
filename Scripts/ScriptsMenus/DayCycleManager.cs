using System;
using System.Linq;
using TMPro;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static CartasJson;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;
using System.Collections.Generic;

public class DayCycleManager : MonoBehaviour
{
    [Header("Duración del día en segundos")]
    public float dayDuration;

    [Header("Referencias UI")]
    public Slider dayProgressSlider;
    public TextMeshProUGUI dayCounterText;

  

    public TextMeshProUGUI textResultado;
    public TextMeshProUGUI textoObjetivoActual; // Contador en tiempo real
    public TextMeshProUGUI monedasActuales;
    public bool objetivoActivado=false;


    [Header("Canvas UI")]
    public Canvas canvasUI;
    public Button recipeButton;
        [Header("Canvas Victoria")]
    public GameObject panelResumenDia;

            [Header("Canvas Derrota")]
    public Canvas canvasDerrota;
[Header("Dia")]
    public float timer = 0f;
    public int currentDay;

    [Header("Estacion")]
    public int estacionActual=1;
    public int diaEstacion=1;
    public GameObject textoEstacion;
    public List<GameObject> listacartasPrimavera;

    public List<GameObject> listacartasVerano;
    public List<GameObject> listacartasOtonyo;
   public List<GameObject> listacartasInvierno;

    public GameObject EstacionFill;

    public event Action OnDayEnded;

    [Serializable]
    private class DailyBalance
    {
        public TextMeshProUGUI before, target, total, tomorrow;

        public void Display(int coins, int cost, int difference, int nextTarget)
        {
            bool paid = difference >= 0;
            before.text = coins.ToString();
            target.text = paid ? "- " + cost : cost.ToString();
            // The loss screen shows the shortfall. No payment is taken on defeat.
            total.text = Math.Abs(difference).ToString();
            tomorrow.text = nextTarget.ToString();
        }
    }

    [SerializeField] private DailyBalance victoryBalance;
    [SerializeField] private DailyBalance defeatBalance;

    [Header("Objetivo del dia")]
    private int objetivo;

    [Header("Partículas")]
    public GameObject particulaDestruccionPrefab;

    [Header("Configuración")]
    public int maxDays;
    public AnimationCurve curvaObjetivo;

    [Header("CartaOjetivo")]
    public Image imagenUI;           // Asigna en el Inspector
    private Sprite nuevoSprite;       // Asigna en el Inspector
    public CardEnum objetivoCarta;
    public CartaObjetivo[] listaCartasObjetivo;

    [Header("Botones")]
    public GameObject BottonPause;
    public GameObject BottonPlay;
    public GameObject BotonX2;


    float tiempodediausado;
    private int lastLocalizedSeason = -1;
    public static DayCycleManager Instance { get; private set; }
    // Retain legacy season data without advancing it or applying a seasonal modifier.
    public static bool SeasonsEnabled => false;
    public static int CurrentSeasonIndex => SeasonsEnabled && Instance ? Instance.estacionActual : 0;
    public float ElapsedToday => tiempodediausado + timer;
    private bool clockRestored;
    public void RestoreClock(int day, float elapsed, int season, int seasonDay)
    {
        clockRestored = true;
        currentDay = Mathf.Max(1, day);
        timer = 0f;
        tiempodediausado = Mathf.Clamp(elapsed, 0, dayDuration);
        estacionActual = Mathf.Clamp(season,1,4);
        diaEstacion = Mathf.Clamp(seasonDay,1,3);
        if (dayProgressSlider) {
            dayProgressSlider.maxValue = dayDuration;
            dayProgressSlider.value = tiempodediausado;
        }
        UpdateDayUI();
        CalcularObjetivoDelDia();
        RefreshSeasonLocalization();
    }

    private void Awake()
    {
        Instance = this;
        GameManager.SetBoardSpeed(1f);
        AudioManager.EnsureForBoard();
        FusionGuide.Install(this);
        BoardEffects.Install(this);
        PackProgress.Install(this);
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        GameManager.SetBoardSpeed(1f);
    }

    private void LateUpdate()
    {
        // Mouse picking runs before Update, and a frame can have no physics step.
        Physics.SyncTransforms();
    }

    public void ReseteDeMisionesYEstaciones()
    {
                imagenUI.gameObject.SetActive(false);
                currentDay=1;
                UpdateDayUI();
                CalcularObjetivoDelDia();
                timer=0;
                tiempodediausado=0;

    }

    void Start()
    {

        if (!clockRestored)
        {
            int.TryParse(PlayerPrefs.GetString("NumDia","1").Replace("Día","").Trim(),out int savedDay);
            RestoreClock(savedDay,PlayerPrefs.GetFloat("DiaBarra",0f),estacionActual,diaEstacion);
        }
        imagenUI.gameObject.SetActive(false);
        UpdateDayUI();
        RefreshSeasonLocalization();


        //le damos un valor al mx del slider
        if (dayProgressSlider != null)
            dayProgressSlider.maxValue = dayDuration;

        //desactivamos el panel del final del dia
        if (panelResumenDia != null)
            panelResumenDia.SetActive(false);

        if(canvasDerrota!=null)
        {
            canvasDerrota.gameObject.SetActive(false);
        }
        //calcular el objevtivo del día 1
        CalcularObjetivoDelDia();
    }

    void Update()
    {
        if (lastLocalizedSeason != estacionActual)
            RefreshSeasonLocalization();

        if (GameManager.EstaPausado != true)
        {
            timer += Time.deltaTime;

            if (timer >= dayDuration || timer + tiempodediausado >= dayDuration)
            {
                tiempodediausado = 0f;
                timer = 0f;
                int completedGoal = objetivo;
                currentDay++;
                UpdateDayUI();
                if (SeasonsEnabled) DiaEstacionUpdate();
                OnDayEnded?.Invoke();
                objetivoActivado = false;
                CalcularObjetivoDelDia();
                ShowEndOfDaySummary(completedGoal, objetivo);
            }

            if (dayProgressSlider != null)
                dayProgressSlider.value = tiempodediausado+timer;

        }
    }
    //Incrementar Dia
    void UpdateDayUI()
    {
        if (dayCounterText != null)
            dayCounterText.text = ""+currentDay;
    }

    void DiaEstacionUpdate()
    {
        diaEstacion++;
        if (diaEstacion > 3)
        {
            diaEstacion = 1;
            EstacionUpdate();
        }
        if (estacionActual == 1)
        {
           // SpawnDeEstcion(listacartasPrimavera);
        }
        if (estacionActual == 2)
        {
            //SpawnDeEstcion(listacartasPrimavera);
        }
       
    }

    #region estaciones
    

    void EstacionUpdate()
    {
        estacionActual++;
        if (estacionActual > 4)
            estacionActual = 1;
        RefreshSeasonLocalization();
    }

    public void RefreshSeasonLocalization()
    {
        if (!SeasonsEnabled)
        {
            lastLocalizedSeason = estacionActual;
            if (textoEstacion && textoEstacion.transform.parent)
                textoEstacion.transform.parent.gameObject.SetActive(false);
            return;
        }
        if (textoEstacion == null)
            return;

        int season = Mathf.Clamp(estacionActual, 1, 4);
        string[] keys = { "SeasonSpring", "SeasonSummer", "SeasonAutumn", "SeasonWinter" };
        string[] fallbacks = { "Primavera", "Verano", "Otoño", "Invierno" };
        TextMeshProUGUI seasonText = textoEstacion.GetComponent<TextMeshProUGUI>();
        if (seasonText != null)
        {
            LocalizedTextLabel localizer = seasonText.GetComponent<LocalizedTextLabel>();
            if (localizer == null)
                localizer = seasonText.gameObject.AddComponent<LocalizedTextLabel>();
            localizer.Configure("UI String Table", keys[season - 1], fallbacks[season - 1], seasonText);
        }

        if (EstacionFill != null)
        {
            Image image = EstacionFill.GetComponent<Image>();
            if (image != null)
            {
                string[] colors = { "#8EE68E", "#ffd445ff", "#ff932fff", "#4BB2D9" };
                if (ColorUtility.TryParseHtmlString(colors[season - 1], out Color color))
                    image.color = color;
            }
        }
        lastLocalizedSeason = season;
    }

    void SpawnDeEstcion(List<GameObject> listacartas)
    {
        int numero = UnityEngine.Random.Range(1, 3);
        print("Sale: " + numero);
        if (numero == 2)
        {
            print("Generando recurso");
            int longilist = listacartas.Count;
            int cartaElegida = UnityEngine.Random.Range(0, longilist);
            GameObject recursoEstcion = listacartas[cartaElegida];


            Vector3 posicion1 = new Vector3(-7.65f, -0.8450004f, -3.5F);
            Vector3 posicion2 = new Vector3(-6.99047f, -0.8150005f, 3.35f);
            Vector3 posicion3 = new Vector3(7.65f, -0.8150005f, 3.35f);
            Vector3 posicion4 = new Vector3(7.65f, -0.8150005f, -3.35f);
            Vector3 posicion5 = new Vector3(0.13f, -0.845f, 0.42f);

            Vector3[] posiciones = new Vector3[5];
            posiciones[0] = posicion1;
            posiciones[1] = posicion2;
            posiciones[2] = posicion3;
            posiciones[3] = posicion4;
            posiciones[4] = posicion5;
            int intPosicion = UnityEngine.Random.Range(1, 5);

            Instantiate(recursoEstcion, posiciones[intPosicion], recursoEstcion.transform.rotation);
        }
    }
 
    #endregion

    public void CalcularObjetivoDelDia()
    {

        float t = (float)(currentDay - 1) / (maxDays - 1); // Normaliza entre 0 y 1
        float valor = curvaObjetivo.Evaluate(t); ; // Evaluar la curva
        objetivo = Mathf.RoundToInt(valor);
        textoObjetivoActual.text = objetivo.ToString();
       // Debug.Log($"Día {currentDay} → Impuesto: {objetivo}");
        #region Objetivos_diarios
        /*
        if (currentDay == 2)
        {
            objetivoCarta = CardEnum.Heno;
            if (LanguageManager.Instance.idiomaActual == "es")
            {
                nuevoSprite = Resources.Load<Sprite>($"Sprites/UI/CartasObjetivo/{objetivoCarta.ToString()}");
                print("Objetivo: "+objetivoCarta.ToString());
                objetivoActivado=true;
            }
            imagenUI.sprite = nuevoSprite;
            imagenUI.gameObject.SetActive(true);
        }
        if (currentDay == 4)
        {
            objetivoCarta = CardEnum.Vaca;
            if (LanguageManager.Instance.idiomaActual == "es")
            {
                nuevoSprite = Resources.Load<Sprite>($"Sprites/UI/CartasObjetivo/{objetivoCarta.ToString()}");
                print("Objetivo: "+objetivoCarta.ToString());
                 objetivoActivado=true;
            }
            imagenUI.sprite = nuevoSprite;
            imagenUI.gameObject.SetActive(true);
        }
         if (currentDay == 6)
        {
            objetivoCarta = CardEnum.Leche;
            if (LanguageManager.Instance.idiomaActual == "es")
            {
                nuevoSprite = Resources.Load<Sprite>($"Sprites/UI/CartasObjetivo/{objetivoCarta.ToString()}");
                print("Objetivo: "+objetivoCarta.ToString());
                 objetivoActivado=true;
            }
            imagenUI.sprite = nuevoSprite;
            imagenUI.gameObject.SetActive(true);
        }
        if (currentDay == 8)
        {
            objetivoCarta = CardEnum.Maiz;
            if (LanguageManager.Instance.idiomaActual == "es")
            {
                nuevoSprite = Resources.Load<Sprite>($"Sprites/UI/CartasObjetivo/{objetivoCarta.ToString()}");
                print("Objetivo: "+objetivoCarta.ToString());
                 objetivoActivado=true;
            }
            imagenUI.sprite = nuevoSprite;
            imagenUI.gameObject.SetActive(true);
        }

       if(objetivoActivado==false)
        {
            objetivoCarta = CardEnum.Rojo;
            print("No hay carta objetivo");
            imagenUI.gameObject.SetActive(false);
        }
         */
        #endregion
       
    }

    /*public bool ComprobarSiTieneLaCarta(CardEnum cartaObjetivoEnum) 
    {
listaCartasObjetivo = GameObject.FindObjectsOfType<CartaObjetivo>(true);

bool tieneCarta = listaCartasObjetivo
    .Any(c => c.carta == cartaObjetivoEnum && c.gameObject.activeInHierarchy);

print("Carta objetivo: " + cartaObjetivoEnum);

if (tieneCarta && cartaObjetivoEnum == objetivoCarta)
{
    print("tiene la carta");
    return true;
}

return false;
    }
    */

    private void ShowEndOfDaySummary(int completedGoal, int nextGoal)
    {
        Time.timeScale = 0f;
        GameManager.PausarJuego(true);
        canvasUI.gameObject.SetActive(false);

        int coins = int.Parse(monedasActuales.text);
        int difference = coins - completedGoal;
        bool paid = difference >= 0;
        if (paid)
            monedasActuales.text = difference.ToString();

        DailyBalance balance = paid ? victoryBalance : defeatBalance;
        balance.Display(coins, completedGoal, difference, nextGoal);
        panelResumenDia.SetActive(paid);
        canvasDerrota.gameObject.SetActive(!paid);
    }

    public void ContinuarJuego()
    {
        Time.timeScale = 1f;
        GameManager.PausarJuego(false);
        canvasUI.gameObject.SetActive(true);
        var speed = BottonPlay.GetComponentInParent<BotonesVelocidad>();
        if (speed != null) speed.JuegoEnPausa(false);
        if (panelResumenDia != null)
            panelResumenDia.SetActive(false);
    }
}
