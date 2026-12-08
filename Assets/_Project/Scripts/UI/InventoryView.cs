using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 플레이어 인벤토리를 화면 아래의 슬롯 격자로 표시한다 </summary>
[RequireComponent(typeof(GridLayoutGroup))]
public sealed class InventoryView : MonoBehaviour
{
    private const float MaxCellSize = 44f;
    private const float FeedbackDuration = 0.32f;
    private readonly List<Image> _icons = new();
    private readonly List<TMP_Text> _labels = new();
    private PlayerInventory _inventory;
    private GridLayoutGroup _grid;
    private RectTransform _panel;
    private Transform _template;
    private Vector2 _iconOrigin;
    private Vector2 _labelOrigin;
    private float _feedbackTime;

    /// <summary> CDX : 인벤토리 데이터와 슬롯 원본을 찾는다 </summary>
    private void Awake()
    {
        InitializeComponents();
    }

    /// <summary> CDX : 표시를 시작하면서 현재 인벤토리를 반영한다 </summary>
    private void OnEnable()
    {
        SubscribeEvents();
        UpdateSlots();
    }

    /// <summary> CDX : 화면을 닫으면 인벤토리 구독을 해제한다 </summary>
    private void OnDisable()
    {
        UnsubscribeEvents();
        ResetFeedback();
    }

    /// <summary> CDX : 해상도가 바뀌면 격자를 다시 맞춘다 </summary>
    private void OnRectTransformDimensionsChange()
    {
        UpdateCellSize();
    }

    /// <summary> CDX : 슬롯 생성과 배치에 필요한 참조를 캐싱한다 </summary>
    private void InitializeComponents()
    {
        _inventory = GameObject.FindGameObjectWithTag(TagKey.Player)?.GetComponent<PlayerInventory>();
        _grid = GetComponent<GridLayoutGroup>();
        _panel = (RectTransform)transform;
        _template = transform.Find("SlotTemplate");
        if (_inventory == null || _template == null)
        {
            CPrint.Error("[InventoryView] 플레이어 인벤토리 또는 SlotTemplate을 찾을 수 없습니다.");
            enabled = false;
            return;
        }

        _iconOrigin = ((RectTransform)_template.Find("Icon")).anchoredPosition;
        _labelOrigin = _template.GetComponentInChildren<TMP_Text>(true).rectTransform.anchoredPosition;
    }

    /// <summary> CDX : 슬롯 변경을 구독한다 </summary>
    private void SubscribeEvents()
    {
        _inventory.OnInventoryChanged += HandleInventoryChanged;
        _inventory.OnCapacityExceeded += HandleCapacityExceeded;
    }

    /// <summary> CDX : 슬롯 변경 구독을 해제한다 </summary>
    private void UnsubscribeEvents()
    {
        if (_inventory != null)
        {
            _inventory.OnInventoryChanged -= HandleInventoryChanged;
            _inventory.OnCapacityExceeded -= HandleCapacityExceeded;
        }
    }

    /// <summary> CDX : 변경된 슬롯 표시를 갱신한다 </summary>
    private void HandleInventoryChanged()
    {
        UpdateSlots();
    }

    /// <summary> CDX : 부족한 슬롯을 생성하고 행 순서대로 아이템을 표시한다 </summary>
    private void UpdateSlots()
    {
        _grid.constraintCount = _inventory.Columns;
        UpdateCellSize();
        int count = _inventory.Columns * _inventory.Rows;
        while (_icons.Count < count)
        {
            Transform slot = Instantiate(_template, transform);
            slot.GetComponent<Image>().raycastTarget = true;
            _icons.Add(slot.Find("Icon").GetComponent<Image>());
            _labels.Add(slot.GetComponentInChildren<TMP_Text>(true));
            slot.gameObject.SetActive(true);
        }

        for (int i = 0; i < count; i++)
        {
            InventoryItem item = _inventory.GetItem(i % _inventory.Columns, i / _inventory.Columns);
            Image icon = _icons[i];
            icon.sprite = item != null ? item.Icon : null;
            icon.enabled = icon.sprite != null;
            int quantity = _inventory.GetQuantity(i % _inventory.Columns, i / _inventory.Columns);
            TMP_Text label = _labels[i];
            label.alignment = icon.enabled ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.Center;
            label.text = item == null ? string.Empty : icon.enabled ? quantity.ToString() : $"{item.name} ×{quantity}";
        }
    }

    /// <summary> CDX : 실제 표시 중인 슬롯을 인벤토리 좌표로 변환한다 </summary>
    public bool TryGetSlot(Transform hit, out Vector2Int cell)
    {
        cell = default;
        for (int i = 0; i < _icons.Count; i++)
        {
            if (hit.IsChildOf(_icons[i].transform.parent))
            {
                cell = new Vector2Int(i % _inventory.Columns, i / _inventory.Columns);
                return true;
            }
        }
        return false;
    }

    public PlayerInventory Inventory => _inventory;

    /// <summary> CDX : 저장 공간이 부족하면 잠시 적재물 표시를 흔들고 깜빡인다 </summary>
    private void HandleCapacityExceeded()
    {
        if (_feedbackTime <= 0f)
        {
            _feedbackTime = FeedbackDuration;
        }
    }

    /// <summary> CDX : 재생 중인 인벤토리 경고를 갱신한다 </summary>
    private void Update()
    {
        UpdateFeedback();
    }

    /// <summary> CDX : 경고 끝으로 갈수록 흔들림의 폭을 줄인다 </summary>
    private void UpdateFeedback()
    {
        if (_feedbackTime <= 0f)
        {
            return;
        }

        _feedbackTime = Mathf.Max(0f, _feedbackTime - Time.unscaledDeltaTime);
        float progress = 1f - _feedbackTime / FeedbackDuration;
        float wave = Mathf.Sin(progress * Mathf.PI * 6f);
        ApplyFeedback(wave * 4f * (1f - progress), 1f - Mathf.Abs(wave) * 0.75f);
    }

    /// <summary> CDX : 경고를 종료하고 슬롯 표시를 원래 상태로 돌린다 </summary>
    private void ResetFeedback()
    {
        _feedbackTime = 0f;
        ApplyFeedback(0f, 1f);
    }

    /// <summary> CDX : 아이콘과 수량 표시에 같은 이동량과 투명도를 적용한다 </summary>
    private void ApplyFeedback(float offset, float alpha)
    {
        Vector2 shift = Vector2.right * offset;
        for (int i = 0; i < _icons.Count; i++)
        {
            _icons[i].rectTransform.anchoredPosition = _iconOrigin + shift;
            _icons[i].canvasRenderer.SetAlpha(alpha);
            _labels[i].rectTransform.anchoredPosition = _labelOrigin + shift;
            _labels[i].canvasRenderer.SetAlpha(alpha);
        }
    }

    /// <summary> CDX : 열과 행이 패널 안에 들어가도록 슬롯 크기를 계산한다 </summary>
    private void UpdateCellSize()
    {
        if (_panel == null || _inventory == null || _grid == null)
        {
            return;
        }

        float step = Mathf.Min(_panel.rect.width / _inventory.Columns, _panel.rect.height / _inventory.Rows);
        float cell = Mathf.Min(MaxCellSize, step * 0.92f);
        _grid.cellSize = Vector2.one * cell;
        _grid.spacing = Vector2.one * (cell * 0.08f);
    }
}
