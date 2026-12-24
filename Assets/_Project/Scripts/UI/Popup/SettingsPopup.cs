using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary> GYH : 소리, 화면, 게임 설정을 탭으로 나눠 바꾸는 팝업 </summary>
public class SettingsPopup : BasePopup
{
    // Buttons, Objects와 순서 맞추기
    private enum Tab
    {
        Sound,
        Display,
        Game,
    }

    private enum Buttons
    {
        SoundTabBtn,
        DisplayTabBtn,
        GameTabBtn,

        ModePrevBtn,
        ModeNextBtn,
        ResolutionPrevBtn,
        ResolutionNextBtn,
        QualityPrevBtn,
        QualityNextBtn,

        GuideBtn,
        ResetBtn,
        DefaultBtn,
    }

    private enum Objects
    {
        SoundPanel,
        DisplayPanel,
        GamePanel,

        ModeRow,
        ResolutionRow,
    }

    private enum Sliders
    {
        MasterSlider,
        BgmSlider,
        SfxSlider,
    }

    private enum Texts
    {
        MasterValueText,
        BgmValueText,
        SfxValueText,

        ModeText,
        ResolutionText,
        QualityText,
    }

    private const string ResetTitle = "저장 초기화";
    private const string ResetContent = "저장된 진행을 모두 지울까요?\n지운 진행은 되돌릴 수 없습니다.";
    private const string ResetConfirm = "초기화";

    private const string GuideLastLabel = "닫기";

    private const string QualityPrefsKey = "Display_Quality";

    // Project Settings의 Quality와 순서 맞추기
    private static readonly string[] QualityNames = { "낮음", "보통", "높음" };

