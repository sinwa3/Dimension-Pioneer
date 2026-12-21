using System;
using System.Collections.Generic;

/// <summary> YSW : 구역의 개방 여부, 조명탑과 비콘 투입량을 관리하고, 구역이 열리거나 비콘이 켜지면 알린다 </summary>
// 탐사도는 탐사(D)가 가진다. 조명탑은 탐사도 100%일 때만 보이므로 여기서는 보지 않는다
public class ZoneManager
{
    private readonly ZoneTable _customTable;
    private readonly HashSet<int> _openedZoneIds = new();

    // 구역 ID -> 자원 종류 -> 넣은 양
    private readonly Dictionary<int, Dictionary<CurrencyType, int>> _depositMap = new();

    private int _beaconDeposited;

    #region ===== 이벤트 =====

    /// <summary> YSW : 구역이 열린 직후 그 구역 ID를 알린다. 개방 연출, 알림, 침대 상한이 듣는다 </summary>
    public event Action<int> OnZoneOpened;

    /// <summary> YSW : 조명탑에 자원이 들어가면 (구역, 자원 종류, 넣은 양 합계)를 알린다 </summary>
    public event Action<int, CurrencyType, int> OnDeposited;

    /// <summary> YSW : 저장을 불러와 구역 상태가 통째로 바뀐 직후에 알린다. 열린 구역마다 OnZoneOpened는 오지 않는다 </summary>
    public event Action OnStateLoaded;

    /// <summary> YSW : 비콘에 자원이 들어가면 (자원 종류, 넣은 양 합계)를 알린다 </summary>
    public event Action<CurrencyType, int> OnBeaconDeposited;

    /// <summary> YSW : 비콘이 가동되어 개척을 마친 직후에 알린다. 비콘 연출(FX-05)이 듣는다. 불러오기로는 오지 않는다 </summary>
    public event Action OnBeaconActivated;

    #endregion ===== 이벤트 =====

    public ZoneManager()
    {
    }

    /// <summary> YSW : 구역 테이블을 따로 넣는다. 테스트용 </summary>
    public ZoneManager(ZoneTable table)
    {
        _customTable = table;
    }

    #region ===== 상태 =====

    /// <summary> YSW : 열린 구역 ID 목록 </summary>
    public IReadOnlyCollection<int> OpenedZoneIds => _openedZoneIds;

    /// <summary> YSW : 열린 구역 수 </summary>
    public int OpenedCount => _openedZoneIds.Count;

    /// <summary> YSW : 전체 구역 수 </summary>
    public int TotalCount => ZoneTable?.Map.Count ?? 0;

    /// <summary> YSW : 개척률(열린 구역 수 / 전체 구역 수), 0~1 </summary>
    public float PioneerRate => TotalCount > 0 ? (float)OpenedCount / TotalCount : 0f;

    /// <summary> YSW : 구역이 열렸는지 돌려준다 </summary>
    public bool IsOpened(int zoneId)
    {
        return _openedZoneIds.Contains(zoneId);
    }

    /// <summary> YSW : 먼저 열어야 하는 구역이 다 열려서 탐사할 수 있는 구역인지 돌려준다 </summary>
    public bool CanExplore(int zoneId)
    {
        return ZoneTable != null && ZoneTable.CanExplore(zoneId, _openedZoneIds);
    }

    #endregion ===== 상태 =====

    #region ===== 조명탑 =====

    /// <summary> YSW : 조명탑에 넣은 해당 자원의 양 </summary>
    public int GetDeposited(int zoneId, CurrencyType type)
    {
        if (!_depositMap.TryGetValue(zoneId, out Dictionary<CurrencyType, int> deposits))
        {
            return 0;
        }

        return deposits.TryGetValue(type, out int amount) ? amount : 0;
    }

