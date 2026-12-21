using UnityEngine;

/// <summary> 게임 전역에서 사용하는 매니저들을 생성하고 관리한다. </summary>
// 다른 Update보다 먼저 입력 갱신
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

    private readonly UIManager _ui = new();
    public static UIManager UI => Instance?._ui;

    private readonly ResourceManager _resource = new();
    public static ResourceManager Resource => Instance?._resource;

    private readonly PoolManager _pool = new();
    public static PoolManager Pool => Instance?._pool;

    private readonly EventManager _event = new();
    public static EventManager Event => Instance?._event;
    
    private readonly TableManager _table = new();
    public static TableManager Table => Instance?._table;

    private readonly DataManager _data = new();
    public static DataManager Data => Instance?._data;

    private readonly CurrencyManager _currency = new();
    public static CurrencyManager Currency => Instance?._currency;

    #endregion ===== CORE =====

    #region ===== Mono =====

    private static ScenesManager _scene;
    public static ScenesManager Scene
    {
        get
        {
            if (_scene != null)
            {
                return _scene;
            }

            if (IsQuit || Instance == null)
            {
                return null;
            }

            InitializeSceneManager();
            return _scene;
        }
    }

    private static SoundManager _sound;
    public static SoundManager Sound
    {
        get
        {
            if (_sound != null)
            {
                return _sound;
            }

            if (IsQuit || Instance == null)
            {
                return null;
            }

            InitializeSoundManager();
            return _sound;
        }
    }

    #endregion ===== Mono =====

    #region ===== Contents =====

    private readonly ZoneManager _zone = new();
    public static ZoneManager Zone => Instance?._zone;

    private readonly ExplorationManager _exploration = new();
    public static ExplorationManager Exploration => Instance?._exploration;
    #endregion ===== Contents =====

    private void Update()
    {
        if (IsQuit)
        {
            return;
        }

        // UI가 입력 차단을 먼저 정해야 월드 입력에 반영
        _ui.OnUpdate();
        _input.OnUpdate();

        // KMJ : 탐사 미션 타이머 및 깃발 클릭 처리
        _exploration.OnUpdate(Time.deltaTime);

        // 일시정지 중에도 자동 저장
        _data.OnUpdate(Time.unscaledDeltaTime);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            return;
        }

        // 다른 창에 갔다 오면 누르기 취소
        _input.CancelPress();

        // WebGL은 OnApplicationQuit이 안 와서 여기서 저장
        _data.Save();
    }

    private void OnApplicationQuit()
    {
        // 종료 표시 전에 저장
        _data.Save();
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

        // 테이블이 Managers.Resource를 써서 _instance를 넣은 뒤에 호출
        try
        {
            _instance._table.Load();
        }
        catch (System.Exception exception)
        {
            // 테이블에서 예외가 나도 저장은 불러오기
            CPrint.Error($"[Managers] 테이블을 읽다가 예외가 났습니다.\n{exception}");
        }

        // KMJ : 테이블 로드 직후, 세이브 로드 전에 탐사 상태 및 Zone 이벤트 구독 초기화
        _instance._exploration.Init();

        _instance.LoadSave();

        return true;
    }

    /// <summary> GYH : 매니저들을 저장에 연결하고 저장 파일을 불러온다 </summary>
    private void LoadSave()
    {
        _data.OnBeforeSave += () => _data.Current.Currencies = _currency.Export();
        _data.OnLoaded += () => _currency.Import(_data.Current.Currencies);

        // YSW : 구역 상태를 저장에 연결하고, 구역이 열리면 바로 저장한다(명세서 2-7)
        _data.OnBeforeSave += () => _zone.Export(_data.Current.Zone);
        _data.OnLoaded += () => _zone.Import(_data.Current.Zone);
        _zone.OnZoneOpened += _ => _data.Save();
        _zone.OnBeaconActivated += () => _data.Save();

        // 구역을 불러온 뒤에 탐사도 불러오기
        _data.OnBeforeSave += () => _exploration.Export(_data.Current.Exploration);
        _data.OnLoaded += () => _exploration.Import(_data.Current.Exploration);

        _data.Load();
    }

    /// <summary> SceneManager 오브젝트를 생성하고 Managers 하위에 등록한다. </summary>
    private static void InitializeSceneManager()
    {
        if (Instance == null || _scene != null)
        {
            return;
        }

        GameObject sceneManagerObject = new GameObject(nameof(ScenesManager));
        sceneManagerObject.transform.SetParent(Instance.transform);

        _scene = sceneManagerObject.GetOrAddComponent<ScenesManager>();
    }

    /// <summary> SoundManager 오브젝트를 생성하고 Managers 하위에 등록한다. </summary>
    private static void InitializeSoundManager()
    {
        if (Instance == null || _sound != null)
        {
            return;
        }

        GameObject soundManagerObject = new GameObject(nameof(SoundManager));
        soundManagerObject.transform.SetParent(Instance.transform);

        _sound = soundManagerObject.GetOrAddComponent<SoundManager>();
    }

    #endregion ===== 초기화 =====
}
