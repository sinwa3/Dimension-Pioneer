using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 침대 수와 비용을 보여 주고 대원을 고용하는 팝업 </summary>
// 연 쪽에서 Set, SetHireInfo 호출 (고용 뒤에는 SetHireInfo만 다시)
public class CrewHirePopup : BasePopup
{
    private enum Buttons
    {
        HireBtn,
        ExplorerHireBtn,
        ExplorerDismissBtn,
    }

    private enum Texts
    {
        NameText,
        BedText,
        HireText,
        ExplorerText,
        ExplorerCountText,
    }

    private enum Images
    {
        ExplorerImg,
    }

    [Header("버튼 글자")]
    [SerializeField] private Color _textColor = Color.black;
    [SerializeField] private Color _blockedTextColor = Color.white;

    [Header("3구역이 열리기 전 탐사원 그림")]
    [SerializeField] private Color _lockedImageColor = new(0.45f, 0.45f, 0.45f);

    // Crew.csv의 탐사원 ID
    private const int ExplorerId = 2;

    // 탐사원을 고용할 수 있게 되는 구역
    private const int ExplorerZoneId = 3;

    private const string DismissTitle = "탐사원 해고";
    private const string DismissContent = "정말 탐사원 한 명을 해고하시겠습니까?\n고용 비용은 환불되지 않습니다.";
    private const string DismissConfirm = "해고";
    private const string DismissBusy = "탐사 중인 탐사원은 해고할 수 없습니다";

    private CurrencyManager _currency;
    private Func<bool> _tryHire;
    private CrewRoster _crewRoster;
    private CrewData _explorer;
    private GatherOrderRow[] _gatherRows;

    private bool _hasHireInfo;
    private int _crewCount;
    private int _bedCount;
    private int _hireCost;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Image>(typeof(Images));

        _currency = Managers.Currency;
        _crewRoster = FindObjectOfType<CrewRoster>();
        _explorer = Managers.Table.Crew.Get(ExplorerId);
        _gatherRows = GetComponentsInChildren<GatherOrderRow>(true);

        GatherOrder gatherOrder = FindObjectOfType<GatherOrder>();

        foreach (GatherOrderRow row in _gatherRows)
        {
            row.Set(gatherOrder, RefreshGatherRows);
        }

