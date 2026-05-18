/// <summary>
/// Any GameObject instantiated from an ItemData.prefab must implement this.
/// </summary>
public interface IPlaceableItem
{
    ItemData ItemData { get; set; }
    void SetRotationIndex(int index);
}
