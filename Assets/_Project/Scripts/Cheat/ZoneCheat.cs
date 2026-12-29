#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 구역의 탐사도와 열림 상태를 바꾼다 </summary>
public class ZoneCheat : BaseCheat
{
    private const string RewardChestPath = ResourceKey.Path.Prefab + "Exploration/ExplorationRewardChest";

    private int[] _zoneIds = { };
    private ExplorationFlag[] _flags = { };
    private int _selectedIndex;

    public override string Title => $"구역 ({Managers.Zone.OpenedCount} / {Managers.Zone.TotalCount} 열림)";

    public override bool IsAvailable => IsInGame && _zoneIds.Length > 0;

    private static ZoneTable Table => Managers.Table.Zone;

    private int ZoneId => _zoneIds[_selectedIndex];

    public override void Refresh()
    {
        // 시작 구역은 늘 열려 있어 제외
        _zoneIds = Table.Map.Keys.Where(id => id != Table.StartZoneId).OrderBy(id => id).ToArray();
        _flags = Object.FindObjectsOfType<ExplorationFlag>(true);
    }

    protected override void BuildRows()
    {
        Transform row = AddRow();
        AddButton(row, "<", () => MoveSelection(-1), null, StepButtonWidth);
        AddLabel(row, () => $"{ZoneId}구역 {Table.Map[ZoneId].Name} ({GetStateText()})");
        AddButton(row, ">", () => MoveSelection(1), null, StepButtonWidth);

        AddAmountRow(() => $"탐사도 {GetPercent(ZoneId)}%", "20",
            percent => AddPercent(ZoneId, -percent), percent => AddPercent(ZoneId, percent), () => Managers.Zone.CanExplore(ZoneId));

        row = AddRow();
        AddButton(row, "구역 열기", () => OpenZone(ZoneId), () => Managers.Zone.CanExplore(ZoneId));
        AddButton(row, "구역 닫기", () => CloseZone(ZoneId), () => Managers.Zone.IsOpened(ZoneId));

        Button chestButton = AddButton(row, "보상 상자", () => SpawnRewardChest(FindFlag()));
        ShowWhen(chestButton, () => FindFlag() != null);
        AddButton(row, "폭풍 전조", () => StartStorm(ZoneId), CanStartStorm);
    }

    private ExplorationFlag FindFlag()
    {
        return _flags.FirstOrDefault(flag => flag != null && flag.isActiveAndEnabled && flag.ZoneId == ZoneId);
    }

    private string GetStateText()
    {
        if (Managers.Zone.IsOpened(ZoneId))
        {
            return "열림";
        }

        return Managers.Zone.CanExplore(ZoneId) ? "닫힘" : "앞 구역 먼저";
    }

    private void MoveSelection(int direction)
    {
        _selectedIndex = (_selectedIndex + direction + _zoneIds.Length) % _zoneIds.Length;
    }

    /// <summary> GYH : 깃발 위치에 보상 상자를 놓는다 </summary>
    private static void SpawnRewardChest(ExplorationFlag flag)
    {
        LootData loot = Managers.Table.Loot.Get(1);
        PlayerInventory player = Object.FindObjectOfType<PlayerInventory>();

        if (flag == null || loot == null || player == null)
        {
            return;
        }

        PoolObj chestObject = Managers.Pool.Get(RewardChestPath);

        if (chestObject != null && chestObject.TryGetComponent(out ExplorationRewardChest chest))
        {
            int credit = Random.Range(loot.MinAmount, loot.MaxAmount + 1);
            chest.OpenChest(flag.RewardPoint.position, loot.CoinCount, credit, player.transform);
        }
    }

    // 깃발이 있어야 폭풍 해제 가능
    private bool CanStartStorm()
    {
        return Managers.Zone.IsOpened(ZoneId) && FindFlag() != null
            && Managers.Exploration.FogStorm.GetState(ZoneId) == FogStormState.None;
    }

    private static void StartStorm(int zoneId)
    {
        Managers.Exploration.FogStorm.TryTriggerWarning(new[] { zoneId }, Managers.Zone.IsOpened, true);
    }

    #region ===== 탐사도 =====

    private static int GetPercent(int zoneId)
    {
        return Mathf.RoundToInt(Managers.Exploration.GetProgress(zoneId) * 100f);
    }

    private static void AddPercent(int zoneId, int percent)
    {
        Managers.Exploration.SetProgress(zoneId, Mathf.Clamp(GetPercent(zoneId) + percent, 0, 100) / 100f);
    }

    #endregion ===== 탐사도 =====

    #region ===== 열고 닫기 =====

    /// <summary> GYH : 탐사도와 조명탑을 채워 구역을 연다 </summary>
    private static void OpenZone(int zoneId)
    {
        Managers.Exploration.SetProgress(zoneId, 1f);

        foreach (CurrencyCost cost in Table.Map[zoneId].GetCosts())
        {
            int remaining = Managers.Zone.GetRemaining(zoneId, cost.Type);

            if (remaining > 0)
            {
                Managers.Zone.TryDeposit(zoneId, cost.Type, remaining);
            }
        }
    }

    /// <summary> GYH : 구역과 뒤 구역을 같이 닫는다 </summary>
    private static void CloseZone(int zoneId)
    {
        ZoneSaveData saveData = new();
        Managers.Zone.Export(saveData);

        RemoveOpened(zoneId, saveData.OpenedZoneIds);
        saveData.Deposits.RemoveAll(deposit => !Table.CanExplore(deposit.ZoneId, saveData.OpenedZoneIds));
        Managers.Zone.Import(saveData);

        // 구역이 닫힌 뒤라야 탐사도가 내려감
        foreach (int id in Table.Map.Keys)
        {
            if (id == zoneId || (!Managers.Zone.IsOpened(id) && !Managers.Zone.CanExplore(id)))
            {
                Managers.Exploration.SetProgress(id, 0f);
            }
        }
    }

    /// <summary> GYH : 열린 목록에서 뒤 구역까지 뺀다 </summary>
    private static void RemoveOpened(int zoneId, List<int> openedIds)
    {
        if (!openedIds.Remove(zoneId))
        {
            return;
        }

        foreach (ZoneData zone in Table.Map.Values)
        {
            if (zone.RequiredZone1 == zoneId || zone.RequiredZone2 == zoneId)
            {
                RemoveOpened(zone.ID, openedIds);
            }
        }
    }

    #endregion ===== 열고 닫기 =====
}
#endif
