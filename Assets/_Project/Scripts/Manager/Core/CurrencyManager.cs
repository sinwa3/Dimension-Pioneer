using System;
using System.Collections.Generic;

/// <summary> GYH : 크레딧과 자원의 보유량을 관리하고 변경을 알린다 </summary>
public class CurrencyManager
{
    private readonly Dictionary<CurrencyType, double> _amountMap = new();
    private IResourceStock _stock;

    /// <summary> GYH : 보유량이 바뀌면 재화 종류와 바뀐 뒤의 양을 알린다 </summary>
    public event Action<CurrencyType, double> OnChanged;

    /// <summary> GYH : 지금 보유량을 반환한다 </summary>
    public double Get(CurrencyType type)
    {
        if (IsStocked(type))
        {
            return _stock.Count(type);
        }

        return _amountMap.TryGetValue(type, out double amount) ? amount : 0;
    }

    /// <summary> GYH : 재화를 더한다. 음수는 에러로 막는다 </summary>
    public void Add(CurrencyType type, double amount)
    {
        if (!IsValid(type, amount) || amount == 0)
        {
            return;
        }

        if (IsStocked(type))
        {
            _stock.Add(type, (int)Math.Min(amount, int.MaxValue));
            return;
        }

        _amountMap[type] = Get(type) + amount;
        RaiseChanged(type);
    }

    #region ===== 보관함 연결 =====

    /// <summary> GYH : 크레딧이 아닌 재화를 보관함 물건으로 다루게 연결한다. null이면 해제 </summary>
    // 연결하지 않은 씬에서는 숫자로 보유
    // 연결 중에는 숫자 보유량 사용 X
    public void BindStock(IResourceStock stock)
    {
        if (_stock != null)
        {
            _stock.OnChanged -= RaiseChanged;
        }

        _stock = stock;

        if (_stock != null)
        {
            _stock.OnChanged += RaiseChanged;
        }

        // 세는 곳이 바뀐 재화 알림
        foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
        {
            if (type != CurrencyType.None && type != CurrencyType.Credit)
            {
                RaiseChanged(type);
            }
        }
    }

    private bool IsStocked(CurrencyType type)
    {
        return _stock != null && type != CurrencyType.None && type != CurrencyType.Credit;
    }

    /// <summary> GYH : 낼 수 있는지 확인한 재화를 보관함에서 뺀다 </summary>
    // 알림은 보관함이 바뀌면서 옴
    private bool TakeFromStock(CurrencyType type, double amount)
    {
        if (_stock.TryTake(type, (int)Math.Ceiling(amount)))
        {
            return true;
        }

        CPrint.Error($"[CurrencyManager] 보관함에서 빼지 못했습니다. {type}: {amount}");
        return false;
    }

    #endregion ===== 보관함 연결 =====

    #region ===== 쓰기 =====

    /// <summary> GYH : 비용을 낼 수 있는지 확인한다 </summary>
    public bool CanSpend(CurrencyType type, double amount)
    {
        return IsValid(type, amount) && Get(type) >= amount;
    }

