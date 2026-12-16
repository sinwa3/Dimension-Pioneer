using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 소지 수량을 등에 쌓고 무거운 등짐의 이동 흔들림을 연출한다 </summary>
[RequireComponent(typeof(PlayerInventory), typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public sealed class PlayerCargoStack : MonoBehaviour
{
    [SerializeField, Tooltip("플레이어 등 뒤 적재 기점의 로컬 좌표")]
    private Vector3 _mountPosition = new Vector3(0f, 0.67f, -0.39f);

    [SerializeField, Min(0.01f), Tooltip("적재 큐브 한 변의 길이")]
    private float _cubeSize = 0.23f;

    private readonly List<PoolObj> _cubes = new();
    private Transform _mount;
    private PlayerInventory _inventory;
    private NavMeshAgent _agent;
    private bool _isHeavy;
    private float _phase;
    private float _angularFrequency;
    private float _peakAngle;

    /// <summary> CDX : 월드 표지가 등짐을 피할 수 있도록 흔들림을 반영한 최상단 위치를 제공한다 </summary>
    public Vector3 TopPosition => _mount.TransformPoint(Vector3.up * (_cubes.Count * _cubeSize));

    /// <summary> CDX : 인벤토리와 적재 기점을 준비한다 </summary>
    private void Awake()
    {
        InitializeStack();
    }

    /// <summary> CDX : 캐릭터에 고정된 공통 회전축을 생성한다 </summary>
    private void InitializeStack()
    {
        _inventory = GetComponent<PlayerInventory>();
        _agent = GetComponent<NavMeshAgent>();
        _mount = new GameObject("CargoMount").transform;
        _mount.SetParent(transform, false);
        _mount.localPosition = _mountPosition;
    }

    /// <summary> CDX : 보유량 변경을 구독하고 표시를 복원한다 </summary>
    private void OnEnable()
    {
        SubscribeEvents();
        HandleInventoryChanged();
    }

    // 부모 오브젝트 비활성화 도중에는 풀로 이동할 수 없으므로 종료 직전에 먼저 반환한다.
    private void OnApplicationQuit()
    {
        ReturnExcessCubes(0);
    }

    /// <summary> CDX : 구독을 해제하고 표시를 정리한다 </summary>
    private void OnDisable()
    {
        UnsubscribeEvents();
        ResetSway();
        if (gameObject.activeInHierarchy && !Managers.IsQuit)
        {
            ReturnExcessCubes(0);
        }
    }

    /// <summary> CDX : 인벤토리 변경을 구독한다 </summary>
    private void SubscribeEvents()
    {
        _inventory.OnInventoryChanged += HandleInventoryChanged;
    }

    /// <summary> CDX : 인벤토리 변경 구독을 해제한다 </summary>
    private void UnsubscribeEvents()
    {
        _inventory.OnInventoryChanged -= HandleInventoryChanged;
    }

    /// <summary> CDX : 수량 차이만큼 큐브를 대여하거나 반납하고 적재율을 계산한다 </summary>
    private void HandleInventoryChanged()
    {
        long count = _inventory.TotalQuantity;
        _isHeavy = count >= _inventory.GetCapacity() * 0.7m;
        ReturnExcessCubes(count);
        while (_cubes.Count < count)
        {
            PoolObj cube = Managers.Pool.Get(PoolKey.Path.CargoCube);
            if (cube == null)
            {
                return;
            }

            cube.transform.SetParent(_mount, false);
            cube.transform.localScale = Vector3.one * _cubeSize;
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localPosition = Vector3.up * ((_cubes.Count + 0.5f) * _cubeSize);
            _cubes.Add(cube);
        }
    }

    /// <summary> CDX : 꼭대기부터 남는 큐브를 소유 풀에 돌려준다 </summary>
    private void ReturnExcessCubes(long count)
    {
        while (_cubes.Count > count)
        {
            int last = _cubes.Count - 1;
            Managers.Pool.Return(_cubes[last]);
            _cubes.RemoveAt(last);
        }
    }

    /// <summary> CDX : 이동이 반영된 뒤 등짐 기울기를 갱신한다 </summary>
    private void LateUpdate()
    {
        UpdateSway();
    }

    /// <summary> CDX : 실제 이동 방향과 역방향으로 진폭과 주기를 바꿔가며 기울인다 </summary>
    private void UpdateSway()
    {
        Vector3 velocity = Vector3.ProjectOnPlane(_agent.velocity, transform.up);
        if (!_isHeavy || velocity.sqrMagnitude < 0.0001f)
        {
            ResetSway();
            return;
        }

        if (_angularFrequency == 0f || _phase >= Mathf.PI * 2f)
        {
            _phase %= Mathf.PI * 2f;
            _angularFrequency = Random.Range(8f, 14f);
            _peakAngle = Random.Range(4f, 10f);
        }

        _phase += Time.deltaTime * _angularFrequency;
        Vector3 direction = transform.InverseTransformDirection(velocity.normalized);
        Vector3 axis = Vector3.Cross(Vector3.up, direction);
        _mount.localRotation = Quaternion.AngleAxis(Mathf.Sin(_phase) * _peakAngle, axis);
    }

    /// <summary> CDX : 정지하거나 가벼워지면 수직으로 세운다 </summary>
    private void ResetSway()
    {
        _phase = 0f;
        _angularFrequency = 0f;
        _mount.localRotation = Quaternion.identity;
    }
}
