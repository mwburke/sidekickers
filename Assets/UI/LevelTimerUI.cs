using TMPro;
using UnityEngine;

/// <summary>
/// Reads HeroTime from GameManager each frame and formats it.
/// Shows "--:--.---" during sidekicker phase.
/// </summary>
public class LevelTimerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    private bool _heroPhase;

    private void Awake()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        SetSidekickerPhase();
    }

    public void SetSidekickerPhase() { _heroPhase = false; if (label) label.text = "--:--.---"; }
    public void SetHeroPhase()       { _heroPhase = true; }

    private void LateUpdate()
    {
        if (!_heroPhase || label == null || GameManager.Instance == null) return;
        if (GameManager.Instance.State == GameManager.GameState.Complete) return; // frozen at finish
        float t = GameManager.Instance.HeroTime;
        int   m = (int)(t / 60f);
        float s = t % 60f;
        label.text = $"{m}:{s:00.000}";
    }
}
