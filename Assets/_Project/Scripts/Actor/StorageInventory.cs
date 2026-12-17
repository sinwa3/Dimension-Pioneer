using UnityEngine;

/// <summary> CDX : 고유 ID로 보관함 슬롯을 저장하고 같은 위치에 복원한다 </summary>
[DisallowMultipleComponent]
public sealed class StorageInventory : ItemContainer
{
    [SerializeField] private string _storageId = "KSH_01";
    [SerializeField, Min(1)] private int _columns = 8;
    [SerializeField, Min(1)] private int _rows = 4;
    [SerializeField, Tooltip("GameScene이 없는 테스트 씬에서만 플레이어 가방도 함께 저장")]
    private bool _bindPlayerInventory;
    private DataManager _data;
    private PlayerInventory _player;
    private CommanderUpgrades _upgrades;

    private void Start()
    {
        _player = GameObject.FindGameObjectWithTag(TagKey.Player).GetComponent<PlayerInventory>();
        _upgrades = _player.GetComponent<CommanderUpgrades>();
        if (_upgrades != null) _upgrades.Changed += ApplyCapacity;
        ApplyCapacity();
        _data = Managers.Data;
        _data.OnBeforeSave += Export;
        _data.OnLoaded += Import;
        Import();
    }

    private void ApplyCapacity()
    {
        SetStackBonus(Mathf.RoundToInt(_upgrades?.Bonus(CommanderStat.StorageStackCapacity) ?? 0f));
    }

    private void Export()
    {
        if (Managers.Scene.IsChanging) return;
        var player = _data.Current.Player;
        if (_bindPlayerInventory && _player != null) _player.Export(player);
        var list = player.Storages ??= new();
        var saved = list.Find(entry => entry != null && entry.StorageId == _storageId);
        if (saved == null)
        {
            saved = new StorageSaveData { StorageId = _storageId };
            list.Add(saved);
        }
        saved.Columns = Columns;
        saved.Rows = Rows;
        saved.Slots = ExportSlots();
    }

    private void Import()
    {
        var player = _data.Current.Player;
        if (_bindPlayerInventory) _player.Import(player);
        var saved = player.Storages?.Find(entry => entry != null && entry.StorageId == _storageId);
        ClearSlots();
        TryExpand(Mathf.Max(_columns, saved?.Columns ?? 0, Columns), Mathf.Max(_rows, saved?.Rows ?? 0, Rows));
        if (saved?.Slots != null)
            foreach (var slot in saved.Slots) ImportSlot(slot);
        NotifyChanged();
    }

    private void OnDestroy()
    {
        if (_upgrades != null) _upgrades.Changed -= ApplyCapacity;
        if (_data == null) return;
        _data.OnBeforeSave -= Export;
        _data.OnLoaded -= Import;
    }
}
