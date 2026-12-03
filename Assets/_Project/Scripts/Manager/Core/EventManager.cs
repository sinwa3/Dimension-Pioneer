using System;

/// <summary> 게임 전역에서 사용하는 이벤트를 관리하고 발행한다. </summary>
public class EventManager
{
    #region ===== 이벤트 =====

    public event Action OnPause;
    public event Action OnResume;

    #endregion ===== 이벤트 =====

    #region ===== 이벤트 발행 =====

    /// <summary> 게임이 일시정지 되었음을 알린다. </summary>
    public void RaisePause()
    {
        OnPause?.Invoke();
    }
    
    /// <summary> 게임이 일시정지 상태에서 해제되었음을 알린다. </summary>
    public void RaiseResume()
    {
        OnResume?.Invoke();
    }

    #endregion ===== 이벤트 발행 =====
}