using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class Criadero : MonoBehaviour
{
    [SerializeField] private GameObject vaca;
    [SerializeField] private GameObject gallina;
    [SerializeField] private Slider slider;
    [SerializeField, Min(0.1f)] private float duration = 12f;
    private GameObject first, second, offspring;
    private float elapsed;

    public GameObject First => first;
    public GameObject Second => second;
    public float Elapsed => elapsed;

    public bool Accepts(CartasJson card) => card &&
        ((card.cartaEnum == CardEnum.Vaca && vaca) || (card.cartaEnum == CardEnum.Gallina && gallina)) &&
        (!card.TryGetComponent(out Enfermedad health) || !health.estaEnfermo);

    public void Resume(GameObject a, GameObject b, float progress)
    {
        if (a == b || !Ready(a) || !Ready(b) || !a.TryGetComponent(out CartasJson left) ||
            !b.TryGetComponent(out CartasJson right) || !Accepts(left) || left.cartaEnum != right.cartaEnum) return;
        first = a;
        second = b;
        offspring = left.cartaEnum == CardEnum.Gallina ? gallina : vaca;
        elapsed = Mathf.Min(progress,duration);
        slider.gameObject.SetActive(true); BoardEffects.Track(transform,slider);
        slider.value = Mathf.Clamp01(elapsed/duration);
    }

    private bool Ready(GameObject animal)
    {
        return CardStackQueue.IsAvailable(animal, transform) &&
            (!animal.TryGetComponent(out Enfermedad health) || !health.estaEnfermo);
    }

    private void FindPair()
    {
        // Pick the first complete pair, even when species are interleaved.
        GameObject cow = null, hen = null;
        foreach (Transform child in transform)
        {
            if (!child.TryGetComponent(out CartasJson card) || !Ready(child.gameObject)) continue;
            if (card.cartaEnum == CardEnum.Vaca && vaca)
            {
                if (!cow) { cow = child.gameObject; continue; }
                first = cow;
                offspring = vaca;
            }
            else if (card.cartaEnum == CardEnum.Gallina && gallina)
            {
                if (!hen) { hen = child.gameObject; continue; }
                first = hen;
                offspring = gallina;
            }
            else continue;
            second = child.gameObject;
            slider.gameObject.SetActive(true); BoardEffects.Track(transform,slider);
            return;
        }
    }

    private void Update()
    {
        if (transform.parent && transform.parent.GetComponent<CartasJson>())
        {
            if (offspring) ResetPair();
            return;
        }
        if (offspring && (!Ready(first) || !Ready(second))) ResetPair();
        if (!offspring) FindPair();
        if (!offspring || GameManager.EstaPausado) return;
        elapsed += Time.deltaTime;
        slider.value = Mathf.Clamp01(elapsed / duration);
        if (elapsed < duration) return;

        // Move both original cards out once, so they cannot breed again automatically.
        CardStackQueue.Flatten(transform);
        var baby = CardStackQueue.Produce(offspring, transform);
        FusionRecipes.Complete(gameObject, first, baby);
        var stack = CardStackQueue.Root(baby.transform);
        first.transform.SetParent(stack, true);
        second.transform.SetParent(stack, true);
        ResetPair();
        if (AudioManager.Instance) AudioManager.Instance.PlaySFX("Listo");
    }

    private void ResetPair()
    {
        first = second = offspring = null;
        elapsed = 0f;
        if (slider) { slider.value = 0f; slider.gameObject.SetActive(false); }
    }

    private void OnDisable() => ResetPair();
}
