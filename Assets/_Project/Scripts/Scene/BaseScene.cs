using UnityEngine;
using UnityEngine.EventSystems;

public enum SceneType : ushort
{
    None,
    TitleScene,
    LoadingScene,
    GameScene,
}

/// <summary> 모든 게임 씬의 초기화와 정리 기능을 제공하는 기본 씬 클래스다. </summary>
public abstract class BaseScene : MonoBehaviour
{
    public SceneType Type { get; private set; }

    private void Awake()
    {
        InitializeEventSystem();
        InitializeSceneType();

        Managers.Scene.SetCurrentScene(this);
        Managers.UI.CloseLoadingUI();

        OnAwake();
    }

    /// <summary> 씬의 초기화가 완료된 후 Awake 단계에서 실행한다. </summary>
    protected abstract void OnAwake();

    private void Start()
    {
        DynamicGI.UpdateEnvironment();

        Managers.UI.RefreshHUDCamera();
        
        OnStart();

        if (Type != SceneType.LoadingScene)
        {
            Managers.Scene.NotifySaveFailure();
        }
    }

    /// <summary> 씬의 Start 단계에서 실행한다. </summary>
    protected abstract void OnStart();

    private void Update()
    {
        OnUpdate();
    }

    /// <summary> 씬의 Update 단계에서 실행한다. </summary>
    protected abstract void OnUpdate();

    #region ===== 초기화 =====

    /// <summary> EventSystem이 없으면 생성하고, 키보드로 UI를 누르는 기능을 끈다. </summary>
    private void InitializeEventSystem()
    {
        EventSystem eventSystem = FindObjectOfType<EventSystem>();

        if (eventSystem == null)
        {
            eventSystem = SpawnEventSystem();
        }

        if (eventSystem == null)
        {
            CPrint.Error("[BaseScene] EventSystem을 생성하지 못했습니다.");
            return;
        }

        // 켜 두면 마지막에 클릭한 버튼이 Enter, 스페이스로 또 눌린다. 팝업 뒤에 있어도 눌린다
        eventSystem.sendNavigationEvents = false;
    }

    /// <summary> GYH : EventSystem 프리팹을 생성한다 </summary>
    private EventSystem SpawnEventSystem()
    {
        GameObject eventSystemObject = Managers.Resource.Spawn(ResourceKey.Path.Misc + ResourceKey.Name.Event);

        if (eventSystemObject == null)
        {
            return null;
        }

        eventSystemObject.name = nameof(EventSystem);

        return eventSystemObject.GetComponent<EventSystem>();
    }

    /// <summary> 현재 씬 클래스 이름을 기준으로 SceneType을 초기화한다. </summary>
    private void InitializeSceneType()
    {
        if (Utils.TryParseEnum(GetType().Name, out SceneType sceneType))
        {
            Type = sceneType;
            return;
        }

        CPrint.Error($"[BaseScene] SceneType을 찾을 수 없습니다. [{GetType().Name}]");
    }

    /// <summary> 씬에서 사용한 UI, 리소스, 오브젝트 풀 등을 정리한다. </summary>
    public virtual void Clear()
    {
        Managers.UI.Clear();
        Managers.Resource.Clear();
        Managers.Pool.Clear();
        Managers.Sound.Clear();
    }

    #endregion ===== 초기화 =====
}