using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary> KMJ: 자원 노드 고갈 시 재생성 남은 시간 및 진행률 월드 UI 표시 </summary>
public class NodeRespawnUI : MonoBehaviour
{
    #region ===== 인스펙터 설정 =====
    [Header("참조 컴포넌트")]
    [SerializeField] private ResourceNode _targetNode;
    [SerializeField] private GameObject _uiRoot;
    [SerializeField] private Image _fillImage;

    [Header("표시 옵션")]
    [SerializeField] private bool _useBillboard = true;
    #endregion

    #region ===== 필드 =====
    private Camera _mainCamera;
    #endregion

    #region ===== Unity 생명주기 =====
    private void Awake()
    {
        if (_targetNode == null)
        {
            _targetNode = GetComponentInParent<ResourceNode>();
        }

        _mainCamera = Camera.main;
        SetUIVisible(false);
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void LateUpdate()
    {
        if (_targetNode == null || !_targetNode.IsDepleted)
        {
            return;
        }

        UpdateBillboard();
        UpdateProgressUI();
    }
    #endregion

    #region ===== 이벤트 구독 및 핸들러 =====
    /// <summary> KMJ: 대상 노드의 고갈/재생 이벤트 구독 </summary>
    private void SubscribeEvents()
    {
        if (_targetNode == null)
        {
            return;
        }

        _targetNode.OnDepleted += HandleNodeDepleted;
        _targetNode.OnRespawned += HandleNodeRespawned;
    }

    /// <summary> KMJ: 대상 노드의 고갈/재생 이벤트 구독 해제 </summary>
    private void UnsubscribeEvents()
    {
        if (_targetNode == null)
        {
            return;
        }

        _targetNode.OnDepleted -= HandleNodeDepleted;
        _targetNode.OnRespawned -= HandleNodeRespawned;
    }

    /// <summary> KMJ: 고갈 시 타이머 UI 활성화 </summary>
    private void HandleNodeDepleted(ResourceNode node)
    {
        SetUIVisible(true);
        UpdateProgressUI();
    }

    /// <summary> KMJ: 재생 완료 시 타이머 UI 숨김 </summary>
    private void HandleNodeRespawned(ResourceNode node)
    {
        SetUIVisible(false);
    }
    #endregion

    #region ===== UI 갱신 =====
    /// <summary> KMJ: UI 루트 오브젝트 활성/비활성 전환 </summary>
    private void SetUIVisible(bool isVisible)
    {
        if (_uiRoot != null)
        {
            _uiRoot.SetActive(isVisible);
        }
    }

    /// <summary> KMJ: 카메라 방향 빌보드 회전 적용 </summary>
    private void UpdateBillboard()
    {
        if (!_useBillboard)
        {
            return;
        }

        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                return;
            }
        }

        transform.rotation = _mainCamera.transform.rotation;
    }

    /// <summary> KMJ: 재생성 진행률 게이지 갱신 </summary>
    private void UpdateProgressUI()
    {
        if (_fillImage != null)
        {
            _fillImage.fillAmount = _targetNode.RespawnProgress;
        }
    }
    #endregion
}
