using UnityEngine;

/// <summary> CDX : 바닥의 이중 링과 접근 지점 표시를 관리한다 </summary>
public sealed class GroundIndicator : MonoBehaviour
{
    private SpriteRenderer _ring;
    private SpriteRenderer _marker;
    private Texture2D _texture;
    private Sprite _sprite;
    private float _radius;

    public void Initialize(float radius, Color tint)
    {
        _radius = radius;
        const int size = 256;
        _texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = i % size - 127.5f;
            float y = i / size - 127.5f;
            float r = Mathf.Sqrt(x * x + y * y);
            float rim = Mathf.Clamp01(2.5f - Mathf.Abs(r - 123f));
            float inner = Mathf.Clamp01(1.4f - Mathf.Abs(r - 116f));
            float glow = Mathf.Clamp01((r - 98f) / 24f) * Mathf.Clamp01(124f - r);
            pixels[i] = new Color(1, 1, 1, Mathf.Max(rim, inner * 0.65f) + glow * 0.25f);
        }

        _texture.SetPixels32(pixels);
        _texture.Apply(true, true);
        _sprite = Sprite.Create(_texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        _ring = gameObject.AddComponent<SpriteRenderer>();
        _ring.sprite = _sprite;
        _ring.color = tint;
        transform.rotation = Quaternion.Euler(90, 0, 0);
        _marker = new GameObject("ApproachMarker").AddComponent<SpriteRenderer>();
        _marker.transform.SetParent(transform, false);
        _marker.sprite = _sprite;
        _marker.color = tint;
    }

    public void Show(Vector3 point, float emphasis, float pulse, float expansion, bool approaching)
    {
        float diameter = 2f * _radius * (1f + pulse * 0.04f + expansion * 0.24f);
        transform.localScale = Vector3.one * diameter;
        Color color = _ring.color;
        color.a = Mathf.LerpUnclamped(0.35f, 0.8f, emphasis) + pulse * 0.15f;
        _ring.color = color;
        _marker.enabled = approaching;
        if (approaching)
        {
            point.y = transform.position.y + 0.01f;
            _marker.transform.position = point;
            _marker.transform.localScale = Vector3.one * ((0.65f + pulse * 0.12f) / diameter);
        }
    }

    private void OnDestroy()
    {
        Destroy(_sprite);
        Destroy(_texture);
    }
}
