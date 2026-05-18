using UnityEngine;

/// <summary>
/// ScriptableObject describing a placeable item type.
/// Create assets via: Assets → Create → Sidekickers → Item Data
/// </summary>
[CreateAssetMenu(menuName = "Sidekickers/Item Data", fileName = "NewItemData")]
public class ItemData : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "";
    public Sprite icon;

    [Header("Placement")]
    public GameObject prefab;

    /// <summary>
    /// Allowed rotation steps. 0=0°, 1=90°, 2=180°, 3=270°.
    /// Empty = all rotations allowed.
    /// </summary>
    public int[] allowedRotations = new int[0];

    /// <summary>
    /// Adjacency constraint groups (AND between groups, OR within group).
    /// Each inner array is a group; at least one side in the group must
    /// have a tile neighbour for placement to be valid.
    /// 0=Top, 1=Right, 2=Bottom, 3=Left
    /// </summary>
    public Side[][] requiredSideGroups = new Side[0][];

    /// <summary>
    /// If true, placement auto-rotates so this item faces away from the
    /// nearest adjacent ground tile. Used by springs so their launch
    /// direction is always away from the surface they're mounted on.
    /// Manual rotation (R) is suppressed when this is enabled.
    /// </summary>
    public bool autoRotateToGround = false;

    public int[] AllowedRotations => (allowedRotations == null || allowedRotations.Length == 0)
        ? new[] { 0, 1, 2, 3 }
        : allowedRotations;
}

public enum Side { Top = 0, Right = 1, Bottom = 2, Left = 3 }
