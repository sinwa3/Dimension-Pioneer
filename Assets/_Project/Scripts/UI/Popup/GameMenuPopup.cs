using UnityEngine.UI;

/// <summary> GYH : 게임 중 메뉴. 계속, 설정, 타이틀로를 고른다 </summary>
// 열어 둔 동안에도 시간은 흐름 (월드 입력은 UIManager가 차단)
// Esc나 HUD 메뉴 버튼으로 열기
public class GameMenuPopup : BasePopup
{
    private enum Buttons
    {
        ResumeBtn,
        SettingBtn,
        TitleBtn,
    }

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.ResumeBtn).onClick.AddListener(HandleResumeClicked);
        Get<Button>(Buttons.SettingBtn).onClick.AddListener(HandleSettingClicked);
        Get<Button>(Buttons.TitleBtn).onClick.AddListener(HandleTitleClicked);
    }

    private void HandleResumeClicked()
    {
        Close();
    }

    private void HandleSettingClicked()
    {
        Managers.UI.OpenPopup<SettingsPopup>();
    }

    // 현재 씬을 떠나기 직전에 저장한다
    private void HandleTitleClicked()
    {
        Managers.Scene.LoadScene(SceneType.TitleScene);
    }
}
