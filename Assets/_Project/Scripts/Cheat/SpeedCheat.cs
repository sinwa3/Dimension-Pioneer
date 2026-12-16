#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary> GYH : 게임 속도를 바꾼다 </summary>
public class SpeedCheat : BaseCheat
{
    private static readonly float[] TimeScales = { 0.5f, 1f, 2f, 4f, 8f };

    private float _timeScale = 1f;

    public override string Title => $"속도 (x{_timeScale})";

    // 팝업이 일시정지를 풀며 1로 돌린 속도를 다시 적용
    public override void OnUpdate()
    {
        if (!Mathf.Approximately(_timeScale, 1f) && Mathf.Approximately(Time.timeScale, 1f))
        {
            Time.timeScale = _timeScale;
        }
    }

    public override void Draw()
    {
        GUILayout.BeginHorizontal();

        foreach (float timeScale in TimeScales)
        {
            DrawButton($"x{timeScale}", () => SetTimeScale(timeScale));
        }

        GUILayout.EndHorizontal();
    }

    private void SetTimeScale(float timeScale)
    {
        _timeScale = timeScale;

        // 일시정지 중이면 풀린 뒤에 적용
        if (Time.timeScale > 0f)
        {
            Time.timeScale = timeScale;
        }
    }
}
#endif
