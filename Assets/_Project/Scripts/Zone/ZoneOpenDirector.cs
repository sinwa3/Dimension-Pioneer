using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 구역 개방 연출(FX-01), 카메라 후퇴(FX-02), 개방 알림(UI-07)을 실행하는 디렉터 </summary>
[DisallowMultipleComponent]
public class ZoneOpenDirector : MonoBehaviour
{
    #region ===== 구역별 연출 데이터 구조체 =====
    [Serializable]
    public sealed class ZoneCutsceneEntry
    {
        [Tooltip("대상 구역 ID (Zone.csv 기준)")]
        public int ZoneId = 2;

        [Tooltip("구역 개방 직후 UI-07 알림에 표시할 해금 시설/자원 안내 문구")]
        public string UnlockSummaryText = "새로운 자원 노드 및 탐사 구역 해금!";

        [Tooltip("A -> B -> C 순서로 카메라가 이동하며 비출 컷신 샷 리스트")]
        public List<CameraCutsceneShot> CutsceneShots = new();
    }
    #endregion

    #region ===== 이벤트 =====
    /// <summary> KMJ: 구역 개방 연출 시퀀스 시작 시 발행 (zoneId) </summary>
    public event Action<int> OnOpenSequenceStarted;

    /// <summary> KMJ: 구역 개방 연출 시퀀스 종료 시 발행 (zoneId) </summary>
    public event Action<int> OnOpenSequenceCompleted;
    #endregion

    #region ===== 인스펙터 설정 =====
    [Header("구역별 컷신 매핑")]
    [SerializeField] private List<ZoneCutsceneEntry> _zoneEntries = new();

    [Header("카메라 연동")]
    [Tooltip("MainCamera에 붙은 ZoneCameraFocusAdapter (비워두면 씬에서 자동 탐색)")]
    [SerializeField] private ZoneCameraFocusAdapter _cameraAdapter;

    [Header("타이밍 설정")]
    [Tooltip("안개 제거 신호를 보낼 시점(초). 컷신 시작 후 언제 안개를 걷을지 조절")]
    [SerializeField] private float _fogClearTime = 1.0f;

    [Tooltip("컷신 종료 후 사령관에게 복귀하는 시간(초)")]
    [SerializeField] private float _cameraReturnDuration = 0.8f;

    [Header("단독 테스트 설정")]
    [Min(1)]
    [SerializeField] private int _testZoneId = 2;
    #endregion

    #region ===== 필드 =====
    private readonly Dictionary<int, ZoneCutsceneEntry> _entryMap = new();
    private Coroutine _sequenceCoroutine;
    private bool _isPlaying;
    private bool _isSubscribed;
    #endregion

    #region ===== 프로퍼티 =====
    /// <summary> KMJ: 현재 구역 개방 연출(FX-01) 시퀀스가 재생 중인지 여부 </summary>
    public bool IsPlaying => _isPlaying;
    #endregion

    #region ===== 유니티 생명주기 =====
    private void Awake()
    {
        BuildEntryMap();
        ResolveCameraAdapter();
    }

    private void Start()
    {
        SubscribeEvents();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        StopSequenceCoroutine();
    }
    #endregion

    #region ===== 이벤트 구독 및 해제 =====
    /// <summary> KMJ: ZoneManager의 구역 개방 신호(OnZoneOpened) 구독 </summary>
    private void SubscribeEvents()
    {
        if (_isSubscribed)
        {
            return;
        }

        if (Managers.Zone != null)
        {
            Managers.Zone.OnZoneOpened += HandleZoneOpened;
            _isSubscribed = true;
        }
    }

    /// <summary> KMJ: 종료 시 null 및 IsQuit 확인 후 이벤트 구독 해제 </summary>
    private void UnsubscribeEvents()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _isSubscribed = false;

        if (Managers.IsQuit)
        {
            return;
        }

