using Cysharp.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class ExploreAgent : MonoBehaviour
{
    public enum EExplorerState
    {
        Idle,
        MoveToFlag,
        Exploring,
        ReturnToHome,
        WaitingToReturn
    }

    #region 내부 변수

    CrewMover _crewMover;
    ExplorationFlag _flag;
    EExplorerState _state;
    Transform _homePoint;
    Transform _explorePoint;
    int _explorerId;
    int _targetZoneId;
    bool _isRetryToReturnPending;

    #endregion

    #region 프로퍼티
    
    public Transform ExplorePoint => _explorePoint;

    #endregion

    private void OnEnable()
    {
        Managers.Exploration.OnExplorerMissionCompleted += MissionComplete;
    }

    private void OnDisable()
    {
        Managers.Exploration.OnExplorerMissionCompleted -= MissionComplete;
    }

    private void Awake()
    {
        _crewMover = GetComponent<CrewMover>();

        if(_crewMover == null)
        {
            return;
        }

        _explorerId = GetInstanceID();

        _state = EExplorerState.ReturnToHome;
    }

    void Update()
    {
        if(_state == EExplorerState.MoveToFlag && _crewMover.IsArrived)
        {
            bool assign = Managers.Exploration.AssignExplorer(_targetZoneId, _explorerId);
            
            if(assign == true)
            {
                _state = EExplorerState.Exploring;
                _crewMover.SetWork(true);
                _crewMover.OnFlashLight(true);
            }

            else
            {
                bool returnRequest = _crewMover.MoveTo(_homePoint.position);

                if (returnRequest)
                {
                    _state = EExplorerState.ReturnToHome;
                }

                else
                {
                    _state = EExplorerState.WaitingToReturn;
                }
            }
        }

        else if(_state == EExplorerState.WaitingToReturn)
        {
            if (_isRetryToReturnPending == false)
            {
                _isRetryToReturnPending = true;
                RetryToReturnAsync(this.GetCancellationTokenOnDestroy()).Forget();
            }
        }

        else if(_state == EExplorerState.ReturnToHome && _crewMover.IsArrived)
        {
            _state = EExplorerState.Idle;
            _explorePoint = null;
        }
    }

    /// <summary> KMG
    /// 대기상태에서 작업지점, 복귀지점, 깃발 접근 가능 여부를 확인 한 뒤에 이동 시작하는 함수
    /// 호출하는 쪽에서는 작업지점에 ExplorationFlag.Waypoint를 넘기기.
    /// </summary>
    /// <param name="zoneId"></param>
    /// <param name="workPoint"></param>
    /// <param name="returnPoint"></param>
    /// <returns></returns>
    public bool TryAssignExploration(int zoneId, Transform workPoint, Transform returnPoint)
    {
        if (_state != EExplorerState.Idle)
        {
            return false;
        }

        if(_crewMover == null)
        {
            return false;
        }

        if(workPoint == null)
        {
            return false;
        }

        if( returnPoint == null)
        {
            return false;
        }

        if(Managers.Exploration.IsZoneFlagAccessible(zoneId) == false)
        {
            return false;
        }

        bool movable = _crewMover.MoveTo(workPoint.position);

        if( movable )
        {
            _explorePoint = workPoint;
            
            // 구역 id를 저장
            _targetZoneId = zoneId;

            _homePoint = returnPoint;

            _state = EExplorerState.MoveToFlag;

            return true;
        }


        return false;


    }

    /// <summary> KMG
    /// 탐사 종료시 호출되는 함수
    /// </summary>
    /// <param name="targetId"></param>
    /// <param name="exploreId"></param>
    public void MissionComplete(int targetId, int exploreId)
    {
        if(_state == EExplorerState.Exploring && targetId == _targetZoneId &&  exploreId == _explorerId)
        {
            _crewMover.SetWork(false);
            _crewMover.OnFlashLight(false);

            bool returnRequest = _crewMover.MoveTo(_homePoint.position);

            if (returnRequest)
            {
                _state = EExplorerState.ReturnToHome;
            }
        }
    }

    /// <summary> KMG
    /// 첫 복귀 요청 이후, 실패한 경우 0.5초 뒤에 재시작하는 유니테스크 함수
    /// </summary>
    /// <param name="token"></param>
    /// <returns></returns>
    private async UniTask RetryToReturnAsync(CancellationToken token)
    {
        try
        {
            await UniTask.Delay(500, cancellationToken: token);

            if(_state == EExplorerState.WaitingToReturn)
            {
                bool returnRequest = _crewMover.MoveTo(_homePoint.position);

                if (returnRequest)
                {
                    _state = EExplorerState.ReturnToHome;
                }

                else
                {
                    _state = EExplorerState.WaitingToReturn;
                }

                return;
            }

        }finally
        {
            _isRetryToReturnPending = false;
        }

    }
}
