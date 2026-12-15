using System;

/// <summary> GYH : 사령관 저장 칸. 위치, 가방, 업그레이드 레벨 등 </summary>
// 저장할 값을 public 필드로 더한다. Dictionary와 프로퍼티는 저장되지 않는다
[Serializable]
public class PlayerSaveData
{
    public System.Collections.Generic.List<CommanderUpgradeLevel> CommanderLevels = new();
}

[Serializable]
public sealed class CommanderUpgradeLevel
{
    public CommanderStat Stat;
    public int Level;
}
