using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 플레이어가 노드 반경에 멈춰 있는 동안 주기적으로 자원을 적재한다 </summary>
[RequireComponent(typeof(PlayerInventory), typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public sealed class PlayerGathering : MonoBehaviour
{
    // 채집 소리 크기
    private const float GatheringVolume = 0.2f;

    private readonly GatheringTable _settings = new();
    private PlayerInventory _inventory;
    private NavMeshAgent _agent;
    private GatheringNode _currentNode;
    private CommanderUpgrades _upgrades;
    private float _elapsed;
    private SoundManager _gatheringSound;
    public bool IsGathering => isActiveAndEnabled && _currentNode != null;
    public GatheringNode CurrentNode => IsGathering ? _currentNode : null;

    /// <summary> CDX : 인벤토리와 채집 설정을 준비한다 </summary>
    private void Awake()
    {
        InitializeGathering();
    }

    /// <summary> CDX : 필요한 컴포넌트를 캐싱하고 테이블을 로드한다 </summary>
    private void InitializeGathering()
    {
        _inventory = GetComponent<PlayerInventory>();
        _agent = GetComponent<NavMeshAgent>();
        _upgrades = GetComponent<CommanderUpgrades>();
        _settings.Load();
    }

    /// <summary> CDX : 현재 위치의 채집 시간을 갱신한다 </summary>
    private void Update()
    {
        UpdateGathering(Time.deltaTime);
    }

    /// <summary> CDX : 채집이 중단되면 진행 시간을 초기화한다 </summary>
    private void OnDisable()
    {
        StopGatheringSound();
        _currentNode = null;
        _elapsed = 0f;
    }

    /// <summary> CDX : 같은 노드에 머문 시간만 계산하여 채집량을 지급한다 </summary>
    private void UpdateGathering(float deltaTime)
    {
        Vector3 velocity = _agent.velocity;
        velocity.y = 0f;
        GatheringNode node = velocity.sqrMagnitude < 0.0001f ? FindNearestNode(transform.position) : null;
        if (node != _currentNode || node == null)
        {
            _currentNode = node;
            _elapsed = 0f;
        }

        if (node == null || deltaTime <= 0f)
        {
            StopGatheringSound();
            return;
        }

        if (_gatheringSound == null)
        {
            _gatheringSound = Managers.Sound;
            _gatheringSound?.PlaySfx(SoundKey.Name.SfxType.Gathering_Stone, GatheringVolume, maxAudioSourceCount: 1);
        }

        GatheringData data = _settings.Map[node.SettingsId];
        float interval = data.Interval * Mathf.Max(0.01f, 1f + (_upgrades?.Bonus(CommanderStat.GatheringInterval) ?? 0f));
        _elapsed += deltaTime;
        if (_elapsed < interval)
        {
            return;
        }

        int ticks = Mathf.FloorToInt(_elapsed / interval);
        _elapsed %= interval;
        int amount = (int)System.Math.Min(int.MaxValue, (long)ticks * data.Amount);
        int stored = node.GatherInto(_inventory, amount);
        if (stored > 0 && TryGetComponent(out PlayerFloatingFeedback feedback))
        {
            feedback.ShowItem(node.Item, stored);
        }
        if (!node.CanGather)
        {
            _currentNode = null;
            _elapsed = 0f;
            StopGatheringSound();
            return;
        }
        _gatheringSound?.PlaySfx(SoundKey.Name.SfxType.Gathering_Stone, GatheringVolume, maxAudioSourceCount: 1);
    }

    /// <summary> CDX : 채집지를 떠나거나 채집이 일시정지되면 재생 중인 효과음을 끈다 </summary>
    private void StopGatheringSound()
    {
        if (_gatheringSound != null)
        {
            _gatheringSound.StopSfx(SoundKey.Name.SfxType.Gathering_Stone);
            _gatheringSound = null;
        }
    }

    /// <summary> CDX : 채집 반경이 겹치면 가장 가까운 유효 노드를 선택한다 </summary>
    public GatheringNode FindNearestNode(Vector3 position)
    {
        GatheringNode nearest = null;
        float nearestSquared = float.PositiveInfinity;
        var nodes = GatheringNode.ActiveNodes;
        for (int i = 0; i < nodes.Count; i++)
        {
            GatheringNode node = nodes[i];
            if (!node.CanGather || node.Item == null || !_settings.Map.TryGetValue(node.SettingsId, out GatheringData data)
                || data.Radius <= 0f || data.Interval <= 0f || data.Amount <= 0)
            {
                continue;
            }

            float squared = (position - node.transform.position).sqrMagnitude;
            if (squared <= data.Radius * data.Radius && squared < nearestSquared)
            {
                nearestSquared = squared;
                nearest = node;
            }
        }

        return nearest;
    }
}
