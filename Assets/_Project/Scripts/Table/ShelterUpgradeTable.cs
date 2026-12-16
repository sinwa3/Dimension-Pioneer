public sealed class ShelterUpgradeData : TableData
{
    [CsvField("SporeCost")] public int SporeCost;
}

public sealed class ShelterUpgradeTable : TableLoader<ShelterUpgradeData>
{
    protected override string TableName => "ShelterUpgrade";
}
