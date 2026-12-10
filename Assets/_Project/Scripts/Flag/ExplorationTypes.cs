using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 구역 안개 상태 3단계 </summary>
public enum FogState
{
    Locked,      // 탐사 진행 중 (0.0f ~ 0.99f)
    ReadyToOpen, // 탐사도 1.0f 달성 후 구역 개방 대기
    Cleared      // 구역 개방 완료 (안개 비활성화)
}

/// <summary> KMJ: 파견 중인 개별 탐사원 진행 정보 </summary>
[Serializable]
public class ExplorerMissionInfo
{
    [Tooltip("탐사원 고유 식별 번호")]
    public int ExplorerId;

    [Tooltip("총 탐사 소요 시간(초)")]
    public float TotalDuration;

    [Tooltip("귀환까지 남은 시간(초)")]
    public float RemainingTime;
}

/// <summary> KMJ: 구역별 실시간 탐사 상태 데이터 </summary>
[Serializable]
public class ZoneExplorationState
{
    [Tooltip("구역 고유 번호 (2~6)")]
    public int ZoneId;

    [Tooltip("구역 탐사 진행도 (0.0 ~ 1.0 범위, 1.0 = 100%)")]
    [Range(0f, 1f)]
    public float Progress;

    [Tooltip("조명탑을 통해 구역이 완전히 개방되었는지 여부")]
    public bool IsOpened;

    [Tooltip("현재 구역의 안개 상태")]
    public FogState CurrentFogState;
}
