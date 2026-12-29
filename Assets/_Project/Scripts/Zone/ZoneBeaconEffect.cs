using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary> YSW : 비콘이 가동되면 빛기둥을 솟게 하고 개척 완료를 알린다 (FX-05) </summary>
// 비콘 상태는 Managers.Zone에서 바로 읽어서, ZoneBeacon과 Start 순서가 어떻든 맞는다
[DisallowMultipleComponent]
public sealed class ZoneBeaconEffect : MonoBehaviour
{
    #region ===== 인스펙터 설정 =====

    [Header("빛기둥")]
    [SerializeField, Tooltip("솟아오를 빛기둥. 바닥이 피벗이어야 위로 자란다. 처음에는 꺼 둔다")]
    private Transform _pillar;

    [SerializeField, Min(0.01f), Tooltip("빛기둥이 다 솟는 데 걸리는 시간(초)")]
    private float _riseDuration = 1.5f;

    [SerializeField, Min(0f), Tooltip("가동 뒤 빛기둥이 숨 쉬듯 굵어졌다 가늘어지는 정도. 0이면 멈춰 있다")]
    private float _pulseAmount = 0.06f;

    [SerializeField, Min(0f), Tooltip("숨 쉬는 빠르기")]
    private float _pulseSpeed = 2f;

    [Header("빛과 파티클")]
    [SerializeField, Tooltip("빛기둥과 함께 밝아지는 빛 (선택). 인스펙터의 Intensity가 다 켜졌을 때의 밝기다")]
    private Light _light;

    [SerializeField, Tooltip("가동하는 순간 한 번 터지는 파티클 (선택)")]
    private ParticleSystem _burst;

    [SerializeField, Tooltip("가동한 뒤 계속 도는 파티클 (선택)")]
    private ParticleSystem[] _loopParticles;

    [Header("개척 완료 표시")]
    [SerializeField, Min(0f), Tooltip("빛기둥이 다 솟은 뒤 완료 창을 띄우기까지 기다리는 시간(초)")]
    private float _messageDelay = 0.6f;

    [SerializeField, Tooltip("완료 창 제목")]
    private string _completeTitle = "개척 완료";

    [SerializeField, TextArea, Tooltip("완료 창 내용. 채집과 납품은 계속할 수 있다")]
    private string _completeMessage = "비콘이 가동되었습니다.\n모든 구역의 개척을 마쳤습니다. 채집과 납품은 계속할 수 있습니다.";

    #endregion ===== 인스펙터 설정 =====

    #region ===== 필드 =====

    private ZoneManager _zone;
    private Vector3 _pillarScale = Vector3.one;
    private float _lightIntensity;
    private float _pulseTime;
    private bool _isLit;
    private bool _isRising;
    private CancellationTokenSource _sequenceCts;

    #endregion ===== 필드 =====

    #region ===== 유니티 생명주기 =====

    private void Awake()
    {
        InitializeTargets();
    }

    private void Start()
    {
        SubscribeEvents();
        SyncInstant();
    }

    private void Update()
    {
        UpdatePulse();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        CancelSequence();
    }

    #endregion ===== 유니티 생명주기 =====

    #region ===== 이벤트 =====

    private void SubscribeEvents()
    {
        _zone = Managers.Zone;

        if (_zone == null)
        {
            CPrint.Error("[ZoneBeaconEffect] Managers.Zone이 없어 비콘 연출을 맞출 수 없습니다.");
            return;
        }

        _zone.OnBeaconActivated += HandleBeaconActivated;
        _zone.OnStateLoaded += HandleStateLoaded;
    }

    private void UnsubscribeEvents()
    {
        // 매니저를 새로 만들지 않게 구독할 때 잡아 둔 것으로 푼다
        if (_zone == null)
        {
            return;
        }

        _zone.OnBeaconActivated -= HandleBeaconActivated;
        _zone.OnStateLoaded -= HandleStateLoaded;
        _zone = null;
    }

