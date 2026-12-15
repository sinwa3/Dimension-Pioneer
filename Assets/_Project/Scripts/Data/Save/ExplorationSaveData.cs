using System;
using System.Collections.Generic;

/// <summary> GYH : 탐사 저장 칸. 구역별 탐사도 등 </summary>
// public 필드만 저장됨 (Dictionary, 프로퍼티 X)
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
