using System;
using System.Collections.Generic;

/// <summary> GYH : 대원과 숙소 저장 칸 </summary>
// public 필드만 저장됨 (Dictionary, 프로퍼티 X)
[Serializable]
public class CrewSaveData
{
    /// <summary> GYH : 저장할 때 고용돼 있던 대원. 한 명에 한 칸, 고용한 순서대로 </summary>
    public List<CrewMemberSaveData> Members = new();

    /// <summary> GYH : 숙소를 업그레이드한 횟수 </summary>
    public int ShelterUpgradeCount;

    /// <summary> GYH : 채집원 강화 단계 </summary>
    public int GathererUpgradeLevel;

    /// <summary> GYH : 탐사원 강화 단계 </summary>
    public int ExplorerUpgradeLevel;

    /// <summary> GYH : 자원마다 고른 채집 인원과 판매, 저장 </summary>
    // 한 번도 안 고른 자원은 목록에 없음
    public List<GatherOrderSaveData> GatherOrders = new();
}

/// <summary> GYH : 저장하는 자원 하나의 채집 설정 </summary>
[Serializable]
public sealed class GatherOrderSaveData
{
    public CurrencyType Type;

    /// <summary> GYH : 맡은 인원. 기본 자원은 0 </summary>
    public int Count;

    /// <summary> GYH : 캐서 보관함에 넣으면 true, 팔면 false </summary>
    public bool IsStored;
}

/// <summary> GYH : 저장하는 대원 한 명 </summary>
// 대원마다 저장할 값은 여기에 추가
[Serializable]
public sealed class CrewMemberSaveData
{
    /// <summary> GYH : Crew 표의 ID. 대원마다 다른 번호가 아니다 </summary>
    public int CrewId;
}
