using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 침대 수와 비용을 보여 주고 대원을 고용하는 팝업 </summary>
// 연 쪽이 바로 Set과 SetHireInfo를 부른다. 고용한 뒤에도 SetHireInfo를 다시 불러 침대와 비용을 맞춘다
public class CrewHirePopup : BasePopup
{
    private enum Buttons
    {
        HireBtn,
    }

    private enum Texts
    {
        NameText,
        BedText,
        HireText,
        ExplorerText,
    }

    [Header("버튼 글자")]
    [SerializeField] private Color _textColor = Color.black;
    [SerializeField] private Color _blockedTextColor = Color.white;

    // 탐사원을 고용할 수 있게 되는 구역
    private const int ExplorerZoneId = 3;

    private CurrencyManager _currency;
    private Func<bool> _tryHire;

    private bool _hasHireInfo;
    private int _crewCount;
    private int _bedCount;
    private int _hireCost;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));

        _currency = Managers.Currency;

        SubscribeEvents();
        Refresh();
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.HireBtn).onClick.AddListener(HandleHireClicked);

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
        Get<Button>(Buttons.HireBtn)?.onClick.RemoveAllListeners();
        UnsubscribeEvents();
    }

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
    }

    #region ===== 설정 =====

    /// <summary> GYH : 직군 이름과 고용할 때 부를 함수를 받는다 </summary>
    // tryHire가 크레딧도 뺀다. 고용했으면 true를 돌려준다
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
        // 열고 닫히는 연출 중이거나 그사이 조건이 바뀌었으면 고용하지 않는다
        if (!IsRaycastEnabled || GetBlockReason() != null)
        {
            Refresh();
            return;
        }

        if (!_tryHire())
        {
            CPrint.Error($"[CrewHirePopup] 고용에 실패했습니다. 대원 {_crewCount}/{_bedCount}, 비용 {_hireCost}");
            Managers.UI.OpenToastMessage("고용하지 못했습니다");
        }
    }

    /// <summary> GYH : 고용할 수 없는 까닭을 버튼에 쓸 글로 반환한다. 고용할 수 있으면 null </summary>
    private string GetBlockReason()
    {
        if (_tryHire == null || !_hasHireInfo)
        {
            return "준비 중";
        }

        if (_crewCount >= _bedCount)
        {
            return "침대가 꽉 찼습니다";
        }

        if (!_currency.CanSpend(CurrencyType.Credit, _hireCost))
        {
            return $"크레딧 부족  {_hireCost:#,0}";
        }

        return null;
    }

    private void Refresh()
    {
        Get<TMP_Text>(Texts.BedText).text = _hasHireInfo ? $"침대  {_crewCount} / {_bedCount}" : "침대  -";

        string blockReason = GetBlockReason();
        Get<TMP_Text>(Texts.HireText).text = blockReason ?? $"고용  {_hireCost:#,0} 크레딧";

        Button hireButton = Get<Button>(Buttons.HireBtn);
        hireButton.interactable = blockReason == null;
        Get<TMP_Text>(Texts.HireText).color = blockReason == null ? _textColor : _blockedTextColor;

        // TODO : 탐사원이 깃발을 오가게 되면 고용 버튼으로 교체
        Get<TMP_Text>(Texts.ExplorerText).text = Managers.Zone.IsOpened(ExplorerZoneId)
            ? "준비 중" : $"{ExplorerZoneId}구역 개방 후 고용";
    }

    private void HandleCurrencyChanged(CurrencyType type, double amount)
    {
        if (type == CurrencyType.Credit)
        {
            Refresh();
        }
    }

    #endregion ===== 고용 =====
}
