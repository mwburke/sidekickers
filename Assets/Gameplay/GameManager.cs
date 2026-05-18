using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Global singleton. Owns game state, hero timer, pause, and overlay coordination.
/// DontDestroyOnLoad — persists across scene reloads.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Idle, Playing, Paused, Dead, Complete }

    public static GameManager Instance { get; private set; }

    [Header("Level")]
    [SerializeField] private LevelData currentLevel;

    public GameState State    { get; private set; } = GameState.Idle;
    public LevelData CurrentLevel => currentLevel;
    public float     HeroTime { get; private set; }
    public int       LastStars { get; private set; }

    // UI — found at runtime via FindFirstObjectByType after each scene load
    private DeathFlash       _deathFlash;
    private PauseMenuUI      _pauseMenu;
    private LevelCompleteUI  _completeUI;
    private LevelTimerUI     _timerUI;

    private bool _timerRunning;

    // ── Lifecycle ──────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameEventBus.PlayerDied  += OnPlayerDied;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameEventBus.PlayerDied  -= OnPlayerDied;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _deathFlash  = Object.FindFirstObjectByType<DeathFlash>(FindObjectsInactive.Include);
        _pauseMenu   = Object.FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
        _completeUI  = Object.FindFirstObjectByType<LevelCompleteUI>(FindObjectsInactive.Include);
        _timerUI     = Object.FindFirstObjectByType<LevelTimerUI>(FindObjectsInactive.Include);

        HeroTime      = 0f;
        _timerRunning = false;
        Time.timeScale = 1f; // always restore in case we arrived from a paused/complete state

        // Only enter Playing state in gameplay scenes — not menus
        bool isGameplay = scene.name != "MainMenu";
        State = isGameplay ? GameState.Playing : GameState.Idle;

        if (isGameplay)
            _timerUI?.SetSidekickerPhase();
    }

    private void Update()
    {
        if (_timerRunning)
            HeroTime += Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (State == GameState.Playing) PauseLevel();
            else if (State == GameState.Paused) ResumeLevel();
        }
    }

    // ── Called by LevelController ──────────────────────────────────────────────
    /// <summary>Call when the Hero player is spawned (hero phase begins).</summary>
    public void OnHeroPhaseStarted()
    {
        HeroTime      = 0f;
        _timerRunning = true;
        _timerUI?.SetHeroPhase();
        GameEventBus.EmitHeroPhaseStarted();
    }

    /// <summary>Call when the Hero touches the EndArea.</summary>
    public void OnLevelComplete()
    {
        _timerRunning = false;
        State         = GameState.Complete;

        int stars = currentLevel != null ? currentLevel.ComputeStars(HeroTime) : 0;
        LastStars     = stars;

        SaveManager.RecordFinish(currentLevel != null ? currentLevel.Id : "", HeroTime, stars);
        _completeUI?.Show(HeroTime, stars);
        GameEventBus.EmitLevelCompleted(HeroTime, stars);
    }

    // ── Pause ──────────────────────────────────────────────────────────────────
    public void PauseLevel()
    {
        State          = GameState.Paused;
        Time.timeScale = 0f;
        _pauseMenu?.Show();
        GameEventBus.EmitLevelPaused();
    }

    public void ResumeLevel()
    {
        State          = GameState.Playing;
        Time.timeScale = 1f;
        _pauseMenu?.Hide();
        GameEventBus.EmitLevelResumed();
    }

    // ── Restart / menu ────────────────────────────────────────────────────────
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        State          = GameState.Idle;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        State          = GameState.Idle;
        SceneManager.LoadScene("MainMenu");
    }

    // ── Death ──────────────────────────────────────────────────────────────────
    private void OnPlayerDied() => _deathFlash?.Flash();
}
