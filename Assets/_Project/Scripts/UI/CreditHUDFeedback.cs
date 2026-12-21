using TMPro;
using UnityEngine;

/// <summary> CDX : 크레딧 흡수 지점과 정산 금액을 표시한다 </summary>
[DisallowMultipleComponent]
public sealed class CreditHUDFeedback : MonoBehaviour
{
    [SerializeField, Tooltip("금화가 흡수될 아이콘. 비어 있으면 크레딧 패널 중앙을 사용한다.")]
    private RectTransform _absorbTarget;

    private RectTransform _rect;
    private Canvas _canvas;
    private Canvas _layer;
    private TextMeshProUGUI _gain;
    private Vector3 _scale;
    private float _elapsed = 1f;

    public Transform Layer => _layer.transform;
    public TMP_FontAsset Font => _gain.font;
    public bool Available => isActiveAndEnabled && _canvas != null && _canvas.isActiveAndEnabled &&
        _layer != null && _layer.isActiveAndEnabled;
    public Vector2 Target
    {
        get
        {
            RectTransform target = _absorbTarget != null && _absorbTarget.gameObject.activeInHierarchy
                ? _absorbTarget : _rect;
            return RectTransformUtility.WorldToScreenPoint(
                _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera,
                target.TransformPoint(target.rect.center));
        }
    }

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _scale = _rect.localScale;
        _canvas = GetComponentInParent<Canvas>().rootCanvas;
        // 별도의 오버레이에서 화면 픽셀을 사용한다. 입력은 기존 HUD가 처리한다.
        _layer = new GameObject("Credit Flight", typeof(Canvas)).GetComponent<Canvas>();
        _layer.renderMode = RenderMode.ScreenSpaceOverlay;
        _layer.sortingOrder = _canvas.sortingOrder + 1;

        _gain = new GameObject("Settlement Amount", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        _gain.transform.SetParent(_rect, false);
        _gain.rectTransform.anchorMin = new Vector2(0f, -0.85f);
        _gain.rectTransform.anchorMax = new Vector2(1f, 0f);
        _gain.rectTransform.sizeDelta = Vector2.zero;
        _gain.rectTransform.anchoredPosition = Vector2.zero;
        _gain.font = GetComponentInChildren<CurrencyAmountView>().GetComponent<TMP_Text>().font;
        _gain.alignment = TextAlignmentOptions.Center;
        _gain.enableAutoSizing = true;
        _gain.fontSizeMin = 8;
        _gain.fontSizeMax = 36;
        _gain.color = new Color(1f, 0.83f, 0.22f);
        _gain.raycastTarget = false;
        _gain.gameObject.SetActive(false);
    }

    public void Pulse(double amount, double bonus = 0)
    {
        _elapsed = 0f;
        _gain.text = bonus > 0 ? $"+{amount:#,0.##}  <size=68%>(보너스 {bonus:#,0} 포함)</size>" : $"+{amount:#,0.##}";
        _gain.alpha = 1f;
        _gain.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (_elapsed >= 0.8f) return;
        _elapsed += Time.deltaTime;
        _rect.localScale = _scale * (1f + 0.1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(_elapsed / 0.2f)));
        _gain.alpha = 1f - Mathf.InverseLerp(0.35f, 0.8f, _elapsed);
        if (_elapsed >= 0.8f) ResetPulse();
    }

    private void ResetPulse()
    {
        _elapsed = 1f;
        if (_rect != null) _rect.localScale = _scale;
        if (_gain != null) _gain.gameObject.SetActive(false);
    }

    private void OnDisable() => ResetPulse();

    private void OnDestroy()
    {
        if (_layer != null) Destroy(_layer.gameObject);
    }
}
