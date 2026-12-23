using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum ECrewType
{
    Gatherer,
    Explorer
}

// 새로운 대원에게 NavMeshAgent 컴포넌트 붙이기

public class CrewMover : MonoBehaviour
{
    #region 인스펙터
    [Header("탐사대원 손전등")]
    [SerializeField] private GameObject _flashLight;

    #endregion


    // 내부 변수
    private NavMeshAgent _agent;
    private Animator _animator;

    // 프로퍼티
    public bool IsArrived => !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance;

    // 작업 애니메이션 출력용 함수 프로퍼티로 개방
    public void SetWork(bool isWork) => _animator.SetBool(AnimatorKey.Parameter.IsWork, isWork);

    public void SetReport(bool isReport) => _animator.SetBool(AnimatorKey.Parameter.IsReport, isReport);

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponentInChildren<Animator>();

        if (_agent == null)
        {
            CPrint.Error("[CrewMover]NavMeshAgent 컴포넌트가 비어있다. 캐릭터 컴포넌트 확인");
        }

        if (_animator == null)
        {
            CPrint.Error("[CrewMover]animator가 비어있다. 인스펙터 확인");
        }
    }

    void Update()
    {
        if(_animator == null ||  _agent == null)
        {
            return;
        }

        // 매 프레임 현재 속력을 그대로 가져와서 애니메이터가 바로 읽을 수 있게 한다.
        _animator.SetFloat(AnimatorKey.Parameter.Speed, _agent.velocity.magnitude);
    }


    /// <summary>
    /// 목적지 받아서 지정할 수 있게 하는 함수
    /// </summary>
    /// <param name="destination"></param>
    public bool MoveTo(Vector3 destination)
    {
        if(_agent == null || _agent.isOnNavMesh == false)
        {
            CPrint.Error("[CrewMover] _agent 혹은 navmeshAgent가 비어있다.");
            return false;
        }

        return _agent.SetDestination(destination);
    }

    public void OnFlashLight(bool isOn)
    {
        if(_flashLight != null)
        {
            _flashLight.SetActive(isOn);
        }
    }
}
