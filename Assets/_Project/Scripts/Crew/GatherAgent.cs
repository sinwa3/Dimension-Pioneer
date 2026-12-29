using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GatherAgent : MonoBehaviour
{   
    public enum EGathererState
    {
        Idle,
        MoveToNode,
        Gathering,
        MoveToDelivery,
        MoveToWaitPoint,
        WaitForStorage,
        SaleBlocked,
        ReturnToHome
    }

    #region 인스펙터
    [Header("채집 간격")]
    [SerializeField] private float _gatherInterval = 1.5f;

    [Header("채집 후 저장소 위치")]
    [SerializeField] private Transform _storePoint;

    [Header("채집 후 판매 위치")]
    [SerializeField] private Transform _sellPoint;

    [Header("대기 위치")]
    [SerializeField] private Transform _waitPoint;

    [Header("모든 작업 후 복귀 위치")]
    [SerializeField] private Transform _returnPoint;

    [Header("인벤토리 스크립트 참조")]
    [SerializeField] private StorageInventory _inventory;

    [Header("GatheringAssignmentManager 참조")]
    [SerializeField] private GatheringAssignmentManager _assginmentManager;

    [Header("판매대 InventorySaleStand 참조")]
    [SerializeField] private InventorySaleStand _saleStand;


    #endregion


    // 채집 자리에서 멈추는 거리
    private const float NodeStoppingDistance = 0.2f;

    // 자리가 막혔다고 보는 시간
    private const float BlockedTime = 1.5f;

    // 내부 변수
    List<CurrencyType> _carriedResourceType = new List<CurrencyType>();
    CrewMover _crewMover;
    NavMeshAgent _agent;
    float _defaultStoppingDistance;
    float _blockedTimer;
    CrewData _crewData;
    CrewUpgrade _crewUpgrade;
    ResourceNode _targetNode;
    GatheringAssignmentManager.EGatherDeliveryMode _deliveryMode;
    InventoryItem _inventoryItem;
    EGathererState state;
    Transform _currentWorkPoint;
    float _gatherTimer = 0f;
    int _carriedAmount;
    int _maxCarryCapacity;

    // 저장고를 나갔는지 확인 중인지 아닌지
    bool _checkingStorageExit;

    // 프로퍼티
    public EGathererState State => state;
    
    public InventoryItem InventoryItem => _inventoryItem;

    private void Awake()
    {
        // 같은 오브젝트에서 가져외기
        _crewMover = GetComponent<CrewMover>();
        _agent = GetComponent<NavMeshAgent>();
        _defaultStoppingDistance = _agent.stoppingDistance;

        if (_crewMover == null)
        {
            return;
        }

        state = EGathererState.Idle;
    }

    private void Update()
    {
        // 광석으로 갈 때만 가까이 멈춤
        _agent.stoppingDistance = state == EGathererState.MoveToNode ? NodeStoppingDistance : _defaultStoppingDistance;

        if(_checkingStorageExit)
        {
            Vector3 dist = new Vector3((this.transform.position.x - _storePoint.position.x), 0, (this.transform.position.z - _storePoint.position.z));

            if(dist.magnitude >= 3)
            {
                _checkingStorageExit = false;
                _assginmentManager.NotifyStoragePointCleared(this);
            }
        }

        // 노드에 도착하거나 자리가 막히면 채집 시작
        if(state == EGathererState.MoveToNode && (_crewMover.IsArrived || IsBlocked(_defaultStoppingDistance)))
        {
            _agent.ResetPath();
            _blockedTimer = 0f;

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
            _targetNode = null;
            _inventoryItem = null;
            _currentWorkPoint = null;
            _gatherTimer = 0;

            state = EGathererState.Idle;
            _assginmentManager.NotifyStoragePointCleared(this);
            _assginmentManager.CompleteGatheringAssignment(this);
        }

        if(state == EGathererState.Gathering)
        {
            FaceTargetNode();
            CrewGathering(out CurrencyType type);
        }

        if (state == EGathererState.MoveToDelivery && _crewMover.IsArrived)
        {
            TryUnloadCargo();
        }

        if(state == EGathererState.MoveToWaitPoint && (_crewMover.IsArrived || IsBlocked(_defaultStoppingDistance * 2f)))
        {
            _agent.ResetPath();
            _blockedTimer = 0f;
            state = EGathererState.WaitForStorage;
            _assginmentManager.RegisterWaitStorage(this);
            _assginmentManager.NotifyStoragePointCleared(this);
        }


    }

    /// <summary> KMG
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

    /// <summary> KMG
    /// 스폰된 채집원에 기본 데이터, 업데이트 참조 연결하는 함수
    /// </summary>
    /// <param name="data"></param>
    /// <param name="crewUpgrade"></param>
    public void Initialize(CrewData data, CrewUpgrade crewUpgrade)
    {
        _crewData = data;
        _crewUpgrade = crewUpgrade;
    }
    
    /// <summary> GYH : 목적지 근처에서 오래 못 들어가고 있는지 확인한다 </summary>
    private bool IsBlocked(float nearDistance)
    {
        bool isNear = !_agent.pathPending && _agent.remainingDistance <= nearDistance;
        _blockedTimer = isNear ? _blockedTimer + Time.deltaTime : 0f;
        return _blockedTimer >= BlockedTime;
    }

    /// <summary> GYH : 광석 쪽으로 회전한다 </summary>
    private void FaceTargetNode()
    {
        if (_targetNode == null)
        {
            return;
        }

        Vector3 direction = _targetNode.transform.position - transform.position;
        direction.y = 0f;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(direction), _agent.angularSpeed * Time.deltaTime);
    }

    /// <summary> KMG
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

    /// <summary> KMG
    /// 대기 중인 채집원이 작업을 받을 수 있는지 확인하고, 배정에 성공하면 대상 노드와 보관 / 판매 방식을 저장한 뒤 작업 지점으로 이동을 요청하는 함수.
    /// </summary>
    /// <param name="node"></param>
    /// <param name="workPoint"></param>
    /// <param name="deliveryMode"></param>
    /// <returns></returns>
    public bool TryAssignGathering(ResourceNode node, Transform workPoint, GatheringAssignmentManager.EGatherDeliveryMode deliveryMode, InventoryItem item)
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

        if(item == null)
        {
            return false;
        }

        _inventoryItem = item;

        _targetNode = node;

        _deliveryMode = deliveryMode;

        _currentWorkPoint = workPoint;

        // 목표 작업 지점으로 이동
        _crewMover.MoveTo(workPoint.position);

        // 상태 변경
        state = EGathererState.MoveToNode;

        return true;
    }

    /// <summary> KMG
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

        // 노드가 고갈됐다면 리턴
        if (_targetNode.IsDepleted)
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

        // 마지막 채집으로 노드가 고갈됐거나 최대 소지량에 달성했다면
        if (_targetNode.IsDepleted || _carriedAmount == _maxCarryCapacity)
        {
            type = CurrencyType.None;
            state = EGathererState.MoveToDelivery;

            if (_deliveryMode == GatheringAssignmentManager.EGatherDeliveryMode.Store)
            {
                _crewMover.MoveTo(_storePoint.position);
            }

            else if (_deliveryMode == GatheringAssignmentManager.EGatherDeliveryMode.Sell)
            {
                _crewMover.MoveTo(_sellPoint.position);
            }
        }

        // 모두 판매했거나 보관했다면 숙소로
        if(_carriedAmount == 0)
        {
            state = EGathererState.ReturnToHome;
            _crewMover.MoveTo(_returnPoint.position);
        }


    }

    /// <summary> KMG
    /// 기지에 도착한 채집원의 적재 자원을 공용 창고에 보관하거나 판매하는 함수.
    /// </summary>
    private void TryUnloadCargo()
    {

        int remainCount;
        int handledCount = 0;
  
        // 처음부터 아무것도 들고있지 않았을 때
        if (_carriedAmount <= 0 )
        {
            state = EGathererState.ReturnToHome;
            _crewMover.MoveTo(_returnPoint.position);

            return;
        }

        // 배달모드가 저장모드일 때
        if(_deliveryMode == GatheringAssignmentManager.EGatherDeliveryMode.Store)
        {
            handledCount = _inventory.AddItems(_inventoryItem, _carriedAmount);
        }

        else
        {
            // 판매 함수가 return한 개수를 받는다.
            handledCount = _saleStand.SellGathererCargoReturnCredit(_inventoryItem, _carriedAmount);

            if (handledCount == 0)
            {
                state = EGathererState.SaleBlocked;
                return;
            }
        }


        remainCount = _carriedAmount - handledCount;

        _carriedAmount = remainCount;

        if(remainCount > 0 )
        {
            state = EGathererState.MoveToWaitPoint;
            _crewMover.MoveTo(_waitPoint.position);
            return;
        }

        if (_currentWorkPoint != null && _targetNode != null && !_targetNode.IsDepleted && _targetNode.CanGather)
        {    
            bool move = _crewMover.MoveTo(_currentWorkPoint.position);

            if (move)
            {
                state = EGathererState.MoveToNode;

                if (_deliveryMode == GatheringAssignmentManager.EGatherDeliveryMode.Store)
                {
                    _checkingStorageExit = true;
                }

                return;
            }
        }

        _crewMover.MoveTo(_returnPoint.position);
        state = EGathererState.ReturnToHome;

    }

    /// <summary> KMG
    /// 저장 공간이 부족하여 잠시 대기장소에 도착한 상태에서 다시 저장을 시도하는 함수
    /// </summary>
    /// <returns></returns>
    public bool RetryToRestore()
    {
        if(state == EGathererState.WaitForStorage && _carriedAmount != 0)
        {
            bool isMove = _crewMover.MoveTo(_storePoint.position);

            if(isMove)
            {
                state = EGathererState.MoveToDelivery;
                return true;
            }

            return false;

        }

        if(state == EGathererState.MoveToDelivery && _crewMover.IsArrived)
        {
            TryUnloadCargo();
        }

        return false;
    }

    /// <summary> KMG
    /// 매니저를 전달받았을 때 저장해주는 함수
    /// </summary>
    /// <param name="manager"></param>
    public void SetAssignmentManager(GatheringAssignmentManager manager)
    {
        _assginmentManager = manager;
    }

    /// <summary> GYH : 씬에 있는 판매대, 보관함과 오갈 위치를 받는다 </summary>
    // 프리팹에는 씬 오브젝트를 넣을 수 없어 등록할 때 전달
    public void SetDelivery(StorageInventory inventory, InventorySaleStand saleStand,
        Transform storePoint, Transform sellPoint, Transform waitPoint, Transform returnPoint)
    {
        _inventory = inventory;
        _saleStand = saleStand;
        _storePoint = storePoint;
        _sellPoint = sellPoint;
        _waitPoint = waitPoint;
        _returnPoint = returnPoint;
    }
}
