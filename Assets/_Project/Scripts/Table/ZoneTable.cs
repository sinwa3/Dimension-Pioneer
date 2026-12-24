using System.Collections.Generic;

/// <summary> YSW : 구역 하나의 개방 조건, 조명탑 비용, 열었을 때 생기는 것을 담는다 </summary>
public sealed class ZoneData : TableData
{
    [CsvField("Name")]
    public string Name;

    // 처음부터 열려 있는 구역. 테이블에 하나만 있어야 한다
    [CsvField("IsStartZone")]
    public bool IsStartZone;

    // 이 구역을 탐사하려면 먼저 열려 있어야 하는 구역. 0은 없음
    [CsvField("RequiredZone1")]
    public int RequiredZone1;

    [CsvField("RequiredZone2")]
    public int RequiredZone2;

    // 폭풍 장비(EXP-06, Should)를 넣었을 때만 쓴다
    [CsvField("IsStormGearRequired")]
    public bool IsStormGearRequired;

    [CsvField("CostType1")]
    public CurrencyType CostType1;

    [CsvField("CostAmount1")]
    public int CostAmount1;

    [CsvField("CostType2")]
    public CurrencyType CostType2;

    [CsvField("CostAmount2")]
    public int CostAmount2;

    [CsvField("CostType3")]
    public CurrencyType CostType3;

    [CsvField("CostAmount3")]
    public int CostAmount3;

    // 열면 늘어나는 숙소 침대 수
    [CsvField("BedBonus")]
    public int BedBonus;

    // 개방 알림(UI-07)에 띄울 한 줄
    [CsvField("OpenMessage")]
    public string OpenMessage;

    // 이 구역에 있는 비콘(ZONE-06)을 가동하는 비용. 비콘이 없는 구역은 None, 0
    [CsvField("BeaconCostType")]
    public CurrencyType BeaconCostType;

    [CsvField("BeaconCostAmount")]
    public int BeaconCostAmount;

    /// <summary> YSW : 이 구역에 비콘이 있는지 </summary>
    public bool HasBeacon => BeaconCostType != CurrencyType.None && BeaconCostAmount > 0;

    /// <summary> YSW : 조명탑에 넣어야 하는 해당 자원의 양. 필요 없는 자원이면 0 </summary>
    public int GetCost(CurrencyType type)
    {
        if (type == CurrencyType.None)
        {
            return 0;
        }

        if (CostType1 == type)
        {
            return CostAmount1;
        }

        if (CostType2 == type)
        {
            return CostAmount2;
        }

        if (CostType3 == type)
        {
            return CostAmount3;
        }

        return 0;
    }

    /// <summary> YSW : 조명탑 비용을 Managers.Currency의 CanSpend, TrySpend에 넘길 목록으로 돌려준다 </summary>
    public List<CurrencyCost> GetCosts()
    {
        List<CurrencyCost> costs = new();

        if (CostType1 != CurrencyType.None && CostAmount1 > 0)
        {
            costs.Add(new CurrencyCost(CostType1, CostAmount1));
        }

        if (CostType2 != CurrencyType.None && CostAmount2 > 0)
        {
            costs.Add(new CurrencyCost(CostType2, CostAmount2));
        }

        if (CostType3 != CurrencyType.None && CostAmount3 > 0)
        {
            costs.Add(new CurrencyCost(CostType3, CostAmount3));
        }

        return costs;
    }

    /// <summary> YSW : 비콘 가동 비용을 목록으로 돌려준다. 비콘이 없으면 빈 목록 </summary>
    public List<CurrencyCost> GetBeaconCosts()
    {
        List<CurrencyCost> costs = new();

        if (HasBeacon)
        {
            costs.Add(new CurrencyCost(BeaconCostType, BeaconCostAmount));
        }

        return costs;
    }
}

/// <summary> YSW : 구역 테이블을 CSV에서 읽고 값이 맞는지 확인한다 </summary>
public sealed class ZoneTable : TableLoader<ZoneData>
{
    protected override string TableName => "Zone";

    public int StartZoneId { get; private set; }

    /// <summary> YSW : 비콘이 있는 구역 ID. 없으면 0 </summary>
    public int BeaconZoneId { get; private set; }

    /// <summary> YSW : 읽은 구역들의 시작 구역, 선행 구역, 비용, 비콘을 확인한다 </summary>
    protected override void OnLoaded()
    {
        StartZoneId = 0;
        BeaconZoneId = 0;

        foreach (ZoneData zone in TableMap.Values)
        {
            CheckStartZone(zone);
            CheckRequiredZone(zone, zone.RequiredZone1);
            CheckRequiredZone(zone, zone.RequiredZone2);
            CheckCost(zone, zone.CostType1, zone.CostAmount1);
            CheckCost(zone, zone.CostType2, zone.CostAmount2);
            CheckCost(zone, zone.CostType3, zone.CostAmount3);
            CheckBeacon(zone);
        }

        if (StartZoneId == 0)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 시작 구역(IsStartZone)이 없습니다.");
        }

