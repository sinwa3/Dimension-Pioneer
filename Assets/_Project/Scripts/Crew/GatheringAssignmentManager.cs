using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GatheringAssignmentManager : MonoBehaviour
{
    public enum EGatherDeliveryMode
    {
        Store,
        Sell
    }

    #region 인스펙터
    [Header("자원종류, 구역 ID, 노드, 작업지점")]
    [SerializeField] private List<GatheringNodeEntry> _nodeEntries;

    [Header("창고 오브젝트 StorageInventory 참조")]
    [SerializeField] private StorageInventory _storageInventory;

    [Header("채집원이 쓰는 판매대와 오갈 위치")]
    [SerializeField] private InventorySaleStand _saleStand;
    [SerializeField] private Transform _storePoint;
    [SerializeField] private Transform _sellPoint;
    [SerializeField] private Transform _waitPoint;
    [SerializeField] private Transform _returnPoint;

    #endregion

    // 내부 변수
    Dictionary<CurrencyType, int> _targetMembers = new Dictionary<CurrencyType, int>();
    
    Dictionary<GatherAgent, GatheringNodeEntry> _assignments = new Dictionary<GatherAgent, GatheringNodeEntry>();

    Dictionary<CurrencyType, EGatherDeliveryMode> _gathererMode = new Dictionary<CurrencyType, EGatherDeliveryMode>();

    List<GatherAgent> _resisteredGatherers = new List<GatherAgent>();

    List<CurrencyType> _targetResourceTypes = new List<CurrencyType>();

    List<GatherAgent> _waitGatherers = new List<GatherAgent>();

    GatherAgent _returnToStorageGatherer;

    // 프로퍼티
    public List<GatherAgent> WaitGatherers => _waitGatherers;

    /// <summary> GYH : 채집원이 쓸 곳이 다 연결됐는지 확인한다 </summary>
    private void Start()
    {
        if (_storageInventory == null || _saleStand == null || _storePoint == null
            || _sellPoint == null || _waitPoint == null || _returnPoint == null)
        {
            CPrint.Error("[GatheringAssignmentManager] 보관함, 판매대나 오갈 위치가 비어 채집원이 자원을 넘기지 못합니다.");
        }
    }

    private void OnEnable()
    {
        if(_storageInventory != null)
        {
            _storageInventory.OnInventoryChanged += TrySendWaitGatherToStorage;
        }
    }

    private void OnDisable()
    {
        if (_storageInventory != null)
        {
            _storageInventory.OnInventoryChanged -= TrySendWaitGatherToStorage;
        }
    }



    /// <summary>
    /// 목표 인원 설정하는 함수
    /// </summary>
    /// <param name="type"></param> 자원 종류
    /// <param name="members"></param> 목표 인원
    public void SetTargetMembers(CurrencyType type, int members, EGatherDeliveryMode mode)
    {
        if(type == CurrencyType.None)
        {
            return;
        }

        // GYH : 내보낸 대원이 배정 인원에 남지 않게 제거
        _resisteredGatherers.RemoveAll(agent => agent == null);
        _waitGatherers.RemoveAll(agent => agent == null);

        if(_targetResourceTypes.Contains(type) == false)
        {
            _targetResourceTypes.Add(type);
        }

        _targetMembers[type] = members;
        _gathererMode[type] = mode;

        FillAssignments(type);
    }

    /// <summary>
    /// 지정된 자원에 대해 이미 배정된 채집원 수를 반환하는 함수.
    /// </summary>
    /// <param name="type"></param>
    /// <returns></returns>
    private int GetAssignedCount(CurrencyType type)
    {
        int count = 0;

        for (int i = 0; i < _resisteredGatherers.Count; i++)
        {
            bool IsFind = _assignments.TryGetValue(_resisteredGatherers[i], out GatheringNodeEntry entry);

            if(IsFind == false)
            {
                continue;
            }

            if(entry.ResourceType == type)
            {
                count++;
            }
        }

        return count;

    }

    /// <summary>
    /// 대원 등록
    /// </summary>
    /// <param name="agent"></param>
    public void ResisterGatherer(GatherAgent agent)
    {
        if(agent == null)
        {
            return;
        }

        bool resigtered = _resisteredGatherers.Contains(agent);
        

        if(resigtered == false)
        {
            _resisteredGatherers.Add(agent);
            agent.SetAssignmentManager(this);
            agent.SetDelivery(_storageInventory, _saleStand, _storePoint, _sellPoint, _waitPoint, _returnPoint);

            for (int i = 0; i < _targetResourceTypes.Count; i++)
            {
                FillAssignments(_targetResourceTypes[i]);
            }

        }
    }


    /// <summary>
    /// 미배정 채집원한테 빈노드와 배달 처리방식 전달하고, 배정에 성공하면 기록하는 함수
    /// </summary>
    /// <param name="type"></param>
    private void FillAssignments(CurrencyType type)
    {
        bool checkMember = _targetMembers.TryGetValue(type, out int memeberCounts);

        bool checkMode = _gathererMode.TryGetValue(type, out EGatherDeliveryMode mode);

        if (checkMode == false || checkMember == false)
        {
            return;
        }

        if(type == CurrencyType.None)
        {
            return;
        }

        int currentMemberCount = GetAssignedCount(type);

        int remainMemberCounts = memeberCounts - currentMemberCount;

        if (remainMemberCounts <= 0)
        {
            return;
        }


        for(int i = 0; i < _resisteredGatherers.Count; i++)
        {
            GatherAgent currentAgent = _resisteredGatherers [i];
            bool isWork = _assignments.ContainsKey(currentAgent);

            if(isWork)
            {
                continue;
            }

            // 미배정된 대원을 찾고

            // 빈노드 찾고
            GatheringNodeEntry availableNode = FindAvailableNode(type);

            if(availableNode == null)
            {
                return;
            }

            // 빈노드의 gatheringNode 컴포넌트를 받아서
            GatheringNode node = availableNode.Node.GetComponent<GatheringNode>();

            if(node.Item == null)
            {
                return;
            }

            // 빈 노드에 배정 요청하기
            bool tryGather = currentAgent.TryAssignGathering(availableNode.Node, availableNode.WorkPoint, mode, node.Item);

            // 배정 안되면 넘겨
            if(tryGather == false)
            {
                continue;
            }

            // 기록
            _assignments[currentAgent] = availableNode;

            // 현재 남은 인원 수 감소
            remainMemberCounts--;

            if(remainMemberCounts <= 0)
            {
                break;
            }

        }

    }


    /// <summary>
    /// 요청한 자원의 빈 노드를 찾는 함수
    /// </summary>
    /// <param name="type"></param>
    /// <returns></returns>
    private GatheringNodeEntry FindAvailableNode(CurrencyType type)
    {
        for(int i = 0; i < _nodeEntries.Count; i++)
        {
            // 명령한 자원의 형태가 같지 않을 경우
            if (_nodeEntries[i].ResourceType != type)
            {
                continue;
            }

            int zoneId = _nodeEntries[i].ZoneId;

            bool isOpend = Managers.Zone.IsOpened(zoneId);

            // 해당 구역이 열리지 않았을 경우
            if(!isOpend)
            {
                continue;
            }

            // 해당 구역이 열려있어도, 노드가 없거나 작업 지점이 없을 경우
            if (_nodeEntries[i].Node == null || _nodeEntries[i].WorkPoint == null)
            {
                continue;
            }

            // 캘 수 있는 노드인지 확인하고
            bool canGather = _nodeEntries[i].Node.CanGather;

            if(!canGather)
            {
                continue;
            }

            // 후보 노드의 gatheringNode 컴포넌트를 받아서
            GatheringNode node = _nodeEntries[i].Node.GetComponent<GatheringNode>();

            // 설정되어있는지 확인 후
            if (node == null || node.Item == null )
            {
                continue;
            }

            // 명령한 자원도 같고, 구역도 열려있고, 작업지점도 있는 상태
            bool isAssgined = false;

            // 이미 배정되어있는 채집원 찾기
            for (int j = 0; j < _resisteredGatherers.Count; j++)
            {
                bool isFinded = _assignments.TryGetValue(_resisteredGatherers[j], out GatheringNodeEntry assignedEntry);

                // 채집원이 일을 하고있지 않다.
                if(isFinded == false)
                {
                    continue;
                }

                // 채집원이 일을 하고 있고, 그 노드를 맡고 있다. 
                if(assignedEntry.Node == _nodeEntries[i].Node)
                {
                    isAssgined = true;
                    break;
                }

            }

            if(isAssgined == false)
            {
                return _nodeEntries[i];
            }
        }

        return null;

    }


    /// <summary>
    /// 저장을 다 하지못하고 대기 중인 채집원들을 순서대로 목록에 넣는 함수 
    /// </summary>
    /// <param name="agent"></param>
    public void RegisterWaitStorage(GatherAgent agent)
    {
        if(agent == null)
        {
            return;
        }

        if(_waitGatherers.Contains(agent) == true)
        {
            return;
        }

        _waitGatherers.Add(agent);
        TrySendWaitGatherToStorage();

    }

    /// <summary>
    /// 저장하러 가는 채집원이 다 채집했을 경우 알리는 함수
    /// </summary>
    /// <param name="agent"></param>
    public void NotifyStoragePointCleared(GatherAgent agent)
    {
        if(agent == _returnToStorageGatherer)
        {
            _returnToStorageGatherer = null;

            TrySendWaitGatherToStorage();
        }
    }

    /// <summary>
    /// 저장을 다 하지 못하고 대기 중인 채집원이 다시 저장소에 가게하는 함수
    /// </summary>
    public void TrySendWaitGatherToStorage()
    {
        if (_storageInventory == null)
        {
            return;
        }

        if (_returnToStorageGatherer != null)
        {
            return;
        }

        for(int i = 0; i < _waitGatherers.Count; i++)
        {
            if(_waitGatherers[i].State == GatherAgent.EGathererState.MoveToDelivery)
            {
                return;
            }

            bool canStore = _storageInventory.CanStore(_waitGatherers[i].InventoryItem);

            if(canStore == false)
            {
                continue;
            }

            _returnToStorageGatherer = _waitGatherers[i];
            
            bool retryRestore =_returnToStorageGatherer.RetryToRestore();

            if(retryRestore == false)
            {
                _returnToStorageGatherer = null;

                return;
            }

            _waitGatherers.Remove(_waitGatherers[i]);

            return;
        }
    }

    /// <summary>
    /// 채집 -> 저장 혹은 판매 가 모두 끝남 -> 숙소로 돌아간 일련의 과정을 마쳤을 때 실행되는 함수
    /// </summary>
    /// <param name="complAgent"></param>
    public void CompleteGatheringAssignment(GatherAgent complAgent)
    {
        if(complAgent == null)
        {
            return;
        }

        if(_assignments.TryGetValue(complAgent, out GatheringNodeEntry value))
        {
            // 자원 타입 기억
            CurrencyType type = value.ResourceType;
            // 배정 목록에서 삭제
            _assignments.Remove(complAgent);
            // 자원 타입 넘기기
            FillAssignments(type);
        }

        
    }




    [Serializable]
    public class GatheringNodeEntry
    {
        #region 인스펙터
        [Header("자원 종류")]
        [SerializeField] private CurrencyType _resourceType;

        [Header("구역 ID")]
        [SerializeField]private int _zoneId;

        [Header("자원 노드")]
        [SerializeField] private ResourceNode _node;

        [Header("작업 구역")]
        [SerializeField] private Transform _workPoint;
        #endregion

        // 프로퍼티
        public CurrencyType ResourceType => _resourceType;
        public int ZoneId => _zoneId;
        public ResourceNode Node => _node;
        public Transform WorkPoint => _workPoint;
    }

    

}
