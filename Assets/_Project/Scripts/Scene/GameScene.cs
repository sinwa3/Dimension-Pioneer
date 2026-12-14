using UnityEngine;

/// <summary> GYH : 실제로 플레이하는 씬. 새 게임과 이어하기 모두 여기로 온다 </summary>
public class GameScene : BaseScene
{
    [Header("크루 업그레이드용")]
    [SerializeField] private CrewUpgrade _crewUpgrade;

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
    }

    protected override void OnUpdate()
    {
        HandleMenuInput();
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
