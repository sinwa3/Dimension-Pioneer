using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary> 현재 게임 씬을 관리하고 로딩 씬을 통한 씬 전환을 처리한다. </summary>
public class ScenesManager : MonoBehaviour
{
    #region ===== 현재 씬 =====

    private BaseScene _currentScene;
    public BaseScene CurrentScene => _currentScene;

    #endregion ===== 현재 씬 =====

    #region ===== 다음 씬 =====

    private SceneType _prevScene = SceneType.None;
    public SceneType PrevScene => _prevScene;
    private SceneType _nextScene = SceneType.None;
    public SceneType NextScene => _nextScene;

    /// <summary> GYH : 씬을 바꾸는 중인지 </summary>
    public bool IsChanging { get; private set; }

    // 열리기를 기다리는 씬 이름
    private string _pendingSceneName;

    #endregion ===== 다음 씬 =====

    public event Action OnSceneLoaded;

    private bool _isSaveFailureNotified;

    private void Awake()
    {
        SceneManager.sceneLoaded += HandleUnitySceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleUnitySceneLoaded;
    }

    #region ===== 씬 관리 =====

    /// <summary> 현재 활성화된 BaseScene을 등록한다. </summary>
    public void SetCurrentScene(BaseScene scene)
    {
        if (scene == null)
        {
            CPrint.Error("[ScenesManager] 등록할 BaseScene이 null입니다.");
            return;
        }

        CPrint.Log($"[ScenesManager] SetCurrentScene ({scene.GetType().Name})");

        _currentScene = scene;

        if (_currentScene.Type != SceneType.LoadingScene)
        {
            _prevScene = SceneType.None;
            _nextScene = SceneType.None;

            // 새 씬의 OnAwake에서 바로 다음 씬을 부를 수 있게 여기서도 푼다
            IsChanging = false;
        }

        OnSceneLoaded?.Invoke();
    }

    /// <summary> 로딩 씬을 거쳐 지정된 씬으로 전환한다. </summary>
    public bool LoadSceneWithLoading(SceneType nextScene)
    {
        if (_currentScene == null)
        {
            CPrint.Error("[ScenesManager] 현재 Scene에 BaseScene이 존재하지 않습니다.");
            return false;
        }

        if (!CanChangeTo(nextScene) || !CanChangeTo(SceneType.LoadingScene.ToString()))
        {
            return false;
        }

        _prevScene = _currentScene.Type;
        CPrint.Log($"[ScenesManager] LoadSceneWithLoading [PrevScene] : ({_prevScene})");
        _nextScene = nextScene;
        CPrint.Log($"[ScenesManager] LoadSceneWithLoading [NextScene] : ({_nextScene})");

        Managers.Data.Save();
        ChangeScene(SceneType.LoadingScene.ToString());

        return true;
    }

    /// <summary> 로딩 씬을 거치지 않고 동기로 씬을 전환한다. </summary>
    public bool LoadScene(SceneType scene)
    {
        if (!CanChangeTo(scene))
        {
            return false;
        }

        // 돌아온 씬이 옛 값을 읽지 않게 저장하고 떠난다
        Managers.Data.Save();
        ChangeScene(scene.ToString());

        return true;
    }

    /// <summary> GYH : 저장을 지우고 지금 씬을 처음부터 다시 연다 </summary>
    // 옛 상태가 다시 저장되지 않게 저장 없이 바로 다시 부른다
    public bool DeleteSaveAndReload()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (!CanChangeTo(sceneName))
        {
            return false;
        }

        bool isDeleted = Managers.Data.DeleteSave();

        if (!isDeleted)
        {
            CPrint.Error("[ScenesManager] 저장 파일을 지우지 못했습니다. 다음 실행 때 옛 저장이 보일 수 있습니다.");
        }

        ChangeScene(sceneName);

        return isDeleted;
    }

    /// <summary> 현재 등록된 씬을 정리한다. </summary>
    // 게임 중에 부르면 UI, 풀, 사운드가 통째로 비워진다
    public void ClearCurrentScene()
    {
        if (_currentScene == null)
        {
            return;
        }

        _currentScene.Clear();
    }

    /// <summary> GYH : 지금 그 씬으로 갈 수 있는지 확인한다 </summary>
    private bool CanChangeTo(SceneType scene)
    {
        // 로딩 씬은 LoadSceneWithLoading이 다음 씬을 정해 준 뒤에만 연다
        if (scene == SceneType.None || scene == SceneType.LoadingScene)
        {
            CPrint.Error($"[ScenesManager] 직접 갈 수 없는 씬입니다. [{scene}]");
            return false;
        }

        return CanChangeTo(scene.ToString());
    }

    private bool CanChangeTo(string sceneName)
    {
        if (IsChanging)
        {
            CPrint.Error($"[ScenesManager] 씬을 바꾸는 중이라 요청을 무시합니다. [{sceneName}]");
            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            CPrint.Error($"[ScenesManager] Build Settings에 없는 씬입니다. [{sceneName}]");
            return false;
        }

        return true;
    }

    /// <summary> GYH : 지금 씬을 정리하고 다음 씬을 부른다 </summary>
    private void ChangeScene(string sceneName)
    {
        IsChanging = true;
        _pendingSceneName = sceneName;

        // 버튼을 누른 채 씬이 바뀌면 새 씬에서 누르기가 이어진다
        Managers.Input.CancelPress();

        // Clear가 예외를 내도 씬은 불러야 한다
        try
        {
            ClearCurrentScene();
        }
        catch (Exception exception)
        {
            CPrint.Error($"[ScenesManager] 씬을 정리하다가 예외가 났습니다.\n{exception}");
        }

        SceneManager.LoadScene(sceneName);
    }

    private void HandleUnitySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive)
        {
            return;
        }

        // 새 씬이 OnAwake에서 이미 다음 씬을 불렀으면 그 씬을 기다린다
        if (scene.name != _pendingSceneName)
        {
            return;
        }

        // 로딩 씬이 다음 씬을 부르는 동안은 계속 바꾸는 중이다
        if (scene.name == SceneType.LoadingScene.ToString() && _nextScene != SceneType.None)
        {
            _pendingSceneName = _nextScene.ToString();
            return;
        }

        IsChanging = false;
    }

    #endregion ===== 씬 관리 =====

    #region ===== 알림 =====

    /// <summary> GYH : 저장 파일을 못 읽어 새로 시작했으면 한 번만 알린다 </summary>
    public void NotifySaveFailure()
    {
        if (_isSaveFailureNotified || Managers.Data.LoadResult != SaveReadResult.Failed)
        {
            return;
        }

        // 알림이 실패해도 씬의 나머지 시작 코드는 돌아야 한다
        try
        {
            AlertPopup popup = Managers.UI.OpenPopup<AlertPopup>();

            if (popup == null)
            {
                return;
            }

            popup.Set("저장 데이터", "저장 파일을 읽지 못해 처음부터 시작합니다.");
            _isSaveFailureNotified = true;
        }
        catch (Exception exception)
        {
            CPrint.Error($"[ScenesManager] 저장 깨짐 알림을 띄우다가 예외가 났습니다.\n{exception}");
        }
    }

    #endregion ===== 알림 =====
}
