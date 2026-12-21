using TMPro;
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
    private const string NewGameConfirm = "새로 시작";
    private const string UnreadableContent = "저장 파일을 불러오지 못했습니다.\n파일은 옮겨 두고 처음부터 시작할까요?";
    private const string RetryTitle = "이어하기";
    private const string RetryFailedContent = "저장 파일을 아직 불러오지 못했습니다.\n잠시 후 다시 눌러 주세요.";
    private const string NoProgressContent = "이어할 진행이 없습니다.\n새 게임으로 시작해 주세요.";

    [Header("맨 위 버튼")]
    [SerializeField] private Color _mainColor = Color.yellow;
    [SerializeField] private Color _mainTextColor = Color.black;

    // 저장을 못 읽은 채 새로 시작한 뒤에는 다시 읽지 않고 하던 진행을 이어 간다
    private static bool NeedsRetry => Managers.Data.LoadResult == SaveReadResult.Unavailable && !Managers.Data.Current.IsStarted;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.NewGameBtn).onClick.AddListener(HandleNewGameClicked);
        Get<Button>(Buttons.ContinueBtn).onClick.AddListener(HandleContinueClicked);
        Get<Button>(Buttons.SettingBtn).onClick.AddListener(HandleSettingClicked);
        Get<Button>(Buttons.QuitBtn).onClick.AddListener(HandleQuitClicked);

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

    // 게임을 시작한 적이 없으면 이어하기 버튼을 숨긴다
    private void RefreshContinueButton()
    {
        bool canContinue = Managers.Data.Current.IsStarted || NeedsRetry;
        Get<Button>(Buttons.ContinueBtn).gameObject.SetActive(canContinue);

        // 이어하기가 없으면 새 게임이 맨 위
        if (!canContinue)
        {
            Button newGame = Get<Button>(Buttons.NewGameBtn);
            newGame.image.color = _mainColor;
            newGame.GetComponentInChildren<TMP_Text>().color = _mainTextColor;
        }
    }

    private void HandleNewGameClicked()
    {
        if (!Managers.Data.Current.IsStarted && !NeedsRetry)
        {
            StartNewGame();
            return;
        }

        AlertPopup popup = Managers.UI.OpenPopup<AlertPopup>();

        if (popup == null)
        {
            return;
        }

        string content = Managers.Data.LoadResult == SaveReadResult.Unavailable ? UnreadableContent : NewGameContent;
        popup.Set(NewGameTitle, content, true, StartNewGame, dangerText: NewGameConfirm);
    }

    /// <summary> GYH : 새 게임으로 게임 씬에 간다 </summary>
    private void StartNewGame()
    {
        if (Managers.Scene.IsChanging)
        {
            return;
        }

        Managers.Scene.StartNewGame();
    }

    private void HandleContinueClicked()
    {
        if (NeedsRetry && !TryReload())
        {
            return;
        }

        Managers.Scene.LoadSceneWithLoading(SceneType.GameScene);
    }

    /// <summary> GYH : 저장을 다시 읽는다. 이어할 진행이 없으면 알리고 false </summary>
    private bool TryReload()
    {
        Managers.Data.Load();
        RefreshContinueButton();

        if (Managers.Data.Current.IsStarted)
        {
            return true;
        }

        Managers.UI.OpenPopup<AlertPopup>()?.Set(RetryTitle, NeedsRetry ? RetryFailedContent : NoProgressContent);

        return false;
    }

    // 타이틀에는 게임 메뉴가 없어 설정 팝업을 바로 연다
    private void HandleSettingClicked()
    {
        Managers.UI.OpenPopup<SettingsPopup>();
    }

    // 저장은 Managers가 종료할 때 한다
    private void HandleQuitClicked()
    {
        Utils.QuitApp();
    }
}
