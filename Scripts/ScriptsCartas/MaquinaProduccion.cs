using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using static CartasJson;

public class MaquinaProduccion : MonoBehaviour
{
    public int numHijos;
    public GameObject lecheOBJ;
    public CardEnum EnumObjetivo;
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

        switch (EnumObjetivo) 
        {
            case CardEnum.Leche: duration = 12;break;
            case CardEnum.Queso: duration = 12;break;
        
        }
    }

    private GameObject activeInput;
    public GameObject ActiveInput => activeInput;
    public bool Accepts(CartasJson card) => card && card.cartaEnum == EnumObjetivo && lecheOBJ != null;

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
        GameObject output = lecheOBJ;
        if (output == null) { ResetWork(); yield break; }
        if (slider != null) { slider.value = 0; slider.gameObject.SetActive(true); BoardEffects.Track(transform,slider); }
        float workTime = Mathf.Max(0.01f, duration);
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
        CardStackQueue.Produce(output, transform);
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
