using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;

/// <summary> KMJ: 탐사 깃발 드랍 지점에 스폰되어 뚜껑 개봉 연출 후 코인을 방출하는 보상 상자 </summary>
public class ExplorationRewardChest : PoolObj
{
    #region ===== 인스펙터 설정 =====
    [Header("상자 낙하 및 뚜껑 개봉 연출")]
    [SerializeField, Min(0.05f)] private float _dropDuration = 0.3f;
    [SerializeField, Min(0.05f)] private float _lidOpenDuration = 0.25f;
    [SerializeField, Min(0.1f)] private float _despawnDelay = 0.8f;
    [SerializeField] private float _spawnDropHeight = 0.6f;

    [Header("뚜껑(lid) 열림 각도 및 위치 오프셋")]
    [SerializeField] private Vector3 _lidOpenEulerOffset = new Vector3(-110f, 0f, 0f);
    [SerializeField] private Vector3 _lidOpenLocalPosOffset = new Vector3(0f, 0.15f, -0.1f);
    #endregion

    #region ===== 상수 =====
    private const string CoinDropPrefabPath = ResourceKey.Path.Prefab + "Exploration/ExplorationCoinDrop";
    #endregion

    #region ===== 필드 =====
    private Transform _lidTransform;
    private Vector3 _initialLidLocalPos;
    private Quaternion _initialLidLocalRot;
    private bool _hasLid;
    private Coroutine _sequenceCoroutine;
    #endregion

    #region ===== 초기화 =====
    private void Awake()
    {
        _lidTransform = gameObject.FindChild<Transform>("lid", recursive: true);
        if (_lidTransform != null)
        {
            _hasLid = true;
            _initialLidLocalPos = _lidTransform.localPosition;
            _initialLidLocalRot = _lidTransform.localRotation;
        }
    }

    private void OnDisable()
    {
        if (_sequenceCoroutine != null)
        {
            StopCoroutine(_sequenceCoroutine);
            _sequenceCoroutine = null;
        }

        ResetChestVisual();
    }

    private void ResetChestVisual()
    {
        transform.localScale = Vector3.one;

        if (_hasLid && _lidTransform != null)
        {
            _lidTransform.localPosition = _initialLidLocalPos;
            _lidTransform.localRotation = _initialLidLocalRot;
        }
    }
    #endregion

    #region ===== 연출 실행 =====
    /// <summary> KMJ: 지정된 위치에 상자를 스폰하고 뚜껑 개봉 및 코인 방출 연출 시작 </summary>
    public void OpenChest(Vector3 targetPoint, int coinVisualCount, double totalCreditAmount, Transform collectorTarget, string lootName = "탐사 보상 상자")
    {
        if (_sequenceCoroutine != null)
        {
            StopCoroutine(_sequenceCoroutine);
        }

        ResetChestVisual();
        _sequenceCoroutine = StartCoroutine(CoOpenSequence(targetPoint, coinVisualCount, totalCreditAmount, collectorTarget, lootName));
    }

    private IEnumerator CoOpenSequence(Vector3 targetPoint, int coinVisualCount, double totalCreditAmount, Transform collectorTarget, string lootName)
    {
        // 1단계: 상자가 살짝 위에서 떨어지며 착지
        Vector3 startPos = targetPoint + Vector3.up * _spawnDropHeight;
        float elapsed = 0f;

        while (elapsed < _dropDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _dropDuration);
            transform.position = Vector3.Lerp(startPos, targetPoint, t);
            transform.localScale = Vector3.Lerp(Vector3.one * 0.6f, Vector3.one, t);
            yield return null;
        }

        transform.position = targetPoint;
        transform.localScale = Vector3.one;

        // 2단계: lid(뚜껑) 열림 연출
        if (_hasLid && _lidTransform != null)
        {
            Vector3 targetLidPos = _initialLidLocalPos + _lidOpenLocalPosOffset;
            Quaternion targetLidRot = _initialLidLocalRot * Quaternion.Euler(_lidOpenEulerOffset);
            float lidElapsed = 0f;

            while (lidElapsed < _lidOpenDuration)
            {
                lidElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(lidElapsed / _lidOpenDuration);
                _lidTransform.localPosition = Vector3.Lerp(_initialLidLocalPos, targetLidPos, t);
                _lidTransform.localRotation = Quaternion.Slerp(_initialLidLocalRot, targetLidRot, t);
                yield return null;
            }

            _lidTransform.localPosition = targetLidPos;
            _lidTransform.localRotation = targetLidRot;
        }

        // 3단계: 효과음 재생 및 코인 방출
        if (Managers.Sound != null)
        {
            Managers.Sound.PlaySfx(SoundKey.Name.SfxType.Confirm, is3D: true, position: targetPoint);
        }

        SpawnCoins(targetPoint, coinVisualCount, totalCreditAmount, collectorTarget);

        if (Managers.UI != null)
        {
            Managers.UI.OpenToastMessage($"{lootName} 발견! 크레딧 +{totalCreditAmount:N0}", allowDuplicate: true);
        }

        // 4단계: 사라지기 전 대기 (while + Time.deltaTime 방식)
        float despawnElapsed = 0f;
        while (despawnElapsed < _despawnDelay)
        {
            despawnElapsed += Time.deltaTime;
            yield return null;
        }

        _sequenceCoroutine = null;

        if (!gameObject.activeInHierarchy)
        {
            yield break;
        }

        if (Managers.Pool != null && !Managers.IsQuit)
        {
            Managers.Pool.Return(this);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void SpawnCoins(Vector3 origin, int visualCount, double totalCreditAmount, Transform collectorTarget)
    {
        int count = Mathf.Max(1, visualCount);

        for (int i = 0; i < count; i++)
        {
            PoolObj poolObj = Managers.Pool != null ? Managers.Pool.Get(CoinDropPrefabPath) : null;
            if (poolObj == null)
            {
                CPrint.Warning($"[ExplorationRewardChest] 코인 프리팹을 풀에서 가져올 수 없습니다: {CoinDropPrefabPath}");
                if (i == 0 && Managers.Currency != null)
                {
                    Managers.Currency.Add(CurrencyType.Credit, totalCreditAmount);
                }
                return;
            }

            ExplorationCoinDrop coinDrop = poolObj.GetComponent<ExplorationCoinDrop>();
            if (coinDrop == null)
            {
                CPrint.Error("[ExplorationRewardChest] 프리팹에 ExplorationCoinDrop 컴포넌트가 없습니다.");
                Managers.Pool.Return(poolObj);
                return;
            }

            double grantAmount = i == 0 ? totalCreditAmount : 0d;
            Action onCollected = i == 0 ? () => TriggerPlayerCreditFeedback(collectorTarget, totalCreditAmount) : null;
            coinDrop.Play(origin + Vector3.up * 0.3f, collectorTarget, grantAmount, onCollected);
        }
    }

    private void TriggerPlayerCreditFeedback(Transform collectorTarget, double amount)
    {
        if (collectorTarget == null)
        {
            return;
        }

        if (collectorTarget.TryGetComponent(out PlayerFloatingFeedback feedback))
        {
            feedback.ShowCredit(amount);
        }
    }
    #endregion
}
