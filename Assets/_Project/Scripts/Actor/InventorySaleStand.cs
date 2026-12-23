using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 판매 범위에 머무는 동안 일정 주기로 플레이어의 물품을 판매한다 </summary>
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
[DisallowMultipleComponent]
public sealed class InventorySaleStand : MonoBehaviour
{
    private const double SaleInterval = 0.1;
    private const double SaleTimeTolerance = 0.000001;
    private const float ArrivalDistance = 0.3f;
    private const float ArrivalSpeed = 0.1f;

    [SerializeField, Min(1), Tooltip("0.1초마다 판매할 최대 아이템 개수")]
    private int _itemsPerSale = 1;

    [SerializeField, Min(1), Tooltip("판매한 아이템 1개당 지급할 크레딧")]
    private int _creditsPerItem = 1;

    [SerializeField, Tooltip("지정하면 접근 지점에 멈춘 플레이어에게만 판매한다")]
    private PlayerMoveTarget _requiredApproachTarget;

    private Collider _playerBody;
    private CreditSettlement _settlement;
    private PlayerInventory _inventory;
    private double _nextSaleTime;
    private readonly Dictionary<string, InventoryItem> _saleItems = new();

    /// <summary> CDX : 이번 판매에서 차감한 식별 ID별 수량과 판매자를 전달한다 </summary>
    public event Action<PlayerInventory, IReadOnlyDictionary<string, long>> OnSaleCompleted;

    /// <summary> CDX : 실제 판매와 동일한 도착 조건을 만족한 판매자만 표시용으로 제공한다 </summary>
    public PlayerInventory ReadySeller => _inventory != null && HasReachedApproachPoint() ? _inventory : null;

    private void Awake()
    {
        _settlement = GetComponent<CreditSettlement>();
    }

    /// <summary> CDX : 판매대 추가 시 기존 구체 반경을 사용해 고정 트리거를 구성한다 </summary>
    private void Reset()
    {
        GetComponent<SphereCollider>().isTrigger = true;
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    /// <summary> CDX : 레벨에 따른 회당 판매량을 다음 판매부터 적용한다 </summary>
    public void SetItemsPerSale(int quantity)
    {
        _itemsPerSale = Mathf.Max(1, quantity);
    }

    /// <summary> CDX : 플레이어가 진입한 시점부터 첫 판매까지의 시간을 잰다 </summary>
    private void OnTriggerEnter(Collider other)
    {
        BeginSale(other);
    }

    /// <summary> CDX : 판매자와 첫 판매 예정 시각을 기록한다 </summary>
    private void BeginSale(Collider other)
    {
        if (isActiveAndEnabled && !other.isTrigger && other.CompareTag(TagKey.Player)
            && other.TryGetComponent(out PlayerInventory inventory))
        {
            if (_inventory != inventory) _settlement?.Collect();
            _playerBody = other;
            _inventory = inventory;
            _nextSaleTime = Time.fixedTimeAsDouble + SaleInterval;
        }
    }

    /// <summary> CDX : 몸체가 판매 범위에 머무는 동안 주기별로 판매 내역을 발행한다 </summary>
    private void OnTriggerStay(Collider other)
    {
        if (!isActiveAndEnabled || other.isTrigger)
        {
            return;
        }

        if (_playerBody == null)
        {
            BeginSale(other);
        }

        double now = Time.fixedTimeAsDouble;
        if (other != _playerBody || _inventory == null || now + SaleTimeTolerance < _nextSaleTime || !HasReachedApproachPoint())
        {
            return;
        }

        _nextSaleTime = now + SaleInterval;
        if (_inventory.TotalQuantity == 0)
        {
            _settlement?.Collect();
            return;
        }

        CurrencyManager currency = Managers.Currency;
        if (currency == null)
        {
            return;
        }

        PlayerInventory seller = _inventory;
        seller.TryGetComponent(out PlayerFloatingFeedback feedback);
        CacheSaleItems(seller);
        if (seller.TryTakeForSale(_itemsPerSale, out IReadOnlyDictionary<string, long> quantities))
        {
            long soldCount = 0;
            foreach (long quantity in quantities.Values)
            {
                soldCount += quantity;
            }

            var upgrades = seller.GetComponent<CommanderUpgrades>();
            double unitPrice = _creditsPerItem + Mathf.RoundToInt(upgrades?.Bonus(CommanderStat.DeliveryPrice) ?? 0f);
            double credits = soldCount * unitPrice;
            bool deferred = _settlement != null && _settlement.isActiveAndEnabled;
            if (deferred)
            {
                _settlement.Record(credits, soldCount, seller.transform.position, seller.TotalQuantity == 0);
            }
            else
            {
                currency.Add(CurrencyType.Credit, credits);
            }
            if (feedback != null)
            {
                foreach (var pair in quantities)
                {
                    _saleItems.TryGetValue(pair.Key, out InventoryItem item);
                    feedback.ShowItem(item, -pair.Value);
                }

                if (!deferred) feedback.ShowCredit(credits);
            }
            if (!deferred) Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.CreditGet);
            OnSaleCompleted?.Invoke(seller, quantities);
        }
        else
        {
            // 유효하지 않은 아이템은 재진입할 때 다시 확인한다.
            _nextSaleTime = double.PositiveInfinity;
        }
    }

