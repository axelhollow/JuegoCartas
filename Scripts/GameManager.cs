using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static bool EstaPausado { get; private set; } = false;

    // x0 stops farm work, but the board still needs input, physics and animation.
    public static void SetBoardSpeed(float speed)
    {
        Time.timeScale = speed > 0f ? speed : 1f;
        PausarJuego(speed <= 0f);
    }

    public static bool BoardBlocked
    {
        get
        {
            var day = DayCycleManager.Instance;
            return FarmTutorial.IsOpen || FusionGuide.ConsumesKeys || EscManager.IsOpen ||
                (day && day.canvasUI && !day.canvasUI.gameObject.activeInHierarchy);
        }
    }

    public static bool PointerBlocked => BoardBlocked || FusionGuide.BlocksPointer ||
        BotonesVelocidad.BlocksPointer || SalesMeter.OverHud;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Evita duplicados
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject); // Opcional: si quieres que persista entre escenas
    }

    public static void PausarJuego(bool estado)
    {
        EstaPausado = estado;
    }


}