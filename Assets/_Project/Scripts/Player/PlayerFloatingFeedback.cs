using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 플레이어 어깨 옆에 수량 변화를 표시하고 표시 객체를 재사용한다 </summary>
[DisallowMultipleComponent]
public sealed class PlayerFloatingFeedback : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Sprite _creditIcon;
    [SerializeField] private Sprite _fallbackIcon;
    [SerializeField, Min(0f)] private float _shoulderHeight = 1.5f;
    [SerializeField, Min(0f)] private float _sideOffset = 65f;
    [SerializeField, Min(0.1f)] private float _duration = 0.8f;
    [SerializeField, Min(0f)] private float _riseSpeed = 100f;
    [SerializeField, Min(24f)] private float _spacing = 32f;

    private sealed class Entry
    {
        public RectTransform Rect;
        public CanvasGroup Group;
        public Image Icon;
        public TextMeshProUGUI Text;
        public float Age;
        public float Height;
        public bool Right;
    }

    private readonly List<Entry> _active = new();
    private readonly Stack<Entry> _pool = new();
    private Canvas _canvas;
    private RectTransform _canvasRect;

    /// <summary> CDX : 아이템의 실제 증감 수량과 현재 아이콘을 표시한다 </summary>
    public void ShowItem(InventoryItem item, long quantity)
    {
        Show(item != null ? item.Icon : null, quantity, quantity > 0 ? new Color(0.5f, 1f, 0.65f) : new Color(1f, 0.65f, 0.5f));
    }

    /// <summary> CDX : 판매 정산으로 지급된 크레딧을 표시한다 </summary>
    public void ShowCredit(double amount)
    {
        Show(_creditIcon, amount, new Color(1f, 0.85f, 0.2f));
    }

    /// <summary> CDX : 새로운 자원도 아이콘과 증감량만 전달하여 같은 연출을 사용한다 </summary>
    public void Show(Sprite icon, double amount, Color color)
    {
        if (!isActiveAndEnabled || amount == 0 || double.IsNaN(amount) || double.IsInfinity(amount))
        {
            return;
        }

        EnsureCanvas();
        bool right = amount > 0;
        float height = 0f;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Entry previous = _active[i];
            if (previous.Right == right)
            {
                previous.Height = Mathf.Max(previous.Height, height + _spacing);
                height = previous.Height;
            }
        }

        Entry entry = _pool.Count > 0 ? _pool.Pop() : CreateEntry();
        entry.Age = 0f;
        entry.Height = 0f;
        entry.Right = right;
        entry.Icon.sprite = icon != null ? icon : _fallbackIcon;
        entry.Icon.color = entry.Icon.sprite != null ? Color.white : color;
        entry.Text.text = amount.ToString("+#,0.##;-#,0.##");
        entry.Text.color = color;
        entry.Group.alpha = 0f;
        entry.Rect.gameObject.SetActive(true);
        _active.Add(entry);
    }

    /// <summary> CDX : 카메라 이동 이후 화면 위치를 계산하고 상승 및 페이드 효과를 적용한다 </summary>
    private void LateUpdate()
    {
        if (_active.Count == 0)
        {
            return;
        }

        Camera view = _camera != null ? _camera : Camera.main;

        Vector3 screen = view != null
            ? view.WorldToScreenPoint(transform.position + Vector3.up * _shoulderHeight)
            : new Vector3(0f, 0f, -1f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 anchor);

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Entry entry = _active[i];
            entry.Age += Time.deltaTime;
            if (entry.Age >= Mathf.Max(0.1f, _duration))
            {
                entry.Rect.gameObject.SetActive(false);
                _pool.Push(entry);
                _active.RemoveAt(i);
                continue;
            }

            entry.Height += _riseSpeed * Time.deltaTime;
            entry.Rect.anchoredPosition = anchor + new Vector2(entry.Right ? _sideOffset : -_sideOffset, entry.Height);
            entry.Group.alpha = screen.z <= 0f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, entry.Age / _duration);
        }
    }

    /// <summary> CDX : 해상도에 맞춰 크기를 유지하며 입력을 가로채지 않는 전용 캔버스를 만든다 </summary>
    private void EnsureCanvas()
    {
        if (_canvas != null)
        {
            return;
        }

        GameObject root = new("Player Floating Feedback", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        _canvas = root.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 20;
        _canvasRect = root.GetComponent<RectTransform>();
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    /// <summary> CDX : 아이콘과 숫자 한 쌍을 생성하며 이후에는 풀에서 재사용한다 </summary>
    private Entry CreateEntry()
    {
        // 캔버스 생성
        GameObject root = new("Amount", typeof(RectTransform), typeof(CanvasGroup));

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(_canvasRect, false);
        rect.sizeDelta = new Vector2(150f, 30f);

        // 아이콘 넣을 이미지 UI 생성
        GameObject iconObject = new("Icon", typeof(RectTransform), typeof(Image));

        Image icon = iconObject.GetComponent<Image>();
        icon.rectTransform.SetParent(rect, false);
        icon.rectTransform.anchoredPosition = new Vector2(-42f, 0f);
        icon.rectTransform.sizeDelta = new Vector2(24f, 24f);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        // 아이콘 옆에 증감 알려줄 TextUI 생성
        GameObject textObject = new("Quantity", typeof(RectTransform), typeof(TextMeshProUGUI));
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.anchoredPosition = new Vector2(23f, 0f);
        text.rectTransform.sizeDelta = new Vector2(100f, 30f);
        text.font = _font != null ? _font : TMP_Settings.defaultFontAsset;
        text.fontSize = 24f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 12f;
        text.fontSizeMax = 24f;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;

        // 만들어진 UI 그룹화 및 상호작용이나 Ray에 걸리지 않게 해제
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        return new Entry { Rect = rect, Group = group, Icon = icon, Text = text };
    }

    /// <summary> CDX : 비활성화 시 남은 표시를 회수한다 </summary>
    private void OnDisable()
    {
        foreach (Entry entry in _active)
        {
            if (entry.Rect != null)
            {
                entry.Rect.gameObject.SetActive(false);
                _pool.Push(entry);
            }
        }

        _active.Clear();
    }

    /// <summary> CDX : 플레이어와 함께 전용 캔버스를 제거한다 </summary>
    private void OnDestroy()
    {
        if (_canvas != null)
        {
            Destroy(_canvas.gameObject);
        }
    }
}
