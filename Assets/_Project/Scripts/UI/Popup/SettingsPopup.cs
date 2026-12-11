using UnityEngine;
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

    private const string ResetTitle = "저장 초기화";
    private const string ResetContent = "저장된 진행을 모두 지울까요?\n지운 진행은 되돌릴 수 없습니다.";

    private const float DisabledAlpha = 0.5f;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<Slider>(typeof(Sliders));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.ResetBtn).onClick.AddListener(HandleResetClicked);

        // 기능 안내(UI-10)가 생기기 전까지 꺼 둔다
        SetButtonEnabled(Buttons.GuideBtn, false);

        // 소리에서 예외가 나도 버튼은 연결되게 뒤에 둔다
        InitializeSliders();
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

        // WebGL은 꺼질 때 PlayerPrefs가 써지지 않아 닫힐 때 쓴다. 슬라이더를 끌 때마다 쓰지는 않는다
        PlayerPrefs.Save();
    }

    /// <summary> GYH : 슬라이더에 지금 소리 크기를 넣고 바꾸면 바로 적용한다 </summary>
    private void InitializeSliders()
    {
        Slider bgmSlider = Get<Slider>(Sliders.BgmSlider);
        bgmSlider.SetValueWithoutNotify(Managers.Sound.GetBgmVolume());
        bgmSlider.onValueChanged.AddListener(Managers.Sound.SetBgmVolume);

        Slider sfxSlider = Get<Slider>(Sliders.SfxSlider);
        sfxSlider.SetValueWithoutNotify(Managers.Sound.GetSfxVolume());
        sfxSlider.onValueChanged.AddListener(Managers.Sound.SetSfxVolume);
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

        popup.Set(ResetTitle, ResetContent, true, HandleResetConfirmed);
    }

    // 지금 씬을 처음부터 다시 열어서 열려 있던 팝업도 같이 닫힌다
    private void HandleResetConfirmed()
    {
        Managers.Scene.DeleteSaveAndReload();
    }
}
