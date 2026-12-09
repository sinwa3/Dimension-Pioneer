/// <summary> GYH : 어두운 화면에서 밝게 남길 네모(왼쪽 아래 0, 오른쪽 위 1인 화면 비율) </summary>
public readonly struct SpotlightHole
{
    public float XMin { get; }
    public float YMin { get; }
    public float XMax { get; }
    public float YMax { get; }

    /// <summary> GYH : 밝은 곳이 없는지 </summary>
    public bool IsEmpty => XMax <= XMin || YMax <= YMin;

    private SpotlightHole(float xMin, float yMin, float xMax, float yMax)
    {
        XMin = xMin;
        YMin = yMin;
        XMax = xMax;
        YMax = yMax;
    }

    /// <summary> GYH : 화면 픽셀 네모를 여백만큼 넓혀 0~1 비율로 바꾼다 </summary>
    public static SpotlightHole FromScreen(float xMin, float yMin, float xMax, float yMax, float padding,
        float screenWidth, float screenHeight)
    {
        if (screenWidth <= 0f || screenHeight <= 0f)
        {
            return default;
        }

        // 모서리를 뒤집어 줘도 같은 네모로 본다
        if (xMin > xMax)
        {
            (xMin, xMax) = (xMax, xMin);
        }

        if (yMin > yMax)
        {
            (yMin, yMax) = (yMax, yMin);
        }

        // 여백이 음수라 네모가 뒤집히면 IsEmpty가 참이 된다
        return new SpotlightHole(
            Clamp01((xMin - padding) / screenWidth),
            Clamp01((yMin - padding) / screenHeight),
            Clamp01((xMax + padding) / screenWidth),
            Clamp01((yMax + padding) / screenHeight));
    }

    private static float Clamp01(float value)
    {
        if (value < 0f)
        {
            return 0f;
        }

        return value > 1f ? 1f : value;
    }
}
