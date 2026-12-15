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

    private const string NoticeTitle = "알림";
    private const string SaveFailedNotice = "진행 상황을 저장하지 못했습니다.\n지금 끄면 최근 진행을 잃을 수 있습니다.";
    private const string ResetFailedNotice = "저장 데이터를 초기화하지 못했습니다.\n기존 진행을 유지합니다.";
    private const string CannotSaveNotice = "저장 파일에 접근할 수 없습니다.\n이번 플레이는 저장되지 않습니다.";
    private const string LoadFailedNotice = "게임 화면을 열지 못했습니다.\n다시 시도해 주세요.";

    // 같은 불러오기 결과를 씬마다 다시 알리지 않게 기억한다
    private SaveReadResult _notifiedResult;

    // 다음 씬이 열리면 보여 줄 알림
    private string _nextNotice;

    private bool _isNewGameReserved;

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

        SaveBeforeLeaving();
        ChangeScene(SceneType.LoadingScene.ToString());

        return true;
    }

    /// <summary> GYH : 새 게임을 예약하고 게임 씬으로 간다 </summary>
    // 저장은 게임 씬을 다 읽은 뒤 ResetForNewGame이 지운다. 로딩에 실패하면 기존 진행이 남는다
    public bool StartNewGame()
    {
        if (!LoadSceneWithLoading(SceneType.GameScene))
        {
            return false;
        }

        _isNewGameReserved = true;

        return true;
    }

    /// <summary> GYH : 새 게임을 예약했으면 저장을 지운다. 로딩 씬이 게임 씬을 열기 직전에 부른다 </summary>
    public void ResetForNewGame()
    {
        if (!_isNewGameReserved)
        {
            return;
        }

        _isNewGameReserved = false;

        if (Managers.Data.DeleteSave())
        {
            // 지운 진행을 저장하지 못했다는 알림은 필요 없다
            _nextNotice = null;
            return;
        }

        _nextNotice = Managers.Data.LoadResult == SaveReadResult.Unavailable ? CannotSaveNotice : ResetFailedNotice;
    }

    /// <summary> GYH : 다음 씬을 읽지 못하면 타이틀로 돌아간다 </summary>
    public void CancelLoading()
    {
        _isNewGameReserved = false;
        _nextNotice = LoadFailedNotice;

        ChangeScene(SceneType.TitleScene.ToString());
    }

    /// <summary> 로딩 씬을 거치지 않고 동기로 씬을 전환한다. </summary>
    public bool LoadScene(SceneType scene)
    {
        if (!CanChangeTo(scene))
        {
            return false;
        }

        // 돌아온 씬이 옛 값을 읽지 않게 저장하고 떠난다
        SaveBeforeLeaving();
        ChangeScene(scene.ToString());

        return true;
    }

    /// <summary> GYH : 떠나기 전에 저장한다. 실패하면 다음 씬에서 알린다 </summary>
    // 진행은 메모리에 남아 있어 실패해도 막지 않는다. 막으면 저장이 안 되는 PC에서 갇힌다
    private void SaveBeforeLeaving()
    {
        if (!Managers.Data.Save())
        {
            _nextNotice = Managers.Data.LoadResult == SaveReadResult.Unavailable ? CannotSaveNotice : SaveFailedNotice;
        }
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

        if (!Managers.Data.DeleteSave())
        {
            TryShowNotice("저장 데이터를 초기화하지 못했습니다.\n다시 시도해 주세요.");
            return false;
        }

        ChangeScene(sceneName);

        return true;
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

    /// <summary> GYH : 미뤄 둔 알림이나 저장을 불러온 결과를 알린다. 로딩 씬이 아닌 씬이 시작할 때 부른다 </summary>
    public void NotifySaveFailure()
    {
        if (_nextNotice != null)
        {
            if (TryShowNotice(_nextNotice))
            {
                _nextNotice = null;
            }

            return;
        }

        SaveReadResult result = Managers.Data.LoadResult;

        if (result == _notifiedResult)
        {
            return;
        }

        string message = GetLoadResultMessage(result);

        if (message == null || TryShowNotice(message))
        {
            _notifiedResult = result;
        }
    }

    /// <summary> GYH : 불러오기 결과를 알릴 문장을 반환한다. 알릴 것이 없으면 null </summary>
    private static string GetLoadResultMessage(SaveReadResult result)
    {
        return result switch
        {
            SaveReadResult.Recovered => "저장 파일이 깨져 사본을 불러왔습니다.\n최근 진행 일부가 다를 수 있습니다.",
            SaveReadResult.Failed => "저장 파일을 읽지 못해 처음부터 시작합니다.",
            SaveReadResult.Unavailable => "저장 파일을 불러오지 못했습니다.\n타이틀에서 이어하기를 다시 눌러 주세요.",
            _ => null,
        };
    }

    /// <summary> GYH : 확인 버튼만 있는 알림을 띄운다. 띄우지 못하면 false </summary>
    private static bool TryShowNotice(string message)
    {
        // 알림이 실패해도 부른 쪽의 나머지 코드는 돌아야 한다
        try
        {
            AlertPopup popup = Managers.UI.OpenPopup<AlertPopup>();

            if (popup == null)
            {
                return false;
            }

            popup.Set(NoticeTitle, message);

            return true;
        }
        catch (Exception exception)
        {
            CPrint.Error($"[ScenesManager] 알림을 띄우다가 예외가 났습니다.\n{exception}");
            return false;
        }
    }

    #endregion ===== 알림 =====
}
