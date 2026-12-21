using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary> GYH : 화면을 어둡게 덮고 한 곳만 밝게 남기는 딤 </summary>
// 클릭만 막고 Esc, Enter는 막지 않는다
public class SpotlightDim : BaseOverlay, IPointerDownHandler
{
    // 팝업보다 위, 토스트(997)와 로딩(999)보다 아래
    public override int SortingOrder => 990;

    public const float DefaultPadding = 20f;

    private const float DimAlpha = 0.7f;
    private const int PanelCount = 5;

    private enum Panels
    {
        Left,
        Right,
        Bottom,
        Top,
        Hole,
    }

    #region ===== 상태 =====

    private readonly RectTransform[] _panels = new RectTransform[PanelCount];

    private RectTransform _target;
    private Canvas _targetCanvas;
    private readonly Vector3[] _corners = new Vector3[4];

    private bool _isWorldTarget;
    private Vector3 _worldPosition;
    private float _worldSize;

    private float _padding;

    private Action _onHoleRightClicked;

    #endregion ===== 상태 =====

    protected override void OnAwake()
    {
        InitializePanels();
    }

    private void LateUpdate()
    {
        // 대상이 움직이거나 레이아웃이 늦게 잡혀도 따라간다
        Refresh();
    }

    #region ===== 초기화 =====

    private void InitializePanels()
    {
        for (int i = 0; i < PanelCount; i++)
        {
            GameObject panelObject = new GameObject(((Panels)i).ToString(), typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            panelObject.layer = gameObject.layer;
            panelObject.transform.SetParent(transform, false);

            Image image = panelObject.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, i == (int)Panels.Hole ? 0f : DimAlpha);
            image.raycastTarget = true;

            _panels[i] = image.rectTransform;
            _panels[i].offsetMin = Vector2.zero;
            _panels[i].offsetMax = Vector2.zero;
        }
    }

    #endregion ===== 초기화 =====

    #region ===== 켜기와 끄기 =====

    /// <summary> GYH : UI 한 곳만 밝게 남긴다(padding은 화면 픽셀) </summary>
    public void Show(RectTransform target, float padding)
    {
        _target = target;
        _targetCanvas = target.GetComponentInParent<Canvas>();
        _isWorldTarget = false;
        _padding = padding;
        SetHoleClick(null);

        gameObject.SetActive(true);
        Refresh();
    }

    /// <summary> GYH : 월드의 한 곳만 밝게 남긴다(size는 네모 한 변의 화면 픽셀) </summary>
    // onRightClicked가 있으면 밝은 곳 클릭은 월드로 안 감
    public void Show(Vector3 worldPosition, float size, Action onRightClicked)
    {
        _target = null;
        _targetCanvas = null;
        _isWorldTarget = true;
        _worldPosition = worldPosition;
        _worldSize = size;
        _padding = 0f;
        SetHoleClick(onRightClicked);

        gameObject.SetActive(true);
        Refresh();
    }

    /// <summary> GYH : 딤을 끈다 </summary>
    public void Hide()
    {
        _target = null;
        _targetCanvas = null;
        _isWorldTarget = false;
        SetHoleClick(null);

        gameObject.SetActive(false);
    }

    private void SetHoleClick(Action onRightClicked)
    {
        _onHoleRightClicked = onRightClicked;
        _panels[(int)Panels.Hole].GetComponent<Image>().raycastTarget = onRightClicked != null;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right
            && eventData.pointerCurrentRaycast.gameObject == _panels[(int)Panels.Hole].gameObject)
        {
            _onHoleRightClicked?.Invoke();
        }
    }

    #endregion ===== 켜기와 끄기 =====

    #region ===== 위치 =====

    private void Refresh()
    {
        // 밝힐 UI가 사라졌는데 두면 화면 전체가 막힌다
        if (!_isWorldTarget && (_target == null || !_target.gameObject.activeInHierarchy))
        {
            CPrint.Error("[SpotlightDim] 밝힐 대상이 사라져 딤을 끕니다.");
            Hide();
            return;
        }

        if (_isWorldTarget && Camera.main == null)
        {
            CPrint.Error("[SpotlightDim] 메인 카메라가 없어 딤을 끕니다.");
            Hide();
            return;
        }

        Apply(_isWorldTarget ? GetWorldHole() : GetTargetHole());
    }

    private SpotlightHole GetTargetHole()
    {
        _target.GetWorldCorners(_corners);

        // Overlay 캔버스는 월드 좌표가 곧 화면 좌표
        Camera camera = _targetCanvas != null && _targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? _targetCanvas.worldCamera
            : null;

        Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, _corners[0]);
        Vector2 max = min;

        for (int i = 1; i < _corners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, _corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        return SpotlightHole.FromScreen(min.x, min.y, max.x, max.y, _padding, Screen.width, Screen.height);
    }

    private SpotlightHole GetWorldHole()
    {
        Vector3 point = Camera.main.WorldToScreenPoint(_worldPosition);

        // 카메라 뒤에 있으면 밝은 곳 없이 전체를 덮는다
        if (point.z <= 0f)
        {
            return default;
        }

        float half = _worldSize * 0.5f;

        return SpotlightHole.FromScreen(point.x - half, point.y - half, point.x + half, point.y + half, _padding,
            Screen.width, Screen.height);
    }

    /// <summary> GYH : 구멍만 남기고 화면을 덮는다 </summary>
    // 구멍에도 클릭을 받을 투명한 판 배치
    private void Apply(SpotlightHole hole)
    {
        if (hole.IsEmpty)
        {
            SetPanel(Panels.Left, 0f, 0f, 1f, 1f);
            SetPanel(Panels.Right, 1f, 0f, 1f, 1f);
            SetPanel(Panels.Bottom, 0f, 0f, 0f, 0f);
            SetPanel(Panels.Top, 0f, 1f, 0f, 1f);
            SetPanel(Panels.Hole, 0f, 0f, 0f, 0f);
            return;
        }

        SetPanel(Panels.Left, 0f, 0f, hole.XMin, 1f);
        SetPanel(Panels.Right, hole.XMax, 0f, 1f, 1f);
        SetPanel(Panels.Bottom, hole.XMin, 0f, hole.XMax, hole.YMin);
        SetPanel(Panels.Top, hole.XMin, hole.YMax, hole.XMax, 1f);
        SetPanel(Panels.Hole, hole.XMin, hole.YMin, hole.XMax, hole.YMax);
    }

    private void SetPanel(Panels panel, float xMin, float yMin, float xMax, float yMax)
    {
        RectTransform rectTransform = _panels[(int)panel];
        rectTransform.anchorMin = new Vector2(xMin, yMin);
        rectTransform.anchorMax = new Vector2(xMax, yMax);
    }

    #endregion ===== 위치 =====
}
