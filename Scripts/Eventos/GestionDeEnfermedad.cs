using UnityEngine;

public class GestionDeEnfermedad : MonoBehaviour
{
    public GameObject textoEstacion;

    public void ActivarEnfermedad()
    {
        if (DayCycleManager.CurrentSeasonIndex != 3)
            return;

        foreach (GameObject obj in FindObjectsOfType<GameObject>())
        {
            if (obj.name.Contains("Vaca") || obj.name.Contains("Gallina"))
            {
                Debug.Log("Encontrado: " + obj.name);
                Enfermedad disease = obj.GetComponent<Enfermedad>();
                if (disease != null)
                    disease.PonerEnfermo();
            }
        }
    }
}
