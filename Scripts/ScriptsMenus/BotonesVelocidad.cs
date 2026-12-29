using UnityEngine;
using UnityEngine.UI;

public class BotonesVelocidad : MonoBehaviour
{
    [System.Serializable]
    public struct EstadoBoton
    {
        public Button boton;
        public Sprite inactivo;
        public Sprite activo;

        public void Mostrar(bool seleccionado)
        {
            boton.image.sprite = seleccionado ? activo : inactivo;
        }
    }

    public GameObject panelPausa;
    public EstadoBoton pausa, reproduccion, rapido;
    private static RectTransform barra;
    private int estadoVisible = -1;

    public static bool BlocksPointer => barra && barra.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(barra, Input.mousePosition);

    private void OnEnable()
    {
        barra = (RectTransform)transform;
        estadoVisible = -1;
    }

    private void OnDisable()
    {
        if (barra == transform) barra = null;
    }

    private void Start()
    {
        pausa.boton.onClick.AddListener(() => JuegoEnPausa(true));
        reproduccion.boton.onClick.AddListener(() => SetTiempo(1f));
        rapido.boton.onClick.AddListener(() => SetTiempo(2f));
        ActualizarColores();
    }

    private void Update()
    {
        if (GameManager.BoardBlocked) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) JuegoEnPausa(true);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SetTiempo(1f);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SetTiempo(2f);
    }

    private void LateUpdate()
    {
        // The guide temporarily stops the clock but preserves the player's speed.
        if ((!GameManager.BoardBlocked || FarmTutorial.IsOpen) && EstadoActual != estadoVisible) ActualizarColores();
    }

    private int EstadoActual => GameManager.EstaPausado || Time.timeScale == 0f ? 0 :
        Time.timeScale == 2f ? 2 : 1;

    private void SetTiempo(float escala)
    {
        if (GameManager.BoardBlocked) return;
        GameManager.SetBoardSpeed(escala);
        ActualizarColores();
    }

    public void JuegoEnPausa(bool detener)
    {
        SetTiempo(detener ? 0f : 1f);
    }

    public void ActualizarColores()
    {
        estadoVisible = EstadoActual;
        panelPausa.SetActive(estadoVisible == 0);
        pausa.Mostrar(estadoVisible == 0);
        reproduccion.Mostrar(estadoVisible == 1);
        rapido.Mostrar(estadoVisible == 2);
    }
}
