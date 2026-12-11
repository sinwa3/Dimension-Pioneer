public enum ECrewUpgradeType
{
    None,
    CarryCapacity
}

public sealed class CrewUpgradeData : TableData
{
    [CsvField("MaxLevel")] public int MexLevel;
    [CsvField("EffectPerLevel")] public float EffectPerLevel;
    [CsvField("CreditCostGrowth")] public float CreditCostGrowth;
    [CsvField("Type")] public ECrewUpgradeType UpgradeType;
    [CsvField("BaseCreditCost")] public int BaseCreditCost;
    [CsvField("OreCostPerLevel")] public int OreCostPerLevel;
    [CsvField("RequiredZoneId")] public int RequiredZoneId;
}

public sealed class CrewUpgradeTable : TableLoader<CrewUpgradeData>
{
    protected override string TableName => "CrewUpgrade";
}

