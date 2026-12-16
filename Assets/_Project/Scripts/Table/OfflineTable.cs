using System;

/// <summary> GYH : 오프라인 정산 수치 </summary>
public sealed class OfflineData : TableData
{
    /// <summary> GYH : 비운 시간 중 일한 것으로 치는 비율(0~1) </summary>
    [CsvField("Efficiency")] public float Efficiency;
    [CsvField("MinSeconds")] public int MinSeconds;
    [CsvField("MaxSeconds")] public int MaxSeconds;

    /// <summary> GYH : 채집원이 노드와 납품대를 한 번 오가는 시간(초) </summary>
    [CsvField("RoundTripSeconds")] public float RoundTripSeconds;
    [CsvField("CreditPerItem")] public int CreditPerItem;

    /// <summary> GYH : 비운 시간 동안 채집원이 번 크레딧을 계산한다 </summary>
    public long GetCredit(long awaySeconds, int gathererCount, CrewData gatherer, GatheringData gathering)
    {
        double gatherSeconds = (double)gatherer.CarryCapacity / gathering.Amount * gathering.Interval;
        double itemsPerSecond = gatherer.CarryCapacity / (gatherSeconds + RoundTripSeconds);
        double workSeconds = Math.Min(awaySeconds, MaxSeconds) * Efficiency;

        return (long)(itemsPerSecond * workSeconds * gathererCount * CreditPerItem);
    }
}

/// <summary> GYH : 오프라인 정산 설정을 CSV에서 읽는다 </summary>
public sealed class OfflineTable : TableLoader<OfflineData>
{
    public const int DefaultId = 1;
    protected override string TableName => "Offline";
}
