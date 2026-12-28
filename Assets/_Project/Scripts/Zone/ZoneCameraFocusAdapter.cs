using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary> KMJ: 구역 개방 컷신의 개별 카메라 샷(지점, 거리, 이동/대기 시간) 데이터 </summary>
[Serializable]
public sealed class CameraCutsceneShot
{
    [Tooltip("카메라가 바라볼 빈 오브젝트 Transform (A, B, C 등)")]
    public Transform TargetPoint;

    [Tooltip("이 지점을 비출 때의 카메라 거리 (작을수록 클로즈업, 클수록 와이드 샷)")]
    public float Distance = 8.0f;

    [Tooltip("이전 위치에서 이 지점까지 이동하는 시간(초)")]
    public float MoveDuration = 1.0f;

    [Tooltip("도착한 뒤 잠깐 멈춰서 보여주는 시간(초)")]
    public float HoldDuration = 0.4f;
}

/// <summary> KMJ: PlayerQuarterViewCamera와 연동해 FX-01/FX-02를 처리하는 어댑터 </summary>
[DisallowMultipleComponent]
public class ZoneCameraFocusAdapter : MonoBehaviour
{
    #region ===== 이벤트 =====
    /// <summary> KMJ: 구역 개방에 따라 카메라 후퇴 단계가 증가했을 때 발행 </summary>
    public event Action<int> OnCameraZoomStepChanged;
    #endregion

    #region ===== 인스펙터 설정 =====
    [Header("카메라 및 사령관 참조")]
    [Tooltip("비워두면 같은 오브젝트 또는 Camera.main에서 자동으로 찾습니다")]
    [SerializeField] private PlayerQuarterViewCamera _quarterViewCamera;

    [Tooltip("복귀할 사령관 Transform (비워두면 TagKey.Player로 자동 탐색)")]
    [SerializeField] private Transform _playerTransform;

    [Header("FX-02 쿼터뷰 후퇴(줌아웃) 설정")]
    [Tooltip("구역 1개 개방 시마다 추가되는 카메라 거리")]
    [SerializeField] private float _zoomOutStepDistance = 2.5f;

    [Tooltip("최대 후퇴 가능 단계 수")]
    [SerializeField] private int _maxZoomOutSteps = 5;
    #endregion

    #region ===== 상수 및 필드 =====
    private static readonly Quaternion ViewRotation = Quaternion.Euler(35f, 45f, 0f);
    private const float MinCameraDistance = 2f;
    private const float MaxCameraDistance = 60f;
    private const float FallbackDistance = 5.0f;

    private static readonly FieldInfo DistanceField = typeof(PlayerQuarterViewCamera).GetField("_distance", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo CurrentDistanceField = typeof(PlayerQuarterViewCamera).GetField("_currentDistance", BindingFlags.Instance | BindingFlags.NonPublic);

    private BoxCollider _playerBody;
    private Quaternion _returnRotation = ViewRotation;
    private int _currentZoomStep;
    private bool _isFocusing;
    private Coroutine _moveCoroutine;
    #endregion

    #region ===== 프로퍼티 =====
    /// <summary> KMJ: 현재 구역 개방 연출 포커스 중인지 여부 </summary>
    public bool IsFocusing => _isFocusing;
    #endregion

    #region ===== 유니티 생명주기 =====
    private void Awake()
    {
        ResolveReferences();
    }

    private void OnDestroy()
    {
        StopMoveCoroutine();
    }
    #endregion

    #region ===== 연출 제어 메서드 =====
    /// <summary> KMJ: A -> B -> C 등 지정된 여러 지점을 순서대로 비추는 멀티 포인트 컷신 재생 및 FX-02 거리 확장 </summary>
    public void PlayCutsceneShots(List<CameraCutsceneShot> shots)
    {
        ResolveReferences();
        if (_quarterViewCamera == null)
        {
            CPrint.Warning("[ZoneCameraFocusAdapter] PlayerQuarterViewCamera를 찾지 못했습니다.");
            return;
        }

        if (shots == null || shots.Count == 0)
        {
            CPrint.Warning("[ZoneCameraFocusAdapter] 재생할 컷신 샷(A, B, C)이 비어 있습니다.");
            return;
        }

        StopMoveCoroutine();
        _isFocusing = true;

        // 1. LateUpdate 추적 일시 중지
        _quarterViewCamera.enabled = false;

        // 2. FX-02: 구역 개방 시마다 기본 거리를 한 단계 뒤로 물려 둠 (복귀 시 적용)
        if (_currentZoomStep < _maxZoomOutSteps)
        {
            _currentZoomStep++;
            ExpandQuarterViewDistance(_zoomOutStepDistance);
            OnCameraZoomStepChanged?.Invoke(_currentZoomStep);
        }

        // GYH : 돌려 둔 방향으로 되돌아가게 기억
        _returnRotation = _quarterViewCamera.transform.rotation;
        _moveCoroutine = StartCoroutine(CoPlayShots(shots));

        CPrint.Log($"[ZoneCameraFocusAdapter] 멀티 컷신 시작 (샷 개수: {shots.Count}, FX-02 단계: {_currentZoomStep})");
    }

    /// <summary> KMJ: 연출 종료 직전 사령관 위치(갱신된 FX-02 거리)로 카메라 복귀 후 추적 재개 </summary>
    public void ReturnToPlayer(float duration)
    {
        ResolveReferences();
        if (_quarterViewCamera == null)
        {
            _isFocusing = false;
            return;
        }

        StopMoveCoroutine();

        if (_playerTransform == null)
        {
            HandleReturnCompleted();
            return;
        }

        _moveCoroutine = StartCoroutine(CoReturnToPlayer(duration));
    }
    #endregion

    #region ===== 코루틴 이동 보간 =====
    /// <summary> KMJ: 샷 리스트를 순회하며 각 지점으로 부드럽게 이동 후 대기 </summary>
    private IEnumerator CoReturnToPlayer(float duration)
    {
        Transform camTransform = _quarterViewCamera.transform;
        Vector3 startPos = camTransform.position;
        float safeDuration = Mathf.Max(0.05f, duration);
        Quaternion startRotation = camTransform.rotation;
        float targetDistance = GetQuarterViewDistance();
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);

            // 매 프레임 사령관의 실시간 위치 계산 (이동 중 복귀해도 스냅 없음)
            Vector3 focus = _playerBody != null
                ? _playerTransform.TransformPoint(_playerBody.center)
                : _playerTransform.position;
            Vector3 destination = focus - (_returnRotation * Vector3.forward * targetDistance);

            camTransform.position = Vector3.LerpUnclamped(startPos, destination, EaseInOutCubic(t));
            camTransform.rotation = Quaternion.Slerp(startRotation, _returnRotation, EaseInOutCubic(t));
            yield return null;
        }

