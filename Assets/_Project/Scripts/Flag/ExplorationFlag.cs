using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 탐사 깃발 활성화 상태 관리 및 UI팝업 제어 </summary>
public class ExplorationFlag : MonoBehaviour
{
    #region ===== 인스펙터 설정 =====
    [Header("구역 식별")]
    [SerializeField] private int _zoneId = 2;

    [Tooltip("정지 판정 임계값")]
    [SerializeField] private float _stopThreshold = 0.01f;              // 정지 판정 임계값

    [Header("탐사포인트")]
    [SerializeField] private Transform[] _explorePoints;
    [Tooltip("폭풍 전조(예고) 시 깃발 색상")]
    [SerializeField] private Color _warningTintColor = new Color(1f, 0.72f, 0.15f, 1f);
    [Tooltip("폭풍 발생 시 깃발 색상")]
    [SerializeField] private Color _stormTintColor = new Color(0.65f, 0.25f, 0.95f, 1f);
    #endregion

    #region ===== 필드 =====
    private Transform _waypoint;
    private Transform _rewardPoint;
    private GameObject _flagBody;
    private Collider _triggerCollider;
    private UI_ExplorationFlagPopup _openedPopup;

    private Transform _commanderTransform;
    private Vector3 _lastCommanderPos;
    private bool _isCommanderExploring;
    private float _commanderExploreRatePerSec;

    private Renderer[] _flagRenderers;
    private MaterialPropertyBlock _propBlock;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    #endregion

    #region ===== 프로퍼티 =====
    public int ZoneId => _zoneId;
    public Transform Waypoint => _waypoint != null ? _waypoint : transform;
    public bool IsPopupOpen => _openedPopup != null;
    public Transform[] ExplorePoints => _explorePoints;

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
            _flagRenderers = _flagBody.GetComponentsInChildren<Renderer>(true);
            _propBlock = new MaterialPropertyBlock();
        }
    }

    private void Start()
    {
        RefreshFlagState();
    }

    private void Update()
    {
        UpdateCommanderExplore();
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
        StopCommanderExplore();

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
            Managers.Exploration.FogStorm.OnStateChanged += HandleFogStormStateChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        if (Managers.Exploration != null)
        {
            Managers.Exploration.OnFlagConditionChanged -= HandleFlagConditionChanged;
            Managers.Exploration.OnExplorationUpdated -= HandleExplorationUpdated;
            Managers.Exploration.FogStorm.OnStateChanged -= HandleFogStormStateChanged;
        }
    }

    private void HandleFogStormStateChanged(int zoneId, FogStormState stormState)
    {
        if (zoneId == _zoneId)
        {
            RefreshFlagState();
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

    #region ==== 사령관 탐사 ====
    /// <summary> KMJ: 사령관이 깃발 트리거 영역에 진입했을 때 탐사 감지 시작 </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (Managers.Exploration != null && Managers.Exploration.FogStorm.TryResolve(_zoneId))
        {
            return;
        }

        if (!other.CompareTag(TagKey.Player))
        {
            return;
        }

        if (Managers.Exploration == null || !Managers.Exploration.IsFlagVisible(_zoneId))
        {
            return;
        }

        ExplorationData data = Managers.Exploration.GetExplorationData(_zoneId);
        if (data == null || data.CommanderRatePerSec <= 0f)
        {
            CPrint.Warning($"[ExplorationFlag] {_zoneId}구역의 CommanderRatePerSec 데이터가 유효하지 않습니다.");
            return;
        }

        _commanderExploreRatePerSec = data.CommanderRatePerSec;

        _commanderTransform = other.transform;
        _lastCommanderPos = _commanderTransform.position;
        _isCommanderExploring = true;
    }

    /// <summary> KMJ: 사령관이 깃발 트리거 영역을 벗어나면 탐사 중단 </summary>
    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(TagKey.Player))
        {
            return;
        }

        StopCommanderExplore();
    }

    /// <summary> KMJ: 사령관이 영역 안에서 정지해 있으면 초당 +2%씩 탐사도 증가 </summary>
    private void UpdateCommanderExplore()
    {
        if (!_isCommanderExploring || _commanderTransform == null || Managers.Exploration == null)
        {
            return;
        }

        if (!Managers.Exploration.IsFlagVisible(_zoneId))
        {
            StopCommanderExplore();
            return;
        }

        Vector3 currentPos = _commanderTransform.position;
        float movedDistance = (currentPos - _lastCommanderPos).magnitude;
        _lastCommanderPos = currentPos;

        if (movedDistance > _stopThreshold)
        {
            return;
        }

        Managers.Exploration.AddProgress(_zoneId, _commanderExploreRatePerSec * Time.deltaTime);
    }

    /// <summary> KMJ: 사령관 탐사 상태 초기화 </summary>
    private void StopCommanderExplore()
    {
        _commanderTransform = null;
        _isCommanderExploring = false;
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

        FogStormState stormState = Managers.Exploration.FogStorm.GetState(_zoneId);
        bool hasStormEvent = stormState != FogStormState.None;
        bool isVisible = Managers.Exploration.IsFlagVisible(_zoneId) || hasStormEvent;

        CPrint.Log($"[Flag {_zoneId}] Visible: {isVisible} / Storm: {stormState} / CanExplore: {Managers.Zone?.CanExplore(_zoneId)} / IsOpened: {Managers.Zone?.IsOpened(_zoneId)}");

        if (_flagBody != null)
        {
            _flagBody.SetActive(isVisible);
        }

        _triggerCollider.enabled = isVisible;
        UpdateStormVisual(stormState);

        if (!isVisible || hasStormEvent)
        {
            CloseFlagPopup();
        }
    }

    /// <summary> KMJ: 전조(주황) / 폭풍(보라) 상태에 따라 깃발 색상 틴트 적용 및 복구 </summary>
    private void UpdateStormVisual(FogStormState stormState)
    {
        if (_flagRenderers == null || _propBlock == null)
        {
            return;
        }

        for (int i = 0; i < _flagRenderers.Length; i++)
        {
            Renderer r = _flagRenderers[i];
            if (r == null)
            {
                continue;
            }

            if (stormState == FogStormState.None)
            {
                r.SetPropertyBlock(null);
                continue;
            }

            Color targetColor = stormState == FogStormState.Warning ? _warningTintColor : _stormTintColor;
            r.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, targetColor); // URP
            _propBlock.SetColor(ColorId, targetColor);     // Built-in 호환
            r.SetPropertyBlock(_propBlock);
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
        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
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
