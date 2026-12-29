using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SobreInicioOff : MonoBehaviour
{
[SerializeField]
    List<GameObject> listaCartas = new List<GameObject>();
    public float rangoX;          // Rango m�ximo para aleatorizar X (+- rangoX)
    public float rangoZ;
    public int cantidadCarta;
    public float tiempoEntreClicks = 0.3f; // Tiempo m�ximo entre clics para considerarlo doble clic
    public void Open()
    {
        if (listaCartas.Count == 0) return;
        var cards = new List<GameObject>();
        foreach (var card in listaCartas)
            for (int i=0; i<cantidadCarta; ++i)
                if (card) cards.Add(card);
        BoardEffects.Deal(gameObject, cards, rangoX, rangoZ);
    }
}
