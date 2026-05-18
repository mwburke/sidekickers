using UnityEngine;

/// <summary>
/// Trigger collider placed on spike tiles.
/// Deals damage to any player that touches it.
/// </summary>
public class SpikeZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerHealth>(out var health))
        {
            health.TakeDamage(ignoreShield: true);
        }
    }
}
