using System;
using System.Collections.Generic;

[Serializable]
public sealed class StorageSaveData
{
    public string StorageId;
    public int Columns;
    public int Rows;
    public List<InventorySlotSaveData> Slots = new();
}
