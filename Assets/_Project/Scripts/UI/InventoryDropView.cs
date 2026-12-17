using UnityEngine;
using UnityEngine.EventSystems;

/// <summary> CDX : 슬롯 묶음을 드래그하고 확인한 물품을 플레이어 발밑에 놓는다 </summary>
[RequireComponent(typeof(InventoryView))]
public sealed class InventoryDropView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [SerializeField] private DroppedInventoryStack _dropPrefab;

    private InventoryView _view;
    private RectTransform _canvas;
    private RectTransform _ghost;
    private Vector2Int _cell;
    private InventoryItem _item;
    private int _quantity;
    private InputManager _blockedInput;
    private InventoryDropPopup _popup;
    private bool _committing;

    /// <summary> CDX : 표시 패널과 최상위 캔버스를 찾는다 </summary>
    private void Awake()
    {
        _view = GetComponent<InventoryView>();
        _canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
    }

    private void OnDisable()
    {
        CancelDrop();
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || data.dragging || _item != null
            || !InventoryDropPopup.SplitKeyHeld || !Managers.Input.CanReceivePlayer) return;
        var hit = data.pointerPressRaycast.gameObject;
        if (hit != null && _view.TryGetSlot(hit.transform, out var cell))
            InventoryDropPopup.OpenSplit(_view.Inventory, cell);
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

        data.eligibleForClick = false;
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
        _popup = Managers.UI.OpenPopup<InventoryDropPopup>();
        if (_popup == null)
        {
            CancelDrop();
            return;
        }

        _popup.SetStack(_item.name, _quantity, ConfirmDrop, HandlePopupDestroyed);
    }

    /// <summary> CDX : 판매나 채집으로 선택한 묶음이 바뀌면 이전 선택을 취소한다 </summary>
    private void HandleInventoryChanged()
    {
        if (!_committing && (_view.Inventory.GetItem(_cell.x, _cell.y) != _item ||
            _view.Inventory.GetQuantity(_cell.x, _cell.y) != _quantity))
        {
            CancelDrop();
        }
    }

    /// <summary> CDX : 발밑 바닥이 확인된 뒤 선택한 묶음 하나를 월드로 옮긴다 </summary>
    private bool ConfirmDrop(int quantity)
    {
        PlayerInventory inventory = _view.Inventory;
        InventoryItem item = _item;
        if (item == null || inventory.GetItem(_cell.x, _cell.y) != item ||
            inventory.GetQuantity(_cell.x, _cell.y) != _quantity)
        {
            return false;
        }

        Collider body = inventory.GetComponent<BoxCollider>();
        if (body == null || !_dropPrefab.TryFindPosition(body, out Vector3 position))
        {
            return false;
        }

        _committing = true;
        try
        {
            DroppedInventoryStack drop = Instantiate(_dropPrefab, position, Quaternion.identity);
            drop.Initialize(item, quantity, body);
            if (inventory.TryTakeStack(_cell.x, _cell.y, item, _quantity, quantity))
            {
                return true;
            }

            Destroy(drop.gameObject);
            return false;
        }
        finally
        {
            _committing = false;
        }
    }

    private void HandlePopupDestroyed()
    {
        _popup = null;
        ClearSelection();
    }

    private void CancelDrop()
    {
        if (_popup != null)
        {
            _popup.RequestClose();
        }

        ClearSelection();
    }

    /// <summary> CDX : 임시 표시와 입력 차단을 정리한다 </summary>
    private void ClearSelection()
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
        _blockedInput?.SetInputBlocked(this, false);
        _blockedInput = null;
    }
}
