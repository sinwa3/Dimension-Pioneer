using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary> CDX : 보관함 팝업 전용 슬롯. 원본 데이터는 드롭에 성공해야 바뀐다 </summary>
public sealed class StorageSlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public ItemContainer Owner { get; private set; }
    public Vector2Int Cell { get; private set; }
    private StoragePopup _popup;
    private Image _icon;
    private TMP_Text _label;

    public void Initialize(StoragePopup popup, ItemContainer owner, int index)
    {
        _popup = popup;
        Owner = owner;
        Cell = new Vector2Int(index % owner.Columns, index / owner.Columns);
        _icon = transform.Find("Icon").GetComponent<Image>();
        _label = GetComponentInChildren<TMP_Text>(true);
        GetComponent<Image>().raycastTarget = true;
        gameObject.SetActive(true);
    }

    public void Refresh()
    {
        var item = Owner.GetItem(Cell.x, Cell.y);
        _icon.sprite = item != null ? item.Icon : null;
        _icon.enabled = _icon.sprite != null;
        _label.text = item == null ? "" : (_icon.enabled ? "" : item.name + " ") + Owner.GetQuantity(Cell.x, Cell.y);
        _label.alignment = _icon.enabled ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.Center;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || e.dragging) return;
        if (InventoryDropPopup.SplitKeyHeld) _popup.Split(Owner, Cell);
        else if (e.clickCount == 2) _popup.Pack(Owner, Cell);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        e.eligibleForClick = false;
        _popup.BeginDrag(this, e);
    }

    public void OnDrag(PointerEventData e) => _popup.MoveGhost(e);

    public void OnEndDrag(PointerEventData e)
    {
        var hit = e.pointerCurrentRaycast.gameObject;
        _popup.EndDrag(hit != null ? hit.GetComponentInParent<StorageSlotView>() : null);
    }
}
