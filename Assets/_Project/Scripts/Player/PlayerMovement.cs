using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 우클릭 목적지까지 사령관을 이동시킨다 </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class PlayerMovement : MonoBehaviour
{
    private const float NavMeshSnapDistance = 3f;
    private const float TargetChangeDistance = 0.1f;
    private const float NodeEdgeClearance = 0.12f;

    private NavMeshAgent _agent;
    private NavMeshPath _movePath;
    private PlayerMoveInput _moveInput;
    private Vector3? _lastTarget;

    // 경계 보정 전의 접근 지점으로 이동 중인 노드를 식별한다.
    public Vector3? RequestedTarget => _lastTarget;
    public PlayerMoveTarget InteractionTarget { get; private set; }
    public event System.Action OnDestinationChanged;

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

        if (TryMoveTo(target)) InteractionTarget = _moveInput.SelectedTarget;
    }

    /// <summary> CDX : 목적지까지 완전한 경로가 있으면 사령관에게 적용한다 </summary>
    public bool TryMoveTo(Vector3 targetPosition)
    {
        InteractionTarget = null;
        OnDestinationChanged?.Invoke();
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

        if (!TryBuildNodePath(targetPosition, hit.position, filter) && !TryBuildPath(hit.position))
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

    /// <summary> CDX : 채집 지점만 경계 안쪽으로 보정하고 같은 노드를 채집할 수 있는지 확인한다 </summary>
    private bool TryBuildNodePath(Vector3 target, Vector3 sampled, NavMeshQueryFilter filter)
    {
        if (!TryGetComponent(out PlayerGathering gathering)) return false;
        GatheringNode node = gathering.FindNearestNode(target);
        if (node == null || !node.TryGetComponent(out PlayerMoveTarget moveTarget) ||
            !moveTarget.TryGetApproachPosition(out Vector3 point) || point != target)
            return false;

        if (!NavMesh.FindClosestEdge(sampled, out NavMeshHit edge, filter) || edge.distance >= NodeEdgeClearance)
            return false;

        if (TryNodeCandidate(edge.position + edge.normal * NodeEdgeClearance, filter, gathering, node))
            return true;

        // 모서리에서는 한쪽 경계를 피한 위치가 다른 경계에 걸릴 수 있다.
        for (int i = 0; i < 8; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            if (TryNodeCandidate(sampled + direction * (NodeEdgeClearance * 1.5f), filter, gathering, node))
                return true;
        }
        return false;
    }

    private bool TryNodeCandidate(Vector3 candidate, NavMeshQueryFilter filter, PlayerGathering gathering, GatheringNode node)
    {
        if (!NavMesh.SamplePosition(candidate, out NavMeshHit safe, NodeEdgeClearance, filter) ||
            !NavMesh.FindClosestEdge(safe.position, out NavMeshHit boundary, filter) ||
            boundary.distance < NodeEdgeClearance - 0.001f ||
            gathering.FindNearestNode(safe.position) != node)
            return false;

        return TryBuildPath(safe.position);
    }

    private bool TryBuildPath(Vector3 destination)
    {
        return _agent.CalculatePath(destination, _movePath) && _movePath.status == NavMeshPathStatus.PathComplete;
    }
}
