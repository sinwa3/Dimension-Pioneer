#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary> GYH : 개발 빌드에서만 생기는 치트 창. F8이나 화면 왼쪽 버튼으로 여닫는다 </summary>
// 열어도 게임은 멈추지 않음
public class CheatWindow : MonoBehaviour
{
    #region ===== 수치 =====

    private const KeyCode ToggleKey = KeyCode.F8;
    private const int WindowId = 8008;
    private const string WindowTitle = "치트 (F8)";

    private const float ReferenceHeight = 1080f;
    private const float WindowWidth = 440f;
    private const float WindowHeight = 820f;
    private const int FontSize = 18;
    private const float RowHeight = 32f;

    private static readonly Rect OpenButtonRect = new Rect(10f, 520f, 70f, 40f);

    #endregion ===== 수치 =====

    #region ===== 상태 =====

    private readonly List<BaseCheat> _cheats = new();

    private Rect _windowRect = new Rect(10f, 130f, WindowWidth, WindowHeight);
    private Vector2 _scrollPosition;
    private RectTransform _clickBlocker;
    private GUIStyle _windowStyle;
    private GUIStyle _titleStyle;

    public bool IsOpen { get; private set; }

    public GUIStyle ButtonStyle { get; private set; }
    public GUIStyle LabelStyle { get; private set; }
    public GUIStyle InputStyle { get; private set; }

    private static float Scale => Screen.height / ReferenceHeight;

    #endregion ===== 상태 =====

    /// <summary> GYH : 게임을 시작할 때 치트 창 오브젝트를 만든다 </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject cheatObject = new GameObject(nameof(CheatWindow));
        DontDestroyOnLoad(cheatObject);
        cheatObject.AddComponent<CheatWindow>();
    }

    private void Awake()
    {
        InitializeCheats();
        InitializeClickBlocker();
        SubscribeEvents();
    }

    private void Update()
    {
        UpdateCheats();
        UpdateClickBlocker();
    }

    private void OnGUI()
    {
        HandleToggleKey();
        InitializeStyles();

        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));

        if (IsOpen)
        {
            DrawWindow();
        }
        else
        {
            DrawOpenButton();
        }

        GUI.matrix = Matrix4x4.identity;
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    #region ===== 초기화 =====

    /// <summary> GYH : 창에 보일 순서대로 치트를 넣는다 </summary>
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
        cheat.Initialize(this);
        _cheats.Add(cheat);
    }

    /// <summary> GYH : 창 뒤의 게임 버튼과 땅이 눌리지 않게 막는 투명한 UI를 만든다 </summary>
    private void InitializeClickBlocker()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        gameObject.AddComponent<GraphicRaycaster>();

        GameObject blockerObject = new GameObject("ClickBlocker", typeof(Image));
        blockerObject.transform.SetParent(transform, false);
        blockerObject.GetComponent<Image>().color = Color.clear;

        _clickBlocker = blockerObject.GetComponent<RectTransform>();
        _clickBlocker.anchorMin = Vector2.up;
        _clickBlocker.anchorMax = Vector2.up;
        _clickBlocker.pivot = Vector2.up;
    }

    /// <summary> GYH : 창 글씨 크기를 정한다 </summary>
    // GUI.skin은 OnGUI 안에서만 읽힘
    private void InitializeStyles()
    {
        if (ButtonStyle != null)
        {
            return;
        }

        _windowStyle = new GUIStyle(GUI.skin.window) { fontSize = FontSize };
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = FontSize, fontStyle = FontStyle.Bold };
        ButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = FontSize, fixedHeight = RowHeight };
        LabelStyle = new GUIStyle(GUI.skin.label) { fontSize = FontSize - 2, fixedHeight = RowHeight, alignment = TextAnchor.MiddleLeft };
        InputStyle = new GUIStyle(GUI.skin.textField) { fontSize = FontSize, fixedHeight = RowHeight, alignment = TextAnchor.MiddleCenter };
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

    #endregion ===== 이벤트 =====

    #region ===== 열고 닫기 =====

    // 입력칸을 쓰는 동안 Input이 막혀 GUI 이벤트 사용 (KeyDown은 누르는 동안 반복)
    private void HandleToggleKey()
    {
        Event current = Event.current;

        if (current.type != EventType.KeyUp || current.keyCode != ToggleKey)
        {
            return;
        }

        current.Use();

        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    public void Open()
    {
        RefreshCheats();
        IsOpen = true;
    }

    public void Close()
    {
        ReleaseInputFocus();
        IsOpen = false;
    }

    /// <summary> GYH : 입력칸에서 커서를 뺀다 </summary>
    // 남겨 두면 게임이 키 입력을 못 받음
    private static void ReleaseInputFocus()
    {
        GUIUtility.keyboardControl = 0;
    }

    #endregion ===== 열고 닫기 =====

    #region ===== 갱신 =====

    /// <summary> GYH : 치트마다 지금 씬의 대상을 다시 찾게 한다 </summary>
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
            cheat.RunPendingAction();
            cheat.OnUpdate();
        }
    }

    /// <summary> GYH : 클릭을 막는 자리를 창이나 여는 버튼에 맞춘다 </summary>
    private void UpdateClickBlocker()
    {
        Rect rect = IsOpen ? _windowRect : OpenButtonRect;

        _clickBlocker.anchoredPosition = new Vector2(rect.x, -rect.y) * Scale;
        _clickBlocker.sizeDelta = rect.size * Scale;
    }

    #endregion ===== 갱신 =====

    #region ===== 그리기 =====

    private void DrawOpenButton()
    {
        if (GUI.Button(OpenButtonRect, "치트", ButtonStyle))
        {
            Open();
        }
    }

    private void DrawWindow()
    {
        if (Event.current.type == EventType.MouseDown && !_windowRect.Contains(Event.current.mousePosition))
        {
            ReleaseInputFocus();
        }

        _windowRect = GUI.Window(WindowId, _windowRect, DrawWindowContents, WindowTitle, _windowStyle);

        // 화면 밖으로 끌고 나가 못 닫는 것 방지
        _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width / Scale - WindowWidth));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, ReferenceHeight - WindowHeight);
    }

    /// <summary> GYH : 지금 씬에서 쓸 수 있는 치트만 칸을 나눠 그린다 </summary>
    private void DrawWindowContents(int windowId)
    {
        // 입력칸이 먼저 키를 가져가기 전에 확인
        HandleToggleKey();

        // 입력칸을 누른 것이면 그 칸이 커서를 다시 가져감
        if (Event.current.type == EventType.MouseDown)
        {
            ReleaseInputFocus();
        }

        _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);

        foreach (BaseCheat cheat in _cheats)
        {
            if (!cheat.IsAvailable)
            {
                continue;
            }

            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(cheat.Title, _titleStyle);
            cheat.Draw();
            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();

        if (GUILayout.Button("창 닫기", ButtonStyle))
        {
            Close();
        }

        GUI.DragWindow();
    }

    #endregion ===== 그리기 =====
}
#endif
