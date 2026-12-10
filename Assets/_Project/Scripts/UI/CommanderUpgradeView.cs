using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 사령관 강화 목록과 현재 레벨, 효과, 다음 비용을 표시한다 </summary>
public sealed class CommanderUpgradeView : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset _font;
    private CommanderUpgrades _upgrades;
    private CurrencyManager _currency;
    private GameObject _panel;
    private readonly List<Button> _buttons = new();

    private void Start()
    {
        _upgrades = GameObject.FindGameObjectWithTag(TagKey.Player)?.GetComponent<CommanderUpgrades>();
        if (_upgrades == null) return;
        var toggle = MakeButton(transform, "사령관 강화", new Vector2(0.78f, 0.90f), new Vector2(0.98f, 0.97f));
        _panel = new GameObject("Commander Upgrades", typeof(RectTransform), typeof(Image));
        Place((RectTransform)_panel.transform, transform, new Vector2(0.63f, 0.44f), new Vector2(0.98f, 0.89f));
        _panel.GetComponent<Image>().color = new Color(0.07f, 0.10f, 0.14f, 0.96f);
        int count = _upgrades.Rules.Count;
        for (int i = 0; i < count; i++)
        {
            var rule = _upgrades.Rules[i];
            var button = MakeButton(_panel.transform, rule.Label,
                new Vector2(0.02f, 1f - (i + 0.95f) / count), new Vector2(0.98f, 1f - (i + 0.05f) / count));
            button.onClick.AddListener(() => _upgrades.TryPurchase(rule.Stat));
            _buttons.Add(button);
        }
        toggle.onClick.AddListener(() => _panel.SetActive(!_panel.activeSelf));
        _panel.SetActive(false);
        _currency = Managers.Currency;
        _currency.OnChanged += OnCurrencyChanged;
        _upgrades.Changed += Refresh;
        Refresh();
    }

    private void OnCurrencyChanged(CurrencyType type, double amount)
    {
        if (type == CurrencyType.Credit) Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            var rule = _upgrades.Rules[i];
            int level = _upgrades.Level(rule.Stat);
            double cost = _upgrades.Cost(rule.Stat);
            bool max = level >= rule.MaxLevel;
            _buttons[i].interactable = !max && _currency.CanSpend(CurrencyType.Credit, cost);
            string price = max ? "최대 레벨" : $"{cost:#,0} 크레딧";
            _buttons[i].GetComponentInChildren<TMP_Text>().text = $"{rule.Label}  {level}/{rule.MaxLevel}\n{rule.Effect}   {price}";
        }
    }

    private Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        Place((RectTransform)obj.transform, parent, min, max);
        var button = obj.GetComponent<Button>();
        button.targetGraphic = obj.GetComponent<Image>();
        button.targetGraphic.color = new Color(0.22f, 0.32f, 0.42f);
        var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        Place(text.rectTransform, obj.transform, Vector2.zero, Vector2.one);
        text.font = _font;
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = 22f;
        text.raycastTarget = false;
        return button;
    }

    private static void Place(RectTransform rect, Transform parent, Vector2 min, Vector2 max)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (_currency != null) _currency.OnChanged -= OnCurrencyChanged;
        if (_upgrades != null) _upgrades.Changed -= Refresh;
    }
}
