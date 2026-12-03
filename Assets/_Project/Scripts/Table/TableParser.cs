using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

/// <summary> CSV 헤더와 데이터클래스 필드를 매핑하기 위한 커스텀 애트리뷰트. 순서가 달라도 매핑된다 </summary>
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
public sealed class CsvFieldAttribute : Attribute
{
    public string HeaderName { get; }

    public CsvFieldAttribute(string headerName)
    {
        HeaderName = headerName;
    }
}

/// <summary> CSV 헤더와 데이터클래스 필드를 매핑하여 CSV 데이터 객체로 파싱한다. </summary>
public class TableParser<TData> where TData : class, new()
{
    // 쉼표를 찾되, CSV의 "..." 안에 있는 쉼표는 무시한다.
    private const string SplitRegex = @",(?=(?:[^""]*""[^""]*"")*(?![^""]*""))";

    private readonly Dictionary<string, FieldInfo> _fieldMap = new();

    #region ===== 초기화 =====

    public TableParser()
    {
        CacheFieldMap();
    }

    private void CacheFieldMap()
    {
        FieldInfo[] fields = typeof(TData).GetFields();

        foreach (FieldInfo field in fields)
        {
            CsvFieldAttribute attribute = field.GetCustomAttribute<CsvFieldAttribute>();

            if (attribute == null)
            {
                continue;
            }

            if (!_fieldMap.TryAdd(attribute.HeaderName, field))
            {
                CPrint.Error($"[TableParser] : <{typeof(TData).Name}>에 CsvField <{attribute.HeaderName}>가 두 번 있다. <{field.Name}>는 채워지지 않는다.");
            }
        }
    }

    #endregion ===== 초기화 =====

    /// <summary> GYH : 헤더와 필드가 서로 맞는지 테이블마다 한 번 확인한다 </summary>
    public void CheckHeader(string headerLine)
    {
        HashSet<string> headerSet = new();

        foreach (string rawHeader in SplitCsvLine(headerLine))
        {
            string header = NormalizeValue(rawHeader);

            if (string.IsNullOrEmpty(header))
            {
                continue;
            }

            if (!headerSet.Add(header))
            {
                CPrint.Error($"[TableParser] : CSV 헤더 <{header}>가 두 번 있다.");
            }

            if (!_fieldMap.ContainsKey(header))
            {
                CPrint.Error($"[TableParser] : CSV 헤더 <{header}>에 대응하는 <{typeof(TData).Name}>의 필드를 찾을 수 없다.");
            }
        }

        // 열이 통째로 빠지면 모든 행이 기본값이 되므로 꼭 알린다
        foreach (string fieldHeader in _fieldMap.Keys)
        {
            if (!headerSet.Contains(fieldHeader))
            {
                CPrint.Error($"[TableParser] : <{typeof(TData).Name}>의 <{fieldHeader}> 열이 CSV 헤더에 없다.");
            }
        }
    }

    /// <summary> 매개변수로 전달된 한 줄의 데이터를 필드맵을 기준으로 파싱한다. </summary>
    // 변환하지 못한 칸이 있으면 null을 반환한다
    public TData ParseLine(string headerLine, string dataLine)
    {
        string[] headers = SplitCsvLine(headerLine);
        string[] values = SplitCsvLine(dataLine);

        if (headers.Length != values.Length)
        {
            CPrint.Error($"[TableParser] : 헤더({headers.Length}) <{headerLine}>와 데이터({values.Length})의 개수가 다르다.");

            return null;
        }

        TData data = new TData();
        bool isFailed = false;

        for (int i = 0; i < headers.Length; i++)
        {
            string header = NormalizeValue(headers[i]);

            if (string.IsNullOrEmpty(header))
            {
                continue;
            }

            // 필드에 없는 헤더는 CheckHeader가 한 번 알렸다
            if (!_fieldMap.TryGetValue(header, out FieldInfo field))
            {
                continue;
            }

            string value = NormalizeValue(values[i]);

            // 빈 칸은 필드 기본값을 그대로 쓴다. 문자열은 null 대신 빈 문자열로 넣는다.
            if (string.IsNullOrEmpty(value) && field.FieldType != typeof(string))
            {
                continue;
            }

            try
            {
                object convertedValue = ConvertValue(field.FieldType, value);

                field.SetValue(data, convertedValue);
            }
            catch (Exception exception)
            {
                CPrint.Error($"[TableParser] : <{header}> 값을 <{field.FieldType.Name}> " +
                             $"타입으로 변환하지 못했다. Value: <{value}> / {exception.Message}");
                isFailed = true;
            }
        }

        // 못 읽은 칸이 0으로 남으면 공짜가 되므로 행을 버린다
        return isFailed ? null : data;
    }

    /// <summary> 한 줄의 데이터를 쉼표 기준으로 나눈다. 단, 큰따옴표 내부의 쉼표는 구분자로 처리하지 않는다. </summary>
    private string[] SplitCsvLine(string line)
    {
        return System.Text.RegularExpressions.Regex.Split(line, SplitRegex);
    }

    /// <summary> 쉼표 기준으로 나눠진 문자열을 정규화한다. </summary>
    private string NormalizeValue(string value)
    {
        // br : breakLine
        // c : ,
        return value.Trim().Trim('"').Replace("<br>", "\n").Replace("<c>", ",");
    }

    /// <summary> 문자열 값을 해당하는 타입으로 반환한다. </summary>
    private object ConvertValue(Type fieldType, string value)
    {
        if (fieldType == typeof(string))
        {
            return value;
        }

        // PC 언어 설정과 상관없이 소수점을 읽는다
        if (fieldType == typeof(int))
        {
            return int.Parse(value, CultureInfo.InvariantCulture);
        }

        if (fieldType == typeof(long))
        {
            return long.Parse(value, CultureInfo.InvariantCulture);
        }

        if (fieldType == typeof(float))
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        if (fieldType == typeof(double))
        {
            return double.Parse(value, CultureInfo.InvariantCulture);
        }

        if (fieldType == typeof(bool))
        {
            return bool.Parse(value);
        }

        if (fieldType.IsEnum)
        {
            // Enum.Parse는 숫자도 받아서 이름이 있는지 먼저 본다.
            if (!Enum.IsDefined(fieldType, value))
            {
                throw new FormatException($"{fieldType.Name}에 없는 이름");
            }

            return Enum.Parse(fieldType, value);
        }

        throw new NotSupportedException($"지원하지 않는 필드 타입 : {fieldType}");
    }
}