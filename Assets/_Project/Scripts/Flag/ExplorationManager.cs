using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 전체 구역 탐사도, 파견 상태, 안개 상태 동기화 및 깃발 클릭 선택을 총괄하는 매니저 </summary>
public class ExplorationManager 
{
    #region ==== 이벤트 ====
    /// <summary> KMJ: (zoneId, progress, fogState) 변경 시 발행 </summary>
    public event Action<int, float, FogState> OnExplorationUpdated;

    /// <summary> KMJ: 구역 개방 조건 변경(새 깃발 활성화) 시 발행 </summary>
    public event Action OnFlagConditionChanged;

    /// <summary> KMJ: 탐사원 귀환 시 전리품 정산 연동을 위한 이벤트 </summary>
    public event Action<int, int> OnExplorerMissionCompleted;
    #endregion

    #region ==== 상수 ====
    private const float LootDropChance = 0.2f;
    private const int TerrainDataLootId = 4;
    private const float TerrainDataBonusProgress = 0.15f; // 지형 데이터 발견 시 즉시 상승량 (+15%)
    private const string RewardChestPrefabPath = ResourceKey.Path.Prefab + "Exploration/ExplorationRewardChest";
    #endregion

    #region ==== 필드 ====
    private readonly Dictionary<int, ExplorationFlag> _flagsByZone = new();
    private Transform _playerTransform;
    private readonly Dictionary<int, ZoneExplorationState> _zoneStates = new();
    private readonly Dictionary<int, List<ExplorerMissionInfo>> _activeMissions = new();
    private ExplorationFlag _selectedFlag;
    private bool _isInitialized;
    private CrewUpgrade _crewUpgrade;

    public ExplorationFogStorm FogStorm { get; } = new();
    #endregion

