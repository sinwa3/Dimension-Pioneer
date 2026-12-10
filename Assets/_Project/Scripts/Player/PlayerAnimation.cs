using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 이동 속도와 채집 상태를 플레이어 모델의 애니메이션에 반영한다 </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent), typeof(PlayerGathering))]
public sealed class PlayerAnimation : MonoBehaviour
{
    private static readonly int Speed = Animator.StringToHash(AnimatorKey.Parameter.Speed);
    private static readonly int IsWork = Animator.StringToHash(AnimatorKey.Parameter.IsWork);
    private Animator _animator;
    private NavMeshAgent _agent;
    private PlayerGathering _gathering;

    /// <summary> CDX : 모델과 플레이어의 실제 행동을 제공하는 컴포넌트를 연결한다 </summary>
    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        _agent = GetComponent<NavMeshAgent>();
        _gathering = GetComponent<PlayerGathering>();
    }

    /// <summary> CDX : 경로를 따라 움직이는 중에는 보행을 우선한다 </summary>
    private void LateUpdate()
    {
        Vector3 velocity = _agent.velocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        _animator.SetFloat(Speed, speed);
        _animator.SetBool(IsWork, speed < 0.1f && _gathering.IsGathering);
    }
}
