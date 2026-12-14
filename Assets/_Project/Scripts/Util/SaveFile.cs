using System;
using System.IO;
using System.Text;

/// <summary> GYH : 저장 파일을 읽은 결과 </summary>
public enum SaveReadResult
{
    /// <summary> GYH : 저장 파일 없음 </summary>
    NoFile,

    /// <summary> GYH : 본 파일을 읽음 </summary>
    Loaded,

    /// <summary> GYH : 본 파일을 못 읽어 임시 파일이나 백업에서 살림 </summary>
    Recovered,

    /// <summary> GYH : 파일은 있으나 읽을 수 있는 것이 없음 </summary>
    Failed,

    /// <summary> GYH : 파일에 접근하지 못했거나 내용을 적용하지 못해 덮어쓰면 안 되는 상태 </summary>
    Unavailable,
}

/// <summary> GYH : 저장 파일을 깨지지 않게 쓰고 읽는다 </summary>
public static class SaveFile
{
    public const string TempSuffix = ".tmp";
    public const string BackupSuffix = ".bak";
    public const string BrokenSuffix = ".broken";

    /// <summary> GYH : 본 파일, 임시 파일, 백업 중 하나라도 있는지 </summary>
    public static bool Exists(string path)
    {
        return File.Exists(path) || File.Exists(path + TempSuffix) || File.Exists(path + BackupSuffix);
    }

    /// <summary> GYH : 이 저장이 만들 수 있는 파일 경로를 모두 반환한다 </summary>
    public static string[] GetAllPaths(string path)
    {
        return new[]
        {
            path, path + TempSuffix, path + BackupSuffix,
            path + BrokenSuffix, path + TempSuffix + BrokenSuffix, path + BackupSuffix + BrokenSuffix,
        };
    }

    /// <summary> GYH : 임시 파일에 다 쓴 뒤 본 파일과 바꾼다 </summary>
    // 이전 본 파일은 백업으로 남는다
    public static bool TryWrite(string path, string text)
    {
        string tempPath = path + TempSuffix;

        try
        {
            // 쓰다가 꺼져도 본 파일이 남게 임시 파일에 먼저 쓴다
            WriteToDisk(tempPath, text);
            MoveToBackup(path);

            // 여기서 꺼지면 임시 파일만 남고 Read가 그것을 읽는다
            File.Move(tempPath, path);
            return true;
        }
        catch (Exception exception)
        {
            CPrint.Error($"[SaveFile] 저장하지 못했습니다. Path: {path}\n{exception}");
            return false;
        }
    }

    /// <summary> GYH : 본 파일, 임시 파일, 백업 순서로 처음 읽히는 파일을 읽는다 </summary>
    public static SaveReadResult Read<T>(string path, Func<string, T> parse, out T data) where T : class
    {
        data = null;

        // 임시 파일만 있으면 바꾸는 도중 꺼진 것이라 백업보다 새것이다
        string[] candidates = { path, path + TempSuffix, path + BackupSuffix };
        bool hasFile = false;

        for (int i = 0; i < candidates.Length; i++)
        {
            string candidate = candidates[i];

            // File.Exists는 권한 오류도 false로 돌려준다. 파일이 없을 때만 다음 후보를 읽는다
            string text;

            try
            {
                text = File.ReadAllText(candidate);
            }
            catch (FileNotFoundException)
            {
                continue;
            }
            catch (DirectoryNotFoundException)
            {
                continue;
            }
            catch (Exception exception)
            {
                CPrint.Error($"[SaveFile] 저장 파일에 접근하지 못했습니다. Path: {candidate}\n{exception}");
                return SaveReadResult.Unavailable;
            }

            hasFile = true;

            if (!TryParse(candidate, text, parse, out data))
            {
                // 깨진 채로 두면 다음 저장이 백업으로 밀어 멀쩡한 백업이 사라진다
                if (!MoveToBroken(candidate))
                {
                    return SaveReadResult.Unavailable;
                }

                continue;
            }

            if (i == 0)
            {
                return SaveReadResult.Loaded;
            }

            CPrint.Error($"[SaveFile] 본 파일 대신 {Path.GetFileName(candidate)}에서 불러왔습니다.");

            if (i == 1 && !Promote(candidate, path))
            {
                data = null;
                return SaveReadResult.Unavailable;
            }

            return SaveReadResult.Recovered;
        }

        return hasFile ? SaveReadResult.Failed : SaveReadResult.NoFile;
    }

