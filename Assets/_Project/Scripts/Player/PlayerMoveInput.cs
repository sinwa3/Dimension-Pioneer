using UnityEngine;

/// <summary> CDX : 마우스 오른쪽 버튼으로 가리킨 바닥 또는 시설의 접근 지점을 찾는다 </summary>
public sealed class PlayerMoveInput
{
    private const float HoldSampleInterval = 0.05f;

    private Collider _lastCollider;
    private PlayerMoveTarget _moveTarget;
    private float _nextSampleTime;
    private bool _isTrackingPress;

    /// <summary> CDX : 플레이 중 UI 밖에서 누른 우클릭을 월드 좌표로 변환한다 </summary>
    public bool TryGetMoveTarget(out Vector3 targetPosition, out bool isNewPress)
    {
        targetPosition = default;
        InputManager input = Managers.Input;
        isNewPress = false;
        if (Time.timeScale <= 0f || input == null || !input.CanReceivePlayer || !input.WorldHold_Right)
        {
            _isTrackingPress = false;
            return false;
        }

        isNewPress = input.WorldDown_Right;
        if (isNewPress)
        {
            _isTrackingPress = true;
        }

        // 정지 중 시작했거나 중간에 차단된 누르기는 새 우클릭까지 무시한다.
        if (!_isTrackingPress)
        {
            return false;
        }

        if (!isNewPress && Time.unscaledTime < _nextSampleTime)
        {
            return false;
        }

        _nextSampleTime = Time.unscaledTime + HoldSampleInterval;
        if (!isNewPress && input.IsPointerOverUI)
        {
            return false;
        }

        if (!input.TryRaycast(Physics.DefaultRaycastLayers, out RaycastHit hit))
        {
            return false;
        }

        return TryResolveTarget(hit, out targetPosition);
    }

    /// <summary> CDX : 첫 충돌 대상에서 시설 접근 지점이나 바닥 좌표를 구한다 </summary>
    public bool TryResolveTarget(Ray ray, out Vector3 targetPosition)
    {
        targetPosition = default;
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return TryResolveTarget(hit, out targetPosition);
    }

    /// <summary> CDX : 충돌한 대상의 이동 목적지를 판정한다 </summary>
    private bool TryResolveTarget(RaycastHit hit, out Vector3 targetPosition)
    {
        targetPosition = default;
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
