using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 고용 가능한 상태, 불가능한 상태를 열거형으로 선언
/// </summary>
public enum ECrewHirableState
{
    NotEnoughCredit,
    Allow,
    NotEnoughBed
}

public class CrewRoster : MonoBehaviour
{
    #region 인스펙터

    [Header("대원 스폰 포인트")]
    [SerializeField] private GameObject _spawnPoint;


    [Header("테스트용 같은 채집원 고용 인원 수")]
    [SerializeField] private int _gathererHiredCount = 0;

    [Header("테스트용 같은 탐사원 고용 인원 수")]
    [SerializeField] private int _explorerHiredCount = 0;

    [Header("테스트용 현재 크루원 수")]
    [SerializeField] private int _crewCount = 0;

    [Header("크루 업그레이드용")]
    [SerializeField] private CrewUpgrade _crewUpgrade;

    [Header("숙소 스크립트 참조")]
    [SerializeField] private Shelter _shelter;


    #endregion
    // 프로퍼티

    public int BedCount => _shelter.BedCount;
    public int GathererHiredCount => _gathererHiredCount;
    public int ExplorerHiredCount => _explorerHiredCount;
    public int CrewCount => _crewCount;



    // TODO : 침대 개수 등 매니저에서 처리되는 수들 연결하기 인스펙터 지우고

    /// <summary>
    /// 크루 데이터와 고용 횟수를 받아서 비용 올리는 함수
    /// </summary>
    /// <param name="data"></param>
    /// <param name="hireCost"></param>
    /// <returns></returns>
    public static int GetHireCost(CrewData data, int hireCount)
    {
        // 기본 고용 비용을 변수로 저장
        int basicCost = data.BaseHireCost;
        int finalCost = 0;

        float raiseRatio = data.HireCostGrowth;
        float multiplyValue = Mathf.Pow(raiseRatio, hireCount);

        // 최종 코스트 계산하기 : 기본 비용 x 증가율 ^ 고용 횟수
        finalCost = Mathf.RoundToInt(basicCost * multiplyValue);

        return finalCost;
    }

    /// <summary>
    /// 현재 대원이 고용 가능한 상태인지 확인하고 값을 계산하여 상태를 반환하는 함수
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    public ECrewHirableState CheckHirable(CrewData data)
    {
        if(_crewCount >= BedCount)
        {
            CPrint.Log("여유 침대가 없습니다. 고용 불가");

            return ECrewHirableState.NotEnoughBed;
        }

        // 데이터(대원)의 역할을 파악하고, 고용 횟수를 파악하여 코스트 계산
        int cost = GetHireCost(data, GetHiredCount(data.Role));

        if(Managers.Currency.CanSpend(CurrencyType.Credit, cost) == false)
        {
           
            CPrint.Log("크레딧이 부족합니다. 고용 불가");

            return ECrewHirableState.NotEnoughCredit;

        }

        return ECrewHirableState.Allow;
    }

    /// <summary>
    /// 고용 시도했을 때, 대원을 스폰시키고 비용을 차감하는 함수
    /// </summary>
    /// <param name="data"></param>
    public bool TryHire(CrewData data)
    {
        // 데이터가 들어오지 않았을 경우
        if (data == null)
        {
            return false;
        }

        // 탐사원도, 채집원도 아닐경우
        if (data.Role != ECrewType.Explorer && data.Role != ECrewType.Gatherer)
        {
            return false;
        }

        // 고용 불가능한 상태일경우
        if (CheckHirable(data) != ECrewHirableState.Allow)
        {
            CPrint.Log("고용 불가능한 상태");
            return false;
        }

        // 스폰 포인트가 안들어가 있을 경우
        if (_spawnPoint == null)
        {
            CPrint.Warning("[CrewRoster] 대원 스폰 포인트 참조가 비어있다.");
            return false;
        }

        // 키값이 없거나 빈공백일 경우
        if (data.PrefabKey == null || string.IsNullOrWhiteSpace(data.PrefabKey))
        {
            return false;
        }

        //TODO : NevMash 위에 있는지도 확인하기

        // 임시 경로를 담을 변수 만들고
        string path = ResourceKey.Path.Prefab + data.PrefabKey;

        int hiredCount = GetHiredCount(data.Role);
        int hireCost = GetHireCost(data, hiredCount);

        bool hirable = Managers.Currency.TrySpend(CurrencyType.Credit, hireCost);

        if(hirable == false)
        {
            return false;
        }

        else
        {       
            // 임시 프리팹 넣을 변수 만들고 스폰
            GameObject prefab = Managers.Resource.Spawn(path, _spawnPoint.transform.position, Quaternion.identity);

            if (prefab == null)
            {
                Managers.Currency.Add(CurrencyType.Credit, hireCost);
                return false;
            }

            // 탐사원일 경우
            if (data.Role == ECrewType.Explorer)
            {
                _explorerHiredCount++;
            }

            // 채집원일 경우
            else if(data.Role == ECrewType.Gatherer)
            {
                GatherAgent agent = prefab.GetComponent<GatherAgent>();

                if(agent == null)
                {
                    Destroy(prefab);
                    Managers.Currency.Add(CurrencyType.Credit, hireCost);
                    return false;
                }

                agent.Initialize(data, _crewUpgrade);

                _gathererHiredCount++;
            }

            

            _crewCount++;

            CPrint.Log("대원 고용 및 스폰 성공");

            return true;
        }



    }

    /// <summary>
    /// 대원의 ECrewType 받아서 현재 고용된 횟수의 값을 반환한다. 
    /// </summary>
    /// <param name="role"></param>
    /// <returns></returns>
    private int GetHiredCount(ECrewType role)
    {
        if (role == ECrewType.Explorer)
        {
            return _explorerHiredCount;
        }

        else if(role == ECrewType.Gatherer)
        {
            return _gathererHiredCount;
        }

        return 0;
    }
}

