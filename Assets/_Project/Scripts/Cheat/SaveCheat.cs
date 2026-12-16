#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary> GYH : 바로 저장하고, 타이틀로 가고, 저장을 지운다 </summary>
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

    public override void Draw()
    {
        GUILayout.BeginHorizontal();

        if (_isConfirming)
        {
            DrawButton("정말 지우기", DeleteSave);
            DrawButton("취소", () => _isConfirming = false);
        }
        else
        {
            DrawButton("지금 저장", Save);
            DrawButton("타이틀로", () => Managers.Scene.LoadScene(SceneType.TitleScene), IsInGame);
            DrawButton("저장 지우기", () => _isConfirming = true);
        }

        GUILayout.EndHorizontal();
    }

    private void Save()
    {
        _result = Managers.Data.Save() ? "(저장함)" : "(저장 실패)";
    }

    /// <summary> GYH : 저장을 지우고 지금 씬을 처음부터 다시 연다 </summary>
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
