using UnityEngine;
using UnityEngine.EventSystems;

/// <summary> CDX : 마우스 오른쪽 버튼으로 가리킨 바닥 또는 시설의 접근 지점을 찾는다 </summary>
public sealed class PlayerMoveInput
{
    private const int RightMouseButton = 1;
    private const float HoldSampleInterval = 0.05f;

    private Camera _camera;
    private Collider _lastCollider;
    private PlayerMoveTarget _moveTarget;
    private float _nextSampleTime;

    /// <summary> CDX : 플레이 중 UI 밖에서 누른 우클릭을 월드 좌표로 변환한다 </summary>
    public bool TryGetMoveTarget(out Vector3 targetPosition, out bool isNewPress)
    {
        targetPosition = default;
        isNewPress = Input.GetMouseButtonDown(RightMouseButton);
        if (Time.timeScale <= 0f || !Input.GetMouseButton(RightMouseButton))
        {
            return false;
        }

        if (!isNewPress && Time.unscaledTime < _nextSampleTime)
        {
            return false;
        }

        _nextSampleTime = Time.unscaledTime + HoldSampleInterval;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return false;
        }

        if (_camera == null || !_camera.isActiveAndEnabled)
        {
            _camera = Camera.main;
        }

        if (_camera == null)
        {
            return false;
        }

        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
        return TryResolveTarget(ray, out targetPosition);
    }

    /// <summary> CDX : 첫 충돌 대상에서 시설 접근 지점이나 바닥 좌표를 구한다 </summary>
    public bool TryResolveTarget(Ray ray, out Vector3 targetPosition)
    {
        targetPosition = default;
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        if (_lastCollider != hit.collider)
        {
            _lastCollider = hit.collider;
            _moveTarget = hit.collider.GetComponentInParent<PlayerMoveTarget>();
        }

        if (_moveTarget != null)
        {
            return _moveTarget.TryGetApproachPosition(out targetPosition);
        }

        if (hit.collider.gameObject.layer != LayerKey.Idx.Ground)
        {
            return false;
        }

        targetPosition = hit.point;
        return true;
    }
}
