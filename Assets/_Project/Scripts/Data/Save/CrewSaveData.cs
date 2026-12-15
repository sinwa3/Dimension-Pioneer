using System;
using System.Collections.Generic;

/// <summary> GYH : 대원 저장 칸. 고용된 대원 목록, 업그레이드 레벨 등 </summary>
// 저장할 값을 public 필드로 더한다. Dictionary와 프로퍼티는 저장되지 않는다
[Serializable]
public class CrewSaveData
{
    /// <summary> GYH : 저장할 때 고용돼 있던 대원. 한 명에 한 칸, 고용한 순서대로 </summary>
    public List<CrewMemberSaveData> Members = new();
}

/// <summary> GYH : 저장하는 대원 한 명 </summary>
// 맡은 노드, 탐사 깃발처럼 대원마다 남길 값은 여기에 더한다. 옛 파일은 새 칸을 기본값으로 읽는다
[Serializable]
public sealed class CrewMemberSaveData
{
    /// <summary> GYH : Crew 표의 ID. 대원마다 다른 번호가 아니다 </summary>
    public int CrewId;
}
