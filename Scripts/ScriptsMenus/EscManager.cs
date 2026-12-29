using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EscManager : MonoBehaviour
{
    private static EscManager active;
    public static bool IsOpen => active && active.canvasMenuEsc.activeInHierarchy;
    private float previousSpeed;
    private bool previousPause;
    public GameObject canvasMenuEsc;

    void Update()
    {
        if (FusionGuide.ConsumesKeys) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsOpen)
                ResumeGame();
            else
                PauseGame();
        }
    }

    void PauseGame()
    {
        if (GameManager.BoardBlocked) return;
        active = this;
        previousSpeed = Time.timeScale;
        previousPause = GameManager.EstaPausado;
        Time.timeScale = 0f;
        GameManager.PausarJuego(true);
        canvasMenuEsc.SetActive(true);
    }

    public void ResumeGame()
    {
        if (active != this) return;
        active = null;
        Time.timeScale = previousSpeed;
        GameManager.PausarJuego(previousPause);
        canvasMenuEsc.SetActive(false);
    }
}
