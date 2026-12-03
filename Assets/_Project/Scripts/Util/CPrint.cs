using System;
using UnityEngine;

public enum PrintType : ushort
{
    Log,
    Success,
    Warning,
    Error
}

public static class CPrint
{
    // 로그 출력 스위치
    public static bool EnableLog = true;

    // 들여쓰기 레벨
    private static int _indentLevel;

    // 공백 개수
    private const int IndentSize = 10;

    #region ===== Log =====

    /// <summary> 일반 </summary>
    public static void Log(object message)
    {
        Emit(PrintType.Log, message);
    }

    /// <summary> 성공 </summary>
    public static void Success(object message)
    {
        Emit(PrintType.Success, message);
    }

    /// <summary> 경고 </summary>
    public static void Warning(object message)
    {
        Emit(PrintType.Warning, message);
    }

    /// <summary> 에러 </summary>
    public static void Error(object message)
    {
        // 에러는 빌드에서도 남아야 해서 Emit을 거치지 않는다
        Debug.LogError($"<color=#EF5350>[ERROR]</color> {message}");
    }

    #endregion

    /// <summary> 에디터 또는 Development Build에서만 로그를 출력한다. Release Build에서는 호출 코드 자체가 제거된다. </summary>
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    private static void Emit(PrintType type, object message)
    {
        if (!EnableLog)
        {
            return;
        }

        string indent = new string(' ', _indentLevel * IndentSize);

        switch (type)
        {
            case PrintType.Log:
            {
                Debug.Log($"{indent}<color=#4FC3F7>[LOG]</color> {message}");
                break;
            }

            case PrintType.Success:
            {
                Debug.Log($"{indent}<color=#66BB6A>[SUCCESS]</color> {message}");
                break;
            }

            case PrintType.Warning:
            {
                Debug.Log($"{indent}<color=#FFD54F>[WARNING]</color> {message}");
                break;
            }
        }
    }
}