using UnityEngine;
using TMPro;

/// <summary>
/// Manages the two-phase level loop:
///   Sidekick phase → places items → reaches end
///   Hero phase     → uses placed items → reaches end
///
/// Placed items live in PlacedItemsContainer and persist between phases.
/// </summary>
public class LevelController : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────────
    // LevelController is scene-scoped but lives on the same GO as the
    // DontDestroyOnLoad GameManager. On scene reload a fresh instance is created;
    // we destroy the stale old one so it stops responding to events.
    public static LevelController Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Stale instance from previous scene — remove it so it stops
            // handling PlayerFinished / PlayerDied events.
            Destroy(Instance);
        }
        Instance = this;
    }

    // ── Phase ─────────────────────────────────────────────────────────────────
    private enum Phase { Sidekick, Hero }
    private Phase _phase;

    // ── Prefabs / scene refs ──────────────────────────────────────────────────
    [Header("Player Prefabs")]
    [SerializeField] private GameObject sidekickerPrefab;
    [SerializeField] private GameObject heroPrefab;

    [Header("Scene References")]
    [SerializeField] private Transform   startPoint;
    [SerializeField] private EndArea     endArea;
    [SerializeField] private Transform   placedItemsContainer; // items survive phase switch
    [SerializeField] private PlacementManager placementManager;
    [SerializeField] private FollowCamera followCamera;

    // ── Runtime ───────────────────────────────────────────────────────────────
    private GameObject      _activePlayer;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    private void OnEnable()
    {
        GameEventBus.PlayerDied    += OnPlayerDied;
        GameEventBus.PlayerFinished += OnPlayerFinished;
    }

    private void OnDisable()
    {
        GameEventBus.PlayerDied    -= OnPlayerDied;
        GameEventBus.PlayerFinished -= OnPlayerFinished;
    }

    private void Start() => RestartLevel();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) RestartLevel();
    }

    // ── Level flow ────────────────────────────────────────────────────────────
    private void RestartLevel()
    {
        // Clear placed items
        if (placedItemsContainer != null)
        {
            foreach (Transform child in placedItemsContainer)
                Destroy(child.gameObject);
        }

        endArea?.Reset();
        _phase = Phase.Sidekick;
        placementManager?.SetActive(true);

        SpawnPlayer();
    }

    private void SpawnPlayer()
    {
        if (_activePlayer != null) Destroy(_activePlayer);

        var prefab = _phase == Phase.Sidekick ? sidekickerPrefab : heroPrefab;
        _activePlayer = Instantiate(prefab, startPoint.position, Quaternion.identity);

        followCamera?.SetTarget(_activePlayer.transform);

        if (_phase == Phase.Hero)
            GameManager.Instance?.OnHeroPhaseStarted();

        // Give PlacementManager a live reference to the sidekicker so distance checks work
        if (_phase == Phase.Sidekick)
            placementManager?.SetSidekicker(_activePlayer.transform);
    }

    private void OnPlayerDied() => SpawnPlayer();   // respawn, same phase

    private void OnPlayerFinished()
    {
        if (_phase == Phase.Sidekick)
        {
            Debug.Log("[LevelController] Sidekicker finished — switching to Hero phase.");
            _phase = Phase.Hero;
            placementManager?.SetActive(false);
            SpawnPlayer();
        }
        else
        {
            Debug.Log("[LevelController] Hero finished! Level complete.");
            placementManager?.SetActive(false);
            GameManager.Instance?.OnLevelComplete();
        }
    }

}
