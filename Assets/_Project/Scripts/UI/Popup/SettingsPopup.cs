using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary> GYH : 소리 크기, 안내 다시 보기, 저장 초기화가 있는 설정 팝업. 타이틀과 게임 메뉴에서 연다 </summary>
public class SettingsPopup : BasePopup
{
    private enum Buttons
    {
        GuideBtn,
        ResetBtn,
    }

    private enum Sliders
    {
        BgmSlider,
        SfxSlider,
    }

    private enum Texts
    {
        BgmValueText,
        SfxValueText,
    }

    private const string ResetTitle = "저장 초기화";
    private const string ResetContent = "저장된 진행을 모두 지울까요?\n지운 진행은 되돌릴 수 없습니다.";
    private const string ResetConfirm = "초기화";

    private const string GuideLastLabel = "닫기";

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<Slider>(typeof(Sliders));
        Bind<TMP_Text>(typeof(Texts));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.GuideBtn).onClick.AddListener(HandleGuideClicked);
        Get<Button>(Buttons.ResetBtn).onClick.AddListener(HandleResetClicked);

        // 소리에서 예외가 나도 동작하게 버튼부터 연결
        InitializeSlider(Sliders.BgmSlider, Texts.BgmValueText, Managers.Sound.GetBgmVolume(), Managers.Sound.SetBgmVolume);
        InitializeSlider(Sliders.SfxSlider, Texts.SfxValueText, Managers.Sound.GetSfxVolume(), Managers.Sound.SetSfxVolume);
        Managers.Sound.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
    }

    protected override void OnUpdate()
    {
    }

    public override void OnInputKey()
    {
        if (Managers.Input.TryUseEsc())
        {
            Close();
        }
    }

    protected override void DestroyOverride()
    {
        Get<Slider>(Sliders.BgmSlider)?.onValueChanged.RemoveAllListeners();
        Get<Slider>(Sliders.SfxSlider)?.onValueChanged.RemoveAllListeners();
        Get<Button>(Buttons.GuideBtn)?.onClick.RemoveAllListeners();
        Get<Button>(Buttons.ResetBtn)?.onClick.RemoveAllListeners();

        // WebGL은 종료 때 PlayerPrefs가 저장되지 않아 팝업을 닫을 때 저장
        PlayerPrefs.Save();
    }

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

    private void HandleGuideClicked()
    {
        GuideCardPopup popup = Managers.UI.OpenPopup<GuideCardPopup>();

        if (popup == null)
        {
            return;
        }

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
}
