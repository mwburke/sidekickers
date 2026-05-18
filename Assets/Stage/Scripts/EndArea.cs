using UnityEngine;

/// <summary>
/// Goal zone. First pass = sidekicker finish; second pass = hero finish.
/// Emits PlayerFinished via GameEventBus on each valid entry.
/// </summary>
public class EndArea : MonoBehaviour
{
    private bool _sidekickerCompleted;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerController>(out _)) return;

        if (!_sidekickerCompleted)
        {
            Debug.Log("[EndArea] Sidekicker finished!");
            _sidekickerCompleted = true;
        }
        else
        {
            Debug.Log("[EndArea] Hero finished!");
        }

        GameEventBus.EmitPlayerFinished();
    }

    /// <summary>Reset for full level restart.</summary>
    public void Reset() => _sidekickerCompleted = false;
}
