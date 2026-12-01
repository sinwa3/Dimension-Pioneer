using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// </summary>

namespace Utilities
{

    public static class ULog
    {
        // 일반 로그와 경고의 출력을 켜거나 끕니다.
        public static bool _isEnable { get; set; } = true;
    
        private static readonly HashSet<string> shownWarnings = new HashSet<string>();
    
        // 일반 메시지를 출력합니다.
        public static void Log(string msg = null)
        {
            Log(msg, null);
        }
    
        // Console에서 로그를 누르면 context로 넘긴 오브젝트를 찾을 수 있습니다.
        public static void Log(string msg, Object context)
        {
            if (_isEnable)
            {
                Debug.Log(msg, context);
            }
        }
    
        // 경고를 출력합니다.
        public static void Warn(string msg = null)
        {
            if (_isEnable)
            {
                Debug.LogWarning(msg);
            }
        }
    
        // 같은 문구의 경고를 한 플레이 세션에 한 번만 출력합니다.
        public static void WarnOnce(string msg)
        {
            if (_isEnable && shownWarnings.Add(msg))
            {
                Debug.LogWarning(msg);
            }
        }
    
        // 로그 스위치가 꺼져 있어도 오류를 출력합니다.
        public static void Error(string msg = null)
        {
            Debug.LogError(msg);
        }
    
        // catch에서 받은 예외와 스택 트레이스를 출력합니다.
        public static void Exception(System.Exception ex)
        {
            Debug.LogException(ex);
        }
    
        // 값이 null이거나 이미 파괴된 Unity 오브젝트이면 true입니다.
        public static bool IsNull(object value)
        {
            if (value is Object obj)
            {
                return obj == null;
            }
    
            return value == null;
        }
    
        // 두 필드가 같은 유효한 Unity 오브젝트를 가리키면 true입니다.
        public static bool IsSameReference(Object first, Object second)
        {
            return first != null && first == second;
        }
    
        // 새 플레이 세션을 시작하면 로그를 켜고 이전 경고 기록을 지웁니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _isEnable = true;
            shownWarnings.Clear();
        }
    }
}