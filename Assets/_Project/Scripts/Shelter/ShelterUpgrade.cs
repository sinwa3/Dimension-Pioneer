using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class ShelterUpgrade : MonoBehaviour
{
    // 내부 변수
    int _upgradeCount = 0;

    // 프로퍼티

    public int UpgradeCount => _upgradeCount;

    // 이벤트

    public event Action<int> OnShelterUpgraded;


    private bool TryGetNextUpgradeCost(out int upgradeCost)
    {
        ShelterUpgradeData _shelterUpgradeData;

        if(UpgradeCount >= 5)
        {
            upgradeCost = 0;
            return false;
        }

        int newCount = UpgradeCount;

        newCount++;

        _shelterUpgradeData = Managers.Table.ShelterUpgrade.Get(newCount);

        if( _shelterUpgradeData == null)
        {
            upgradeCost = 0;

            return false;
        }

        upgradeCost = _shelterUpgradeData.SporeCost;

        return true;
    }

    public bool TryUpgrade()
    {
        int sporeCost;

        if (TryGetNextUpgradeCost(out sporeCost) == false)
        {
            return false;
        }

        // 포자 차감 시도
        bool tryPay = Managers.Currency.TrySpend(CurrencyType.Spore, sporeCost);

        if( tryPay == false )
        {
            return false;
        }

        _upgradeCount++;
        
        OnShelterUpgraded?.Invoke(_upgradeCount);

        return true;
    }

    /// <summary> GYH : 저장된 업그레이드 횟수를 불러온다 </summary>
    public void Import(CrewSaveData saveData)
    {
        _upgradeCount = saveData.ShelterUpgradeCount;

        // 숙소 모델도 저장된 횟수에 맞게 변경
        OnShelterUpgraded?.Invoke(_upgradeCount);
    }
}
