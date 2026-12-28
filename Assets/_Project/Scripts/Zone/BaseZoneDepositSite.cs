using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary> YSW : 사령관이 위에 서 있으면 등짐에서 필요한 자원을 하나씩 받는 구역 시설. 조명탑과 비콘이 상속한다 </summary>
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
[DisallowMultipleComponent]
public abstract class BaseZoneDepositSite : MonoBehaviour
{
    /// <summary> YSW : 시설이 보이는 단계 </summary>
    public enum SiteState
    {
        Hidden, // 아직 나타나지 않았다
        Ready,  // 자원을 받는다
        Done,   // 다 채워 불이 켜졌다
    }

    #region ===== 인스펙터 설정 =====

    [SerializeField, Tooltip("자원을 받을 수 있게 되면 나타나는 모델")]
    private GameObject _body;

    [SerializeField, Tooltip("다 채우면 켜는 불빛 (Light, 발광 머티리얼 오브젝트, 빛기둥 등)")]
    private GameObject _lightOn;

    [SerializeField, Min(0.01f), Tooltip("자원 1개를 넣는 간격(초). 명세서: 0.1초")]
    private float _depositInterval = 0.1f;

    #endregion ===== 인스펙터 설정 =====

    #region ===== 필드 =====

    private SphereCollider _trigger;
    private Collider _playerBody;
    private PlayerInventory _inventory;
    private double _nextDepositTime;
    private bool _isSubscribed;
    private ZoneManager _zone;

    #endregion ===== 필드 =====

    #region ===== 프로퍼티와 이벤트 =====

    /// <summary> YSW : 이 시설이 속한 구역 ID </summary>
    public abstract int ZoneId { get; }

    public SiteState State { get; private set; } = SiteState.Hidden;

    /// <summary> YSW : 사령관이 위에 서서 자원을 넣고 있는지 </summary>
    public bool IsDepositing => _inventory != null;

    /// <summary> YSW : 자원을 받는 범위의 반지름(월드 단위) </summary>
    public float DepositRadius
    {
        get
        {
            SphereCollider trigger = _trigger != null ? _trigger : GetComponent<SphereCollider>();
            Vector3 scale = transform.lossyScale;
            return trigger.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        }
    }

    /// <summary> YSW : 보이는 단계가 바뀌면 (이전, 다음) 단계를 보낸다. 연출을 붙일 때 쓴다. 불러오기로 맞출 때는 오지 않는다 </summary>
    public event Action<SiteState, SiteState> OnStateChanged;

    /// <summary> YSW : 자원이 들어가면 (자원 종류, 넣은 양 합계)를 보낸다. 표지가 숫자를 바꿀 때 쓴다 </summary>
    public event Action<CurrencyType, int> OnDeposited;

    /// <summary> YSW : 구역 상태를 가진 매니저. 끄는 중에는 null </summary>
    protected ZoneManager Zone => _zone != null ? _zone : Managers.Zone;

    #endregion ===== 프로퍼티와 이벤트 =====

    #region ===== 상속에서 채울 것 =====

    /// <summary> YSW : 구역 상태로 지금 보일 단계를 정한다 </summary>
    protected abstract SiteState EvaluateState();

    /// <summary> YSW : 이 시설이 지금 받는 자원인지 </summary>
    protected abstract bool CanDeposit(CurrencyType type);

    /// <summary> YSW : 자원 1개를 넣고 성공 여부를 돌려준다 </summary>
    protected abstract bool TryDeposit(CurrencyType type);

    /// <summary> GYH : 크레딧 비용을 낸다. 받지 않는 시설은 false </summary>
    protected virtual bool TryDepositCredit()
    {
        return false;
    }

    /// <summary> YSW : 다 채워야 하는 자원 목록 </summary>
    public abstract List<CurrencyCost> GetCosts();

    /// <summary> YSW : 지금까지 넣은 해당 자원의 양 </summary>
    public abstract int GetDeposited(CurrencyType type);

    /// <summary> YSW : 구역 매니저 말고 더 들을 이벤트를 건다 </summary>
    protected virtual void OnSubscribeEvents(ZoneManager zone)
    {
    }

    /// <summary> YSW : OnSubscribeEvents에서 건 이벤트를 푼다. 끄는 중이면 zone은 null </summary>
    protected virtual void OnUnsubscribeEvents(ZoneManager zone)
    {
    }

    #endregion ===== 상속에서 채울 것 =====

    #region ===== 유니티 생명주기 =====

