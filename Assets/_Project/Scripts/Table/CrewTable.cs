public sealed class CrewData : TableData
{
    [CsvField("Role")] public ECrewType Role;
    [CsvField("Name")] public string Name;
    [CsvField("CarryCapacity")] public int CarryCapacity;
    [CsvField("MoveSpeed")] public float MoveSpeed;
    [CsvField("BaseHireCost")] public int BaseHireCost;
    [CsvField("HireCostGrowth")] public float HireCostGrowth;
    [CsvField("GatheringSettingsId")] public int GatheringSettingsId;
    [CsvField("PrefabKey")] public string PrefabKey;
}
public sealed class CrewTable : TableLoader<CrewData>
{
    protected override string TableName => "Crew";
}
