using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Oyun durumunu (Playing, Paused, GameOver, LevelComplete) tek yerden yönetir.
/// Her level sahnesine bir tane koy. UI butonları buradaki public metotları çağırır.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    /// <summary>Manager yoksa (test sahnesi) oyun oynanıyor sayılır.</summary>
    public static bool IsPlaying => Instance == null || Instance.State == GameState.Playing;

    [Header("Sahne isimleri (Build Settings'e ekli olmalı)")]
    [SerializeField] string mainMenuScene = "MainMenu";
    [Tooltip("Boş bırakılırsa level bitince ana menüye döner.")]
    [SerializeField] string nextLevelScene = "";

    public GameState State { get; private set; } = GameState.Playing;

    InputAction pauseAction;

    void Awake()
    {
        Instance = this;

        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
    }

    void OnEnable()
    {
        pauseAction.performed += OnPausePerformed;
        pauseAction.Enable();
        GameEvents.PlayerCaught += HandlePlayerCaught;
        GameEvents.LevelCompleted += HandleLevelCompleted;
    }

    void OnDisable()
    {
        pauseAction.performed -= OnPausePerformed;
        pauseAction.Disable();
        GameEvents.PlayerCaught -= HandlePlayerCaught;
        GameEvents.LevelCompleted -= HandleLevelCompleted;
    }

    void Start()
    {
        SetState(GameState.Playing);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void OnPausePerformed(InputAction.CallbackContext ctx) => TogglePause();

    void HandlePlayerCaught()
    {
        if (State == GameState.Playing) SetState(GameState.GameOver);
    }

    void HandleLevelCompleted()
    {
        if (State == GameState.Playing) SetState(GameState.LevelComplete);
    }

    /// <summary>Durumu değiştirir. Oynanmıyorsa zaman durur (timeScale = 0).</summary>
    public void SetState(GameState newState)
    {
        State = newState;
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;
        GameEvents.RaiseGameStateChanged(newState);
    }

    public void TogglePause()
    {
        if (State == GameState.Playing) SetState(GameState.Paused);
        else if (State == GameState.Paused) SetState(GameState.Playing);
    }

    // --- UI butonları bunları çağırır ---

    public void Resume()
    {
        if (State == GameState.Paused) SetState(GameState.Playing);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void NextLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(string.IsNullOrEmpty(nextLevelScene) ? mainMenuScene : nextLevelScene);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