        // 복귀 완료 직전 최종 거리 동기화 후 추적 재개
        if (CurrentDistanceField != null)
        {
            CurrentDistanceField.SetValue(_quarterViewCamera, targetDistance);
        }

        _moveCoroutine = null;
        HandleReturnCompleted();
    }

    /// <summary> KMJ: 샷 리스트를 순회하며 각 지점으로 부드럽게 이동 후 대기 </summary>
    private IEnumerator CoPlayShots(List<CameraCutsceneShot> shots)
    {
        Transform camTransform = _quarterViewCamera.transform;

        for (int i = 0; i < shots.Count; i++)
        {
            CameraCutsceneShot shot = shots[i];
            if (shot == null || shot.TargetPoint == null)
            {
                continue;
            }

            Vector3 destination = shot.TargetPoint.position - (ViewRotation * Vector3.forward * shot.Distance);
            Vector3 startPos = camTransform.position;
            Quaternion startRotation = camTransform.rotation;
            float moveDuration = Mathf.Max(0.05f, shot.MoveDuration);
            float elapsed = 0f;

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / moveDuration);
                camTransform.position = Vector3.LerpUnclamped(startPos, destination, EaseInOutCubic(t));
                camTransform.rotation = Quaternion.Slerp(startRotation, ViewRotation, EaseInOutCubic(t));
                yield return null;
            }

            camTransform.position = destination;
            camTransform.rotation = ViewRotation;

            if (shot.HoldDuration > 0f)
            {
                float holdElapsed = 0f;
                while (holdElapsed < shot.HoldDuration)
                {
                    holdElapsed += Time.deltaTime;
                    yield return null;
                }
            }
        }

        _moveCoroutine = null;
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f
            ? 4f * t * t * t
            : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
    #endregion

    #region ===== 내부 헬퍼 =====
    private float GetQuarterViewDistance()
    {
        if (_quarterViewCamera != null && DistanceField != null)
        {
            object value = DistanceField.GetValue(_quarterViewCamera);
            if (value is float distance)
            {
                return distance;
            }
        }

        return FallbackDistance;
    }

    private void ExpandQuarterViewDistance(float addAmount)
    {
        if (_quarterViewCamera == null || DistanceField == null)
        {
            return;
        }

        float current = GetQuarterViewDistance();
        float next = Mathf.Clamp(current + addAmount, MinCameraDistance, MaxCameraDistance);
        DistanceField.SetValue(_quarterViewCamera, next);

        if (CurrentDistanceField != null)
        {
            CurrentDistanceField.SetValue(_quarterViewCamera, next);
        }
    }

    private void HandleReturnCompleted()
    {
        _isFocusing = false;
        if (_quarterViewCamera != null)
        {
            _quarterViewCamera.enabled = true;
        }

        CPrint.Log("[ZoneCameraFocusAdapter] 사령관 카메라 추적 재개");
    }

    private void ResolveReferences()
    {
        if (_quarterViewCamera == null)
        {
            _quarterViewCamera = GetComponent<PlayerQuarterViewCamera>();
            if (_quarterViewCamera == null && Camera.main != null)
            {
                _quarterViewCamera = Camera.main.GetComponent<PlayerQuarterViewCamera>();
            }
        }

        if (_playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(TagKey.Player);
            if (playerObj != null)
            {
                _playerTransform = playerObj.transform;
                _playerBody = playerObj.GetComponent<BoxCollider>();
            }
        }
    }

    private void StopMoveCoroutine()
    {
        if (_moveCoroutine != null)
        {
            StopCoroutine(_moveCoroutine);
            _moveCoroutine = null;
        }
    }
    #endregion
}
