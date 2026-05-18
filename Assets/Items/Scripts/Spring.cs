using UnityEngine;

/// <summary>
/// Vertical (or directional) spring launch. Direction is transform.up (rotated by placement).
/// Port of Godot Spring.cs.
/// </summary>
public class Spring : Powerup
{
    [SerializeField] private float springAmount = 20f;

    protected void Awake() { isReusable = true; }

    protected override void Activate()
    {
        Vector2 direction = transform.up;
        GameEventBus.EmitSpring(direction, springAmount);
        Debug.Log($"[Spring] Activated: dir={direction} amount={springAmount}");
    }
}
