using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 인벤토리와 크레딧을 담고 사령관 강화 팝업을 여는 HUD다 </summary>
public sealed class PlayerHUD : BaseHUD
{
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Sprite _upgradeButtonSprite;
    private CommanderUpgrades _upgrades;

    protected override void OnAwake()
    {
    }

    protected override void OnStart()
    {
        _upgrades = GameObject.FindGameObjectWithTag(TagKey.Player)?.GetComponent<CommanderUpgrades>();

        if (_upgrades == null)
        {
            return;
        }

        Button button = CreateButton(transform, _font, _upgradeButtonSprite, "사령관 강화", new Vector2(0.78f, 0.90f), new Vector2(0.98f, 0.97f));
        button.onClick.AddListener(OpenUpgrades);
    }

    protected override void OnUpdate()
    {
    }

    private void OpenUpgrades()
    {
        if (_upgrades != null)
        {
            Managers.UI.OpenPopup<CommanderUpgradePopup>()?.SetCommander(_upgrades);
        }
    }

    internal static Button CreateButton(Transform parent, TMP_FontAsset font, Sprite sprite, string label, Vector2 min, Vector2 max)
    {
        GameObject root = new(label, typeof(RectTransform), typeof(Image), typeof(Button));

        root.layer = parent.gameObject.layer;
        Place((RectTransform)root.transform, parent, min, max);

        Button button = root.GetComponent<Button>();
        Image background = root.GetComponent<Image>();
        background.sprite = sprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.25f, 0.45f, 0.54f);
        button.targetGraphic = background;

        TextMeshProUGUI text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();

        text.gameObject.layer = root.layer;
        Place(text.rectTransform, root.transform, Vector2.zero, Vector2.one);

        text.font = font;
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
}
