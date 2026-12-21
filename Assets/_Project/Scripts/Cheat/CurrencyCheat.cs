#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

/// <summary> GYH : 재화를 더하고 뺀다 </summary>
public class CurrencyCheat : BaseCheat
{
    private static readonly CurrencyType[] Types =
    {
        CurrencyType.Credit, CurrencyType.Crystal, CurrencyType.Spore, CurrencyType.Ore, CurrencyType.Resonance
    };

    public override string Title => "재화";

    public override bool IsAvailable => IsInGame;

    protected override void BuildRows()
    {
        foreach (CurrencyType type in Types)
        {
            string amountText = type == CurrencyType.Credit ? "1000" : "100";

            AddAmountRow(() => $"{ZoneDepositSiteView.GetDisplayName(type)} {Managers.Currency.Get(type):N0}", amountText,
                amount => Spend(type, amount), amount => Managers.Currency.Add(type, amount));
        }
    }

    /// <summary> GYH : 가진 만큼만 뺀다 </summary>
    private static void Spend(CurrencyType type, int amount)
    {
        Managers.Currency.TrySpend(type, Math.Min(amount, Managers.Currency.Get(type)));
    }
}
#endif