    /// <summary> YSW : 조명탑에 더 넣어야 하는 해당 자원의 양. 필요 없는 자원이거나 열린 구역이면 0 </summary>
    public int GetRemaining(int zoneId, CurrencyType type)
    {
        if (IsOpened(zoneId))
        {
            return 0;
        }

        ZoneData zone = GetZone(zoneId);

        if (zone == null)
        {
            return 0;
        }

        return Math.Max(0, zone.GetCost(type) - GetDeposited(zoneId, type));
    }

    /// <summary> YSW : 조명탑이 받는 자원인지 돌려준다. 필요 없는 자원은 등짐에 남긴다 </summary>
    public bool CanDeposit(int zoneId, CurrencyType type)
    {
        return CanExplore(zoneId) && GetRemaining(zoneId, type) > 0;
    }

    /// <summary> YSW : 조명탑에 자원을 넣고 성공 여부를 돌려준다. 다 채우면 구역을 연다 </summary>
    // 자원을 어디서 빼는지는 부르는 쪽이 정한다. true일 때만 빼야 자원이 사라지지 않는다
    public bool TryDeposit(int zoneId, CurrencyType type, int amount = 1)
    {
        if (amount <= 0)
        {
            CPrint.Error($"[ZoneManager] 조명탑에 넣는 양이 0 이하입니다. 구역 {zoneId}, {type}: {amount}");
            return false;
        }

        if (!CanDeposit(zoneId, type))
        {
            return false;
        }

        // 남은 양보다 많이 넣으면 넘친 만큼 자원이 사라지므로 막는다
        if (amount > GetRemaining(zoneId, type))
        {
            return false;
        }

        int deposited = AddDeposit(zoneId, type, amount);
        RaiseDeposited(zoneId, type, deposited);

        if (IsFilled(zoneId))
        {
            OpenZone(zoneId);
        }

        return true;
    }

    /// <summary> YSW : 조명탑에 필요한 자원을 다 채웠는지 돌려준다 </summary>
    public bool IsFilled(int zoneId)
    {
        ZoneData zone = GetZone(zoneId);

        if (zone == null)
        {
            return false;
        }

        foreach (CurrencyCost cost in zone.GetCosts())
        {
            if (GetDeposited(zoneId, cost.Type) < cost.Amount)
            {
                return false;
            }
        }

        return true;
    }

    #endregion ===== 조명탑 =====

    #region ===== 비콘 =====

    /// <summary> YSW : 비콘이 있는 구역 ID. 없으면 0 </summary>
    public int BeaconZoneId => ZoneTable?.BeaconZoneId ?? 0;

    /// <summary> YSW : 비콘이 가동되어 개척을 마쳤는지. 그 뒤에도 채집과 납품은 계속된다 </summary>
    public bool IsBeaconActivated { get; private set; }

    /// <summary> YSW : 비콘 가동 비용 목록. 비콘이 없으면 빈 목록 </summary>
    public List<CurrencyCost> GetBeaconCosts()
    {
        ZoneData zone = GetZone(BeaconZoneId);
        return zone != null ? zone.GetBeaconCosts() : new List<CurrencyCost>();
    }

    /// <summary> YSW : 비콘에 넣은 해당 자원의 양 </summary>
    public int GetBeaconDeposited(CurrencyType type)
    {
        ZoneData zone = GetZone(BeaconZoneId);

        if (zone == null || !zone.HasBeacon || zone.BeaconCostType != type)
        {
            return 0;
        }

        return _beaconDeposited;
    }

    /// <summary> YSW : 비콘에 더 넣어야 하는 해당 자원의 양. 필요 없는 자원이거나 이미 가동했으면 0 </summary>
    public int GetBeaconRemaining(CurrencyType type)
    {
        if (IsBeaconActivated)
        {
            return 0;
        }

        ZoneData zone = GetZone(BeaconZoneId);

        if (zone == null || !zone.HasBeacon || zone.BeaconCostType != type)
        {
            return 0;
        }

        return Math.Max(0, zone.BeaconCostAmount - _beaconDeposited);
    }

