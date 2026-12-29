using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


/// <summary>
/// Es como el script de maquina produccion pero a este se le puede poner diferentes cartas para obtener diferentes resultados.
/// </summary>
public class Procesosmultiples : MonoBehaviour
{
    public int numHijos;
    public List<GameObject> lista_resultados=new();
    public string objetivo_actual;
    public List<CardEnum> ListaObjetosAceptados;
    public Slider slider;
    public bool fabricando=false;
    public List<GameObject> cartasAProcesar = new List<GameObject>();

    //Cancelar Fusion
    public bool fusionCancelada = false;
    public Coroutine fusionCoroutine = null;  // Referencia a la coroutine activa para poder cancelarla
    public HashSet<GameObject> cartasEnFusion = new HashSet<GameObject>();
    public float duration;
    public float elapsed;
    //Nivel De Hijos
    public int profundidadMaxima = 99;

    private void Awake()
    {
        numHijos = transform.childCount;
    }

    private GameObject ResultFor(CardEnum type)
    {
        int index = type == CardEnum.Maiz ? 0 : type == CardEnum.Heno ? 1 :
            type == CardEnum.Panacea ? 2 : type == CardEnum.Flor ? 3 : -1;
        return index >= 0 && index < lista_resultados.Count ? lista_resultados[index] : null;
    }

    private GameObject activeInput;
    public GameObject ActiveInput => activeInput;
    public bool Accepts(CartasJson card) => card && ListaObjetosAceptados.Contains(card.cartaEnum) && ResultFor(card.cartaEnum) != null;

    public void Resume(GameObject input, float progress)
    {
        if (!input.TryGetComponent(out CartasJson card) || !Accepts(card)) return;
        activeInput = input;
        elapsed = progress;
        fusionCoroutine = StartCoroutine(procesarHijos());
    }

    void Update()
    {
        var fusion = GetComponent<CartasJson>();
        if ((transform.parent != null && transform.parent.GetComponent<CartasJson>() != null) ||
            (fusion != null && fusion.hijo != null))
        {
            if (fabricando) CancelarFusion();
            return;
        }
        CardStackQueue.Flatten(transform);
        numHijos = transform.childCount;
        if (fabricando)
        {
            if (!CardStackQueue.IsAvailable(activeInput, transform)) CancelarFusion();
            else return;
        }
        cartasAProcesar.Clear();
        foreach (Transform child in transform)
        {
            var card = child.GetComponent<CartasJson>();
            if (card != null && CardStackQueue.IsAvailable(child.gameObject, transform) && Accepts(card))
                cartasAProcesar.Add(child.gameObject);
        }
        if (cartasAProcesar.Count == 0) return;
        Resume(cartasAProcesar[0],0f);
    }

    IEnumerator procesarHijos()
    {
        fabricando = true;
        GameObject input = activeInput;
        objetivo_actual = input.GetComponent<CartasJson>().cartaEnum.ToString();
        GameObject output = ResultFor(input.GetComponent<CartasJson>().cartaEnum);
        if (output == null) { ResetWork(); yield break; }
        if (slider != null) { slider.value = 0; slider.gameObject.SetActive(true); BoardEffects.Track(transform,slider); }
        // Seed makers produce two cards per input; charge the input only once.
        float workTime = Mathf.Max(0.01f, duration) * 2;
        while (elapsed < workTime || GameManager.EstaPausado)
        {
            if (fusionCancelada || !CardStackQueue.IsAvailable(input, transform))
            { ResetWork(); yield break; }
            if (!GameManager.EstaPausado) elapsed += Time.deltaTime;
            if (slider != null) slider.value = Mathf.Clamp01(elapsed / workTime);
            yield return null;
        }
        CardStackQueue.Flatten(transform);
        BoardEffects.Consume(input,transform.position);
        input.transform.SetParent(null, true);
        for (int i = 0; i < 2; i++) CardStackQueue.Produce(output, transform);
        FusionRecipes.Complete(gameObject, input, output);
        Destroy(input);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Listo");
        ResetWork();
    }

    private void ResetWork()
    {
        fabricando = false;
        activeInput = null;
        elapsed = 0;
        fusionCoroutine = null;
        fusionCancelada = false;
        cartasAProcesar.Clear();
        cartasEnFusion.Clear();
        if (slider != null) { slider.value = 0; slider.gameObject.SetActive(false); }
    }

    public void CancelarFusion()
    {
        if (fusionCoroutine != null) StopCoroutine(fusionCoroutine);
        ResetWork();
    }

    private void OnDisable() { CancelarFusion(); }
}
