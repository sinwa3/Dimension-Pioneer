using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GatherAgent : MonoBehaviour
{   
    public enum EGathererState
    {
        Idle,
        MoveToNode,
        Gathering,
        ReturnToHome
    }

    // 내부 변수
    CrewMover _crewMover;
    CrewData _crewData;
    CrewUpgrade _crewUpgrade;
    ResourceNode _targetNode;
    int _maxCarryCapacity;
    EGathererState state;


    private void Awake()
    {
        _crewMover = GetComponent<CrewMover>();

        if (_crewMover == null)
        {
            return;
        }

        state = EGathererState.Idle;
    }

    private void Start()
    {
        
    }

    private void Update()
    {
        if(state == EGathererState.MoveToNode && _crewMover.IsArrived)
        {
            if(StartGathering() == true)
            {
                state = EGathererState.Gathering;
            }

            else
            {
                state = EGathererState.Idle;
            }
        }
    }

    private static int CalculateCarryCapacity(int baseCapacity, int gathererLevel, int bonusPerLevel)
    {
        return baseCapacity + gathererLevel * bonusPerLevel;
    }

    public void Initialize(CrewData data, CrewUpgrade crewUpgrade)
    {
        _crewData = data;
        _crewUpgrade = crewUpgrade;
    }
    
    private bool StartGathering()
    {
        if (_crewData == null || _crewUpgrade == null)
        {
            return false;
        }

        int carryCapacity = _crewData.CarryCapacity;
        int currentLevel = _crewUpgrade.GathererLevel;

        CrewUpgradeData upgradeData = Managers.Table.CrewUpgrade.GetByRole(ECrewType.Gatherer);

        if(upgradeData == null)
        {
            return false;
        }

        // 종합적으로 계산 함수에 넘기기
        _maxCarryCapacity = CalculateCarryCapacity(carryCapacity, currentLevel, upgradeData.CarryBonusPerLevel);

        return true;

    }

    public bool TryAssignGathering(ResourceNode node, Transform workPoint)
    {
        if(state != EGathererState.Idle)
        {
            return false;
        }

        if (_crewData == null)
        {
            return false;
        }

        if (_crewUpgrade == null)
        {
            return false;
        }

        if(node == null)
        {
            return false;
        }

        if (workPoint == null)
        {
            return false;
        }

        if(_crewMover == null)
        {
            return false;
        }

        _targetNode = node;

        // 목표 작업 지점으로 이동
        _crewMover.MoveTo(workPoint.position);

        // 상태 변경
        state = EGathererState.MoveToNode;

        return true;
    }
}
