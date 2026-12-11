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

    [Header("대원 모델 프리팹")]
    [SerializeField] private GameObject[] _crewPrefab;

    [Header("테스트용 보유한 침대 개수")]
    [SerializeField] private int _bedCount = 3;

    [Header("테스트용 같은 채집원 고용 인원 수")]
    [SerializeField] private int _gathererHiredCount = 0;

    [Header("테스트용 같은 탐사원 고용 인원 수")]
    [SerializeField] private int _explorerHiredCount = 0;

    [Header("테스트용 현재 크루원 수")]
    [SerializeField] private int _crewCount = 0;


    #endregion

    private ECrewHirableState state;


    private void Awake()
    {
        if(_spawnPoint != null)
        {
            CPrint.Warning("[CrewRoster] 대원 스폰 포인트 참조가 비어있다.");
            return;
        }

        if(_crewPrefab.Length <= 0)
        {
            CPrint.Warning("[CrewRoster] 대원 프리팹이 비어있다.");
            return;
        }
    }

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

    public ECrewHirableState CheckHirable(CrewData data)
    {
        if(_crewCount >= _bedCount)
        {
            CPrint.Log("여유 침대가 없습니다. 고용 불가");

            return ECrewHirableState.NotEnoughBed;
        }

        // TODO : 고용 시도 중인 대원이 탐사원인지 채집원인지에 따른 분기 필요

        int cost = GetHireCost(data, _gathererHiredCount);

        if(Managers.Currency.CanSpend(CurrencyType.Credit, cost) == false)
        {
           
            CPrint.Log("크레딧이 부족합니다. 고용 불가");

            return ECrewHirableState.NotEnoughCredit;

        }

        CPrint.Log("대원 고용 성공");
        return ECrewHirableState.Allow;
    }

    public void TryHire(CrewData data)
    {
        if(CheckHirable(data) != ECrewHirableState.Allow)
        {
            CPrint.Log("고용 불가능한 상태");
            return;
        }

        //TODO : 스폰위치랑 대원 프리팹 모델링이 연결되어 있는지 확인하고 NevMash 위에 있는지도 확인하기

        //TODO : 대원 스폰 시킨 후, 대원 현재 인원과 고용한 횟수 증가
        // _crewCount++;
        // 채집원 or 탐사원의 고용 횟수 추가
    }
}

