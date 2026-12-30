using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary> GYH : 구역 하나의 오프라인 탐사도 </summary>
public readonly struct OfflineExploration
{
    public int ZoneId { get; }
    public float Before { get; }

    /// <summary> GYH : 더할 탐사도. 다 채운 구역은 1 </summary>
    public float Gain { get; }

    public float After => Mathf.Min(1f, Before + Gain);

    public OfflineExploration(int zoneId, float before, float gain)
    {
        ZoneId = zoneId;
        Before = before;
        Gain = gain;
    }
}

/// <summary> GYH : 오프라인 보상을 계산하고 지급한다 </summary>
public class OfflineSettlement
{
    // Crew.csv의 채집원 ID
    private const int GathererId = 1;

    private readonly OfflineData _offline;
    private readonly ResourceStock _stock;
    private readonly double _workSeconds;
    private readonly Dictionary<CurrencyType, int> _gathered = new();
    private readonly List<OfflineExploration> _explorations = new();

    /// <summary> GYH : 최대 시간까지만 센 비운 시간(초) </summary>
    public long AwaySeconds { get; }
    public int MaxSeconds => _offline.MaxSeconds;

    /// <summary> GYH : 노드를 맡아 일한 채집원 수 </summary>
    public int GathererCount { get; private set; }
    public int ExplorerCount { get; private set; }
    public long Credit { get; private set; }

    /// <summary> GYH : 보관할 자원 개수. 못 넣는 것도 포함 </summary>
    public IReadOnlyDictionary<CurrencyType, int> Gathered => _gathered;
    public IReadOnlyList<OfflineExploration> Explorations => _explorations;
    public bool IsEmpty => Credit <= 0 && _gathered.Count == 0 && _explorations.Count == 0;

    public OfflineSettlement(long awaySeconds, OfflineData offline, ResourceStock stock)
    {
        _offline = offline;
        AwaySeconds = Math.Min(awaySeconds, offline.MaxSeconds);
        _workSeconds = AwaySeconds * (double)offline.Efficiency;
        _stock = stock;
    }

    /// <summary> GYH : 채집 보상을 계산한다. 표가 없으면 false </summary>
    public bool SettleGathering(GatherOrder gatherOrder, int gathererLevel)
    {
        CrewData gatherer = Managers.Table.Crew.Get(GathererId);
        GatheringData gathering = gatherer == null ? null : Managers.Table.Gathering.Get(gatherer.GatheringSettingsId);
        CrewUpgradeData upgrade = Managers.Table.CrewUpgrade.GetByRole(ECrewType.Gatherer);

        if (gathering == null || upgrade == null)
        {
            CPrint.Error("[OfflineSettlement] 채집원 표가 없어 채집을 정산하지 않습니다.");
            return false;
        }

        // GatherAgent의 운반량 계산과 같은 식
        int carryCapacity = gatherer.CarryCapacity + gathererLevel * upgrade.CarryBonusPerLevel;
        double gatherInterval = (double)gathering.Interval / gathering.Amount;
        double soldCount = 0;

        foreach (CurrencyType type in ResourceStock.Types)
        {
            int restCount = gatherOrder.GetCount(type);
            double itemCount = 0;

            foreach (OfflineZoneData zone in Managers.Table.OfflineZone.Map.Values)
            {
                if (zone.NodeId == 0 || !Managers.Zone.IsOpened(zone.ID))
                {
                    continue;
                }

                NodeData node = Managers.Table.Node.Get(zone.NodeId);

                if (node == null)
                {
                    CPrint.Error($"[OfflineSettlement] {zone.ID}구역 노드 표가 없어 채집을 정산하지 않습니다.");
                    return false;
                }

                if (node.Resource != type)
                {
                    continue;
                }

                // 노드 하나에 한 명만 일함
                int workerCount = Math.Min(restCount, zone.NodeCount);
                itemCount += GetItemsPerSecond(zone, node, carryCapacity, gatherInterval, workerCount) * _workSeconds;
                restCount -= workerCount;
                GathererCount += workerCount;
            }

            if (!gatherOrder.IsStored(type))
            {
                soldCount += itemCount;
            }
            else if (itemCount >= 1)
            {
                _gathered[type] = (int)itemCount;
            }
        }

        Credit = (long)(soldCount * _offline.CreditPerItem);
        return true;
    }

