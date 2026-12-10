using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 새 게임, 이어하기, 설정, 종료를 고르는 타이틀 HUD. TitleScene에 들어 있다 </summary>
public class TitleHUD : BaseHUD
{
    private enum Buttons
    {
        NewGameBtn,
        ContinueBtn,
        SettingBtn,
        QuitBtn,
    }

    private const string NewGameTitle = "새 게임";
    private const string NewGameContent = "저장된 진행을 지우고 처음부터 시작할까요?";

    private const float DisabledAlpha = 0.5f;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.NewGameBtn).onClick.AddListener(HandleNewGameClicked);
        Get<Button>(Buttons.ContinueBtn).onClick.AddListener(HandleContinueClicked);
        Get<Button>(Buttons.QuitBtn).onClick.AddListener(HandleQuitClicked);

        // 설정 화면(UI-09)이 생기기 전까지 꺼 둔다
        SetButtonEnabled(Buttons.SettingBtn, false);

        // WebGL은 브라우저 탭을 닫을 수 없다
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            Get<Button>(Buttons.QuitBtn).gameObject.SetActive(false);
        }

        RefreshContinueButton();
    }

    protected override void OnUpdate()
    {
    }

    // 시작한 적 없으면 이어할 것이 없어 버튼째 숨긴다
    private void RefreshContinueButton()
    {
        Get<Button>(Buttons.ContinueBtn).gameObject.SetActive(Managers.Data.Current.IsStarted);
    }

    /// <summary> GYH : 버튼을 켜고 끈다. 꺼지면 글자까지 흐리게 한다 </summary>
    private void SetButtonEnabled(Buttons buttonType, bool isEnabled)
    {
        Button button = Get<Button>(buttonType);
        button.interactable = isEnabled;
        button.gameObject.GetOrAddComponent<CanvasGroup>().alpha = isEnabled ? 1f : DisabledAlpha;
    }

    private void HandleNewGameClicked()
    {
        if (!Managers.Data.Current.IsStarted)
        {
            StartNewGame();
            return;
        }

        AlertPopup popup = Managers.UI.OpenPopup<AlertPopup>();

        if (popup == null)
        {
            return;
        }

        popup.Set(NewGameTitle, NewGameContent, true, StartNewGame);
    }

    /// <summary> GYH : 저장을 지우고 게임 씬으로 간다 </summary>
    // 비운 데이터는 LoadSceneWithLoading이 씬을 떠나기 직전에 저장한다
    private void StartNewGame()
    {
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        if (!Managers.Data.DeleteSave())
        {
            CPrint.Error("[TitleHUD] 저장 파일을 지우지 못했습니다.");
        }

        if (!Managers.Scene.LoadSceneWithLoading(SceneType.GameScene))
        {
            // 저장은 이미 지워져 이어할 것이 없다
            RefreshContinueButton();
        }
    }

    private void HandleContinueClicked()
    {
        Managers.Scene.LoadSceneWithLoading(SceneType.GameScene);
    }

    // 저장은 Managers가 종료할 때 한다
    private void HandleQuitClicked()
    {
        Utils.QuitApp();
    }
}
