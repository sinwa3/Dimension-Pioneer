using static NodeData;

/// <summary> CSV 형태의 테이블들을 관리하고 로드한다. </summary>
public class TableManager
{
    #region ===== 테이블 =====

    public CommanderMovementTable CommanderMovement { get; } = new();
    public NodeTable Node { get; } = new();
    public ExplorationTable Exploration { get; } = new();
    public ZoneTable Zone { get; } = new();
    public CrewTable Crew { get; } = new();
    public CrewUpgradeTable CrewUpgrade { get; } = new();
    public ShelterUpgradeTable ShelterUpgrade { get; } = new();

    public LootTable Loot { get; } = new();
    public GatheringTable Gathering { get; } = new();
    public OfflineTable Offline { get; } = new();
    public OfflineZoneTable OfflineZone { get; } = new();

    #endregion ===== 테이블 =====

    /// <summary> GYH : 모든 테이블을 읽는다. [새로운 테이블을 추가할 때 여기에도 추가] </summary>
    public void Load()
    {
        CommanderMovement.Load();
        Node.Load();
        Exploration.Load();
        Zone.Load();
        Crew.Load();
        CrewUpgrade.Load();
        ShelterUpgrade.Load();
        Loot.Load();
        Gathering.Load();
        Offline.Load();
        OfflineZone.Load();
    }
}
