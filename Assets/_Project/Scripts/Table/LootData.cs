using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


/// <summary> KMJ: 탐사 보상 상자 테이블의 단일 행 데이터 </summary>
public class LootData : TableData
{
    [CsvField("Name")] public string Name;
    [CsvField("Currency")] public CurrencyType Currency;
    [CsvField("MinAmount")] public int MinAmount;
    [CsvField("MaxAmount")] public int MaxAmount;
    [CsvField("CoinCount")] public int CoinCount;
    [CsvField("Weight")] public int Weight;
}

/// <summary> KMJ: LootTable.csv를 로드하는 테이블 클래스 </summary>
public class LootTable : TableLoader<LootData>
{
    protected override string TableName => "LootTable";
}