    /// <summary> YSW : 비콘이 받는 자원인지 돌려준다. 비콘이 있는 구역이 열려야 받는다 </summary>
    public bool CanDepositBeacon(CurrencyType type)
    {
        return IsOpened(BeaconZoneId) && GetBeaconRemaining(type) > 0;
    }

    /// <summary> YSW : 비콘에 자원을 넣고 성공 여부를 돌려준다. 다 채우면 비콘을 가동한다 </summary>
    // 자원을 어디서 빼는지는 부르는 쪽이 정한다. true일 때만 빼야 자원이 사라지지 않는다
    public bool TryDepositBeacon(CurrencyType type, int amount = 1)
    {
        if (amount <= 0)
        {
            CPrint.Error($"[ZoneManager] 비콘에 넣는 양이 0 이하입니다. {type}: {amount}");
            return false;
        }

        if (!CanDepositBeacon(type))
        {
            return false;
        }

        // 남은 양보다 많이 넣으면 넘친 만큼 자원이 사라지므로 막는다
        if (amount > GetBeaconRemaining(type))
        {
            return false;
        }

        _beaconDeposited += amount;
        RaiseBeaconDeposited(type, _beaconDeposited);

        if (IsBeaconFilled())
        {
            ActivateBeacon();
        }

        return true;
    }

    /// <summary> YSW : 비콘에 필요한 자원을 다 채웠는지 돌려준다 </summary>
    private bool IsBeaconFilled()
    {
        ZoneData zone = GetZone(BeaconZoneId);
        return zone != null && zone.HasBeacon && _beaconDeposited >= zone.BeaconCostAmount;
    }

    /// <summary> YSW : 비콘을 가동하고 알린다 </summary>
    // 가동 직후 저장은 Managers가 OnBeaconActivated에 걸어 둔다
    private void ActivateBeacon()
    {
        if (IsBeaconActivated)
        {
            return;
        }

        IsBeaconActivated = true;
        _beaconDeposited = 0;

        RaiseBeaconActivated();
    }

    #endregion ===== 비콘 =====

    #region ===== 저장 =====

    /// <summary> YSW : 저장 칸에 지금 구역 상태를 적는다 </summary>
    public void Export(ZoneSaveData saveData)
    {
        if (saveData == null)
        {
            CPrint.Error("[ZoneManager] 적을 저장 칸이 null입니다.");
            return;
        }

        saveData.OpenedZoneIds = new List<int>(_openedZoneIds);
        saveData.OpenedZoneIds.Sort();
        saveData.Deposits = new List<ZoneDepositData>();

        foreach (KeyValuePair<int, Dictionary<CurrencyType, int>> zonePair in _depositMap)
        {
            foreach (KeyValuePair<CurrencyType, int> depositPair in zonePair.Value)
            {
                if (depositPair.Value > 0)
                {
                    saveData.Deposits.Add(new ZoneDepositData(zonePair.Key, depositPair.Key, depositPair.Value));
                }
            }
        }

        saveData.IsBeaconActivated = IsBeaconActivated;
        saveData.BeaconDeposited = _beaconDeposited;
    }

    /// <summary> YSW : 구역 상태를 저장 칸의 값으로 바꾸고 알린다 </summary>
    public void Import(ZoneSaveData saveData)
    {
        _openedZoneIds.Clear();
        _depositMap.Clear();
        _beaconDeposited = 0;
        IsBeaconActivated = false;

        OpenStartZone();

        if (saveData == null)
        {
            CPrint.Error("[ZoneManager] 불러올 저장 칸이 null입니다.");
        }
        else
        {
            ImportOpenedZones(saveData.OpenedZoneIds);
            ImportDeposits(saveData.Deposits);
            OpenFilledZones();
            ImportBeacon(saveData.IsBeaconActivated, saveData.BeaconDeposited);
        }

        RaiseStateLoaded();
    }

