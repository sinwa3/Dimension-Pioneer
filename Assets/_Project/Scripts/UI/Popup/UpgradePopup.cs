using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 사령관, 대원, 숙소 강화를 탭으로 나눠 보여 주는 팝업 </summary>
// 연 쪽에서 SetCommander를 한 번만 호출 (또 부르면 줄이 겹침)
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
        // 대원, 숙소 줄도 여기에 생성
        CommanderRows,
    }

    [Header("탭")]
    [SerializeField] private Color _tabColor = new Color(0.4f, 0.42f, 0.48f);
    [SerializeField] private Color _selectedTabColor = new Color(0.25f, 0.45f, 0.85f);

    private readonly List<UpgradeRow> _commanderRows = new();

    private CurrencyManager _currency;
    private CommanderUpgrades _commander;

    private readonly List<UpgradeRow> _crewRows = new();
    private CrewUpgrade _crewUpgrade;

    private Shelter _shelter;
    private ShelterUpgrade _shelterUpgrade;
    private UpgradeRow _dormRow;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<RectTransform>(typeof(Rects));

        _currency = Managers.Currency;

        MakeCrewRows();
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

    // 사령관 강화는 SetCommander에서 구독
    private void SubscribeEvents()
    {
        _currency.OnChanged += HandleCurrencyChanged;
        Managers.Zone.OnZoneOpened += HandleZoneOpened;

        if (_crewUpgrade != null)
        {
            _crewUpgrade.OnCrewUpgraded += RefreshCrew;
        }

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

        if (Managers.Zone != null)
        {
            Managers.Zone.OnZoneOpened -= HandleZoneOpened;
        }

        if (_commander != null)
        {
            _commander.Changed -= RefreshCommander;
        }

        if (_crewUpgrade != null)
        {
            _crewUpgrade.OnCrewUpgraded -= RefreshCrew;
        }

        if (_shelterUpgrade != null)
        {
            _shelterUpgrade.OnShelterUpgraded -= HandleShelterUpgraded;
        }
    }

    private void HandleCurrencyChanged(CurrencyType type, double amount)
    {
        RefreshAll();
    }

    // 대원 강화의 잠김과 침대 수가 구역에 따라 바뀜
    private void HandleZoneOpened(int zoneId)
    {
        RefreshAll();
    }

    // 대원, 숙소는 안 보이면 건너뜀
    private void RefreshAll()
    {
        RefreshCommander();
        RefreshCrew();
        RefreshDorm();
    }

    #region ===== 탭 =====

    private void ShowTab(Tab tab)
    {
        for (int i = 0; i <= (int)Tab.Dorm; i++)
        {
            Get<Button>((Buttons)i).image.color = i == (int)tab ? _selectedTabColor : _tabColor;
        }

        foreach (UpgradeRow row in _commanderRows)
        {
            row.gameObject.SetActive(tab == Tab.Commander);
        }

        bool isCrewShown = tab == Tab.Crew && _crewRows.Count > 0;
        bool isDormShown = tab == Tab.Dorm && _dormRow != null;
        Get<TMP_Text>(Texts.EmptyText).gameObject.SetActive(tab != Tab.Commander && !isCrewShown && !isDormShown);

        // 대원, 숙소 탭의 재화 글자를 크레딧이 덮는 것 방지
        Get<TMP_Text>(Texts.CreditText).GetComponent<CurrencyAmountView>().enabled = !isCrewShown && !isDormShown;

        foreach (UpgradeRow row in _crewRows)
        {
            row.gameObject.SetActive(isCrewShown);
        }

        if (_dormRow != null)
        {
            _dormRow.gameObject.SetActive(isDormShown);
        }

        RefreshAll();
    }

    private string GetAmountText(CurrencyType type)
    {
        return $"{ZoneDepositSiteView.GetDisplayName(type)}  {_currency.Get(type):#,0.##}";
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
            row.Set(rule.Label, () => rule.Effect, rule.MaxLevel,
                () => commander.Level(stat), () => new[] { new CurrencyCost(CurrencyType.Credit, commander.Cost(stat)) },
                () => commander.TryPurchase(stat));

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
        RefreshCommander();
    }

    private void RefreshCommander()
    {
        foreach (UpgradeRow row in _commanderRows)
        {
            row.UpdateUI();
        }
    }

    #endregion ===== 사령관 =====

    #region ===== 대원 =====

    /// <summary> GYH : 씬의 대원 강화를 찾아 직군마다 한 줄씩 만든다 </summary>
    private void MakeCrewRows()
    {
        _crewUpgrade = FindObjectOfType<CrewUpgrade>();

        // 대원 강화가 없는 테스트 씬은 "준비 중" 표시
        if (_crewUpgrade == null)
        {
            return;
        }

        foreach (CrewUpgradeData data in Managers.Table.CrewUpgrade.Map.Values)
        {
            CrewData crew = Managers.Table.Crew.Map.Values.FirstOrDefault(item => item.Role == data.Role);

            if (crew == null)
            {
                CPrint.Error($"[UpgradePopup] Crew 표에 {data.Role}이 없어 강화 줄을 만들지 못했습니다.");
                continue;
            }

            UpgradeRow row = Managers.UI.MakeSlot<UpgradeRow>(Get<RectTransform>(Rects.CommanderRows));

            if (row == null)
            {
                return;
            }

            row.Set(crew.Name, () => GetCrewEffect(data, crew.CarryCapacity), data.MaxLevel,
                () => GetCrewLevel(data),
                () =>
                {
                    CrewUpgrade.TryNextUpgradeCostJugdement(data, GetCrewLevel(data), out List<CurrencyCost> costs);
                    return costs;
                },
                () => _crewUpgrade.TryUpgrade(data) == EUpgradableState.Success,
                () => Managers.Zone.IsOpened(data.RequiredZoneId) ? null : $"{data.RequiredZoneId}구역 개방 후 강화");

            _crewRows.Add(row);
        }
    }

    /// <summary> GYH : 보이는 대원 강화 줄과 크레딧, 광석 보유량을 갱신한다 </summary>
    private void RefreshCrew()
    {
        if (!_crewRows.Any(row => row.gameObject.activeSelf))
        {
            return;
        }

        foreach (UpgradeRow row in _crewRows)
        {
            row.UpdateUI();
        }

        // 두 재화가 한 줄에 들어가게 글자 크기 축소
        Get<TMP_Text>(Texts.CreditText).text = $"<size=70%>{GetAmountText(CurrencyType.Credit)}   {GetAmountText(CurrencyType.Ore)}";
    }

    private int GetCrewLevel(CrewUpgradeData data)
    {
        return data.Role == ECrewType.Gatherer ? _crewUpgrade.GathererLevel : _crewUpgrade.ExplorerLevel;
    }

    private string GetCrewEffect(CrewUpgradeData data, int baseCarry)
    {
        return data.Role == ECrewType.Gatherer ? GetCarryText(data, baseCarry) : GetExploreTimeText(data);
    }

    // GatherAgent의 운반량 계산과 같은 식
    private string GetCarryText(CrewUpgradeData data, int baseCarry)
    {
        int level = GetCrewLevel(data);
        int carry = baseCarry + level * data.CarryBonusPerLevel;

        return level < data.MaxLevel ? $"운반량 {carry} → {carry + data.CarryBonusPerLevel}개" : $"운반량 {carry}개";
    }

    private string GetExploreTimeText(CrewUpgradeData data)
    {
        int level = GetCrewLevel(data);

        return level < data.MaxLevel
            ? $"탐사 시간 {GetReducedPercent(data, level)} → {GetReducedPercent(data, level + 1)}% 단축"
            : $"탐사 시간 {GetReducedPercent(data, level)}% 단축";
    }

    // ExplorationManager의 파견 시간 계산과 같은 식
    private static int GetReducedPercent(CrewUpgradeData data, int level)
    {
        return Mathf.RoundToInt((1f - Mathf.Pow(1f - data.ExploreTimeReductionPerLevel, level)) * 100f);
    }

    #endregion ===== 대원 =====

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

        if (_dormRow == null)
        {
            return;
        }

        _dormRow.Set("숙소 침대", GetDormEffect, Managers.Table.ShelterUpgrade.Map.Count,
            () => _shelterUpgrade.UpgradeCount,
            () => new[] { new CurrencyCost(CurrencyType.Spore, Managers.Table.ShelterUpgrade.Get(_shelterUpgrade.UpgradeCount + 1).SporeCost) },
            _shelterUpgrade.TryUpgrade);
    }

    /// <summary> GYH : 보이는 숙소 강화 줄과 포자 보유량을 갱신한다 </summary>
    private void RefreshDorm()
    {
        if (_dormRow == null || !_dormRow.gameObject.activeSelf)
        {
            return;
        }

        _dormRow.UpdateUI();
        Get<TMP_Text>(Texts.CreditText).text = GetAmountText(CurrencyType.Spore);
    }

    private string GetDormEffect()
    {
        int bedCount = _shelter.BedCount;

        return _shelterUpgrade.UpgradeCount < Managers.Table.ShelterUpgrade.Map.Count
            ? $"고용 상한 {bedCount} → {bedCount + 1}명"
            : $"고용 상한 {bedCount}명";
    }

    private void HandleShelterUpgraded(int upgradeCount)
    {
        RefreshDorm();
    }

    #endregion ===== 숙소 =====
}