        SubscribeEvents();
        Refresh();
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.HireBtn).onClick.AddListener(HandleHireClicked);
        Get<Button>(Buttons.ExplorerHireBtn).onClick.AddListener(HandleExplorerHireClicked);
        Get<Button>(Buttons.ExplorerDismissBtn).onClick.AddListener(HandleExplorerDismissClicked);
    }

    protected override void DestroyOverride()
    {
        UnsubscribeEvents();
    }

    private void SubscribeEvents()
    {
        _currency.OnChanged += HandleCurrencyChanged;
        Managers.Zone.OnZoneOpened += HandleZoneOpened;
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
    }

    #region ===== 설정 =====

    /// <summary> GYH : 직군 이름과 고용할 때 부를 함수를 받는다 </summary>
    // 크레딧도 tryHire에서 차감, 고용했으면 true
    public void Set(string crewName, Func<bool> tryHire)
    {
        _tryHire = tryHire;
        Get<TMP_Text>(Texts.NameText).text = crewName;
        Refresh();
    }

    /// <summary> GYH : 대원 수, 침대 수, 다음 고용 비용을 넣는다 </summary>
    public void SetHireInfo(int crewCount, int bedCount, int hireCost)
    {
        _crewCount = crewCount;
        _bedCount = bedCount;
        _hireCost = hireCost;
        _hasHireInfo = true;

        Refresh();
    }

    #endregion ===== 설정 =====

    #region ===== 고용 =====

    private void HandleHireClicked()
    {
        // 연출 중이거나 조건이 바뀌었으면 고용 X
        if (!IsRaycastEnabled || GetBlockReason() != null)
        {
            Refresh();
            return;
        }

        if (!_tryHire())
        {
            CPrint.Error($"[CrewHirePopup] 고용에 실패했습니다. 대원 {_crewCount}/{_bedCount}, 비용 {_hireCost}");
            Managers.UI.OpenToastMessage("고용하지 못했습니다");
            return;
        }

        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.Purchase);
    }

    /// <summary> GYH : 탐사원을 고용하고 대원 수를 갱신한다 </summary>
    private void HandleExplorerHireClicked()
    {
        if (!IsRaycastEnabled || GetExplorerBlockReason() != null)
        {
            Refresh();
            return;
        }

        if (!_crewRoster.TryHire(_explorer))
        {
            CPrint.Error($"[CrewHirePopup] 탐사원 고용에 실패했습니다. 대원 {_crewCount}/{_bedCount}, 비용 {GetExplorerCost()}");
            Managers.UI.OpenToastMessage("고용하지 못했습니다");
            return;
        }

        _crewCount = _crewRoster.CrewCount;
        Refresh();
        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.Purchase);
    }

    /// <summary> GYH : 탐사원을 해고할지 확인 창으로 묻는다 </summary>
    private void HandleExplorerDismissClicked()
    {
        if (!IsRaycastEnabled || !CanDismissExplorer())
        {
            Refresh();
            return;
        }

        if (!_crewRoster.HasIdleExplorer())
        {
            Managers.UI.OpenToastMessage(DismissBusy);
            return;
        }

        Managers.UI.OpenPopup<AlertPopup>()?.Set(DismissTitle, DismissContent, true, DismissExplorer, dangerText: DismissConfirm);
    }

    /// <summary> GYH : 쉬는 탐사원 한 명을 해고하고 대원 수를 갱신한다 </summary>
    private void DismissExplorer()
    {
        // 확인하는 사이 탐사를 나갔으면 실패
        if (_crewRoster == null || !_crewRoster.TryDismissExplorer(_explorer))
        {
            Managers.UI.OpenToastMessage(DismissBusy);
            return;
        }

        _crewCount = _crewRoster.CrewCount;
        Refresh();
    }

    private bool CanDismissExplorer()
    {
        return _explorer != null && GetExplorerCount() > 0;
    }

    private int GetExplorerCount()
    {
        return _crewRoster == null ? 0 : _crewRoster.ExplorerHiredCount;
    }

    /// <summary> GYH : 채집원을 고용할 수 없는 까닭을 버튼에 쓸 글로 반환한다. 고용할 수 있으면 null </summary>
    private string GetBlockReason()
    {
        return _tryHire == null ? "준비 중" : GetBlockReason(_hireCost);
    }

    /// <summary> GYH : 탐사원을 고용할 수 없는 까닭을 반환한다. 고용할 수 있으면 null </summary>
    private string GetExplorerBlockReason()
    {
        if (!Managers.Zone.IsOpened(ExplorerZoneId))
        {
            return $"{ExplorerZoneId}구역 개방 후 고용";
        }

        return _crewRoster == null || _explorer == null ? "준비 중" : GetBlockReason(GetExplorerCost());
    }

    /// <summary> GYH : 침대나 크레딧이 모자란 까닭을 반환한다. 없으면 null </summary>
    private string GetBlockReason(int hireCost)
    {
        if (!_hasHireInfo)
        {
            return "준비 중";
        }

        if (_crewCount >= _bedCount)
        {
            return "침대가 꽉 찼습니다";
        }

        if (!_currency.CanSpend(CurrencyType.Credit, hireCost))
        {
            return $"고용  {CurrencyText.Get(CurrencyType.Credit, hireCost, true)}";
        }

        return null;
    }

    private int GetExplorerCost()
    {
        return CrewRoster.GetHireCost(_explorer, _crewRoster.ExplorerHiredCount);
    }

    private void Refresh()
    {
        Get<TMP_Text>(Texts.BedText).text = _hasHireInfo ? $"침대  {_crewCount} / {_bedCount}" : "침대  -";

        string blockReason = GetBlockReason();
        SetHireButton(Buttons.HireBtn, Texts.HireText, blockReason == null,
            blockReason ?? $"고용  {CurrencyText.Get(CurrencyType.Credit, _hireCost)}");

        blockReason = GetExplorerBlockReason();
        SetHireButton(Buttons.ExplorerHireBtn, Texts.ExplorerText, blockReason == null,
            blockReason ?? $"고용  {CurrencyText.Get(CurrencyType.Credit, GetExplorerCost())}");
        Get<Image>(Images.ExplorerImg).color = Managers.Zone.IsOpened(ExplorerZoneId) ? Color.white : _lockedImageColor;

        Get<TMP_Text>(Texts.ExplorerCountText).text = $"{GetExplorerCount()}명";
        Get<Button>(Buttons.ExplorerDismissBtn).interactable = CanDismissExplorer();

        RefreshGatherRows();
    }

    private void SetHireButton(Buttons button, Texts text, bool canHire, string label)
    {
        Get<Button>(button).interactable = canHire;
        Get<TMP_Text>(text).text = label;
        Get<TMP_Text>(text).color = canHire ? _textColor : _blockedTextColor;
    }

    private void RefreshGatherRows()
    {
        foreach (GatherOrderRow row in _gatherRows)
        {
            row.UpdateUI();
        }
    }

    private void HandleCurrencyChanged(CurrencyType type, double amount)
    {
        if (type == CurrencyType.Credit)
        {
            Refresh();
        }
    }

    private void HandleZoneOpened(int zoneId)
    {
        if (_crewRoster != null)
        {
            _bedCount = _crewRoster.BedCount;
        }

        Refresh();
    }

    #endregion ===== 고용 =====
}