    /// <summary> YSW : 저장된 비콘 상태를 되살린다. 비콘이 있는 구역이 열려 있을 때만 받는다. 알리지 않는다 </summary>
    private void ImportBeacon(bool isActivated, int deposited)
    {
        if (!isActivated && deposited <= 0)
        {
            return;
        }

        if (!IsOpened(BeaconZoneId))
        {
            CPrint.Error($"[ZoneManager] 비콘 구역 {BeaconZoneId}이 열리지 않았는데 비콘 상태가 저장되어 있습니다. 가동: {isActivated}, 투입: {deposited}");
            return;
        }

        if (isActivated)
        {
            IsBeaconActivated = true;
            return;
        }

        ZoneData zone = GetZone(BeaconZoneId);
        _beaconDeposited = Math.Min(deposited, zone.BeaconCostAmount);

        // 채운 직후 저장 전에 꺼졌으면 가동된 것으로 본다. 두면 더 넣을 수도 켤 수도 없다
        if (IsBeaconFilled())
        {
            IsBeaconActivated = true;
            _beaconDeposited = 0;
        }
    }

    /// <summary> YSW : 저장된 열린 구역 중 테이블에 있는 것만 연다 </summary>
    private void ImportOpenedZones(List<int> openedZoneIds)
    {
        if (openedZoneIds == null)
        {
            return;
        }

        foreach (int zoneId in openedZoneIds)
        {
            if (GetZone(zoneId) == null)
            {
                CPrint.Error($"[ZoneManager] 저장 파일에 테이블에 없는 구역이 있습니다. {zoneId}");
                continue;
            }

            _openedZoneIds.Add(zoneId);
        }
    }

    /// <summary> YSW : 저장된 조명탑 투입량을 비용 안에서만 되살린다 </summary>
    private void ImportDeposits(List<ZoneDepositData> deposits)
    {
        if (deposits == null)
        {
            return;
        }

        foreach (ZoneDepositData deposit in deposits)
        {
            // 열린 구역의 투입량은 이미 다 쓴 것이므로 버린다
            if (deposit.Amount <= 0 || IsOpened(deposit.ZoneId))
            {
                continue;
            }

            int remaining = GetRemaining(deposit.ZoneId, deposit.Type);

            if (remaining <= 0)
            {
                CPrint.Error($"[ZoneManager] 저장 파일의 조명탑 투입량을 받을 곳이 없습니다. 구역 {deposit.ZoneId}, {deposit.Type}: {deposit.Amount}");
                continue;
            }

            AddDeposit(deposit.ZoneId, deposit.Type, Math.Min(deposit.Amount, remaining));
        }
    }

    /// <summary> YSW : 다 채웠는데 열리지 않은 채 저장된 구역을 연다. 알리지 않는다 </summary>
    // 채운 직후 저장 전에 꺼지면 생긴다. 두면 더 넣을 수도 열 수도 없다
    private void OpenFilledZones()
    {
        List<int> filledZoneIds = new();

        foreach (int zoneId in _depositMap.Keys)
        {
            if (IsFilled(zoneId))
            {
                filledZoneIds.Add(zoneId);
            }
        }

        foreach (int zoneId in filledZoneIds)
        {
            _openedZoneIds.Add(zoneId);
            _depositMap.Remove(zoneId);
        }
    }

    #endregion ===== 저장 =====

    #region ===== 개방 =====

    /// <summary> YSW : 구역을 열고 알린다 </summary>
    // 개방 직후 저장(명세서 2-7)은 Managers가 OnZoneOpened에 걸어 둔다
    private void OpenZone(int zoneId)
    {
        if (!_openedZoneIds.Add(zoneId))
        {
            return;
        }

        // 다 채운 투입량은 개방에 썼으므로 지운다
        _depositMap.Remove(zoneId);

        RaiseZoneOpened(zoneId);
    }