        if (BeaconZoneId == 0)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 비콘이 있는 구역(BeaconCostAmount)이 없습니다.");
        }
    }

    /// <summary> YSW : 지금 열려 있는 구역 기준으로 탐사 조건을 채웠는지 돌려준다 </summary>
    public bool CanExplore(int zoneId, IReadOnlyCollection<int> openedZoneIds)
    {
        if (!TableMap.TryGetValue(zoneId, out ZoneData zone))
        {
            return false;
        }

        if (zone.IsStartZone)
        {
            return false;
        }

        if (openedZoneIds == null)
        {
            return false;
        }

        foreach (int openedZoneId in openedZoneIds)
        {
            if (openedZoneId == zoneId)
            {
                return false;
            }
        }

        return IsOpened(zone.RequiredZone1, openedZoneIds) && IsOpened(zone.RequiredZone2, openedZoneIds);
    }

    #region ===== 확인 =====

    /// <summary> YSW : 시작 구역이 하나뿐인지, 시작 구역에 조건이 붙지 않았는지 확인한다 </summary>
    private void CheckStartZone(ZoneData zone)
    {
        if (!zone.IsStartZone)
        {
            if (zone.RequiredZone1 <= 0 && zone.RequiredZone2 <= 0)
            {
                CPrint.Error($"[{nameof(ZoneTable)}] 구역 {zone.ID}에 선행 구역이 없습니다.");
            }

            if (zone.CostAmount1 <= 0 && zone.CostAmount2 <= 0 && zone.CostAmount3 <= 0)
            {
                CPrint.Error($"[{nameof(ZoneTable)}] 구역 {zone.ID}에 조명탑 비용이 없습니다.");
            }

            return;
        }

        if (StartZoneId != 0)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 시작 구역이 둘입니다. {StartZoneId}, {zone.ID}");
            return;
        }

        StartZoneId = zone.ID;
    }

    /// <summary> YSW : 선행 구역이 테이블에 있는 다른 구역인지 확인한다 </summary>
    private void CheckRequiredZone(ZoneData zone, int requiredZoneId)
    {
        if (requiredZoneId <= 0)
        {
            return;
        }

        if (requiredZoneId == zone.ID)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 구역 {zone.ID}의 선행 구역이 자기 자신입니다.");
            return;
        }

        if (!TableMap.ContainsKey(requiredZoneId))
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 구역 {zone.ID}의 선행 구역 {requiredZoneId}가 테이블에 없습니다.");
        }
    }

    /// <summary> YSW : 비용 종류와 양이 짝이 맞는지 확인한다 </summary>
    private void CheckCost(ZoneData zone, CurrencyType type, int amount)
    {
        if (amount < 0)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 구역 {zone.ID}의 조명탑 비용이 음수입니다. {type} {amount}");
            return;
        }

        if (type == CurrencyType.None && amount > 0)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 구역 {zone.ID}에 종류 없이 비용 {amount}이 적혀 있습니다.");
            return;
        }

        if (type != CurrencyType.None && amount == 0)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 구역 {zone.ID}의 {type} 비용이 0입니다.");
        }
    }

    /// <summary> YSW : 비콘 비용 짝이 맞는지, 비콘이 한 구역에만 있는지 확인한다 </summary>
    private void CheckBeacon(ZoneData zone)
    {
        CheckCost(zone, zone.BeaconCostType, zone.BeaconCostAmount);

        if (!zone.HasBeacon)
        {
            return;
        }

        if (zone.IsStartZone)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 시작 구역 {zone.ID}에 비콘이 있습니다. 비콘은 열어야 하는 구역에 둡니다.");
        }

        if (BeaconZoneId != 0)
        {
            CPrint.Error($"[{nameof(ZoneTable)}] 비콘이 있는 구역이 둘입니다. {BeaconZoneId}, {zone.ID}");
            return;
        }

        BeaconZoneId = zone.ID;
    }

    #endregion ===== 확인 =====

    /// <summary> YSW : 선행 구역이 없거나 이미 열렸는지 돌려준다 </summary>
    private bool IsOpened(int zoneId, IReadOnlyCollection<int> openedZoneIds)
    {
        if (zoneId <= 0)
        {
            return true;
        }

        foreach (int openedZoneId in openedZoneIds)
        {
            if (openedZoneId == zoneId)
            {
                return true;
            }
        }

        return false;
    }
}
