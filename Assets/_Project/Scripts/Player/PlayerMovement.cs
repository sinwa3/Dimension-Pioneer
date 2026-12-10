using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 우클릭 목적지까지 사령관을 이동시킨다 </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class PlayerMovement : MonoBehaviour
{
    private const float NavMeshSnapDistance = 0.25f;
    private const float TargetChangeDistance = 0.1f;

    private NavMeshAgent _agent;
    private NavMeshPath _movePath;
    private PlayerMoveInput _moveInput;
    private Vector3? _lastTarget;

    /// <summary> CDX : 이동에 필요한 참조와 기본 속도를 설정한다 </summary>
    private void Awake()
    {
        InitializeMovement();
    }

    /// <summary> CDX : 사령관의 이동 입력을 처리한다 </summary>
    private void Update()
    {
        UpdateMoveInput();
        FaceMovementDirection();
    }

    /// <summary> CDX : 경로의 현재 진행 방향으로 플레이어의 수평 회전을 맞춘다 </summary>
    private void FaceMovementDirection()
    {
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
        {
            return;
        }

        Vector3 direction = Vector3.ProjectOnPlane(_agent.desiredVelocity, Vector3.up);
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }

    /// <summary> CDX : 이동 컴포넌트를 캐싱하고 테이블의 속도를 적용한다 </summary>
    private void InitializeMovement()
    {
        _agent = GetComponent<NavMeshAgent>();
        _agent.updateRotation = false;
        _movePath = new NavMeshPath();
        _moveInput = new PlayerMoveInput();

        CommanderMovementData data = Managers.Table.CommanderMovement.Get(CommanderMovementTable.DefaultId);
        if (data == null || !(data.MoveSpeed > 0f) || float.IsInfinity(data.MoveSpeed))
        {
            CPrint.Error("[PlayerMovement] 사령관 이동 속도를 읽을 수 없습니다.");
            enabled = false;
            return;
        }

        _baseSpeed = data.MoveSpeed;
        _upgrades = GetComponent<CommanderUpgrades>();
        if (_upgrades != null) _upgrades.Changed += ApplySpeed;
        _agent.speed = _baseSpeed;
    }

    private CommanderUpgrades _upgrades;
    private float _baseSpeed;

    private void ApplySpeed()
    {
        _agent.speed = _baseSpeed * (1f + _upgrades.Bonus(CommanderStat.MoveSpeed));
    }

    private void OnDestroy()
    {
        if (_upgrades != null) _upgrades.Changed -= ApplySpeed;
    }

    /// <summary> CDX : 새 우클릭이나 누르고 있는 동안 달라진 목적지를 적용한다 </summary>
    private void UpdateMoveInput()
    {
        if (!_moveInput.TryGetMoveTarget(out Vector3 target, out bool isNewPress))
        {
            return;
        }

        if (!isNewPress && _lastTarget.HasValue && (target - _lastTarget.Value).sqrMagnitude < TargetChangeDistance * TargetChangeDistance)
        {
            return;
        }

        TryMoveTo(target);
    }

    /// <summary> CDX : 목적지까지 완전한 경로가 있으면 사령관에게 적용한다 </summary>
    public bool TryMoveTo(Vector3 targetPosition)
    {
        if (!isActiveAndEnabled || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
        {
            return false;
        }

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _agent.agentTypeID,
            areaMask = _agent.areaMask
        };

        if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, NavMeshSnapDistance, filter))
        {
            return false;
        }

        if (!_agent.CalculatePath(hit.position, _movePath) || _movePath.status != NavMeshPathStatus.PathComplete)
        {
            return false;
        }

        if (!_agent.SetPath(_movePath))
        {
            return false;
        }

        _lastTarget = targetPosition;
        return true;
    }
}
