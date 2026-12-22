using UnityEngine;
using UnityEngine.UI;

/// <summary> CDX : 월드 좌표에서 튀어 오른 뒤 화면상의 HUD로 이동하는 금화 </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CreditToken : Graphic
{
    public CreditToken()
    {
        useLegacyMeshGeneration = false;
    }

    private Vector3 _origin;
    private Vector3 _ground;
    private float _born;
    private float _height;
    private float _duration;
    private float _bend;
    private Vector2 _start;
    private bool _flying;
    private float _flash;
    private float _boost;
    private Color _tint;
    private Vector3 _trail;
    public PoolObj Pooled { get; private set; }

    public void Launch(PoolObj pooled, Transform layer, Vector3 origin, Vector3 ground)
    {
        Pooled = pooled;
        rectTransform.SetParent(layer, false);
        rectTransform.anchorMin = rectTransform.anchorMax = Vector2.zero;
        rectTransform.sizeDelta = Vector2.one * 32f;
        _origin = origin;
        _ground = ground;
        _born = Time.time;
        _height = Random.Range(0.8f, 1.5f);
        _duration = Random.Range(0.3f, 0.5f);
        _bend = Random.Range(-0.18f, 0.18f);
        _flying = false;
        _flash = 0;
        _boost = 0;
        _trail = Vector3.zero;
        SetVerticesDirty();
        raycastTarget = false;
    }

    public void Highlight(SaleComboData tier)
    {
        _flash = Time.time + 0.42f;
        _boost = Mathf.Min(0.5f, tier.Burst * 0.1f);
        _tint = tier.Tint;
        SetVerticesDirty();
    }

    public void Draw(Camera view, Vector2 target, float progress)
    {
        float age = Time.time - _born;
        float scale = Mathf.Clamp(Screen.height / 1080f, 0.55f, 2f);
        if (_flash > 0 && Time.time >= _flash)
        {
            _flash = 0;
            SetVerticesDirty();
        }
        if (_flash > 0) scale *= 1 + _boost * Mathf.Clamp01((_flash - Time.time) / 0.3f);
        if (!_flying)
        {
            float t = Mathf.Clamp01(age / _duration);
            float bounce = Mathf.Clamp01((age - _duration) / 0.2f);
            Vector3 world = Vector3.Lerp(_origin, _ground, t);
            world.y += 4f * t * (1f - t) * _height + 0.16f * Mathf.Sin(Mathf.PI * bounce)
                + 0.07f * Mathf.Sin(5f * age);
            Vector3 point = view.WorldToScreenPoint(world);
            _start = point;
            rectTransform.anchoredPosition = _start;
            rectTransform.localScale = point.z > 0 ? scale * new Vector3(0.8f + 0.2f * Mathf.Cos(age * 9f), 1f, 1f) : Vector3.zero;
            rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 5f) * 14f);
            if (progress <= 0) return;
            _flying = true;
            _start = new Vector2(_start.x / Screen.width, _start.y / Screen.height);
        }

        Vector2 start = Vector2.Scale(_start, new Vector2(Screen.width, Screen.height));
        float u = progress * progress;
        Vector2 curve = Vector2.Perpendicular(target - start) * _bend;
        Vector2 position = Vector2.Lerp(start, target, u) + 4f * u * (1f - u) * curve;
        if (_boost >= 0.3f)
        {
            Vector2 direction = start - target + (8f * u - 4f) * curve;
            _trail = Quaternion.Inverse(rectTransform.localRotation) * (direction.normalized * 22f);
            SetVerticesDirty();
        }
        rectTransform.anchoredPosition = position;
        rectTransform.localScale = Vector3.one * scale * (1f - Mathf.InverseLerp(0.72f, 1f, progress));
    }

    // 원형 테두리와 중앙 보석을 한 메시로 그려 별도 텍스처 없이 해상도에 대응한다.
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_trail != Vector3.zero)
        {
            Disc(mesh, 0.3f, new Color(_tint.r, _tint.g, _tint.b, 0.25f), 12, _trail * 1.7f);
            Disc(mesh, 0.4f, new Color(_tint.r, _tint.g, _tint.b, 0.55f), 12, _trail);
        }
        if (_flash > 0)
        {
            Disc(mesh, 0.75f, new Color(_tint.r, _tint.g, _tint.b, 0.25f));
            Disc(mesh, 0.56f, _tint);
        }
        Disc(mesh, 0.5f, new Color32(108, 54, 8, 255));
        Disc(mesh, 0.45f, new Color32(255, 240, 132, 255));
        Disc(mesh, 0.36f, new Color32(193, 102, 9, 255));
        Disc(mesh, 0.31f, new Color32(255, 178, 15, 255));
        Disc(mesh, 0.23f, new Color32(255, 255, 209, 255), 4);
    }

    private void Disc(VertexHelper mesh, float radius, Color32 tint, int sides = 24, Vector3 offset = default)
    {
        int center = mesh.currentVertCount;
        mesh.AddVert(offset, tint, Vector2.zero);
        for (int i = 0; i < sides; i++)
        {
            float angle = i * (2f * Mathf.PI / sides);
            Vector3 direction = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle));
            mesh.AddVert(offset + direction * (rectTransform.rect.width * radius), tint, Vector2.zero);
            mesh.AddTriangle(center, center + i + 1, center + (i + 1) % sides + 1);
        }
    }
}
