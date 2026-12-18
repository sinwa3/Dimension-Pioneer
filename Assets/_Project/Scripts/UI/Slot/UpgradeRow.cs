using System;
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

    private CurrencyType _costType;
    private int _maxLevel;
    private Func<int> _getLevel;
    private Func<double> _getCost;
    private Func<bool> _tryBuy;

    private string CostName => ZoneLighthouseView.GetDisplayName(_costType);

    private void Awake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Slider>(typeof(Sliders));

        Get<Button>(Buttons.BuyBtn).onClick.AddListener(HandleBuyClicked);
    }

    /// <summary> GYH : 보여 줄 내용과 구매할 때 부를 함수를 받는다 </summary>
    // tryBuy는 재화까지 빼고, 샀으면 true
    // 산 뒤 화면 갱신은 호출한 쪽에서
    public void Set(string label, string effect, int maxLevel, Func<int> getLevel, Func<double> getCost, Func<bool> tryBuy,
        CurrencyType costType = CurrencyType.Credit)
    {
        _costType = costType;
        _maxLevel = maxLevel;
        _getLevel = getLevel;
        _getCost = getCost;
        _tryBuy = tryBuy;

        Get<TMP_Text>(Texts.LabelText).text = label;
        Get<TMP_Text>(Texts.EffectText).text = effect;

        UpdateUI();
    }

    /// <summary> GYH : 레벨과 비용을 다시 읽고 살 수 없으면 버튼을 끈다 </summary>
    public override void UpdateUI()
    {
        Get<TMP_Text>(Texts.LevelText).text = $"{_getLevel()} / {_maxLevel}";
        Get<Slider>(Sliders.LevelSlider).value = (float)_getLevel() / _maxLevel;

        string blockReason = GetBlockReason();
        Get<TMP_Text>(Texts.BuyText).text = blockReason ?? $"{_getCost():#,0} {CostName}";

        Button buyButton = Get<Button>(Buttons.BuyBtn);
        buyButton.interactable = blockReason == null;
        Get<TMP_Text>(Texts.BuyText).color = blockReason == null ? _textColor : _blockedTextColor;
    }

    private void HandleBuyClicked()
    {
        // 그사이 조건이 바뀌었으면 사지 않는다
        if (GetBlockReason() != null)
        {
            UpdateUI();
            return;
        }

        if (!_tryBuy())
        {
            CPrint.Error($"[UpgradeRow] 강화에 실패했습니다. {Get<TMP_Text>(Texts.LabelText).text} {_getLevel()}/{_maxLevel}, 비용 {_getCost()}");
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

        if (!Managers.Currency.CanSpend(_costType, _getCost()))
        {
            return $"{CostName} 부족  {_getCost():#,0}";
        }

        return null;
    }
}
