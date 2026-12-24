using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pause, Game Over ve Level Complete panellerini oyun durumuna göre açıp kapatır.
/// Panel açılınca ilk butonu seçer, böylece menü klavye ve gamepad ile gezilebilir.
/// Butonların OnClick'lerini GameStateManager'ın metotlarına bağla
/// (Resume, Restart, NextLevel, LoadMainMenu, Quit).
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Paneller")]
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] GameObject levelCompletePanel;

    [Header("Panel açılınca seçilecek ilk buton")]
    [SerializeField] Selectable pauseFirst;
    [SerializeField] Selectable gameOverFirst;
    [SerializeField] Selectable levelCompleteFirst;

    void OnEnable() => GameEvents.GameStateChanged += OnStateChanged;
    void OnDisable() => GameEvents.GameStateChanged -= OnStateChanged;

    void Start()
    {
        SetPanels(GameState.Playing);
    }

    void OnStateChanged(GameState state)
    {
        SetPanels(state);

        switch (state)
        {
            case GameState.Paused: Focus(pauseFirst); break;
            case GameState.GameOver: Focus(gameOverFirst); break;
            case GameState.LevelComplete: Focus(levelCompleteFirst); break;
        }
    }

    void SetPanels(GameState state)
    {
        if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
        if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);
        if (levelCompletePanel != null) levelCompletePanel.SetActive(state == GameState.LevelComplete);
    }

    static void Focus(Selectable first)
    {
        if (first == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(first.gameObject);
    }
}
