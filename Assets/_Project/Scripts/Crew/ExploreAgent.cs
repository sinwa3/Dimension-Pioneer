using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExploreAgent : MonoBehaviour
{
    public enum EExplorerState
    {
        Idle,
        MoveToFlag,
        Exploring,
        ReturnToHome
    }

    // 내부 변수
    CrewMover _crewMover;
    ExplorationFlag _flag;
    int _explorerId;
    int _targetZoneId;
    EExplorerState _state;
    Transform _homePoint;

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

        _state = EExplorerState.Idle;
    }

    void Update()
    {
        if(_state == EExplorerState.MoveToFlag && _crewMover.IsArrived)
        {
            bool assign = Managers.Exploration.AssignExplorer(_targetZoneId, _explorerId);
            
            if(assign == true)
            {
                _state = EExplorerState.Exploring;
            }

            else
            {
                _state = EExplorerState.Idle;
            }
        }

        if(_state == EExplorerState.ReturnToHome && _crewMover.IsArrived)
        {
            _state = EExplorerState.Idle;
        }
    }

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
        
        // 구역 id를 저장
        _targetZoneId = zoneId;

        _homePoint = returnPoint;

        _crewMover.MoveTo(workPoint.position);

        _state = EExplorerState.MoveToFlag;

        return true;


    }

    public void MissionComplete(int targetId, int exploreId)
    {
        if(_state == EExplorerState.Exploring && targetId == _targetZoneId &&  exploreId == _explorerId)
        {
            _crewMover.MoveTo(_homePoint.position);

            _state = EExplorerState.ReturnToHome;
        }
    }
}
