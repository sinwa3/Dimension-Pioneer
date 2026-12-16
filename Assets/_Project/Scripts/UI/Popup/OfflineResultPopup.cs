using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 비운 동안 번 크레딧을 보여 주고 지급하는 팝업 </summary>
// 크레딧은 받기를 눌러 닫힐 때 지급
public class OfflineResultPopup : BasePopup
{
    private enum Buttons
    {
        ReceiveBtn,
    }

    private enum Texts
    {
        CrewText,
        TimeText,
        MaxTimeText,
        LimitText,
        CreditText,
        ReceiveText,
    }

    private enum Sliders
    {
        TimeSlider,
    }

    [Header("정산 연출")]
    [Tooltip("게이지와 숫자가 올라가는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _countDuration = 1.4f;
    [SerializeField] private Color _skipColor = Color.gray;
    [SerializeField] private Color _receiveColor = Color.yellow;

    private long _awaySeconds;
    private int _maxSeconds;
    private long _credit;

    private Tween _countTween;
    private bool _isCounted;
    private Action _receiveAction;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Slider>(typeof(Sliders));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.ReceiveBtn).onClick.AddListener(HandleReceiveClicked);

        // 소리에서 예외가 나도 버튼은 동작하게 마지막에 호출
        Managers.Sound.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
    }

    protected override void OnOpened()
    {
        base.OnOpened();

        // 열리기 전에 이미 끝냈으면 연출 X (실제 클릭은 막힘)
        if (!_isCounted)
        {
            _countTween = DOVirtual.Float(0f, 1f, _countDuration, ShowProgress).SetEase(Ease.OutQuad)
                .SetUpdate(true).OnComplete(FinishCount);
        }
    }

    protected override void OnUpdate()
    {
    }

    public override void OnInputKey()
    {
        if (Managers.Input.KeyDown_Enter || Managers.Input.TryUseEsc())
        {
            HandleReceiveClicked();
        }
    }

    protected override void DestroyOverride()
    {
        _countTween?.Kill();
        Get<TMP_Text>(Texts.CreditText)?.transform.DOKill();
        Get<Button>(Buttons.ReceiveBtn)?.onClick.RemoveAllListeners();
    }

    /// <summary> GYH : 정산 결과를 받아 표시할 준비를 한다 </summary>
    public void Set(long awaySeconds, int maxSeconds, int gathererCount, long credit, Action receiveAction)
    {
        _awaySeconds = awaySeconds;
        _maxSeconds = maxSeconds;
        _credit = credit;
        _receiveAction = receiveAction;

        Get<TMP_Text>(Texts.CrewText).text = $"채집원 {gathererCount}명이 일했습니다";
        Get<TMP_Text>(Texts.MaxTimeText).text = $"최대 {GetTimeText(maxSeconds)}";
        Get<TMP_Text>(Texts.ReceiveText).text = "건너뛰기";
        Get<Button>(Buttons.ReceiveBtn).image.color = _skipColor;
        ShowProgress(0f);
    }

    /// <summary> GYH : 건너뛰기나 받기를 처리한다 </summary>
    private void HandleReceiveClicked()
    {
        if (_isCounted)
        {
            Close(_receiveAction);
            return;
        }

        FinishCount();
    }

    private void FinishCount()
    {
        _countTween?.Kill();
        _isCounted = true;

        ShowProgress(1f);
        Get<TMP_Text>(Texts.ReceiveText).text = "받기";
        Get<Button>(Buttons.ReceiveBtn).image.color = _receiveColor;
        Get<TMP_Text>(Texts.CreditText).transform.DOPunchScale(Vector3.one * 0.15f, 0.25f).SetUpdate(true);

        if (_awaySeconds > _maxSeconds)
        {
            Get<TMP_Text>(Texts.LimitText).text = $"최대 {GetTimeText(_maxSeconds)}까지만 쌓입니다";
        }
    }

    /// <summary> GYH : 시간, 게이지, 크레딧을 진행률(0~1)만큼 표시한다 </summary>
    // 게이지는 최대 시간 중 비운 비율까지만 참
    private void ShowProgress(float progress)
    {
        Get<TMP_Text>(Texts.TimeText).text = GetTimeText((long)(_awaySeconds * (double)progress));
        Get<TMP_Text>(Texts.CreditText).text = $"+{(long)(_credit * (double)progress):#,0}";
        Get<Slider>(Sliders.TimeSlider).value = Mathf.Clamp01((float)_awaySeconds / _maxSeconds) * progress;
    }

    private static string GetTimeText(long seconds)
    {
        long hours = seconds / 3600;
        long minutes = seconds % 3600 / 60;

        if (hours == 0)
        {
            return $"{minutes}분";
        }

        return minutes == 0 ? $"{hours}시간" : $"{hours}시간 {minutes}분";
    }
}
