using UnityEngine;

/// <summary> CDX : 휠과 상호작용 접촉에 맞춰 사령관을 쿼터뷰로 추적한다 </summary>
[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public sealed class PlayerQuarterViewCamera : MonoBehaviour
{
    private static readonly Quaternion ViewRotation = Quaternion.Euler(35f, 45f, 0f);

    private const float MinWheelDistance = 2f;
    private const float MaxWheelDistance = 60f;
    private const float WheelStepRatio = 1.15f;
    private const float ZoomResponse = 8f;

    [SerializeField, Range(MinWheelDistance, MaxWheelDistance), Tooltip("플레이어 중심에서 카메라까지의 기본 거리")]
    private float _distance = 5.0f;

    [SerializeField, Range(0.2f, 0.95f), Tooltip("상호작용 대상 접촉 시 유지할 기본 거리의 비율")]
    private float _contactDistanceRatio = 0.65f;

    private Transform _player;
    private BoxCollider _playerBody;
    private PlayerInteractionContact _contact;
    private float _currentDistance;

    /// <summary> CDX : 첫 화면을 그리기 전에 추적 대상을 찾는다 </summary>
    private void Start()
    {
        InitializeTarget();
        UpdateCameraPose();
    }

    /// <summary> CDX : 플레이어가 이동한 뒤 카메라 위치를 맞춘다 </summary>
    private void LateUpdate()
    {
        UpdateZoom();
        UpdateCameraPose();
    }

    /// <summary> CDX : Player 태그로 추적 대상을 찾아 캐싱한다 </summary>
    private void InitializeTarget()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(TagKey.Player);
        if (playerObject == null)
        {
            CPrint.Error("[PlayerQuarterViewCamera] Player 태그의 오브젝트를 찾을 수 없습니다.");
            enabled = false;
            return;
        }

        _player = playerObject.transform;
        _playerBody = playerObject.GetComponent<BoxCollider>();
        _contact = playerObject.GetComponent<PlayerInteractionContact>();
        _currentDistance = _distance;
    }

    /// <summary> CDX : 휠로 정한 거리에 접촉 연출을 적용하고 부드럽게 전환한다 </summary>
    private void UpdateZoom()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0f)
        {
            InputManager input = Managers.Input;
            if (input != null && input.CanReceivePlayer && !input.IsPointerOverUI)
            {
                _distance = Mathf.Clamp(_distance * Mathf.Pow(WheelStepRatio, -scroll),
                    MinWheelDistance, MaxWheelDistance);
            }
        }

        bool isTouching = _contact != null && _contact.IsTouchingInteractable();
        float targetDistance = isTouching ? _distance * _contactDistanceRatio : _distance;
        float blend = 1f - Mathf.Exp(-ZoomResponse * Time.deltaTime);
        _currentDistance = Mathf.Lerp(_currentDistance, targetDistance, blend);
    }

    /// <summary> CDX : 플레이어를 화면 중앙에 두고 쿼터뷰 거리를 적용한다 </summary>
    private void UpdateCameraPose()
    {
        if (_player == null)
        {
            return;
        }

        Vector3 focus = _playerBody != null ? _player.TransformPoint(_playerBody.center) : _player.position;
        Vector3 position = focus - ViewRotation * Vector3.forward * _currentDistance;
        transform.SetPositionAndRotation(position, ViewRotation);
    }
}
