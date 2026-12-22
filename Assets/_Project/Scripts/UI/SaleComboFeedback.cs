using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 크레딧 오버레이에 한 개만 생성하여 현재 판매와 최종 정산을 표시한다 </summary>
public sealed class SaleComboFeedback : MonoBehaviour
{
    private CanvasGroup _group;
    private TMP_FontAsset _font;
    private TMP_Text _count, _title, _rate, _detail;
    private Image _accent, _bar, _track;
    private float _pulseUntil, _hideAt;
    private static SaleComboFeedback _visible;

    // 채집 표지와 같은 뷰포트 좌표로 패널 아래 여백을 예약한다.
    public static Rect ReservedArea { get; private set; }

    private void OnDisable()
    {
        if (_visible != this) return;
        _visible = null;
        ReservedArea = default;
    }

    public static SaleComboFeedback Create(Transform layer, TMP_FontAsset font)
    {
        var root = new GameObject("Sale Combo", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var view = root.AddComponent<SaleComboFeedback>();
        var rect = (RectTransform)root.transform;
        rect.SetParent(layer, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1);
        rect.sizeDelta = new Vector2(440, 136);
        view._font = font;
        view._group = root.GetComponent<CanvasGroup>();
        view._group.blocksRaycasts = false;
        var bg = root.GetComponent<Image>();
        bg.raycastTarget = false;
        bg.color = new Color(0.045f, 0.062f, 0.105f, 1f);
        view._accent = view.Part<Image>("Accent", 0, 0, 6, 136);
        view._count = view.Label("Count", 22, 12, 134, 65, 56);
        view._count.alignment = TextAlignmentOptions.Center;
        view._title = view.Label("Tier", 165, 11, 254, 35, 28);
        view._rate = view.Label("Rate", 165, 47, 254, 28, 22);
        view._track = view.Part<Image>("Track", 24, 83, 392, 7);
        view._track.color = new Color(0.2f, 0.24f, 0.31f);
        view._bar = view.Part<Image>("Progress", 24, 83, 392, 7);
        view._detail = view.Label("Detail", 16, 96, 408, 30, 21);
        view._detail.alignment = TextAlignmentOptions.Center;
        return view;
    }

    private T Part<T>(string id, float x, float y, float w, float h) where T : Graphic
    {
        T part = new GameObject(id, typeof(RectTransform)).AddComponent<T>();
        part.raycastTarget = false;
        var rect = part.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return part;
    }

    private TMP_Text Label(string id, float x, float y, float w, float h, int size)
    {
        var label = Part<TextMeshProUGUI>(id, x, y, w, h);
        label.font = _font;
        label.alignment = TextAlignmentOptions.Left;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.enableWordWrapping = false;
        label.fontSizeMin = 10;
        label.fontSizeMax = size;
        return label;
    }

    public void Show(SaleCombo sale, bool promoted, bool finished)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        var tier = sale.Tier;
        var next = sale.Next;
        _group.alpha = 1;
        _hideAt = finished ? Time.unscaledTime + 1.5f : float.PositiveInfinity;
        if (promoted) _pulseUntil = Time.unscaledTime + 0.3f;
        _accent.color = _bar.color = _title.color = tier.Tint;
        _count.text = sale.Count.ToString("N0");
        _title.text = tier.Title;
        _rate.text = tier.Percent > 0 ? $"COMBO   +{tier.Percent}%" : "연속 판매";
        float progress = next == null ? 1 : Mathf.InverseLerp(tier.Minimum, next.Minimum, sale.Count);
        _bar.rectTransform.sizeDelta = new Vector2(392 * progress, 7);
        _detail.text = next == null ? "최고 등급 달성" : $"다음 등급까지 {next.Minimum - sale.Count}개   (+{next.Percent}%)";
        if (finished)
        {
            _bar.rectTransform.sizeDelta = new Vector2(392, 7);
            _detail.text = $"판매 {sale.BaseAmount:N0}   +   보너스 {sale.Bonus:N0}    =    총 {sale.Total:N0}";
        }
        Update();
    }

    private void Update()
    {
        float remaining = _hideAt - Time.unscaledTime;
        if (remaining <= 0)
        {
            gameObject.SetActive(false);
            return;
        }
        _group.alpha = Mathf.Clamp01(remaining / 0.28f);
        float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01((_pulseUntil - Time.unscaledTime) / 0.3f));
        float unit = Mathf.Min(Screen.height / 1080f, Screen.width / 950f);
        transform.localScale = Vector3.one * (unit * (1 + 0.07f * pulse));
        ((RectTransform)transform).anchoredPosition = Vector2.down * (28 * unit);
        _visible = this;
        float width = 490 * unit / Mathf.Max(1, Screen.width);
        float height = 184 * unit / Mathf.Max(1, Screen.height);
        ReservedArea = new Rect((1 - width) / 2, 1 - height, width, height);
    }
}
