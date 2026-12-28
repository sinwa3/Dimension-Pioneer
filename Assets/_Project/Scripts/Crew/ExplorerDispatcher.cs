using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary> GYH : 쉬는 탐사원을 탐사할 구역의 깃발로 보낸다 </summary>
public class ExplorerDispatcher : MonoBehaviour
{
    private const float CheckInterval = 1f;

    // 0이면 두 명만 모여도 서로 밀려 도착 X
    private const float StoppingDistance = 2f;

    [Header("탐사를 마치고 돌아올 곳")]
    [SerializeField] private Transform _returnPoint;

    private CrewRoster _crewRoster;
    private ExplorationFlag[] _flags = { };
    private ExploreAgent[] _explorers = { };
    private float _checkTimer;

    private void Start()
    {
        InitializeReferences();
    }

    private void Update()
    {
        UpdateDispatch();
    }

    private void InitializeReferences()
    {
        _crewRoster = FindObjectOfType<CrewRoster>();

        if (_crewRoster == null || _returnPoint == null)
        {
            CPrint.Error("[ExplorerDispatcher] CrewRoster나 돌아올 곳이 없어 탐사원을 보내지 않습니다.");
            enabled = false;
            return;
        }

        _flags = FindObjectsOfType<ExplorationFlag>(true);
        Array.Sort(_flags, (a, b) => a.ZoneId.CompareTo(b.ZoneId));
    }

    private void UpdateDispatch()
    {
        _checkTimer -= Time.deltaTime;

        if (_checkTimer > 0f)
        {
            return;
        }

        _checkTimer = CheckInterval;

        RefreshExplorers();

        ExplorationFlag flag = FindTargetFlag();

        if (flag == null)
        {
            return;
        }

        foreach (ExploreAgent explorer in _explorers)
        {
            // 쉬는 탐사원만 출발
            explorer.TryAssignExploration(flag.ZoneId, flag.Waypoint, _returnPoint);
        }
    }

    /// <summary> GYH : 고용하거나 다시 스폰한 탐사원이 있으면 목록을 새로 찾는다 </summary>
    private void RefreshExplorers()
    {
        if (_explorers.Length == _crewRoster.ExplorerHiredCount && !Array.Exists(_explorers, explorer => explorer == null))
        {
            return;
        }

        _explorers = FindObjectsOfType<ExploreAgent>();

        foreach (ExploreAgent explorer in _explorers)
        {
            explorer.GetComponent<NavMeshAgent>().stoppingDistance = StoppingDistance;
        }
    }

    /// <summary> GYH : 탐사가 덜 끝난 구역 중 번호가 가장 낮은 깃발을 반환한다. 없으면 null </summary>
    private ExplorationFlag FindTargetFlag()
    {
        return Array.Find(_flags, flag => flag != null && Managers.Exploration.IsZoneFlagAccessible(flag.ZoneId)
            && Managers.Exploration.GetProgress(flag.ZoneId) < 1f);
    }
}
