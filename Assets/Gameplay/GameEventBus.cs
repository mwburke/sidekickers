using System;
using UnityEngine;

/// <summary>
/// Global static event bus. Replaces Godot's SignalBus.
/// Items fire events; players and level controller listen.
/// </summary>
public static class GameEventBus
{
    // Item → Player impulses
    public static event Action<Vector2, float> PlayerBoosted;
    public static event Action<Vector2, float> PlayerSpringed;

    // Player → Level
    public static event Action PlayerDied;
    public static event Action PlayerFinished;

    public static void EmitBoost(Vector2 direction, float velocity)
    {
        Debug.Log($"[GameEventBus] Boost: dir={direction} vel={velocity}");
        PlayerBoosted?.Invoke(direction, velocity);
    }

    public static void EmitSpring(Vector2 direction, float velocity)
    {
        Debug.Log($"[GameEventBus] Spring: dir={direction} vel={velocity}");
        PlayerSpringed?.Invoke(direction, velocity);
    }

    public static void EmitPlayerDied()
    {
        Debug.Log("[GameEventBus] PlayerDied");
        PlayerDied?.Invoke();
    }

    public static void EmitPlayerFinished()
    {
        Debug.Log("[GameEventBus] PlayerFinished");
        PlayerFinished?.Invoke();
    }

    /// <summary>
    /// Call on scene unload / level restart to avoid stale listeners.
    /// </summary>
    public static void ClearAll()
    {
        PlayerBoosted = null;
        PlayerSpringed = null;
        PlayerDied = null;
        PlayerFinished = null;
    }
}
