using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary> 게임에서 사용하는 마우스와 키보드 입력을 관리한다. </summary>
public class InputManager
{
    #region ===== 마우스 =====

    // 아래 셋은 UI 위인지 보지 않는다. 월드 조작은 월드 입력을 쓴다
    public bool MouseDown_Left => Input.GetMouseButtonDown(0);
    public bool Mouse_Left => Input.GetMouseButton(0);
    public bool MouseUp_Left => Input.GetMouseButtonUp(0);

    public bool MouseDown_Right => Input.GetMouseButtonDown(1);
    public bool Mouse_Right => Input.GetMouseButton(1);
    public bool MouseUp_Right => Input.GetMouseButtonUp(1);

    public Vector3 MousePosition => Input.mousePosition;

    private readonly List<RaycastResult> _uiHits = new();

    /// <summary> GYH : 지금 커서가 UI 위에 있는지 </summary>
    public bool IsPointerOverUI
    {
        get
        {
            EventSystem eventSystem = EventSystem.current;

            if (eventSystem == null)
            {
                return false;
            }

            // IsPointerOverGameObject는 지난 프레임 값이라 직접 쏜다
            PointerEventData pointerData = new PointerEventData(eventSystem) { position = Input.mousePosition };
            eventSystem.RaycastAll(pointerData, _uiHits);

            bool isOverUI = _uiHits.Count > 0;
            _uiHits.Clear();

            return isOverUI;
        }
    }

    #endregion ===== 마우스 =====

    #region ===== 월드 입력 =====

    private readonly PressTracker _press = new();

    /// <summary> GYH : 이번 프레임에 UI 밖에서 누르기 시작했다 </summary>
    public bool WorldDown => _press.IsDown;

    /// <summary> GYH : UI 밖에서 시작한 누르기가 이어지는 중이다 </summary>
    public bool WorldHold => _press.IsHold;

    /// <summary> GYH : 이번 프레임에 UI 밖에서 시작한 누르기를 뗐다 </summary>
    public bool WorldUp => _press.IsUp;

    /// <summary> GYH : 이번 프레임에 뗐고, 짧게 눌렀고 거의 안 움직였다 </summary>
    public bool WorldClick => _press.IsClick;

    /// <summary> GYH : 월드 누르기를 누르고 있던 시간(초) </summary>
    public float HoldTime => _press.HoldTime;

    // 오른쪽 버튼도 왼쪽과 같은 규칙으로 걸러 준다
    private readonly PressTracker _rightPress = new();

    public bool WorldDown_Right => _rightPress.IsDown;
    public bool WorldHold_Right => _rightPress.IsHold;
    public bool WorldUp_Right => _rightPress.IsUp;
    public bool WorldClick_Right => _rightPress.IsClick;
    public float HoldTime_Right => _rightPress.HoldTime;

    /// <summary> CDX : 플레이어 입력이 허용된 월드 위에서만 휠 값을 반환한다 </summary>
    public float WorldScrollDelta
    {
        get
        {
            float scroll = Input.mouseScrollDelta.y;
            if (scroll == 0f || !CanReceivePlayer || IsPointerOverUI)
            {
                return 0f;
            }

            return scroll;
        }
    }

    #endregion ===== 월드 입력 =====

    #region ===== 키보드 =====

    public bool KeyDown_Esc => Input.GetKeyDown(KeyCode.Escape);
    public bool KeyDown_Enter => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

    private int _usedEscFrame = -1;

    /// <summary> GYH : 이번 프레임에 눌린 Esc를 쓴다. 이미 누가 썼으면 false </summary>
    // Esc 한 번에 팝업 닫기와 메뉴 열기가 같이 일어나지 않게 한다. Esc로 무언가를 하는 곳은 이것을 쓴다
    public bool TryUseEsc()
    {
        if (!KeyDown_Esc || _usedEscFrame == Time.frameCount)
        {
            return false;
        }

        _usedEscFrame = Time.frameCount;
        return true;
    }

    #endregion ===== 키보드 =====

    #region ===== 상태 =====

    /// <summary> 입력을 차단 중인 외부 요청 목록 </summary>
    private readonly HashSet<object> _inputBlockers = new();

