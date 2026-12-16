using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 인벤토리와 크레딧을 담고 메뉴, 고용, 강화 팝업을 여는 HUD다 </summary>
public sealed class PlayerHUD : BaseHUD
{
    // Crew.csv의 채집원 ID
    private const int GathererId = 1;

    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Sprite _upgradeButtonSprite;
    private CommanderUpgrades _upgrades;
    private CrewRoster _crewRoster;
    private CrewData _gatherer;
    private GameObject _hireDot;

    protected override void OnAwake()
    {
    }

    protected override void OnStart()
    {
        Button menuButton = CreateButton(transform, _font, _upgradeButtonSprite, "메뉴", new Vector2(0.92f, 0.90f), new Vector2(0.98f, 0.97f));
        menuButton.onClick.AddListener(OpenMenu);

        Button hireButton = CreateButton(transform, _font, _upgradeButtonSprite, "고용", new Vector2(0.79f, 0.03f), new Vector2(0.88f, 0.13f));
        hireButton.onClick.AddListener(OpenHire);

        _crewRoster = FindObjectOfType<CrewRoster>();
        _gatherer = Managers.Table.Crew.Get(GathererId);
        _hireDot = Managers.Resource.Spawn(ResourceKey.Path.UI + "RedDot", hireButton.transform);

        _upgrades = GameObject.FindGameObjectWithTag(TagKey.Player)?.GetComponent<CommanderUpgrades>();

        if (_upgrades == null)
        {
            CPrint.Error("[PlayerHUD] 플레이어의 CommanderUpgrades를 찾을 수 없어 강화 버튼을 만들지 않습니다.");
            return;
        }

        Button upgradeButton = CreateButton(transform, _font, _upgradeButtonSprite, "강화", new Vector2(0.89f, 0.03f), new Vector2(0.98f, 0.13f));
        upgradeButton.onClick.AddListener(OpenUpgrades);
    }

    protected override void OnUpdate()
    {
        if (_hireDot != null)
        {
            _hireDot.SetActive(CanHireGatherer());
        }
    }

    private void OpenMenu()
    {
        Managers.UI.OpenPopup<GameMenuPopup>();
    }

    /// <summary> GYH : 채집원 고용 팝업을 열고 씬의 CrewRoster와 잇는다 </summary>
    // TODO : 탐사원 고용 추가 (고용 횟수와 빨간 점 조건도 직군별로)
    private void OpenHire()
    {
        CrewHirePopup popup = Managers.UI.OpenPopup<CrewHirePopup>();

        if (popup == null)
        {
            return;
        }

        // 잇지 못하면 팝업에 "준비 중"이 뜬다
        if (_crewRoster == null || _gatherer == null)
        {
            CPrint.Error("[PlayerHUD] 씬의 CrewRoster나 채집원 데이터를 찾을 수 없어 고용할 수 없습니다.");
            return;
        }

        popup.Set(_gatherer.Name, () => TryHire(popup, _crewRoster, _gatherer));
        RefreshHire(popup, _crewRoster, _gatherer);
    }

    private static bool TryHire(CrewHirePopup popup, CrewRoster roster, CrewData crew)
    {
        if (!roster.TryHire(crew))
        {
            return false;
        }

        RefreshHire(popup, roster, crew);
        return true;
    }

    /// <summary> GYH : 대원 수, 침대 수, 다음 고용 비용을 팝업에 넣는다 </summary>
    private static void RefreshHire(CrewHirePopup popup, CrewRoster roster, CrewData crew)
    {
        int hireCost = CrewRoster.GetHireCost(crew, roster.GathererHiredCount);
        popup.SetHireInfo(roster.CrewCount, roster.BedCount, hireCost);
    }

    // CheckHirable은 고용할 수 없을 때마다 로그를 찍어 사용 X
    private bool CanHireGatherer()
    {
        if (_crewRoster == null || _gatherer == null || _crewRoster.CrewCount >= _crewRoster.BedCount)
        {
            return false;
        }

        int hireCost = CrewRoster.GetHireCost(_gatherer, _crewRoster.GathererHiredCount);
        return Managers.Currency.CanSpend(CurrencyType.Credit, hireCost);
    }

    private void OpenUpgrades()
    {
        if (_upgrades != null)
        {
            Managers.UI.OpenPopup<UpgradePopup>()?.SetCommander(_upgrades);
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
