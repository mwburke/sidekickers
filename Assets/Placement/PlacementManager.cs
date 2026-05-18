using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;

/// <summary>
/// Manages item placement during the Sidekicker phase.
/// Click to place, R / right-click to rotate, Escape to cancel.
/// Items snap to tilemap grid and must satisfy adjacency rules.
/// Port of Godot PlacementManager.cs.
/// </summary>
public class PlacementManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Tilemap        groundTilemap;
    [SerializeField] private Transform      placedItemsContainer;
    [SerializeField] private Transform      sidekickerTransform;   // for distance check
    [SerializeField] private InventoryUI    inventoryUI;           // for returning deleted items

    [Header("Settings")]
    [SerializeField] private int   maxPlacedItems       = 10;
    [SerializeField] private float maxPlacementDistance = 8f;       // world units from sidekicker

    [Header("UI")]
    [SerializeField] private TMP_Text globalCountLabel;

    // ── Runtime ───────────────────────────────────────────────────────────────
    private ItemData      _currentItem;
    private InventorySlot _selectedSlot;
    private GameObject    _preview;
    private int           _rotationIndex;
    private int           _placedCount;
    private bool          _active;          // only true during sidekick phase

    public int PlacedCount   => _placedCount;
    public int MaxPlacedItems => maxPlacedItems;

    private static readonly Color GreenGhost = new Color(0f, 1f, 0f, 0.5f);
    private static readonly Color RedGhost   = new Color(1f, 0f, 0f, 0.5f);

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    private void Start() => UpdateCountLabel();

    // ── Public API ────────────────────────────────────────────────────────────
    public void SetActive(bool active)
    {
        _active = active;
        if (!active) ExitPlacementMode();
        UpdateCountLabel();
    }

    private void UpdateCountLabel()
    {
        if (globalCountLabel == null) return;
        int remaining = maxPlacedItems - _placedCount;
        globalCountLabel.text = $"{remaining} / {maxPlacedItems} placements left";
        globalCountLabel.color = remaining == 0 ? new Color(0.9f, 0.3f, 0.3f) : Color.white;
    }

    /// <summary>Called by LevelController after spawning the Sidekicker.</summary>
    public void SetSidekicker(Transform t) => sidekickerTransform = t;

    public void StartPlacement(InventorySlot slot, ItemData item)
    {
        if (!_active || _placedCount >= maxPlacedItems || slot.Remaining <= 0) return;
        _selectedSlot = slot;
        SetCurrentItem(item);
    }

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    private void Update()
    {
        if (!_active) return;

        if (_currentItem == null)
        {
            // Idle mode: right-click deletes a placed item and returns it to inventory
            if (Input.GetMouseButtonDown(1))
                TryDeleteAtMouse();
            return;
        }

        UpdatePreview();
        HandleInput();
    }

    private void UpdatePreview()
    {
        if (_preview == null) return;

        Vector3 worldPos  = GetMouseWorldPos();
        Vector3Int cell   = groundTilemap.WorldToCell(worldPos);
        Vector3 snapped   = groundTilemap.GetCellCenterWorld(cell);
        snapped.z         = 0f;

        // Auto-rotate items that should face away from an adjacent ground tile
        if (_currentItem != null && _currentItem.autoRotateToGround)
            _rotationIndex = GetGroundNormalRotation(cell);

        _preview.transform.position = snapped;
        _preview.transform.rotation = Quaternion.Euler(0f, 0f, _rotationIndex * 90f);

        bool canPlace = CanPlace(cell);
        SetPreviewColor(canPlace ? GreenGhost : RedGhost);
    }

    /// <summary>
    /// Returns the rotation index whose transform.up points away from the
    /// nearest adjacent ground tile (so the item launches / faces outward).
    /// Index → launch direction: 0=Up, 1=Left, 2=Down, 3=Right
    /// Priority: ground below (launch up) > above (down) > left (right) > right (left)
    /// </summary>
    private int GetGroundNormalRotation(Vector3Int cell)
    {
        if (groundTilemap == null) return 0;
        if (groundTilemap.GetTile(cell + Vector3Int.down)  != null) return 0; // launch up
        if (groundTilemap.GetTile(cell + Vector3Int.up)    != null) return 2; // launch down
        if (groundTilemap.GetTile(cell + Vector3Int.left)  != null) return 3; // launch right
        if (groundTilemap.GetTile(cell + Vector3Int.right) != null) return 1; // launch left
        return 0; // fallback: up
    }

    private void HandleInput()
    {
        // Place
        if (Input.GetMouseButtonDown(0))
        {
            Vector3Int cell = groundTilemap.WorldToCell(GetMouseWorldPos());
            if (CanPlace(cell)) Place(cell);
        }

        // Rotate (suppressed when item auto-rotates based on ground adjacency)
        if ((Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.R))
            && (_currentItem == null || !_currentItem.autoRotateToGround))
            RotatePreview();

        // Cancel
        if (Input.GetKeyDown(KeyCode.Escape))
            ExitPlacementMode();
    }

    // ── Placement validation ──────────────────────────────────────────────────
    private bool CanPlace(Vector3Int cell)
    {
        // Must be empty
        if (groundTilemap.GetTile(cell) != null) return false;

        // Must not already have an item there
        if (IsOccupied(cell)) return false;

        // Adjacency constraints
        if (!HasRequiredAdjacency(cell)) return false;

        // Distance from sidekicker
        if (sidekickerTransform != null)
        {
            Vector3 worldCenter = groundTilemap.GetCellCenterWorld(cell);
            if (Vector3.Distance(sidekickerTransform.position, worldCenter) > maxPlacementDistance)
                return false;
        }

        return true;
    }

    private bool IsOccupied(Vector3Int cell)
    {
        if (placedItemsContainer == null) return false;
        foreach (Transform child in placedItemsContainer)
        {
            if (child.gameObject == _preview) continue;
            Vector3Int childCell = groundTilemap.WorldToCell(child.position);
            if (childCell == cell) return true;
        }
        return false;
    }

    private bool HasRequiredAdjacency(Vector3Int cell)
    {
        if (_currentItem.requiredSideGroups == null) return true;

        foreach (var group in _currentItem.requiredSideGroups)
        {
            bool groupSatisfied = false;
            foreach (var side in group)
            {
                int rotatedSide = ((int)side + _rotationIndex) % 4;
                Vector3Int offset = rotatedSide switch
                {
                    0 => Vector3Int.up,
                    1 => Vector3Int.right,
                    2 => Vector3Int.down,
                    3 => Vector3Int.left,
                    _ => Vector3Int.zero
                };
                if (groundTilemap.GetTile(cell + offset) != null)
                {
                    groupSatisfied = true;
                    break;
                }
            }
            if (!groupSatisfied) return false;
        }
        return true;
    }

    // ── Placement ─────────────────────────────────────────────────────────────
    private void Place(Vector3Int cell)
    {
        if (_selectedSlot?.CurrentItem?.prefab == null) return;

        Vector3 worldPos  = groundTilemap.GetCellCenterWorld(cell);
        worldPos.z        = 0f;

        GameObject placed = Instantiate(
            _selectedSlot.CurrentItem.prefab,
            worldPos,
            Quaternion.Euler(0f, 0f, _rotationIndex * 90f),
            placedItemsContainer
        );

        if (placed.TryGetComponent<IPlaceableItem>(out var placeable))
        {
            placeable.ItemData = _selectedSlot.CurrentItem;
            placeable.SetRotationIndex(_rotationIndex);
        }

        // Solid (non-trigger) items must be on the Ground layer so the
        // player's OverlapCircle ground-check can detect them as a surface.
        if (placed.TryGetComponent<Collider2D>(out var col) && !col.isTrigger)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) placed.layer = groundLayer;
        }

        _placedCount++;
        _selectedSlot.ConsumeOne();
        UpdateCountLabel();
        ExitPlacementMode();
    }

    // ── Delete placed item ────────────────────────────────────────────────────
    /// <summary>
    /// Right-click in idle mode: find a placed item under the cursor,
    /// destroy it, refund its slot, and decrement the global count.
    /// </summary>
    private void TryDeleteAtMouse()
    {
        if (placedItemsContainer == null) return;

        Vector3 mouseWorld = GetMouseWorldPos();

        // Walk placed items and pick the closest one within half a tile (0.5 wu)
        Transform best      = null;
        float     bestDist  = 0.5f;
        foreach (Transform child in placedItemsContainer)
        {
            float d = Vector2.Distance(child.position, mouseWorld);
            if (d < bestDist) { bestDist = d; best = child; }
        }

        if (best == null) return;

        // Resolve the ItemData from the placed object
        ItemData itemData = null;
        if (best.TryGetComponent<IPlaceableItem>(out var placeable))
            itemData = placeable.ItemData;

        Destroy(best.gameObject);
        _placedCount = Mathf.Max(0, _placedCount - 1);
        UpdateCountLabel();

        // Return to the matching inventory slot
        if (itemData != null && inventoryUI != null)
        {
            var slot = inventoryUI.FindSlotForItem(itemData);
            slot?.ReturnOne();
        }

        Debug.Log($"[PlacementManager] Deleted placed item: {itemData?.displayName ?? "unknown"}");
    }

    // ── Rotation ──────────────────────────────────────────────────────────────
    private void RotatePreview()
    {
        if (_currentItem == null) return;
        var allowed = _currentItem.AllowedRotations;
        int idx     = System.Array.IndexOf(allowed, _rotationIndex);
        idx              = (idx + 1) % allowed.Length;
        _rotationIndex   = allowed[idx];
    }

    // ── Preview management ────────────────────────────────────────────────────
    private void SetCurrentItem(ItemData item)
    {
        ClearPreview();
        _currentItem   = item;
        var allowed    = item.AllowedRotations;
        _rotationIndex = allowed.Length > 0 ? allowed[0] : 0;

        if (item.prefab != null)
        {
            _preview = Instantiate(item.prefab);
            _preview.transform.SetParent(null);
            SetPreviewColor(GreenGhost);
            DisablePreviewColliders();
        }
    }

    private void ExitPlacementMode()
    {
        ClearPreview();
        _currentItem  = null;
        _selectedSlot = null;
    }

    private void ClearPreview()
    {
        if (_preview != null) Destroy(_preview);
        _preview = null;
    }

    private void SetPreviewColor(Color c)
    {
        foreach (var sr in _preview.GetComponentsInChildren<SpriteRenderer>())
            sr.color = c;
    }

    private void DisablePreviewColliders()
    {
        foreach (var col in _preview.GetComponentsInChildren<Collider2D>())
            col.enabled = false;
    }

    // ── Utility ───────────────────────────────────────────────────────────────
    private static Vector3 GetMouseWorldPos()
    {
        var ray = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        ray.z   = 0f;
        return ray;
    }
}
