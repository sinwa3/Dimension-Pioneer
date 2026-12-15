using System;
using System.Collections.Generic;

/// <summary> GYH : 탐사 저장 칸. 구역별 탐사도 등 </summary>
// 저장할 값을 public 필드로 더한다. Dictionary와 프로퍼티는 저장되지 않는다
[Serializable]
public class ExplorationSaveData
{
    /// <summary> GYH : 아직 안 열린 구역의 탐사도. 0인 구역은 적지 않는다 </summary>
    public List<ZoneProgressSaveData> Zones = new();
}

/// <summary> GYH : 저장하는 구역 하나의 탐사도 </summary>
[Serializable]
public sealed class ZoneProgressSaveData
{
    public int ZoneId;

    /// <summary> GYH : 0 ~ 1. 1이면 100% </summary>
    public float Progress;
}