    /// <summary> GYH : 이 저장의 파일을 전부 지운다. 하나라도 못 지우면 멈추고 false </summary>
    // 본 파일을 마지막에 지워서 중간에 막혀도 최신 진행은 남는다
    public static bool Delete(string path)
    {
        string[] paths = GetAllPaths(path);

        try
        {
            for (int i = paths.Length - 1; i >= 0; i--)
            {
                File.Delete(paths[i]);
            }

            return true;
        }
        catch (Exception exception)
        {
            CPrint.Error($"[SaveFile] 지우지 못했습니다. Path: {path}\n{exception}");
            return false;
        }
    }

    /// <summary> GYH : 못 읽은 저장을 지우지 않고 옆으로 옮긴다. 하나라도 못 옮기면 멈추고 false </summary>
    // 지울 때처럼 본 파일을 마지막에 옮긴다
    public static bool MoveAside(string path)
    {
        string[] candidates = { path + BackupSuffix, path + TempSuffix, path };

        foreach (string candidate in candidates)
        {
            if (!MoveToBroken(candidate))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary> GYH : 덜 써진 파일이 남지 않게 디스크까지 내려 쓴다 </summary>
    private static void WriteToDisk(string filePath, string text)
    {
        byte[] bytes = new UTF8Encoding(false).GetBytes(text);

        using (FileStream stream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
    }

    /// <summary> GYH : 지금 본 파일을 백업으로 돌린다 </summary>
    // File.Replace는 WebGL에서 되는지 몰라 삭제와 이동으로 한다
    private static void MoveToBackup(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        string backupPath = path + BackupSuffix;

        try
        {
            File.Delete(backupPath);
            File.Move(path, backupPath);
        }
        catch (Exception exception)
        {
            // 백업이 잠겨 있어도 본 저장은 계속한다. 새 진행은 임시 파일에 이미 다 썼다
            CPrint.Error($"[SaveFile] 백업을 남기지 못했습니다. Path: {backupPath}\n{exception}");
            File.Delete(path);
        }
    }

    /// <summary> GYH : 임시 파일에서 살렸으면 본 파일로 올린다 </summary>
    private static bool Promote(string tempPath, string path)
    {
        try
        {
            File.Move(tempPath, path);
            return true;
        }
        catch (Exception exception)
        {
            CPrint.Error($"[SaveFile] 임시 파일을 본 파일로 올리지 못했습니다. Path: {path}\n{exception}");
            return false;
        }
    }

    private static bool TryParse<T>(string filePath, string text, Func<string, T> parse, out T data) where T : class
    {
        data = null;

        try
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                CPrint.Error($"[SaveFile] 파일이 비어 있습니다. Path: {filePath}");
                return false;
            }

            data = parse(text);
        }
        catch (Exception exception)
        {
            CPrint.Error($"[SaveFile] 파일을 읽지 못했습니다. Path: {filePath}\n{exception}");
            data = null;
            return false;
        }

        if (data == null)
        {
            CPrint.Error($"[SaveFile] 파일 내용을 읽지 못했습니다. Path: {filePath}");
            return false;
        }

        return true;
    }

    /// <summary> GYH : 못 읽은 파일을 옆으로 옮긴다. 옮길 파일이 없어도 true </summary>
    private static bool MoveToBroken(string filePath)
    {
        string brokenPath = filePath + BrokenSuffix;

        try
        {
            // 파일이 없으면 앞서 옮겨 둔 파일을 지우기 전에 여기서 예외가 난다
            File.GetAttributes(filePath);
            File.Delete(brokenPath);
            File.Move(filePath, brokenPath);
            CPrint.Error($"[SaveFile] 못 읽은 파일을 {Path.GetFileName(brokenPath)}로 옮겼습니다.");
            return true;
        }
        catch (FileNotFoundException)
        {
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }
        catch (Exception exception)
        {
            CPrint.Error($"[SaveFile] 못 읽은 파일을 옮기지 못했습니다. Path: {filePath}\n{exception}");
            return false;
        }
    }
}
