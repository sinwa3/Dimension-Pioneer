#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary> GYH : 치트 창에 들어가는 치트 한 칸의 기본 클래스 </summary>
public abstract class BaseCheat
{
    private const float LabelWidth = 170f;
    protected const float StepButtonWidth = 50f;

    // int 범위를 넘지 않는 자릿수
    private const int MaxInputLength = 9;

    private Transform _section;
    private TMP_Text _titleText;
    private bool _isBuilt;

    // 글자, 버튼 상태를 지금 값으로 바꾸는 동작 모음
    private Action _updateRows;

    public abstract string Title { get; }

    /// <summary> GYH : 지금 씬에서 쓸 수 있는지 </summary>
    public virtual bool IsAvailable => true;

    /// <summary> GYH : 게임 씬인지 (타이틀, 로딩 제외) </summary>
    // BaseScene이 없는 테스트 씬도 포함
    protected static bool IsInGame => Managers.Scene.CurrentScene == null
        || (Managers.Scene.CurrentScene.Type != SceneType.TitleScene && Managers.Scene.CurrentScene.Type != SceneType.LoadingScene);

    public void Initialize(Transform section)
    {
        _section = section;
        _titleText = CheatWindow.CreateText(section);
        _titleText.fontStyle = FontStyles.Bold;
    }

    /// <summary> GYH : 씬에서 치트 대상을 찾는다 </summary>
    // 창을 열거나 씬이 바뀔 때 호출
    public virtual void Refresh()
    {
    }

    public virtual void OnUpdate()
    {
    }

    /// <summary> GYH : 창에 보이는 내용을 갱신한다 </summary>
    public void UpdateView()
    {
        _section.gameObject.SetActive(IsAvailable);

        if (!IsAvailable)
        {
            return;
        }

        // 대상이 있어야 줄 수가 정해져 처음 보일 때 생성
        if (!_isBuilt)
        {
            _isBuilt = true;
            BuildRows();
        }

        _titleText.text = Title;
        _updateRows?.Invoke();
    }

    /// <summary> GYH : 치트 줄을 생성한다 </summary>
    protected abstract void BuildRows();

    #region ===== 줄 생성 =====

    protected Transform AddRow()
    {
        return CheatWindow.CreateRow(_section);
    }

    protected void AddLabel(Transform row, Func<string> getText, float width = 0f)
    {
        TMP_Text label = CheatWindow.CreateText(row, width);
        _updateRows += () => label.text = getText();
    }

    protected Button AddButton(Transform row, string label, UnityAction action, Func<bool> isEnabled = null, float width = 0f)
    {
        Button button = CheatWindow.CreateButton(row, label, action, width);

        if (isEnabled != null)
        {
            _updateRows += () => button.interactable = isEnabled();
        }

        return button;
    }

    /// <summary> GYH : 입력칸이 있는 -, + 버튼을 추가한다 </summary>
    protected void AddAmountRow(Func<string> getLabel, string amount, Action<int> decrease, Action<int> increase, Func<bool> isEnabled = null)
    {
        TMP_InputField input = null;
        bool CanPress() => ParseAmount(input.text) > 0 && (isEnabled == null || isEnabled());

        Transform row = AddRow();
        AddLabel(row, getLabel, LabelWidth);
        AddButton(row, "-", () => decrease(ParseAmount(input.text)), CanPress, StepButtonWidth);
        input = CheatWindow.CreateInput(row, amount, MaxInputLength);
        AddButton(row, "+", () => increase(ParseAmount(input.text)), CanPress, StepButtonWidth);
    }

    /// <summary> GYH : 한 단계씩 바꾸는 -, + 버튼을 추가한다 </summary>
    protected void AddStepRow(Func<string> getLabel, UnityAction decrease, UnityAction increase, Func<bool> canDecrease, Func<bool> canIncrease)
    {
        Transform row = AddRow();
        AddLabel(row, getLabel);
        AddButton(row, "-", decrease, canDecrease, StepButtonWidth);
        AddButton(row, "+", increase, canIncrease, StepButtonWidth);
    }

    /// <summary> GYH : 조건에 맞을 때만 보이게 한다 </summary>
    protected void ShowWhen(Component target, Func<bool> condition)
    {
        _updateRows += () => target.gameObject.SetActive(condition());
    }

    #endregion ===== 줄 생성 =====

    private static int ParseAmount(string input)
    {
        return int.TryParse(input, out int amount) ? amount : 0;
    }
}
#endif
