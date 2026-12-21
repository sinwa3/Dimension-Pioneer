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

    #region 인스펙터
    [Header("채집 간격")]
    [SerializeField] private float _gatherInterval = 1.5f;

    [Header("채집 후 저장소 위치")]
    [SerializeField] private Transform _storePoint;

    [Header("채집 후 판매 위치")]
    [SerializeField] private Transform _sellPoint;

    [Header("모든 작업 후 복귀 위치")]
    [SerializeField] private Transform _returnPoint;


    #endregion


    // 내부 변수
    CrewMover _crewMover;
    CrewData _crewData;
    CrewUpgrade _crewUpgrade;
    ResourceNode _targetNode;
    GatheringAssignmentManager.EGatherDeliveryMode _deliveryMode;
    int _maxCarryCapacity;
    EGathererState state;
    float _gatherTimer = 0f;
    int _carriedAmount;
    List<CurrencyType> _carriedResourceType = new List<CurrencyType>();
    
    private void Awake()
    {
        // 같은 오브젝트에서 가져외기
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
        // 노드 도착시 채집 시작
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

        if(state == EGathererState.ReturnToHome && _crewMover.IsArrived)
        {
            state = EGathererState.Idle;
        }

        if(state == EGathererState.Gathering)
        {
            CrewGathering(out CurrencyType type);
        }

    }

    /// <summary>
    /// 기본 운반량, 레벨당 보너스를 반영해 최대운반량 계산하여 반환하는 함수
    /// </summary>
    /// <param name="baseCapacity"></param> 기본 운반량
    /// <param name="gathererLevel"></param> 레벨
    /// <param name="bonusPerLevel"></param> 레벨 당 보너스
    /// <returns></returns>
    private static int CalculateCarryCapacity(int baseCapacity, int gathererLevel, int bonusPerLevel)
    {
        return baseCapacity + gathererLevel * bonusPerLevel;
    }

    /// <summary>
    /// 스폰된 채집원에 기본 데이터, 업데이트 참조 연결하는 함수
    /// </summary>
    /// <param name="data"></param>
    /// <param name="crewUpgrade"></param>
    public void Initialize(CrewData data, CrewUpgrade crewUpgrade)
    {
        _crewData = data;
        _crewUpgrade = crewUpgrade;
    }
    
    /// <summary>
    /// 자원 노드에 도착했을 때, 최대 운반량 계산하고 채집 준비가 끝났는지 반환하는 함수.
    /// </summary>
    /// <returns></returns>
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

    /// <summary>
    /// 대기 중인 채집원이 작업을 받을 수 있는지 확인하고, 배정에 성공하면 대상 노드와 보관 / 판매 방식을 저장한 뒤 작업 지점으로 이동을 요청하는 함수.
    /// </summary>
    /// <param name="node"></param>
    /// <param name="workPoint"></param>
    /// <param name="deliveryMode"></param>
    /// <returns></returns>
    public bool TryAssignGathering(ResourceNode node, Transform workPoint, GatheringAssignmentManager.EGatherDeliveryMode deliveryMode)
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

        _deliveryMode = deliveryMode;

        // 목표 작업 지점으로 이동
        _crewMover.MoveTo(workPoint.position);

        // 상태 변경
        state = EGathererState.MoveToNode;

        return true;
    }

    /// <summary>
    /// 채집 간격이 지나고 적재 공간이 있으면 대상 노드에서 채집을 시도 후 성공하면 자원 종류를 기록하고 적재량을 1 늘리는 함수
    /// </summary>
    /// <param name="type"></param>
    private void CrewGathering(out CurrencyType type)
    {
        _gatherTimer += Time.deltaTime;

        if (_gatherTimer <= _gatherInterval)
        {
            type = CurrencyType.None;
            return;
        }

         _gatherTimer = 0f;

        // 노드가 있는지부터 확인하고
        if(_targetNode == null)
        {
            type = CurrencyType.None;
            return;
        }

        // 채집 가능한 노드인지 확인하고
        if (!_targetNode.CanGather)
        {
            type = CurrencyType.None;
            return;
        }

        if(state != EGathererState.Gathering)
        {
            type = CurrencyType.None;
            return;
        }

        if(_carriedAmount >= _maxCarryCapacity)
        {
            type = CurrencyType.None;
            return;
        }

        bool gathable = _targetNode.TryGather(out CurrencyType currencyType);

        if(!gathable)
        {
            type = CurrencyType.None;
            return;
        }

        _carriedResourceType.Add(currencyType);


        _carriedAmount++;

        type = currencyType;
        
        if(_carriedAmount == _maxCarryCapacity && _deliveryMode == GatheringAssignmentManager.EGatherDeliveryMode.Store)
        {
            _crewMover.MoveTo(_storePoint.position));
        }

        else if (_carriedAmount == _maxCarryCapacity && _deliveryMode == GatheringAssignmentManager.EGatherDeliveryMode.Sell)
        {
            _crewMover.MoveTo(_sellPoint.position);
        }
    }

    /// <summary>
    /// 기지에 도착한 채집원의 적재 자원을 공용 창고에 보관하는 함수.
    /// </summary>
    private void TryUnloadCargo()
    {
        /*
        1. 보관 가능 여부 확인하기
        2. 기지 도착 분기에서 true를 받앗을 때만, 짐을 비우기
        3. 짐을 비우면 숙소로 들어가게 하거나, 특정 위치에 가서 아이들 상태로 바꾸기.

        */
    }
}
