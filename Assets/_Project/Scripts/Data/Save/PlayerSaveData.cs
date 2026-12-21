using System;
using UnityEngine;

/// <summary> GYH : 사령관 저장 칸. 위치, 가방, 업그레이드 레벨 등 </summary>
// public 필드만 저장됨 (Dictionary, 프로퍼티 X)
[Serializable]
public class PlayerSaveData
{
    public System.Collections.Generic.List<StorageSaveData> Storages = new();
    public System.Collections.Generic.List<CommanderUpgradeLevel> CommanderLevels = new();

    /// <summary> GYH : 사령관 위치를 저장한 적이 있는지 </summary>
    // false면 시작 자리 사용
    public bool HasPosition;
    public Vector3 Position;

    /// <summary> GYH : 물건이 든 가방 칸 목록 </summary>
    public System.Collections.Generic.List<InventorySlotSaveData> Inventory = new();
}

/// <summary> GYH : 저장하는 가방 칸 하나 </summary>
[Serializable]
public sealed class InventorySlotSaveData
{
    /// <summary> GYH : InventoryItem의 ID </summary>
    // Resources 바로 아래 에셋 이름과 같아야 함
    public string ItemId;
    public int Quantity;
    public int Column;
    public int Row;
}

[Serializable]
public sealed class CommanderUpgradeLevel
{
    public CommanderStat Stat;
    public int Level;
}
