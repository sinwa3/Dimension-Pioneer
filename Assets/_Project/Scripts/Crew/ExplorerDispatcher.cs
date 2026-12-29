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

        /// KMG : 미해방 구역 내부에 다수의 탐사 포인트 설치 후 변수로 할당
        Transform wayPoint = null;

        foreach (ExploreAgent explorer in _explorers)
        {
            // 쉬는 탐사원만 출발
            if (flag.ExplorePoints == null || flag.ExplorePoints.Length == 0)
            {
                if(IsExploringPoint(flag.Waypoint))
                {
                    continue;
                }

                wayPoint = flag.Waypoint;
            }

            else
            {
                /// KMG : 중복 탐사 포인트 방지를 위한 장치

                Transform[] emptyPoint = new Transform[flag.ExplorePoints.Length];
                int candidateCount = 0;

                for (int i = 0; i < flag.ExplorePoints.Length; i++)
                {
                    bool isExploring = IsExploringPoint(flag.ExplorePoints[i]);

                    if (!isExploring && flag.ExplorePoints[i] != null)
                    {
                        emptyPoint[candidateCount] = flag.ExplorePoints[i];
                        candidateCount++;
                    }
                }

                if (candidateCount == 0)
                {
                    continue;
                }

                Array.Resize<Transform>(ref emptyPoint, candidateCount);

                wayPoint = RandomPoint(emptyPoint);
            }
   
            explorer.TryAssignExploration(flag.ZoneId, wayPoint, _returnPoint);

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

    /// <summary> KMG
    /// 랜덤 난수를 뽑고, 난수에 해당하는 탐사포인트 배열의 지점을 지정
    /// </summary>
    /// <param name="explorePoints"></param>
    /// <returns></returns>
    private Transform RandomPoint(Transform[] explorePoints)
    {
        System.Random rand = new System.Random();
        int numA = rand.Next(0, explorePoints.Length);
        return explorePoints[numA];
    }

    /// <summary> KMG
    /// 탐사 포인트를 받아서 현재 탐사원에게 지정된 탐사 포인트인지 확인하는 함수
    /// </summary>
    /// <param name="explorePoint"></param>
    /// <returns></returns>
    private bool IsExploringPoint(Transform explorePoint)
    {
        for (int i = 0; i < _explorers.Length; i++)
        {
            if(_explorers[i].ExplorePoint == explorePoint)
            {
                return true;
            }
        }

        return false;
    }
}
