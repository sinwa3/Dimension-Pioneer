using System;
using UnityEngine;

/// <summary> GYH : 사령관 저장 칸. 위치, 가방, 업그레이드 레벨 등 </summary>
// 저장할 값을 public 필드로 더한다. Dictionary와 프로퍼티는 저장되지 않는다
[Serializable]
public class PlayerSaveData
{
    public System.Collections.Generic.List<CommanderUpgradeLevel> CommanderLevels = new();

    /// <summary> GYH : 사령관 위치를 저장한 적이 있는지 </summary>
    // false면 시작 자리 사용
    public bool HasPosition;
    public Vector3 Position;
}

[Serializable]
public sealed class CommanderUpgradeLevel
{
    public CommanderStat Stat;
    public int Level;
}
