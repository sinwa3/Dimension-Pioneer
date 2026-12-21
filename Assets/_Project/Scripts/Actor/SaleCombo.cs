using System;
using System.Collections.Generic;

/// <summary> CDX : 판매 한 묶음의 원금과 수량을 보존하고 최종 등급을 전체 원금에 적용한다 </summary>
public sealed class SaleCombo
{
    private readonly IReadOnlyList<SaleComboData> _tiers;
    private int _index = -1;
    public long Count { get; private set; }
    public double BaseAmount { get; private set; }
    public SaleComboData Tier => _index < 0 ? null : _tiers[_index];
    public SaleComboData Next => _tiers != null && _index + 1 < _tiers.Count ? _tiers[_index + 1] : null;
    public double Bonus => Tier == null || Tier.Percent == 0 ? 0 :
        Math.Max(1d, Math.Floor(BaseAmount * Tier.Percent / 100d));
    public double Total => BaseAmount + Bonus;

    public SaleCombo(IReadOnlyList<SaleComboData> tiers) => _tiers = tiers;

    public bool Record(long count, double amount)
    {
        Count += count;
        BaseAmount += amount;
        int previous = _index;
        while (Next != null && Count >= Next.Minimum) _index++;
        return previous != _index && Tier.Percent > 0;
    }
}
