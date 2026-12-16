using System;
using UnityEngine;

/// <summary> YSW : 구역 경계의 조명탑. 탐사도 100%에 나타나고, 사령관이 위에 서 있으면 등짐에서 필요한 자원만 받는다 </summary>
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
[DisallowMultipleComponent]
public sealed class ZoneLighthouse : MonoBehaviour
{
    /// <summary> YSW : 조명탑이 보이는 단계 </summary>
    public enum LighthouseState
    {
        Hidden, // 탐사도가 아직 100%가 아니다
        Ready,  // 자원을 받는다
        Lit,    // 구역이 열려 불이 켜졌다
    }

    #region ===== 인스펙터 설정 =====

    [SerializeField, Min(1), Tooltip("열 구역 ID (Zone.csv)")]
    private int _zoneId = 2;

    [SerializeField, Tooltip("탐사도 100%가 되면 나타나는 조명탑 모델")]
    private GameObject _body;

    [SerializeField, Tooltip("구역이 열리면 켜는 불빛 (Light, 발광 머티리얼 오브젝트 등)")]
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
    private ExplorationManager _exploration;

    #endregion ===== 필드 =====

    #region ===== 프로퍼티와 이벤트 =====

    public int ZoneId => _zoneId;
    public LighthouseState State { get; private set; } = LighthouseState.Hidden;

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

    /// <summary> YSW : 보이는 단계가 바뀌면 (이전, 다음) 단계를 보낸다. 연출을 붙일 때 쓴다 </summary>
    public event Action<LighthouseState, LighthouseState> OnStateChanged;

    #endregion ===== 프로퍼티와 이벤트 =====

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
        Subscribe();
        Refresh(isLoad: true);
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void OnDisable()
    {
        ClearDepositor();
    }

    #endregion ===== 유니티 생명주기 =====

    #region ===== 이벤트 =====

    private void Subscribe()
    {
        ZoneManager zone = Managers.Zone;
        if (zone != null)
        {
            zone.OnZoneOpened += HandleZoneOpened;
            zone.OnStateLoaded += HandleStateLoaded;
        }

        // 탐사도는 D의 Managers.Exploration이 갖고 있다
        _exploration = Managers.Exploration;
        if (_exploration != null)
        {
            _exploration.OnExplorationUpdated += HandleExplorationUpdated;
        }

        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _isSubscribed = false;

        // 게임을 끌 때 Managers를 새로 만들지 않게 확인한다
        if (!Managers.IsQuit)
        {
            ZoneManager zone = Managers.Zone;
            if (zone != null)
            {
                zone.OnZoneOpened -= HandleZoneOpened;
                zone.OnStateLoaded -= HandleStateLoaded;
            }
        }

        if (_exploration != null)
        {
            _exploration.OnExplorationUpdated -= HandleExplorationUpdated;
            _exploration = null;
        }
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

    private void HandleExplorationUpdated(int zoneId, float progress, FogState fogState)
    {
        if (zoneId == _zoneId)
        {
            Refresh(isLoad: false);
        }
    }

    #endregion ===== 이벤트 =====

    #region ===== 상태 =====

    /// <summary> YSW : 구역 개방 여부와 탐사도로 보이는 단계를 정한다 </summary>
    private void Refresh(bool isLoad)
    {
        LighthouseState next = EvaluateState();
        LighthouseState previous = State;
        State = next;

        if (_body != null)
        {
            _body.SetActive(next != LighthouseState.Hidden);
        }

        if (_lightOn != null)
        {
            _lightOn.SetActive(next == LighthouseState.Lit);
        }

        _trigger.enabled = next == LighthouseState.Ready;
        if (next != LighthouseState.Ready)
        {
            ClearDepositor();
        }

        // 불러오기로 맞춘 단계에는 연출을 다시 틀지 않는다
        if (!isLoad && previous != next)
        {
            RaiseStateChanged(previous, next);
        }
    }

    private LighthouseState EvaluateState()
    {
        ZoneManager zone = Managers.Zone;
        if (zone == null)
        {
            return LighthouseState.Hidden;
        }

        if (zone.IsOpened(_zoneId))
        {
            return LighthouseState.Lit;
        }

        return zone.CanExplore(_zoneId) && IsExplorationComplete()
            ? LighthouseState.Ready
            : LighthouseState.Hidden;
    }

    /// <summary> YSW : 탐사도는 D의 ExplorationManager가 갖고 있다 </summary>
    private bool IsExplorationComplete()
    {
        return _exploration != null && _exploration.GetProgress(_zoneId) >= 1f;
    }

    private void RaiseStateChanged(LighthouseState previous, LighthouseState next)
    {
        try
        {
            OnStateChanged?.Invoke(previous, next);
        }
        catch (Exception exception)
        {
            CPrint.Error($"[ZoneLighthouse] 단계 변경을 받는 쪽에서 예외가 났습니다.\n{exception}");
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
        if (State == LighthouseState.Ready && !other.isTrigger && other.CompareTag(TagKey.Player)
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
        if (State != LighthouseState.Ready || other.isTrigger)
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

    /// <summary> YSW : 등짐에서 이 조명탑에 필요한 자원 1개를 꺼내 넣는다. 넣지 못하면 등짐에 돌려놓는다 </summary>
    public bool TryDepositOne(PlayerInventory inventory)
    {
        ZoneManager zone = Managers.Zone;
        if (inventory == null || zone == null || inventory.TotalQuantity == 0)
        {
            return false;
        }

        for (int row = 0; row < inventory.Rows; row++)
        {
            for (int column = 0; column < inventory.Columns; column++)
            {
                InventoryItem item = inventory.GetItem(column, row);
                if (!TryGetCurrencyType(item, out CurrencyType type) || !zone.CanDeposit(_zoneId, type))
                {
                    continue;
                }

                int quantity = inventory.GetQuantity(column, row);
                if (!inventory.TryTakeStack(column, row, item, quantity, 1))
                {
                    continue;
                }

                // 구역이 열리면 이 안에서 OnZoneOpened가 와서 조명탑이 Lit이 된다
                if (zone.TryDeposit(_zoneId, type, 1))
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

    #region ===== 인스펙터 단독 테스트용 ContextMenu =====

#if UNITY_EDITOR
    [ContextMenu("Test: 이 구역 탐사도 100%")]
    private void TestCompleteExploration()
    {
        Managers.Exploration?.SetProgress(_zoneId, 1f);
    }

    [ContextMenu("Test: 필요한 자원 1개씩 넣기")]
    private void TestDepositOneEach()
    {
        ZoneData data = Managers.Table?.Zone?.Get(_zoneId);
        if (data == null)
        {
            return;
        }

        foreach (CurrencyCost cost in data.GetCosts())
        {
            Managers.Zone.TryDeposit(_zoneId, cost.Type, 1);
        }
    }

    [ContextMenu("Test: 남은 자원 모두 넣기")]
    private void TestFillAll()
    {
        ZoneData data = Managers.Table?.Zone?.Get(_zoneId);
        if (data == null)
        {
            return;
        }

        foreach (CurrencyCost cost in data.GetCosts())
        {
            int remaining = Managers.Zone.GetRemaining(_zoneId, cost.Type);
            if (remaining > 0)
            {
                Managers.Zone.TryDeposit(_zoneId, cost.Type, remaining);
            }
        }
    }
#endif

    #endregion ===== 인스펙터 단독 테스트용 ContextMenu =====
}
