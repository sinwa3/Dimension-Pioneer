/// <summary> GYH : 비용 하나(재화 종류와 양) </summary>
public readonly struct CurrencyCost
{
    public CurrencyType Type { get; }
    public double Amount { get; }

    public CurrencyCost(CurrencyType type, double amount)
    {
        Type = type;
        Amount = amount;
    }
}
