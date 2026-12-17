#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary> GYH : 개발 빌드용 치트 창 (F8) </summary>
// 열어도 게임은 멈추지 않음
// 입력칸에서 누른 Esc를 게임보다 먼저 쓰기 위한 순서
[DefaultExecutionOrder(-200)]
public class CheatWindow : MonoBehaviour, IDragHandler
{
    #region ===== 수치 =====

    private const KeyCode ToggleKey = KeyCode.F8;
    private const string WindowTitle = "치트 (F8)";

    private const float FontSize = 18f;
    private const float RowHeight = 32f;
    private const float Spacing = 4f;
    private const int Padding = 8;
    private const float ScrollSpeed = 60f;
    private const float ScrollbarWidth = 12f;

    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
    private static readonly Rect OpenButtonRect = new Rect(10f, 520f, 70f, 40f);
    private static readonly Rect WindowRect = new Rect(10f, 130f, 440f, 820f);

    private static readonly Color PanelColor = new Color32(35, 40, 48, 255);
    private static readonly Color SectionColor = new Color32(58, 67, 80, 255);
    private static readonly Color InputColor = new Color32(22, 26, 32, 255);

    private static readonly ColorBlock ButtonColors = new ColorBlock
    {
        normalColor = new Color32(95, 109, 131, 255),
        highlightedColor = new Color32(115, 131, 156, 255),
        pressedColor = new Color32(69, 80, 97, 255),
        selectedColor = new Color32(95, 109, 131, 255),
        disabledColor = new Color32(48, 55, 66, 255),
        colorMultiplier = 1f
    };

    #endregion ===== 수치 =====

    #region ===== 상태 =====

    private readonly List<BaseCheat> _cheats = new();

    private Canvas _canvas;
    private Button _openButton;
    private RectTransform _window;
    private ScrollRect _scroll;

    public bool IsOpen => _window.gameObject.activeSelf;

    #endregion ===== 상태 =====

