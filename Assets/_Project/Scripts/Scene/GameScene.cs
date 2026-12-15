using UnityEngine;

/// <summary> GYH : 실제로 플레이하는 씬. 새 게임과 이어하기 모두 여기로 온다 </summary>
public class GameScene : BaseScene
{
    [Header("크루 업그레이드용")]
    [SerializeField] private CrewUpgrade _crewUpgrade;

    private CrewRoster _crewRoster;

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

        LoadCrew();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    protected override void OnUpdate()
    {
        HandleMenuInput();
    }

    /// <summary> GYH : 씬의 CrewRoster에 저장된 대원을 불러오고 저장에 잇는다 </summary>
    // 씬의 Awake가 다 끝나 NavMesh가 올라온 뒤라 Start에서 스폰한다
    private void LoadCrew()
    {
        _crewRoster = FindObjectOfType<CrewRoster>();

        // 못 찾으면 잇지 않는다. 저장 칸은 불러온 값 그대로 다시 저장돼 대원이 남는다
        if (_crewRoster == null)
        {
            CPrint.Error("[GameScene] 씬에 CrewRoster가 없어 대원을 불러오지 않습니다.");
            return;
        }

        // 불러오다 예외가 나면 덜 찬 목록이 저장을 덮으니 다 불러온 뒤에 건다
        _crewRoster.Import(Managers.Data.Current.Crew);
        SubscribeEvents();
    }

    private void SubscribeEvents()
    {
        Managers.Data.OnBeforeSave += HandleBeforeSave;
    }

    // CrewRoster가 먼저 파괴될 수 있으니 _crewRoster는 보지 않고 꼭 뗀다
    private void UnsubscribeEvents()
    {
        if (Managers.Data != null)
        {
            Managers.Data.OnBeforeSave -= HandleBeforeSave;
        }
    }

    /// <summary> GYH : 저장하기 직전에 고용된 대원을 저장 칸에 적는다 </summary>
    private void HandleBeforeSave()
    {
        // 저장을 초기화하고 씬을 다시 여는 동안 적으면 지운 대원이 되살아난다
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        _crewRoster.Export(Managers.Data.Current.Crew);
    }

    /// <summary> GYH : Esc를 누르면 메뉴를 연다 </summary>
    // 팝업이나 화면이 열려 있으면 Esc는 그쪽이 받아 닫는다. 그쪽이 같은 프레임에 먼저 쓴 Esc는 받지 않는다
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
