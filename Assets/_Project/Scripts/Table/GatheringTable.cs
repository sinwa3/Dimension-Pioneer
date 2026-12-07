/// <summary> CDX : 채집 설정 한 행의 반경과 주기, 회당 수량을 담는다 </summary>
public sealed class GatheringData : TableData
{
    [CsvField("Radius")] public float Radius;
    [CsvField("Interval")] public float Interval;
    [CsvField("Amount")] public int Amount;
}

/// <summary> CDX : 채집 노드 설정을 읽는다 </summary>
public sealed class GatheringTable : TableLoader<GatheringData>
{
    protected override string TableName => "Gathering";
}
