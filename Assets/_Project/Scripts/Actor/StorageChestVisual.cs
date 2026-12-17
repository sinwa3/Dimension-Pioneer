using UnityEngine;

/// <summary> CDX : 경첩을 기준으로 뚜껑을 회전하고 보관함 사용량을 표시한다 </summary>
[DefaultExecutionOrder(100)]
public sealed class StorageChestVisual : MonoBehaviour
{
    [SerializeField] private Transform _lid;
    [SerializeField] private float _openAngle = 85f;
    private StorageInventory _inventory;
    private GroundIndicator _ring;
    private WorldInteractionIndicator _badge;
    public WorldInteractionIndicator Badge => _badge;
    private Renderer _lidRenderer;
    private float _labelScale = 0.82f;
    private float _labelPulse;
    private Sprite _icon;
    private readonly Color _color = new(0.74f, 0.5f, 1f);
    public float Progress { get; private set; }

    private void Awake()
    {
        _lid.localRotation = Quaternion.identity;
        _lidRenderer = _lid.GetComponent<Renderer>();
        _inventory = GetComponent<StorageInventory>();
        _ring = new GameObject("StorageRing").AddComponent<GroundIndicator>();
        _ring.transform.SetParent(transform, true);
        _ring.transform.position = transform.position + Vector3.up * 0.02f;
        _ring.Initialize(1f, _color);
        _badge = new GameObject("StorageLabel", typeof(RectTransform)).AddComponent<WorldInteractionIndicator>();
        _badge.transform.SetParent(transform, true);
        _icon = WorldInteractionIndicator.MakeSprite((x, y) =>
        {
            if (Mathf.Abs(y) > 0.78f || Mathf.Abs(x) > 0.94f) return Color.clear;
            if (Mathf.Abs(x) < 0.17f && Mathf.Abs(y - 0.08f) < 0.24f) return Color.yellow;
            if (Mathf.Abs(y - 0.12f) < 0.07f) return Color.black;
            return y > 0.12f || Mathf.Abs(x) > 0.72f ? _color : new Color(0.45f, 0.25f, 0.8f);
        });
        _badge.Initialize(_icon, _color);
        _badge.AddGauge();
        _badge.SetLabel("보관함", false, false);
        _inventory.OnInventoryChanged += Refresh;
    }

    private void Start() => Refresh();

    private void Refresh()
    {
        int used = 0;
        for (int y = 0; y < _inventory.Rows; y++)
            for (int x = 0; x < _inventory.Columns; x++)
                if (_inventory.GetItem(x, y) != null) used++;
        int total = _inventory.Columns * _inventory.Rows;
        _badge.SetQuantity($"{used} / {total}");
        _badge.SetGauge((float)used / total, used == total ? Color.red : _color, 0);
    }

    public void Animate(bool open, bool approaching, Vector3 point)
    {
        Progress = Mathf.MoveTowards(Progress, open ? 1f : 0f, Time.deltaTime / (open ? 0.35f : 0.25f));
        _lid.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0, 0, _openAngle),
            Mathf.SmoothStep(0, 1, Progress));
        bool hover = Managers.Input.CanReceivePlayer && !Managers.Input.IsPointerOverUI &&
            Managers.Input.TryRaycast(Physics.DefaultRaycastLayers, out var hit) &&
            hit.collider.GetComponentInParent<StorageChestVisual>() == this;
        float pulse = approaching ? 0.5f + Mathf.Sin(Time.time * 6) * 0.5f : 0f;
        _ring.Show(point, hover || open || approaching ? 1f : 0f, pulse, 0, approaching);
        _labelScale = hover ? 0.96f : 0.82f;
        _labelPulse = pulse;
    }

    // 카메라 이동 후 상자 중심에 맞추고 열린 뚜껑 위로 화살표를 올린다.
    private void LateUpdate()
    {
        var view = Camera.main;
        if (view == null) return;
        Vector3 anchor = view.WorldToViewportPoint(transform.position);
        Bounds lid = _lidRenderer.bounds;
        for (int i = 0; i < 4; i++)
        {
            Vector3 corner = new((i & 1) == 0 ? lid.min.x : lid.max.x, lid.max.y,
                (i & 2) == 0 ? lid.min.z : lid.max.z);
            anchor.y = Mathf.Max(anchor.y, view.WorldToViewportPoint(corner).y);
        }
        anchor.y += 0.008f;
        _badge.FaceCamera(view, _badge.FitGauge(view, anchor, _labelScale), _labelScale, 0, _labelPulse);
        // 월드 캔버스의 화살표 간격에 보관함 모델의 배율이 더해지지 않게 한다.
        _badge.transform.localScale /= Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
    }

    private void OnDestroy()
    {
        if (_inventory != null) _inventory.OnInventoryChanged -= Refresh;
        WorldInteractionIndicator.Release(_icon);
    }
}