    /// <summary> YSW : 플레이 중에 비콘이 켜지면 연출을 처음부터 튼다 </summary>
    private void HandleBeaconActivated()
    {
        CancelSequence();
        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.BeaconOn);
        _sequenceCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
        PlayActivationAsync(_sequenceCts.Token).Forget();
    }

    /// <summary> YSW : 불러오기나 새 게임으로 상태가 바뀌면 연출 없이 맞춘다 </summary>
    private void HandleStateLoaded()
    {
        SyncInstant();
    }

    #endregion ===== 이벤트 =====

    #region ===== 연출 =====

    /// <summary> YSW : 파티클이 터지고, 빛기둥이 솟으며 밝아진 뒤, 개척 완료 창을 띄운다 </summary>
    private async UniTask PlayActivationAsync(CancellationToken token)
    {
        // 1. 시작 모습
        _isRising = true;
        _isLit = false;
        SetPillar(true, 0f);
        SetLight(0f);
        SetLoopParticles(true);

        if (_burst != null)
        {
            _burst.Play(true);
        }

        // 2. 빛기둥이 솟는다
        float elapsed = 0f;

        while (elapsed < _riseDuration)
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
            elapsed += Time.deltaTime;

            float progress = EaseOutBack(Mathf.Clamp01(elapsed / _riseDuration));
            SetPillar(true, progress);
            SetLight(Mathf.Clamp01(elapsed / _riseDuration));
        }

        SetPillar(true, 1f);
        SetLight(1f);
        _isRising = false;
        _isLit = true;
        _pulseTime = 0f;

        // 3. 개척 완료 표시
        await UniTask.Delay((int)(_messageDelay * 1000f), cancellationToken: token);
        ShowCompleteMessage();
    }

    /// <summary> YSW : 지금 비콘 상태에 맞춰 연출 없이 바로 끝 모습이나 꺼진 모습으로 둔다 </summary>
    private void SyncInstant()
    {
        CancelSequence();

        bool isActivated = _zone != null && _zone.IsBeaconActivated;
        _isRising = false;
        _isLit = isActivated;
        _pulseTime = 0f;

        SetPillar(isActivated, 1f);
        SetLight(isActivated ? 1f : 0f);
        SetLoopParticles(isActivated);
    }

    private void ShowCompleteMessage()
    {
        AlertPopup alert = Managers.UI?.OpenPopup<AlertPopup>();

        // 다른 창이 떠 있어 열지 못하면 한 줄 알림으로 대신한다
        if (alert == null)
        {
            Managers.UI?.OpenToastMessage(_completeTitle);
            return;
        }

        alert.Set(_completeTitle, _completeMessage);
    }

    /// <summary> YSW : 다 솟은 빛기둥을 숨 쉬듯 굵어졌다 가늘어지게 한다 </summary>
    private void UpdatePulse()
    {
        if (!_isLit || _isRising || _pillar == null || _pulseAmount <= 0f)
        {
            return;
        }

        _pulseTime += Time.deltaTime;
        float wave = 1f + Mathf.Sin(_pulseTime * _pulseSpeed * Mathf.PI * 2f) * _pulseAmount;
        _pillar.localScale = new Vector3(_pillarScale.x * wave, _pillarScale.y, _pillarScale.z * wave);
    }

    private void CancelSequence()
    {
        if (_sequenceCts == null)
        {
            return;
        }

        _sequenceCts.Cancel();
        _sequenceCts.Dispose();
        _sequenceCts = null;
    }

    #endregion ===== 연출 =====

    #region ===== 대상 =====

    /// <summary> YSW : 인스펙터에 놓인 빛기둥 크기와 빛 밝기를 다 켜졌을 때의 값으로 기억한다 </summary>
    private void InitializeTargets()
    {
        if (_pillar != null)
        {
            _pillarScale = _pillar.localScale;
        }

        if (_light != null)
        {
            _lightIntensity = _light.intensity;
        }

        if (_pillar == null && _light == null && _burst == null)
        {
            CPrint.Warning($"[ZoneBeaconEffect] 빛기둥, 빛, 파티클이 하나도 연결되지 않았습니다. [{name}]");
        }
    }

    /// <summary> YSW : 빛기둥을 켜고 높이를 progress(0~1)만큼 키운다. 넘치는 값은 솟는 반동이다 </summary>
    private void SetPillar(bool isActive, float progress)
    {
        if (_pillar == null)
        {
            return;
        }

        if (_pillar.gameObject.activeSelf != isActive)
        {
            _pillar.gameObject.SetActive(isActive);
        }

        float width = Mathf.Clamp01(progress * 2f);
        _pillar.localScale = new Vector3(_pillarScale.x * width, _pillarScale.y * Mathf.Max(0f, progress), _pillarScale.z * width);
    }

    private void SetLight(float ratio)
    {
        if (_light == null)
        {
            return;
        }

        _light.enabled = ratio > 0f;
        _light.intensity = _lightIntensity * ratio;
    }

    private void SetLoopParticles(bool isPlaying)
    {
        if (_loopParticles == null)
        {
            return;
        }

        foreach (ParticleSystem particle in _loopParticles)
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
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    /// <summary> YSW : 끝에서 살짝 넘쳤다 돌아오는 곡선. 빛기둥이 솟는 느낌을 준다 </summary>
    private static float EaseOutBack(float t)
    {
        const float Overshoot = 1.2f;
        float shifted = t - 1f;
        return 1f + (Overshoot + 1f) * shifted * shifted * shifted + Overshoot * shifted * shifted;
    }

    #endregion ===== 대상 =====
}
