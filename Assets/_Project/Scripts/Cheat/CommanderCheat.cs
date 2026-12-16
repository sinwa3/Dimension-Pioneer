#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary> GYH : 사령관 강화 단계를 크레딧 없이 올리고 내린다 </summary>
public class CommanderCheat : BaseCheat
{
    private CommanderUpgrades _upgrades;

    public override string Title => "사령관 강화";

    public override bool IsAvailable => _upgrades != null;

    public override void Refresh()
    {
        _upgrades = Object.FindObjectOfType<CommanderUpgrades>();
    }

    public override void Draw()
    {
        foreach (CommanderUpgradeRule rule in _upgrades.Rules)
        {
            CommanderStat stat = rule.Stat;
            int level = _upgrades.Level(stat);

            // 가방은 한 번 늘어나면 줄지 않아 내리기 제외
            bool canDecrease = level > 0 && stat != CommanderStat.InventoryColumns;

            DrawStepRow($"{rule.Label} {level} / {rule.MaxLevel}", () => Decrease(stat), () => Increase(stat), canDecrease, level < rule.MaxLevel);
        }
    }

    /// <summary> GYH : 비용을 먼저 채워 주고 구매한다. 실패하면 채운 만큼 다시 뺀다 </summary>
    private void Increase(CommanderStat stat)
    {
        double cost = _upgrades.Cost(stat);
        Managers.Currency.Add(CurrencyType.Credit, cost);

        if (!_upgrades.TryPurchase(stat))
        {
            Managers.Currency.TrySpend(CurrencyType.Credit, cost);
        }
    }

    /// <summary> GYH : 두 단계 내리고 한 단계 구매한다 </summary>
    // 능력치 반영과 저장을 구매가 해 줌
    private void Decrease(CommanderStat stat)
    {
        CommanderUpgradeLevel saved = Managers.Data.Current.Player.CommanderLevels.Find(entry => entry != null && entry.Stat == stat);

        if (saved == null || saved.Level <= 0)
        {
            return;
        }

        saved.Level -= 2;
        Increase(stat);
    }
}
#endif
