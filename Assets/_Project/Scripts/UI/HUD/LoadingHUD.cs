using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> 로딩 게이지와 상태 문구를 표시한다. </summary>
public class LoadingHUD : BaseHUD
{
    private enum Sliders
    {
        LoadingSlider,
    }

    private enum Images
    {
        Bg,
    }

    private enum Texts
    {
        StatusText,
    }

    #region ===== 참조 =====

    [Header("배경 애니메이션")]
    [SerializeField] private Sprite[] _frames;
    [SerializeField, Min(0.01f)] private float _frameDuration = 0.1f;

    private float _frameTime;
    private int _frameIndex;

    #endregion ===== 참조 =====

    protected override void OnAwake()
    {
        Bind<Slider>(typeof(Sliders));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Image>(typeof(Images));

        InitializeBackground();
    }

    protected override void OnStart()
    {
    }

    protected override void OnUpdate()
    {
        PlayBackgroundAnimation();
    }

    /// <summary> 로딩 상태 문구를 표시한다. </summary>
    public void SetLoadingText(string message)
    {
        Get<TMP_Text>(Texts.StatusText).text = message;
    }

    /// <summary> 목표 진행률까지 게이지를 증가시키며 퍼센트를 표시한다. </summary>
    public async UniTask FillLoadingProgressAsync(float targetProgress, CancellationToken token)
    {
        Slider loadingSlider = Get<Slider>(Sliders.LoadingSlider);
        targetProgress = Mathf.Clamp01(targetProgress);

        while (loadingSlider.value < targetProgress)
        {
            token.ThrowIfCancellationRequested();

            // 일시정지한 채 씬을 바꿔도 게이지가 멈추지 않게 한다
            loadingSlider.value = Mathf.MoveTowards(loadingSlider.value, targetProgress, Time.unscaledDeltaTime);

            SetLoadingText($"로딩 중 ({Mathf.FloorToInt(loadingSlider.value * 100f)}%)");

            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }

        // 목표 진행률에 정확히 도달했는지 확인하고 마지막 값을 반영한다.
        loadingSlider.value = targetProgress;

        if (targetProgress >= 1f)
        {
            SetLoadingText("로딩 완료 (100%)");
        }
        else
        {
            SetLoadingText($"로딩 중 ({Mathf.FloorToInt(targetProgress * 100f)}%)");
        }
    }

    #region ===== 배경 애니메이션 =====

    /// <summary> BG의 스프라이트 애니메이션을 재생한다. </summary>
    private void PlayBackgroundAnimation()
    {
        Image background = Get<Image>(Images.Bg);

        if (background == null || _frames == null || _frames.Length < 2 || _frameDuration <= 0f)
        {
            return;
        }

        _frameTime += Time.unscaledDeltaTime;

        int steps = Mathf.FloorToInt(_frameTime / _frameDuration);

        if (steps == 0)
        {
            return;
        }

        _frameTime -= steps * _frameDuration;
        _frameIndex = (_frameIndex + steps) % _frames.Length;

        background.sprite = _frames[_frameIndex];
    }

    /// <summary> 배경 첫 프레임을 설정한다. </summary>
    private void InitializeBackground()
    {
        _frameIndex = 0;
        _frameTime = 0f;

        Image background = Get<Image>(Images.Bg);

        if (background == null)
        {
            return;
        }

        Sprite firstFrame = _frames is { Length: > 0 } ? _frames[0] : null;

        background.type = Image.Type.Simple;
        background.preserveAspect = firstFrame != null;
        background.color = firstFrame != null ? Color.white : Color.black;
        background.sprite = firstFrame;
    }

    #endregion ===== 배경 애니메이션 =====
}