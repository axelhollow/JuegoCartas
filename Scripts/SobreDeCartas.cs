using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms;

public class SobreDeCartas : MonoBehaviour
{

    [SerializeField]
    List<GameObject> listaCartas = new List<GameObject>();
    public float rangoX;          // Rango máximo para aleatorizar X (+- rangoX)
    public float rangoZ;

    public float tiempoEntreClicks = 0.3f; // Tiempo máximo entre clics para considerarlo doble clic
    public void Open()
    {
        if (!gameObject.activeInHierarchy || listaCartas.Count == 0) return;
        var cards = new List<GameObject>();
        for (int i=0; i<3; ++i)
        {
            var card = listaCartas[UnityEngine.Random.Range(0,listaCartas.Count)];
            if (card) cards.Add(card);
        }
        if (PackProgress.Instance) PackProgress.Instance.ApplyBonus(CardLocalizationKeys.GetCardId(gameObject),cards);
        BoardEffects.Deal(gameObject, cards, rangoX, rangoZ);
    }
}