    /// <summary> YSW : 컴포넌트를 붙이면 B의 납품대처럼 고정 트리거로 맞춘다 </summary>
    private void Reset()
    {
        GetComponent<SphereCollider>().isTrigger = true;
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void Awake()
    {
        _trigger = GetComponent<SphereCollider>();
        _trigger.isTrigger = true;
    }

    private void Start()
    {
        SubscribeEvents();
        Refresh(isLoad: true);
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    private void OnDisable()
    {
        ClearDepositor();
    }

    #endregion ===== 유니티 생명주기 =====

    #region ===== 이벤트 =====

    private void SubscribeEvents()
    {
        _zone = Managers.Zone;

        if (_zone != null)
        {
            _zone.OnZoneOpened += HandleZoneOpened;
            _zone.OnStateLoaded += HandleStateLoaded;
        }

        OnSubscribeEvents(_zone);
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _isSubscribed = false;

        // 매니저를 새로 만들지 않게 구독할 때 잡아 둔 것으로 푼다
        if (_zone != null)
        {
            _zone.OnZoneOpened -= HandleZoneOpened;
            _zone.OnStateLoaded -= HandleStateLoaded;
        }

        OnUnsubscribeEvents(_zone);
        _zone = null;
    }

    /// <summary> YSW : 다른 구역이 열려도 먼저 열어야 하는 구역 조건이 바뀌므로 매번 확인한다 </summary>
    private void HandleZoneOpened(int zoneId)
    {
        Refresh(isLoad: false);
    }

    private void HandleStateLoaded()
    {
        Refresh(isLoad: true);
    }

    #endregion ===== 이벤트 =====

    #region ===== 상태 =====

    /// <summary> YSW : 보일 단계를 다시 정하고 모델, 불빛, 트리거를 맞춘다 </summary>
    protected void Refresh(bool isLoad)
    {
        SiteState next = EvaluateState();
        SiteState previous = State;
        State = next;

        if (_body != null)
        {
            _body.SetActive(next != SiteState.Hidden);
        }

        if (_lightOn != null)
        {
            _lightOn.SetActive(next == SiteState.Done);
        }

        _trigger.enabled = next == SiteState.Ready;

        if (next != SiteState.Ready)
        {
            ClearDepositor();
        }

        // 불러오기로 맞춘 단계에는 연출을 다시 틀지 않는다
        if (!isLoad && previous != next)
        {
            RaiseStateChanged(previous, next);
        }
    }

    private void RaiseStateChanged(SiteState previous, SiteState next)
    {
        try
        {
            OnStateChanged?.Invoke(previous, next);
        }
        catch (Exception exception)
        {
            CPrint.Error($"[{GetType().Name}] 단계 변경을 받는 쪽에서 예외가 났습니다.\n{exception}");
        }
    }

    /// <summary> YSW : 구역 매니저가 이 시설에 투입을 알리면 상속한 쪽이 부른다. 테스트 메뉴로 넣은 것도 표지에 반영된다 </summary>
    protected void RaiseDeposited(CurrencyType type, int deposited)
    {
        try
        {
            OnDeposited?.Invoke(type, deposited);
        }
        catch (Exception exception)
        {
            CPrint.Error($"[{GetType().Name}] 투입을 받는 쪽에서 예외가 났습니다.\n{exception}");
        }
    }

    #endregion ===== 상태 =====

    #region ===== 자원 투입 =====

    /// <summary> YSW : 사령관이 들어온 때부터 첫 투입까지의 시간을 잰다 </summary>
    private void OnTriggerEnter(Collider other)
    {
        BeginDeposit(other);
    }

    private void BeginDeposit(Collider other)
    {
        if (State == SiteState.Ready && !other.isTrigger && other.CompareTag(TagKey.Player)
            && other.TryGetComponent(out PlayerInventory inventory))
        {
            _playerBody = other;
            _inventory = inventory;
            _nextDepositTime = Time.fixedTimeAsDouble + _depositInterval;
        }
    }

    /// <summary> YSW : 사령관이 위에 서 있는 동안 간격마다 필요한 자원을 1개씩 넣는다 </summary>
    private void OnTriggerStay(Collider other)
    {
        if (State != SiteState.Ready || other.isTrigger)
        {
            return;
        }

        if (_playerBody == null)
        {
            BeginDeposit(other);
        }

        double now = Time.fixedTimeAsDouble;

        if (other != _playerBody || _inventory == null || now < _nextDepositTime)
        {
            return;
        }

        _nextDepositTime = Math.Max(_nextDepositTime + _depositInterval, now);
        TryDepositOne(_inventory);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == _playerBody)
        {
            ClearDepositor();
        }
    }

    private void ClearDepositor()
    {
        _playerBody = null;
        _inventory = null;
    }

    /// <summary> YSW : 등짐에서 이 시설에 필요한 자원 1개를 꺼내 넣는다. 넣지 못하면 등짐에 돌려놓는다 </summary>
    public bool TryDepositOne(PlayerInventory inventory)
    {
        if (inventory == null || Zone == null)
        {
            return false;
        }

        // 크레딧은 등짐이 비어도 납부
        if (TryDepositCredit())
        {
            return true;
        }

        if (inventory.TotalQuantity == 0)
        {
            return false;
        }

        for (int row = 0; row < inventory.Rows; row++)
        {
            for (int column = 0; column < inventory.Columns; column++)
            {
                InventoryItem item = inventory.GetItem(column, row);

                if (!TryGetCurrencyType(item, out CurrencyType type) || !CanDeposit(type))
                {
                    continue;
                }

                int quantity = inventory.GetQuantity(column, row);

                if (!inventory.TryTakeStack(column, row, item, quantity, 1))
                {
                    continue;
                }

                // 다 채우면 이 안에서 구역 매니저가 알려 Refresh가 돈다
                if (TryDeposit(type))
                {
                    return true;
                }

                // 꺼낸 자원이 사라지지 않게 돌려놓는다
                inventory.AddItems(item, 1);
                return false;
            }
        }

        return false;
    }

    /// <summary> YSW : 아이템 ID를 재화 이름으로 읽는다. 예: crystal → Crystal </summary>
    public static bool TryGetCurrencyType(InventoryItem item, out CurrencyType type)
    {
        type = CurrencyType.None;

        if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
        {
            return false;
        }

        if (!Enum.TryParse(item.ItemId.Trim(), true, out type) || !Enum.IsDefined(typeof(CurrencyType), type))
        {
            type = CurrencyType.None;
            return false;
        }

        // 크레딧은 등짐에 들지 않는다
        return type != CurrencyType.None && type != CurrencyType.Credit;
    }

    #endregion ===== 자원 투입 =====
}
