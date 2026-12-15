using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> KMJ: 탐사 깃발 클릭 시 표시되는 UI-05 조작/정보 팝업 </summary>
public class UI_ExplorationFlagPopup : MonoBehaviour
{
    private class ExplorerSlotUI
    {
        public GameObject Root;
        public Image GaugeFill;
        public TextMeshProUGUI TimeText;
    }

    #region ===== 설정 =====
    [Header("화면 오프셋 설정")]
    [SerializeField] private Vector3 _worldOffset = new(0f, 1.5f, 0f);
    [SerializeField] private Vector2 _screenOffset = new(140f, 60f);
    [SerializeField] private int _maxSlotCount = 3;
    #endregion

    #region ===== 필드 =====
    private RectTransform _popupRect;
    private TextMeshProUGUI _zoneNameText;
    private TextMeshProUGUI _progressText;
    private TextMeshProUGUI _explorerCountText;
    private Image _progressFillImage;
    private Button _closeButton;

    private readonly List<ExplorerSlotUI> _explorerSlots = new();

    private ExplorationFlag _ownerFlag;
    private int _targetZoneId;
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
        if (Managers.Input != null && Managers.Input.TryUseEsc())
        {
            HandleCloseClicked();
            return;
        }

        RefreshDynamicTimers();
    }

    private void LateUpdate()
    {
        UpdateScreenPosition();
    }
    #endregion

    #region ===== 초기화 및 이벤트 =====
    private void BindUIElements()
    {
        _popupRect = gameObject.FindChild<RectTransform>("PopupRoot", recursive: true);

        _zoneNameText = gameObject.FindChild<TextMeshProUGUI>("ZoneNameText", recursive: true);
        _progressText = gameObject.FindChild<TextMeshProUGUI>("ProgressText", recursive: true);
        _explorerCountText = gameObject.FindChild<TextMeshProUGUI>("ExplorerCountText", recursive: true);
        _progressFillImage = gameObject.FindChild<Image>("ProgressFillImage", recursive: true);
        _closeButton = gameObject.FindChild<Button>("CloseButton", recursive: true);

        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(HandleCloseClicked);
        }

        BindExplorerSlots();
    }

    /// <summary> KMJ: ExplorerSlot_0 ~ N 자식 오브젝트의 원형 게이지 및 남은 시간 텍스트 바인딩 </summary>
    private void BindExplorerSlots()
    {
        _explorerSlots.Clear();

        for (int i = 0; i < _maxSlotCount; i++)
        {
            Transform slotTr = gameObject.FindChild<Transform>($"ExplorerSlot_{i}", recursive: true);
            if (slotTr == null)
            {
                break;
            }

            ExplorerSlotUI slot = new()
            {
                Root = slotTr.gameObject,
                GaugeFill = slotTr.gameObject.FindChild<Image>("GaugeFill", recursive: true),
                TimeText = slotTr.gameObject.FindChild<TextMeshProUGUI>("TimeText", recursive: true)
            };

            slot.Root.SetActive(false);
            _explorerSlots.Add(slot);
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
        if (Managers.Exploration != null)
        {
            Managers.Exploration.OnExplorationUpdated += HandleExplorationUpdated;
        }
    }

    private void UnsubscribeEvents()
    {
        if (Managers.Exploration != null)
        {
            Managers.Exploration.OnExplorationUpdated -= HandleExplorationUpdated;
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
        UpdateScreenPosition();
    }

    /// <summary> KMJ: 깃발의 3D 월드 좌표를 Screen 좌표로 변환해 PopupRoot 위치 동기화 </summary>
    private void UpdateScreenPosition()
    {
        if (_ownerFlag == null || Camera.main == null || _popupRect == null)
        {
            return;
        }

        Vector3 targetWorldPos = _ownerFlag.transform.position + _worldOffset;
        Vector3 screenPos = Camera.main.WorldToScreenPoint(_ownerFlag.transform.position);

        // 카메라 뒤쪽에 있을 경우 숨김 처리
        if (screenPos.z < 0f)
        {
            return;
        }

        // 화면 우측 영역(65% 초과)에 깃발이 위치하면 기준점(Pivot)과 오프셋을 왼쪽으로 반전
        bool isRightSide = screenPos.x > Screen.width * 0.65f;
        _popupRect.pivot = new Vector2(isRightSide ? 1f : 0f, 0.5f);

        float offsetX = isRightSide ? -Mathf.Abs(_screenOffset.x) : Mathf.Abs(_screenOffset.x);
        _popupRect.position = new Vector3(screenPos.x + offsetX, screenPos.y + _screenOffset.y, 0f);
    }

    private void RefreshAll()
    {
        if (Managers.Exploration == null)
        {
            return;
        }

        string zoneName = $"{_targetZoneId}구역";
        if (Managers.Table?.Zone != null && Managers.Table.Zone.Map.TryGetValue(_targetZoneId, out ZoneData zoneData))
        {
            zoneName = zoneData.Name;
        }
        else
        {
            ExplorationData data = Managers.Exploration.GetExplorationData(_targetZoneId);
            if (data != null)
            {
                zoneName = data.ZoneName;
            }
        }

        if (_zoneNameText != null)
        {
            _zoneNameText.text = zoneName;
        }

        float progress = Managers.Exploration.GetProgress(_targetZoneId);
        if (_progressText != null)
        {
            int percent = Mathf.FloorToInt(progress * 100f);
            _progressText.text = $"탐사도: {percent}%";
        }

        // 게이지 바 갱신
        if (_progressFillImage != null)
        {
            _progressFillImage.fillAmount = progress;
        }

        RefreshDynamicTimers();
    }

    private void RefreshDynamicTimers()
    {
        if (Managers.Exploration == null)
        {
            return;
        }

        IReadOnlyList<ExplorerMissionInfo> missions = Managers.Exploration.GetActiveMissions(_targetZoneId);

        if (_explorerCountText != null)
        {
            _explorerCountText.text = $"파견 탐사원: {missions.Count}명";
        }

        for (int i = 0; i < _explorerSlots.Count; i++)
        {
            ExplorerSlotUI slot = _explorerSlots[i];
            if (i >= missions.Count)
            {
                if (slot.Root.activeSelf)
                {
                    slot.Root.SetActive(false);
                }
                continue;
            }

            if (!slot.Root.activeSelf)
            {
                slot.Root.SetActive(true);
            }

            ExplorerMissionInfo mission = missions[i];
            float remaining = Mathf.Max(0f, mission.RemainingTime);
            float ratio = mission.TotalDuration > 0f ? Mathf.Clamp01(remaining / mission.TotalDuration) : 0f;

            if (slot.GaugeFill != null)
            {
                slot.GaugeFill.fillAmount = ratio;
            }

            if (slot.TimeText != null)
            {
                slot.TimeText.text = FormatRemainingTime(remaining);
            }
        }
    }

    private string FormatRemainingTime(float seconds)
    {
        if (seconds >= 60f)
        {
            int min = Mathf.FloorToInt(seconds / 60f);
            int sec = Mathf.FloorToInt(seconds % 60f);
            return $"{min:00}:{sec:00}";
        }

        return $"{seconds:F1}s";
    }
    #endregion
}
