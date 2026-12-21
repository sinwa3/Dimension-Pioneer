using System.Collections.Generic;
using UnityEngine;

/// <summary> CDX : 한 번의 정산에서 달성할 수 있는 판매 등급 </summary>
public sealed class SaleComboData : TableData
{
    [CsvField("Minimum")] public int Minimum;
    [CsvField("Percent")] public int Percent;
    [CsvField("Title")] public string Title;
    [CsvField("Hex")] public string Hex;
    [CsvField("Pitch")] public float Pitch;
    [CsvField("Burst")] public int Burst;
    public Color Tint { get; internal set; }
}

public sealed class SaleComboTable : TableLoader<SaleComboData>
{
    protected override string TableName => "SaleCombo";
    private readonly List<SaleComboData> _tiers = new();
    public IReadOnlyList<SaleComboData> Tiers => _tiers;

    protected override void OnLoaded()
    {
        _tiers.Clear();
        foreach (var tier in Map.Values)
        {
            if (tier.Minimum < 1 || tier.Percent < 0 || tier.Pitch <= 0 || tier.Burst < 0 ||
                !ColorUtility.TryParseHtmlString("#" + tier.Hex, out Color tint))
            {
                CPrint.Error($"[SaleCombo] 등급 설정을 확인하세요. ID={tier.ID}");
                continue;
            }
            tier.Tint = tint;
            _tiers.Add(tier);
        }
        _tiers.Sort((a, b) => a.Minimum.CompareTo(b.Minimum));
    }
}
