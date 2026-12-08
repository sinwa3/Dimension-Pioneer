using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary> persistentDataPath에 저장된 세이브 파일을 삭제한다. </summary>
public static class DeleteSaveFile
{
    private const string MenuPath = "Tools/Misc/Delete Save File";

    [MenuItem(MenuPath, priority = 1)]
    private static void Delete()
    {
        string filePath = Path.Combine(Application.persistentDataPath, DataManager.SaveFileName);

        if (!SaveFile.GetAllPaths(filePath).Any(File.Exists))
        {
            Debug.Log($"[DeleteSaveFile] 세이브 파일이 존재하지 않습니다: {filePath}");
            return;
        }

        bool isConfirmed = EditorUtility.DisplayDialog("Delete Save File",
            $"세이브 파일과 백업을 삭제할까요?\n\n{filePath}", "삭제", "취소");

        if (!isConfirmed)
        {
            return;
        }

        if (SaveFile.Delete(filePath))
        {
            Debug.Log($"[DeleteSaveFile] 세이브 파일 삭제 완료: {filePath}");
        }
    }

    // Play 중에 지우면 끌 때 저장되어 파일이 다시 생긴다
    [MenuItem(MenuPath, true)]
    private static bool CanDelete()
    {
        return !Application.isPlaying;
    }
}
