using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 자원 노드 저장량 관리, 공유 채집 및 고갈/재생성 처리 </summary>
public class ResourceNode : MonoBehaviour
{
	#region ==== 상수 ====
	private const string VisualChildName = "Visual";
	#endregion

	#region ==== 인스펙터 ====
	[Header("테이블 및 연출 설정")]
	[SerializeField] private int _nodeTableId = 1;
	[SerializeField] private NodeVisualSO _visualConfig;
	#endregion

	#region ==== 필드 ====
	private NodeData _nodeData;
	private Transform _visualTransform;
	private Vector3 _initialVisualScale;
	private Vector3 _initialVisualLocalPos;

	private int _currentAmount;
	private bool _isDepleted;
    private bool _isTransferring;
	private float _respawnTimer;

	private Coroutine _scaleCoroutine;
	private Coroutine _shakeCoroutine;
    #endregion

    #region ==== 프로퍼티 ====
    public int NodeTableId => _nodeTableId;
    public CurrencyType ResourceType => _nodeData.Resource;
    public int CurrentAmount => _currentAmount;
    public int MaxAmount => _nodeData.MaxAmount;
    public bool IsDepleted => _isDepleted;
    public bool CanGather => isActiveAndEnabled && !_isTransferring && !_isDepleted && _currentAmount > 0;
    public float RespawnProgress => _isDepleted && _nodeData.RespawnTime > 0f ? 1f - Mathf.Clamp01(_respawnTimer / _nodeData.RespawnTime) : 1f;
    #endregion

    #region ==== 이벤트 ====
    public event Action<ResourceNode> OnDepleted;
	public event Action<ResourceNode> OnRespawned;
	public event Action<int, int> OnAmountChanged;
    #endregion

    #region ===== Unity 생명주기 =====
    private void Awake()
    {
        InitializeVisual();
        InitializeNodeData();
    }

    private void Update()
    {
        UpdateRespawnTimer();
    }

    private void OnDisable()
    {
        StopAllVisualCoroutines();
    }
    #endregion

    #region ===== 초기화 =====
    /// <summary> KMJ: 자식 Visual 트랜스폼 탐색 및 초기 트랜스폼 캐싱 </summary>
    private void InitializeVisual()
    {
        _visualTransform = gameObject.FindChild<Transform>(VisualChildName, recursive: true);

        if (_visualTransform != null)
        {
            _initialVisualScale = _visualTransform.localScale;
            _initialVisualLocalPos = _visualTransform.localPosition;
        }
        else
        {
            CPrint.Warning($"[ResourceNode] '{VisualChildName}' 자식 오브젝트를 찾을 수 없어 루트 트랜스폼을 사용합니다.");
            _visualTransform = transform;
            _initialVisualScale = transform.localScale;
            _initialVisualLocalPos = transform.localPosition;
        }
    }

    /// <summary> KMJ: CSV 테이블에서 노드 밸런스 데이터 로드 및 초기화 </summary>
    private void InitializeNodeData()
    {
        if (Managers.Table == null || Managers.Table.Node == null)
        {
            CPrint.Error("[ResourceNode] NodeTable이 등록되지 않았습니다.");
            return;
        }

        _nodeData = Managers.Table.Node.Get(_nodeTableId);

        if (_nodeData == null)
        {
            CPrint.Error($"[ResourceNode] ID({_nodeTableId})에 해당하는 NodeData가 없습니다.");
            return;
        }

        RefillNode();
    }
    #endregion

    #region ===== 공개 메서드 (채집 및 상태 제어) =====
    /// <summary> KMJ: 사령관 및 채집원이 공유 저장량에서 자원 1개를 채집 시도 </summary>
    public bool TryGather(out CurrencyType resourceType)
    {
        resourceType = _nodeData != null ? _nodeData.Resource : CurrencyType.None;

        if (!CanGather)
        {
            return false;
        }

        Consume(1);
        return true;
    }

    /// <summary> CDX : 노드 잔량 안에서 적재하고 실제로 들어간 수량만 소모한다 </summary>
    public int GatherInto(PlayerInventory inventory, InventoryItem item, int requested)
    {
        if (!CanGather || requested <= 0 || inventory == null || item == null)
        {
            return 0;
        }

        _isTransferring = true;
        try
        {
            int stored = inventory.AddItems(item, Mathf.Min(requested, _currentAmount));
            if (stored > 0)
            {
                Consume(stored);
            }
            return stored;
        }
        finally
        {
            _isTransferring = false;
        }
    }

    private void Consume(int amount)
    {
        _currentAmount -= amount;
        RaiseAmountChanged(_currentAmount, _nodeData.MaxAmount);
        PlayGatherShake();

        if (_currentAmount <= 0)
        {
            HandleDepletion();
        }
    }

    /// <summary> KMJ: 구역 개방 연출(FX-01) 등에서 노드를 즉시 솟아오르게 초기화 </summary>
    public void PlaySpawnPopUp()
    {
        if (_visualTransform == null)
        {
            return;
        }

        _visualTransform.localScale = Vector3.zero;
        StartScaleTransition(_initialVisualScale);
    }
    #endregion

