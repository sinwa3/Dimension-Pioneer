using System;
using TMPro;
using UnityEngine.UI;

/// <summary> CDX : 버릴 수량을 확인하고 입력된 수량만 인벤토리에 전달한다 </summary>
public sealed class InventoryDropPopup : BasePopup
{
    private enum Texts { Question }
    private enum Inputs { Amount }
    private enum Buttons { Yes, No }

    private int _maximum;
    private Func<int, bool> _tryDrop;
    private Action _closed;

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
    }

    protected override void OnOpened()
    {
        base.OnOpened();
        Get<TMP_InputField>(Inputs.Amount).ActivateInputField();
    }

    public override void OnInputKey()
    {
        if (Managers.Input.KeyDown_Esc)
        {
            RequestClose();
        }
    }

    public void SetStack(string itemName, int maximum, Func<int, bool> tryDrop, Action closed)
    {
        _maximum = maximum;
        _tryDrop = tryDrop;
        _closed = closed;

        Get<TMP_Text>(Texts.Question).text = $"{itemName} · 내릴 수량 (1~{maximum})";
        TMP_InputField input = Get<TMP_InputField>(Inputs.Amount);

        input.SetTextWithoutNotify(maximum.ToString());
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
        if (!IsRaycastEnabled || _tryDrop == null || !TryGetAmount(Get<TMP_InputField>(Inputs.Amount).text, out int amount))
        {
            return;
        }

        if (_tryDrop(amount))
        {
            RequestClose();
        }
        else
        {
            Get<TMP_Text>(Texts.Question).text = "주변에 내려놓을 공간이 없습니다.";
        }
    }

    protected override void DestroyOverride()
    {
        _tryDrop = null;
        _closed?.Invoke();
        _closed = null;
    }
}