    /// <summary> CDX : 접근 지점을 지정한 판매대는 이동 중인 플레이어의 물품을 차감하지 않는다 </summary>
    private bool HasReachedApproachPoint()
    {
        if (_requiredApproachTarget == null)
        {
            return true;
        }

        return _requiredApproachTarget.TryGetApproachPosition(out Vector3 position)
            && (_inventory.transform.position - position).sqrMagnitude <= ArrivalDistance * ArrivalDistance
            && _inventory.TryGetComponent(out NavMeshAgent agent)
            && agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.pathPending
            && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + ArrivalDistance)
            && agent.velocity.sqrMagnitude <= ArrivalSpeed * ArrivalSpeed;
    }

    /// <summary> CDX : 마지막 아이템이 판매되어 슬롯이 비어도 아이콘을 표시할 수 있게 보관한다 </summary>
    private void CacheSaleItems(PlayerInventory seller)
    {
        _saleItems.Clear();
        for (int row = 0; row < seller.Rows; row++)
        {
            for (int column = 0; column < seller.Columns; column++)
            {
                InventoryItem item = seller.GetItem(column, row);
                if (item != null && !string.IsNullOrEmpty(item.ItemId))
                {
                    _saleItems[item.ItemId] = item;
                }
            }
        }
    }

    /// <summary> CDX : 플레이어가 범위를 벗어나면 판매를 종료한다 </summary>
    private void OnTriggerExit(Collider other)
    {
        if (other == _playerBody)
        {
            ClearSeller();
        }
    }

    /// <summary> CDX : 판매대를 비활성화할 때 현재 판매자를 해제한다 </summary>
    private void OnDisable()
    {
        _settlement?.Flush();
        ClearSeller();
    }

    /// <summary> CDX : 판매 중인 플레이어의 참조를 해제한다 </summary>
    private void ClearSeller()
    {
        _settlement?.Collect();
        _playerBody = null;
        _inventory = null;
    }

    /// <summary> KMG
    /// 채집원이 판매를 하여 그만큼의 크레딧을 돌려받는 함수
    /// </summary>
    /// <param name="item"></param>
    /// <param name="itemCount"></param>
    /// <returns></returns>
    public int SellGathererCargoReturnCredit(InventoryItem item, int itemCount)
    {
        if(item == null || itemCount <= 0)
        {
            return 0;
        }

        if(Managers.Currency == null)
        {
            return 0;
        }

        int finalCredit = itemCount * _creditsPerItem;

        if (finalCredit <= 0)
        {
            return 0;
        }

        Managers.Currency.Add(CurrencyType.Credit, finalCredit);

        return itemCount;


    }
}
