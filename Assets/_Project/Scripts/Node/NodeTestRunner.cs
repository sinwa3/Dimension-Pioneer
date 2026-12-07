using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 자원 노드 채집/고갈/재생 동작 확인용 임시 테스트 스크립트 </summary>
public class NodeTestRunner : MonoBehaviour
{
    #region ===== 인스펙터 설정 =====
    [SerializeField] private ResourceNode _targetNode;
    [SerializeField] private int _gatherBurstCount = 5;
    #endregion

    #region ===== Unity 생명주기 =====
    private void Start()
    {
        SubscribeEvents();
    }

    private void Update()
    {
        UpdateTestInput();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }
    #endregion

    #region ===== 테스트 입력 처리 =====
    /// <summary> KMJ: 스페이스바로 1회 채집, B키로 연속 채집 테스트 </summary>
    private void UpdateTestInput()
    {
        if (_targetNode == null)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            GatherOnce();
        }

        if (Input.GetKeyDown(KeyCode.B))
        {
            GatherBurst();
        }
    }

    /// <summary> KMJ: 대상 노드에서 자원 1개 채집 시도 </summary>
    private void GatherOnce()
    {
        if (_targetNode.TryGather(out CurrencyType resourceType))
        {
            Managers.Currency.Add(resourceType, 1);
            CPrint.Log($"[NodeTestRunner] 채집 성공: {resourceType} / 남은 수량: {_targetNode.CurrentAmount}");
        }
        else
        {
            CPrint.Warning("[NodeTestRunner] 채집 불가 (고갈 상태)");
        }
    }

    /// <summary> KMJ: 고갈 테스트를 위해 지정 횟수만큼 연속 채집 </summary>
    private void GatherBurst()
    {
        for (int i = 0; i < _gatherBurstCount; i++)
        {
            GatherOnce();
        }
    }
    #endregion

    #region ===== 이벤트 구독 및 처리 =====
    /// <summary> KMJ: 노드 고갈 및 재생성 이벤트 구독 </summary>
    private void SubscribeEvents()
    {
        if (_targetNode == null)
        {
            return;
        }

        _targetNode.OnDepleted += HandleNodeDepleted;
        _targetNode.OnRespawned += HandleNodeRespawned;
    }

    /// <summary> KMJ: 노드 고갈 및 재생성 이벤트 구독 해제 </summary>
    private void UnsubscribeEvents()
    {
        if (_targetNode == null)
        {
            return;
        }

        _targetNode.OnDepleted -= HandleNodeDepleted;
        _targetNode.OnRespawned -= HandleNodeRespawned;
    }

    /// <summary> KMJ: 노드 고갈 수신 로그 </summary>
    private void HandleNodeDepleted(ResourceNode node)
    {
        CPrint.Warning($"[NodeTestRunner] 노드 고갈됨! 30초 후 재생성 대기 (ID: {node.NodeTableId})");
    }

    /// <summary> KMJ: 노드 재생성 수신 로그 </summary>
    private void HandleNodeRespawned(ResourceNode node)
    {
        CPrint.Success($"[NodeTestRunner] 노드 재생성 완료! 현재 수량: {node.CurrentAmount}");
    }
    #endregion
}