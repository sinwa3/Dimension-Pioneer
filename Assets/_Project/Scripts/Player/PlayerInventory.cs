using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

    private int _stackBonus;

    public void SetStackBonus(int bonus)
    {
        if (_stackBonus == bonus) return;
        _stackBonus = Mathf.Max(0, bonus);
        OnInventoryChanged?.Invoke();
    }

    public int Columns => _slots.GetLength(0);
    public int Rows => _slots.GetLength(1);
    public event Action OnInventoryChanged;
    public event Action OnCapacityExceeded;
    public int TotalQuantity { get; private set; }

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
                && slot.Quantity < slot.Item.MaxStackSize + _stackBonus)) return true;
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

                int added = Mathf.Clamp(slot.Item.MaxStackSize + _stackBonus - slot.Quantity, 0, remaining);
                slot.Quantity += added;
                remaining -= added;
            }
        }

        return remaining;
    }

    /// <summary> CDX : 모든 슬롯을 식별 ID별로 합산하고 한 번에 비운다 </summary>
    public bool TryTakeAllForSale(out IReadOnlyDictionary<string, long> quantities)
    {
        return TryTakeForSale(TotalQuantity, out quantities);
    }

    /// <summary> CDX : 지정 수량까지 슬롯에서 꺼내고 실제 판매 수량을 식별 ID별로 합산한다 </summary>
    public bool TryTakeForSale(int maxQuantity, out IReadOnlyDictionary<string, long> quantities)
    {
        quantities = null;
        if (TotalQuantity == 0 || maxQuantity <= 0)
        {
            return false;
        }

        foreach (Slot slot in _slots)
        {
            if (slot.Quantity == 0)
            {
                continue;
            }

            if (slot.Item == null || string.IsNullOrWhiteSpace(slot.Item.ItemId))
            {
                Debug.LogWarning("식별 ID가 없는 아이템이 있어 판매를 보류합니다.", this);
                return false;
            }
        }

        Dictionary<string, long> totals = new(StringComparer.Ordinal);
        int remaining = Math.Min(maxQuantity, TotalQuantity);
        int saleQuantity = remaining;
        for (int row = 0; row < Rows && remaining > 0; row++)
        {
            for (int column = 0; column < Columns && remaining > 0; column++)
            {
                ref Slot slot = ref _slots[column, row];
                if (slot.Quantity == 0)
                {
                    continue;
                }

                int sold = Math.Min(remaining, slot.Quantity);
                string itemId = slot.Item.ItemId;
                totals.TryGetValue(itemId, out long previous);
                totals[itemId] = previous + sold;
                remaining -= sold;
                slot.Quantity -= sold;
                if (slot.Quantity == 0)
                {
                    slot = default;
                }
            }
        }

        quantities = new ReadOnlyDictionary<string, long>(totals);
        TotalQuantity -= saleQuantity;
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary> CDX : 지정한 슬롯에서 아이템을 꺼낸다 </summary>
    public bool TryTakeStack(int column, int row, InventoryItem expectedItem, int expectedQuantity)
    {
        return TryTakeStack(column, row, expectedItem, expectedQuantity, expectedQuantity);
    }

    /// <summary> CDX : 확인한 슬롯이 그대로면 입력 수량만 꺼낸다 </summary>
    public bool TryTakeStack(int column, int row, InventoryItem expectedItem, int expectedQuantity, int amount)
    {
        if (expectedItem == null || amount <= 0 || amount > expectedQuantity || GetItem(column, row) != expectedItem
            || GetQuantity(column, row) != expectedQuantity)
        {
            return false;
        }

        ref Slot slot = ref _slots[column, row];
        slot.Quantity -= amount;
        if (slot.Quantity == 0)
        {
            slot = default;
        }
        TotalQuantity -= amount;
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary> CDX : 지정한 슬롯에서 아이템 하나를 꺼낸다 </summary>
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

    /// <summary> GYH : 물건이 든 칸을 저장 칸에 적는다 </summary>
    public void Export(PlayerSaveData saveData)
    {
        if (saveData == null)
        {
            CPrint.Error("[PlayerInventory] 적을 저장 칸이 null입니다.");
            return;
        }

        saveData.Inventory = new List<InventorySlotSaveData>();

        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                Slot slot = _slots[column, row];

                if (slot.Item == null)
                {
                    continue;
                }

                saveData.Inventory.Add(new InventorySlotSaveData
                {
                    ItemId = slot.Item.ItemId,
                    Quantity = slot.Quantity,
                    Column = column,
                    Row = row
                });
            }
        }
    }

    /// <summary> GYH : 가방을 비우고 저장된 칸을 같은 자리에 채운다 </summary>
    public void Import(PlayerSaveData saveData)
    {
        Array.Clear(_slots, 0, _slots.Length);
        TotalQuantity = 0;

        if (saveData == null)
        {
            CPrint.Error("[PlayerInventory] 불러올 저장 칸이 null입니다.");
        }
        else if (saveData.Inventory != null)
        {
            foreach (InventorySlotSaveData saved in saveData.Inventory)
            {
                ImportSlot(saved);
            }
        }

        OnInventoryChanged?.Invoke();
    }

    /// <summary> GYH : 저장된 칸 하나를 가방에 채운다 </summary>
    private void ImportSlot(InventorySlotSaveData saved)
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

        // 강화보다 먼저 불릴 수 있어 칸부터 늘림
        TryExpand(Mathf.Max(Columns, saved.Column + 1), Mathf.Max(Rows, saved.Row + 1));

        // 묶음 강화 전일 수 있어 개수 상한 검사 X
        _slots[saved.Column, saved.Row] = new Slot { Item = item, Quantity = saved.Quantity };
        TotalQuantity += saved.Quantity;
    }

    /// <summary> CDX : 좌표가 인벤토리 범위 안인지 확인한다 </summary>
    private bool IsValidSlot(int column, int row)
    {
        return column >= 0 && column < Columns && row >= 0 && row < Rows;
    }
}
