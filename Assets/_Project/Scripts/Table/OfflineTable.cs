/// <summary> GYH : 오프라인 정산 수치 </summary>
public sealed class OfflineData : TableData
{
    /// <summary> GYH : 비운 시간 중 일한 것으로 치는 비율(0~1) </summary>
    [CsvField("Efficiency")] public float Efficiency;
    [CsvField("MinSeconds")] public int MinSeconds;
    [CsvField("MaxSeconds")] public int MaxSeconds;
    [CsvField("CreditPerItem")] public int CreditPerItem;
}

/// <summary> GYH : 오프라인 정산 설정을 CSV에서 읽는다 </summary>
public sealed class OfflineTable : TableLoader<OfflineData>
{
    public const int DefaultId = 1;
    protected override string TableName => "Offline";
}

/// <summary> GYH : 구역별 오프라인 정산 수치 </summary>
// 맵이 바뀌면 다시 재서 수정
public sealed class OfflineZoneData : TableData
{
    /// <summary> GYH : 노드 표의 ID. 채집 노드가 없으면 0 </summary>
    [CsvField("NodeId")] public int NodeId;
    [CsvField("NodeCount")] public int NodeCount;

    /// <summary> GYH : 채집원 왕복 이동 시간(초) </summary>
    [CsvField("GatherTripSeconds")] public float GatherTripSeconds;

    /// <summary> GYH : 탐사원 왕복 이동 시간(초) </summary>
    [CsvField("ExploreTripSeconds")] public float ExploreTripSeconds;
}

/// <summary> GYH : 구역별 오프라인 정산 수치를 CSV에서 읽는다 </summary>
public sealed class OfflineZoneTable : TableLoader<OfflineZoneData>
{
    protected override string TableName => "OfflineZone";
}