    #region ===== 내부 로직 (고갈 및 재생) =====
    /// <summary> KMJ: 저장량 고갈 시 축소 연출 실행 및 재생 타이머 시작 </summary>
    private void HandleDepletion()
    {
        _currentAmount = 0;
        _isDepleted = true;
        _respawnTimer = _nodeData.RespawnTime;

        float targetRatio = _visualConfig != null ? _visualConfig.DepletedScaleRatio : 0.25f;
        StartScaleTransition(_initialVisualScale * targetRatio);

        RaiseDepleted();
    }

    /// <summary> KMJ: 고갈 상태일 때 재생성 타이머 갱신 </summary>
    private void UpdateRespawnTimer()
    {
        if (!_isDepleted)
        {
            return;
        }

        _respawnTimer -= Time.deltaTime;

        if (_respawnTimer <= 0f)
        {
            HandleRespawn();
        }
    }

    /// <summary> KMJ: 재생성 완료 시 저장량 복구 및 원래 크기로 복원 </summary>
    private void HandleRespawn()
    {
        RefillNode();
        StartScaleTransition(_initialVisualScale);
        RaiseRespawned();
    }

    /// <summary> KMJ: 저장량을 최대치로 채우고 고갈 플래그 해제 </summary>
    private void RefillNode()
    {
        _currentAmount = _nodeData.MaxAmount;
        _isDepleted = false;
        _respawnTimer = 0f;

        RaiseAmountChanged(_currentAmount, _nodeData.MaxAmount);
    }
    #endregion

    #region ===== 연출 코루틴 =====
    /// <summary> KMJ: 채집 시 타격 흔들림 연출 재생 </summary>
    private void PlayGatherShake()
    {
        if (_visualConfig == null || _visualTransform == null)
        {
            return;
        }

        if (_shakeCoroutine != null)
        {
            StopCoroutine(_shakeCoroutine);
            _visualTransform.localPosition = _initialVisualLocalPos;
        }

        _shakeCoroutine = StartCoroutine(CoShakeVisual());
    }

    /// <summary> KMJ: 목표 스케일로 부드럽게 보간 전환 시작 </summary>
    private void StartScaleTransition(Vector3 targetScale)
    {
        if (_visualTransform == null)
        {
            return;
        }

        if (_scaleCoroutine != null)
        {
            StopCoroutine(_scaleCoroutine);
        }

        _scaleCoroutine = StartCoroutine(CoScaleVisual(targetScale));
    }

    /// <summary> KMJ: 고갈/재생 스케일 보간 코루틴 </summary>
    private IEnumerator CoScaleVisual(Vector3 targetScale)
    {
        float duration = _visualConfig != null ? _visualConfig.ScaleTransitionDuration : 0.3f;
        Vector3 startScale = _visualTransform.localScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            _visualTransform.localScale = Vector3.Lerp(startScale, targetScale, t);
            yield return null;
        }

        _visualTransform.localScale = targetScale;
        _scaleCoroutine = null;
    }

    /// <summary> KMJ: 채집 흔들림 보간 코루틴 </summary>
    private IEnumerator CoShakeVisual()
    {
        float duration = _visualConfig.ShakeDuration;
        float strength = _visualConfig.ShakeStrength;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float damping = 1f - Mathf.Clamp01(elapsed / duration);
            Vector3 randomOffset = UnityEngine.Random.insideUnitSphere * (strength * damping);
            randomOffset.y = 0f;

            _visualTransform.localPosition = _initialVisualLocalPos + randomOffset;
            yield return null;
        }

        _visualTransform.localPosition = _initialVisualLocalPos;
        _shakeCoroutine = null;
    }

    /// <summary> KMJ: 비활성화 시 진행 중인 연출 코루틴 정리 및 위치 복구 </summary>
    private void StopAllVisualCoroutines()
    {
        if (_scaleCoroutine != null)
        {
            StopCoroutine(_scaleCoroutine);
            _scaleCoroutine = null;
        }

        if (_shakeCoroutine != null)
        {
            StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = null;
        }

        if (_visualTransform != null)
        {
            _visualTransform.localPosition = _initialVisualLocalPos;
        }
    }
    #endregion

    #region ===== 이벤트 발행 =====
    /// <summary> KMJ: 노드 고갈 이벤트 발행 </summary>
    private void RaiseDepleted()
    {
        OnDepleted?.Invoke(this);
    }

    /// <summary> KMJ: 노드 재생성 이벤트 발행 </summary>
    private void RaiseRespawned()
    {
        OnRespawned?.Invoke(this);
    }

    /// <summary> KMJ: 노드 잔여량 변경 이벤트 발행 </summary>
    private void RaiseAmountChanged(int current, int max)
    {
        OnAmountChanged?.Invoke(current, max);
    }
    #endregion
}