    /// <summary> GYH : 치트 창을 생성한다 </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject cheatObject = new GameObject(nameof(CheatWindow));
        DontDestroyOnLoad(cheatObject);
        cheatObject.AddComponent<CheatWindow>();
    }

    private void Awake()
    {
        InitializeCanvas();
        InitializeOpenButton();
        InitializeWindow();
        InitializeCheats();
        SubscribeEvents();
    }

    private void Update()
    {
        HandleToggleKey();
        HandleTypingEsc();
        UpdateCheats();
        UpdateWindow();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    #region ===== 초기화 =====

    private void InitializeCanvas()
    {
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = short.MaxValue;
        gameObject.AddComponent<GraphicRaycaster>();

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 1f;
    }

    private void InitializeOpenButton()
    {
        _openButton = CreateButton(transform, "치트", Open);
        SetRect((RectTransform)_openButton.transform, OpenButtonRect);
    }

    private void InitializeWindow()
    {
        _window = CreatePanel(transform, "Window", PanelColor);
        SetRect(_window, WindowRect);
        AddLayout<VerticalLayoutGroup>(_window, Padding);

        CreateText(_window).text = WindowTitle;
        InitializeScroll();
        CreateButton(_window, "창 닫기", Close);

        _window.gameObject.SetActive(false);
    }

    private void InitializeScroll()
    {
        GameObject scrollObject = DefaultControls.CreateScrollView(new DefaultControls.Resources());
        scrollObject.transform.SetParent(_window, false);
        scrollObject.GetComponent<Image>().color = Color.clear;

        LayoutElement element = scrollObject.AddComponent<LayoutElement>();
        element.flexibleWidth = 1f;
        element.flexibleHeight = 1f;

        _scroll = scrollObject.GetComponent<ScrollRect>();
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = ScrollSpeed;
        Destroy(_scroll.horizontalScrollbar.gameObject);
        _scroll.horizontalScrollbar = null;

        Scrollbar scrollbar = _scroll.verticalScrollbar;
        scrollbar.colors = ButtonColors;
        scrollbar.GetComponent<Image>().color = InputColor;
        ((RectTransform)scrollbar.transform).sizeDelta = new Vector2(ScrollbarWidth, 0f);
        _scroll.verticalScrollbarSpacing = Spacing;

        AddLayout<VerticalLayoutGroup>(_scroll.content, 0);
        _scroll.content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    /// <summary> GYH : 창에 보일 치트를 순서대로 등록한다 </summary>
    private void InitializeCheats()
    {
        AddCheat(new CurrencyCheat());
        AddCheat(new BagCheat());
        AddCheat(new SpeedCheat());
        AddCheat(new ZoneCheat());
        AddCheat(new CrewCheat());
        AddCheat(new CommanderCheat());
        AddCheat(new SaveCheat());
    }

    private void AddCheat(BaseCheat cheat)
    {
        RectTransform section = CreatePanel(_scroll.content, cheat.GetType().Name, SectionColor);
        AddLayout<VerticalLayoutGroup>(section, Padding);

        cheat.Initialize(section);
        _cheats.Add(cheat);
    }

    #endregion ===== 초기화 =====

    #region ===== 이벤트 =====

    private void SubscribeEvents()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void UnsubscribeEvents()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsOpen)
        {
            RefreshCheats();
        }
    }

    /// <summary> GYH : 창을 끌어서 옮긴다 </summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (IsOpen)
        {
            _window.anchoredPosition += eventData.delta / _canvas.scaleFactor;
        }
    }

    #endregion ===== 이벤트 =====

    #region ===== 열고 닫기 =====

    private void HandleToggleKey()
    {
        if (!Input.GetKeyDown(ToggleKey))
        {
            return;
        }

        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary> GYH : 입력칸에서 누른 Esc로 게임 메뉴가 열리지 않게 한다 </summary>
    private void HandleTypingEsc()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        if (selected == null || !selected.transform.IsChildOf(transform) || !selected.TryGetComponent(out TMP_InputField _))
        {
            return;
        }

        if (Managers.Input.TryUseEsc())
        {
            // 남겨 두면 다음 Esc도 막힘
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void Open()
    {
        // BaseScene이 없는 테스트 씬에서도 눌리게 생성
        if (EventSystem.current == null)
        {
            new GameObject(nameof(EventSystem), typeof(EventSystem), typeof(StandaloneInputModule));
        }

        RefreshCheats();
        _window.gameObject.SetActive(true);
        _openButton.gameObject.SetActive(false);
    }

    public void Close()
    {
        _window.gameObject.SetActive(false);
        _openButton.gameObject.SetActive(true);
    }

    #endregion ===== 열고 닫기 =====

    #region ===== 갱신 =====

    /// <summary> GYH : 치트 대상을 다시 찾는다 </summary>
    private void RefreshCheats()
    {
        foreach (BaseCheat cheat in _cheats)
        {
            cheat.Refresh();
        }
    }

    private void UpdateCheats()
    {
        foreach (BaseCheat cheat in _cheats)
        {
            cheat.OnUpdate();
        }
    }

    private void UpdateWindow()
    {
        if (!IsOpen)
        {
            return;
        }

        foreach (BaseCheat cheat in _cheats)
        {
            cheat.UpdateView();
        }

        // 화면 밖으로 끌고 나가 못 닫는 것 방지
        Vector2 limit = ((RectTransform)transform).rect.size - _window.rect.size;
        Vector2 position = _window.anchoredPosition;
        position.x = Mathf.Clamp(position.x, 0f, Mathf.Max(0f, limit.x));
        position.y = Mathf.Clamp(position.y, -Mathf.Max(0f, limit.y), 0f);
        _window.anchoredPosition = position;
    }

    #endregion ===== 갱신 =====

    #region ===== UI 생성 =====

    /// <summary> GYH : 버튼과 글자가 들어갈 줄을 생성한다 </summary>
    public static RectTransform CreateRow(Transform parent)
    {
        RectTransform row = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(parent, false);
        AddLayout<HorizontalLayoutGroup>(row, 0);

        return row;
    }

    // width가 0이면 남는 너비를 나눠 가짐
    public static TMP_Text CreateText(Transform parent, float width = 0f)
    {
        TMP_Text text = new GameObject("Text", typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        text.transform.SetParent(parent, false);
        SetTextStyle(text, TextAlignmentOptions.MidlineLeft);
        text.raycastTarget = false;
        SetSize(text, width);

        return text;
    }

    public static Button CreateButton(Transform parent, string label, UnityAction action, float width = 0f)
    {
        Button button = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources()).GetComponent<Button>();
        button.transform.SetParent(parent, false);
        button.colors = ButtonColors;
        // Enter, 스페이스로 마지막 버튼이 또 눌리는 것 방지
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        SetSize(button, width);

        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        SetTextStyle(text, TextAlignmentOptions.Center);
        text.text = label;

        return button;
    }

    /// <summary> GYH : 숫자만 들어가는 입력칸을 생성한다 </summary>
    public static TMP_InputField CreateInput(Transform parent, string value, int maxLength)
    {
        TMP_InputField input = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources()).GetComponent<TMP_InputField>();
        input.transform.SetParent(parent, false);
        input.image.color = InputColor;
        input.characterValidation = TMP_InputField.CharacterValidation.Digit;
        input.characterLimit = maxLength;
        ((TMP_Text)input.placeholder).text = "";
        input.pointSize = FontSize;
        SetTextStyle(input.textComponent, TextAlignmentOptions.Center);
        input.text = value;
        SetSize(input, 0f);

        // 다시 켜야 커서가 생기고 휠이 목록에 전달됨
        input.gameObject.SetActive(false);
        input.gameObject.SetActive(true);

        return input;
    }

    private static RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        Image panel = new GameObject(name, typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(parent, false);
        panel.color = color;

        return panel.rectTransform;
    }

    private static void SetTextStyle(TMP_Text text, TextAlignmentOptions alignment)
    {
        text.fontSize = FontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.enableWordWrapping = false;
    }

    private static void SetSize(Component target, float width)
    {
        LayoutElement element = target.gameObject.AddComponent<LayoutElement>();
        element.minHeight = RowHeight;
        element.preferredHeight = RowHeight;
        element.minWidth = width;
        element.preferredWidth = width;
        element.flexibleWidth = width > 0f ? 0f : 1f;
    }

    private static void AddLayout<T>(Component target, int padding) where T : HorizontalOrVerticalLayoutGroup
    {
        T layout = target.gameObject.AddComponent<T>();
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = Spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }

    /// <summary> GYH : 왼쪽 위를 기준으로 위치와 크기를 설정한다 </summary>
    private static void SetRect(RectTransform target, Rect rect)
    {
        target.anchorMin = Vector2.up;
        target.anchorMax = Vector2.up;
        target.pivot = Vector2.up;
        target.anchoredPosition = new Vector2(rect.x, -rect.y);
        target.sizeDelta = rect.size;
    }

    #endregion ===== UI 생성 =====
}
#endif
