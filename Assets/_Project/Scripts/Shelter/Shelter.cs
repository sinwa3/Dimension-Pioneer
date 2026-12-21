using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shelter : MonoBehaviour
{
    #region 인스펙터
    [Header("기본 침대 개수")]
    [SerializeField] private int _bedCount = 3;

    [Header("기본 숙소 레벨")]
    [SerializeField] private int _shelterLevel = 1;

    [Header("숙소 업그레이드 참조")]
    [SerializeField] private ShelterUpgrade _shelterUpgrade;


    #endregion

    // 프로퍼티
    public int BedCount => BedCountCalculation(_bedCount, GetZoneBedBonus(), _shelterUpgrade.UpgradeCount);

    public int GetZoneBedBonus()
    {
        int bonus = 0;

        foreach(int zoneId in Managers.Zone.OpenedZoneIds)
        {
            ZoneData data = Managers.Table.Zone.Get(zoneId);

            if (data == null)
            {
                continue;
            }

            bonus += data.BedBonus;
        }

        return bonus;
    }

    private int BedCountCalculation(int shelterbedCount, int zoneBonus, int shelterUpgradeCount)
    {
        return shelterbedCount + zoneBonus + shelterUpgradeCount;
    }
    
}
