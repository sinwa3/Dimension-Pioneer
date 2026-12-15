using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary> KMJ: 탐사 깃발 활성화 상태 관리 및 UI팝업 제어 </summary>
public class ExplorationFlag : MonoBehaviour
{
    #region ===== 인스펙터 설정 =====
    [Header("구역 식별")]
    [SerializeField] private int _zoneId = 2;
    #endregion

    #region ===== 필드 =====
    private Transform _waypoint;
    private Transform _rewardPoint;
    private GameObject _flagBody;
    private Collider _triggerCollider;
    private UI_ExplorationFlagPopup _openedPopup;
    #endregion

    #region ===== 프로퍼티 =====
    public int ZoneId => _zoneId;
    public Transform Waypoint => _waypoint != null ? _waypoint : transform;
    public bool IsPopupOpen => _openedPopup != null;

    /// <summary> KMJ: 보상 상자가 스폰될 월드 기준점 </summary>
    public Transform RewardPoint => _rewardPoint != null ? _rewardPoint : Waypoint;
    #endregion

    #region ===== 유니티 생명주기 =====
    private void Awake()
    {
        _triggerCollider = GetComponent<Collider>();
        if (_triggerCollider != null)
        {
            _triggerCollider.isTrigger = true;
        }

        Transform wp = gameObject.FindChild<Transform>("Waypoint", recursive: true);
        _waypoint = wp != null ? wp : transform;

        Transform rp = gameObject.FindChild<Transform>("RewardPoint", recursive: true);
        _rewardPoint = rp != null ? rp : _waypoint;

        Transform bodyTr = gameObject.FindChild<Transform>("FlagBody", recursive: true);
        if (bodyTr != null)
        {
            _flagBody = bodyTr.gameObject;
        }
    }

    private void Start()
    {
        RefreshFlagState();
    }

    private void OnEnable()
    {
        SubscribeEvents();

        if (Managers.Exploration != null)
        {
            Managers.Exploration.RegisterFlag(_zoneId, this);
        }
    }

    private void OnDisable()
    {
        if (Managers.Exploration != null)
        {
            Managers.Exploration.UnregisterFlag(_zoneId, this);
        }

        UnsubscribeEvents();
    }
    #endregion

    #region ===== 이벤트 구독 =====
    private void SubscribeEvents()
    {
        if (Managers.Exploration != null)
        {
            Managers.Exploration.OnFlagConditionChanged += HandleFlagConditionChanged;
            Managers.Exploration.OnExplorationUpdated += HandleExplorationUpdated;
        }
    }

    private void UnsubscribeEvents()
    {
        if (Managers.Exploration != null)
        {
            Managers.Exploration.OnFlagConditionChanged -= HandleFlagConditionChanged;
            Managers.Exploration.OnExplorationUpdated -= HandleExplorationUpdated;
        }
    }

    private void HandleFlagConditionChanged()
    {
        RefreshFlagState();
    }

    private void HandleExplorationUpdated(int zoneId, float progress, FogState fogState)
    {
        if (zoneId == _zoneId && fogState == FogState.Cleared)
        {
            RefreshFlagState();
        }
    }
    #endregion

    #region ===== 깃발 상태 갱신 =====
    /// <summary> KMJ: 인접 구역 개방 여부에 따라 깃발 활성/비활성 갱신 </summary>
    public void RefreshFlagState()
    {
        if (Managers.Exploration == null)
        {
            return;
        }

        bool isVisible = Managers.Exploration.IsFlagVisible(_zoneId);
        CPrint.Log($"[Flag {_zoneId}] Visible: {isVisible} / CanExplore: {Managers.Zone?.CanExplore(_zoneId)} / IsOpened: {Managers.Zone?.IsOpened(_zoneId)}");
        if (_flagBody != null)
        {
            _flagBody.SetActive(isVisible);
        }

        _triggerCollider.enabled = isVisible;

        if (!isVisible)
        {
            CloseFlagPopup();
        }
    }
    #endregion

    #region ===== UI팝업 열기/닫기 API =====
    /// <summary> KMJ: 클릭 감지 매니저에서 이 깃발이 선택되었을 때 호출 </summary>
    public void OpenFlagPopup()
    {
        if (_openedPopup != null)
        {
            _openedPopup.Bind(this);
            return;
        }

        GameObject popupGo = Managers.Resource.Spawn(ResourceKey.Path.Prefab + "UI/Exploration_UI/UI_ExplorationFlagPopup");
        if (popupGo == null)
        {
            CPrint.Error("[ExplorationFlag] UI_ExplorationFlagPopup 프리팹을 로드할 수 없습니다.");
            return;
        }

        _openedPopup = popupGo.GetOrAddComponent<UI_ExplorationFlagPopup>();
        _openedPopup.Bind(this);
    }

    /// <summary> KMJ: 열려 있는 UI팝업 닫기 </summary>
    public void CloseFlagPopup()
    {
        if (_openedPopup != null)
        {
            Destroy(_openedPopup.gameObject);
            _openedPopup = null;
        }

        if (Managers.Exploration != null)
        {
            Managers.Exploration.ClearSelectedFlag(this);
        }
    }
    #endregion
}
