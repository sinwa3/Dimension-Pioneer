using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 내리기와 분할에 사용할 수량을 확인한다 </summary>
public sealed class InventoryDropPopup : BasePopup
{
    private enum Texts { Question }
    private enum Inputs { Amount }
    private enum Buttons { Yes, No }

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
        popup.Get<Button>(Buttons.No).GetComponentInChildren<TMP_Text>().text = "취소";
        popup.Get<Button>(Buttons.Yes).GetComponentInChildren<TMP_Text>().text = "분할";
        if (count < 2 || !ItemTransferService.TryFindEmpty(owner, out _))
        {
            popup.ShowBlocked(count < 2 ? "2개 이상 있어야 나눌 수 있습니다." : "분할할 빈 슬롯이 없습니다.");
            return;
        }

        int maximum = Mathf.Min(count - 1, owner.Limit(item));
        popup.SetAmount($"{item.name} · 분할 수량 (1~{maximum})", maximum, Mathf.Min(count / 2, maximum), amount =>
        {
            if (!ItemTransferService.TrySplit(owner, cell, item, count, amount)) return false;
            onSplit?.Invoke();
            return true;
        });
    }

    private void ShowBlocked(string message)
    {
        _tryApply = null;
        Get<TMP_Text>(Texts.Question).text = message;
        Get<TMP_InputField>(Inputs.Amount).gameObject.SetActive(false);
        Get<Button>(Buttons.Yes).interactable = false;
        Get<Button>(Buttons.No).GetComponentInChildren<TMP_Text>().text = "닫기";
    }

    protected override void OnAwake()
    {
        Bind<TMP_Text>(typeof(Texts));
        Bind<TMP_InputField>(typeof(Inputs));
        Bind<Button>(typeof(Buttons));
        Get<Button>(Buttons.Yes).onClick.AddListener(Confirm);
        Get<Button>(Buttons.No).onClick.AddListener(RequestClose);
        Get<TMP_InputField>(Inputs.Amount).onValueChanged.AddListener(UpdateConfirmButton);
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

    public void SetStack(string itemName, int maximum, Func<int, bool> tryDrop, Action closed)
    {
        _closed = closed;
        SetAmount($"{itemName} · 내릴 수량 (1~{maximum})", maximum, maximum, tryDrop);
    }

    private void SetAmount(string question, int maximum, int initial, Func<int, bool> apply)
    {
        _maximum = maximum;
        _tryApply = apply;
        Get<TMP_Text>(Texts.Question).text = question;
        TMP_InputField input = Get<TMP_InputField>(Inputs.Amount);

        input.SetTextWithoutNotify(initial.ToString());
        UpdateConfirmButton(input.text);
    }

    private bool TryGetAmount(string text, out int amount)
    {
        return int.TryParse(text, out amount) && amount >= 1 && amount <= _maximum;
    }

    private void UpdateConfirmButton(string text)
    {
        Get<Button>(Buttons.Yes).interactable = TryGetAmount(text, out _);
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
            ShowBlocked("수량 또는 빈 슬롯이 변경되었습니다.");
        }
        else
        {
            Get<TMP_Text>(Texts.Question).text = "주변에 내려놓을 공간이 없습니다.";
        }
    }

    protected override void DestroyOverride()
    {
        _tryApply = null;
        _closed?.Invoke();
        _closed = null;
    }
}
