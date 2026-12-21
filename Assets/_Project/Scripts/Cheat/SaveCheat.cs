#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary> GYH : 저장하거나 초기화하고 타이틀로 나간다 </summary>
public class SaveCheat : BaseCheat
{
    private bool _isConfirming;
    private string _result = "";

    public override string Title => $"저장 {_result}";

    public override void Refresh()
    {
        _isConfirming = false;
        _result = "";
    }

    protected override void BuildRows()
    {
        Transform row = AddRow();
        AddButton(row, "지금 저장", Save);
        AddButton(row, "타이틀로", () => Managers.Scene.LoadScene(SceneType.TitleScene), () => IsInGame);
        AddButton(row, "저장 지우기", () => _isConfirming = true);
        ShowWhen(row, () => !_isConfirming);

        Transform confirmRow = AddRow();
        AddButton(confirmRow, "정말 지우기", DeleteSave);
        AddButton(confirmRow, "취소", () => _isConfirming = false);
        ShowWhen(confirmRow, () => _isConfirming);
    }

    private void Save()
    {
        _result = Managers.Data.Save() ? "(저장함)" : "(저장 실패)";
    }

    /// <summary> GYH : 저장을 지우고 씬을 다시 연다 </summary>
    private void DeleteSave()
    {
        _isConfirming = false;

        if (!Managers.Scene.DeleteSaveAndReload())
        {
            _result = "(지우지 못함)";
        }
    }
}
#endif
