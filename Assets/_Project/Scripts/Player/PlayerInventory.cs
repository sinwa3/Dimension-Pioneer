using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

/// <summary> CDX : 플레이어의 아이템을 열과 행 좌표로 보관한다 </summary>
[DisallowMultipleComponent]
public sealed class PlayerInventory : ItemContainer
{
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
        NotifyChanged();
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
        NotifyChanged();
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
        NotifyChanged();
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

        saveData.Inventory = ExportSlots();
    }

    /// <summary> GYH : 가방을 비우고 저장된 칸을 같은 자리에 채운다 </summary>
    public void Import(PlayerSaveData saveData)
    {
        ClearSlots();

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

        NotifyChanged();
    }

}
