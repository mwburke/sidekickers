using System.Collections;
using UnityEngine;

/// <summary>
/// One-hit-kill with a brief invincibility/blink shield after a spring bounce.
/// Port of Godot PlayerHealth.cs.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float shieldDuration = 0.5f;
    [SerializeField] private int   blinkCount     = 4;
    [SerializeField] private SpriteRenderer shieldVisual; // assign a shield sprite child, optional

    private PlayerController _controller;
    private bool _shieldActive;

    private void Awake() => _controller = GetComponent<PlayerController>();

    private void OnEnable()  => GameEventBus.PlayerSpringed += OnSpringed;
    private void OnDisable() => GameEventBus.PlayerSpringed -= OnSpringed;

    // Springs grant a brief shield (same as Godot design)
    private void OnSpringed(Vector2 dir, float vel) => ActivateShield();

    public void TakeDamage(bool ignoreShield = false)
    {
        if (_shieldActive && !ignoreShield)
        {
            ActivateShield(); // re-arm shield on blocked hit
            return;
        }
        _controller.Die();
    }

    private void ActivateShield()
    {
        StopAllCoroutines();
        _shieldActive = true;
        if (shieldVisual) shieldVisual.enabled = true;
        StartCoroutine(ShieldRoutine());
    }

    private IEnumerator ShieldRoutine()
    {
        float blinkInterval = shieldDuration / (blinkCount * 2f);
        float elapsed       = 0f;

        while (elapsed < shieldDuration)
        {
            elapsed += blinkInterval;
            if (shieldVisual) shieldVisual.enabled = !shieldVisual.enabled;
            yield return new WaitForSeconds(blinkInterval);
        }

        _shieldActive = false;
        if (shieldVisual) shieldVisual.enabled = false;
    }
}
