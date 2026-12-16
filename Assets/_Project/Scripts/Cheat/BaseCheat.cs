#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using UnityEngine;

/// <summary> GYH : 치트 창에 들어가는 치트 한 칸의 기본 클래스 </summary>
public abstract class BaseCheat
{
    private const float LabelWidth = 170f;
    private const float StepButtonWidth = 50f;

    // int 범위를 넘지 않는 자릿수
    private const int MaxInputLength = 9;

    private Action _pendingAction;

    protected CheatWindow Window { get; private set; }

    public abstract string Title { get; }

    /// <summary> GYH : 지금 씬에서 쓸 수 있는지. false면 창에 안 보인다 </summary>
    public virtual bool IsAvailable => true;

    /// <summary> GYH : 타이틀과 로딩이 아닌 씬인지 </summary>
    // BaseScene이 없는 테스트 씬도 포함
    protected static bool IsInGame => Managers.Scene.CurrentScene == null
        || (Managers.Scene.CurrentScene.Type != SceneType.TitleScene && Managers.Scene.CurrentScene.Type != SceneType.LoadingScene);

    public void Initialize(CheatWindow window)
    {
        Window = window;
    }

    /// <summary> GYH : 누른 버튼의 동작을 실행한다 </summary>
    // OnGUI 도중에 게임 상태가 바뀌지 않게 Update에서 호출
    public void RunPendingAction()
    {
        Action action = _pendingAction;
        _pendingAction = null;

        action?.Invoke();
    }

    /// <summary> GYH : 씬에서 치트 대상을 찾는다. 창을 열거나 씬이 바뀌면 부른다 </summary>
    public virtual void Refresh()
    {
    }

    public virtual void OnUpdate()
    {
    }

    public abstract void Draw();

    #region ===== 그리기 =====

    protected void DrawLabel(string text, params GUILayoutOption[] options)
    {
        GUILayout.Label(text, Window.LabelStyle, options);
    }

    protected void DrawButton(string text, Action action, bool isEnabled = true, params GUILayoutOption[] options)
    {
        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && isEnabled;

        if (GUILayout.Button(text, Window.ButtonStyle, options))
        {
            _pendingAction = action;
        }

        GUI.enabled = wasEnabled;
    }

    /// <summary> GYH : 이름, - 버튼, 숫자 입력칸, + 버튼을 한 줄에 그린다 </summary>
    protected void DrawAmountRow(string label, ref string input, Action<int> decrease, Action<int> increase, bool isEnabled = true)
    {
        int amount = ParseAmount(input);
        bool canPress = isEnabled && amount > 0;

        GUILayout.BeginHorizontal();
        DrawLabel(label, GUILayout.Width(LabelWidth));
        DrawButton("-", () => decrease(amount), canPress, GUILayout.Width(StepButtonWidth));
        input = KeepDigits(GUILayout.TextField(input, MaxInputLength, Window.InputStyle));
        DrawButton("+", () => increase(amount), canPress, GUILayout.Width(StepButtonWidth));
        GUILayout.EndHorizontal();
    }

    /// <summary> GYH : 이름과 하나씩 바꾸는 -, + 버튼을 한 줄에 그린다 </summary>
    protected void DrawStepRow(string label, Action decrease, Action increase, bool canDecrease, bool canIncrease)
    {
        GUILayout.BeginHorizontal();
        DrawLabel(label);
        DrawButton("-", decrease, canDecrease, GUILayout.Width(StepButtonWidth));
        DrawButton("+", increase, canIncrease, GUILayout.Width(StepButtonWidth));
        GUILayout.EndHorizontal();
    }

    #endregion ===== 그리기 =====

    private static int ParseAmount(string input)
    {
        return int.TryParse(input, out int amount) ? amount : 0;
    }

    private static string KeepDigits(string input)
    {
        return new string(input.Where(letter => letter >= '0' && letter <= '9').ToArray());
    }
}
#endif
