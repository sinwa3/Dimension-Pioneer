using UnityEngine;

/// <summary> CDX : 이동 가능한 수량을 먼저 확인하고 양쪽 변경을 마친 뒤 한 번씩 알린다 </summary>
public static class ItemTransferService
{
    public static bool TryFindEmpty(ItemContainer owner, out Vector2Int cell)
    {
        for (int y = 0; y < owner.Rows; y++)
        {
            for (int x = 0; x < owner.Columns; x++)
            {
                if (owner.GetItem(x, y) != null) continue;
                cell = new Vector2Int(x, y);
                return true;
            }
        }
        cell = default;
        return false;
    }

    // 채집이나 판매로 원본이 바뀌었으면 이전 선택으로 분할하지 않는다.
    public static bool TrySplit(ItemContainer owner, Vector2Int from, InventoryItem item, int count, int amount)
    {
        if (owner == null || item == null || amount < 1 || amount >= count || amount > owner.Limit(item)
            || owner.GetItem(from.x, from.y) != item || owner.GetQuantity(from.x, from.y) != count
            || !TryFindEmpty(owner, out Vector2Int target)) return false;

        owner.Write(from, item, count - amount);
        owner.Write(target, item, amount);
        owner.NotifyChanged();
        return true;
    }

    public static bool Transfer(ItemContainer source, Vector2Int from, ItemContainer target, Vector2Int to)
    {
        if (!source.IsValidSlot(from.x, from.y) || !target.IsValidSlot(to.x, to.y) ||
            (source == target && from == to)) return false;

        InventoryItem item = source.GetItem(from.x, from.y);
        if (item == null) return false;
        InventoryItem other = target.GetItem(to.x, to.y);
        int count = source.GetQuantity(from.x, from.y);
        int existing = target.GetQuantity(to.x, to.y);
        if (other != null && !item.CanStackWith(other))
        {
            if (count > target.Limit(item) || existing > source.Limit(other)) return false;
            target.Write(to, item, count);
            source.Write(from, other, existing);
        }
        else if (Move(source, from, target, to) == 0) return false;
        source.NotifyChanged();
        if (target != source) target.NotifyChanged();
        return true;
    }

    private static int Move(ItemContainer source, Vector2Int from, ItemContainer target, Vector2Int to)
    {
        InventoryItem item = source.GetItem(from.x, from.y);
        InventoryItem other = target.GetItem(to.x, to.y);
        int count = source.GetQuantity(from.x, from.y);
        int existing = target.GetQuantity(to.x, to.y);
        int moved = Mathf.Min(count, target.Limit(other != null ? other : item) - existing);
        if (moved <= 0) return 0;
        source.Write(from, item, count - moved);
        target.Write(to, other != null ? other : item, existing + moved);
        return moved;
    }

    // 좌표를 생략하면 모두 이동한다. 같은 ID를 먼저 채운 뒤 빈 슬롯을 사용한다.
    public static int Pack(ItemContainer source, ItemContainer target, Vector2Int? only = null)
    {
        if (source == target) return 0;
        int moved = 0;
        for (int i = 0; i < source.Columns * source.Rows; i++)
        {
            var from = new Vector2Int(i % source.Columns, i / source.Columns);
            if (only.HasValue && only.Value != from) continue;
            var item = source.GetItem(from.x, from.y);
            if (item == null) continue;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int j = 0; j < target.Columns * target.Rows && source.GetQuantity(from.x, from.y) > 0; j++)
                {
                    var to = new Vector2Int(j % target.Columns, j / target.Columns);
                    var other = target.GetItem(to.x, to.y);
                    if (pass == 0 ? !item.CanStackWith(other) : other != null) continue;
                    moved += Move(source, from, target, to);
                }
            }
        }
        if (moved > 0)
        {
            source.NotifyChanged();
            target.NotifyChanged();
        }
        return moved;
    }
}
