using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EUpgradableState
{
    Fail,
    MaxLevel,
    ZoneLocked,
    NotEnoughCurrency,
    Allowed,
    Success
}

public class CrewUpgrade : MonoBehaviour
{
    // 내부 변수
    int _gathererLevel = 0;
    int _explorerLevel = 0;

    // 프로퍼티

    public int GathererLevel => _gathererLevel;
    public int ExplorerLevel => _explorerLevel;

    /// <summary> GYH : 강화 단계가 오른 직후 알림 </summary>
    public event Action OnCrewUpgraded;

    // GYH : 강화 화면에서 다음 비용을 보여 주려고 public
    public static bool TryNextUpgradeCostJugdement(CrewUpgradeData data, int currentLevel, out List<CurrencyCost> costs)
    {            
        costs = new List<CurrencyCost>();

        if (currentLevel >= data.MaxLevel)
        { 
            return false;
        }

        // 다음 레벨 구하기
        int nextLevel = currentLevel + 1;

        int needCredit;
        int needOre;
        
        // 업그레이드에 필요한 크레딧 구하기
        
        float creditMul = Mathf.Pow(data.CreditCostGrowth, currentLevel);

        needCredit = Mathf.RoundToInt(data.BaseCreditCost * creditMul);

        // 업그레이드에 필요한 광석 갯수 구하기

        float oreMul = data.OreCostPerLevel * nextLevel;

        needOre = Mathf.RoundToInt(oreMul);

        costs.Add(new CurrencyCost(CurrencyType.Credit, needCredit));
        costs.Add(new CurrencyCost(CurrencyType.Ore, needOre));
      
        return true;

    }

    private EUpgradableState CheckUpgradable(CrewUpgradeData data, int currentLevel)
    {
        // 최대 레벨 달성 시 업그레이드 불가
        if(currentLevel >= data.MaxLevel)
        {
            CPrint.Log("이미 최대 레벨, 업그레이드 불가");
            return EUpgradableState.MaxLevel;
        }

        // 조건에 맞는 구역 미 해금 시 업그레이드 불가
        if(!Managers.Zone.IsOpened(data.RequiredZoneId))
        {
            CPrint.Log("구역 조건 해금 미달성, 업그레이드 불가");
            return EUpgradableState.ZoneLocked;
        }

        // 함수가 채운 비용 목록을 받고
        bool canNextLevel = TryNextUpgradeCostJugdement(data, currentLevel, out var costs);

        // 가격 자체가 출력이 되는지 -> 가격이 출력이 안되는 상태다 -> 최대 레벨에 달성했다.
        if(!canNextLevel)
        {
            CPrint.Log("이미 최대 레벨, 업그레이드 불가");
            return EUpgradableState.MaxLevel;
        }

        // 그 코스트를 지불할 수 있는 상태인지 -> 지불할 수 없다 -> 코스트를 지불할 자원이 부족하다.
        bool canAfford = Managers.Currency.CanSpend(costs);
        if(!canAfford)
        {
            CPrint.Log("재화 부족, 업그레이드 불가");
            return EUpgradableState.NotEnoughCurrency;
        }

        // 다 통과하면 업그레이드 허용
        return EUpgradableState.Allowed;

    }

    public EUpgradableState TryUpgrade(CrewUpgradeData data)
    {
        if (data == null || data.Role != ECrewType.Gatherer && data.Role != ECrewType.Explorer)
        {
            return EUpgradableState.Fail;
        }

        int crewLevel;

        if(data.Role == ECrewType.Gatherer)
        {
            crewLevel = _gathererLevel;
        }

        else
        {
            crewLevel = _explorerLevel;
        }

        EUpgradableState state = CheckUpgradable(data, crewLevel);

        // 업그레이드 상태 확인하고
        if (state != EUpgradableState.Allowed)
        {
            return state;
        }

        // 비용 목록 받고
        bool checkCosts = TryNextUpgradeCostJugdement(data, crewLevel, out var costs);

        if(checkCosts == false)
        {
            // 비용 조회 실패
            return EUpgradableState.MaxLevel;
        }

        // 결제 후
        bool paid = Managers.Currency.TrySpend(costs);
        if(paid == false)
        {
            // 결제 실패
            return EUpgradableState.NotEnoughCurrency;
        }

        // 레벨 올리고
        if (data.Role == ECrewType.Gatherer)
        {
            _gathererLevel++;
        }

        else if( data.Role == ECrewType.Explorer)
        {
            _explorerLevel++;
        }

        OnCrewUpgraded?.Invoke();

        // 성공 상태로 변경
        return EUpgradableState.Success;
       
    }   

    /// <summary> GYH : 저장된 강화 단계를 불러온다 </summary>
    public void Import(CrewSaveData saveData)
    {
        _gathererLevel = saveData.GathererUpgradeLevel;
        _explorerLevel = saveData.ExplorerUpgradeLevel;
    }
}
