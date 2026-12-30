using System;
using UnityEngine;

/// <summary> GYH : 탐사 깃발에 탐사도와 폭풍 경고 표지를 띄우고 폭풍 조명을 켠다 </summary>
// 카메라 LateUpdate 뒤에 위치 지정
[DefaultExecutionOrder(100)]
public sealed class ExplorationFlagBadge : MonoBehaviour
{
    // ExplorationFogStorm의 WarningDuration과 같은 값
    private const float WarningSeconds = 15f;
    private const float LabelScale = 0.82f;
    private const float HoverScale = 0.96f;

    // ExplorationManager의 클릭 거리와 같은 값
    private const float HoverDistance = 200f;

    // 폭풍 표지의 카메라 거리와 뷰포트 세로 범위
    private const float EdgeDepth = 2f;
    private const float EdgeBottom = 0.14f;
    private const float EdgeTop = 0.78f;

    // 폭풍 조명의 범위, 깃발에서 카메라 쪽 거리, 최대 밝기
    private const float GlowRange = 9f;
    private const float GlowOffset = 2f;
    private const float GlowIntensity = 10f;

    // FogStormState 값이 인덱스
    private static readonly Color[] Colors = { new(0.3f, 0.85f, 1f), new(1f, 0.62f, 0.1f), new(0.78f, 0.45f, 1f) };
    private static readonly string[] Titles = { "탐사", "폭풍 징후", "안개 폭풍" };
    private static readonly string[] HoverTitles = { "좌클릭으로 탐사 현황", "좌클릭으로 차단", "좌클릭으로 해제" };
    private static readonly Func<float, float, Color>[] IconPixels = { FlagPixel, AlertPixel, AlertPixel };

    private readonly WorldInteractionIndicator[] _badges = new WorldInteractionIndicator[Colors.Length];
    private readonly GroundIndicator[] _rings = new GroundIndicator[Colors.Length];
    private readonly Sprite[] _icons = new Sprite[Colors.Length];
    private readonly string[] _shownTitles = new string[Colors.Length];

    private ExplorationFlag _flag;
    private GameObject _body;
    private Light _glow;
    private Vector3 _top;
    private Vector3 _ground;
    private float _radius;
    private float _warningLeft;

    private void Awake()
    {
        _flag = GetComponent<ExplorationFlag>();
        Transform body = gameObject.FindChild<Transform>("FlagBody", recursive: true);
        _body = body != null ? body.gameObject : gameObject;
    }