    /// <summary> 플레이어가 입력을 받을 수 있는 상태인지 나타낸다. </summary>
    public bool CanReceivePlayer => _inputBlockers.Count == 0;

    private readonly Predicate<object> _isDestroyedBlocker = IsDestroyedBlocker;

    private bool _isCameraErrorLogged;
    private bool _isGroundLayerChecked;

    #endregion ===== 상태 =====

    /// <summary> 현재 프레임의 입력 값을 업데이트한다. </summary>
    public void OnUpdate()
    {
        if (_inputBlockers.Count > 0)
        {
            _inputBlockers.RemoveWhere(_isDestroyedBlocker);
        }

        UpdatePress(_press, Input.GetMouseButton(0));
        UpdatePress(_rightPress, Input.GetMouseButton(1));
    }

    private void UpdatePress(PressTracker press, bool isPressed)
    {
        Vector3 position = Input.mousePosition;

        // 월드 누르기가 이어지는 동안은 UI 위인지 보지 않아도 된다
        bool isOverUI = isPressed && !press.IsHold && IsPointerOverUI;

        // 일시정지에도 클릭 판정이 되게 unscaled를 쓴다
        press.Update(isPressed, position.x, position.y, isOverUI, !CanReceivePlayer, Time.unscaledDeltaTime);
    }

    #region ===== 좌표 =====

    /// <summary> GYH : 커서 아래 바닥(Ground 레이어) 좌표를 구한다 </summary>
    public bool TryGetGroundPoint(out Vector3 point)
    {
        CheckGroundLayer();

        bool isHit = TryRaycast(LayerKey.Mask.Ground, out RaycastHit hit);
        point = hit.point;

        return isHit;
    }

    /// <summary> GYH : 커서 아래에서 지정한 레이어의 가장 가까운 콜라이더를 찾는다. layerMask는 LayerKey.Mask 값이다 </summary>
    public bool TryRaycast(int layerMask, out RaycastHit hit)
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            hit = default;
            LogCameraError();
            return false;
        }

        _isCameraErrorLogged = false;

        Ray ray = camera.ScreenPointToRay(Input.mousePosition);

        return Physics.Raycast(ray, out hit, Mathf.Infinity, layerMask, QueryTriggerInteraction.Ignore);
    }

    private void CheckGroundLayer()
    {
        if (_isGroundLayerChecked)
        {
            return;
        }

        _isGroundLayerChecked = true;

        if (LayerMask.LayerToName(LayerKey.Idx.Ground) != LayerKey.Name.Ground)
        {
            CPrint.Error($"[InputManager] {LayerKey.Idx.Ground}번 레이어가 {LayerKey.Name.Ground}가 아니라서 바닥을 찾지 못합니다. "
                + "Project Settings의 Tags and Layers를 확인하세요.");
        }
    }

    private void LogCameraError()
    {
        // 매 프레임 불리므로 한 번만 남긴다
        if (_isCameraErrorLogged)
        {
            return;
        }

        _isCameraErrorLogged = true;
        CPrint.Error("[InputManager] MainCamera 태그가 붙은 카메라가 없어 커서 아래를 찾지 못합니다.");
    }

    #endregion ===== 좌표 =====

    #region ===== 입력 제어 =====

    /// <summary> 지정한 요청자의 입력 차단 상태를 설정한다. </summary>
    public void SetInputBlocked(object requester, bool isBlocked)
    {
        if (requester == null)
        {
            CPrint.Error("[InputManager] 입력 차단 요청자가 null입니다.");
            return;
        }

        if (isBlocked)
        {
            _inputBlockers.Add(requester);

            return;
        }

        _inputBlockers.Remove(requester);
    }

    /// <summary> GYH : 진행 중인 월드 누르기를 취소한다 </summary>
    public void CancelPress()
    {
        _press.Cancel();
        _rightPress.Cancel();
    }

    /// <summary> GYH : 차단을 풀지 않고 파괴된 요청자를 뺀다 </summary>
    private static bool IsDestroyedBlocker(object requester)
    {
        if (requester is not UnityEngine.Object unityObject || unityObject != null)
        {
            return false;
        }

        CPrint.Error($"[InputManager] 입력 차단을 풀지 않고 파괴된 요청자를 뺍니다. [{requester.GetType().Name}]");

        return true;
    }

    #endregion ===== 입력 제어 =====
}
