using System;
using System.Collections.Generic;

/// <summary> GYH : 구역 저장 칸. 개방 여부, 조명탑 투입량 등 </summary>
// 저장할 값을 public 필드로 더한다. Dictionary와 프로퍼티는 저장되지 않는다
[Serializable]
public class ZoneSaveData
{
    /// <summary> YSW : 열린 구역 ID. 시작 구역은 없어도 불러올 때 열린다 </summary>
    public List<int> OpenedZoneIds = new();

    /// <summary> YSW : 아직 열리지 않은 구역의 조명탑에 넣은 자원 </summary>
    public List<ZoneDepositData> Deposits = new();

    /// <summary> YSW : 비콘이 가동되어 개척을 마쳤는지 </summary>
    public bool IsBeaconActivated;

    /// <summary> YSW : 아직 가동하지 않은 비콘에 넣은 자원 양 </summary>
    public int BeaconDeposited;
}
