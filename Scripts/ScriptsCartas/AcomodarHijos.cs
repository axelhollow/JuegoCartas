using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AcomodarHijos : MonoBehaviour
{
    private float alturaEntreHijos = 0.1f;
    private float escaleraOffset = -0.55f;

    // Update is called once per frame
    void Update()
    {
        //Acomodarr Hijos
        if (gameObject.transform.childCount > 1)
        {

            //Ordenar a los hijos
            int position = 1;
            for (int i = 0; i < transform.childCount; i++)
            {
                
                Transform hijo = transform.GetChild(i);
                if (hijo.GetComponent<CartasJson>() == null) continue;
                position++;
                Vector3 nuevaPos = transform.position;

                nuevaPos.y += alturaEntreHijos * position;           // Apila en altura
                nuevaPos.z += escaleraOffset * position;             // Desplaza hacia atr�s (como escalera)

                hijo.position = nuevaPos;
            }
        }

    }
}
