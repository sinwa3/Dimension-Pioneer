using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 내리기와 분할에 사용할 수량을 확인한다 </summary>
public sealed class InventoryDropPopup : BasePopup
{
    private enum Texts { TitleText, CountText, MaxText, MessageText }
    private enum Images { ItemIcon }
    private enum Inputs { Amount }
    private enum Sliders { AmountSlider }
    private enum Buttons { Yes, No }

    [Header("버튼 글자")]
    [SerializeField] private Color _textColor = Color.black;
    [SerializeField] private Color _blockedTextColor = Color.gray;

    private int _maximum;
    private Func<int, bool> _tryApply;
    private StoragePopup _parent;
    private bool _split;
    private Action _closed;

    public static bool SplitKeyHeld => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

    public static void OpenSplit(ItemContainer owner, Vector2Int cell, StoragePopup parent = null, Action onSplit = null)
    {
        if (owner == null || Managers.UI.CurrentPopup != parent) return;
        var item = owner.GetItem(cell.x, cell.y);
        if (item == null) return;
        int count = owner.GetQuantity(cell.x, cell.y);
        var popup = Managers.UI.OpenPopup<InventoryDropPopup>();
        if (popup == null) return;
        popup._split = true;
        popup._parent = parent;
        popup.SetItem("나누기", item, count);
        if (count < 2 || !ItemTransferService.TryFindEmpty(owner, out _))
        {
            popup.ShowBlocked(count < 2 ? "2개 이상 있어야 나눌 수 있습니다" : "나눠 담을 빈 칸이 없습니다");
            return;
        }

        int maximum = Mathf.Min(count - 1, owner.Limit(item));
        popup.SetAmount(maximum, Mathf.Min(count / 2, maximum), amount =>
        {
            if (!ItemTransferService.TrySplit(owner, cell, item, count, amount)) return false;
            onSplit?.Invoke();
            return true;
        });
    }

    private void ShowBlocked(string message)
    {
        _tryApply = null;
        // 안내 글을 숨긴 슬라이더 자리로 옮김
        var messageText = Get<TMP_Text>(Texts.MessageText);
        var slider = Get<Slider>(Sliders.AmountSlider);
        messageText.text = message;
        messageText.rectTransform.anchoredPosition = ((RectTransform)slider.transform).anchoredPosition;
        slider.gameObject.SetActive(false);
        Get<TMP_Text>(Texts.MaxText).gameObject.SetActive(false);
        Get<TMP_InputField>(Inputs.Amount).gameObject.SetActive(false);
        SetConfirm(false);
        Get<Button>(Buttons.No).GetComponentInChildren<TMP_Text>().text = "닫기";
    }

    protected override void OnAwake()
    {
        Bind<TMP_Text>(typeof(Texts));
        Bind<Image>(typeof(Images));
        Bind<TMP_InputField>(typeof(Inputs));
        Bind<Slider>(typeof(Sliders));
        Bind<Button>(typeof(Buttons));
        Get<Button>(Buttons.Yes).onClick.AddListener(Confirm);
        Get<Button>(Buttons.No).onClick.AddListener(RequestClose);
        Get<TMP_InputField>(Inputs.Amount).onValueChanged.AddListener(HandleAmountTyped);
        Get<Slider>(Sliders.AmountSlider).onValueChanged.AddListener(HandleSliderMoved);
    }

    protected override void OnStart()
    {
    }

    protected override void OnUpdate()
    {
        if (!ReferenceEquals(_parent, null) && (_parent == null || !_parent.IsRaycastEnabled)) RequestClose();
    }

    protected override void OnOpened()
    {
        base.OnOpened();
        if (_tryApply != null) Get<TMP_InputField>(Inputs.Amount).ActivateInputField();
    }

    public override void OnInputKey()
    {
        if (Managers.Input.TryUseEsc())
        {
            RequestClose();
        }
    }

    public void SetStack(InventoryItem item, int maximum, Func<int, bool> tryDrop, Action closed)
    {
        _closed = closed;
        SetItem("내려놓기", item, maximum);
        SetAmount(maximum, maximum, tryDrop);
    }

    private void SetItem(string title, InventoryItem item, int count)
    {
        Get<TMP_Text>(Texts.TitleText).text = title;
        Get<Button>(Buttons.Yes).GetComponentInChildren<TMP_Text>().text = title;
        Get<TMP_Text>(Texts.CountText).text = count.ToString();

        Image icon = Get<Image>(Images.ItemIcon);
        icon.sprite = item.Icon;
        icon.enabled = item.Icon != null;
        Get<TMP_Text>(Texts.MessageText).text = icon.enabled ? "" : item.name;
    }

    private void SetAmount(int maximum, int initial, Func<int, bool> apply)
    {
        _maximum = maximum;
        _tryApply = apply;
        Get<TMP_Text>(Texts.MaxText).text = $"/ {maximum}";

        Slider slider = Get<Slider>(Sliders.AmountSlider);
        slider.minValue = 1;
        slider.maxValue = maximum;

        TMP_InputField input = Get<TMP_InputField>(Inputs.Amount);
        input.SetTextWithoutNotify(initial.ToString());
        HandleAmountTyped(input.text);
    }

    private void HandleSliderMoved(float value)
    {
        Get<TMP_InputField>(Inputs.Amount).text = Mathf.RoundToInt(value).ToString();
    }

    private bool TryGetAmount(string text, out int amount)
    {
        return int.TryParse(text, out amount) && amount >= 1 && amount <= _maximum;
    }

    private void HandleAmountTyped(string text)
    {
        bool isValid = TryGetAmount(text, out int amount);
        SetConfirm(isValid);
        if (isValid) Get<Slider>(Sliders.AmountSlider).SetValueWithoutNotify(amount);
    }

    private void SetConfirm(bool canConfirm)
    {
        var button = Get<Button>(Buttons.Yes);
        button.interactable = canConfirm;
        button.GetComponentInChildren<TMP_Text>().color = canConfirm ? _textColor : _blockedTextColor;
    }

    private void Confirm()
    {
        if (!IsRaycastEnabled || _tryApply == null || Managers.UI.CurrentPopup != this ||
            !TryGetAmount(Get<TMP_InputField>(Inputs.Amount).text, out int amount))
        {
            return;
        }

        if (_tryApply(amount))
        {
            RequestClose();
        }
        else if (_split)
        {
            ShowBlocked("수량 또는 빈 칸이 바뀌었습니다");
        }
        else
        {
            Get<TMP_Text>(Texts.MessageText).text = "주변에 내려놓을 공간이 없습니다";
        }
    }

    protected override void DestroyOverride()
    {
        _tryApply = null;
        _closed?.Invoke();
        _closed = null;
    }
}
