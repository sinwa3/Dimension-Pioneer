using System;

/// <summary> YSW : 저장 파일에 적는 조명탑 투입량 하나(구역, 자원 종류, 넣은 양) </summary>
[Serializable]
public struct ZoneDepositData
{
    public int ZoneId;
    public CurrencyType Type;
    public int Amount;

    public ZoneDepositData(int zoneId, CurrencyType type, int amount)
    {
        ZoneId = zoneId;
        Type = type;
        Amount = amount;
    }
}
