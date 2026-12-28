using System.Collections.Generic;
using UnityEngine;

/// <summary> YSW : 구역 경계의 조명탑. 탐사도 100%에 나타나고, 사령관이 위에 서 있으면 등짐에서 필요한 자원만 받는다 (ZONE-03) </summary>
public sealed class ZoneLighthouse : BaseZoneDepositSite
{
    #region ===== 인스펙터 설정 =====

    [SerializeField, Min(1), Tooltip("열 구역 ID (Zone.csv)")]
    private int _zoneId = 2;

    #endregion ===== 인스펙터 설정 =====

    private ExplorationManager _exploration;

    public override int ZoneId => _zoneId;

    #region ===== 이벤트 =====

    /// <summary> YSW : 탐사도는 D의 Managers.Exploration이 갖고 있다 </summary>
    protected override void OnSubscribeEvents(ZoneManager zone)
    {
        if (zone != null)
        {
            zone.OnDeposited += HandleDeposited;
        }

        _exploration = Managers.Exploration;

        if (_exploration != null)
        {
            _exploration.OnExplorationUpdated += HandleExplorationUpdated;
        }
    }

    protected override void OnUnsubscribeEvents(ZoneManager zone)
    {
        if (zone != null)
        {
            zone.OnDeposited -= HandleDeposited;
        }

        if (_exploration != null)
        {
            _exploration.OnExplorationUpdated -= HandleExplorationUpdated;
            _exploration = null;
        }
    }

    private void HandleDeposited(int zoneId, CurrencyType type, int deposited)
    {
        if (zoneId == _zoneId)
        {
            RaiseDeposited(type, deposited);
        }
    }

    private void HandleExplorationUpdated(int zoneId, float progress, FogState fogState)
    {
        if (zoneId == _zoneId)
        {
            Refresh(isLoad: false);
        }
    }

    #endregion ===== 이벤트 =====

    #region ===== 상태와 투입 =====

    /// <summary> YSW : 구역이 열렸으면 불이 켜지고, 탐사 조건과 탐사도 100%를 채우면 자원을 받는다 </summary>
    protected override SiteState EvaluateState()
    {
        ZoneManager zone = Zone;

        if (zone == null)
        {
            return SiteState.Hidden;
        }

        if (zone.IsOpened(_zoneId))
        {
            return SiteState.Done;
        }

        return zone.CanExplore(_zoneId) && IsExplorationComplete()
            ? SiteState.Ready
            : SiteState.Hidden;
    }

    /// <summary> YSW : 탐사도는 D의 ExplorationManager가 갖고 있다 </summary>
    private bool IsExplorationComplete()
    {
        return _exploration != null && _exploration.GetProgress(_zoneId) >= 1f;
    }

    protected override bool CanDeposit(CurrencyType type)
    {
        return Zone != null && Zone.CanDeposit(_zoneId, type);
    }

    /// <summary> YSW : 구역이 열리면 이 안에서 OnZoneOpened가 와서 조명탑이 Done이 된다 </summary>
    protected override bool TryDeposit(CurrencyType type)
    {
        return Zone != null && Zone.TryDeposit(_zoneId, type, 1);
    }

    /// <summary> GYH : 다른 자원을 다 채웠고 크레딧이 충분하면 한 번에 낸다 </summary>
    protected override bool TryDepositCredit()
    {
        if (!CanDeposit(CurrencyType.Credit))
        {
            return false;
        }

        foreach (CurrencyCost cost in GetCosts())
        {
            if (cost.Type != CurrencyType.Credit && CanDeposit(cost.Type))
            {
                return false;
            }
        }

        int remaining = Zone.GetRemaining(_zoneId, CurrencyType.Credit);

        // 넣으면 구역이 열려 바로 저장되므로 먼저 차감
        return Managers.Currency.TrySpend(CurrencyType.Credit, remaining)
            && Zone.TryDeposit(_zoneId, CurrencyType.Credit, remaining);
    }

    public override List<CurrencyCost> GetCosts()
    {
        ZoneData data = Managers.Table?.Zone?.Get(_zoneId);
        return data != null ? data.GetCosts() : new List<CurrencyCost>();
    }

    public override int GetDeposited(CurrencyType type)
    {
        return Zone != null ? Zone.GetDeposited(_zoneId, type) : 0;
    }

    #endregion ===== 상태와 투입 =====

    #region ===== 인스펙터 단독 테스트용 ContextMenu =====

#if UNITY_EDITOR
    [ContextMenu("Test: 이 구역 탐사도 100%")]
    private void TestCompleteExploration()
    {
        Managers.Exploration?.SetProgress(_zoneId, 1f);
    }

    [ContextMenu("Test: 필요한 자원 1개씩 넣기")]
    private void TestDepositOneEach()
    {
        foreach (CurrencyCost cost in GetCosts())
        {
            Managers.Zone.TryDeposit(_zoneId, cost.Type, 1);
        }
    }

    [ContextMenu("Test: 남은 자원 모두 넣기")]
    private void TestFillAll()
    {
        foreach (CurrencyCost cost in GetCosts())
        {
            int remaining = Managers.Zone.GetRemaining(_zoneId, cost.Type);

            if (remaining > 0)
            {
                Managers.Zone.TryDeposit(_zoneId, cost.Type, remaining);
            }
        }
    }
#endif

    #endregion ===== 인스펙터 단독 테스트용 ContextMenu =====
}
