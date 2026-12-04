/// <summary> CDX : 사령관의 이동 기본값을 담는다 </summary>
public sealed class CommanderMovementData : TableData
{
    [CsvField("MoveSpeed")]
    public float MoveSpeed;
}

/// <summary> CDX : 사령관 이동 설정을 CSV에서 읽는다 </summary>
public sealed class CommanderMovementTable : TableLoader<CommanderMovementData>
{
    public const int DefaultId = 1;
    protected override string TableName => "CommanderMovement";
}
