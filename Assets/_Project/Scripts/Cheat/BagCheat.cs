#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary> GYH : 사령관 가방에 자원을 입력한 만큼 넣고 뺀다 </summary>
public class BagCheat : BaseCheat
{
    private readonly List<(CurrencyType Type, InventoryItem Item)> _items = new();
    private readonly Dictionary<CurrencyType, string> _inputs = new();

    private PlayerInventory _bag;

    public override string Title => $"가방 ({_bag.TotalQuantity} / {_bag.GetCapacity()})";

    public override bool IsAvailable => _bag != null && _items.Count > 0;

    public override void Refresh()
    {
        _bag = Object.FindObjectOfType<PlayerInventory>();

        if (_items.Count == 0)
        {
            FindItems();
        }
    }

    public override void Draw()
    {
        foreach ((CurrencyType type, InventoryItem item) in _items)
        {
            string label = $"{ZoneLighthouseView.GetDisplayName(type)} {CountItem(item)}개";
            string input = _inputs[type];

            DrawAmountRow(label, ref input, amount => Take(item, amount), amount => Put(item, amount));
            _inputs[type] = input;
        }
    }

    /// <summary> GYH : 가방에 들어가는 자원을 모은다 </summary>
    private void FindItems()
    {
        foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
        {
            // 아직 없는 자원이 많아 에러를 찍는 Managers.Resource 대신 사용
            InventoryItem item = Resources.Load<InventoryItem>(type.ToString());

            if (item != null)
            {
                _items.Add((type, item));
                _inputs[type] = "10";
            }
        }
    }

    private int CountItem(InventoryItem item)
    {
        int count = 0;

        for (int row = 0; row < _bag.Rows; row++)
        {
            for (int column = 0; column < _bag.Columns; column++)
            {
                if (_bag.GetItem(column, row) == item)
                {
                    count += _bag.GetQuantity(column, row);
                }
            }
        }

        return count;
    }

    /// <summary> GYH : 빈자리만큼만 넣는다 </summary>
    private void Put(InventoryItem item, int amount)
    {
        _bag.AddItems(item, Mathf.Min(amount, _bag.GetCapacity() - _bag.TotalQuantity));
    }

    /// <summary> GYH : 앞 칸부터 뺀다. 모자라면 있는 만큼만 뺀다 </summary>
    private void Take(InventoryItem item, int amount)
    {
        for (int row = 0; row < _bag.Rows; row++)
        {
            for (int column = 0; column < _bag.Columns; column++)
            {
                if (amount <= 0)
                {
                    return;
                }

                if (_bag.GetItem(column, row) != item)
                {
                    continue;
                }

                int quantity = _bag.GetQuantity(column, row);
                int taken = Mathf.Min(amount, quantity);

                if (_bag.TryTakeStack(column, row, item, quantity, taken))
                {
                    amount -= taken;
                }
            }
        }
    }
}
#endif
