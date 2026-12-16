#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

/// <summary> GYH : 대원을 크레딧 없이 고용하고 내보낸다 </summary>
public class CrewCheat : BaseCheat
{
    private CrewRoster _roster;

    public override string Title => $"대원 (침대 {_roster.CrewCount} / {_roster.BedCount})";

    public override bool IsAvailable => _roster != null;

    public override void Refresh()
    {
        _roster = Object.FindObjectOfType<CrewRoster>();
    }

    public override void Draw()
    {
        foreach (CrewData crew in Managers.Table.Crew.Map.Values)
        {
            int count = GetHiredCount(crew);

            DrawStepRow($"{crew.Name} {count}명", () => Dismiss(crew), () => Hire(crew), count > 0, _roster.CrewCount < _roster.BedCount);
        }
    }

    private int GetHiredCount(CrewData crew)
    {
        return crew.Role == ECrewType.Explorer ? _roster.ExplorerHiredCount : _roster.GathererHiredCount;
    }

    /// <summary> GYH : 비용을 먼저 채워 주고 고용한다. 실패하면 채운 만큼 다시 뺀다 </summary>
    private void Hire(CrewData crew)
    {
        int cost = CrewRoster.GetHireCost(crew, GetHiredCount(crew));
        Managers.Currency.Add(CurrencyType.Credit, cost);

        if (!_roster.TryHire(crew))
        {
            Managers.Currency.TrySpend(CurrencyType.Credit, cost);
        }

        CloseHirePopup();
    }

    /// <summary> GYH : 마지막에 고용한 대원을 빼고 나머지를 다시 세운다 </summary>
    // 한 명만 빼는 기능이 없어 불러오기 사용
    private void Dismiss(CrewData crew)
    {
        CrewSaveData saveData = new();
        _roster.Export(saveData);

        int index = saveData.Members.FindLastIndex(member => member.CrewId == crew.ID);

        if (index < 0)
        {
            return;
        }

        saveData.Members.RemoveAt(index);

        foreach (CrewMover mover in Object.FindObjectsOfType<CrewMover>(true))
        {
            Object.Destroy(mover.gameObject);
        }

        _roster.Import(saveData);
        CloseHirePopup();
    }

    /// <summary> GYH : 열려 있는 고용 팝업을 닫는다 </summary>
    // 팝업은 열 때의 인원과 비용을 계속 보여 줌
    private static void CloseHirePopup()
    {
        if (Managers.UI.CurrentPopup is CrewHirePopup popup)
        {
            popup.RequestClose();
        }
    }
}
#endif
