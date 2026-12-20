using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary> CDX : 팝업 안에서만 가방과 보관함을 함께 표시해 바닥 버리기 입력과 분리한다 </summary>
public sealed class StoragePopup : BasePopup
{
    private enum Buttons { PutBtn, TakeBtn }
    private enum Texts { StorageCountText, BagCountText, HintText }

    private const string ControlHint = "드래그 이동   ·   더블클릭 바로 옮기기   ·   Ctrl + 클릭 나누기";
    private const float HintDuration = 2f;
    private const float ShakeDuration = 0.32f;

    [SerializeField] private Transform _slotTemplate;
    [SerializeField] private Transform _storageGrid;
    [SerializeField] private Transform _bagGrid;

    [Header("안내 글")]
    [SerializeField] private Color _hintColor = Color.white;
    [SerializeField] private Color _successColor = Color.green;
    [SerializeField] private Color _blockedColor = Color.red;

    [Header("버튼 글자")]
    [SerializeField] private Color _putTextColor = Color.black;
    [SerializeField] private Color _takeTextColor = Color.white;
    [SerializeField] private Color _blockedTextColor = Color.gray;

    private readonly List<StorageSlotView> _slots = new();
    private PlayerInventory _bag;
    private StorageInventory _storage;
    private RectTransform _ghost;
    private TMP_Text _hint;
    private StorageSlotView _source;
    private InventoryItem _item;
    private int _quantity;
    private float _hintTime;
    private float _shakeTime;
    private bool _changed;
    private InventoryView _view;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));

        _hint = Get<TMP_Text>(Texts.HintText);
        ShowControlHint();

        Get<Button>(Buttons.PutBtn).onClick.AddListener(() => Pack(_bag));
        Get<Button>(Buttons.TakeBtn).onClick.AddListener(() => Pack(_storage));
    }

    public void BindStorage(PlayerInventory bag, StorageInventory storage)
    {
        _bag = bag;
        _storage = storage;
        _view = FindObjectOfType<InventoryView>();
        BuildGrid(_storageGrid, storage);
        BuildGrid(_bagGrid, bag);
        _view.gameObject.SetActive(false);
        _bag.OnInventoryChanged += Refresh;
        _storage.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void BuildGrid(Transform grid, ItemContainer owner)
    {
        for (int i = 0; i < owner.Columns * owner.Rows; i++)
        {
            var slot = Instantiate(_slotTemplate, grid, false).gameObject.AddComponent<StorageSlotView>();
            slot.name = $"Slot_{i}";
            slot.Initialize(this, owner, i);
            _slots.Add(slot);
        }
    }

    private void Refresh()
    {
        foreach (var slot in _slots) slot.Refresh();

        Get<TMP_Text>(Texts.StorageCountText).text = CountText(_storage);
        Get<TMP_Text>(Texts.BagCountText).text = CountText(_bag);
        SetButton(Buttons.PutBtn, CanPack(_bag, _storage), _putTextColor);
        SetButton(Buttons.TakeBtn, CanPack(_storage, _bag), _takeTextColor);
    }

    private void SetButton(Buttons type, bool canPack, Color textColor)
    {
        var button = Get<Button>(type);
        button.interactable = canPack;
        button.GetComponentInChildren<TMP_Text>().color = canPack ? textColor : _blockedTextColor;
    }

    private string CountText(ItemContainer owner)
    {
        int used = 0;
        foreach (var slot in _slots)
            if (slot.Owner == owner && owner.GetItem(slot.Cell.x, slot.Cell.y) != null) used++;
        return $"{used} / {owner.Columns * owner.Rows}칸";
    }

    private bool CanPack(ItemContainer owner, ItemContainer target)
    {
        foreach (var slot in _slots)
            if (slot.Owner == owner && target.CanStore(owner.GetItem(slot.Cell.x, slot.Cell.y))) return true;
        return false;
    }

    private bool CanMove => IsRaycastEnabled && Managers.UI.CurrentPopup == this;

    public void Split(ItemContainer owner, Vector2Int cell)
    {
        if (!CanMove || _ghost != null) return;
        InventoryDropPopup.OpenSplit(owner, cell, this, () =>
        {
            _changed = true;
            ShowResult("빈 칸에 나눠 담았습니다", false);
        });
    }

    public void Pack(ItemContainer owner, Vector2Int? only = null)
    {
        if (!CanMove || _ghost != null || owner.TotalQuantity == 0) return;
        var target = owner == _bag ? (ItemContainer)_storage : _bag;
        int requested = only.HasValue ? owner.GetQuantity(only.Value.x, only.Value.y) : owner.TotalQuantity;
        if (requested == 0) return;
        int moved = ItemTransferService.Pack(owner, target, only);
        _changed |= moved > 0;
        bool full = moved < requested;
        if (target == _bag) ShowResult(full ? "인벤토리가 가득 찼습니다" : "인벤토리로 꺼냈습니다", full);
        else ShowResult(full ? "보관함이 가득 찼습니다" : "보관함에 넣었습니다", full);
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
        _changed |= success;
        ShowResult(success ? "옮겼습니다" : "이 칸으로는 옮길 수 없습니다", !success);
    }

    private void ShowResult(string message, bool blocked)
    {
        _hint.text = message;
        _hint.color = blocked ? _blockedColor : _successColor;
        _hintTime = HintDuration;
        _shakeTime = blocked ? ShakeDuration : 0f;
    }

    private void ShowControlHint()
    {
        _hint.text = ControlHint;
        _hint.color = _hintColor;
    }

    protected override void OnUpdate()
    {
        if (_hintTime <= 0f) return;
        _hintTime -= Time.unscaledDeltaTime;
        _shakeTime = Mathf.Max(0f, _shakeTime - Time.unscaledDeltaTime);
        _hint.rectTransform.anchoredPosition = Vector2.right * (22f * _shakeTime * Mathf.Sin(_shakeTime * 60f));
        if (_hintTime <= 0f) ShowControlHint();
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
