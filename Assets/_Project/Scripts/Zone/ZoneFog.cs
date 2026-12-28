using UnityEngine;

/// <summary> YSW : 구역 하나를 덮는 안개 판. 탐사도에 따라 옅어지고 구역이 열리면 걷힌다 </summary>
[DisallowMultipleComponent]
public sealed class ZoneFog : MonoBehaviour
{
    #region ===== 인스펙터 설정 =====

    [SerializeField, Min(1), Tooltip("덮을 구역 ID (Zone.csv)")]
    private int _zoneId = 2;

    [SerializeField, Tooltip("반투명 안개 판. 머티리얼은 URP Transparent여야 한다")]
    private Renderer[] _plates;

    [SerializeField, Tooltip("안개 속을 떠도는 파티클. 구역이 열리면 멈춘다")]
    private ParticleSystem[] _ambientParticles;

    [SerializeField, Tooltip("구역이 열릴 때 한 번 터지는 파티클 (선택)")]
    private ParticleSystem _clearEffect;

    [SerializeField, Range(0f, 1f), Tooltip("탐사도 100%일 때 걷히는 비율. 명세서: 불투명도 = 1 - 탐사도 × 0.5")]
    private float _clearRatioAtFullProgress = 0.5f;

    [SerializeField, Min(0.01f), Tooltip("탐사도가 바뀔 때 불투명도가 1만큼 바뀌는 데 걸리는 시간(초)")]
    private float _fadeDuration = 1f;

    [SerializeField, Min(0.01f), Tooltip("구역이 열릴 때 안개가 다 걷히는 데 걸리는 시간(초)")]
    private float _clearDuration = 1.5f;

    [SerializeField, Min(0f), Tooltip("구역이 열린 뒤 안개가 걷히기 시작할 때까지 기다리는 시간(초). 컷신 카메라 도착에 맞춘다")]
    private float _clearDelay;

    #endregion ===== 인스펙터 설정 =====

    #region ===== 필드 =====

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private MaterialPropertyBlock _block;
    private int[] _colorIds;
    private Color[] _baseColors;
    private float _opacity = 1f;
    private float _targetOpacity = 1f;
    private float _fadeSpeed = 1f;
    private float _delayLeft;
    private bool _isCleared;
    private bool _isSubscribed;
    private ExplorationManager _exploration;

    #endregion ===== 필드 =====

    #region ===== 프로퍼티 =====

    public int ZoneId => _zoneId;

    /// <summary> YSW : 지금 보이는 불투명도 (0 = 다 걷힘, 1 = 탐사 전) </summary>
    public float Opacity => _opacity;

    #endregion ===== 프로퍼티 =====

    #region ===== 유니티 생명주기 =====

    private void Awake()
    {
        CachePlateColors();
    }

    private void Start()
    {
        Subscribe();
        Sync(isInstant: true);
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (Mathf.Approximately(_opacity, _targetOpacity))
        {
            return;
        }

        if (_delayLeft > 0f)
        {
            _delayLeft -= Time.deltaTime;
            return;
        }

        _opacity = Mathf.MoveTowards(_opacity, _targetOpacity, _fadeSpeed * Time.deltaTime);
        ApplyOpacity();
    }

    #endregion ===== 유니티 생명주기 =====

    #region ===== 이벤트 =====

    private void Subscribe()
    {
        ZoneManager zone = Managers.Zone;
        if (zone != null)
        {
            zone.OnZoneOpened += HandleZoneOpened;
            zone.OnStateLoaded += HandleStateLoaded;
        }

        // 탐사도는 D의 Managers.Exploration이 갖고 있다
        _exploration = Managers.Exploration;
        if (_exploration != null)
        {
            _exploration.OnExplorationUpdated += HandleExplorationUpdated;
        }

        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _isSubscribed = false;

        // 게임을 끌 때 Managers를 새로 만들지 않게 확인한다
        if (!Managers.IsQuit)
        {
            ZoneManager zone = Managers.Zone;
            if (zone != null)
            {
                zone.OnZoneOpened -= HandleZoneOpened;
                zone.OnStateLoaded -= HandleStateLoaded;
            }
        }

        if (_exploration != null)
        {
            _exploration.OnExplorationUpdated -= HandleExplorationUpdated;
            _exploration = null;
        }
    }

    private void HandleZoneOpened(int zoneId)
    {
        if (zoneId == _zoneId)
        {
            Sync(isInstant: false);
        }
    }

