using UnityEngine;

/// <summary>
/// Per-character tuning data. Create one asset for Sidekicker, one for Hero.
/// </summary>
[CreateAssetMenu(menuName = "Sidekickers/Player Stats", fileName = "NewPlayerStats")]
public class PlayerStats : ScriptableObject
{
    [Header("Movement")]
    public float maxHorizontalSpeed = 8f;
    public float horizontalAcceleration = 60f;
    public float frictionDeceleration = 40f;
    public float airFrictionMultiplier = 0.5f;

    [Header("Jump")]
    public float jumpSpeed = 14f;
    public float maxJumpHoldTime = 0.2f;   // How long holding jump keeps upward velocity
    public float coyoteTime = 0.12f;        // Grace period after walking off ledge
    public float gravity = 35f;             // Applied manually; tweak per character
    public float maxFallSpeed = 30f;

    [Header("Ground Detection")]
    public float groundCheckRadius = 0.05f;
    public Vector2 groundCheckOffset = new Vector2(0f, -0.5f);
    public LayerMask groundLayer;
}
