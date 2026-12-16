#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary> GYH : 고른 구역의 탐사도를 바꾸고 구역을 열고 닫는다 </summary>
public class ZoneCheat : BaseCheat
{
    private const string RewardChestPath = ResourceKey.Path.Prefab + "Exploration/ExplorationRewardChest";

    private int[] _zoneIds = { };
    private ExplorationFlag[] _flags = { };
    private int _selectedIndex;
    private string _progressInput = "20";

    public override string Title => $"구역 ({Managers.Zone.OpenedCount} / {Managers.Zone.TotalCount} 열림)";

    public override bool IsAvailable => IsInGame && _zoneIds.Length > 0;

    private static ZoneTable Table => Managers.Table.Zone;

    public override void Refresh()
    {
        // 시작 구역은 늘 열려 있어 제외
        _zoneIds = Table.Map.Keys.Where(id => id != Table.StartZoneId).OrderBy(id => id).ToArray();
        _flags = Object.FindObjectsOfType<ExplorationFlag>(true);
    }

    public override void Draw()
    {
        int zoneId = _zoneIds[_selectedIndex];
        bool isOpened = Managers.Zone.IsOpened(zoneId);
        bool canExplore = Managers.Zone.CanExplore(zoneId);

        GUILayout.BeginHorizontal();
        DrawButton("<", () => MoveSelection(-1), true, GUILayout.Width(50f));
        DrawLabel($"{zoneId}구역 {Table.Map[zoneId].Name} ({GetStateText(isOpened, canExplore)})");
        DrawButton(">", () => MoveSelection(1), true, GUILayout.Width(50f));
        GUILayout.EndHorizontal();

        DrawAmountRow($"탐사도 {GetPercent(zoneId)}%", ref _progressInput,
            percent => AddPercent(zoneId, -percent), percent => AddPercent(zoneId, percent), canExplore);

        GUILayout.BeginHorizontal();
        DrawButton("구역 열기", () => OpenZone(zoneId), canExplore);
        DrawButton("구역 닫기", () => CloseZone(zoneId), isOpened);

        ExplorationFlag flag = _flags.FirstOrDefault(item => item != null && item.isActiveAndEnabled && item.ZoneId == zoneId);

        if (flag != null)
        {
            DrawButton("보상 상자", () => SpawnRewardChest(flag));
        }

        GUILayout.EndHorizontal();
    }

    private static string GetStateText(bool isOpened, bool canExplore)
    {
        if (isOpened)
        {
            return "열림";
        }

        return canExplore ? "닫힘" : "앞 구역 먼저";
    }

    private void MoveSelection(int direction)
    {
        _selectedIndex = (_selectedIndex + direction + _zoneIds.Length) % _zoneIds.Length;
    }

    /// <summary> GYH : 깃발 자리에 탐사 보상 상자를 놓는다 </summary>
    private static void SpawnRewardChest(ExplorationFlag flag)
    {
        LootData loot = Managers.Table.Loot.Get(1);
        PlayerInventory player = Object.FindObjectOfType<PlayerInventory>();

        if (loot == null || player == null)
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

    /// <summary> GYH : 탐사도와 조명탑을 채워 게임에서 여는 순서 그대로 연다 </summary>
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

    /// <summary> GYH : 구역을 닫는다. 이 구역이 있어야 열리는 뒤 구역도 같이 닫는다 </summary>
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

    /// <summary> GYH : 열린 구역 목록에서 이 구역과 뒤 구역을 뺀다 </summary>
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
