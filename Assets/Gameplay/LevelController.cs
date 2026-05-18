using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the two-phase level loop:
///   Sidekick phase → places items → reaches end
///   Hero phase     → uses placed items → reaches end
///
/// Placed items live in PlacedItemsContainer and persist between phases.
/// </summary>
public class LevelController : MonoBehaviour
{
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

    [Header("UI")]
    [SerializeField] private Text timerLabel; // replace with TMP_Text if using TextMeshPro

    // ── Runtime ───────────────────────────────────────────────────────────────
    private GameObject      _activePlayer;
    private float           _levelTime;
    private bool            _timing;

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
        if (_timing) _levelTime += Time.deltaTime;
        UpdateTimerUI();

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

        _levelTime = 0f;
        _timing    = true;

        SpawnPlayer();
    }

    private void SpawnPlayer()
    {
        if (_activePlayer != null) Destroy(_activePlayer);

        var prefab = _phase == Phase.Sidekick ? sidekickerPrefab : heroPrefab;
        _activePlayer = Instantiate(prefab, startPoint.position, Quaternion.identity);

        followCamera?.SetTarget(_activePlayer.transform);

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
            _levelTime = 0f;   // reset timer for hero run
            SpawnPlayer();
        }
        else
        {
            Debug.Log("[LevelController] Hero finished! Level complete.");
            _timing = false;
            // TODO: show win screen / score
        }
    }

    // ── UI ────────────────────────────────────────────────────────────────────
    private void UpdateTimerUI()
    {
        if (timerLabel != null)
            timerLabel.text = _levelTime.ToString("0.000");
    }
}
