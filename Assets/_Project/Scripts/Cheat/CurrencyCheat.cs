#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

/// <summary> GYH : 크레딧과 자원을 입력한 만큼 더하고 뺀다 </summary>
public class CurrencyCheat : BaseCheat
{
    private static readonly CurrencyType[] Types =
    {
        CurrencyType.Credit, CurrencyType.Crystal, CurrencyType.Spore, CurrencyType.Ore, CurrencyType.Resonance
    };

    private readonly string[] _inputs = { "1000", "100", "100", "100", "100" };

    public override string Title => "재화";

    public override bool IsAvailable => IsInGame;

    public override void Draw()
    {
        for (int i = 0; i < Types.Length; i++)
        {
            CurrencyType type = Types[i];
            string label = $"{ZoneLighthouseView.GetDisplayName(type)} {Managers.Currency.Get(type):N0}";

            DrawAmountRow(label, ref _inputs[i], amount => Spend(type, amount), amount => Managers.Currency.Add(type, amount));
        }
    }

    /// <summary> GYH : 재화를 뺀다. 모자라면 가진 만큼만 뺀다 </summary>
    private static void Spend(CurrencyType type, int amount)
    {
        Managers.Currency.TrySpend(type, Math.Min(amount, Managers.Currency.Get(type)));
    }
}
#endif
