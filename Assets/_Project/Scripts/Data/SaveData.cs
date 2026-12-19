using System;
using System.Collections.Generic;

/// <summary> 게임의 로컬 세이브 데이터를 정의한다. </summary>
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;

    /// <summary> GYH : 이 파일을 쓴 저장 형식 번호 </summary>
    public int Version = CurrentVersion;

    /// <summary> GYH : 마지막으로 저장한 시각(UTC, 1970년부터 센 초) </summary>
    public long LastSaveUnixSeconds;

    /// <summary> GYH : 게임 씬에서 마지막으로 저장한 시각(UTC, 1970년부터 센 초) </summary>
    // 오프라인 정산 기준 (타이틀, 정산 받기 전에는 유지)
    public long LastPlayUnixSeconds;

    /// <summary> GYH : 게임 씬에 한 번이라도 들어갔는지 </summary>
    // 타이틀에서도 파일이 생겨서 파일 유무로는 판정 X
    public bool IsStarted;

    /// <summary> GYH : 재화 보유량 </summary>
    // 읽기와 변경은 Managers.Currency로만
    public List<CurrencyAmount> Currencies = new();

    #region ===== 기능별 칸 =====

    // 저장할 값은 Data/Save 폴더의 기능별 칸 클래스에 추가
    public PlayerSaveData Player = new();
    public CrewSaveData Crew = new();
    public ExplorationSaveData Exploration = new();
    public ZoneSaveData Zone = new();
    public TutorialSaveData Tutorial = new();

    #endregion ===== 기능별 칸 =====

    /// <summary> GYH : 옛 저장 파일에 없던 칸을 빈 값으로 채운다 </summary>
    public void FillMissing()
    {
        Currencies ??= new();
        Player ??= new();
        Crew ??= new();
        Exploration ??= new();
        Zone ??= new();
        Tutorial ??= new();
    }
}
