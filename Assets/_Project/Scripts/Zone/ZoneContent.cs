using System;
using UnityEngine;

/// <summary> YSW : 구역이 열리면 그 구역의 노드, 소품, 시설을 켜고 막아 둔 것을 끈다 (ZONE-04, ZONE-05) </summary>
// 이 컴포넌트가 붙은 오브젝트는 켜 둔다. 끄고 켜는 것은 아래 목록에 넣은 자식들이다
[DisallowMultipleComponent]
public sealed class ZoneContent : MonoBehaviour
{
    #region ===== 인스펙터 설정 =====

    [SerializeField, Min(1), Tooltip("이 내용이 속한 구역 ID (Zone.csv)")]
    private int _zoneId = 2;

    [SerializeField, Tooltip("구역이 열리면 켜는 것. 자원 노드, 소품, 시설(숙소 침대, 탐사 기지, 장비고 등)")]
    private GameObject[] _showWhenOpened;

    [SerializeField, Tooltip("구역이 열리면 끄는 것. 길을 막는 바위, 잠긴 표시 등")]
    private GameObject[] _hideWhenOpened;

    #endregion ===== 인스펙터 설정 =====

    #region ===== 필드 =====

    private bool _isSubscribed;
    private bool _hasSynced;

    #endregion ===== 필드 =====

    #region ===== 프로퍼티와 이벤트 =====

    public int ZoneId => _zoneId;

    /// <summary> YSW : 지금 열린 모습인지 </summary>
    public bool IsOpened { get; private set; }

    /// <summary> YSW : 플레이 중에 구역이 열려 내용이 켜진 직후에 알린다. 불러오기로 맞출 때는 오지 않는다 </summary>
    // 개방 연출(D)이 켜진 소품을 솟아오르게 할 때 쓴다
    public event Action<ZoneContent> OnOpened;

    #endregion ===== 프로퍼티와 이벤트 =====

    #region ===== 유니티 생명주기 =====

    private void Start()
    {
        Subscribe();
        Sync(isLoad: true);
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    #endregion ===== 유니티 생명주기 =====

    #region ===== 이벤트 =====

    private void Subscribe()
    {
        ZoneManager zone = Managers.Zone;
        if (zone == null)
        {
            CPrint.Error($"[ZoneContent] Managers.Zone이 없어 {_zoneId}구역 내용을 맞출 수 없습니다.");
            return;
        }

        zone.OnZoneOpened += HandleZoneOpened;
        zone.OnStateLoaded += HandleStateLoaded;
        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _isSubscribed = false;

        // 게임을 끌 때 Managers를 새로 만들지 않게 확인한다
        if (Managers.IsQuit)
        {
            return;
        }

        ZoneManager zone = Managers.Zone;
        if (zone != null)
        {
            zone.OnZoneOpened -= HandleZoneOpened;
            zone.OnStateLoaded -= HandleStateLoaded;
        }
    }

    private void HandleZoneOpened(int zoneId)
    {
        if (zoneId == _zoneId)
        {
            Sync(isLoad: false);
        }
    }

    /// <summary> YSW : 불러오기나 새 게임으로 구역 상태가 통째로 바뀌면 다시 맞춘다 </summary>
    private void HandleStateLoaded()
    {
        Sync(isLoad: true);
    }

    #endregion ===== 이벤트 =====

    #region ===== 상태 맞추기 =====

    private void Sync(bool isLoad)
    {
        bool isOpened = Managers.Zone != null && Managers.Zone.IsOpened(_zoneId);
        bool isNewlyOpened = _hasSynced && isOpened && !IsOpened;

        IsOpened = isOpened;
        _hasSynced = true;

        SetActiveAll(_showWhenOpened, isOpened);
        SetActiveAll(_hideWhenOpened, !isOpened);

        if (!isLoad && isNewlyOpened)
        {
            RaiseOpened();
        }
    }

    private void SetActiveAll(GameObject[] targets, bool isActive)
    {
        if (targets == null)
        {
            return;
        }

        foreach (GameObject target in targets)
        {
            if (target == null)
            {
                continue;
            }

            // 자기 자신을 끄면 다시 켤 수 없다
            if (target == gameObject)
            {
                CPrint.Error($"[ZoneContent] {_zoneId}구역 목록에 자기 자신이 들어 있어 건너뜁니다. [{name}]");
                continue;
            }

            if (target.activeSelf != isActive)
            {
                target.SetActive(isActive);
            }
        }
    }

    private void RaiseOpened()
    {
        try
        {
            OnOpened?.Invoke(this);
        }
        catch (Exception exception)
        {
            CPrint.Error($"[ZoneContent] OnOpened를 듣는 쪽에서 예외가 났습니다. 구역 {_zoneId}\n{exception}");
        }
    }

    #endregion ===== 상태 맞추기 =====

#if UNITY_EDITOR
    #region ===== 인스펙터 확인용 =====

    /// <summary> YSW : 목록에 이 컴포넌트의 부모를 넣으면 끌 때 이 컴포넌트도 꺼져 다시 켤 수 없다 </summary>
    private void OnValidate()
    {
        WarnIfInsideSelf(_showWhenOpened);
        WarnIfInsideSelf(_hideWhenOpened);
    }

    private void WarnIfInsideSelf(GameObject[] targets)
    {
        if (targets == null)
        {
            return;
        }

        foreach (GameObject target in targets)
        {
            if (target != null && target != gameObject && transform.IsChildOf(target.transform))
            {
                CPrint.Warning($"[ZoneContent] {target.name}은 이 컴포넌트의 부모라 끄면 이 컴포넌트도 꺼집니다. [{name}]");
            }
        }
    }

    #endregion ===== 인스펙터 확인용 =====
#endif
}
