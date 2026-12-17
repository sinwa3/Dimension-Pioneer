using System;
using System.Collections.Generic;
using UnityEngine;

public enum CommanderStat
{
    GatheringInterval = 0, InventoryColumns = 1, StackCapacity = 2, MoveSpeed = 3, DeliveryPrice = 4,
    StorageStackCapacity = 5
}

[Serializable]
public sealed class CommanderUpgradeRule
{
    public CommanderStat Stat;
    public string Label;
    public string Effect;
    [Min(1)] public int MaxLevel = 10;
    public float Step = 1f;
}

/// <summary> CDX : 사령관 강화 구매와 저장된 레벨별 보너스를 관리한다 </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInventory))]
public sealed class CommanderUpgrades : MonoBehaviour
{
    [SerializeField] private CommanderUpgradeRule[] _rules;
    [SerializeField, Min(1)] private int _firstCost = 30;
    [SerializeField, Min(1f)] private float _costGrowth = 1.5f;
    private bool _buying;
    private PlayerInventory _inventory;
    private int _baseColumns;
    private DataManager _data;
    public IReadOnlyList<CommanderUpgradeRule> Rules => _rules;
    public event Action Changed;

    private void Awake()
    {
        _inventory = GetComponent<PlayerInventory>();
        _baseColumns = _inventory.Columns;
        _data = Managers.Data;
        _data.OnLoaded += Apply;
    }

    private void Start() => Apply();

    private void OnDestroy()
    {
        if (_data != null) _data.OnLoaded -= Apply;
    }

    public int Level(CommanderStat stat)
    {
        var levels = _data.Current.Player.CommanderLevels;
        return levels?.Find(entry => entry != null && entry.Stat == stat)?.Level ?? 0;
    }

    public float Bonus(CommanderStat stat)
    {
        var rule = Array.Find(_rules, entry => entry.Stat == stat);
        return rule == null ? 0f : rule.Step * Mathf.Clamp(Level(stat), 0, rule.MaxLevel);
    }

    public double Cost(CommanderStat stat) => Math.Ceiling(_firstCost * Math.Pow(_costGrowth, Level(stat)));

    /// <summary> CDX : 구매 가능한 단계만 결제하고 저장과 실제 능력치에 반영한다 </summary>
    public bool TryPurchase(CommanderStat stat)
    {
        var rule = Array.Find(_rules, entry => entry.Stat == stat);
        if (_buying || rule == null || Level(stat) >= rule.MaxLevel) return false;
        _buying = true;
        try
        {
            if (!Managers.Currency.TrySpend(CurrencyType.Credit, Cost(stat))) return false;
            var levels = _data.Current.Player.CommanderLevels ??= new();
            var entry = levels.Find(saved => saved != null && saved.Stat == stat);
            if (entry == null)
            {
                entry = new CommanderUpgradeLevel { Stat = stat };
                levels.Add(entry);
            }
            entry.Level++;
            Apply();
            _data.Save();
            return true;
        }
        finally { _buying = false; }
    }

    private void Apply()
    {
        _inventory.TryExpand(Mathf.Max(_inventory.Columns, _baseColumns + Mathf.RoundToInt(Bonus(CommanderStat.InventoryColumns))), _inventory.Rows);
        _inventory.SetStackBonus(Mathf.RoundToInt(Bonus(CommanderStat.StackCapacity)));
        Changed?.Invoke();
    }
}
