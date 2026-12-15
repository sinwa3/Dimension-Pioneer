using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary> 다음 Scene을 로드하고 로딩 순서를 관리한다. </summary>
public class LoadingScene : BaseScene
{
    #region ===== 참조 =====

    private LoadingHUD _hud;

    #endregion ===== 참조 =====

    protected override void OnAwake()
    {
        _hud = GetComponentInChildren<LoadingHUD>(true);

        if (_hud == null)
        {
            CPrint.Error("[LoadingScene] LoadingHUD를 찾을 수 없습니다.");
        }
    }

    protected override void OnStart()
    {
        if (Managers.Scene.NextScene == SceneType.None)
        {
            CPrint.Error("[LoadingScene] NextScene이 설정되지 않았습니다.");
            return;
        }

        Managers.Sound?.StopBgm();
        
        LoadSceneAsync(this.GetCancellationTokenOnDestroy()).Forget();
    }

    protected override void OnUpdate()
    {
    }

    /// <summary> 다음 Scene을 로드한다. </summary>
    private async UniTask LoadSceneAsync(CancellationToken token)
    {
        try
        {
            // 1. 다음 Scene 비동기 로딩
            await UniTask.Yield(PlayerLoopTiming.Update, token);

            AsyncOperation operation = SceneManager.LoadSceneAsync(Managers.Scene.NextScene.ToString());

            if (operation == null)
            {
                CPrint.Error($"[LoadingScene] Scene 로드 실패: {Managers.Scene.NextScene}");
                Managers.Scene.CancelLoading();
                return;
            }

            operation.allowSceneActivation = false;

            // 2. Scene 로딩 진행률 표시
            // 3. 씬 로딩 완료(operation.progress == 0.9)후 게이지를 100%까지 채운다.
            await ShowProgressAsync(operation, token);

            Managers.Scene.ResetForNewGame();

            // 정리가 예외를 내도 다음 씬은 열어야 한다
            try
            {
                Managers.Scene.ClearCurrentScene();
            }
            catch (Exception exception)
            {
                CPrint.Error($"[LoadingScene] 씬을 정리하다가 예외가 났습니다.\n{exception}");
            }

            // 4. 게이지가 다 차면 바로 넘어간다. 씬 활성 완료(operation.progress == 1)
            operation.allowSceneActivation = true;
        }
        catch (OperationCanceledException)
        {
            // 로딩 씬 파괴 시 (로딩 씬에서 플레이 정지)
        }
        catch (Exception exception)
        {
            CPrint.Error($"[LoadingScene] {exception}");
            Managers.Scene.CancelLoading();
        }
    }

    /// <summary> GYH : 로딩이 끝날 때까지 게이지를 보여 준다 </summary>
    // 게이지가 실패해도 로딩은 끝까지 기다린다
    private async UniTask ShowProgressAsync(AsyncOperation operation, CancellationToken token)
    {
        try
        {
            await LoadSceneProgressAsync(operation, token);
            await FillProgressAsync(1f, token);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            CPrint.Error($"[LoadingScene] 게이지를 표시하지 못했습니다. 로딩은 이어 갑니다.\n{exception}");

            await UniTask.WaitUntil(() => operation.progress >= 0.9f, cancellationToken: token);
        }
    }

    /// <summary> Scene 로딩 진행률을 HUD에 반영한다. </summary>
    private async UniTask LoadSceneProgressAsync(AsyncOperation operation, CancellationToken token)
    {
        while (operation.progress < 0.9f)
        {
            token.ThrowIfCancellationRequested();

            // Unity의 Scene 진행률 0~0.9를 0~1로 변환한다.
            float sceneProgress = Mathf.Clamp01(operation.progress / 0.9f);

            // HUD 게이지를 실제 Scene 진행률까지 증가시킨다.
            await FillProgressAsync(sceneProgress, token);

            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }

    /// <summary> GYH : HUD가 있을 때만 게이지를 채운다 </summary>
    private async UniTask FillProgressAsync(float progress, CancellationToken token)
    {
        if (_hud == null)
        {
            return;
        }

        await _hud.FillLoadingProgressAsync(progress, token);
    }
}