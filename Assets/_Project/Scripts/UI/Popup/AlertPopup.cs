using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> 사용자에게 선택을 요청하고 결과에 따라 지정된 동작을 실행하는 알림 팝업이다. </summary>
public class AlertPopup : BasePopup
{
    private enum Buttons
    {
        YesBtn,
        NoBtn
    }

    private enum Texts
    {
        TitleText,
        ContentsText,
    }

    [Header("되돌릴 수 없는 선택")]
    [SerializeField] private Color _dangerColor = Color.red;

    private Action _yesAction;
    private bool _isPausing;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.YesBtn).onClick.AddListener(HandleYesClicked);
        Get<Button>(Buttons.NoBtn).onClick.AddListener(HandleNoClicked);

        // 소리 재생 중 예외가 나도 버튼이 동작하도록 버튼부터 연결한다
        Managers.Sound.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
    }

    protected override void OnUpdate()
    {
    }

    public override void OnInputKey()
    {
        if (Managers.Input.KeyDown_Enter)
        {
            HandleYesClicked();
        }
        else if (Managers.Input.TryUseEsc())
        {
            HandleNoClicked();
        }
    }

    protected override void DestroyOverride()
    {
        _yesAction = null;

        Get<Button>(Buttons.YesBtn)?.onClick.RemoveAllListeners();
        Get<Button>(Buttons.NoBtn)?.onClick.RemoveAllListeners();

        if (_isPausing)
        {
            Time.timeScale = 1f;
        }
    }

    /// <summary> 팝업의 내용과 선택 시 실행할 동작을 설정한다. </summary>
    // dangerText를 넣으면 확인 버튼이 빨간색이 되고 그 글로 바뀜
    public void Set(string title, string content, bool showCancelButton = false, Action yesAction = null, bool pauseGameplay = false,
        string dangerText = null)
    {
        _yesAction = yesAction;
        _isPausing = pauseGameplay;

        if (_isPausing)
        {
            Time.timeScale = 0f;
        }

        Get<TMP_Text>(Texts.TitleText).text = title;
        Get<TMP_Text>(Texts.ContentsText).text = content;
        Get<Button>(Buttons.NoBtn).gameObject.SetActive(showCancelButton);

        if (dangerText != null)
        {
            Button yesButton = Get<Button>(Buttons.YesBtn);
            yesButton.image.color = _dangerColor;

            TMP_Text yesText = yesButton.GetComponentInChildren<TMP_Text>();
            yesText.text = dangerText;
            yesText.color = Color.white;
        }
    }

    /// <summary> Yes 버튼을 선택했을 때 팝업을 닫고 지정된 동작을 실행한다. </summary>
    private void HandleYesClicked()
    {
        Close(_yesAction);
        Managers.Sound.PlaySfx(SoundKey.Name.SfxType.Confirm);
    }

    /// <summary> No 버튼을 선택했을 때 팝업을 닫는다. </summary>
    private void HandleNoClicked()
    {
        Close();
        Managers.Sound.PlaySfx(SoundKey.Name.SfxType.Cancel);
    }
}