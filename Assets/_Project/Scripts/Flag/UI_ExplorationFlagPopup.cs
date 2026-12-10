using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> KMJ: 탐사 깃발 클릭 시 표시되는 UI-05 조작/정보 팝업 </summary>
public class UI_ExplorationFlagPopup : MonoBehaviour
{
    #region ===== 필드 =====
    private TextMeshProUGUI _zoneNameText;
    private TextMeshProUGUI _progressText;
    private TextMeshProUGUI _explorerCountText;
    private TextMeshProUGUI _remainingTimeListText;
    private Button _closeButton;

    private ExplorationFlag _ownerFlag;
    private int _targetZoneId;
    private readonly StringBuilder _sb = new();
    #endregion

    #region ===== 유니티 생명주기 =====
    private void Awake()
    {
        BindUIElements();
        DisableNonInteractiveRaycasts();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void Update()
    {
        if (Managers.Input != null && Managers.Input.KeyDown_Esc)
        {
            HandleCloseClicked();
            return;
        }

        RefreshDynamicTimers();
    }
    #endregion

    #region ===== 초기화 및 이벤트 =====
    private void BindUIElements()
    {
        _zoneNameText = gameObject.FindChild<TextMeshProUGUI>("ZoneNameText", recursive: true);
        _progressText = gameObject.FindChild<TextMeshProUGUI>("ProgressText", recursive: true);
        _explorerCountText = gameObject.FindChild<TextMeshProUGUI>("ExplorerCountText", recursive: true);
        _remainingTimeListText = gameObject.FindChild<TextMeshProUGUI>("RemainingTimeListText", recursive: true);
        _closeButton = gameObject.FindChild<Button>("CloseButton", recursive: true);

        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(HandleCloseClicked);
        }
    }

    /// <summary> KMJ: 버튼 외 배경/텍스트의 Raycast Target을 꺼서 다른 곳 클릭 시 월드 입력이 정상 작동하도록 보장 </summary>
    private void DisableNonInteractiveRaycasts()
    {
        Graphic[] graphics = GetComponentsInChildren<Graphic>(includeInactive: true);
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic.GetComponent<Button>() != null)
            {
                continue;
            }

            graphic.raycastTarget = false;
        }
    }

    private void SubscribeEvents()
    {
        if (ExplorationManager.Instance != null)
        {
            ExplorationManager.Instance.OnExplorationUpdated += HandleExplorationUpdated;
        }
    }

    private void UnsubscribeEvents()
    {
        if (ExplorationManager.Instance != null)
        {
            ExplorationManager.Instance.OnExplorationUpdated -= HandleExplorationUpdated;
        }
    }

    private void HandleExplorationUpdated(int zoneId, float progress, FogState fogState)
    {
        if (zoneId == _targetZoneId)
        {
            RefreshAll();
        }
    }

    private void HandleCloseClicked()
    {
        if (_ownerFlag != null)
        {
            _ownerFlag.CloseFlagPopup();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    #endregion

    #region ===== 데이터 바인딩 및 UI 갱신 =====
    /// <summary> KMJ: 클릭된 탐사 깃발을 연결하고 UI 갱신 </summary>
    public void Bind(ExplorationFlag flag)
    {
        _ownerFlag = flag;
        _targetZoneId = flag != null ? flag.ZoneId : 2;
        RefreshAll();
    }

    private void RefreshAll()
    {
        if (ExplorationManager.Instance == null)
        {
            return;
        }

        ExplorationData data = ExplorationManager.Instance.GetExplorationData(_targetZoneId);
        if (_zoneNameText != null)
        {
            _zoneNameText.text = data != null ? data.ZoneName : $"{_targetZoneId}구역";
        }

        float progress = ExplorationManager.Instance.GetProgress(_targetZoneId);
        if (_progressText != null)
        {
            int percent = Mathf.FloorToInt(progress * 100f);
            _progressText.text = $"탐사도: {percent}%";
        }

        RefreshDynamicTimers();
    }

    private void RefreshDynamicTimers()
    {
        if (ExplorationManager.Instance == null)
        {
            return;
        }

        IReadOnlyList<ExplorerMissionInfo> missions = ExplorationManager.Instance.GetActiveMissions(_targetZoneId);
        if (_explorerCountText != null)
        {
            _explorerCountText.text = $"파견 탐사원: {missions.Count}명";
        }

        if (_remainingTimeListText == null)
        {
            return;
        }

        if (missions.Count == 0)
        {
            _remainingTimeListText.text = "파견 중인 탐사원 없음";
            return;
        }

        _sb.Clear();
        for (int i = 0; i < missions.Count; i++)
        {
            int remainSec = Mathf.CeilToInt(Mathf.Max(0f, missions[i].RemainingTime));
            _sb.Append($"탐사원 #{missions[i].ExplorerId}: {remainSec}초 남음");
            if (i < missions.Count - 1)
            {
                _sb.Append('\n');
            }
        }

        _remainingTimeListText.text = _sb.ToString();
    }
    #endregion
}
