using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExplorationData : TableData
{
    [CsvField("ZoneId")] public int ZoneId;
    [CsvField("ZoneName")] public string ZoneName;
    [CsvField("RequiredOpenedZoneId")] public int RequiredOpenedZoneId;
    [CsvField("ExploreDuration")] public float ExploreDuration;
    [CsvField("ProgressPerReturn")] public float ProgressPerReturn;
    [CsvField("CommanderRatePerSec")] public float CommanderRatePerSec;
    [CsvField("LootChance")] public float LootChance;
}

/// <summary> KMJ: 탐사 데이터 테이블 로더 </summary>
public class ExplorationTable : TableLoader<ExplorationData>
{
    protected override string TableName => "ExplorationTable";
}
