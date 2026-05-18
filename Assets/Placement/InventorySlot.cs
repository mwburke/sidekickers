using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI slot for one item type. Click → triggers placement mode.
/// Shows icon and remaining count.
/// </summary>
public class InventorySlot : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text countLabel;
    [SerializeField] private Button button;

    [Header("Data")]
    [SerializeField] private ItemData itemData;
    [SerializeField] private int      startingCount = 3;

    private int _remaining;

    public ItemData CurrentItem => itemData;
    public int      Remaining   => _remaining;

    public event Action<InventorySlot, ItemData> OnSlotClicked;

    private void Awake()
    {
        _remaining = startingCount;
        Refresh();
        button?.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        if (_remaining <= 0 || itemData == null) return;
        // Clear UI selection so arrow keys aren't captured for button navigation
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        OnSlotClicked?.Invoke(this, itemData);
    }

    /// <summary>Called by PlacementManager after a successful placement.</summary>
    public void ConsumeOne()
    {
        _remaining = Mathf.Max(0, _remaining - 1);
        Refresh();
    }

    /// <summary>Called by PlacementManager when a placed item is deleted and returned.</summary>
    public void ReturnOne()
    {
        _remaining = Mathf.Min(startingCount, _remaining + 1);
        Refresh();
    }

    public bool CanPlace() => _remaining > 0 && itemData != null;

    private void Refresh()
    {
        if (itemIcon   != null) { itemIcon.sprite = itemData?.icon; itemIcon.preserveAspect = true; }
        if (countLabel != null) countLabel.text   = _remaining.ToString();
        if (button     != null) button.interactable = CanPlace();
    }
}
