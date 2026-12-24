using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 강화 하나의 이름, 레벨, 효과, 비용을 보여 주고 구매를 요청하는 줄 </summary>
public class UpgradeRow : SlotUI
{
    private enum Buttons
    {
        BuyBtn,
    }

    private enum Texts
    {
        LabelText,
        EffectText,
        LevelText,
        BuyText,
    }

    private enum Sliders
    {
        LevelSlider,
    }

    [Header("버튼 글자")]
    [SerializeField] private Color _textColor = Color.black;
    [SerializeField] private Color _blockedTextColor = Color.white;

    private Func<string> _getEffect;
    private int _maxLevel;
    private Func<int> _getLevel;
    private Func<IReadOnlyList<CurrencyCost>> _getCosts;
    private Func<bool> _tryBuy;
    private Func<string> _getLockReason;

    private void Awake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Slider>(typeof(Sliders));

        Get<Button>(Buttons.BuyBtn).onClick.AddListener(HandleBuyClicked);
    }

    /// <summary> GYH : 보여 줄 내용과 구매할 때 부를 함수를 받는다 </summary>
    // tryBuy는 재화까지 빼고, 샀으면 true
    // getLockReason은 잠긴 까닭, 안 잠겼으면 null
    // 화면 갱신(UpdateUI)은 받은 뒤에도, 산 뒤에도 호출한 쪽에서
    public void Set(string label, Func<string> getEffect, int maxLevel, Func<int> getLevel,
        Func<IReadOnlyList<CurrencyCost>> getCosts, Func<bool> tryBuy, Func<string> getLockReason = null)
    {
        _getEffect = getEffect;
        _maxLevel = maxLevel;
        _getLevel = getLevel;
        _getCosts = getCosts;
        _tryBuy = tryBuy;
        _getLockReason = getLockReason;

        Get<TMP_Text>(Texts.LabelText).text = label;
    }

    /// <summary> GYH : 효과, 레벨, 비용을 다시 읽고 살 수 없으면 버튼을 끈다 </summary>
    public override void UpdateUI()
    {
        Get<TMP_Text>(Texts.EffectText).text = _getEffect();
        Get<TMP_Text>(Texts.LevelText).text = $"{_getLevel()} / {_maxLevel}";
        Get<Slider>(Sliders.LevelSlider).value = (float)_getLevel() / _maxLevel;

        string blockReason = GetBlockReason();
        Get<TMP_Text>(Texts.BuyText).text = blockReason ?? GetCostText();

        Button buyButton = Get<Button>(Buttons.BuyBtn);
        buyButton.interactable = blockReason == null;
        Get<TMP_Text>(Texts.BuyText).color = blockReason == null ? _textColor : _blockedTextColor;
    }

    private void HandleBuyClicked()
    {
        // 그사이 조건이 바뀌었으면 구매 X
        if (GetBlockReason() != null)
        {
            UpdateUI();
            return;
        }

        if (!_tryBuy())
        {
            CPrint.Error($"[UpgradeRow] 강화에 실패했습니다. {Get<TMP_Text>(Texts.LabelText).text} {_getLevel()}/{_maxLevel}, 비용 {GetCostText()}");
            Managers.UI.OpenToastMessage("강화하지 못했습니다");
        }
    }

    /// <summary> GYH : 살 수 없는 까닭을 버튼에 쓸 글로 반환한다. 살 수 있으면 null </summary>
    private string GetBlockReason()
    {
        if (_getLevel() >= _maxLevel)
        {
            return "최대 레벨";
        }

        string lockReason = _getLockReason?.Invoke();

        if (lockReason != null)
        {
            return lockReason;
        }

        // 모자란 재화마다 한 줄
        string[] shortages = _getCosts()
            .Where(cost => !Managers.Currency.CanSpend(cost.Type, cost.Amount))
            .Select(cost => $"{ZoneDepositSiteView.GetDisplayName(cost.Type)} 부족  {cost.Amount:#,0}")
            .ToArray();

        return shortages.Length == 0 ? null : JoinLines(shortages);
    }

    private string GetCostText()
    {
        return JoinLines(_getCosts().Select(cost => $"{cost.Amount:#,0} {ZoneDepositSiteView.GetDisplayName(cost.Type)}").ToArray());
    }

    /// <summary> GYH : 재화마다 한 줄씩 버튼에 쓸 글을 만든다 </summary>
    private static string JoinLines(string[] lines)
    {
        // 두 줄도 버튼에 들어가게 글자와 줄 간격 축소
        return (lines.Length > 1 ? "<size=75%><line-height=80%>" : "") + string.Join("\n", lines);
    }
}
