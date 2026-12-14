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

    /// <summary> GYH : 게임 씬에 한 번이라도 들어갔는지 기록한다. 타이틀에서 이어하기 버튼을 표시할 때 확인한다 </summary>
    // 타이틀에 있기만 해도 자동 저장으로 파일이 생겨서 파일이 있는지로는 판정하지 않는다
    public bool IsStarted;

    /// <summary> GYH : 재화 보유량 </summary>
    // Managers.Currency로만 읽고 바꾼다
    public List<CurrencyAmount> Currencies = new();

    #region ===== 기능별 칸 =====

    // 저장할 값은 Data/Save 폴더의 기능별 칸 클래스에 더한다
    public PlayerSaveData Player = new();
    public CrewSaveData Crew = new();
    public ExplorationSaveData Exploration = new();
    public ZoneSaveData Zone = new();

    #endregion ===== 기능별 칸 =====

    /// <summary> GYH : 옛 저장 파일에 없던 칸을 빈 값으로 채운다 </summary>
    public void FillMissing()
    {
        Currencies ??= new();
        Player ??= new();
        Crew ??= new();
        Exploration ??= new();
        Zone ??= new();
    }
}
