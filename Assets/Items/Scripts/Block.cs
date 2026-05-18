using UnityEngine;

/// <summary>
/// Placed solid block. Does not activate — it's a static surface.
/// Implements IPlaceableItem so PlacementManager can track its ItemData
/// (needed for right-click refund and any future block-specific behaviour).
/// </summary>
public class Block : MonoBehaviour, IPlaceableItem
{
    public ItemData ItemData       { get; set; }
    public void SetRotationIndex(int index) { /* blocks are rotationally symmetric */ }
}
