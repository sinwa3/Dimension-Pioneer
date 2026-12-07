using UnityEngine;

/// <summary> 게임 전역에서 사용하는 매니저들을 생성하고 관리한다. </summary>
// 다른 스크립트의 Update가 이번 프레임 입력을 보게 먼저 돈다
[DefaultExecutionOrder(-100)]
public class Managers : MonoBehaviour
{
    private static bool _isQuitting;
    public static bool IsQuit => _isQuitting || !Application.isPlaying;
    
    #region ===== 인스턴스 =====

    private static Managers _instance;

    private static Managers Instance
    {
        get
        {
            if (_instance != null)
            {
                return _instance;
            }

            if (IsQuit || !TryInitialize())
            {
                return null;
            }

            return _instance;
        }
    }

    #endregion ===== 인스턴스 =====

    #region ===== Core =====

    private readonly InputManager _input = new();
    public static InputManager Input => Instance?._input;

    private readonly ResourceManager _resource = new();
    public static ResourceManager Resource => Instance?._resource;

    private readonly PoolManager _pool = new();
    public static PoolManager Pool => Instance?._pool;

    private readonly EventManager _event = new();
    public static EventManager Event => Instance?._event;
    
    private readonly TableManager _table = new();
    public static TableManager Table => Instance?._table;

    private readonly CurrencyManager _currency = new();
    public static CurrencyManager Currency => Instance?._currency;

    #endregion ===== CORE =====

    private void Update()
    {
        if (IsQuit)
        {
            return;
        }

        _input.OnUpdate();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            return;
        }

        // 다른 창에 갔다 오면 누르기를 취소한다
        _input.CancelPress();
    }

    private void OnApplicationQuit()
    {
        _isQuitting = true;
    }

    #region ===== 초기화 =====

    /// <summary> Managers 싱글톤 인스턴스를 생성하고 초기화한다. </summary>
    private static bool TryInitialize()
    {
        if (!Application.isPlaying)
        {
            return false;
        }

        if (_instance != null)
        {
            return false;
        }
        
        GameObject managerObject = new GameObject("@Managers");
        DontDestroyOnLoad(managerObject);
        
        _instance = managerObject.AddComponent<Managers>();

        // 테이블 읽기가 Managers.Resource를 쓰므로 _instance를 넣은 뒤에 부른다
        try
        {
            _instance._table.Load();
        }
        catch (System.Exception exception)
        {
            CPrint.Error($"[Managers] 테이블을 읽다가 예외가 났습니다.\n{exception}");
        }

        return true;
    }

    #endregion ===== 초기화 =====
}
