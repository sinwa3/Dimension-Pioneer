using UnityEngine;
using UnityEngine.AI;

/// <summary> GYH : 실제로 플레이하는 씬. 새 게임과 이어하기 모두 여기로 온다 </summary>
public class GameScene : BaseScene
{
    [Header("크루 업그레이드용")]
    [SerializeField] private CrewUpgrade _crewUpgrade;

    private NavMeshAgent _player;
    private CrewRoster _crewRoster;
    private PlayerInventory _inventory;

    protected override void OnAwake()
    {
        Managers.Data.Current.IsStarted = true;
    }

    protected override void OnStart()
    {
        if(_crewUpgrade != null)
        {
            Managers.Exploration.SetCrewUpgrade(_crewUpgrade);
        }

        // 씬의 Awake가 끝나야 사령관 옮기기, 대원 스폰 가능
        LoadPlayer();
        LoadCrew();
        LoadInventory();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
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

        NavMeshPath path = new NavMeshPath();

        if (!_player.CalculatePath(saveData.Position, path) || path.status != NavMeshPathStatus.PathComplete
            || !_player.Warp(saveData.Position))
        {
            CPrint.Warning($"[GameScene] 저장된 위치로 갈 수 없어 시작 자리에 둡니다. {saveData.Position}");
        }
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

    // 하나를 못 불러와도 나머지는 저장되게 따로 등록
    private void SubscribePlayerEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSavePlayer;
    }

    private void SubscribeCrewEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSaveCrew;
    }

    private void SubscribeInventoryEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSaveInventory;
    }

    // 저장할 대상이 먼저 파괴돼도 해제
    private void UnsubscribeEvents()
    {
        if (Managers.Data != null)
        {
            Managers.Data.OnBeforeSave -= HandleBeforeSavePlayer;
            Managers.Data.OnBeforeSave -= HandleBeforeSaveCrew;
            Managers.Data.OnBeforeSave -= HandleBeforeSaveInventory;
        }
    }

    /// <summary> GYH : 저장하기 직전에 사령관 위치를 저장 칸에 적는다 </summary>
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

    /// <summary> GYH : 저장하기 직전에 고용된 대원을 저장 칸에 적는다 </summary>
    private void HandleBeforeSaveCrew()
    {
        // 초기화 직후 지운 대원이 다시 저장되는 것 방지
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        _crewRoster.Export(Managers.Data.Current.Crew);
    }

    /// <summary> GYH : 저장하기 직전에 가방을 저장 칸에 적는다 </summary>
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
