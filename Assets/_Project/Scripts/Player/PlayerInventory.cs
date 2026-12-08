using System;
using UnityEngine;

/// <summary> CDX : 플레이어의 아이템을 열과 행 좌표로 보관한다 </summary>
[DisallowMultipleComponent]
public sealed class PlayerInventory : MonoBehaviour
{
    private struct Slot
    {
        public InventoryItem Item;
        public int Quantity;
    }

    private Slot[,] _slots = new Slot[2, 1];

    public int Columns => _slots.GetLength(0);
    public int Rows => _slots.GetLength(1);
    public event Action OnInventoryChanged;
    public event Action OnCapacityExceeded;
    public long TotalQuantity { get; private set; }

    /// <summary> CDX : 점유 슬롯은 해당 아이템 상한을, 빈 슬롯은 기본 상한을 적용한다 </summary>
    public long GetCapacity()
    {
        long capacity = 0;
        foreach (Slot slot in _slots)
        {
            capacity += slot.Item != null ? slot.Item.MaxStackSize : InventoryItem.DefaultMaxStackSize;
        }

        return capacity;
    }

    /// <summary> CDX : 슬롯의 아이템을 조회하며 빈 칸이나 범위 밖이면 null을 반환한다 </summary>
    public InventoryItem GetItem(int column, int row)
    {
        return IsValidSlot(column, row) ? _slots[column, row].Item : null;
    }

    /// <summary> CDX : 슬롯에 적재된 개수를 반환한다 </summary>
    public int GetQuantity(int column, int row)
    {
        return IsValidSlot(column, row) ? _slots[column, row].Quantity : 0;
    }

    /// <summary> CDX : 위쪽 행부터 빈 슬롯을 찾아 아이템 하나를 넣는다 </summary>
    public bool TryAddItem(InventoryItem item)
    {
        return AddItems(item, 1) == 1;
    }

    /// <summary> CDX : 기존 묶음과 빈 슬롯 순서로 채우고 실제로 저장한 수량을 반환한다 </summary>
    public int AddItems(InventoryItem item, int quantity)
    {
        if (item == null || quantity <= 0)
        {
            return 0;
        }

        int remaining = FillSlots(item, quantity, false);
        remaining = FillSlots(item, remaining, true);
        int stored = quantity - remaining;
        if (stored > 0)
        {
            TotalQuantity += stored;
            OnInventoryChanged?.Invoke();
        }

        if (remaining > 0)
        {
            OnCapacityExceeded?.Invoke();
        }

        return stored;
    }

    /// <summary> CDX : 기존 묶음 또는 빈 슬롯에 나누어 담고 남은 수량을 반환한다 </summary>
    private int FillSlots(InventoryItem item, int remaining, bool fillEmpty)
    {
        for (int row = 0; row < Rows && remaining > 0; row++)
        {
            for (int column = 0; column < Columns && remaining > 0; column++)
            {
                ref Slot slot = ref _slots[column, row];
                if (fillEmpty ? slot.Item != null : !item.CanStackWith(slot.Item))
                {
                    continue;
                }

                if (fillEmpty)
                {
                    slot.Item = item;
                }

                int added = Mathf.Clamp(slot.Item.MaxStackSize - slot.Quantity, 0, remaining);
                slot.Quantity += added;
                remaining -= added;
            }
        }

        return remaining;
    }

    /// <summary> CDX : 지정한 슬롯에서 아이템을 꺼낸다 </summary>
    public bool TryRemoveItem(int column, int row, out InventoryItem item)
    {
        item = GetItem(column, row);
        if (item == null)
        {
            return false;
        }

        ref Slot slot = ref _slots[column, row];
        slot.Quantity--;
        TotalQuantity--;
        if (slot.Quantity == 0)
        {
            slot = default;
        }
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary> CDX : 기존 슬롯 좌표를 보존하며 지정한 열과 행까지 확장한다 </summary>
    public bool TryExpand(int columns, int rows)
    {
        if (columns < Columns || rows < Rows || (long)columns * rows > int.MaxValue)
        {
            return false;
        }

        if (columns == Columns && rows == Rows)
        {
            return true;
        }

        Slot[,] expanded = new Slot[columns, rows];
        for (int column = 0; column < Columns; column++)
        {
            for (int row = 0; row < Rows; row++)
            {
                expanded[column, row] = _slots[column, row];
            }
        }

        _slots = expanded;
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary> CDX : 좌표가 인벤토리 범위 안인지 확인한다 </summary>
    private bool IsValidSlot(int column, int row)
    {
        return column >= 0 && column < Columns && row >= 0 && row < Rows;
    }
}
