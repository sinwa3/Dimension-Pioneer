using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary> 테이블 1행의 칼럼명과 일치확인, 그 값에 맞는 자료형 수정 필수 </summary>
// 읽은 행은 고치지 않는다
public class TableData
{
    // 1 이상이어야 한다. 0 이하나 빈 칸인 행은 읽지 않는다
    [CsvField("ID")]
    public int ID;
}

/// <summary> CSV 테이블 데이터를 읽어 TData로 파싱한다. (테이블 추가할때마다 해당 클래스를 상속) </summary>
public abstract class TableLoader<TData> where TData : TableData, new()
{
    private readonly TableParser<TData> _tableParser = new();

    protected readonly Dictionary<int, TData> TableMap = new();
    public IReadOnlyDictionary<int, TData> Map => TableMap;

    protected abstract string TableName { get; }

    /// <summary> GYH : CSV를 읽어 Map을 채운다 </summary>
    public void Load()
    {
        TableMap.Clear();

        TextAsset textAsset = Managers.Resource.Load<TextAsset>(ResourceKey.Path.Table + TableName);

        // 파일이 없다는 에러는 ResourceManager가 남긴다
        if (textAsset == null)
        {
            return;
        }

        ParseTable(textAsset.text);

        OnLoaded();
    }

    /// <summary> GYH : ID에 맞는 행을 반환한다. 없으면 에러를 남기고 null </summary>
    public TData Get(int id)
    {
        if (TableMap.TryGetValue(id, out TData data))
        {
            return data;
        }

        CPrint.Error($"[{TableName}] 없는 테이블 ID: {id}");
        return null;
    }

    /// <summary> 테이블 로딩 완료 후 추가 작업을 수행한다. </summary>
    protected virtual void OnLoaded()
    {
    }

    /// <summary> 로드한 테이블 데이터를 TData로 파싱한다. </summary>
    private void ParseTable(string text)
    {
        using StringReader stringReader = new StringReader(text);

        string headerLine = stringReader.ReadLine();

        if (string.IsNullOrEmpty(headerLine))
        {
            CPrint.Error($"[{TableName}] No header line found.");
            return;
        }

        CPrint.Log($"[{TableName}] LoadedHeader: {headerLine}");

        _tableParser.CheckHeader(headerLine);

        string line;

        while ((line = stringReader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            TData data = _tableParser.ParseLine(headerLine, line);

            if (data == null)
            {
                CPrint.Error($"[{TableName}] 읽지 못한 줄을 건너뜁니다. <{line}>");
                continue;
            }

            // ID를 못 읽은 행은 0이 되므로 0 이하는 잘못된 행으로 본다
            if (data.ID <= 0)
            {
                CPrint.Error($"[{TableName}] ID가 1 이상이 아니라 건너뜁니다. <{line}>");
                continue;
            }

            if (!TableMap.TryAdd(data.ID, data))
            {
                CPrint.Error($"[{TableName}] 중복된 테이블 ID라 뒤 줄을 건너뜁니다. <{line}>");
            }
        }
    }
}