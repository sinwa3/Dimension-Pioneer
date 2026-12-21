using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary> Popup UI의 입력, 열기 소리, 열기 및 닫기 애니메이션을 제공하는 기본 클래스다. </summary>
[RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
public abstract class BasePopup : BaseUI
{
    #region ===== 참조 =====
    
    private Image _background;
    private Image _dim;

    private Canvas _canvas;
    private CanvasGroup _bgCanvasGroup;
    
    #endregion ===== 참조 =====

    #region ===== 설정 =====

    private const string BgName = "Bg";
    private const string DimName = "Dim";
    private const string CloseButtonName = "CloseBtn";

    private const float DimAlpha = 0.6f;
    private const float DimFadeTime = 0.08f;

    private const float OpenTime = 0.12f;
    private const float CloseTime = 0.08f;

    [Header("딤")]
    [Tooltip("팝업 뒤를 어둡게 덮어 뒤쪽 UI 클릭을 막는다")]
    [SerializeField] private bool _useDim = true;
    [Tooltip("딤(팝업 바깥)을 누르면 닫는다")]
    [SerializeField] private bool _closeOnDimClick;

    #endregion ===== 설정 =====
    
    #region ===== 상태 =====
    
    public bool IsRaycastEnabled => _bgCanvasGroup != null && _bgCanvasGroup.blocksRaycasts;

    private Action _closeAction;
    private bool _isClosing;
    
    public override int SortingOrder => _canvas == null ? 2 : _canvas.sortingOrder;

    #endregion ===== 상태 =====
    
    #region ===== 애니메이션 =====

    public enum AnimationType
    {
        None,
        BgUp,
        BgDown,
    }

    [SerializeField] private AnimationType _animationType;

    [Header("BgUp 애니메이션")]
    [Tooltip("아래에서 위로 올라가는 거리")]
    [SerializeField] private float _bgUpOffsetY = 10f;

    [Header("BgDown 애니메이션")]
    [Tooltip("Bg가 위에서 내려오는 거리, 0이면 [DefaultBgDownDistance]을 사용")]
    [Min(0f)]
    [SerializeField] private float _bgDownDistance;

    private const float DefaultBgDownDistance = 300f;

    #endregion ===== 애니메이션 =====

    private void Awake()
    {
        OnAwake();

        _background = gameObject.FindChild<Image>(BgName);

        if (_background == null)
        {
            CPrint.Warning("[BasePopup] Bg이 없어 기본 배경을 생성합니다.");

            GameObject backgroundObject = new GameObject(BgName, typeof(RectTransform),  
                typeof(CanvasRenderer), typeof(Image));

            backgroundObject.transform.SetParent(transform, false);

            _background = backgroundObject.GetComponent<Image>();

            RectTransform rectTransform = _background.rectTransform;
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;

            _background.color = Color.white;
            _background.raycastTarget = true;
        }

        _canvas = GetComponent<Canvas>();
        _bgCanvasGroup = _background.gameObject.GetOrAddComponent<CanvasGroup>();
        _bgCanvasGroup.blocksRaycasts = false;

        // 프리팹에 빠져 있으면 딤과 버튼이 클릭을 못 받는다
        gameObject.GetOrAddComponent<GraphicRaycaster>();

        InitializeDim();
        InitializeCloseButton();

        Managers.UI.SetupCanvas(this);

        PlayAnimation(true);
        PlayDimFade(true);
    }

    /// <summary> GYH : 팝업 뒤를 덮는 딤을 준비한다 </summary>
    // 프리팹에 Dim이 없으면 코드로 만든다
    private void InitializeDim()
    {
        // 딤은 없는 것이 보통이라 에러를 남기는 FindChild를 쓰지 않는다
        Transform dimTransform = transform.Find(DimName);
        _dim = dimTransform != null ? dimTransform.GetComponent<Image>() : null;

        if (!_useDim)
        {
            if (dimTransform != null)
            {
                dimTransform.gameObject.SetActive(false);
            }

            _dim = null;
        }

        if (_dim == null && _useDim)
        {
            GameObject dimObject = new GameObject(DimName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dimObject.layer = gameObject.layer;
            dimObject.transform.SetParent(transform, false);
            dimObject.transform.SetAsFirstSibling();

            _dim = dimObject.GetComponent<Image>();
            _dim.color = new Color(0f, 0f, 0f, DimAlpha);

            RectTransform rectTransform = _dim.rectTransform;
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        if (_dim == null)
        {
            if (_closeOnDimClick)
            {
                CPrint.Error($"[BasePopup] 딤이 없어 바깥 클릭으로 닫을 수 없습니다. [{name}]");
            }

            return;
        }

        _dim.raycastTarget = true;

        Button dimButton = _dim.gameObject.GetOrAddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(HandleDimClicked);
    }

    /// <summary> GYH : CloseBtn이라는 버튼이 있으면 닫기에 연결한다 </summary>
    private void InitializeCloseButton()
    {
        // CloseBtn은 없어도 되니 에러를 남기는 FindChild를 쓰지 않는다
        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            if (button.name == CloseButtonName)
            {
                button.onClick.AddListener(HandleCloseClicked);
                return;
            }
        }
    }

    private void HandleDimClicked()
    {
        // 열리는 연출이 끝나기 전의 클릭은 받지 않는다
        if (_closeOnDimClick && IsRaycastEnabled)
        {
            Close();
        }
    }

    private void HandleCloseClicked()
    {
        Close();
    }

    protected abstract void OnAwake();

    private void Start()
    {
        OnStart();

        // 소리에서 예외가 나도 버튼은 동작하게 OnStart 뒤에 호출
        Managers.Sound.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
    }

    protected abstract void OnStart();

    /// <summary> Popup 열기 애니메이션이 완료된 후 호출한다. </summary>
    protected virtual void OnOpened()
    {
        if (_bgCanvasGroup == null)
        {
            return;
        }

        _bgCanvasGroup.blocksRaycasts = true;
    }

    private void Update()
    {
        OnUpdate();
    }

    protected virtual void OnUpdate()
    {
    }

    /// <summary> Popup에서 처리할 입력을 확인한다. 기본은 Esc로 닫기 </summary>
    public virtual void OnInputKey()
    {
        if (Managers.Input.TryUseEsc())
        {
            Close();
        }
    }

    protected virtual void OnDestroy()
    {
        transform.DOKill(true);
        DOTween.Kill(gameObject);

        // 닫히는 중에 강제로 닫히면 닫기 콜백은 실행되지 않는다
        if (_closeAction != null && !Managers.IsQuit)
        {
            CPrint.Error($"[BasePopup] 닫히는 중에 파괴되어 닫기 콜백이 실행되지 않았습니다. [{name}]");
        }

        // 연출 도중 파괴되면 콜백이 파괴된 팝업을 건드린다
        if (_background != null)
        {
            _background.transform.DOKill();
        }

        if (_bgCanvasGroup != null)
        {
            _bgCanvasGroup.DOKill();
        }

        if (_dim != null)
        {
            _dim.DOKill();
        }

        DestroyOverride();
    }

    protected virtual void DestroyOverride()
    {
    }

    /// <summary> Popup을 닫고 닫기 완료 후 전달받은 콜백을 실행한다. </summary>
    // 닫히는 중에 또 부르면 무시한다
    // 닫힐 때 꼭 해야 하는 일은 DestroyOverride에 둔다
    protected virtual void Close(Action closeAction = null)
    {
        if (_isClosing)
        {
            return;
        }

        // Awake가 도중에 멈춘 팝업은 연출 없이 바로 닫는다
        if (_bgCanvasGroup == null)
        {
            CPrint.Error($"[BasePopup] 초기화가 끝나지 않은 Popup이라 바로 닫습니다. [{name}]");
            _isClosing = true;
            _closeAction = closeAction;
            CloseImmediately();
            return;
        }

        _isClosing = true;
        _bgCanvasGroup.blocksRaycasts = false;
        _closeAction = closeAction;

        // 열리는 연출이 남아 있으면 닫는 연출과 같은 값을 두고 다툰다
        _background.transform.DOKill();
        _bgCanvasGroup.DOKill();

        PlayAnimation(false);
        PlayDimFade(false);
    }

    /// <summary> GYH : 밖에서 이 팝업을 닫는다 </summary>
    public void RequestClose()
    {
        Close();
    }

    /// <summary> Popup을 즉시 제거하고 닫기 완료 콜백을 실행한다. </summary>
    private void CloseImmediately()
    {
        Action closeAction = _closeAction;
        _closeAction = null;

        Managers.UI.ClosePopupUI(this);

        // DOTween이 예외를 경고로 낮춰서 직접 잡는다
        try
        {
            closeAction?.Invoke();
        }
        catch (Exception exception)
        {
            CPrint.Error($"[BasePopup] 닫기 콜백에서 예외가 났습니다. [{name}]\n{exception}");
        }
    }

    #region ===== 애니메이션 =====

    /// <summary> GYH : 딤을 서서히 켜거나 끈다 </summary>
    private void PlayDimFade(bool isOpen)
    {
        if (_dim == null)
        {
            return;
        }

        _dim.DOKill();

        if (isOpen)
        {
            _dim.DOFade(_dim.color.a, DimFadeTime).From(0f).SetUpdate(true);
        }
        else
        {
            _dim.DOFade(0f, DimFadeTime).SetUpdate(true);
        }
    }

    /// <summary> Popup 열기 또는 닫기 애니메이션을 재생한다. </summary>
    protected virtual void PlayAnimation(bool isOpen)
    {
        switch (_animationType)
        {
            case AnimationType.None:
                PlayDefaultAnimation(isOpen);
                break;

            case AnimationType.BgUp:
                PlayBgUpAnimation(isOpen);
                break;

            case AnimationType.BgDown:
                PlayBgDownAnimation(isOpen);
                break;
        }
    }

    /// <summary> 애니메이션이 없는 기본 Popup 열기 및 닫기 애니메이션을 재생한다. </summary>
    private void PlayDefaultAnimation(bool isOpen)
    {
        if (isOpen)
        {
            _background.transform.DOScale(1f, OpenTime).From(0f).SetUpdate(true).OnComplete(OnOpened);
        }
        else
        {
            _background.transform.DOScale(0f, CloseTime).SetUpdate(true).OnComplete(CloseImmediately);
        }
    }

    /// <summary> 배경이 아래에서 위로 이동하는 Popup 애니메이션을 재생한다. </summary>
    private void PlayBgUpAnimation(bool isOpen)
    {
        if (_background == null)
        {
            return;
        }

        if (isOpen)
        {
            PlayBgUpOpenAnimation();
            return;
        }

        PlayBgUpCloseAnimation();
    }

    /// <summary> 배경이 위로 이동하며 열리는 애니메이션을 재생한다. </summary>
    private void PlayBgUpOpenAnimation()
    {
        _background.transform.DOLocalMove(Vector3.up * _bgUpOffsetY, 0.2f).SetEase(Ease.Linear).SetUpdate(true)
            .SetRelative(true).From(_background.transform.localPosition + Vector3.down * _bgUpOffsetY)
            .OnStart(() => { _bgCanvasGroup.DOFade(0.98f, 0.13f).From(0f).SetUpdate(true); })
            .OnComplete(OnOpened);
    }

    /// <summary> 배경이 아래로 이동하며 닫히는 애니메이션을 재생한다. </summary>
    private void PlayBgUpCloseAnimation()
    {
        _background.transform.DOLocalMove(Vector3.down * _bgUpOffsetY, 0.15f).SetEase(Ease.Linear).SetUpdate(true)
            .SetRelative(true).OnStart(() =>
            {
                _bgCanvasGroup.DOFade(0f, 0.15f).SetEase(Ease.Linear).SetUpdate(true);
            }).OnComplete(CloseImmediately);
    }

    /// <summary> 배경이 위에서 아래로 이동하는 Popup 애니메이션을 재생한다. </summary>
    private void PlayBgDownAnimation(bool isOpen)
    {
        if (_background == null)
        {
            return;
        }

        if (isOpen)
        {
            PlayBgDownOpenAnimation();
            return;
        }

        PlayBgDownCloseAnimation();
    }

    /// <summary> BgDown 애니메이션에 사용할 이동 거리를 반환한다. </summary>
    private float GetBgDownDistance()
    {
        return Mathf.Approximately(_bgDownDistance, 0f) ? DefaultBgDownDistance : _bgDownDistance;
    }

    /// <summary> 배경이 위에서 내려오며 열리는 애니메이션을 재생한다. </summary>
    private void PlayBgDownOpenAnimation()
    {
        Vector3 targetPosition = _background.transform.localPosition;
        Vector3 startPosition = targetPosition + Vector3.up * GetBgDownDistance();

        _background.transform.DOLocalMove(targetPosition, 0.35f).SetEase(Ease.OutCubic).From(startPosition)
            .SetUpdate(true).OnStart(() => { _bgCanvasGroup.DOFade(0.98f, 0.2f).From(0f).SetUpdate(true); })
            .OnComplete(OnOpened);
    }

    /// <summary> 배경이 살짝 아래로 갔다가 목표 지점으로 간 후 닫히는 애니메이션을 재생한다. </summary>
    private void PlayBgDownCloseAnimation()
    {
        Vector3 endPosition = _background.transform.localPosition + Vector3.up * GetBgDownDistance();

        _background.transform.DOLocalMove(endPosition, 0.3f).SetEase(Ease.InBack).SetUpdate(true)
            .OnComplete(CloseImmediately);
    }

    #endregion ===== 애니메이션 =====
}