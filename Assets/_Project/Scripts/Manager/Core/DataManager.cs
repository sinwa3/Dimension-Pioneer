using System;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary> 게임의 로컬 세이브 데이터를 저장하고 관리한다. </summary>
public class DataManager
{
    public const string SaveFileName = "SaveData.json";

    /// <summary> GYH : 자동 저장 간격(초) </summary>
    public const float AutoSaveInterval = 30f;

    private readonly string _customPath;

    private float _autoSaveTimer;
    private bool _isLoaded;
    private bool _isSaving;

    /// <summary> GYH : 지금 저장 데이터 </summary>
    // 불러오거나 저장을 지우면 새 객체로 바뀌니 필드에 담아 두지 않는다
    public SaveData Current { get; private set; } = new();

    /// <summary> GYH : 마지막 불러오기 결과 </summary>
    public SaveReadResult LoadResult { get; private set; }

    /// <summary> GYH : 불러온 저장이 마지막으로 저장된 뒤 지난 시간(초). 새 게임은 0 </summary>
    public long OfflineSeconds { get; private set; }

    /// <summary> GYH : 저장 파일 경로 </summary>
    public string SavePath => _customPath ?? Path.Combine(Application.persistentDataPath, SaveFileName);

    /// <summary> GYH : 저장 파일이 있는지 </summary>
    public bool HasSave => SaveFile.Exists(SavePath);

    #region ===== 이벤트 =====

    /// <summary> GYH : 저장 직전에 부른다 </summary>
    // 이 안에서 Save를 부르지 않는다
    public event Action OnBeforeSave;

    /// <summary> GYH : 불러오거나 저장을 지워 Current가 새로 바뀐 직후에 부른다 </summary>
    public event Action OnLoaded;

    #endregion ===== 이벤트 =====

    public DataManager()
    {
    }

    /// <summary> GYH : 저장 파일 경로를 따로 정한다. 테스트용 </summary>
    public DataManager(string savePath)
    {
        _customPath = savePath;
    }

    /// <summary> 현재 게임 데이터를 로컬 파일에 저장한다. </summary>
    // 자동 저장이 있으니 구역 개방 같은 큰 순간에만 직접 부른다
    public bool Save()
    {
        // 불러오기 전에 저장하면 있던 저장을 빈 데이터로 덮는다
        if (!_isLoaded)
        {
            CPrint.Error("[DataManager] 저장을 불러오지 못한 상태라 저장하지 않습니다.");
            return false;
        }

        if (_isSaving)
        {
            CPrint.Error("[DataManager] OnBeforeSave 안에서는 Save를 부르지 않습니다.");
            return false;
        }

        _autoSaveTimer = 0f;
        _isSaving = true;

        try
        {
            return Write();
        }
        finally
        {
            _isSaving = false;
        }
    }

    /// <summary> 로컬 파일에서 게임 데이터를 불러오거나 새로 만든다. </summary>
    // 시작할 때와 타이틀에서 다시 읽을 때 부른다. 플레이 중에 부르면 저장 안 한 진행을 잃는다
    public void Load()
    {
        _isLoaded = false;
        LoadResult = SaveFile.Read(SavePath, ParseSave, out SaveData saveData);

        CPrint.Log($"[DataManager] 불러오기 {LoadResult}: {SavePath}");

        if (LoadResult == SaveReadResult.Failed)
        {
            CPrint.Error($"[DataManager] 저장 파일을 읽지 못해 새 데이터로 시작합니다. Path: {SavePath}");
        }

        saveData ??= new SaveData();

        if (saveData.Version != SaveData.CurrentVersion)
        {
            CPrint.Warning($"[DataManager] 저장 파일 버전이 다릅니다. 파일: {saveData.Version}, 지금: {SaveData.CurrentVersion}");
        }

        // 더 새로운 버전의 저장은 모르는 칸이 지워지니 쓰지 않는다
        bool isReadable = LoadResult != SaveReadResult.Unavailable && saveData.Version <= SaveData.CurrentVersion;

        if (isReadable && SetCurrent(saveData))
        {
            _isLoaded = true;
            return;
        }

        // 있던 저장을 덮지 않게 저장을 막고, 빈 데이터로 플레이만 되게 한다
        LoadResult = SaveReadResult.Unavailable;
        CPrint.Error($"[DataManager] 저장을 불러오지 못해 저장을 막습니다. Path: {SavePath}");
        SetCurrent(new SaveData());
    }