    private void HandleStateLoaded()
    {
        Sync(isInstant: true);
    }

    private void HandleExplorationUpdated(int zoneId, float progress, FogState fogState)
    {
        if (zoneId == _zoneId)
        {
            Sync(isInstant: false);
        }
    }

    #endregion ===== 이벤트 =====

    #region ===== 상태 맞추기 =====

    /// <summary> YSW : 구역 개방 여부와 탐사도를 읽어 목표 불투명도를 정한다 </summary>
    private void Sync(bool isInstant)
    {
        bool isOpened = Managers.Zone != null && Managers.Zone.IsOpened(_zoneId);
        bool isClearing = isOpened && !_isCleared && !isInstant;

        _isCleared = isOpened;
        _targetOpacity = isOpened ? 0f : GetOpacity(GetProgress());
        SetAmbientParticles(!isOpened);

        // 개방할 때는 남은 안개가 얼마든 _clearDuration 동안 다 걷힌다
        // 걷히는 중에 탐사 쪽 알림이 또 와도 속도를 바꾸지 않는다
        if (isClearing)
        {
            _fadeSpeed = _opacity / _clearDuration;
            _delayLeft = _clearDelay;
            PlayClearEffect();
        }
        else if (!isOpened)
        {
            _fadeSpeed = 1f / _fadeDuration;
            _delayLeft = 0f;
        }

        if (isInstant)
        {
            _opacity = _targetOpacity;
        }

        ApplyOpacity();
    }

    /// <summary> YSW : 탐사도(0~1)에 맞는 불투명도. 100%여도 반쯤 남고 개방할 때 다 걷힌다 </summary>
    public float GetOpacity(float progress)
    {
        return 1f - Mathf.Clamp01(progress) * _clearRatioAtFullProgress;
    }

    private float GetProgress()
    {
        return _exploration != null ? _exploration.GetProgress(_zoneId) : 0f;
    }

    private void PlayClearEffect()
    {
        if (_clearEffect != null)
        {
            _clearEffect.Play(true);
        }
    }

    private void SetAmbientParticles(bool isPlaying)
    {
        if (_ambientParticles == null)
        {
            return;
        }

        foreach (ParticleSystem particle in _ambientParticles)
        {
            if (particle == null)
            {
                continue;
            }

            if (isPlaying && !particle.isPlaying)
            {
                particle.Play(true);
            }
            else if (!isPlaying && particle.isPlaying)
            {
                // 떠 있던 입자는 자연스럽게 사라지게 둔다
                particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    #endregion ===== 상태 맞추기 =====

    #region ===== 안개 판 색 =====

    /// <summary> YSW : 판마다 머티리얼의 원래 색을 기억한다. 알파는 이 값에 곱한다 </summary>
    private void CachePlateColors()
    {
        _block = new MaterialPropertyBlock();
        int count = _plates?.Length ?? 0;
        _colorIds = new int[count];
        _baseColors = new Color[count];

        for (int i = 0; i < count; i++)
        {
            Renderer plate = _plates[i];
            Material material = plate != null ? plate.sharedMaterial : null;
            if (material == null)
            {
                CPrint.Warning($"[ZoneFog] {_zoneId}구역 안개 판 {i}번에 머티리얼이 없습니다.");
                _colorIds[i] = -1;
                continue;
            }

            if (material.HasProperty(BaseColorId))
            {
                _colorIds[i] = BaseColorId;
            }
            else if (material.HasProperty(ColorId))
            {
                _colorIds[i] = ColorId;
            }
            else
            {
                CPrint.Warning($"[ZoneFog] {_zoneId}구역 안개 판 {i}번 머티리얼에 색 속성이 없습니다: {material.name}");
                _colorIds[i] = -1;
                continue;
            }

            _baseColors[i] = material.GetColor(_colorIds[i]);
        }
    }

    private void ApplyOpacity()
    {
        if (_plates == null)
        {
            return;
        }

        bool isVisible = _opacity > 0.001f;
        for (int i = 0; i < _plates.Length; i++)
        {
            Renderer plate = _plates[i];
            if (plate == null || _colorIds[i] < 0)
            {
                continue;
            }

            plate.enabled = isVisible;
            if (!isVisible)
            {
                continue;
            }

            Color color = _baseColors[i];
            color.a *= _opacity;
            plate.GetPropertyBlock(_block);
            _block.SetColor(_colorIds[i], color);
            plate.SetPropertyBlock(_block);
        }
    }

    #endregion ===== 안개 판 색 =====
}