        if (Managers.Zone != null)
        {
            Managers.Zone.OnZoneOpened -= HandleZoneOpened;
        }
    }

    private void HandleZoneOpened(int zoneId)
    {
        PlayOpenSequence(zoneId);
    }
    #endregion

    #region ===== FX-01 구역 개방 연출 시퀀스 =====
    /// <summary> KMJ: E 파트(조명탑) 개방 신호를 받아 멀티 컷신 및 UI-07 알림 실행 </summary>
    public void PlayOpenSequence(int zoneId)
    {
        if (_isPlaying)
        {
            CPrint.Warning($"[ZoneOpenDirector] 이미 개방 연출이 재생 중이므로 {zoneId}구역 요청을 무시합니다.");
            return;
        }

        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.ZoneOpen);

        if (!_entryMap.TryGetValue(zoneId, out ZoneCutsceneEntry entry))
        {
            CPrint.Warning($"[ZoneOpenDirector] {zoneId}구역의 컷신 매핑 정보가 없습니다. UI-07 알림만 출력합니다.");
            ShowZoneOpenToast(zoneId, null);
            return;
        }

        StopSequenceCoroutine();
        _isPlaying = true;
        OnOpenSequenceStarted?.Invoke(zoneId);

        _sequenceCoroutine = StartCoroutine(CoPlayOpenSequence(zoneId, entry));
        CPrint.Log($"[ZoneOpenDirector] {zoneId}구역 멀티 컷신 연출(FX-01) 시작.");
    }

    private IEnumerator CoPlayOpenSequence(int zoneId, ZoneCutsceneEntry entry)
    {
        float cutsceneDuration = CalculateCutsceneDuration(entry.CutsceneShots);
        float returnStartTime = Mathf.Max(cutsceneDuration, _fogClearTime);
        float totalDuration = returnStartTime + _cameraReturnDuration;

        // 1) A -> B -> C 멀티 컷신 시작 (FX-02 거리 확장 포함)
        if (_cameraAdapter != null && entry.CutsceneShots != null && entry.CutsceneShots.Count > 0)
        {
            _cameraAdapter.PlayCutsceneShots(entry.CutsceneShots);
        }

        bool hasTriggeredFogClear = false;
        bool hasTriggeredReturnAndToast = false;
        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;

            // 2) 지정 시점에 안개 제거 상태 동기화
            if (!hasTriggeredFogClear && elapsed >= _fogClearTime)
            {
                hasTriggeredFogClear = true;
                EnsureZoneFogCleared(zoneId);
            }

            // 3) 마지막 샷이 끝난 뒤 UI-07 알림 출력 및 사령관 위치로 복귀
            if (!hasTriggeredReturnAndToast && elapsed >= returnStartTime)
            {
                hasTriggeredReturnAndToast = true;
                ShowZoneOpenToast(zoneId, entry);

                if (_cameraAdapter != null)
                {
                    _cameraAdapter.ReturnToPlayer(_cameraReturnDuration);
                }
            }

            yield return null;
        }

        _isPlaying = false;
        _sequenceCoroutine = null;
        OnOpenSequenceCompleted?.Invoke(zoneId);
        CPrint.Log($"[ZoneOpenDirector] {zoneId}구역 멀티 컷신 연출(FX-01) 완료.");
    }
    #endregion

    #region ===== 내부 헬퍼 =====
    private float CalculateCutsceneDuration(List<CameraCutsceneShot> shots)
    {
        if (shots == null || shots.Count == 0)
        {
            return 0f;
        }

        float total = 0f;
        for (int i = 0; i < shots.Count; i++)
        {
            CameraCutsceneShot shot = shots[i];
            if (shot != null && shot.TargetPoint != null)
            {
                total += Mathf.Max(0.05f, shot.MoveDuration) + Mathf.Max(0f, shot.HoldDuration);
            }
        }

        return total;
    }

    private void EnsureZoneFogCleared(int zoneId)
    {
        if (Managers.Exploration != null && Managers.Exploration.GetFogState(zoneId) != FogState.Cleared)
        {
            Managers.Exploration.SetZoneOpened(zoneId);
        }
    }

    private void ShowZoneOpenToast(int zoneId, ZoneCutsceneEntry entry)
    {
        string zoneName = GetZoneDisplayName(zoneId);
        string summary = entry != null && !string.IsNullOrWhiteSpace(entry.UnlockSummaryText)
            ? entry.UnlockSummaryText
            : "새로운 구역과 자원이 개방되었습니다!";

        string toastMessage = $"[{zoneName}] 구역 개방! {summary}";

        if (Managers.UI != null)
        {
            Managers.UI.OpenToastMessage(toastMessage, allowDuplicate: true);
        }

        CPrint.Log($"[ZoneOpenDirector] UI-07 알림 출력: {toastMessage}");
    }

    private string GetZoneDisplayName(int zoneId)
    {
        if (Managers.Table != null && Managers.Table.Zone != null)
        {
            ZoneData zoneData = Managers.Table.Zone.Get(zoneId);
            if (zoneData != null && !string.IsNullOrWhiteSpace(zoneData.Name))
            {
                return zoneData.Name;
            }
        }

        if (Managers.Exploration != null)
        {
            ExplorationData expData = Managers.Exploration.GetExplorationData(zoneId);
            if (expData != null && !string.IsNullOrWhiteSpace(expData.ZoneName))
            {
                return expData.ZoneName;
            }
        }

        return $"{zoneId}구역";
    }

    private void BuildEntryMap()
    {
        _entryMap.Clear();
        for (int i = 0; i < _zoneEntries.Count; i++)
        {
            ZoneCutsceneEntry entry = _zoneEntries[i];
            if (entry == null)
            {
                continue;
            }

            if (_entryMap.ContainsKey(entry.ZoneId))
            {
                CPrint.Warning($"[ZoneOpenDirector] 중복된 ZoneId 매핑이 있습니다: {entry.ZoneId}");
                continue;
            }

            _entryMap.Add(entry.ZoneId, entry);
        }
    }

    private void ResolveCameraAdapter()
    {
        if (_cameraAdapter == null)
        {
            _cameraAdapter = FindFirstObjectByType<ZoneCameraFocusAdapter>();
        }
    }

    private void StopSequenceCoroutine()
    {
        if (_sequenceCoroutine != null)
        {
            StopCoroutine(_sequenceCoroutine);
            _sequenceCoroutine = null;
        }

        _isPlaying = false;
    }
    #endregion

    #region ===== 인스펙터 단독 테스트용 ContextMenu =====
    /// <summary> KMJ: 인스펙터 우클릭으로 지정한 _testZoneId 구역의 개방 연출 시퀀스를 단독 테스트 실행 </summary>
    [ContextMenu("Test: 지정 구역 개방 연출(FX-01) 강제 실행")]
    private void TestPlayOpenSequence()
    {
        if (!Application.isPlaying)
        {
            CPrint.Warning("[ZoneOpenDirector] Play 모드에서만 개방 연출 테스트를 실행할 수 있습니다.");
            return;
        }

        PlayOpenSequence(_testZoneId);
    }

    /// <summary> KMJ: 2구역 강제 개방 연출 테스트 </summary>
    [ContextMenu("Test: 2구역 개방 연출(FX-01) 강제 실행")]
    private void TestPlayZone2OpenSequence()
    {
        if (!Application.isPlaying)
        {
            CPrint.Warning("[ZoneOpenDirector] Play 모드에서만 개방 연출 테스트를 실행할 수 있습니다.");
            return;
        }

        PlayOpenSequence(2);
    }
    #endregion
}
