using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ComprarSobre : MonoBehaviour
{
    public GameObject SobrePrefab;
    public Vector3 posicion = new Vector3(-4.01999998f, -0.910000026f, 3.18000007f);

    public float radioDeteccion = 3f;      // Radio para detectar objetos cercanos
    public float distanciaEmpuje = 2f;     // Cuánto queremos empujar
    public float duracionEmpuje = 0.5f;    // Duración del empuje animado

    public TextMeshProUGUI monedas;
    public int costeSobre;
    private int cantidadMonedas;

    [Header("Partículas")]
    public GameObject particulaDestruccionPrefab;


    void OnMouseDown()
    {
        if (GameManager.PointerBlocked || !TryCompra()) return;
        restarDinero();
        ClearSpawnArea();
        AudioManager.TryPlaySFX("Dinero");
        PulseMoney(monedas);
        GenerarParticula(posicion);
        var pack = Instantiate(SobrePrefab, posicion, SobrePrefab.transform.rotation);
        BoardEffects.Arrive(pack, posicion);
    }

    private void ClearSpawnArea()
    {
        Physics.SyncTransforms();
        var seen = new HashSet<Transform>();
        foreach (var col in Physics.OverlapSphere(posicion, Mathf.Max(0.5f, radioDeteccion)))
        {
            if (!col.CompareTag("Sobre") && !col.CompareTag("Draggable")) continue;
            var root = CardStackQueue.Root(col.transform);
            if (!root.TryGetComponent(out DragAndDropController drag) || drag.agarrada || !seen.Add(root)) continue;
            drag.PushAside(posicion, distanciaEmpuje, duracionEmpuje);
        }
    }

    public static void PulseMoney(TextMeshProUGUI label)
    {
        LeanTween.cancel(label.gameObject, false, TweenAction.SCALE);
        LeanTween.scale(label.gameObject, Vector3.one * 1.2f, 0.15f)
            .setIgnoreTimeScale(true).setEaseOutBack().setOnComplete(() =>
            {
                if (label) LeanTween.scale(label.gameObject, Vector3.one, 0.15f)
                    .setIgnoreTimeScale(true).setEaseInBack();
            });
    }

    void GenerarParticula(Vector3 posicion)
    {
        if (!particulaDestruccionPrefab) return;
        var effect = Instantiate(particulaDestruccionPrefab, posicion, Quaternion.identity);
        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            main.useUnscaledTime = true;
        }
        LeanTween.delayedCall(effect, 2f, () => Destroy(effect)).setIgnoreTimeScale(true);
    }

    public void restarDinero() 
    {
        cantidadMonedas=cantidadMonedas-costeSobre;
        monedas.text=cantidadMonedas.ToString();
    }

    public bool TryCompra() 
    {
        cantidadMonedas = int.Parse(monedas.text);
        if (cantidadMonedas - costeSobre > -1)
        {
            return true;
        }
        else 
        {
            print("FALSE");
            AudioManager.TryPlaySFX("Error");
            return false;
        }
     

    }

}