    /// <summary> GYH : 1초에 캐는 개수를 반환한다 </summary>
    private static double GetItemsPerSecond(OfflineZoneData zone, NodeData node, int carryCapacity, double gatherInterval,
        int workerCount)
    {
        int tripCount = Mathf.CeilToInt((float)node.MaxAmount / carryCapacity);
        double clearSeconds = tripCount * zone.GatherTripSeconds + node.MaxAmount * gatherInterval;

        // 숙소로 돌아오는 동안에도 노드는 다시 참
        double waitSeconds = Math.Max(0, node.RespawnTime - zone.GatherTripSeconds / 2);

        // 노드가 남으면 기다리지 않고 옮겨서 채집
        return node.MaxAmount * Math.Min(workerCount / clearSeconds, zone.NodeCount / (clearSeconds + waitSeconds));
    }

    /// <summary> GYH : 오른 탐사도를 계산한다. 표가 없으면 false </summary>
    public bool SettleExploration(int explorerCount, int explorerLevel)
    {
        CrewUpgradeData upgrade = Managers.Table.CrewUpgrade.GetByRole(ECrewType.Explorer);

        if (upgrade == null)
        {
            CPrint.Error("[OfflineSettlement] 탐사원 강화 표가 없어 탐사를 정산하지 않습니다.");
            return false;
        }

        // ExplorationManager의 파견 시간 계산과 같은 식
        double durationRate = Math.Pow(1 - upgrade.ExploreTimeReductionPerLevel, explorerLevel);
        double restSeconds = _workSeconds * explorerCount;

        // 번호가 낮은 구역부터 탐사
        foreach (OfflineZoneData zone in Managers.Table.OfflineZone.Map.Values)
        {
            ExplorationData exploration = Managers.Exploration.GetExplorationData(zone.ID);
            float before = Managers.Exploration.GetProgress(zone.ID);

            if (exploration == null || before >= 1f || !Managers.Exploration.IsZoneFlagAccessible(zone.ID))
            {
                continue;
            }

            double tripSeconds = exploration.ExploreDuration * durationRate + zone.ExploreTripSeconds;
            int needCount = Mathf.CeilToInt((1f - before) / exploration.ProgressPerReturn - 0.001f);
            int returnCount = (int)Math.Min(needCount, restSeconds / tripSeconds);

            if (returnCount > 0)
            {
                // 소수 오차로 100%에 못 미치는 것 방지
                _explorations.Add(new OfflineExploration(zone.ID, before,
                    returnCount == needCount ? 1f : returnCount * exploration.ProgressPerReturn));
                ExplorerCount = explorerCount;
            }

            if (returnCount < needCount)
            {
                break;
            }

            restSeconds -= returnCount * tripSeconds;
        }

        return true;
    }

    /// <summary> GYH : 보관함에 들어가는 개수를 반환한다 </summary>
    public IReadOnlyDictionary<CurrencyType, int> GetStorable()
    {
        return _stock == null ? _gathered : _stock.GetStorable(_gathered);
    }

    /// <summary> GYH : 보상을 지급한다 </summary>
    public void Receive()
    {
        Managers.Currency.Add(CurrencyType.Credit, Credit);

        foreach (KeyValuePair<CurrencyType, int> item in GetStorable())
        {
            Managers.Currency.Add(item.Key, item.Value);
        }

        foreach (OfflineExploration exploration in _explorations)
        {
            Managers.Exploration.AddProgress(exploration.ZoneId, exploration.Gain);
        }
    }
}
