using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary> GYH : 실제로 플레이하는 씬. 새 게임과 이어하기 모두 여기로 온다 </summary>
public class GameScene : BaseScene
{
    // Crew.csv의 채집원 ID
    private const int GathererId = 1;

    private const int TrapCheckCount = 4;
    private const float TrapCheckInterval = 0.25f;

    [Header("크루 업그레이드용")]
    [SerializeField] private CrewUpgrade _crewUpgrade;

    private NavMeshAgent _player;
    private ShelterUpgrade _shelterUpgrade;
    private CrewRoster _crewRoster;
    private PlayerInventory _inventory;
    private ResourceStock _stock;
    private bool _isNewGame;

    protected override void OnAwake()
    {
        _isNewGame = !Managers.Data.Current.IsStarted;
        Managers.Data.Current.IsStarted = true;
    }

    protected override void OnStart()
    {
        // 씬을 합치다 연결이 빠져도 산 단계가 저장되게 직접 찾기
        if (_crewUpgrade == null)
        {
            _crewUpgrade = FindObjectOfType<CrewUpgrade>();
        }

        if(_crewUpgrade != null)
        {
            Managers.Exploration.SetCrewUpgrade(_crewUpgrade);
        }

        // 씬의 Awake가 끝나야 사령관, 숙소, 대원 불러오기 가능
        LoadPlayer();
        LoadShelter();
        LoadCrewUpgrade();
        ClearLeftMissions();
        LoadCrew();
        LoadInventory();
        BindStock();

        // 채집원 수와 강화 단계를 쓰니 다 불러온 뒤에 호출
        SettleOffline();

        if (_isNewGame)
        {
            Managers.UI.OpenPopup<GuideCardPopup>();
        }

        // 이미 해 본 사람인지 보려고 다 불러온 뒤에 생성
        Managers.Resource.Spawn(ResourceKey.Path.OverlayUI + nameof(TutorialGuide));
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        ReleaseStock();
    }

    protected override void OnUpdate()
    {
        HandleMenuInput();
    }

    /// <summary> GYH : 사령관을 저장된 위치로 옮기고 저장에 연결한다 </summary>
    private void LoadPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(TagKey.Player);

        // 없으면 저장된 위치 유지
        if (playerObject == null || !playerObject.TryGetComponent(out _player))
        {
            CPrint.Error("[GameScene] 씬에 사령관이나 NavMeshAgent가 없어 위치를 불러오지 않습니다.");
            return;
        }

