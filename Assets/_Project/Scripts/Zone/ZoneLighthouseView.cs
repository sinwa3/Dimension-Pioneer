using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary> YSW : 조명탑 위에 필요한 자원과 채운 양을 보여 주는 표지 (UI-06) </summary>
// 채집 노드, 판매대와 같은 모양이 되게 B의 WorldInteractionIndicator와 GroundIndicator를 쓴다
// 팝업은 월드 입력을 막아 사령관이 조명탑 위에서 움직일 수 없게 되므로 월드 표지로 만든다
[DisallowMultipleComponent]
public sealed class ZoneLighthouseView : MonoBehaviour
{
    /// <summary> YSW : 자원 종류별 아이콘 </summary>
    [Serializable]
    private struct CurrencyIcon
    {
        public CurrencyType Type;
        public Sprite Icon;
    }

    #region ===== 인스펙터 설정 =====

    [SerializeField, Tooltip("비우면 부모에서 찾는다")]
    private ZoneLighthouse _lighthouse;

    [SerializeField, Tooltip("자원 아이콘. 비어 있는 종류는 Resources의 같은 이름 아이템 아이콘을 쓴다 (예: Crystal)")]
    private CurrencyIcon[] _icons;

    [SerializeField, Tooltip("표지와 바닥 링 색")]
    private Color _accent = new(1f, 0.78f, 0.3f);

    [SerializeField, Min(0f), Tooltip("조명탑 바닥에서 표지까지의 높이")]
    private float _height = 3.2f;

    #endregion ===== 인스펙터 설정 =====

    #region ===== 필드 =====

    private ZoneManager _zone;
    private Transform _root;
    private GroundIndicator _ground;
    private WorldInteractionIndicator _badge;
    private CurrencyType _badgeType = CurrencyType.None;
    private ZoneLighthouse.LighthouseState? _shownState;
    private bool _shownDepositing;
    private List<CurrencyCost> _costs;
    private float _fill;
    private float _flash;
    private float _brightness;
    private readonly Dictionary<CurrencyType, Sprite> _iconCache = new();

    #endregion ===== 필드 =====

    #region ===== 유니티 생명주기 =====

    private void Awake()
    {
        if (_lighthouse == null)
        {
            _lighthouse = GetComponentInParent<ZoneLighthouse>();
        }

        if (_lighthouse == null)
        {
            CPrint.Error($"[ZoneLighthouseView] 조명탑을 찾지 못했습니다. [{name}]");
            enabled = false;
            return;
        }

        _root = new GameObject("LighthouseVisual").transform;
        _root.SetParent(transform, false);
        _root.position = _lighthouse.transform.position + Vector3.up * 0.025f;

        _ground = new GameObject("GroundRing").AddComponent<GroundIndicator>();
        _ground.transform.SetParent(_root, false);
        _ground.Initialize(_lighthouse.DepositRadius, _accent);

        _root.gameObject.SetActive(false);
    }

    private void Start()
    {
        _zone = Managers.Zone;
        if (_zone != null)
        {
            _zone.OnDeposited += HandleDeposited;
        }

        Refresh();
    }

    private void OnDestroy()
    {
        if (_zone != null && !Managers.IsQuit)
        {
            _zone.OnDeposited -= HandleDeposited;
        }

        _zone = null;
    }

    /// <summary> YSW : 조명탑 단계가 바뀌었으면 다시 그리고, 표지를 카메라 쪽으로 맞춘다 </summary>
    // 불러오기로 바뀐 단계는 조명탑이 알리지 않아서 여기서 단계를 비교한다
    private void LateUpdate()
    {
        if (_lighthouse.State != _shownState)
        {
            Refresh();
        }

        if (_badge == null || !_root.gameObject.activeSelf)
        {
            return;
        }

        if (_lighthouse.IsDepositing != _shownDepositing)
        {
            RefreshLabel();
        }

        Animate();
    }

    #endregion ===== 유니티 생명주기 =====

    #region ===== 내용 =====

    private void HandleDeposited(int zoneId, CurrencyType type, int total)
    {
        if (zoneId != _lighthouse.ZoneId || _shownState != ZoneLighthouse.LighthouseState.Ready)
        {
            return;
        }

        _flash = 1f;
        RefreshAmount();
    }

    private void Refresh()
    {
        _shownState = _lighthouse.State;
        bool isVisible = _shownState == ZoneLighthouse.LighthouseState.Ready;
        _root.gameObject.SetActive(isVisible);

        if (!isVisible)
        {
            return;
        }

        ZoneData data = Managers.Table?.Zone?.Get(_lighthouse.ZoneId);
        if (data == null)
        {
            CPrint.Error($"[ZoneLighthouseView] 구역 테이블에 {_lighthouse.ZoneId}구역이 없습니다.");
            _root.gameObject.SetActive(false);
            return;
        }

        _costs = data.GetCosts();
        RefreshAmount();
        _fill = GetCurrentRatio();
    }

