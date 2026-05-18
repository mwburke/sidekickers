using UnityEngine;

/// <summary>
/// Static, designer-authored data for a single level. One asset per level.
///
/// Times are for the HERO PHASE only (the run). The Sidekicker planning
/// phase is not graded.
///
/// Star thresholds are <= comparisons: time &lt;= threeStarTime → 3 stars.
/// </summary>
[CreateAssetMenu(fileName = "Level_New", menuName = "Sidekickers/Level Data", order = 0)]
public class LevelData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Stable unique key used by save data + unlock requirements. Never rename after release.")]
    [SerializeField] private string id = "level_id";

    [Tooltip("Human-readable name shown in UI.")]
    [SerializeField] private string displayName = "Untitled Level";

    [Tooltip("Name of the Unity scene to load. Must be in Build Settings.")]
    [SerializeField] private string sceneName = "SampleScene";

    [Header("Star thresholds (seconds, Hero run only)")]
    [Tooltip("Beat this time to earn 3 stars.")]
    [SerializeField] private float threeStarTime = 15f;

    [Tooltip("Beat this time to earn 2 stars.")]
    [SerializeField] private float twoStarTime = 25f;

    [Tooltip("Beat this time to earn 1 star (i.e. any completion under this).")]
    [SerializeField] private float oneStarTime = 60f;

    [Header("Progression")]
    [Tooltip("IDs of levels that must be completed before this one unlocks. Empty = always unlocked.")]
    [SerializeField] private string[] unlockRequirements;

    // ── Public read ──────────────────────────────────────────────────────────
    public string  Id                  => id;
    public string  DisplayName         => displayName;
    public string  SceneName           => sceneName;
    public float   ThreeStarTime       => threeStarTime;
    public float   TwoStarTime         => twoStarTime;
    public float   OneStarTime         => oneStarTime;
    public string[] UnlockRequirements => unlockRequirements ?? System.Array.Empty<string>();

    /// <summary>Returns 0-3 stars earned for the given finish time.</summary>
    public int ComputeStars(float finishTime)
    {
        if (finishTime <= threeStarTime) return 3;
        if (finishTime <= twoStarTime)   return 2;
        if (finishTime <= oneStarTime)   return 1;
        return 0;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Enforce that thresholds form a sensible ladder.
        if (twoStarTime   < threeStarTime) twoStarTime   = threeStarTime;
        if (oneStarTime   < twoStarTime)   oneStarTime   = twoStarTime;
        if (string.IsNullOrEmpty(id))      id            = name.ToLowerInvariant();
    }
#endif
}
