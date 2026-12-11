using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 강화별 효과와 비용을 표시하고 구매를 요청한다 </summary>
public sealed class CommanderUpgradePopup : BasePopup
{
    private enum Panels { Bg }

    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Sprite _rowSprite;
    [SerializeField] private Sprite _closeSprite;
    private readonly List<Button> _buttons = new();
    private CommanderUpgrades _upgrades;
    private CurrencyManager _currency;

    protected override void OnAwake()
    {
        Bind<RectTransform>(typeof(Panels));
        PlayerHUD.CreateButton(Get<RectTransform>(Panels.Bg), _font, _closeSprite, "닫기", new Vector2(0.70f, 0.02f), new Vector2(0.98f, 0.12f)).name = "CloseBtn";
    }

    protected override void OnStart()
    {
    }

    protected override void OnUpdate()
    {
    }

    public override void OnInputKey()
    {
        if (Managers.Input.KeyDown_Esc)
        {
            RequestClose();
        }
    }

    public void SetCommander(CommanderUpgrades upgrades)
    {
        _upgrades = upgrades;
        _currency = Managers.Currency;
        RectTransform panel = Get<RectTransform>(Panels.Bg);
        int count = upgrades.Rules.Count;

        for (int i = 0; i < count; i++)
        {
            CommanderUpgradeRule rule = upgrades.Rules[i];
            float rowHeight = 0.84f / count;
            Button button = PlayerHUD.CreateButton(panel, _font, _rowSprite, rule.Label,
                new Vector2(0.02f, 0.98f - (i + 0.95f) * rowHeight),
                new Vector2(0.98f, 0.98f - (i + 0.05f) * rowHeight));
            button.onClick.AddListener(() => Purchase(rule.Stat));
            _buttons.Add(button);
        }

        _currency.OnChanged += HandleCurrencyChanged;
        _upgrades.Changed += Refresh;

        Refresh();
    }

    private void Purchase(CommanderStat stat)
    {
        if (IsRaycastEnabled && _upgrades != null)
        {
            _upgrades.TryPurchase(stat);
        }
    }

    private void HandleCurrencyChanged(CurrencyType type, double amount)
    {
        if (type == CurrencyType.Credit)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        if (_upgrades == null)
        {
            return;
        }

        for (int i = 0; i < _buttons.Count; i++)
        {
            CommanderUpgradeRule rule = _upgrades.Rules[i];
            int level = _upgrades.Level(rule.Stat);
            double cost = _upgrades.Cost(rule.Stat);
            bool atMax = level >= rule.MaxLevel;
            Button button = _buttons[i];
            button.interactable = !atMax && _currency.CanSpend(CurrencyType.Credit, cost);
            string price = atMax ? "최대 레벨" : $"{cost:#,0} 크레딧";

            button.GetComponentInChildren<TMP_Text>().text = $"{rule.Label}  {level}/{rule.MaxLevel}\n{rule.Effect}   {price}";
        }
    }

    protected override void DestroyOverride()
    {
        if (_currency != null)
        {
            _currency.OnChanged -= HandleCurrencyChanged;
        }

        if (_upgrades != null)
        {
            _upgrades.Changed -= Refresh;
        }
    }
}
