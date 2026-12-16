using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShelterVisualUpgrade : MonoBehaviour
{
    #region 인스펙터
    [Header("숙소 업그레이드 참조")]
    [SerializeField] private ShelterUpgrade _shelterUpgrade;

    [Header("1단계 숙소 모델")]
    [SerializeField] private GameObject _baseShelter;

    [Header("2단계 숙소 모델")]
    [SerializeField] private GameObject _2ndShelter;

    [Header("3단계 숙소 모델")]
    [SerializeField] private GameObject _finalShelter;
    #endregion

    // 내부 변수
    GameObject _currentShelter;

    private void Awake()
    {
        _currentShelter = _baseShelter;
        _currentShelter.SetActive(true);

        _2ndShelter.SetActive(false);
        _finalShelter.SetActive(false);
    }

    private void OnEnable()
    {
        _shelterUpgrade.OnShelterUpgraded += HandleShelterUpgraded;
    }

    private void OnDisable()
    {
        _shelterUpgrade.OnShelterUpgraded -= HandleShelterUpgraded;
    }

    private void HandleShelterUpgraded(int upgradeCount)
    {
        GameObject targetShelter = null;

        if (upgradeCount <= 1)
        {
            targetShelter = _baseShelter;
        }

        else if (upgradeCount >= 2 && upgradeCount <= 3)
        {
            targetShelter = _2ndShelter;
        }

        else
        {
            targetShelter = _finalShelter;
        }

        if (_currentShelter == targetShelter)
        {
            return;
        }

        _currentShelter.SetActive(false);
        targetShelter.SetActive(true);

        _currentShelter = targetShelter;

    }
}
