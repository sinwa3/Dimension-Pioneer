using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary> CDX : 팝업 안에서만 가방과 보관함을 함께 표시해 바닥 버리기 입력과 분리한다 </summary>
public sealed class StoragePopup : BasePopup
{
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Sprite _rowSprite;
    private readonly List<StorageSlotView> _slots = new();
    private PlayerInventory _bag;
    private StorageInventory _storage;
    private RectTransform _panel;
    private RectTransform _ghost;
    private TMP_Text _capacity;
    private TMP_Text _status;
    private StorageSlotView _source;
    private InventoryItem _item;
    private int _quantity;
    private float _warning;
    private bool _changed;
    private InventoryView _view;

    protected override void OnAwake()
    {
        _panel = (RectTransform)transform.Find("Bg");
        _panel.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.26f);
        Text("Title", "보관함", 0.06f, 0.89f, 0.43f, 0.98f, 30);
        _capacity = Text("Capacity", "", 0.43f, 0.89f, 0.85f, 0.98f, 19);
        _capacity.alignment = TextAlignmentOptions.Right;
        _capacity.color = new Color(0.81f, 0.74f, 1);
        var close = PlayerHUD.CreateButton(_panel, _font, _rowSprite, "X", new(0.89f, 0.9f), new(0.97f, 0.98f));
        close.name = "CloseBtn";
        Text("BagLabel", "인벤토리", 0.06f, 0.32f, 0.29f, 0.39f, 20);
        PlayerHUD.CreateButton(_panel, _font, _rowSprite, "모두 넣기", new(0.45f, 0.31f), new(0.68f, 0.40f))
            .onClick.AddListener(() => Pack(_bag));
        PlayerHUD.CreateButton(_panel, _font, _rowSprite, "모두 꺼내기", new(0.70f, 0.31f), new(0.94f, 0.40f))
            .onClick.AddListener(() => Pack(_storage));
        _status = Text("Hint", "드래그 이동   /   더블클릭 자동 이동   /   Ctrl + 좌클릭 분할", 0.04f, 0.01f, 0.96f, 0.09f, 17);
        _status.alignment = TextAlignmentOptions.Center;
    }

    private TMP_Text Text(string title, string value, float x, float y, float right, float top, int size)
    {
        var text = new GameObject(title, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.gameObject.layer = gameObject.layer;
        var rect = text.rectTransform;
        rect.SetParent(_panel, false);
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        text.font = _font;
        text.text = value;
        text.alignment = TextAlignmentOptions.Left;
        text.enableAutoSizing = true;
        text.fontSizeMin = 9;
        text.fontSizeMax = size;
        text.raycastTarget = false;
        return text;
    }

    public void BindStorage(PlayerInventory bag, StorageInventory storage)
    {
        _bag = bag;
        _storage = storage;
        _view = FindObjectOfType<InventoryView>();
        Transform template = _view.transform.Find("SlotTemplate");
        BuildGrid(template, storage, 0.43f, 0.87f);
        BuildGrid(template, bag, 0.10f, 0.29f);
        _view.gameObject.SetActive(false);
        _bag.OnInventoryChanged += Refresh;
        _storage.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void BuildGrid(Transform template, ItemContainer owner, float bottom, float top)
    {
        var grid = new GameObject(owner == _bag ? "Bag" : "Storage", typeof(GridLayoutGroup)).GetComponent<GridLayoutGroup>();
        grid.gameObject.layer = gameObject.layer;
        var rect = (RectTransform)grid.transform;
        rect.SetParent(_panel, false);
        rect.anchorMin = new Vector2(0.05f, bottom);
        rect.anchorMax = new Vector2(0.95f, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = owner.Columns;
        float cell = Mathf.Min(rect.rect.width / owner.Columns, rect.rect.height / owner.Rows);
        grid.cellSize = Vector2.one * cell * 0.93f;
        grid.spacing = Vector2.one * cell * 0.07f;
        for (int i = 0; i < owner.Columns * owner.Rows; i++)
        {
            var slot = Instantiate(template, rect, false).gameObject.AddComponent<StorageSlotView>();
            slot.name = $"Slot_{i}";
            slot.Initialize(this, owner, i);
            _slots.Add(slot);
        }
    }

    private void Refresh()
    {
        int used = 0;
        foreach (var slot in _slots)
        {
            slot.Refresh();
            if (slot.Owner == _storage && _storage.GetQuantity(slot.Cell.x, slot.Cell.y) > 0) used++;
        }
        _capacity.text = $"사용 슬롯   {used} / {_storage.Columns * _storage.Rows}";
    }

    private bool CanMove => IsRaycastEnabled && Managers.UI.CurrentPopup == this;

    public void Split(ItemContainer owner, Vector2Int cell)
    {
        if (!CanMove || _ghost != null) return;
        InventoryDropPopup.OpenSplit(owner, cell, this, () =>
        {
            _changed = true;
            _status.text = "빈 슬롯에 나눠 담았습니다";
            _status.color = new Color(0.54f, 1, 0.85f);
        });
    }

    public void Pack(ItemContainer owner, Vector2Int? only = null)
    {
        if (!CanMove || _ghost != null || owner.TotalQuantity == 0) return;
        var target = owner == _bag ? (ItemContainer)_storage : _bag;
        int requested = only.HasValue ? owner.GetQuantity(only.Value.x, only.Value.y) : owner.TotalQuantity;
        if (requested == 0) return;
        int moved = ItemTransferService.Pack(owner, target, only);
        Feedback(target, moved, moved < requested);
    }

    public void BeginDrag(StorageSlotView source, PointerEventData e)
    {
        if (!CanMove || _ghost != null) return;
        _item = source.Owner.GetItem(source.Cell.x, source.Cell.y);
        if (_item == null) return;
        _source = source;
        _quantity = source.Owner.GetQuantity(source.Cell.x, source.Cell.y);
        _ghost = Instantiate((RectTransform)source.transform, transform, false);
        _ghost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        MoveGhost(e);
    }

    public void MoveGhost(PointerEventData e)
    {
        if (_ghost != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(
            (RectTransform)transform, e.position, e.pressEventCamera, out var position))
            _ghost.position = position;
    }

    public void EndDrag(StorageSlotView target)
    {
        if (_ghost == null) return;
        Destroy(_ghost.gameObject);
        _ghost = null;
        if (!CanMove || target == null || target == _source || !_slots.Contains(target)) return;
        var owner = _source.Owner;
        var cell = _source.Cell;
        if (_item != owner.GetItem(cell.x, cell.y) || _quantity != owner.GetQuantity(cell.x, cell.y)) return;
        bool success = ItemTransferService.Transfer(owner, cell, target.Owner, target.Cell);
        Feedback(target.Owner, success ? 1 : 0, !success);
    }

    private void Feedback(ItemContainer target, int moved, bool blocked)
    {
        _changed |= moved > 0;
        _status.text = blocked ? "더 이상 담을 수 없습니다" : target == _bag ? "인벤토리로 이동했습니다" : "보관함에 넣었습니다";
        _status.color = blocked ? new Color(1, 0.45f, 0.39f) : new Color(0.54f, 1, 0.85f);
        _warning = blocked ? 0.32f : 0;
    }

    protected override void OnUpdate()
    {
        if (_warning <= 0) return;
        _warning = Mathf.Max(0, _warning - Time.unscaledDeltaTime);
        _status.rectTransform.anchoredPosition = Vector2.right * (15 * _warning * Mathf.Sin(_warning * 60));
    }

    protected override void OnStart() { }

    public override void OnInputKey()
    {
        if (Managers.Input.TryUseEsc()) Close();
    }

    protected override void DestroyOverride()
    {
        if (_bag != null) _bag.OnInventoryChanged -= Refresh;
        if (_storage != null) _storage.OnInventoryChanged -= Refresh;
        if (Managers.IsQuit) return;
        if (_view != null) _view.gameObject.SetActive(true);
        if (_changed && !Managers.Scene.IsChanging) Managers.Data.Save();
    }
}