    /// <summary> YSW : 테이블의 시작 구역을 연다. 알리지 않는다 </summary>
    private void OpenStartZone()
    {
        int startZoneId = ZoneTable?.StartZoneId ?? 0;

        if (startZoneId <= 0)
        {
            CPrint.Error("[ZoneManager] 시작 구역을 찾지 못했습니다. 구역 테이블을 확인하세요.");
            return;
        }

        _openedZoneIds.Add(startZoneId);
    }

    #endregion ===== 개방 =====

    private ZoneTable ZoneTable => _customTable ?? Managers.Table?.Zone;

    private ZoneData GetZone(int zoneId)
    {
        if (ZoneTable == null || !ZoneTable.Map.TryGetValue(zoneId, out ZoneData zone))
        {
            return null;
        }

        return zone;
    }

    private int AddDeposit(int zoneId, CurrencyType type, int amount)
    {
        if (!_depositMap.TryGetValue(zoneId, out Dictionary<CurrencyType, int> deposits))
        {
            deposits = new Dictionary<CurrencyType, int>();
            _depositMap.Add(zoneId, deposits);
        }

        deposits.TryGetValue(type, out int deposited);
        deposited += amount;
        deposits[type] = deposited;

        return deposited;
    }

    #region ===== 이벤트 발행 =====

    private void RaiseZoneOpened(int zoneId)
    {
        if (OnZoneOpened == null)
        {
            return;
        }

        // 듣는 쪽 하나가 예외를 내도 나머지는 개방을 알게 한다
        foreach (Delegate handler in OnZoneOpened.GetInvocationList())
        {
            try
            {
                ((Action<int>)handler).Invoke(zoneId);
            }
            catch (Exception exception)
            {
                CPrint.Error($"[ZoneManager] OnZoneOpened를 듣는 쪽에서 예외가 났습니다. 구역 {zoneId}\n{exception}");
            }
        }
    }

    private void RaiseDeposited(int zoneId, CurrencyType type, int deposited)
    {
        if (OnDeposited == null)
        {
            return;
        }

        foreach (Delegate handler in OnDeposited.GetInvocationList())
        {
            try
            {
                ((Action<int, CurrencyType, int>)handler).Invoke(zoneId, type, deposited);
            }
            catch (Exception exception)
            {
                CPrint.Error($"[ZoneManager] OnDeposited를 듣는 쪽에서 예외가 났습니다. 구역 {zoneId}\n{exception}");
            }
        }
    }

    private void RaiseStateLoaded()
    {
        if (OnStateLoaded == null)
        {
            return;
        }

        foreach (Delegate handler in OnStateLoaded.GetInvocationList())
        {
            try
            {
                ((Action)handler).Invoke();
            }
            catch (Exception exception)
            {
                CPrint.Error($"[ZoneManager] OnStateLoaded를 듣는 쪽에서 예외가 났습니다.\n{exception}");
            }
        }
    }

    private void RaiseBeaconDeposited(CurrencyType type, int deposited)
    {
        if (OnBeaconDeposited == null)
        {
            return;
        }

        foreach (Delegate handler in OnBeaconDeposited.GetInvocationList())
        {
            try
            {
                ((Action<CurrencyType, int>)handler).Invoke(type, deposited);
            }
            catch (Exception exception)
            {
                CPrint.Error($"[ZoneManager] OnBeaconDeposited를 듣는 쪽에서 예외가 났습니다.\n{exception}");
            }
        }
    }

    private void RaiseBeaconActivated()
    {
        if (OnBeaconActivated == null)
        {
            return;
        }

        foreach (Delegate handler in OnBeaconActivated.GetInvocationList())
        {
            try
            {
                ((Action)handler).Invoke();
            }
            catch (Exception exception)
            {
                CPrint.Error($"[ZoneManager] OnBeaconActivated를 듣는 쪽에서 예외가 났습니다.\n{exception}");
            }
        }
    }

    #endregion ===== 이벤트 발행 =====
}
