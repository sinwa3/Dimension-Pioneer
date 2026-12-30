using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary> GYH : 보관함에 든 캔 자원을 재화 종류별로 세고 빼고 넣는다 </summary>
public class ResourceStock : IResourceStock
{
    /// <summary> GYH : 보관함에 넣는 자원 종류. 뒤로 갈수록 귀한 자원 </summary>
    public static readonly IReadOnlyList<CurrencyType> Types = new[]
    {
        CurrencyType.Crystal, CurrencyType.Spore, CurrencyType.Ore, CurrencyType.Resonance
    };

    private readonly IReadOnlyList<StorageInventory> _storages;
    private readonly Dictionary<CurrencyType, int> _countMap = new();

    /// <summary> GYH : 보관함의 자원 개수가 바뀌면 그 종류를 알린다 </summary>
    public event Action<CurrencyType> OnChanged;

    public ResourceStock(IReadOnlyList<StorageInventory> storages)
    {
        _storages = storages;

        foreach (StorageInventory storage in _storages)
        {
            storage.OnInventoryChanged += HandleInventoryChanged;
        }

        foreach (CurrencyType type in Types)
        {
            _countMap[type] = Count(type);
        }
    }

    /// <summary> GYH : 보관함 알림 등록을 해제한다 </summary>
    public void Release()
    {
        foreach (StorageInventory storage in _storages)
        {
            if (storage != null)
            {
                storage.OnInventoryChanged -= HandleInventoryChanged;
            }
        }
    }

    /// <summary> GYH : 보관함에 든 해당 자원의 개수를 반환한다 </summary>
    public int Count(CurrencyType type)
    {
        int count = 0;

        foreach (StorageInventory storage in _storages)
        {
            if (storage == null)
            {
                continue;
            }

            for (int i = 0; i < storage.Columns * storage.Rows; i++)
            {
                if (IsType(storage.GetItem(i % storage.Columns, i / storage.Columns), type))
                {
                    count += storage.GetQuantity(i % storage.Columns, i / storage.Columns);
                }
            }
        }

        return count;
    }

    /// <summary> GYH : 해당 자원이 보관함에 필요한 만큼 있을 때만 뺀다 </summary>
    public bool TryTake(CurrencyType type, int amount)
    {
        if (amount <= 0 || Count(type) < amount)
        {
            return false;
        }

        List<StorageInventory> changedStorages = new();

        foreach (StorageInventory storage in _storages)
        {
            if (storage == null)
            {
                continue;
            }

            for (int i = 0; i < storage.Columns * storage.Rows && amount > 0; i++)
            {
                Vector2Int cell = new Vector2Int(i % storage.Columns, i / storage.Columns);
                InventoryItem item = storage.GetItem(cell.x, cell.y);

                if (!IsType(item, type))
                {
                    continue;
                }

                int quantity = storage.GetQuantity(cell.x, cell.y);
                int taken = Math.Min(quantity, amount);
                storage.Write(cell, item, quantity - taken);
                amount -= taken;

                if (!changedStorages.Contains(storage))
                {
                    changedStorages.Add(storage);
                }
            }
        }

        // 다 뺀 뒤에 알림
        foreach (StorageInventory storage in changedStorages)
        {
            try
            {
                storage.NotifyChanged();
            }
            catch (Exception exception)
            {
                // 듣는 쪽 예외로 뺀 뒤의 처리가 끊기는 것 방지
                CPrint.Error($"[ResourceStock] 보관함 변경을 듣는 쪽에서 예외가 났습니다. {type}\n{exception}");
            }
        }

        return true;
    }

    /// <summary> GYH : 해당 자원을 보관함에 넣는다. 못 넣은 양은 버리고 에러 </summary>
    public void Add(CurrencyType type, int amount)
    {
        // 물건 에셋은 Resources에 재화 이름으로 둠
        InventoryItem item = Managers.Resource.Load<InventoryItem>(type.ToString());

        if (!IsType(item, type))
        {
            CPrint.Error($"[ResourceStock] {type} 물건이 없어 {amount}개를 넣지 못했습니다.");
            return;
        }

        foreach (StorageInventory storage in _storages)
        {
            if (storage != null && amount > 0)
            {
                amount -= storage.AddItems(item, amount);
            }
        }

        if (amount > 0)
        {
            CPrint.Error($"[ResourceStock] 보관함이 가득 차 {type} {amount}개를 넣지 못했습니다.");
        }
    }

    /// <summary> GYH : 보관함에 들어가는 개수를 반환한다 </summary>
    public Dictionary<CurrencyType, int> GetStorable(IReadOnlyDictionary<CurrencyType, int> amounts)
    {
        Dictionary<CurrencyType, int> storableMap = new();

        foreach (StorageInventory storage in _storages)
        {
            if (storage == null)
            {
                continue;
            }

            int emptyCount = CountEmptySlots(storage);

            // 귀한 자원부터 보관
            for (int i = Types.Count - 1; i >= 0; i--)
            {
                CurrencyType type = Types[i];
                InventoryItem item = Managers.Resource.Load<InventoryItem>(type.ToString());

                if (!IsType(item, type) || !amounts.TryGetValue(type, out int amount))
                {
                    continue;
                }

                storableMap.TryGetValue(type, out int storedCount);

                int limit = storage.Limit(item);
                int stackSpace = CountStackSpace(storage, type, limit);
                int count = Math.Min(amount - storedCount, stackSpace + emptyCount * limit);

                // 묶음에 다 못 넣은 만큼만 빈칸 사용
                emptyCount -= (Math.Max(0, count - stackSpace) + limit - 1) / limit;
                storableMap[type] = storedCount + count;
            }
        }

        return storableMap;
    }

    /// <summary> GYH : 빈칸 개수를 반환한다 </summary>
    private static int CountEmptySlots(StorageInventory storage)
    {
        int count = 0;

        for (int i = 0; i < storage.Columns * storage.Rows; i++)
        {
            if (storage.GetItem(i % storage.Columns, i / storage.Columns) == null)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary> GYH : 묶음에 더 들어가는 개수를 반환한다 </summary>
    private static int CountStackSpace(StorageInventory storage, CurrencyType type, int limit)
    {
        int count = 0;

        for (int i = 0; i < storage.Columns * storage.Rows; i++)
        {
            if (IsType(storage.GetItem(i % storage.Columns, i / storage.Columns), type))
            {
                count += Math.Max(0, limit - storage.GetQuantity(i % storage.Columns, i / storage.Columns));
            }
        }

        return count;
    }

    private static bool IsType(InventoryItem item, CurrencyType type)
    {
        return BaseZoneDepositSite.TryGetCurrencyType(item, out CurrencyType itemType) && itemType == type;
    }

    private void HandleInventoryChanged()
    {
        foreach (CurrencyType type in Types)
        {
            int count = Count(type);

            if (_countMap[type] == count)
            {
                continue;
            }

            _countMap[type] = count;
            OnChanged?.Invoke(type);
        }
    }
}
