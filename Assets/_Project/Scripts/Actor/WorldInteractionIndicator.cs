using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 카메라를 향하는 시설 이름표를 구성하고 화면에서 크기를 유지한다 </summary>
public sealed class WorldInteractionIndicator : MonoBehaviour
{
    private const float ReferenceHeight = 900f;
    private Image _plate;
    private Image _icon;
    private Image _arrow;
    private TextMeshProUGUI _label;
    private Sprite _normal;
    private Sprite _check;
    private Sprite _coin;
    private Color _accent;
    private Image _fill;
    private Image _track;
    private TextMeshProUGUI _quantity;

    public void Initialize(Sprite icon, Color accent, bool worldSpace = true)
    {
        _accent = accent;
        if (worldSpace)
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;
        }
        ((RectTransform)transform).sizeDelta = new Vector2(200, 50);
        _plate = AddImage("Badge", 0, 0, 104, 42);
        _plate.sprite = MakeSprite((x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return d > 0.98f ? Color.clear : d > 0.87f ? accent : new Color(0.09f, 0.075f, 0.12f, 0.96f);
        }, true);
        _plate.type = Image.Type.Sliced;
        _icon = AddImage("CreditIcon", -29, 0, 30, 30);
        if (icon == null) _coin = MakeSprite(CoinPixel);
        _normal = icon != null ? icon : _coin;
        _check = MakeSprite((x, y) => Mathf.Abs(y - Mathf.Abs(x + 0.23f) + 0.43f) < 0.18f
            && Mathf.Abs(x) < 0.82f ? Color.white : Color.clear);
        _arrow = AddImage("Arrow", 0, -31, 18, 10);
        _arrow.sprite = MakeSprite((x, y) => Mathf.Abs(x) < (y + 1) * 0.5f ? accent : Color.clear);
        _label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        _label.transform.SetParent(transform, false);
        _label.rectTransform.anchoredPosition = new Vector2(18, 0);
        _label.alignment = TextAlignmentOptions.Center;
        _label.fontSize = 20;
        _label.fontStyle = FontStyles.Bold;
        _label.raycastTarget = false;
    }

    private Image AddImage(string title, float x, float y, float width, float height)
    {
        var image = new GameObject(title, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(transform, false);
        image.rectTransform.sizeDelta = new Vector2(width, height);
        image.rectTransform.anchoredPosition = new Vector2(x, y);
        image.raycastTarget = false;
        return image;
    }

    /// <summary> CDX : 잔량이 있는 시설에만 두 번째 줄과 게이지를 추가한다 </summary>
    public void AddGauge()
    {
        _icon.name = "ResourceIcon";
        _label.rectTransform.anchoredPosition = new Vector2(17, 16);
        _label.fontSize = 19;
        _arrow.rectTransform.anchoredPosition = new Vector2(0, -50);
        _quantity = Instantiate(_label, transform);
        _quantity.name = "StockText";
        _quantity.rectTransform.anchoredPosition = new Vector2(0, -8);
        _quantity.fontSize = 17;
        _track = AddImage("GaugeTrack", 0, -25, 144, 7);
        _track.color = new Color(0.22f, 0.24f, 0.31f);
        _fill = AddImage("GaugeFill", 0, -25, 144, 7);
        _fill.sprite = MakeSprite((x, y) => Color.white);
        _fill.type = Image.Type.Filled;
        _fill.fillMethod = Image.FillMethod.Horizontal;
        _fill.fillOrigin = (int)Image.OriginHorizontal.Left;
    }

    // 화면 표지의 상세 단계가 바뀌어도 원래 잔량과 게이지는 그대로 사용한다.
    internal Vector2 SetDetail(bool compact, bool iconOnly)
    {
        _label.enabled = !compact;
        _quantity.enabled = !iconOnly;
        _arrow.enabled = false;
        float width = compact ? (iconOnly ? 72 : 144) : Mathf.Max(184, _label.preferredWidth + 64);
        _plate.rectTransform.sizeDelta = new Vector2(width, compact ? 60 : 80);
        float iconX = compact ? (iconOnly ? 0 : -43) : -_label.preferredWidth * 0.5f;
        _icon.rectTransform.anchoredPosition = new Vector2(iconX, compact ? 7 : 16);
        _quantity.rectTransform.anchoredPosition = compact ? new Vector2(17, 7) : new Vector2(0, -8);
        _track.rectTransform.sizeDelta = _fill.rectTransform.sizeDelta =
            new Vector2(compact ? width - 32 : 144, 7);
        _track.rectTransform.anchoredPosition = _fill.rectTransform.anchoredPosition =
            new Vector2(0, compact ? -16 : -25);
        return _plate.rectTransform.sizeDelta;
    }

    public void SetGauge(float ratio, Color tint, float emphasis)
    {
        _fill.fillAmount = ratio;
        _fill.color = tint;
        _quantity.rectTransform.localScale = Vector3.one * (1 + emphasis * 0.15f);
    }

    public void SetQuantity(string value)
    {
        _quantity.text = value;
    }

    public void SetLabel(string title, bool complete, bool muted)
    {
        _label.text = title;
        bool gauge = _fill != null;
        float width = Mathf.Max(gauge ? 184 : 104, _label.preferredWidth + 64);
        _plate.rectTransform.sizeDelta = new Vector2(width, gauge ? 80 : 42);
        _icon.rectTransform.anchoredPosition = new Vector2(gauge ? -_label.preferredWidth * 0.5f : 24 - width * 0.5f, gauge ? 16 : 0);
        _icon.sprite = complete ? _check : _normal;
        _icon.color = complete ? _accent : muted ? Color.gray : Color.white;
    }

    /// <summary> CDX : 화면에 보이는 채집 노드의 표지와 화살표가 화면 가장자리에서 잘리지 않도록 한다 </summary>
    public Vector3 FitGauge(Camera view, Vector3 position, float scale)
    {
        float unit = scale / ReferenceHeight;
        float margin = Mathf.Min(0.5f, (_plate.rectTransform.rect.width * 0.5f + 10) * unit / view.aspect);
        position.x = Mathf.Clamp(position.x, margin, 1 - margin);
        position.y = Mathf.Clamp(position.y, 0.01f, 1 - 110 * unit);
        return view.ViewportToWorldPoint(position);
    }

    // 보관함은 상자 바로 위에 유지하고 겹치는 판매대 표지만 위로 옮긴다.
    public void LiftAbove(Camera view, WorldInteractionIndicator other)
    {
        if (other == null || !other.isActiveAndEnabled) return;
        Vector3 center = view.WorldToViewportPoint(transform.position);
        Vector3 lower = view.WorldToViewportPoint(other.transform.position);
        if (center.z <= 0 || lower.z <= 0) return;

        Rect plate = _plate.rectTransform.rect;
        Vector3 right = view.WorldToViewportPoint(transform.TransformPoint(plate.xMax, 0, 0));
        Rect obstacle = other._plate.rectTransform.rect;
        Vector3 top = view.WorldToViewportPoint(other.transform.TransformPoint(obstacle.xMax, obstacle.yMax, 0));
        if (Mathf.Abs(center.x - lower.x) >= right.x - center.x + top.x - lower.x) return;

        float bottom = view.WorldToViewportPoint(_arrow.rectTransform.TransformPoint(0, _arrow.rectTransform.rect.yMin, 0)).y;
        float lift = top.y + 0.01f - bottom;
        if (lift <= 0 || center.y < 2 * lower.y - top.y) return;
        center.y += lift;
        transform.position = view.ViewportToWorldPoint(center);
    }

    public void FaceCamera(Camera view, Vector3 anchor, float scale, float spin, float pulse)
    {
        float depth = Vector3.Dot(anchor - view.transform.position, view.transform.forward);
        float height = view.orthographic ? 2 * view.orthographicSize :
            2 * Mathf.Max(0.01f, depth) * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float unit = height * scale / ReferenceHeight;
        float offset = _fill == null ? 40 : 60;
        transform.SetPositionAndRotation(anchor + view.transform.up * (offset * unit), view.transform.rotation);
        transform.localScale = Vector3.one * unit;
        _icon.rectTransform.localScale = new Vector3(1 - spin, 1, 1);
        _arrow.rectTransform.localScale = Vector3.one * (1 + pulse * 0.35f);
    }

    // 기본 크레딧 문양은 Inspector에서 정식 스프라이트로 교체할 수 있다.
    private static Color CoinPixel(float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        if (r > 0.98f) return Color.clear;
        if (r > 0.81f) return new Color(1, 0.93f, 0.52f);
        if (r > 0.72f || (r > 0.27f && r < 0.51f && x < 0.72f * r))
            return new Color(0.55f, 0.26f, 0.03f);
        return Color.Lerp(new Color(1, 0.58f, 0.04f), new Color(1, 0.91f, 0.32f), y + 0.5f);
    }

    internal static Sprite MakeSprite(System.Func<float, float, Color> pixel, bool sliced = false)
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = pixel((i % size - 31.5f) / 32f, (i / size - 31.5f) / 32f);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 160,
            0, SpriteMeshType.FullRect, sliced ? Vector4.one * 31 : Vector4.zero);
    }

    internal static void Release(Sprite sprite)
    {
        if (sprite == null) return;
        Destroy(sprite.texture);
        Destroy(sprite);
    }

    private void OnDestroy()
    {
        Release(_coin);
        if (_fill != null) Release(_fill.sprite);
        Release(_check);
        if (_plate != null) Release(_plate.sprite);
        if (_arrow != null) Release(_arrow.sprite);
    }
}
