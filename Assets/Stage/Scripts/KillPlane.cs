using UnityEngine;

/// <summary>
/// Invisible trigger at the bottom of the level.
/// Any player that falls into it dies immediately.
/// </summary>
public class KillPlane : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out _))
        {
            Debug.Log("[KillPlane] Player fell out of bounds.");
            GameEventBus.EmitPlayerDied();
        }
    }
}