    /// <summary> GYH : 저장 글자를 데이터로 바꾼다. 저장이 아니면 null </summary>
    private static SaveData ParseSave(string json)
    {
        // JsonUtility는 다른 내용의 JSON도 빈 데이터로 읽어 준다. 저장할 때 꼭 적는 시각으로 가린다
        SaveData saveData = JsonUtility.FromJson<SaveData>(json);

        return saveData?.LastSaveUnixSeconds > 0 ? saveData : null;
    }

    /// <summary> 세이브 데이터를 삭제한다. </summary>
    // 지운 뒤 바로 씬을 다시 불러야 옛 상태가 다시 저장되지 않는다
    public bool DeleteSave()
    {
        // 못 읽은 파일에는 진행이 남아 있을 수 있어 지우지 않고 옮겨 둔다
        bool isCleared = LoadResult == SaveReadResult.Unavailable
            ? SaveFile.MoveAside(SavePath)
            : SaveFile.Delete(SavePath);

        if (!isCleared)
        {
            return false;
        }

        SyncToBrowser();

        LoadResult = SaveReadResult.NoFile;
        SetCurrent(new SaveData());
        _isLoaded = true;

        return true;
    }

    /// <summary> GYH : 자동 저장 시간을 센다. Managers가 프레임마다 부른다 </summary>
    public void OnUpdate(float deltaTime)
    {
        if (!_isLoaded)
        {
            return;
        }

        _autoSaveTimer += deltaTime;

        if (_autoSaveTimer >= AutoSaveInterval)
        {
            Save();
        }
    }

    private bool Write()
    {
        // 하나라도 못 모으면 앞뒤가 안 맞는 진행이 남으니 저장하지 않는다
        if (!TryRaise(OnBeforeSave, nameof(OnBeforeSave)))
        {
            return false;
        }

        long lastSaveUnixSeconds = Current.LastSaveUnixSeconds;

        Current.Version = SaveData.CurrentVersion;
        Current.LastSaveUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (TryToJson(out string json) && SaveFile.TryWrite(SavePath, json))
        {
            SyncToBrowser();
            return true;
        }

        // 못 썼으면 저장 시각을 되돌린다
        Current.LastSaveUnixSeconds = lastSaveUnixSeconds;
        return false;
    }

    /// <summary> GYH : 저장 데이터를 글자로 바꾼다. 다시 읽히지 않으면 false </summary>
    private bool TryToJson(out string json)
    {
        json = null;

        try
        {
            json = JsonUtility.ToJson(Current, true);

            if (JsonUtility.FromJson<SaveData>(json) != null)
            {
                return true;
            }

            CPrint.Error("[DataManager] 저장할 내용이 다시 읽히지 않아 저장하지 않습니다.");
        }
        catch (Exception exception)
        {
            CPrint.Error($"[DataManager] 저장할 내용이 다시 읽히지 않아 저장하지 않습니다.\n{exception}");
        }

        return false;
    }

    /// <summary> GYH : 데이터를 바꾸고 듣는 쪽에 알린다. 하나라도 적용하지 못하면 false </summary>
    private bool SetCurrent(SaveData saveData)
    {
        saveData.FillMissing();

        Current = saveData;
        OfflineSeconds = GetOfflineSeconds(saveData.LastSaveUnixSeconds);
        _autoSaveTimer = 0f;

        return TryRaise(OnLoaded, nameof(OnLoaded));
    }

    private static long GetOfflineSeconds(long lastSaveUnixSeconds)
    {
        // 저장한 적이 없으면 0, 시계를 뒤로 돌려 음수가 나와도 0
        if (lastSaveUnixSeconds <= 0)
        {
            return 0;
        }

        return Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - lastSaveUnixSeconds);
    }

    /// <summary> GYH : 듣는 쪽을 하나씩 부른다. 하나라도 예외를 내면 false </summary>
    private static bool TryRaise(Action handlers, string eventName)
    {
        if (handlers == null)
        {
            return true;
        }

        bool isSuccess = true;

        // 하나가 예외를 내도 나머지는 부른다
        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action)handler).Invoke();
            }
            catch (Exception exception)
            {
                CPrint.Error($"[DataManager] {eventName}를 듣는 쪽에서 예외가 났습니다.\n{exception}");
                isSuccess = false;
            }
        }

        return isSuccess;
    }

    #region ===== WebGL =====

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void JS_FileSystem_Sync();
#endif

    /// <summary> GYH : 저장 파일을 브라우저 저장소로 넘긴다 </summary>
    // WebGL은 넘겨야 다음에 켤 때 남는다
    private static void SyncToBrowser()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            JS_FileSystem_Sync();
        }
        catch (Exception exception)
        {
            CPrint.Error($"[DataManager] 브라우저 저장소로 넘기지 못했습니다.\n{exception}");
        }
#endif
    }

    #endregion ===== WebGL =====
}
