using System.Collections.Generic;
using UnityEngine;

/// <summary> YSW : 심장부의 비콘. 구역이 열리면 나타나고, 공명석을 다 채우면 가동되어 개척을 마친다 (ZONE-06) </summary>
// 구역 ID와 비용은 Zone.csv에서 BeaconCostAmount가 있는 구역을 읽는다. 씬에 하나만 둔다
public sealed class ZoneBeacon : BaseZoneDepositSite
{
    public override int ZoneId => Zone != null ? Zone.BeaconZoneId : 0;

    /// <summary> YSW : 비콘이 가동되어 개척을 마쳤는지 </summary>
    public bool IsActivated => State == SiteState.Done;

    #region ===== 이벤트 =====

    protected override void OnSubscribeEvents(ZoneManager zone)
    {
        if (zone == null)
        {
            CPrint.Error("[ZoneBeacon] Managers.Zone이 없어 비콘 상태를 맞출 수 없습니다.");
            return;
        }

        zone.OnBeaconDeposited += HandleBeaconDeposited;
        zone.OnBeaconActivated += HandleBeaconActivated;
    }

    protected override void OnUnsubscribeEvents(ZoneManager zone)
    {
        if (zone == null)
        {
            return;
        }

        zone.OnBeaconDeposited -= HandleBeaconDeposited;
        zone.OnBeaconActivated -= HandleBeaconActivated;
    }

    private void HandleBeaconDeposited(CurrencyType type, int deposited)
    {
        RaiseDeposited(type, deposited);
    }

    private void HandleBeaconActivated()
    {
        Refresh(isLoad: false);
    }

    #endregion ===== 이벤트 =====

    #region ===== 상태와 투입 =====

    /// <summary> YSW : 비콘이 있는 구역이 열리면 자원을 받고, 가동하면 불이 켜진다 </summary>
    protected override SiteState EvaluateState()
    {
        ZoneManager zone = Zone;

        if (zone == null)
        {
            return SiteState.Hidden;
        }

        if (zone.IsBeaconActivated)
        {
            return SiteState.Done;
        }

        return zone.IsOpened(zone.BeaconZoneId) ? SiteState.Ready : SiteState.Hidden;
    }

    protected override bool CanDeposit(CurrencyType type)
    {
        return Zone != null && Zone.CanDepositBeacon(type);
    }

    /// <summary> YSW : 다 채우면 이 안에서 OnBeaconActivated가 와서 비콘이 Done이 된다 </summary>
    protected override bool TryDeposit(CurrencyType type)
    {
        return Zone != null && Zone.TryDepositBeacon(type, 1);
    }

    public override List<CurrencyCost> GetCosts()
    {
        return Zone != null ? Zone.GetBeaconCosts() : new List<CurrencyCost>();
    }

    public override int GetDeposited(CurrencyType type)
    {
        return Zone != null ? Zone.GetBeaconDeposited(type) : 0;
    }

    #endregion ===== 상태와 투입 =====

    #region ===== 인스펙터 단독 테스트용 ContextMenu =====

#if UNITY_EDITOR
    [ContextMenu("Test: 비콘 구역까지 모두 열기")]
    private void TestOpenBeaconZone()
    {
        ZoneTable table = Managers.Table?.Zone;

        if (table == null)
        {
            return;
        }

        // 선행 구역부터 열리도록 ID 순서로 채운다
        foreach (int zoneId in table.Map.Keys)
        {
            foreach (CurrencyCost cost in table.Get(zoneId).GetCosts())
            {
                int remaining = Managers.Zone.GetRemaining(zoneId, cost.Type);

                if (remaining > 0)
                {
                    Managers.Zone.TryDeposit(zoneId, cost.Type, remaining);
                }
            }
        }
    }

    [ContextMenu("Test: 비콘에 10개 넣기")]
    private void TestDepositTen()
    {
        foreach (CurrencyCost cost in GetCosts())
        {
            int amount = Mathf.Min(10, Managers.Zone.GetBeaconRemaining(cost.Type));

            if (amount > 0)
            {
                Managers.Zone.TryDepositBeacon(cost.Type, amount);
            }
        }
    }

    [ContextMenu("Test: 비콘 가동")]
    private void TestActivate()
    {
        foreach (CurrencyCost cost in GetCosts())
        {
            int remaining = Managers.Zone.GetBeaconRemaining(cost.Type);

            if (remaining > 0)
            {
                Managers.Zone.TryDepositBeacon(cost.Type, remaining);
            }
        }
    }
#endif

    #endregion ===== 인스펙터 단독 테스트용 ContextMenu =====
}
