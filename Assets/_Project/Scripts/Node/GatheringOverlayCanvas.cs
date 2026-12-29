using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary> 하위 채집 노드의 표지만 화면에 그린다. 바닥과 파티클은 월드에 유지한다. </summary>
[DisallowMultipleComponent, DefaultExecutionOrder(150)]
public sealed class GatheringOverlayCanvas : MonoBehaviour
{
    [SerializeField, Min(0)] private float _compactDistance = 30;
    [SerializeField, Min(0)] private float _iconDistance = 45;

    private readonly List<GatheringBadgeView> _badges = new();
    private readonly GatheringBadgeLayout _layout = new();
    private Canvas _canvas;

    internal GatheringBadgeView Attach(GatheringNodeVisual node, WorldInteractionIndicator badge, Color color)
    {
        if (_canvas == null)
        {
            _canvas = new GameObject("GatheringOverlay", typeof(RectTransform)).AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -1;
            var scaler = _canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        var view = new GatheringBadgeView(node, badge, _canvas, color);
        _badges.Add(view);
        return view;
    }

    internal void Detach(GatheringBadgeView view)
    {
        if (_badges.Remove(view)) view.Release();
    }

    private void OnDisable()
    {
        foreach (var badge in _badges) badge.Hide();
    }

    private void OnDestroy()
    {
        if (_canvas != null) Destroy(_canvas.gameObject);
    }

    private void LateUpdate()
    {
        if (_canvas == null) return;
        // HUD 상단과 인벤토리 영역을 비워 둔다.
        _layout.Begin(new Vector2(Screen.width, Screen.height) / _canvas.scaleFactor);
        for (int priority = 3; priority >= 0; priority--)
        {
            foreach (var badge in _badges)
            {
                if (badge.Priority == priority)
                    badge.Place(_layout, _compactDistance, _iconDistance);
            }
        }
    }
}

internal sealed class GatheringBadgeLayout
{
    private readonly List<Rect> _used = new();
    private Rect _safe;

    internal void Begin(Vector2 area)
    {
        _used.Clear();
        _safe = Rect.MinMaxRect(12, area.y * 0.16f, area.x - 12, area.y * 0.85f);
    }

    private bool Fits(Rect rect)
    {
        foreach (var other in _used)
            if (other.Overlaps(rect)) return false;
        return true;
    }

    internal Vector2 Reserve(Vector2 target, Vector2 size, Vector2 current, ref Vector2 velocity)
    {
        size += new Vector2(14, 12);
        Vector2 half = size * 0.5f;
        Vector2 low = _safe.min + half;
        Vector2 high = _safe.max - half;
        target = Vector2.Max(low, Vector2.Min(target, high));
        Vector2 best = target;
        float cost = float.PositiveInfinity;
        // 3개 표지에 대해 위쪽, 좌우, 아래쪽 후보 중 가장 가까운 빈 영역을 사용한다.
        for (int row = -3; row <= 3; row++)
        {
            for (int col = -2; col <= 2; col++)
            {
                Vector2 candidate = target + new Vector2(col * size.x, row * size.y);
                candidate = Vector2.Max(low, Vector2.Min(candidate, high));
                float score = (candidate - target).sqrMagnitude + (row < 0 ? 2000 : 0);
                if (score >= cost || !Fits(new Rect(candidate - half, size))) continue;
                cost = score;
                best = candidate;
            }
        }

        Vector2 next = Vector2.SmoothDamp(current, best, ref velocity, 0.055f,
            Mathf.Infinity, Time.unscaledDeltaTime);
        next = Vector2.Max(low, Vector2.Min(next, high));
        if (!Fits(new Rect(next - half, size)) || (next - best).sqrMagnitude > 22500)
        {
            next = best;
            velocity = Vector2.zero;
        }
        _used.Add(new Rect(next - half, size));
        return next;
    }
}

internal sealed class GatheringBadgeView
{
    private readonly GatheringNodeVisual _node;
    private readonly WorldInteractionIndicator _badge;
    private readonly Canvas _canvas;
    private readonly RectTransform _panel;
    private readonly RectTransform _line;
    private Vector2 _point, _target, _center, _velocity;
    private float _distance, _scale;
    private Rect _hit;
    private Vector2 _hoverOffset;
    private int _frame = -1;
    private int _priority;
    public int Priority => _frame == Time.frameCount ? _priority : -1;