    private static readonly Vector2Int[] BaseResolutions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440),
    };

    [Header("탭")]
    [SerializeField] private Color _tabColor = new Color32(22, 26, 32, 255);
    [SerializeField] private Color _selectedTabColor = new Color32(58, 67, 80, 255);

    private List<Vector2Int> _resolutions;
    private Vector2Int _shownSize;
    private bool _isShownWindowed;

    private static bool IsWebGL => Application.platform == RuntimePlatform.WebGLPlayer;

    // Project Settings의 플랫폼별 기본 품질과 같은 값
    private static int DefaultQuality => IsWebGL ? 1 : 2;

    private static Vector2Int MonitorSize => new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);

    /// <summary> GYH : 저장한 그래픽 품질을 게임을 켤 때 적용한다 </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadQuality()
    {
        ApplyQuality(PlayerPrefs.GetInt(QualityPrefsKey, QualitySettings.GetQualityLevel()));
    }

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<GameObject>(typeof(Objects));
        Bind<Slider>(typeof(Sliders));
        Bind<TMP_Text>(typeof(Texts));

        ShowTab(Tab.Sound);
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.SoundTabBtn).onClick.AddListener(() => ShowTab(Tab.Sound));
        Get<Button>(Buttons.DisplayTabBtn).onClick.AddListener(() => ShowTab(Tab.Display));
        Get<Button>(Buttons.GameTabBtn).onClick.AddListener(() => ShowTab(Tab.Game));

        Get<Button>(Buttons.GuideBtn).onClick.AddListener(HandleGuideClicked);
        Get<Button>(Buttons.ResetBtn).onClick.AddListener(HandleResetClicked);
        Get<Button>(Buttons.DefaultBtn).onClick.AddListener(HandleDefaultClicked);

        InitializeSlider(Sliders.MasterSlider, Texts.MasterValueText, Managers.Sound.GetMasterVolume(), Managers.Sound.SetMasterVolume);
        InitializeSlider(Sliders.BgmSlider, Texts.BgmValueText, Managers.Sound.GetBgmVolume(), Managers.Sound.SetBgmVolume);
        InitializeSlider(Sliders.SfxSlider, Texts.SfxValueText, Managers.Sound.GetSfxVolume(), Managers.Sound.SetSfxVolume);

        InitializeDisplay();
    }

    protected override void OnUpdate()
    {
        UpdateDisplay();
    }

    protected override void DestroyOverride()
    {
        // WebGL은 종료할 때 PlayerPrefs 저장 X
        PlayerPrefs.Save();
    }

    private void ShowTab(Tab tab)
    {
        for (int i = 0; i <= (int)Tab.Game; i++)
        {
            bool isSelected = i == (int)tab;
            Get<Button>((Buttons)i).image.color = isSelected ? _selectedTabColor : _tabColor;
            Get<GameObject>((Objects)i).SetActive(isSelected);
        }

        // 게임 탭은 되돌릴 설정 없음
        Get<Button>(Buttons.DefaultBtn).gameObject.SetActive(tab != Tab.Game);
    }

    /// <summary> GYH : 지금 탭의 설정을 기본값으로 되돌린다 </summary>
    private void HandleDefaultClicked()
    {
        if (Get<GameObject>(Objects.SoundPanel).activeSelf)
        {
            Get<Slider>(Sliders.MasterSlider).value = SoundManager.DefaultMasterVolume;
            Get<Slider>(Sliders.BgmSlider).value = SoundManager.DefaultVolume;
            Get<Slider>(Sliders.SfxSlider).value = SoundManager.DefaultVolume;
            return;
        }

        SetQuality(DefaultQuality);

        if (!IsWebGL)
        {
            SetDisplay(MonitorSize, false);
        }
    }

    #region ===== 소리 =====

    /// <summary> GYH : 슬라이더에 지금 소리 크기를 넣고 바꾸면 바로 적용한다 </summary>
    private void InitializeSlider(Sliders sliderType, Texts textType, float volume, UnityAction<float> setVolume)
    {
        Slider slider = Get<Slider>(sliderType);
        slider.SetValueWithoutNotify(volume);
        slider.onValueChanged.AddListener(setVolume);
        slider.onValueChanged.AddListener(value => ShowVolume(textType, value));

        ShowVolume(textType, volume);
    }

    private void ShowVolume(Texts textType, float volume)
    {
        Get<TMP_Text>(textType).text = $"{Mathf.RoundToInt(volume * 100f)}%";
    }

    #endregion ===== 소리 =====

    #region ===== 화면 =====

    private void InitializeDisplay()
    {
        // WebGL은 브라우저가 화면 크기를 정함
        Get<GameObject>(Objects.ModeRow).SetActive(!IsWebGL);
        Get<GameObject>(Objects.ResolutionRow).SetActive(!IsWebGL);

        Get<Button>(Buttons.ModePrevBtn).onClick.AddListener(() => SetDisplay(_shownSize, false));
        Get<Button>(Buttons.ModeNextBtn).onClick.AddListener(SetWindowed);
        Get<Button>(Buttons.ResolutionPrevBtn).onClick.AddListener(() => MoveResolution(-1));
        Get<Button>(Buttons.ResolutionNextBtn).onClick.AddListener(() => MoveResolution(1));
        Get<Button>(Buttons.QualityPrevBtn).onClick.AddListener(() => SetQuality(QualitySettings.GetQualityLevel() - 1));
        Get<Button>(Buttons.QualityNextBtn).onClick.AddListener(() => SetQuality(QualitySettings.GetQualityLevel() + 1));

        ShowDisplay();
        ShowQuality();
    }

    /// <summary> GYH : 화면 크기나 모드가 바뀌면 표시를 맞춘다 </summary>
    // Alt + Enter로도 바뀜
    private void UpdateDisplay()
    {
        if (_shownSize.x != Screen.width || _shownSize.y != Screen.height || _isShownWindowed == Screen.fullScreen)
        {
            ShowDisplay();
        }
    }

    private void ShowDisplay()
    {
        _shownSize = new Vector2Int(Screen.width, Screen.height);
        _isShownWindowed = !Screen.fullScreen;

        // 지금 크기가 목록에 있어야 앞뒤 크기 선택 가능
        _resolutions = BaseResolutions
            .Append(MonitorSize)
            .Where(size => CanFit(size, _isShownWindowed))
            .Append(_shownSize)
            .Distinct()
            .OrderBy(size => size.x)
            .ThenBy(size => size.y)
            .ToList();

        ShowChoice(Texts.ModeText, Buttons.ModePrevBtn, Buttons.ModeNextBtn, _isShownWindowed ? "창 모드" : "전체 화면", _isShownWindowed ? 1 : 0, 2);
        ShowChoice(Texts.ResolutionText, Buttons.ResolutionPrevBtn, Buttons.ResolutionNextBtn, $"{_shownSize.x} x {_shownSize.y}",
            _resolutions.IndexOf(_shownSize), _resolutions.Count);
    }

    // 창은 제목 줄 때문에 모니터보다 작아야 다 보임
    private static bool CanFit(Vector2Int size, bool isWindowed)
    {
        return isWindowed ? size.x < MonitorSize.x && size.y < MonitorSize.y : size.x <= MonitorSize.x && size.y <= MonitorSize.y;
    }

    /// <summary> GYH : 창 모드로 바꾸고 모니터보다 작게 맞춘다 </summary>
    private void SetWindowed()
    {
        Vector2Int largest = BaseResolutions.Where(size => CanFit(size, true)).DefaultIfEmpty(_shownSize).Last();
        SetDisplay(CanFit(_shownSize, true) ? _shownSize : largest, true);
    }

    private void MoveResolution(int step)
    {
        SetDisplay(_resolutions[_resolutions.IndexOf(_shownSize) + step], _isShownWindowed);
    }

    // 글자는 실제로 바뀐 뒤 UpdateDisplay에서 갱신
    private static void SetDisplay(Vector2Int size, bool isWindowed)
    {
        Screen.SetResolution(size.x, size.y, isWindowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
    }

    private void SetQuality(int level)
    {
        ApplyQuality(level);
        PlayerPrefs.SetInt(QualityPrefsKey, level);
        ShowQuality();
    }

    private static void ApplyQuality(int level)
    {
        QualitySettings.SetQualityLevel(level, true);

        // 낮음 단계는 수직 동기화가 꺼져 있음
        QualitySettings.vSyncCount = 1;
    }

    private void ShowQuality()
    {
        int level = QualitySettings.GetQualityLevel();
        ShowChoice(Texts.QualityText, Buttons.QualityPrevBtn, Buttons.QualityNextBtn, QualityNames[level], level, QualityNames.Length);
    }

    /// <summary> GYH : 고른 값을 표시하고 목록 끝이면 화살표를 막는다 </summary>
    private void ShowChoice(Texts textType, Buttons prevButton, Buttons nextButton, string text, int index, int count)
    {
        Get<TMP_Text>(textType).text = text;
        Get<Button>(prevButton).interactable = index > 0;
        Get<Button>(nextButton).interactable = index < count - 1;
    }

    #endregion ===== 화면 =====

    #region ===== 게임 =====

    private void HandleGuideClicked()
    {
        GuideCardPopup popup = Managers.UI.OpenPopup<GuideCardPopup>();

        if (popup == null)
        {
            return;
        }

        popup.SetTopics(Managers.Data.Current.Tutorial.SeenTopics.Prepend(GuideTopic.Intro));
        popup.SetLastLabel(GuideLastLabel);
        RestartTutorial();
    }

    /// <summary> GYH : 튜토리얼을 처음 단계부터 다시 하게 한다 </summary>
    // 시작한 적 없으면 어차피 처음부터
    private static void RestartTutorial()
    {
        SaveData saveData = Managers.Data.Current;

        if (saveData.IsStarted)
        {
            saveData.Tutorial.Restart();
        }
    }

    private void HandleResetClicked()
    {
        AlertPopup popup = Managers.UI.OpenPopup<AlertPopup>();

        if (popup == null)
        {
            return;
        }

        popup.Set(ResetTitle, ResetContent, true, HandleResetConfirmed, dangerText: ResetConfirm);
    }

    // 지금 씬을 다시 열어서 팝업도 같이 닫힘
    private void HandleResetConfirmed()
    {
        Managers.Scene.DeleteSaveAndReload();
    }

    #endregion ===== 게임 =====
}
