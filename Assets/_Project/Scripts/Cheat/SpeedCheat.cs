#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary> GYH : 게임 속도를 바꾼다 </summary>
public class SpeedCheat : BaseCheat
{
    private static readonly float[] TimeScales = { 0.5f, 1f, 2f, 4f, 8f };

    private float _timeScale = 1f;

    public override string Title => $"속도 (x{_timeScale})";

    protected override void BuildRows()
    {
        Transform row = AddRow();

        foreach (float timeScale in TimeScales)
        {
            AddButton(row, $"x{timeScale}", () => SetTimeScale(timeScale));
        }
    }

    private void SetTimeScale(float timeScale)
    {
        _timeScale = timeScale;
        Time.timeScale = timeScale;
    }
}
#endif
