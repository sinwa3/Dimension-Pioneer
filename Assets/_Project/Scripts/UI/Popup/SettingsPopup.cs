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

    private const float DisabledAlpha = 0.5f;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<Slider>(typeof(Sliders));
        Bind<TMP_Text>(typeof(Texts));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.ResetBtn).onClick.AddListener(HandleResetClicked);

        // 기능 안내(UI-10)가 생기기 전까지 꺼 둔다
        SetButtonEnabled(Buttons.GuideBtn, false);

        // 소리 재생 중 예외가 나도 버튼이 동작하도록 버튼부터 연결한다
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
        Get<Button>(Buttons.ResetBtn)?.onClick.RemoveAllListeners();

        // WebGL에서는 종료 시 PlayerPrefs를 저장하지 못해 팝업을 닫을 때 저장한다. 슬라이더를 끌 때마다 저장하지는 않는다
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

    /// <summary> GYH : 버튼을 켜고 끈다. 꺼지면 글자까지 흐리게 한다 </summary>
    private void SetButtonEnabled(Buttons buttonType, bool isEnabled)
    {
        Button button = Get<Button>(buttonType);
        button.interactable = isEnabled;
        button.gameObject.GetOrAddComponent<CanvasGroup>().alpha = isEnabled ? 1f : DisabledAlpha;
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

    // 지금 씬을 처음부터 다시 열어서 열려 있던 팝업도 같이 닫힌다
    private void HandleResetConfirmed()
    {
        Managers.Scene.DeleteSaveAndReload();
    }
}
