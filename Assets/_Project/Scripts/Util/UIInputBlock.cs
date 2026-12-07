/// <summary> GYH : 지금 떠 있는 UI를 보고 월드 입력을 막을지 정한다 </summary>
public static class UIInputBlock
{
    /// <summary> GYH : 로딩, 팝업, 스크린이 떠 있거나 HUD를 숨겼으면 막는다 </summary>
    public static bool IsBlocked(bool isLoading, bool hasPopup, bool hasScreen, bool hasHUD, bool isHUDVisible)
    {
        if (isLoading || hasPopup || hasScreen)
        {
            return true;
        }

        return hasHUD && !isHUDVisible;
    }
}
