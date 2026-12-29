using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum FogStormState
{
    None,
    Warning,
    Active
}

/// <summary> KMJ: 개방 구역 안개 폭풍(전조 & 해제) 전담 클래스 </summary>

public class ExplorationFogStorm 
{
    public event Action<int, FogStormState> OnStateChanged;

    private const float CheckInterval = 60f;
    private const float TriggerChance = 0.35f;
    private const float WarningDuration = 15f;
    private const int PreventBonusCredit = 150;
    private const int ClearBonusCredit = 100;

    private const float ActivePenaltyInterval = 10f; // 디메리트 발생 주기 (초)
    private const int ActivePenaltyCredit = 20;      // 폭풍 구역당 차감 크레딧

    private float _penaltyTimer;

    private readonly Dictionary<int, FogStormState> _states = new();
    private readonly Dictionary<int, float> _warningTimers = new();
    private readonly List<int> _keysCache = new();

    private float _checkTimer;

    public FogStormState GetState(int zoneId)
    {
        return _states.TryGetValue(zoneId, out FogStormState state) ? state : FogStormState.None;
    }

    public void Clear()
    {
        _states.Clear();
        _warningTimers.Clear();
        _checkTimer = 0f;
        _penaltyTimer = 0f;
    }

    public void Update(float deltaTime, IEnumerable<int> zoneIds, Func<int, bool> isValidCandidate)
    {
        _checkTimer += deltaTime;
        if (_checkTimer >= CheckInterval)
        {
            _checkTimer = 0f;
            TryTriggerWarning(zoneIds, isValidCandidate, force: false);
        }

        UpdateActiveStormPenalty(deltaTime);

        if (_warningTimers.Count == 0)
        {
            return;
        }

        _keysCache.Clear();
        _keysCache.AddRange(_warningTimers.Keys);

        for (int i = 0; i < _keysCache.Count; i++)
        {
            int zoneId = _keysCache[i];
            float remaining = _warningTimers[zoneId] - deltaTime;

            if (remaining > 0f)
            {
                _warningTimers[zoneId] = remaining;
                continue;
            }

            _warningTimers.Remove(zoneId);
            ActivateStorm(zoneId);
        }
    }

    /// <summary> KMJ: 폭풍(Active) 상태인 구역 수에 비례해 일정 주기로 크레딧 차감 </summary>
    private void UpdateActiveStormPenalty(float deltaTime)
    {
        int activeCount = 0;
        foreach (FogStormState state in _states.Values)
        {
            if (state == FogStormState.Active)
            {
                activeCount++;
            }
        }

        if (activeCount == 0)
        {
            _penaltyTimer = 0f;
            return;
        }

        _penaltyTimer += deltaTime;
        if (_penaltyTimer < ActivePenaltyInterval)
        {
            return;
        }

        _penaltyTimer = 0f;
        int totalPenalty = ActivePenaltyCredit * activeCount;

        // 프로젝트의 재화 차감 메서드명(TrySpend / Spend / Use 등)에 맞게 수정
        if (Managers.Currency != null && Managers.Currency.TrySpend(CurrencyType.Credit, totalPenalty))
        {
            Managers.UI?.OpenToastMessage($"안개 폭풍 피해! 크레딧 -{totalPenalty:N0} (활성 구역: {activeCount}곳)", allowDuplicate: true);
        }
    }

    public void TryTriggerWarning(IEnumerable<int> zoneIds, Func<int, bool> isValidCandidate, bool force)
    {
        if (!force && UnityEngine.Random.value > TriggerChance)
        {
            return;
        }

        List<int> candidates = new();
        foreach (int zoneId in zoneIds)
        {
            if (zoneId >= 2 && GetState(zoneId) == FogStormState.None && isValidCandidate(zoneId))
            {
                candidates.Add(zoneId);
            }
        }

        if (candidates.Count == 0)
        {
            return;
        }

        int targetZoneId = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        _states[targetZoneId] = FogStormState.Warning;
        _warningTimers[targetZoneId] = WarningDuration;

        OnStateChanged?.Invoke(targetZoneId, FogStormState.Warning);
        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.StormWarning);
        Managers.UI?.OpenToastMessage($"{targetZoneId}구역 차원 이상 징후 감지! ({Mathf.RoundToInt(WarningDuration)}초 내 깃발 확인)", allowDuplicate: true);
    }

    private void ActivateStorm(int zoneId)
    {
        _states[zoneId] = FogStormState.Active;
        OnStateChanged?.Invoke(zoneId, FogStormState.Active);
        Managers.UI?.OpenToastMessage($"{zoneId}구역에 차원의 안개 폭풍 발생! 깃발을 클릭하거나 방문해 해제하세요.", allowDuplicate: true);
    }

    public bool TryResolve(int zoneId)
    {
        FogStormState state = GetState(zoneId);
        if (state == FogStormState.None)
        {
            return false;
        }

        _states[zoneId] = FogStormState.None;
        _warningTimers.Remove(zoneId);
        OnStateChanged?.Invoke(zoneId, FogStormState.None);

        if (state == FogStormState.Warning)
        {
            Managers.Currency?.Add(CurrencyType.Credit, PreventBonusCredit);
            Managers.UI?.OpenToastMessage($"{zoneId}구역 안개 폭풍 사전 차단! 보너스 크레딧 +{PreventBonusCredit:N0}", allowDuplicate: true);
        }
        else
        {
            Managers.Currency?.Add(CurrencyType.Credit, ClearBonusCredit);
            Managers.UI?.OpenToastMessage($"{zoneId}구역 안개 폭풍 해제! 보너스 크레딧 +{ClearBonusCredit:N0}", allowDuplicate: true);
        }

        return true;
    }
}