        MovePlayerToSaved(Managers.Data.Current.Player);
        SubscribePlayerEvents();
    }

    /// <summary> GYH : 사령관을 저장된 위치로 옮긴다 </summary>
    // 걸어갈 수 없는 자리면 시작 자리에 둠
    private void MovePlayerToSaved(PlayerSaveData saveData)
    {
        if (!saveData.HasPosition)
        {
            return;
        }

        Vector3 startPosition = _player.transform.position;
        NavMeshPath path = new NavMeshPath();

        if (!_player.CalculatePath(saveData.Position, path) || path.status != NavMeshPathStatus.PathComplete
            || !_player.Warp(saveData.Position))
        {
            CPrint.Warning($"[GameScene] 저장된 위치로 갈 수 없어 시작 자리에 둡니다. {saveData.Position}");
            return;
        }

        StartCoroutine(ReturnIfTrapped(startPosition));
    }

    /// <summary> GYH : 저장된 위치가 닫힌 구역 안이면 사령관을 시작 자리로 되돌린다 </summary>
    private IEnumerator ReturnIfTrapped(Vector3 startPosition)
    {
        NavMeshPath path = new NavMeshPath();

        // 길을 막은 것이 NavMesh에 늦게 반영될 수 있어 여러 번 확인
        for (int i = 0; i < TrapCheckCount; i++)
        {
            yield return new WaitForSecondsRealtime(TrapCheckInterval);

            if (!_player.CalculatePath(startPosition, path) || path.status != NavMeshPathStatus.PathComplete)
            {
                _player.Warp(startPosition);
                yield break;
            }
        }
    }

    /// <summary> GYH : 저장된 숙소 업그레이드 횟수를 불러오고 저장에 연결한다 </summary>
    private void LoadShelter()
    {
        _shelterUpgrade = FindObjectOfType<ShelterUpgrade>();

        // 없으면 저장된 횟수 유지
        if (_shelterUpgrade == null)
        {
            CPrint.Error("[GameScene] 씬에 ShelterUpgrade가 없어 숙소를 불러오지 않습니다.");
            return;
        }

        // 다 불러온 뒤에 저장 연결
        _shelterUpgrade.Import(Managers.Data.Current.Crew);
        SubscribeShelterEvents();
    }

    /// <summary> GYH : 저장된 대원 강화 단계를 불러오고 저장에 연결한다 </summary>
    private void LoadCrewUpgrade()
    {
        // 없으면 저장된 단계 유지
        if (_crewUpgrade == null)
        {
            CPrint.Error("[GameScene] 씬에 CrewUpgrade가 없어 대원 강화 단계를 불러오지 않습니다.");
            return;
        }

        _crewUpgrade.Import(Managers.Data.Current.Crew);
        SubscribeCrewUpgradeEvents();
    }

    /// <summary> GYH : 타이틀에 다녀온 뒤 남은 파견을 비우고 탐사도는 유지한다 </summary>
    private void ClearLeftMissions()
    {
        ExplorationSaveData saveData = new();

        // Import가 파견까지 비움
        Managers.Exploration.Export(saveData);
        Managers.Exploration.Import(saveData);
    }

    /// <summary> GYH : 씬의 CrewRoster에 저장된 대원을 불러오고 저장에 연결한다 </summary>
    private void LoadCrew()
    {
        _crewRoster = FindObjectOfType<CrewRoster>();

        // 없으면 저장된 대원 목록 유지
        if (_crewRoster == null)
        {
            CPrint.Error("[GameScene] 씬에 CrewRoster가 없어 대원을 불러오지 않습니다.");
            return;
        }

        // 다 불러온 뒤에 저장 연결
        _crewRoster.Import(Managers.Data.Current.Crew);
        SubscribeCrewEvents();
    }

    /// <summary> GYH : 저장된 물건을 가방에 채우고 저장에 연결한다 </summary>
    private void LoadInventory()
    {
        _inventory = FindObjectOfType<PlayerInventory>();

        // 없으면 저장된 물건 유지
        if (_inventory == null)
        {
            CPrint.Error("[GameScene] 씬에 PlayerInventory가 없어 가방을 불러오지 않습니다.");
            return;
        }

        _inventory.Import(Managers.Data.Current.Player);
        SubscribeInventoryEvents();
    }

    /// <summary> GYH : 캔 자원을 씬의 보관함 물건으로 다루게 연결한다 </summary>
    private void BindStock()
    {
        StorageInventory[] storages = FindObjectsOfType<StorageInventory>();

        // 없으면 숫자로 보유
        if (storages.Length == 0)
        {
            CPrint.Error("[GameScene] 씬에 StorageInventory가 없어 캔 자원을 보관함에 연결하지 않습니다.");
            return;
        }

        _stock = new ResourceStock(storages);
        Managers.Currency.BindStock(_stock);
    }

    private void ReleaseStock()
    {
        if (_stock == null)
        {
            return;
        }

        _stock.Release();

        if (Managers.Currency != null)
        {
            Managers.Currency.BindStock(null);
        }
    }

    #region ===== 오프라인 정산 =====

    /// <summary> GYH : 비운 동안 채집원이 번 크레딧을 계산해 정산 팝업을 연다 </summary>
    private void SettleOffline()
    {
        OfflineData offline = Managers.Table.Offline.Get(OfflineTable.DefaultId);
        CrewData gatherer = Managers.Table.Crew.Get(GathererId);
        GatheringData gathering = gatherer == null ? null : Managers.Table.Gathering.Get(gatherer.GatheringSettingsId);

        GatherOrder gatherOrder = FindObjectOfType<GatherOrder>();

        // 정산할 수 없으면 마지막 시각 유지
        if (_crewRoster == null || gatherOrder == null || offline == null || gathering == null)
        {
            CPrint.Error("[GameScene] CrewRoster, GatherOrder나 표가 없어 오프라인 정산을 하지 않습니다.");
            return;
        }

        long lastPlaySeconds = Managers.Data.Current.LastPlayUnixSeconds;
        long awaySeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - lastPlaySeconds;

        // 저장을 맡은 채집원은 계산 X
        int gathererCount = gatherOrder.GetSellerCount();
        long credit = offline.GetCredit(awaySeconds, gathererCount, GetCarryCapacity(gatherer), gathering);

        // 시각이 0(새 게임, 옛 저장)이거나 시계를 되돌렸으면 정산 X
        if (lastPlaySeconds <= 0 || awaySeconds < offline.MinSeconds || credit <= 0)
        {
            SubscribePlayTimeEvents();
            return;
        }

        OfflineResultPopup popup = Managers.UI.OpenPopup<OfflineResultPopup>();

        // 팝업을 못 열어도 크레딧은 지급
        if (popup == null)
        {
            ReceiveOfflineCredit(credit);
            return;
        }

        popup.Set(awaySeconds, offline.MaxSeconds, gathererCount, credit, () => ReceiveOfflineCredit(credit));
    }

    /// <summary> GYH : 강화까지 더한 채집원 운반량을 반환한다 </summary>
    // GatherAgent의 운반량 계산과 같은 식
    private int GetCarryCapacity(CrewData gatherer)
    {
        CrewUpgradeData upgrade = Managers.Table.CrewUpgrade.GetByRole(ECrewType.Gatherer);

        if (_crewUpgrade == null || upgrade == null)
        {
            return gatherer.CarryCapacity;
        }

        return gatherer.CarryCapacity + _crewUpgrade.GathererLevel * upgrade.CarryBonusPerLevel;
    }

    /// <summary> GYH : 정산한 크레딧을 지급하고 바로 저장한다 </summary>
    // 받기 전에 꺼도 다음에 다시 정산 (마지막 시각 유지)
    private void ReceiveOfflineCredit(long credit)
    {
        Managers.Currency.Add(CurrencyType.Credit, credit);
        SubscribePlayTimeEvents();
        Managers.Data.Save();
    }

    #endregion ===== 오프라인 정산 =====

    // 하나를 못 불러와도 나머지는 저장되게 따로 등록
    private void SubscribePlayerEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSavePlayer;
    }

    private void SubscribeShelterEvents()
    {
        _shelterUpgrade.OnShelterUpgraded += HandleShelterUpgraded;
    }

    private void SubscribeCrewUpgradeEvents()
    {
        _crewUpgrade.OnCrewUpgraded += HandleCrewUpgraded;
    }

    private void SubscribeCrewEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSaveCrew;
    }

    private void SubscribeInventoryEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSaveInventory;
    }

    private void SubscribePlayTimeEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSavePlayTime;
    }

    private void UnsubscribeEvents()
    {
        if (Managers.Data != null)
        {
            // 저장할 대상이 먼저 파괴돼도 해제
            Managers.Data.OnBeforeSave -= HandleBeforeSavePlayer;
            Managers.Data.OnBeforeSave -= HandleBeforeSaveCrew;
            Managers.Data.OnBeforeSave -= HandleBeforeSaveInventory;
            Managers.Data.OnBeforeSave -= HandleBeforeSavePlayTime;
        }

        if (_shelterUpgrade != null)
        {
            _shelterUpgrade.OnShelterUpgraded -= HandleShelterUpgraded;
        }

        if (_crewUpgrade != null)
        {
            _crewUpgrade.OnCrewUpgraded -= HandleCrewUpgraded;
        }
    }

    /// <summary> GYH : 숙소를 업그레이드하면 횟수를 바로 저장한다 </summary>
    private void HandleShelterUpgraded(int upgradeCount)
    {
        Managers.Data.Current.Crew.ShelterUpgradeCount = upgradeCount;
        Managers.Data.Save();
    }

    /// <summary> GYH : 대원을 강화하면 단계를 바로 저장한다 </summary>
    private void HandleCrewUpgraded()
    {
        CrewSaveData saveData = Managers.Data.Current.Crew;
        saveData.GathererUpgradeLevel = _crewUpgrade.GathererLevel;
        saveData.ExplorerUpgradeLevel = _crewUpgrade.ExplorerLevel;
        Managers.Data.Save();
    }

    /// <summary> GYH : 저장하기 직전에 마지막 플레이 시각을 갱신한다 </summary>
    private void HandleBeforeSavePlayTime()
    {
        // 초기화 직후 새 게임에 시각이 남는 것 방지
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        Managers.Data.Current.LastPlayUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary> GYH : 저장하기 직전에 사령관 위치를 저장 칸에 담는다 </summary>
    private void HandleBeforeSavePlayer()
    {
        // 초기화 직후 옛 위치가 다시 저장되는 것 방지
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        PlayerSaveData saveData = Managers.Data.Current.Player;
        saveData.HasPosition = true;
        saveData.Position = _player.transform.position;
    }

    /// <summary> GYH : 저장하기 직전에 고용된 대원을 저장 칸에 담는다 </summary>
    private void HandleBeforeSaveCrew()
    {
        // 초기화 직후 지운 대원이 다시 저장되는 것 방지
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        _crewRoster.Export(Managers.Data.Current.Crew);
    }

    /// <summary> GYH : 저장하기 직전에 가방을 저장 칸에 담는다 </summary>
    private void HandleBeforeSaveInventory()
    {
        // 초기화 직후 옛 물건이 다시 저장되는 것 방지
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        _inventory.Export(Managers.Data.Current.Player);
    }

    /// <summary> GYH : Esc를 누르면 메뉴를 연다 </summary>
    // 팝업이나 화면이 열려 있으면 Esc는 그쪽에서 처리
    private void HandleMenuInput()
    {
        if (Managers.UI.CurrentPopup != null || Managers.UI.CurrentScreen != null || Managers.UI.IsLoading
            || Managers.Scene.IsChanging)
        {
            return;
        }

        if (!Managers.Input.TryUseEsc())
        {
            return;
        }

        Managers.UI.OpenPopup<GameMenuPopup>();
    }
}