    #region ===== 프레임워크 생명주기 (Managers에서 호출) =====
    public void Init()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;
        InitializeStates();
        SubscribeEvents();
    }

    public void OnUpdate(float deltaTime)
    {
        if (!_isInitialized)
        {
            return;
        }

        UpdateActiveMissions(deltaTime);
        HandleFlagWorldClick();

        HandleEditorTestInput();

        FogStorm.Update(deltaTime, _zoneStates.Keys, z => IsZoneOpened(z) && _flagsByZone.ContainsKey(z));
    }

    public void Clear()
    {
        UnsubscribeEvents();
        _zoneStates.Clear();
        _activeMissions.Clear();
        _selectedFlag = null;
        _playerTransform = null;
        _isInitialized = false;
        FogStorm.Clear();
    }
    #endregion

    #region ===== 초기화 및 이벤트 구독 =====
    /// <summary> KMJ: CSV 테이블 기준으로 구역별 초기 탐사 상태 구성 </summary>
    private void InitializeStates()
    {
        _zoneStates.Clear();
        _activeMissions.Clear();
        FogStorm.Clear();

        if (Managers.Table == null || Managers.Table.Exploration == null)
        {
            CPrint.Error("[ExplorationManager] ExplorationTable이 로드되지 않았습니다.");
            return;
        }

        foreach (ExplorationData row in Managers.Table.Exploration.Map.Values)
        {
            bool isOpened = IsZoneOpened(row.ZoneId);
            ZoneExplorationState state = new()
            {
                ZoneId = row.ZoneId,
                Progress = isOpened ? 1f : 0f,
                IsOpened = isOpened,
                CurrentFogState = isOpened ? FogState.Cleared : FogState.Locked
            };

            _zoneStates[row.ZoneId] = state;
            _activeMissions[row.ZoneId] = new List<ExplorerMissionInfo>();
        }
    }

    private void SubscribeEvents()
    {
        if (Managers.Zone != null)
        {
            Managers.Zone.OnZoneOpened += HandleZoneOpened;
            Managers.Zone.OnStateLoaded += HandleZoneStateLoaded;
        }
    }

    private void UnsubscribeEvents()
    {
        if (Managers.Event != null)
        {
            if (Managers.Zone != null)
            {
                Managers.Zone.OnZoneOpened -= HandleZoneOpened;
                Managers.Zone.OnStateLoaded -= HandleZoneStateLoaded;
            }
        }
    }

    private void HandleZoneOpened(int zoneId)
    {
        SetZoneOpened(zoneId);
    }

    private void HandleZoneStateLoaded()
    {
        SyncAllZoneStates();
        OnFlagConditionChanged?.Invoke();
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
                if (FogStorm.TryResolve(clickedFlag.ZoneId))
                {
                    return;
                }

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
    public void SetCrewUpgrade(CrewUpgrade upgrade)
    {
        _crewUpgrade = upgrade;
    }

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

        if(_crewUpgrade == null)
        {
            return false;
        }

        int explorerLevel = _crewUpgrade.ExplorerLevel;

        CrewUpgradeData upgradeData = Managers.Table.CrewUpgrade.GetByRole(ECrewType.Explorer);

        if(upgradeData == null)
        {
            return false;
        }

        float reductionPerLevel = upgradeData.ExploreTimeReductionPerLevel;

        float durationValue = Mathf.Pow((1 - reductionPerLevel), explorerLevel);

        float finalDuration = Mathf.Max(1f, (data.ExploreDuration * durationMultiplier) * durationValue);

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
        TrySpawnExplorationRewardChest(zoneId);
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

        bool opened = isOpened || IsZoneOpened(zoneId);
        state.Progress = opened ? 1f : Mathf.Clamp01(progress);
        state.IsOpened = opened;
        state.CurrentFogState = EvaluateFogState(state.Progress, state.IsOpened);

        RaiseExplorationUpdated(zoneId, state.Progress, state.CurrentFogState);
    }
    #endregion

    #region ===== E 파트(구역 개방) 및 조건 판정 API =====
    /// <summary> KMJ: ZoneManager의 구역 개방 상태와 전체 탐사 상태를 일괄 동기화 </summary>
    public void SyncAllZoneStates()
    {
        foreach (var kvp in _zoneStates)
        {
            int zoneId = kvp.Key;
            ZoneExplorationState state = kvp.Value;

            if (IsZoneOpened(zoneId))
            {
                state.Progress = 1f;
                state.IsOpened = true;
                state.CurrentFogState = FogState.Cleared;
                RaiseExplorationUpdated(zoneId, state.Progress, state.CurrentFogState);
            }
        }
    }

    /// <summary> KMJ: E 파트 조명탑 구역 개방 완료 시 호출 </summary>
    public void SetZoneOpened(int zoneId)
    {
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

    /// <summary> KMJ: ZoneManager 기준으로 구역이 이미 개방되었는지 조회 </summary>
    public bool IsZoneOpened(int zoneId)
    {
        return Managers.Zone != null && Managers.Zone.IsOpened(zoneId);
    }

    /// <summary> KMJ: 열린 구역과 맞닿아 깃발이 노출되어야 하는 구역인지 판정 </summary>
    public bool IsFlagVisible(int zoneId)
    {
        return Managers.Zone != null && Managers.Zone.CanExplore(zoneId);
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

    #region ==== 탐사 보상 상자 연출 ====
    /// <summary> KMJ: 구역별 탐사 깃발 인스턴스 등록 </summary>
    public void RegisterFlag(int zoneId, ExplorationFlag flag)
    {
        if (flag != null)
        {
            _flagsByZone[zoneId] = flag;
        }
    }

    /// <summary> KMJ: 구역별 탐사 깃발 인스턴스 해제 </summary>
    public void UnregisterFlag(int zoneId, ExplorationFlag flag)
    {
        if (_flagsByZone.TryGetValue(zoneId, out ExplorationFlag current) && current == flag)
        {
            _flagsByZone.Remove(zoneId);
        }
    }

    /// <summary> KMJ: 탐사원 귀환 시 20% 확률로 보상 상자 스폰 판정 </summary>
    private void TrySpawnExplorationRewardChest(int zoneId)
    {
        if (UnityEngine.Random.value > LootDropChance)
        {
            return;
        }

        LootData lootData = PickRandomLootData();
        if (lootData == null)
        {
            return;
        }

        if (lootData.ID == TerrainDataLootId)
        {
            GrantTerrainData(zoneId, lootData.Name);
            return;
        }

        int creditAmount = UnityEngine.Random.Range(lootData.MinAmount, lootData.MaxAmount + 1);
        Vector3 spawnPos = GetRewardSpawnPosition(zoneId);
        Transform playerTarget = GetPlayerTransform();

        PoolObj chestPoolObj = Managers.Pool != null ? Managers.Pool.Get(RewardChestPrefabPath) : null;
        if (chestPoolObj == null)
        {
            // 프리팹 미배치 상태에서도 테스트 가능하도록 즉시 지급 폴백
            CPrint.Warning($"[ExplorationManager] 보상 상자 프리팹이 없어 즉시 지급합니다: {RewardChestPrefabPath}");
            Managers.Currency?.Add(CurrencyType.Credit, creditAmount);
            Managers.UI?.OpenToastMessage($"{lootData.Name} 발견! 크레딧 +{creditAmount:N0}", allowDuplicate: true);
            return;
        }

        ExplorationRewardChest chest = chestPoolObj.GetComponent<ExplorationRewardChest>();
        if (chest == null)
        {
            CPrint.Error("[ExplorationManager] 프리팹에 ExplorationRewardChest 컴포넌트가 없습니다.");
            Managers.Pool.Return(chestPoolObj);
            return;
        }

        string lootName = string.IsNullOrEmpty(lootData.Name) ? "탐사 보상 상자" : lootData.Name;
        chest.OpenChest(spawnPos, lootData.CoinCount, creditAmount, playerTarget, lootName);
    }

    /// <summary> KMJ: LootTable의 Weight를 반영해 전리품 1종을 랜덤 선택 </summary>
    private LootData PickRandomLootData()
    {
        if (Managers.Table == null || Managers.Table.Loot == null)
        {
            CPrint.Warning("[ExplorationManager] LootTable이 로드되지 않았습니다.");
            return null;
        }

        int totalWeight = 0;
        foreach (LootData row in Managers.Table.Loot.Map.Values)
        {
            if (row.Weight > 0)
            {
                totalWeight += row.Weight;
            }
        }

        if (totalWeight <= 0)
        {
            return Managers.Table.Loot.Get(1);
        }

        int roll = UnityEngine.Random.Range(0, totalWeight);
        int cumulative = 0;

        foreach (LootData row in Managers.Table.Loot.Map.Values)
        {
            if (row.Weight <= 0)
            {
                continue;
            }

            cumulative += row.Weight;
            if (roll < cumulative)
            {
                return row;
            }
        }

        return Managers.Table.Loot.Get(1);
    }

    /// <summary> KMJ: 지형 데이터 발견 시 해당 구역의 탐사도를 즉시 올려주고 알림 표시 </summary>
    private void GrantTerrainData(int zoneId, string lootName)
    {
        if (IsZoneOpened(zoneId) || GetProgress(zoneId) >= 1f)
        {
            Managers.UI?.OpenToastMessage($"{lootName} 발견! 이미 탐사가 완료된 구역입니다.", allowDuplicate: true);
            CPrint.Log($"[ExplorationManager] {zoneId}구역 {lootName} 발견 (이미 탐사 완료)");
            return;
        }

        AddProgress(zoneId, TerrainDataBonusProgress);

        float currentProgress = GetProgress(zoneId);
        int bonusPercent = Mathf.RoundToInt(TerrainDataBonusProgress * 100f);
        string message = currentProgress >= 1f ? $"{lootName} 발견! {zoneId}구역 탐사 완료 (개방 가능)" : $"{lootName} 발견! {zoneId}구역 탐사도 +{bonusPercent}%";

        Managers.UI?.OpenToastMessage(message, allowDuplicate: true);
        CPrint.Log($"[ExplorationManager] {zoneId}구역 {lootName} 발견! 탐사도 +{bonusPercent}% (현재: {currentProgress:P0})");
    }

    private Vector3 GetRewardSpawnPosition(int zoneId)
    {
        if (_flagsByZone.TryGetValue(zoneId, out ExplorationFlag flag) && flag != null)
        {
            CPrint.Log($"[SpawnDebug] zone={zoneId}, ref={flag.RewardPoint.name}, pos={flag.RewardPoint.position}");
            return flag.RewardPoint.position;
        }

        CPrint.Warning($"[SpawnDebug] zone={zoneId} 깃발이 등록되지 않아 (0,0,0) 반환");
        return Vector3.zero;
    }

    private Transform GetPlayerTransform()
    {
        if (_playerTransform == null)
        {
            PlayerInventory player = UnityEngine.Object.FindObjectOfType<PlayerInventory>();
            if (player != null)
            {
                _playerTransform = player.transform;
            }
        }

        return _playerTransform;
    }
    #endregion

    #region ===== 저장 =====

    /// <summary> GYH : 저장 칸에 아직 안 열린 구역의 탐사도를 적는다 </summary>
    public void Export(ExplorationSaveData saveData)
    {
        if (saveData == null)
        {
            CPrint.Error("[ExplorationManager] 적을 저장 칸이 null입니다.");
            return;
        }

        saveData.Zones = new List<ZoneProgressSaveData>();

        foreach (ZoneExplorationState state in _zoneStates.Values)
        {
            // 열린 구역은 구역 저장이 맡는다
            if (state.IsOpened || state.Progress <= 0f)
            {
                continue;
            }

            saveData.Zones.Add(new ZoneProgressSaveData { ZoneId = state.ZoneId, Progress = state.Progress });
        }
    }

    /// <summary> GYH : 안 열린 구역의 탐사도를 저장 칸의 값으로 바꾼다. 저장에 없으면 0으로 돌린다 </summary>
    // SetProgress가 구역이 열렸는지 보고 값을 정하니 구역을 불러온 뒤에 부른다
    public void Import(ExplorationSaveData saveData)
    {
        ResetProgress();

        if (saveData == null)
        {
            CPrint.Error("[ExplorationManager] 불러올 저장 칸이 null입니다.");
            return;
        }

        if (saveData.Zones == null)
        {
            return;
        }

        foreach (ZoneProgressSaveData zone in saveData.Zones)
        {
            if (!_zoneStates.ContainsKey(zone.ZoneId))
            {
                CPrint.Error($"[ExplorationManager] 저장 파일에 테이블에 없는 구역이 있습니다. {zone.ZoneId}");
                continue;
            }

            SetProgress(zone.ZoneId, zone.Progress);
        }
    }

    /// <summary> GYH : 파견을 비우고 안 열린 구역의 탐사도를 0으로 돌린다 </summary>
    private void ResetProgress()
    {
        // 남겨 두면 새 게임에서 옛 파견이 끝나 탐사도가 오른다
        foreach (List<ExplorerMissionInfo> missions in _activeMissions.Values)
        {
            missions.Clear();
        }

        foreach (int zoneId in _zoneStates.Keys)
        {
            SetProgress(zoneId, 0f);
        }

        FogStorm.Clear();
    }

    #endregion ===== 저장 =====

    #region ===== 테스트용 단축키 및 ContextMenu =====
    private void HandleEditorTestInput()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            AddProgress(2, 0.2f);
            CPrint.Log($"[Test F1] 2구역 탐사도: {GetProgress(2):P0} / 상태: {GetFogState(2)}");
        }
        else if (Input.GetKeyDown(KeyCode.F2))
        {
            TestOpenZone2();
            CPrint.Log("[Test F2] 2구역 강제 개방 완료");
        }
        else if (Input.GetKeyDown(KeyCode.F3))
        {
            AddProgress(3, 0.2f);
            CPrint.Log($"[Test F3] 3구역 탐사도: {GetProgress(3):P0} / 상태: {GetFogState(3)}");
        }

        if (Input.GetKeyDown(KeyCode.F4))
        {
            ResetExplorationForTest();
        }
        else if (Input.GetKeyDown(KeyCode.F5))
        {
            int dummyId = GetAssignedExplorerCount(2) + 1;
            AssignExplorer(2, dummyId);
        }
        else if (Input.GetKeyDown(KeyCode.F6))
        {
            TestSpawnRewardChestZone2();
        }
        else if (Input.GetKeyDown(KeyCode.F7))
        {
            FogStorm.TryTriggerWarning(_zoneStates.Keys, z => IsZoneOpened(z) && _flagsByZone.ContainsKey(z), force: true);
        }
    }

    [ContextMenu("Test: 2구역 탐사도 +20%")]
    private void TestAddProgressZone2()
    {
        AddProgress(2, 0.2f);
    }

    [ContextMenu("Test: 2구역 강제 개방")]
    private void TestOpenZone2()
    {
        if (Managers.Zone != null)
        {
            ZoneSaveData testSave = new()
            {
                OpenedZoneIds = new List<int> { 1, 2 }
            };
            Managers.Zone.Import(testSave);
        }
        else
        {
            SetZoneOpened(2);
        }
    }

    /// <summary> KMJ: 에디터 테스트용 탐사/구역 개방 상태 초기화 (1구역만 개방 상태로 복구) </summary>
    [ContextMenu("Test: 탐사 및 구역 상태 초기화 (F4)")]
    private void ResetExplorationForTest()
    {
        // 1. ZoneManager 개방 목록을 1구역만 열린 초기 상태로 덮어쓰기
        if (Managers.Zone != null)
        {
            ZoneSaveData resetSave = new()
            {
                OpenedZoneIds = new List<int> { 1 }
            };
            Managers.Zone.Import(resetSave);
        }

        // 2. _zoneStates 및 파견 미션 목록을 초기 테이블 상태(1구역만 개방, 나머지 0% 및 Locked)로 재구성
        InitializeStates();

        // 3. 모든 구역의 UI 및 안개 상태 갱신 이벤트 발행
        foreach (var kvp in _zoneStates)
        {
            RaiseExplorationUpdated(kvp.Key, kvp.Value.Progress, kvp.Value.CurrentFogState);
        }

        // 4. 모든 탐사 깃발 활성/비활성 상태 즉시 재계산
        OnFlagConditionChanged?.Invoke();

        CPrint.Log("[Test F4] 탐사 및 구역 상태 초기화 완료 (1구역만 개방 -> 2번 깃발 활성화)");
    }

    /// <summary> KMJ: 에디터 테스트용 2구역 보상 상자 강제 스폰 (F6) </summary>
    private void TestSpawnRewardChestZone2()
    {
        LootData lootData = PickRandomLootData();
        if (lootData == null)
        {
            CPrint.Warning("[Test F6] LootTable에서 전리품 데이터를 찾을 수 없습니다.");
            return;
        }

        if (lootData.ID == TerrainDataLootId)
        {
            GrantTerrainData(2, lootData.Name);
            return;
        }

        int creditAmount = UnityEngine.Random.Range(lootData.MinAmount, lootData.MaxAmount + 1);
        Vector3 spawnPos = GetRewardSpawnPosition(2);
        Transform playerTarget = GetPlayerTransform();

        PoolObj chestPoolObj = Managers.Pool != null ? Managers.Pool.Get(RewardChestPrefabPath) : null;
        if (chestPoolObj == null)
        {
            CPrint.Warning($"[Test F6] 프리팹 로드 실패: {RewardChestPrefabPath}");
            return;
        }

        ExplorationRewardChest chest = chestPoolObj.GetComponent<ExplorationRewardChest>();
        if (chest != null)
        {
            string lootName = string.IsNullOrEmpty(lootData.Name) ? "탐사 보상 상자" : lootData.Name;
            chest.OpenChest(spawnPos, lootData.CoinCount, creditAmount, playerTarget, lootName);
            CPrint.Log($"[Test F6] 2구역 상자 강제 스폰 완료! 전리품: {lootName}, 지급 크레딧: {creditAmount}");
        }
    }
    #endregion
}
