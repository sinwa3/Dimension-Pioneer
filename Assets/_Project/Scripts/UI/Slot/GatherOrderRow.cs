using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 자원 하나를 캘 인원과 판매, 저장을 고르는 줄 </summary>
public class GatherOrderRow : SlotUI
{
    private enum Buttons
    {
        MinusBtn,
        PlusBtn,
        SellBtn,
        StoreBtn,
    }

    private enum Texts
    {
        CountText,
    }

    [SerializeField] private CurrencyType _type;

    [Tooltip("이 자원이 나오기 시작하는 구역")]
    [SerializeField] private int _zoneId;

    private GatherOrder _order;
    private Action _onChanged;

    /// <summary> GYH : 인원을 바꿀 곳과 바뀐 뒤 부를 함수를 받는다 </summary>
    // 줄의 Awake보다 먼저 불릴 수 있어 여기서 연결
    public void Set(GatherOrder order, Action onChanged)
    {
        _order = order;
        _onChanged = onChanged;

        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));

        AddClick(Buttons.MinusBtn, () => _order.MoveMember(_type, false));
        AddClick(Buttons.PlusBtn, () => _order.MoveMember(_type, true));
        AddClick(Buttons.SellBtn, () => _order.SetStored(_type, false));
        AddClick(Buttons.StoreBtn, () => _order.SetStored(_type, true));
    }

    /// <summary> GYH : 구역이 열렸으면 인원과 고른 방식을 표시한다 </summary>
    public override void UpdateUI()
    {
        // GatherOrder가 없는 테스트 씬에서도 숨김
        bool isShown = _order != null && Managers.Zone.IsOpened(_zoneId);
        gameObject.SetActive(isShown);

        if (!isShown)
        {
            return;
        }

        int count = _order.GetCount(_type);
        bool isStored = _order.IsStored(_type);

        Get<TMP_Text>(Texts.CountText).text = $"{count}명";
        Get<Button>(Buttons.MinusBtn).interactable = count > 0;
        Get<Button>(Buttons.PlusBtn).interactable = _order.GetCount(GatherOrder.DefaultType) > 0;

        // 고른 쪽은 꺼짐 색으로 표시
        Get<Button>(Buttons.SellBtn).interactable = isStored;
        Get<Button>(Buttons.StoreBtn).interactable = !isStored;
    }

    private void AddClick(Buttons button, Action action)
    {
        Get<Button>(button).onClick.AddListener(() =>
        {
            action();
            _onChanged();
        });
    }
}