    private void LateUpdate()
    {
        FogStormState state = Managers.Exploration.FogStorm.GetState(_flag.ZoneId);
        int index = (int)state;
        _warningLeft = state == FogStormState.Warning ? _warningLeft - Time.deltaTime : WarningSeconds;

        Camera view = Camera.main;
        bool isShown = view != null && _body.activeInHierarchy && !_flag.IsPopupOpen;
        Vector3 anchor = Vector3.zero;

        if (isShown)
        {
            Build(index);
            anchor = view.WorldToViewportPoint(_top);
            bool isBehind = anchor.z <= 0f;
            bool isOnScreen = !isBehind && anchor.x > 0f && anchor.x < 1f && anchor.y > 0f && anchor.y < 1f;

            // 폭풍 표지만 화면 밖에서도 표시
            isShown = isOnScreen || state != FogStormState.None;

            // HUD와 바위에 가리지 않는 위치
            if (state != FogStormState.None)
            {
                // 카메라 뒤면 좌우를 되돌려 화면 아래에 표시
                float x = isBehind ? 1f - anchor.x : anchor.x;
                float y = isBehind ? 0f : anchor.y;
                anchor = new Vector3(x, Mathf.Clamp(y, EdgeBottom, EdgeTop), EdgeDepth);
            }
        }

        UpdateGlow(view, state);

        for (int i = 0; i < _badges.Length; i++)
        {
            if (_badges[i] == null)
            {
                continue;
            }

            bool isCurrent = isShown && i == index;
            _badges[i].gameObject.SetActive(isCurrent);
            _rings[i].gameObject.SetActive(isCurrent);
        }

        if (!isShown)
        {
            return;
        }

        // 깃발이 트리거라 클릭 판정과 같은 레이캐스트
        bool isHovered = Managers.Input.CanReceivePlayer
            && Physics.Raycast(view.ScreenPointToRay(Managers.Input.MousePosition), out RaycastHit hit, HoverDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
            && hit.collider.GetComponent<ExplorationFlag>() == _flag
            && !Managers.Input.IsPointerOverUI;
        float scale = isHovered ? HoverScale : LabelScale;
        float pulse = state == FogStormState.None ? 0f : 0.5f + Mathf.Sin(Time.time * 6f) * 0.5f;
        WorldInteractionIndicator badge = _badges[index];
        Refresh(badge, state, isHovered);
        _rings[index].Show(transform.position, isHovered ? 1f : pulse, pulse, 0f, false);
        badge.FaceCamera(view, badge.FitGauge(view, anchor, scale), scale, 0f, pulse);

        // 깃발 배율이 표지 크기에 곱해지는 것 방지
        badge.transform.localScale /= Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
    }

    /// <summary> GYH : 폭풍일 때 깃발 앞에 상태 색 조명을 켠다 </summary>
    private void UpdateGlow(Camera view, FogStormState state)
    {
        // 표지를 만든 뒤부터 점등
        bool isOn = view != null && _badges[(int)state] != null && state != FogStormState.None && _body.activeInHierarchy;

        if (_glow == null)
        {
            if (!isOn)
            {
                return;
            }

            _glow = new GameObject("FlagGlow").AddComponent<Light>();
            _glow.transform.SetParent(transform, true);
            _glow.type = LightType.Point;
            _glow.range = GlowRange;
            _glow.shadows = LightShadows.None;
        }

        _glow.enabled = isOn;

        if (!isOn)
        {
            return;
        }

        // 깃발 앞면이 밝도록 카메라 쪽 배치
        Vector3 toCamera = view.transform.position - transform.position;
        toCamera.y = 0f;
        float height = (_top.y - transform.position.y) * 0.6f;
        _glow.transform.position = transform.position + toCamera.normalized * GlowOffset + Vector3.up * height;
        _glow.color = Colors[(int)state];

        // 표지 깜빡임과 같은 박자
        _glow.intensity = GlowIntensity * (0.8f + Mathf.Sin(Time.time * 6f) * 0.2f);
    }

    private void Refresh(WorldInteractionIndicator badge, FogStormState state, bool isHovered)
    {
        int index = (int)state;
        float progress = Managers.Exploration.GetProgress(_flag.ZoneId);
        float left = Mathf.Max(0f, _warningLeft);
        bool isComplete = state == FogStormState.None && progress >= 1f;
        string title = isHovered ? HoverTitles[index] : isComplete ? "탐사 완료" : Titles[index];

        if (title != _shownTitles[index])
        {
            _shownTitles[index] = title;
            badge.SetLabel(title, isComplete, false);
        }

        string quantity = state switch
        {
            FogStormState.Warning => $"{Mathf.CeilToInt(left)}초",
            FogStormState.Active => "크레딧 감소 중",
            _ => $"{Mathf.FloorToInt(progress * 100f)}%",
        };
        float ratio = state switch
        {
            FogStormState.Warning => left / WarningSeconds,
            FogStormState.Active => 1f,
            _ => progress,
        };

        badge.SetQuantity(quantity);
        badge.SetGauge(ratio, Colors[index], 0f);
    }

    /// <summary> GYH : 그 상태가 처음 보일 때 표지와 바닥 원을 만든다 </summary>
    private void Build(int index)
    {
        if (_badges[index] != null)
        {
            return;
        }

        if (_radius <= 0f)
        {
            Measure();
        }

        _rings[index] = new GameObject("FlagRing").AddComponent<GroundIndicator>();
        _rings[index].transform.SetParent(transform, true);
        _rings[index].transform.position = _ground;
        _rings[index].Initialize(_radius, Colors[index]);

        _icons[index] = WorldInteractionIndicator.MakeSprite(IconPixels[index]);
        _badges[index] = new GameObject("FlagLabel", typeof(RectTransform)).AddComponent<WorldInteractionIndicator>();
        _badges[index].transform.SetParent(transform, true);
        _badges[index].Initialize(_icons[index], Colors[index]);
        _badges[index].AddGauge();
    }

    /// <summary> GYH : 표지 높이와 원 크기를 잰다 </summary>
    private void Measure()
    {
        Vector3 position = transform.position;
        Bounds bounds = new(position, Vector3.zero);

        foreach (Renderer part in _body.GetComponentsInChildren<Renderer>())
        {
            bounds.Encapsulate(part.bounds);
        }

        _top = new Vector3(position.x, bounds.max.y, position.z);
        _ground = new Vector3(position.x, bounds.min.y + 0.02f, position.z);
        Collider range = GetComponent<Collider>();

        // 원이 깃발의 자식이라 깃발 배율만큼 보정
        float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
        _radius = (range != null ? range.bounds.extents.x : 1f) / scale;
    }

    // 깃대와 삼각 깃발
    private static Color FlagPixel(float x, float y)
    {
        if (Mathf.Abs(x + 0.5f) < 0.09f && Mathf.Abs(y) < 0.85f)
        {
            return Color.white;
        }

        return x > -0.41f && x < 0.7f - Mathf.Abs(y - 0.4f) * 2.2f ? Colors[0] : Color.clear;
    }

    // 세모 안의 느낌표
    private static Color AlertPixel(float x, float y)
    {
        if (y < -0.8f || Mathf.Abs(x) > (0.9f - y) * 0.55f)
        {
            return Color.clear;
        }

        bool isMark = Mathf.Abs(x) < 0.11f && ((y > -0.2f && y < 0.45f) || (y > -0.6f && y < -0.38f));

        return isMark ? Color.black : Color.white;
    }

    private void OnDestroy()
    {
        foreach (Sprite icon in _icons)
        {
            WorldInteractionIndicator.Release(icon);
        }
    }
}
