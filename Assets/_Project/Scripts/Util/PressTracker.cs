/// <summary> GYH : 왼쪽 버튼 누르기 한 번을 따라가며 월드 입력인지, 클릭인지 판정한다 </summary>
public class PressTracker
{
    /// <summary> GYH : 이 시간(초) 안에 떼야 클릭 </summary>
    public const float ClickMaxTime = 0.25f;

    /// <summary> GYH : 누른 자리에서 이 거리(픽셀)를 넘게 움직이면 클릭이 아니다 </summary>
    public const float ClickMaxMove = 10f;

    #region ===== 상태 =====

    /// <summary> GYH : 이번 프레임에 월드에서 누르기 시작했다 </summary>
    public bool IsDown { get; private set; }

    /// <summary> GYH : 월드에서 시작한 누르기가 이어지는 중이다 </summary>
    public bool IsHold { get; private set; }

    /// <summary> GYH : 이번 프레임에 월드에서 시작한 누르기를 뗐다 </summary>
    public bool IsUp { get; private set; }

    /// <summary> GYH : 이번 프레임에 뗐고, 짧게 눌렀고 거의 안 움직였다 </summary>
    public bool IsClick { get; private set; }

    /// <summary> GYH : 월드 누르기를 누르고 있던 시간(초) </summary>
    public float HoldTime { get; private set; }

    private bool _wasPressed;
    private bool _isMoved;
    private float _startX;
    private float _startY;

    #endregion ===== 상태 =====

    /// <summary> GYH : 이번 프레임 값으로 판정을 갱신한다 </summary>
    public void Update(bool isPressed, float x, float y, bool isOverUI, bool isBlocked, float deltaTime)
    {
        bool wasPressed = _wasPressed;
        _wasPressed = isPressed;

        IsDown = false;
        IsUp = false;
        IsClick = false;

        if (!isPressed)
        {
            UpdateRelease(x, y, isBlocked, deltaTime);
            return;
        }

        if (!wasPressed)
        {
            HoldTime = 0f;

            // UI 위에서 시작한 누르기는 뗄 때까지 월드 입력이 아니다
            if (isOverUI || isBlocked)
            {
                return;
            }

            IsDown = true;
            IsHold = true;
            _isMoved = false;
            _startX = x;
            _startY = y;
            return;
        }

        if (!IsHold)
        {
            return;
        }

        // 누르는 도중 팝업 등으로 막히면 그 누르기는 취소한다
        if (isBlocked)
        {
            Cancel();
            return;
        }

        UpdateHold(x, y, deltaTime);
    }

    /// <summary> GYH : 진행 중인 누르기를 취소한다 </summary>
    public void Cancel()
    {
        IsDown = false;
        IsHold = false;
        HoldTime = 0f;
    }

    private void UpdateRelease(float x, float y, bool isBlocked, float deltaTime)
    {
        if (!IsHold)
        {
            return;
        }

        if (isBlocked)
        {
            Cancel();
            return;
        }

        IsHold = false;
        UpdateHold(x, y, deltaTime);

        IsUp = true;
        IsClick = HoldTime <= ClickMaxTime && !_isMoved;
    }

    private void UpdateHold(float x, float y, float deltaTime)
    {
        HoldTime += deltaTime;

        float moveX = x - _startX;
        float moveY = y - _startY;

        // 멀리 갔다가 돌아와도 클릭이 아니다
        if (moveX * moveX + moveY * moveY > ClickMaxMove * ClickMaxMove)
        {
            _isMoved = true;
        }
    }
}
