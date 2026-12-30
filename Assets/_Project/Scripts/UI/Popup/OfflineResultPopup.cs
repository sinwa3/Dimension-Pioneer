using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 오프라인 보상을 보여 주고 지급하는 팝업 </summary>
// 받기를 눌러 닫힐 때 지급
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
        CreditText,
        DetailText,
        ReceiveText,
    }

    private enum Sliders
    {
        TimeSlider,
    }

    private enum Panels
    {
        Bg,
    }

    [Header("정산 연출")]
    [Tooltip("게이지와 숫자가 올라가는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _countDuration = 1.4f;
    [SerializeField] private Color _skipColor = Color.gray;
    [SerializeField] private Color _receiveColor = Color.yellow;

    [Header("자원과 탐사도 글")]
    [Tooltip("글 한 줄마다 팝업이 길어지는 높이")]
    [Min(0f)]
    [SerializeField] private float _detailLineHeight = 40f;

    private OfflineSettlement _settlement;
    private Tween _countTween;
    private bool _isCounted;
    private Action _receiveAction;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Slider>(typeof(Sliders));
        Bind<RectTransform>(typeof(Panels));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.ReceiveBtn).onClick.AddListener(HandleReceiveClicked);
    }

    protected override void OnOpened()
    {
        base.OnOpened();

        // 열리기 전에 이미 끝냈으면 연출 X
        if (!_isCounted)
        {
            _countTween = DOVirtual.Float(0f, 1f, _countDuration, ShowProgress).SetEase(Ease.OutQuad)
                .SetUpdate(true).OnComplete(FinishCount);
        }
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
    }

    /// <summary> GYH : 정산 결과를 받아 표시할 준비를 한다 </summary>
    public void Set(OfflineSettlement settlement, Action receiveAction)
    {
        _settlement = settlement;
        _receiveAction = receiveAction;

        Get<TMP_Text>(Texts.CrewText).text = GetCrewText();
        Get<TMP_Text>(Texts.MaxTimeText).text = $"최대 {GetTimeText(settlement.MaxSeconds)}";
        Get<TMP_Text>(Texts.DetailText).text = "";
        Get<TMP_Text>(Texts.ReceiveText).text = "건너뛰기";
        Get<Button>(Buttons.ReceiveBtn).image.color = _skipColor;

        // 자원은 최대 두 줄로 계산
        int lineCount = settlement.Explorations.Count + (settlement.Gathered.Count > 0 ? 2 : 0);
        Get<RectTransform>(Panels.Bg).sizeDelta += Vector2.up * (lineCount * _detailLineHeight);
        ShowProgress(0f);
    }

    private string GetCrewText()
    {
        List<string> crews = new();

        if (_settlement.GathererCount > 0)
        {
            crews.Add($"채집원 {_settlement.GathererCount}명");
        }

        if (_settlement.ExplorerCount > 0)
        {
            crews.Add($"탐사원 {_settlement.ExplorerCount}명");
        }

        return string.Join(", ", crews);
    }

    /// <summary> GYH : 탐사도와 자원 글을 반환한다 </summary>
    private string GetDetailText()
    {
        List<string> lines = _settlement.Explorations
            .Select(item => $"{item.ZoneId}구역 탐사도 {GetPercent(item.Before)}% → {GetPercent(item.After)}%").ToList();

        IReadOnlyDictionary<CurrencyType, int> storable = _settlement.GetStorable();
        int storedCount = storable.Values.Sum();
        int lostCount = _settlement.Gathered.Values.Sum() - storedCount;

        if (storedCount > 0)
        {
            lines.Add("획득 자원  " + string.Join("  ", storable.Where(item => item.Value > 0)
                .Select(item => CurrencyText.Get(item.Key, item.Value))));
        }

        if (lostCount > 0)
        {
            lines.Add($"<color=#FF9D5C>보관함이 가득 찼습니다 ({lostCount:#,0}개 초과)</color>");
        }

        return string.Join("\n", lines);
    }

    // 깃발 창과 같게 버림
    private static int GetPercent(float progress)
    {
        return Mathf.FloorToInt(progress * 100f);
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

        // 보관함을 불러온 뒤에 계산
        Get<TMP_Text>(Texts.DetailText).text = GetDetailText();
    }

    /// <summary> GYH : 시간, 게이지, 크레딧을 진행률(0~1)만큼 표시한다 </summary>
    // 게이지는 최대 시간 중 비운 비율까지만 참
    private void ShowProgress(float progress)
    {
        Get<TMP_Text>(Texts.TimeText).text = GetTimeText((long)(_settlement.AwaySeconds * (double)progress));
        Get<TMP_Text>(Texts.CreditText).text = $"+{(long)(_settlement.Credit * (double)progress):#,0}";
        Get<Slider>(Sliders.TimeSlider).value = (float)_settlement.AwaySeconds / _settlement.MaxSeconds * progress;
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
