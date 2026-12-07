using System;

/// <summary> GYH : 저장 파일에 적는 재화 보유량 하나 </summary>
[Serializable]
public struct CurrencyAmount
{
    public CurrencyType Type;
    public double Amount;

    public CurrencyAmount(CurrencyType type, double amount)
    {
        Type = type;
        Amount = amount;
    }
}
