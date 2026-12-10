using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 전체 구역 탐사도, 파견 상태, 안개 상태 동기화 및 깃발 클릭 선택을 총괄하는 매니저 </summary>
public class ExplorationManager : MonoBehaviour
{
    #region ==== 싱글톤 및 이벤트 ====
    public static ExplorationManager Instance { get; private set; }

    /// <summary> KMJ: (zoneId, progress, fogState) 변경 시 발행 </summary>
    public event Action<int, float, FogState> OnExplorationUpdated;

    /// <summary> KMJ: 구역 개방 조건 변경(새 깃발 활성화) 시 발행 </summary>
    public event Action OnFlagConditionChanged;

    /// <summary> KMJ: 탐사원 귀환 시 전리품 정산(EXP-05) 연동을 위한 이벤트 </summary>
    public event Action<int, int> OnExplorerMissionCompleted;
    #endregion

    #region ===== 필드 =====
    private readonly Dictionary<int, ZoneExplorationState> _zoneStates = new();
    private readonly Dictionary<int, List<ExplorerMissionInfo>> _activeMissions = new();
    private readonly HashSet<int> _openedZones = new() { 1 }; // 1구역은 기본 개방
    private ExplorationFlag _selectedFlag;
    #endregion

    #region ===== 유니티 생명주기 =====
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializeStates();
    }

    private void Update()
    {
        UpdateActiveMissions(Time.deltaTime);
        HandleFlagWorldClick();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    #region ===== 초기화 및 이벤트 구독 =====
    /// <summary> KMJ: CSV 테이블 기준으로 구역별 초기 탐사 상태 구성 </summary>
    private void InitializeStates()
    {
        _zoneStates.Clear();
        _activeMissions.Clear();

        if (Managers.Table == null || Managers.Table.Exploration == null)
        {
            CPrint.Error("[ExplorationManager] ExplorationTable이 로드되지 않았습니다.");
            return;
        }

        foreach (ExplorationData row in Managers.Table.Exploration.Map.Values)
        {
            ZoneExplorationState state = new()
            {
                ZoneId = row.ZoneId,
                Progress = 0f,
                IsOpened = _openedZones.Contains(row.ZoneId),
                CurrentFogState = _openedZones.Contains(row.ZoneId) ? FogState.Cleared : FogState.Locked
            };

            _zoneStates[row.ZoneId] = state;
            _activeMissions[row.ZoneId] = new List<ExplorerMissionInfo>();
        }
    }

    private void SubscribeEvents()
    {
    }

    private void UnsubscribeEvents()
    {
        if (Managers.Event != null)
        {
        }
    }
    #endregion

    #region ===== 깃발 마우스 클릭 라우팅 =====
    /// <summary> KMJ: 월드 짧은 클릭이 발생한 프레임에만 1회 레이캐스트하여 깃발 UI 열기/닫기 제어 </summary>
    private void HandleFlagWorldClick()
    {
        if (Managers.Input == null || !Managers.Input.WorldClick)
        {
            return;
        }

        if (Camera.main == null)
        {
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            ExplorationFlag clickedFlag = hit.collider.GetComponent<ExplorationFlag>();
            if (clickedFlag != null)
            {
                if (_selectedFlag != null && _selectedFlag != clickedFlag)
                {
                    _selectedFlag.CloseFlagPopup();
                }

                _selectedFlag = clickedFlag;
                _selectedFlag.OpenFlagPopup();
                return;
            }
        }

        if (_selectedFlag != null)
        {
            _selectedFlag.CloseFlagPopup();
            _selectedFlag = null;
        }
    }

    /// <summary> KMJ: 팝업 닫기 버튼이나 ESC 키로 닫혔을 때 선택 참조 정리 </summary>
    public void ClearSelectedFlag(ExplorationFlag flag)
    {
        if (_selectedFlag == flag)
        {
            _selectedFlag = null;
        }
    }
    #endregion

    #region ===== 탐사 진행 및 C 파트 연동 API =====
    /// <summary> KMJ: C 파트(탐사원 AI)에서 탐사원 파견 시작 시 호출 </summary>
    public bool AssignExplorer(int zoneId, int explorerId, float durationMultiplier = 1f)
    {
        if (!_zoneStates.ContainsKey(zoneId))
        {
            CPrint.Warning($"[ExplorationManager] 존재하지 않는 구역 ID입니다: {zoneId}");
            return false;
        }

        if (!IsZoneFlagAccessible(zoneId))
        {
            CPrint.Warning($"[ExplorationManager] 아직 접근할 수 없는 구역입니다: {zoneId}");
            return false;
        }

        ExplorationData data = GetExplorationData(zoneId);
        if (data == null)
        {
            return false;
        }

        float finalDuration = Mathf.Max(1f, data.ExploreDuration * durationMultiplier);
        ExplorerMissionInfo mission = new()
        {
            ExplorerId = explorerId,
            TotalDuration = finalDuration,
            RemainingTime = finalDuration
        };

        _activeMissions[zoneId].Add(mission);
        CPrint.Log($"[ExplorationManager] {zoneId}구역 탐사원({explorerId}) 파견 시작. 소요시간: {finalDuration}초");
        return true;
    }

    /// <summary> KMJ: C 파트(탐사원 AI)에서 귀환 완료 시 직접 호출하거나 타이머 만료 시 처리 </summary>
    public void OnExplorerReturned(int zoneId, int explorerId)
    {
        if (_activeMissions.TryGetValue(zoneId, out List<ExplorerMissionInfo> list))
        {
            int idx = list.FindIndex(m => m.ExplorerId == explorerId);
            if (idx >= 0)
            {
                list.RemoveAt(idx);
            }
        }

        ExplorationData data = GetExplorationData(zoneId);
        float addAmount = data != null ? data.ProgressPerReturn : 0.1f;

        if (GetProgress(zoneId) < 1f)
        {
            AddProgress(zoneId, addAmount);
        }

        OnExplorerMissionCompleted?.Invoke(zoneId, explorerId);
        CPrint.Log($"[ExplorationManager] {zoneId}구역 탐사원({explorerId}) 귀환 완료. 현재 탐사도: {GetProgress(zoneId):P0}");
    }

    private void UpdateActiveMissions(float deltaTime)
    {
        foreach (var kvp in _activeMissions)
        {
            int zoneId = kvp.Key;
            List<ExplorerMissionInfo> missions = kvp.Value;

            for (int i = missions.Count - 1; i >= 0; i--)
            {
                missions[i].RemainingTime -= deltaTime;
                if (missions[i].RemainingTime <= 0f)
                {
                    int finishedExplorerId = missions[i].ExplorerId;
                    missions.RemoveAt(i);
                    OnExplorerReturned(zoneId, finishedExplorerId);
                }
            }
        }
    }

    /// <summary> KMJ: 탐사도 가산 (추후 사령관 탐사, 지도 조각, 치트 등에서 호출) </summary>
    public void AddProgress(int zoneId, float deltaProgress)
    {
        if (!_zoneStates.TryGetValue(zoneId, out ZoneExplorationState state))
        {
            return;
        }

        if (state.IsOpened || state.Progress >= 1f)
        {
            return;
        }

        float nextProgress = Mathf.Clamp01(state.Progress + deltaProgress);
        SetProgress(zoneId, nextProgress);
    }

    /// <summary> KMJ: 탐사도 직접 설정 (저장/불러오기 및 오프라인 정산 동기화용) </summary>
    public void SetProgress(int zoneId, float progress, bool isOpened = false)
    {
        if (!_zoneStates.TryGetValue(zoneId, out ZoneExplorationState state))
        {
            return;
        }

        state.Progress = Mathf.Clamp01(progress);
        if (isOpened)
        {
            state.IsOpened = true;
            _openedZones.Add(zoneId);
        }

        state.CurrentFogState = EvaluateFogState(state.Progress, state.IsOpened);
        RaiseExplorationUpdated(zoneId, state.Progress, state.CurrentFogState);
    }
    #endregion

    #region ===== E 파트(구역 개방) 및 조건 판정 API =====
    /// <summary> KMJ: E 파트 조명탑 구역 개방 완료 시 호출 </summary>
    public void SetZoneOpened(int zoneId)
    {
        _openedZones.Add(zoneId);

        if (_zoneStates.TryGetValue(zoneId, out ZoneExplorationState state))
        {
            state.Progress = 1f;
            state.IsOpened = true;
            state.CurrentFogState = FogState.Cleared;
            RaiseExplorationUpdated(zoneId, state.Progress, state.CurrentFogState);
        }

        OnFlagConditionChanged?.Invoke();
        CPrint.Log($"[ExplorationManager] {zoneId}구역 개방 완료 및 안개 제거 신호 처리.");
    }

    /// <summary> KMJ: 열린 구역과 맞닿아 깃발이 노출되어야 하는 구역인지 판정 </summary>
    public bool IsFlagVisible(int zoneId)
    {
        if (_openedZones.Contains(zoneId))
        {
            return false;
        }

        ExplorationData data = GetExplorationData(zoneId);
        if (data == null)
        {
            return false;
        }

        // 6구역(심장부)은 4구역과 5구역이 모두 열려야 진입 가능
        if (zoneId == 6)
        {
            return _openedZones.Contains(4) && _openedZones.Contains(5);
        }

        return _openedZones.Contains(data.RequiredOpenedZoneId);
    }

    public bool IsZoneFlagAccessible(int zoneId)
    {
        return IsFlagVisible(zoneId);
    }

    private FogState EvaluateFogState(float progress, bool isOpened)
    {
        if (isOpened)
        {
            return FogState.Cleared;
        }

        if (progress >= 1f)
        {
            return FogState.ReadyToOpen;
        }

        return FogState.Locked;
    }

    private void RaiseExplorationUpdated(int zoneId, float progress, FogState fogState)
    {
        OnExplorationUpdated?.Invoke(zoneId, progress, fogState);
    }
    #endregion

    #region ===== 조회용 프로퍼티 및 헬퍼 =====
    public float GetProgress(int zoneId)
    {
        return _zoneStates.TryGetValue(zoneId, out ZoneExplorationState state) ? state.Progress : 0f;
    }

    public FogState GetFogState(int zoneId)
    {
        return _zoneStates.TryGetValue(zoneId, out ZoneExplorationState state) ? state.CurrentFogState : FogState.Locked;
    }

    public int GetAssignedExplorerCount(int zoneId)
    {
        return _activeMissions.TryGetValue(zoneId, out List<ExplorerMissionInfo> list) ? list.Count : 0;
    }

    public IReadOnlyList<ExplorerMissionInfo> GetActiveMissions(int zoneId)
    {
        if (_activeMissions.TryGetValue(zoneId, out List<ExplorerMissionInfo> list))
        {
            return list;
        }

        return Array.Empty<ExplorerMissionInfo>();
    }

    public ExplorationData GetExplorationData(int zoneId)
    {
        if (Managers.Table == null || Managers.Table.Exploration == null)
        {
            return null;
        }

        foreach (ExplorationData row in Managers.Table.Exploration.Map.Values)
        {
            if (row.ZoneId == zoneId)
            {
                return row;
            }
        }

        return null;
    }
    #endregion

    #region ===== 인스펙터 단독 테스트용 ContextMenu =====
    [ContextMenu("Test: 2구역 탐사도 +10%")]
    private void TestAddProgressZone2()
    {
        AddProgress(2, 0.1f);
    }

    [ContextMenu("Test: 2구역 강제 개방")]
    private void TestOpenZone2()
    {
        SetZoneOpened(2);
    }
    #endregion
}
