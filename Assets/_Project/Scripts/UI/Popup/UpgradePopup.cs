using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 사령관, 대원, 숙소 강화를 탭으로 나눠 보여 주는 팝업 </summary>
// 연 쪽이 바로 SetCommander를 한 번만 부른다. 다시 부르면 줄이 겹친다
// TODO : 대원 탭은 CrewUpgrade와 잇고, 숙소 탭은 강화 기능이 생기면 줄을 넣는다. 그전에는 "준비 중"이 뜬다
public class UpgradePopup : BasePopup
{
    // ShowTab이 번호로 버튼을 찾으니 Buttons와 순서를 맞춘다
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

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<RectTransform>(typeof(Rects));

        _currency = Managers.Currency;

        SubscribeEvents();
        ShowTab(Tab.Commander);
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.CommanderTabBtn).onClick.AddListener(() => ShowTab(Tab.Commander));
        Get<Button>(Buttons.CrewTabBtn).onClick.AddListener(() => ShowTab(Tab.Crew));
        Get<Button>(Buttons.DormTabBtn).onClick.AddListener(() => ShowTab(Tab.Dorm));

        // 소리 재생 중 예외가 나도 버튼이 동작하도록 버튼부터 연결한다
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
    }

    #region ===== 탭 =====

    private void ShowTab(Tab tab)
    {
        for (int i = 0; i <= (int)Tab.Dorm; i++)
        {
            Get<Button>((Buttons)i).image.color = i == (int)tab ? _selectedTabColor : _tabColor;
        }

        Get<RectTransform>(Rects.CommanderRows).gameObject.SetActive(tab == Tab.Commander);
        Get<TMP_Text>(Texts.EmptyText).gameObject.SetActive(tab != Tab.Commander);
    }

    #endregion ===== 탭 =====

    #region ===== 사령관 =====

    /// <summary> GYH : 사령관 강화를 받아 종류마다 한 줄씩 만든다 </summary>
    public void SetCommander(CommanderUpgrades commander)
    {
        _commander = commander;

        foreach (CommanderUpgradeRule rule in commander.Rules)
        {
            // 꺼진 칸에 만들면 UpgradeRow의 Awake가 돌지 않아 Set에서 예외가 난다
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

        _commander.Changed += RefreshCommander;
    }

    private void RefreshCommander()
    {
        foreach (UpgradeRow row in _commanderRows)
        {
            row.UpdateUI();
        }
    }

    private void HandleCurrencyChanged(CurrencyType type, double amount)
    {
        if (type == CurrencyType.Credit)
        {
            RefreshCommander();
        }
    }

    #endregion ===== 사령관 =====
}
