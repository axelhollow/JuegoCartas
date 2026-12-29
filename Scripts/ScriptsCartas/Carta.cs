using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class CartasJson : MonoBehaviour
{
    public CardEnum cartaEnum;
    public List<GameObject> elementosPesca;
    public Slider slider;
    public HashSet<GameObject> cartasEnFusion = new HashSet<GameObject>();
    public Coroutine fusionCoroutine;
    public bool fusionCancelada;
    public GameObject ResultadoFusion;
    public GameObject ResultadoFusion2;
    public int numHijos;
    public GameObject hijo;
    public TextMeshProUGUI textoEstacion;

    public float Elapsed { get; private set; }
    public GameObject ActiveResult { get; private set; }

    public bool Accepts(CartasJson card) => card && GetResult(card, true);

    public void Resume(GameObject input, string resultId, float elapsed)
    {
        if (!input.TryGetComponent(out CartasJson card)) return;
        var result = GetResult(card, true);
        if (cartaEnum == CardEnum.Lago && result)
            result = elementosPesca.Find(x => x && x.name == resultId);
        if (result) Begin(input,result,elapsed);
    }

    private void Begin(GameObject input, GameObject result, float seconds)
    {
        hijo = input;
        ActiveResult = result;
        Elapsed = Mathf.Clamp(seconds,0f,5f);
        cartasEnFusion.Add(gameObject);
        cartasEnFusion.Add(input);
        fusionCoroutine = StartCoroutine(FusionarConSlider(input,result));
    }

    private void Update()
    {
        // Only the base card works. Queue order is direct card sibling order.
        if (transform.parent != null && transform.parent.GetComponent<CartasJson>() != null)
        {
            if (hijo != null) CancelarFusion();
            return;
        }
        CardStackQueue.Flatten(transform);
        numHijos = transform.childCount;
        if (fusionCoroutine != null && hijo == null) CancelarFusion();
        if (hijo != null)
        {
            var activeCard = hijo.GetComponent<CartasJson>();
            bool frozen = cartaEnum == CardEnum.TierraCultivo && DayCycleManager.CurrentSeasonIndex == 4 &&
                activeCard != null && (activeCard.cartaEnum == CardEnum.SemillaHeno || activeCard.cartaEnum == CardEnum.SemillaMaiz);
            if (!CardStackQueue.IsAvailable(hijo, transform) || activeCard == null || frozen) CancelarFusion();
            else return;
        }
        var machine = GetComponent<MaquinaProduccion>();
        var seedMaker = GetComponent<Procesosmultiples>();
        if ((machine != null && machine.fabricando) || (seedMaker != null && seedMaker.fabricando)) return;
        foreach (Transform child in transform)
        {
            if (!CardStackQueue.IsAvailable(child.gameObject, transform)) continue;
            var card = child.GetComponent<CartasJson>();
            if (card == null) continue;
            GameObject result = GetResult(card);
            if (result == null) continue;
            Begin(child.gameObject, result, 0f);
            break;
        }
    }

    private GameObject GetResult(CartasJson cartaComp2, bool preview = false)
    {
        CartasJson cartaComp1 = this;
        CardEnum? tipoFusion = null;
        GameObject resultado = null;
        // The second output of each ingredient is its blueprint building.
        // Keep wheat itself available for the existing seed maker recipe.
        if (cartaEnum == CardEnum.Blueprint &&
            (cartaComp2.cartaEnum == CardEnum.SemillaHeno || cartaComp2.cartaEnum == CardEnum.Harina))
            return cartaComp2.ResultadoFusion2;
        //comprobar que fusion es
        if (cartaComp1.cartaEnum == CardEnum.Azul &&  cartaComp2.cartaEnum == CardEnum.Rojo || cartaComp1.cartaEnum == CardEnum.Rojo && cartaComp2.cartaEnum == CardEnum.Azul)
        {
            tipoFusion=CardEnum.Morado;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.TierraCultivo && cartaComp2.cartaEnum == CardEnum.SemillaHeno && DayCycleManager.CurrentSeasonIndex != 4)
        {
            tipoFusion = CardEnum.Heno;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.TierraCultivo && cartaComp2.cartaEnum == CardEnum.SemillaMaiz && DayCycleManager.CurrentSeasonIndex != 4)
        {
            tipoFusion = CardEnum.Maiz;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaEnum == CardEnum.Blueprint &&
            (cartaComp2.cartaEnum == CardEnum.Gallina || cartaComp2.cartaEnum == CardEnum.Carne))
            return cartaComp2.ResultadoFusion;
        if (cartaEnum == CardEnum.Cocina && cartaComp2.cartaEnum == CardEnum.Carne)
            return cartaComp2.ResultadoFusion2;
        if (cartaComp1.cartaEnum == CardEnum.Cocina && cartaComp2.cartaEnum == CardEnum.Huevo)
        {
            tipoFusion = CardEnum.Tortilla;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Cocina && cartaComp2.cartaEnum == CardEnum.Maiz)
        {
            tipoFusion = CardEnum.Palomitas;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Flor && cartaComp2.cartaEnum == CardEnum.Flor)
        {
            tipoFusion = CardEnum.Ramo;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Panacea && cartaComp2.cartaEnum == CardEnum.Panacea)
        {
            tipoFusion = CardEnum.Medicina;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Engranaje && cartaComp2.cartaEnum == CardEnum.Engranaje)
        {
            tipoFusion = CardEnum.Blueprint;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Blueprint && cartaComp2.cartaEnum == CardEnum.Leche)
        {
            tipoFusion = CardEnum.Queseria;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Blueprint && cartaComp2.cartaEnum == CardEnum.Vaca)
        {
            tipoFusion = CardEnum.Matadero;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Blueprint && cartaComp2.cartaEnum == CardEnum.Heno)
        {
            tipoFusion = CardEnum.Semillera;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Blueprint && cartaComp2.cartaEnum == CardEnum.Maiz)
        {
            tipoFusion = CardEnum.Semillera;
            resultado = cartaComp2.ResultadoFusion2;
        }
        if (cartaComp1.cartaEnum == CardEnum.Blueprint && cartaComp2.cartaEnum == CardEnum.Flor)
        {
            tipoFusion = CardEnum.Semillera;
            resultado = cartaComp2.ResultadoFusion2;
        }
        if (cartaComp1.cartaEnum == CardEnum.Flor && cartaComp2.cartaEnum == CardEnum.Abeja)
        {
            tipoFusion = CardEnum.Miel;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Abeja && cartaComp2.cartaEnum == CardEnum.Abeja)
        {

            tipoFusion = CardEnum.Panal;
            resultado = cartaComp2.ResultadoFusion2;
        }

        if (cartaComp1.cartaEnum == CardEnum.Vaca && cartaComp2.cartaEnum == CardEnum.Medicina)
        {

            tipoFusion = CardEnum.Vaca;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Gallina && cartaComp2.cartaEnum == CardEnum.Medicina)
        {

            tipoFusion = CardEnum.Gallina;
            resultado = cartaComp2.ResultadoFusion2;
        }
        if (cartaComp1.cartaEnum == CardEnum.TierraCultivo && cartaComp2.cartaEnum == CardEnum.SemillaFlor)
        {

            tipoFusion = CardEnum.Flor;
            resultado = cartaComp2.ResultadoFusion;
        }
        if (cartaComp1.cartaEnum == CardEnum.Lago && cartaComp2.cartaEnum == CardEnum.Caña)
        {

            tipoFusion = CardEnum.Caña;
            resultado = preview ? elementosPesca?.Find(x => x != null) : randomizarPesca();
        }


        return tipoFusion != null ? resultado : null;
    }

    private IEnumerator FusionarConSlider(GameObject input, GameObject result)
    {
        if (slider != null) { slider.value = 0; slider.gameObject.SetActive(true); BoardEffects.Track(transform,slider); }
        while (Elapsed < 5f || GameManager.EstaPausado)
        {
            if (fusionCancelada || !CardStackQueue.IsAvailable(input, transform))
            {
                ResetFusion();
                yield break;
            }
            if (!GameManager.EstaPausado) Elapsed += Time.deltaTime;
            if (slider != null) slider.value = Mathf.Clamp01(Elapsed / 5f);
            yield return null;
        }
        bool reusable = cartaEnum == CardEnum.TierraCultivo || cartaEnum == CardEnum.Cocina || cartaEnum == CardEnum.Lago;
        // Never destroy waiting inputs together with the consumed card.
        CardStackQueue.Flatten(transform);
        BoardEffects.Consume(input,transform.position);
        input.transform.SetParent(null, true);
        if (reusable) CardStackQueue.Produce(result, transform);
        else
        {
            GameObject output = Instantiate(result, transform.position, result.transform.rotation);
            var waiting = new List<Transform>();
            foreach (Transform child in transform)
                if (child.GetComponent<CartasJson>() != null) waiting.Add(child);
            foreach (Transform child in waiting) child.SetParent(output.transform, true);
            BoardEffects.Consume(gameObject,transform.position);
            BoardEffects.Complete(output,transform);
            Destroy(gameObject);
        }
        FusionRecipes.Complete(gameObject, input, result);
        AudioManager.TryPlaySFX("Listo");
        Destroy(input);
        ResetFusion();
    }

    private void ResetFusion()
    {
        if (slider != null) { slider.value = 0; slider.gameObject.SetActive(false); }
        cartasEnFusion.Clear();
        ActiveResult = null;
        Elapsed = 0f;
        hijo = null;
        fusionCoroutine = null;
        fusionCancelada = false;
    }

    public void CancelarFusion()
    {
        if (fusionCoroutine != null) StopCoroutine(fusionCoroutine);
        ResetFusion();
    }

    private void OnDisable() { CancelarFusion(); }

    public GameObject randomizarPesca()
    {
        return elementosPesca != null && elementosPesca.Count > 0
            ? elementosPesca[Random.Range(0, elementosPesca.Count)] : null;
    }
}
