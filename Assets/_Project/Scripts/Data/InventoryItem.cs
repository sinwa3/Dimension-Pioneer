using UnityEngine;

/// <summary> CDX : 인벤토리 한 칸에 보관할 아이템의 표시 정보를 제공한다 </summary>
[CreateAssetMenu(menuName = "Dimension Pioneer/Inventory Item")]
public sealed class InventoryItem : ScriptableObject
{
    public const int DefaultMaxStackSize = 5;
    [SerializeField, Tooltip("슬롯에 표시할 아이콘")]
    private Sprite _icon;

    [SerializeField, Tooltip("같은 종류의 아이템이 공유하는 식별 ID")]
    private string _itemId;

    [SerializeField, Min(1), Tooltip("한 슬롯에 적재할 수 있는 최대 수량")]
    private int _maxStackSize = DefaultMaxStackSize;

    public Sprite Icon => _icon;
    public string ItemId => _itemId;
    public int MaxStackSize => Mathf.Max(1, _maxStackSize);

    /// <summary> CDX : ID가 없는 기존 에셋은 같은 에셋 인스턴스끼리만 묶는다 </summary>
    public bool CanStackWith(InventoryItem other)
    {
        return other == this || (other != null && !string.IsNullOrEmpty(_itemId) && _itemId == other.ItemId);
    }
}
