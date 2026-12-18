using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 사령관, 대원, 숙소 강화를 탭으로 나눠 보여 주는 팝업 </summary>
// 연 쪽에서 SetCommander를 한 번만 호출 (또 부르면 줄이 겹침)
// TODO : 대원 탭은 CrewUpgrade 연결
public class UpgradePopup : BasePopup
{
    // Buttons와 순서 맞추기 (ShowTab이 번호로 찾음)
    private enum Tab
    {
        Commander,
        Crew,
        Dorm,
    }

    private enum Buttons
    {
        CommanderTabBtn,
        CrewTabBtn,
        DormTabBtn,
    }

    private enum Texts
    {
        EmptyText,
        CreditText,
    }

    private enum Rects
    {
        CommanderRows,
    }

    [Header("탭")]
    [SerializeField] private Color _tabColor = new Color(0.4f, 0.42f, 0.48f);
    [SerializeField] private Color _selectedTabColor = new Color(0.25f, 0.45f, 0.85f);

    private readonly List<UpgradeRow> _commanderRows = new();

    private CurrencyManager _currency;
    private CommanderUpgrades _commander;

    private Shelter _shelter;
    private ShelterUpgrade _shelterUpgrade;
    private UpgradeRow _dormRow;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<RectTransform>(typeof(Rects));

        _currency = Managers.Currency;

        MakeDormRow();
        SubscribeEvents();
        ShowTab(Tab.Commander);
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.CommanderTabBtn).onClick.AddListener(() => ShowTab(Tab.Commander));
        Get<Button>(Buttons.CrewTabBtn).onClick.AddListener(() => ShowTab(Tab.Crew));
        Get<Button>(Buttons.DormTabBtn).onClick.AddListener(() => ShowTab(Tab.Dorm));

        // 소리에서 예외가 나도 동작하게 버튼부터 연결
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
        UnsubscribeEvents();
    }

    // 사령관 강화는 SetCommander에서 구독한다
    private void SubscribeEvents()
    {
        _currency.OnChanged += HandleCurrencyChanged;

        if (_dormRow != null)
        {
            _shelterUpgrade.OnShelterUpgraded += HandleShelterUpgraded;
        }
    }

    private void UnsubscribeEvents()
    {
        if (_currency != null)
        {
            _currency.OnChanged -= HandleCurrencyChanged;
        }

        if (_commander != null)
        {
            _commander.Changed -= RefreshCommander;
        }

        if (_shelterUpgrade != null)
        {
            _shelterUpgrade.OnShelterUpgraded -= HandleShelterUpgraded;
        }
    }

    private void HandleCurrencyChanged(CurrencyType type, double amount)
    {
        if (type == CurrencyType.Credit)
        {
            RefreshCommander();
        }
        else if (type == CurrencyType.Spore)
        {
            RefreshDorm();
        }
    }

    #region ===== 탭 =====

    private void ShowTab(Tab tab)
    {
        for (int i = 0; i <= (int)Tab.Dorm; i++)
        {
            Get<Button>((Buttons)i).image.color = i == (int)tab ? _selectedTabColor : _tabColor;
        }

        // 칸을 끄면 새 줄의 Awake가 안 도니 줄만 끄기
        foreach (UpgradeRow row in _commanderRows)
        {
            row.gameObject.SetActive(tab == Tab.Commander);
        }

        bool isDormShown = tab == Tab.Dorm && _dormRow != null;
        Get<TMP_Text>(Texts.EmptyText).gameObject.SetActive(tab != Tab.Commander && !isDormShown);

        // 숙소 탭의 포자 글자를 크레딧이 덮는 것 방지
        Get<TMP_Text>(Texts.CreditText).GetComponent<CurrencyAmountView>().enabled = !isDormShown;

        if (_dormRow != null)
        {
            _dormRow.gameObject.SetActive(isDormShown);
            RefreshDorm();
        }
    }

    #endregion ===== 탭 =====

    #region ===== 사령관 =====

    /// <summary> GYH : 사령관 강화를 받아 종류마다 한 줄씩 만든다 </summary>
    public void SetCommander(CommanderUpgrades commander)
    {
        _commander = commander;

        foreach (CommanderUpgradeRule rule in commander.Rules)
        {
            UpgradeRow row = Managers.UI.MakeSlot<UpgradeRow>(Get<RectTransform>(Rects.CommanderRows));

            if (row == null)
            {
                CPrint.Error("[UpgradePopup] UpgradeRow 프리팹이 없어 강화 줄을 만들지 못했습니다.");
                return;
            }

            CommanderStat stat = rule.Stat;
            row.Set(rule.Label, rule.Effect, rule.MaxLevel,
                () => commander.Level(stat), () => commander.Cost(stat), () => commander.TryPurchase(stat));

            _commanderRows.Add(row);
        }

        // 강화 항목이 늘어나도 마지막 구매 버튼까지 패널 안에 배치한다.
        if (_commanderRows.Count > 0)
        {
            var panel = Get<RectTransform>(Rects.CommanderRows);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            float height = ((RectTransform)_commanderRows[0].transform).rect.height;
            float available = panel.rect.height - layout.spacing * (_commanderRows.Count - 1);
            float scale = Mathf.Clamp01(available / (_commanderRows.Count * height));
            layout.childScaleHeight = layout.childScaleWidth = true;
            foreach (var row in _commanderRows) row.transform.localScale = Vector3.one * scale;
        }
        _commander.Changed += RefreshCommander;
    }

    private void RefreshCommander()
    {
        foreach (UpgradeRow row in _commanderRows)
        {
            row.UpdateUI();
        }
    }

    #endregion ===== 사령관 =====

    #region ===== 숙소 =====

    /// <summary> GYH : 씬의 숙소를 찾아 침대 강화 줄을 만든다 </summary>
    private void MakeDormRow()
    {
        _shelter = FindObjectOfType<Shelter>();
        _shelterUpgrade = FindObjectOfType<ShelterUpgrade>();

        // 숙소가 없는 테스트 씬은 "준비 중" 표시
        if (_shelter == null || _shelterUpgrade == null)
        {
            return;
        }

        _dormRow = Managers.UI.MakeSlot<UpgradeRow>(Get<RectTransform>(Rects.CommanderRows));
    }

    /// <summary> GYH : 보이는 숙소 강화 줄과 포자 보유량을 갱신한다 </summary>
    private void RefreshDorm()
    {
        if (_dormRow == null || !_dormRow.gameObject.activeSelf)
        {
            return;
        }

        int bedCount = _shelter.BedCount;
        int maxCount = Managers.Table.ShelterUpgrade.Map.Count;
        string effect = _shelterUpgrade.UpgradeCount < maxCount
            ? $"고용 상한 {bedCount} → {bedCount + 1}명"
            : $"고용 상한 {bedCount}명";

        // 효과 글도 바뀌어서 UpdateUI 대신 Set
        _dormRow.Set("숙소 침대", effect, maxCount,
            () => _shelterUpgrade.UpgradeCount,
            () => Managers.Table.ShelterUpgrade.Get(_shelterUpgrade.UpgradeCount + 1).SporeCost,
            _shelterUpgrade.TryUpgrade, CurrencyType.Spore);

        Get<TMP_Text>(Texts.CreditText).text = $"포자  {_currency.Get(CurrencyType.Spore):#,0.##}";
    }

    private void HandleShelterUpgraded(int upgradeCount)
    {
        RefreshDorm();
    }

    #endregion ===== 숙소 =====
}
