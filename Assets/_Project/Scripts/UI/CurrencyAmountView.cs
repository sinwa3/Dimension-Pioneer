using TMPro;
using UnityEngine;

/// <summary> CDX : 선택한 재화의 이름과 현재 보유량을 표시한다 </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
[DisallowMultipleComponent]
public sealed class CurrencyAmountView : MonoBehaviour
{
    [SerializeField, Tooltip("표시할 재화 종류")]
    private CurrencyType _type = CurrencyType.Credit;

    [SerializeField, Tooltip("화면에 표시할 재화 이름")]
    private string _displayName = "크레딧";

    private TextMeshProUGUI _text;
    private CurrencyManager _currency;

    /// <summary> CDX : 보유량 변경을 구독하고 저장된 현재 잔액을 표시한다 </summary>
    private void OnEnable()
    {
        _text = GetComponent<TextMeshProUGUI>();
        _currency = Managers.Currency;
        if (_currency != null)
        {
            _currency.OnChanged += HandleCurrencyChanged;
            HandleCurrencyChanged(_type, _currency.Get(_type));
        }
    }

    /// <summary> CDX : 표시가 끝나면 구독을 해제한다 </summary>
    private void OnDisable()
    {
        if (_currency != null)
        {
            _currency.OnChanged -= HandleCurrencyChanged;
        }
    }

    /// <summary> CDX : 선택한 재화가 변경되면 이름과 수량을 갱신한다 </summary>
    private void HandleCurrencyChanged(CurrencyType type, double amount)
    {
        if (type == _type)
        {
            _text.text = $"{_displayName}  {amount:#,0.##}";
        }
    }
}
