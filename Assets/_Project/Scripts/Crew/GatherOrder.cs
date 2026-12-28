using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary> GYH : 고용 창에서 고른 자원별 인원과 판매, 저장대로 채집원을 보낸다 </summary>
public class GatherOrder : MonoBehaviour
{
    // 따로 정하지 않은 채집원이 캐는 자원
    public const CurrencyType DefaultType = CurrencyType.Crystal;

    // 캘 노드가 없어 쉬던 채집원도 다시 배정되게 반복
    private const float CheckInterval = 1f;

    private static readonly CurrencyType[] Types = { DefaultType, CurrencyType.Spore, CurrencyType.Ore, CurrencyType.Resonance };

    [SerializeField] private CrewRoster _crewRoster;
    [SerializeField] private GatheringAssignmentManager _assignmentManager;

    private float _checkTimer;

    private static List<GatherOrderSaveData> Orders => Managers.Data.Current.Crew.GatherOrders;

    private void Start()
    {
        if (_crewRoster == null || _assignmentManager == null)
        {
            CPrint.Error("[GatherOrder] CrewRoster나 GatheringAssignmentManager가 비어 채집원을 보내지 않습니다.");
            enabled = false;
        }
    }

    private void Update()
    {
        _checkTimer -= Time.deltaTime;

        if (_checkTimer > 0f)
        {
            return;
        }

        _checkTimer = CheckInterval;

        // 0명도 보내야 줄인 인원이 반영됨
        foreach (CurrencyType type in Types)
        {
            _assignmentManager.SetTargetMembers(type, GetCount(type), IsStored(type)
                ? GatheringAssignmentManager.EGatherDeliveryMode.Store
                : GatheringAssignmentManager.EGatherDeliveryMode.Sell);
        }
    }

    /// <summary> GYH : 자원을 맡은 인원을 반환한다. 기본 자원은 남은 인원 모두 </summary>
    public int GetCount(CurrencyType type)
    {
        int restCount = _crewRoster == null ? 0 : _crewRoster.GathererHiredCount;

        foreach (GatherOrderSaveData order in Orders)
        {
            // 고용한 수보다 많이 배정되는 것 방지
            int count = Mathf.Min(order.Count, restCount);

            if (order.Type == type && type != DefaultType)
            {
                return count;
            }

            restCount -= count;
        }

        return type == DefaultType ? restCount : 0;
    }

    /// <summary> GYH : 판매를 맡은 인원을 반환한다 </summary>
    public int GetSellerCount()
    {
        return Types.Where(type => !IsStored(type)).Sum(GetCount);
    }

    /// <summary> GYH : 캐서 보관함에 넣는 자원이면 true를 반환한다 </summary>
    public bool IsStored(CurrencyType type)
    {
        return Orders.Any(order => order.Type == type && order.IsStored);
    }

    /// <summary> GYH : 기본 자원에서 한 명을 데려오거나 돌려보낸다 </summary>
    public void MoveMember(CurrencyType type, bool isAdding)
    {
        if (GetCount(isAdding ? DefaultType : type) > 0)
        {
            GetOrder(type).Count = GetCount(type) + (isAdding ? 1 : -1);
        }
    }

    /// <summary> GYH : 캔 자원을 보관함에 넣을지 팔지 정한다 </summary>
    public void SetStored(CurrencyType type, bool isStored)
    {
        GetOrder(type).IsStored = isStored;
    }

    /// <summary> GYH : 자원의 저장 칸을 반환한다. 없으면 새로 추가 </summary>
    private static GatherOrderSaveData GetOrder(CurrencyType type)
    {
        GatherOrderSaveData order = Orders.Find(item => item.Type == type);

        if (order == null)
        {
            order = new GatherOrderSaveData { Type = type };
            Orders.Add(order);
        }

        return order;
    }
}
