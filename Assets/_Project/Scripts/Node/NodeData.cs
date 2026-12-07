using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 지원노드 CSV 데이터 행 정의 </summary>
public class NodeData : TableData
{
	#region ==== CSV 필드 ====
	[CsvField("Name")] public string Name;
	[CsvField("Resource")] public CurrencyType Resource;
	[CsvField("MaxAmount")] public int MaxAmount;
	[CsvField("RespawnTime")] public float RespawnTime;
	#endregion

	/// <summary> KMJ: 자원 노드 CSV 테이블 로더 </summary>
	public class NodeTable : TableLoader<NodeData>
	{
        #region ===== 프로퍼티 =====
        protected override string TableName => "NodeTable";
        #endregion
    }
}
