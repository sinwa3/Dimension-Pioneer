using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary> CDX : 가방과 보관함이 공유하는 슬롯, 적재 한도와 저장 형식 </summary>
public abstract class ItemContainer : MonoBehaviour
{
    protected struct Slot
    {
        public InventoryItem Item;
        public int Quantity;
    }

    protected Slot[,] _slots = new Slot[2, 1];

    private int _stackBonus;

    public int Limit(InventoryItem item) => item.MaxStackSize + _stackBonus;
    internal void NotifyChanged() => OnInventoryChanged?.Invoke();

    internal void Write(Vector2Int cell, InventoryItem item, int quantity)
    {
        ref Slot slot = ref _slots[cell.x, cell.y];
        TotalQuantity += quantity - slot.Quantity;
        slot = quantity > 0 ? new Slot { Item = item, Quantity = quantity } : default;
    }


    protected void ClearSlots()
    {
        Array.Clear(_slots, 0, _slots.Length);
        TotalQuantity = 0;
    }


    public void SetStackBonus(int bonus)
    {
        if (_stackBonus == bonus) return;
        _stackBonus = Mathf.Max(0, bonus);
        NotifyChanged();
    }

    public int Columns => _slots.GetLength(0);
    public int Rows => _slots.GetLength(1);
    public event Action OnInventoryChanged;
    public event Action OnCapacityExceeded;
    public int TotalQuantity { get; protected set; }

    /// <summary> CDX : 점유 슬롯은 해당 아이템 상한을, 빈 슬롯은 기본 상한을 적용한다 </summary>
    public int GetCapacity()
    {
        int capacity = 0;
        foreach (Slot slot in _slots)
        {
            capacity += (slot.Item != null ? slot.Item.MaxStackSize : InventoryItem.DefaultMaxStackSize) + _stackBonus;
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

    /// <summary> CDX : 빈 슬롯 또는 같은 식별 ID의 묶음에 한 개 이상 적재할 수 있는지 확인한다 </summary>
    public bool CanStore(InventoryItem item)
    {
        if (item == null) return false;
        foreach (Slot slot in _slots)
        {
            if (slot.Item == null || (item.CanStackWith(slot.Item)
                && slot.Quantity < Limit(slot.Item))) return true;
        }

        return false;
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
            NotifyChanged();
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

                int added = Mathf.Clamp(Limit(slot.Item) - slot.Quantity, 0, remaining);
                slot.Quantity += added;
                remaining -= added;
            }
        }

        return remaining;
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
        NotifyChanged();
        return true;
    }

    /// <summary> GYH : 물건이 든 칸을 저장 칸에 적는다 </summary>
    public List<InventorySlotSaveData> ExportSlots()
    {
        var slots = new List<InventorySlotSaveData>();
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                Slot slot = _slots[column, row];

                if (slot.Item == null)
                {
                    continue;
                }

                slots.Add(new InventorySlotSaveData
                {
                    ItemId = slot.Item.ItemId,
                    Quantity = slot.Quantity,
                    Column = column,
                    Row = row
                });
            }
        }
        return slots;
    }

    /// <summary> GYH : 저장된 칸 하나를 가방에 채운다 </summary>
    protected void ImportSlot(InventorySlotSaveData saved)
    {
        if (saved == null)
        {
            return;
        }

        if (saved.Column < 0 || saved.Row < 0 || saved.Quantity <= 0)
        {
            CPrint.Error($"[PlayerInventory] 잘못된 칸을 건너뜁니다. ({saved.Column}, {saved.Row}) {saved.Quantity}개");
            return;
        }

        InventoryItem item = Managers.Resource.Load<InventoryItem>(saved.ItemId);

        if (item == null)
        {
            CPrint.Error($"[PlayerInventory] 아이템을 찾지 못해 {saved.Quantity}개를 버립니다. ID: {saved.ItemId}");
            return;
        }

        if (_slots.GetLength(0) > saved.Column && _slots.GetLength(1) > saved.Row && _slots[saved.Column, saved.Row].Item != null) return;

        // 강화보다 먼저 불릴 수 있어 칸부터 늘림
        TryExpand(Mathf.Max(Columns, saved.Column + 1), Mathf.Max(Rows, saved.Row + 1));

        // 묶음 강화 전일 수 있어 개수 상한 검사 X
        _slots[saved.Column, saved.Row] = new Slot { Item = item, Quantity = saved.Quantity };
        TotalQuantity += saved.Quantity;
    }

    /// <summary> CDX : 좌표가 인벤토리 범위 안인지 확인한다 </summary>
    internal bool IsValidSlot(int column, int row)
    {
        return column >= 0 && column < Columns && row >= 0 && row < Rows;
    }
}
