using System;
using System.Collections.Generic;

/// <summary> GYH : 튜토리얼 단계. 위에서부터 차례로 진행 </summary>
// 번호로 저장되니 순서를 바꾸지 않기
public enum TutorialStep
{
    Gather = 0,
    Sell = 1,
    Upgrade = 2,
    Hire = 3,
    Done = 4,
}

/// <summary> GYH : 설명 카드의 주제 </summary>
// 저장과 프리팹에 들어가는 번호라 변경 금지
public enum GuideTopic
{
    Intro = 0,
    Explore = 1,
    Lighthouse = 2,
    Beacon = 3,
    Storm = 4,
}

/// <summary> GYH : 튜토리얼 저장 칸 </summary>
// public 필드만 저장, Dictionary와 프로퍼티 제외
[Serializable]
public class TutorialSaveData
{
    /// <summary> GYH : 지금 할 단계 </summary>
    public TutorialStep Step;

    /// <summary> GYH : 설정에서 다시 보는 중인지 </summary>
    public bool IsReplay;

    /// <summary> GYH : 이미 본 설명 카드 (게임 초기 설명은 제외) </summary>
    public List<GuideTopic> SeenTopics = new();

    /// <summary> GYH : 처음 단계부터 다시 보게 한다 </summary>
    public void Restart()
    {
        Step = TutorialStep.Gather;
        IsReplay = true;
    }
}
