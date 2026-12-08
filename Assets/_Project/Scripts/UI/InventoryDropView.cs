using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary> CDX : 슬롯 묶음을 드래그하고 확인한 물품을 플레이어 발밑에 놓는다 </summary>
[RequireComponent(typeof(InventoryView))]
public sealed class InventoryDropView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private GameObject _dialog;
    [SerializeField] private TMP_Text _question;
    [SerializeField] private TMP_InputField _amountInput;
    [SerializeField] private Button _yes;
    [SerializeField] private Button _no;
    [SerializeField] private DroppedInventoryStack _dropPrefab;

    private InventoryView _view;
    private RectTransform _canvas;
    private RectTransform _ghost;
    private Vector2Int _cell;
    private InventoryItem _item;
    private int _quantity;
    private InputManager _blockedInput;

    /// <summary> CDX : 표시 패널과 최상위 캔버스를 찾는다 </summary>
    private void Awake()
    {
        _view = GetComponent<InventoryView>();
        _canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
    }

    /// <summary> CDX : 확인과 취소 버튼을 연결한다 </summary>
    private void OnEnable()
    {
        _yes.onClick.AddListener(ConfirmDrop);
        _no.onClick.AddListener(CancelDrop);
        _amountInput.onValueChanged.AddListener(HandleAmountChanged);
    }

    /// <summary> CDX : 화면이 닫히면 진행 중인 드래그와 확인을 취소한다 </summary>
    private void OnDisable()
    {
        _yes.onClick.RemoveListener(ConfirmDrop);
        _no.onClick.RemoveListener(CancelDrop);
        _amountInput.onValueChanged.RemoveListener(HandleAmountChanged);
        CancelDrop();
    }

    /// <summary> CDX : 왼쪽 버튼으로 집은 슬롯의 현재 물품과 수량을 기록한다 </summary>
    public void OnBeginDrag(PointerEventData data)
    {
        GameObject hit = data.pointerPressRaycast.gameObject;
        InputManager input = Managers.Input;
        if (data.button != PointerEventData.InputButton.Left || _item != null || hit == null
            || input == null || !input.CanReceivePlayer || !_view.TryGetSlot(hit.transform, out _cell))
        {
            return;
        }

        _item = _view.Inventory.GetItem(_cell.x, _cell.y);
        if (_item == null)
        {
            return;
        }

        _quantity = _view.Inventory.GetQuantity(_cell.x, _cell.y);
        _view.Inventory.OnInventoryChanged += HandleInventoryChanged;
        _blockedInput = input;
        input.SetInputBlocked(this, true);
        Transform slot = hit.transform;
        while (slot.parent != transform)
        {
            slot = slot.parent;
        }
        _ghost = Instantiate((RectTransform)slot, _canvas, false);
        _ghost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        OnDrag(data);
    }

    /// <summary> CDX : 슬롯의 복사본을 커서 위치에 표시한다 </summary>
    public void OnDrag(PointerEventData data)
    {
        if (_ghost != null && data.button == PointerEventData.InputButton.Left &&
            RectTransformUtility.ScreenPointToWorldPointInRectangle(_canvas, data.position,
                data.pressEventCamera, out Vector3 point))
        {
            _ghost.position = point;
        }
    }

    /// <summary> CDX : 인벤토리 밖에서 놓으면 선택한 묶음의 이름과 수량으로 확인한다 </summary>
    public void OnEndDrag(PointerEventData data)
    {
        if (_ghost == null || data.button != PointerEventData.InputButton.Left)
        {
            return;
        }
        if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,
                data.position, data.pressEventCamera))
        {
            CancelDrop();
            return;
        }

        Destroy(_ghost.gameObject);
        _ghost = null;
        _question.text = $"{_item.name} · 내릴 수량 (1~{_quantity})";
        _amountInput.SetTextWithoutNotify(_quantity.ToString());
        _yes.interactable = true;
        _dialog.SetActive(true);
        _amountInput.ActivateInputField();
    }

    /// <summary> CDX : 입력한 수량이 현재 선택한 묶음 범위에 있을 때만 확인을 허용한다 </summary>
    private bool TryGetAmount(out int amount)
    {
        return int.TryParse(_amountInput.text, out amount) && amount >= 1 && amount <= _quantity;
    }

    /// <summary> CDX : 수량 편집 중 확인 버튼을 갱신한다 </summary>
    private void HandleAmountChanged(string text)
    {
        _yes.interactable = TryGetAmount(out _);
    }

    /// <summary> CDX : 판매나 채집으로 선택한 묶음이 바뀌면 이전 선택을 취소한다 </summary>
    private void HandleInventoryChanged()
    {
        if (_view.Inventory.GetItem(_cell.x, _cell.y) != _item ||
            _view.Inventory.GetQuantity(_cell.x, _cell.y) != _quantity)
        {
            CancelDrop();
        }
    }

    /// <summary> CDX : 발밑 바닥이 확인된 뒤 선택한 묶음 하나를 월드로 옮긴다 </summary>
    private void ConfirmDrop()
    {
        if (_item == null || !_dialog.activeSelf || !TryGetAmount(out int quantity))
        {
            return;
        }

        PlayerInventory inventory = _view.Inventory;
        InventoryItem item = _item;
        Collider body = inventory.GetComponent<BoxCollider>();
        if (body == null || !_dropPrefab.TryFindPosition(body, out Vector3 position))
        {
            _question.text = "주변에 내려놓을 공간이 없습니다.";
            return;
        }

        int expectedQuantity = _quantity;
        CancelDrop();
        DroppedInventoryStack drop = Instantiate(_dropPrefab, position, Quaternion.identity);
        drop.Initialize(item, quantity, body);
        if (!inventory.TryTakeStack(_cell.x, _cell.y, item, expectedQuantity, quantity))
        {
            Destroy(drop.gameObject);
        }
    }

    /// <summary> CDX : 임시 표시와 입력 차단을 정리한다 </summary>
    private void CancelDrop()
    {
        if (_item != null)
        {
            _view.Inventory.OnInventoryChanged -= HandleInventoryChanged;
        }
        _item = null;
        if (_ghost != null)
        {
            Destroy(_ghost.gameObject);
            _ghost = null;
        }
        if (_dialog != null)
        {
            _dialog.SetActive(false);
        }
        _blockedInput?.SetInputBlocked(this, false);
        _blockedInput = null;
    }
}