    internal GatheringBadgeView(GatheringNodeVisual node, WorldInteractionIndicator badge, Canvas canvas, Color color)
    {
        _node = node;
        _badge = badge;
        _canvas = canvas;
        _panel = (RectTransform)badge.transform;
        _panel.SetParent(canvas.transform, false);
        _panel.name = node.name + " Badge";
        _panel.anchorMin = _panel.anchorMax = Vector2.zero;
        var line = new GameObject("Leader", typeof(RectTransform)).AddComponent<Image>();
        line.color = color;
        line.raycastTarget = false;
        _line = line.rectTransform;
        _line.SetParent(canvas.transform, false);
        _line.SetAsFirstSibling();
        _line.anchorMin = _line.anchorMax = Vector2.zero;
        Hide();
    }

    internal void Hide()
    {
        _frame = -1;
        _priority = 0;
        _hit = default;
        _velocity = Vector2.zero;
        if (_panel != null) _panel.gameObject.SetActive(false);
        if (_line != null) _line.gameObject.SetActive(false);
    }

    internal void Release()
    {
        if (_panel != null) Object.Destroy(_panel.gameObject);
        if (_line != null) Object.Destroy(_line.gameObject);
    }

    internal bool Contains(Vector2 pointer) => _hit.Contains(pointer) && _panel.gameObject.activeInHierarchy;

    internal void Prepare(Camera camera, Vector3 anchor, float scale, bool hovered)
    {
        Vector3 point = camera.WorldToScreenPoint(_node.transform.position);
        if (point.z <= camera.nearClipPlane || !camera.pixelRect.Contains(point))
        {
            Hide();
            return;
        }

        _point = (Vector2)point / _canvas.scaleFactor;
        Vector3 projected = camera.WorldToScreenPoint(anchor);
        float y = projected.z > camera.nearClipPlane ? projected.y / _canvas.scaleFactor : _point.y;
        _target = new Vector2(_point.x, Mathf.Max(y, _point.y + 55) + 52 * scale);
        _distance = Vector3.Distance(camera.transform.position, _node.transform.position);
        _scale = scale;
        // 마우스가 올라간 표지가 우선순위 변경으로 포인터 밖으로 튀지 않게 한다.
        if (hovered && _priority != 3)
            _hoverOffset = _frame < 0 ? Vector2.zero : _center - _target;
        if (hovered) _target += _hoverOffset;
        _priority = hovered ? 3 : _node.CurrentState == GatheringNodeVisual.State.Idle ? 0 :
            _node.CurrentState == GatheringNodeVisual.State.Respawning ? 1 : 2;
        if (_frame < 0) _center = _target;
        _frame = Time.frameCount;
    }

    internal void Place(GatheringBadgeLayout layout, float compact, float far)
    {
        if (!_panel.gameObject.activeSelf) _panel.gameObject.SetActive(true);
        bool small = _priority == 0 && _distance > compact;
        Vector2 size = _badge.SetDetail(small, small && _distance > far) * _scale;
        _center = layout.Reserve(_target, size, _center, ref _velocity);
        _panel.anchoredPosition = _center;
        _panel.localScale = Vector3.one * _scale;
        _hit = new Rect((_center - size * 0.5f) * _canvas.scaleFactor, size * _canvas.scaleFactor);

        Vector2 delta = _center - _point;
        _line.gameObject.SetActive(delta.sqrMagnitude > 1);
        _line.anchoredPosition = (_center + _point) * 0.5f;
        _line.sizeDelta = new Vector2(delta.magnitude, 2);
        _line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }
}
