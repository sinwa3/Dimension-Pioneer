public sealed class CrewUpgradeData : TableData
{
    [CsvField("MaxLevel")] public int MaxLevel;
    [CsvField("CarryBonusPerLevel")] public int CarryBonusPerLevel;
    [CsvField("MoveSpeedBonusPerLevel")] public float MoveSpeedBonusPerLevel;
    [CsvField("CreditCostGrowth")] public float CreditCostGrowth;
    [CsvField("Role")] public ECrewType Role;
    [CsvField("BaseCreditCost")] public int BaseCreditCost;
    [CsvField("OreCostPerLevel")] public int OreCostPerLevel;
    [CsvField("RequiredZoneId")] public int RequiredZoneId;
    [CsvField("ExploreTimeReductionPerLevel")] public float ExploreTimeReductionPerLevel;
}

public sealed class CrewUpgradeTable : TableLoader<CrewUpgradeData>
{
    protected override string TableName => "CrewUpgrade";
    public CrewUpgradeData GetByRole(ECrewType role)
    {
        foreach (var row in Map.Values)
        {
            if(row.Role == role)
            {
                return row;
            }
        }

        return null;
    }
}