    /// <summary> GYH : 여러 비용을 전부 낼 수 있는지 확인한다 </summary>
    public bool CanSpend(IReadOnlyList<CurrencyCost> costs)
    {
        if (costs == null)
        {
            CPrint.Error("[CurrencyManager] 비용 목록이 null입니다.");
            return false;
        }

        foreach (CurrencyCost cost in costs)
        {
            // 합계로 비교
            if (!CanSpend(cost.Type, cost.Amount) || Get(cost.Type) < GetTotalCost(costs, cost.Type))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary> GYH : 비용을 낼 수 있으면 차감한다 </summary>
    public bool TrySpend(CurrencyType type, double amount)
    {
        if (!CanSpend(type, amount))
        {
            return false;
        }

        if (amount > 0 && IsStocked(type))
        {
            return TakeFromStock(type, amount);
        }

        if (amount > 0)
        {
            _amountMap[type] = Get(type) - amount;
            RaiseChanged(type);
        }

        return true;
    }

    /// <summary> GYH : 여러 비용을 한꺼번에 차감한다. 하나라도 부족하면 차감하지 않는다 </summary>
    public bool TrySpend(IReadOnlyList<CurrencyCost> costs)
    {
        if (!CanSpend(costs))
        {
            return false;
        }

        foreach (CurrencyCost cost in costs)
        {
            if (cost.Amount > 0 && !IsStocked(cost.Type))
            {
                _amountMap[cost.Type] = Get(cost.Type) - cost.Amount;
            }
        }

        // 숫자 재화를 다 뺀 뒤에 보관함 차감
        foreach (CurrencyCost cost in costs)
        {
            if (cost.Amount > 0 && IsStocked(cost.Type))
            {
                TakeFromStock(cost.Type, cost.Amount);
            }
        }

        // 숫자 재화는 다 차감한 뒤에 알림
        foreach (CurrencyCost cost in costs)
        {
            if (cost.Amount > 0 && !IsStocked(cost.Type))
            {
                RaiseChanged(cost.Type);
            }
        }

        return true;
    }

    private double GetTotalCost(IReadOnlyList<CurrencyCost> costs, CurrencyType type)
    {
        double total = 0;

        foreach (CurrencyCost cost in costs)
        {
            if (cost.Type == type)
            {
                total += cost.Amount;
            }
        }

        return total;
    }

    #endregion ===== 쓰기 =====

    #region ===== 저장 =====

    /// <summary> GYH : 저장할 보유량 목록을 만든다 </summary>
    public List<CurrencyAmount> Export()
    {
        List<CurrencyAmount> amounts = new();

        foreach (KeyValuePair<CurrencyType, double> pair in _amountMap)
        {
            if (pair.Value > 0)
            {
                amounts.Add(new CurrencyAmount(pair.Key, pair.Value));
            }
        }

        return amounts;
    }

    /// <summary> GYH : 보유량을 저장된 목록으로 바꾸고 전부 알린다 </summary>
    public void Import(IReadOnlyList<CurrencyAmount> amounts)
    {
        HashSet<CurrencyType> changedTypes = new(_amountMap.Keys);
        _amountMap.Clear();

        if (amounts == null)
        {
            CPrint.Error("[CurrencyManager] 불러올 보유량 목록이 null입니다.");
        }
        else
        {
            foreach (CurrencyAmount amount in amounts)
            {
                if (!IsImportable(amount))
                {
                    continue;
                }

                _amountMap[amount.Type] = amount.Amount;
                changedTypes.Add(amount.Type);
            }
        }

        foreach (CurrencyType type in changedTypes)
        {
            RaiseChanged(type);
        }
    }

    private bool IsImportable(CurrencyAmount amount)
    {
        if (amount.Type == CurrencyType.None || !Enum.IsDefined(typeof(CurrencyType), amount.Type))
        {
            CPrint.Error($"[CurrencyManager] 저장 파일에 모르는 재화 종류가 있습니다. {(int)amount.Type}: {amount.Amount}");
            return false;
        }

        if (!IsValid(amount.Type, amount.Amount))
        {
            return false;
        }

        if (_amountMap.ContainsKey(amount.Type))
        {
            CPrint.Error($"[CurrencyManager] 저장 파일에 같은 재화가 두 번 있습니다. {amount.Type}");
            return false;
        }

        return true;
    }

    #endregion ===== 저장 =====

    /// <summary> GYH : 잘못된 종류나 양이면 에러를 남긴다 </summary>
    private bool IsValid(CurrencyType type, double amount)
    {
        if (double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0)
        {
            CPrint.Error($"[CurrencyManager] 잘못된 양입니다. {type}: {amount}");
            return false;
        }

        if (type == CurrencyType.None && amount > 0)
        {
            CPrint.Error($"[CurrencyManager] 재화 종류가 None입니다. 양: {amount}");
            return false;
        }

        return true;
    }

    private void RaiseChanged(CurrencyType type)
    {
        if (OnChanged == null)
        {
            return;
        }

        double amount = Get(type);

        // 알림이 끊기는 것 방지
        foreach (Delegate handler in OnChanged.GetInvocationList())
        {
            try
            {
                ((Action<CurrencyType, double>)handler).Invoke(type, amount);
            }
            catch (Exception exception)
            {
                CPrint.Error($"[CurrencyManager] OnChanged를 듣는 쪽에서 예외가 났습니다. {type}\n{exception}");
            }
        }
    }
}

/// <summary> GYH : 캔 자원을 물건으로 보관하는 곳 </summary>
public interface IResourceStock
{
    event Action<CurrencyType> OnChanged;

    int Count(CurrencyType type);

    bool TryTake(CurrencyType type, int amount);

    void Add(CurrencyType type, int amount);
}