    /// <summary> YSW : 아직 덜 찬 자원 하나를 골라 표지에 쓴다. 6구역은 광석을 다 채우면 공명석으로 넘어간다 </summary>
    private void RefreshAmount()
    {
        if (!TryGetCurrentCost(out CurrencyCost cost, out int deposited))
        {
            return;
        }

        EnsureBadge(cost.Type);
        _badge.SetQuantity($"{deposited:#,0} / {(int)cost.Amount:#,0}");
        RefreshLabel();
    }

    private void RefreshLabel()
    {
        if (_badge == null)
        {
            return;
        }

        _shownDepositing = _lighthouse.IsDepositing;
        string title = _shownDepositing ? "투입 중" : $"{GetDisplayName(_badgeType)} 투입";
        _badge.SetLabel(title, false, false);
    }

    private bool TryGetCurrentCost(out CurrencyCost current, out int deposited)
    {
        current = default;
        deposited = 0;
        if (_costs == null || _costs.Count == 0 || _zone == null)
        {
            return false;
        }

        foreach (CurrencyCost cost in _costs)
        {
            int amount = _zone.GetDeposited(_lighthouse.ZoneId, cost.Type);
            if (amount < cost.Amount)
            {
                current = cost;
                deposited = amount;
                return true;
            }
        }

        // 다 찼으면 곧 구역이 열려 표지가 꺼진다. 그때까지 마지막 자원을 꽉 찬 채로 보여 준다
        current = _costs[_costs.Count - 1];
        deposited = (int)current.Amount;
        return true;
    }

    private float GetCurrentRatio()
    {
        if (!TryGetCurrentCost(out CurrencyCost cost, out int deposited) || cost.Amount <= 0)
        {
            return 0f;
        }

        return Mathf.Clamp01(deposited / (float)cost.Amount);
    }

    /// <summary> YSW : 표지 아이콘은 만들 때만 정할 수 있어서, 보여 줄 자원이 바뀌면 표지를 새로 만든다 </summary>
    private void EnsureBadge(CurrencyType type)
    {
        if (_badge != null && _badgeType == type)
        {
            return;
        }

        if (_badge != null)
        {
            Destroy(_badge.gameObject);
        }

        _badgeType = type;
        _badge = new GameObject("Billboard", typeof(RectTransform)).AddComponent<WorldInteractionIndicator>();
        _badge.transform.SetParent(_root, false);
        _badge.Initialize(GetIcon(type), _accent);
        _badge.AddGauge();
        _fill = GetCurrentRatio();
    }

    #endregion ===== 내용 =====

    #region ===== 움직임 =====

    /// <summary> YSW : 노드 표지처럼 숨 쉬듯 떠 있고, 자원이 들어가면 숫자가 튄다 </summary>
    private void Animate()
    {
        Camera view = Camera.main;
        if (view == null)
        {
            return;
        }

        float blend = 1f - Mathf.Exp(-12f * Time.deltaTime);
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
        bool isDepositing = _lighthouse.IsDepositing;
        float pulse = isDepositing ? 0.5f + 0.5f * Mathf.Sin(Time.time * 7f) : wave * 0.25f;

        _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 4f);
        _fill = Mathf.Lerp(_fill, GetCurrentRatio(), blend);
        _brightness = Mathf.Lerp(_brightness, isDepositing ? 1f : 0f, blend);

        Vector3 basePosition = _lighthouse.transform.position;
        _ground.Show(basePosition + Vector3.up * 0.025f, _brightness, pulse, 0f, false);

        Vector3 anchor = basePosition + Vector3.up * (_height + wave * 0.16f);
        _badge.FaceCamera(view, anchor, 1f, 0f, pulse);
        _badge.SetGauge(_fill, _accent, _flash);
    }

    #endregion ===== 움직임 =====

    #region ===== 아이콘과 이름 =====

    private Sprite GetIcon(CurrencyType type)
    {
        if (_iconCache.TryGetValue(type, out Sprite cached))
        {
            return cached;
        }

        Sprite icon = null;
        if (_icons != null)
        {
            foreach (CurrencyIcon entry in _icons)
            {
                if (entry.Type == type && entry.Icon != null)
                {
                    icon = entry.Icon;
                    break;
                }
            }
        }

        // 없는 아이템이 많을 때라 오류 로그를 남기는 Managers.Resource 대신 바로 읽는다
        if (icon == null)
        {
            InventoryItem item = Resources.Load<InventoryItem>(type.ToString());
            icon = item != null ? item.Icon : null;
        }

        _iconCache[type] = icon;
        return icon;
    }

    /// <summary> YSW : 화면에 쓸 자원 이름 </summary>
    public static string GetDisplayName(CurrencyType type)
    {
        return type switch
        {
            CurrencyType.Credit => "크레딧",
            CurrencyType.Crystal => "수정",
            CurrencyType.Spore => "포자",
            CurrencyType.Ore => "광석",
            CurrencyType.Resonance => "공명석",
            _ => type.ToString(),
        };
    }

    #endregion ===== 아이콘과 이름 =====
}
