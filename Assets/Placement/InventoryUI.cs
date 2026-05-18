using UnityEngine;

/// <summary>
/// Parent UI panel that holds all InventorySlots.
/// Connects slot click events to the PlacementManager.
/// Only visible during the Sidekicker phase.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [SerializeField] private PlacementManager placementManager;

    private InventorySlot[] _slots;

    private void Awake()
    {
        _slots = GetComponentsInChildren<InventorySlot>();
        foreach (var slot in _slots)
            slot.OnSlotClicked += OnSlotClicked;
    }

    private void OnDestroy()
    {
        foreach (var slot in _slots)
            slot.OnSlotClicked -= OnSlotClicked;
    }

    private void OnSlotClicked(InventorySlot slot, ItemData item)
    {
        placementManager?.StartPlacement(slot, item);
    }

    /// <summary>Show/hide the inventory panel.</summary>
    public void SetVisible(bool visible) => gameObject.SetActive(visible);

    /// <summary>Returns the first slot whose ItemData matches, or null.</summary>
    public InventorySlot FindSlotForItem(ItemData item)
    {
        foreach (var slot in _slots)
            if (slot.CurrentItem == item) return slot;
        return null;
    }
}
