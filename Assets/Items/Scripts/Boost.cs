using UnityEngine;

/// <summary>
/// Horizontal directional boost. Direction is transform.right (rotated by placement).
/// Port of Godot Boost.cs.
/// </summary>
public class Boost : Powerup
{
    [SerializeField] private float boostAmount = 20f;

    private void Awake() => isReusable = true;

    protected override void Activate()
    {
        Vector2 direction = transform.right;
        GameEventBus.EmitBoost(direction, boostAmount);
        Debug.Log($"[Boost] Activated: dir={direction} amount={boostAmount}");
    }
}
