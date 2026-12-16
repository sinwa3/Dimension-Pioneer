using System.Collections.Generic;
using UnityEngine;

/// <summary> CDX : 판매 시점의 금액을 보관하고 판매 종료 후 묶음별로 한 번만 지급한다 </summary>
[DisallowMultipleComponent, RequireComponent(typeof(CreditScatterEffect))]
public sealed class CreditSettlement : MonoBehaviour
{
    [SerializeField] private CreditHUDFeedback _hud;
    [SerializeField, Min(0.05f)] private float _flightDuration = 0.45f;
    [SerializeField, Min(0f)] private float _launchDelay = 0.18f;

    private sealed class Batch
    {
        public double Amount;
        public readonly List<CreditToken> Tokens = new();
        public float Start;
    }

    private readonly List<Batch> _flights = new();
    private Batch _pending;
    private CreditScatterEffect _effect;
    private CurrencyManager _currency;
    private DataManager _data;

    private void OnEnable()
    {
        _effect = GetComponent<CreditScatterEffect>();
        _currency = Managers.Currency;
        _data = Managers.Data;
        _data.OnBeforeSave += IncludePendingCredits;
        _data.OnLoaded += Discard;
    }

    public void Record(double amount, Vector3 origin, bool finished)
    {
        _pending ??= new Batch();
        _pending.Amount += amount;
        if (_hud != null && _hud.Available && _effect != null)
            _effect.Scatter(_pending.Tokens, origin, _hud.Layer);
        if (finished) Collect();
        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.CreditGet, 0.32f, pitch: 1.25f);
    }

    public void Collect()
    {
        if (_pending == null) return;
        _pending.Start = Time.time + _launchDelay;
        _flights.Add(_pending);
        _pending = null;
    }

    private void LateUpdate()
    {
        Camera view = Camera.main;
        bool visible = view != null && _hud != null && _hud.Available && _effect != null && _effect.isActiveAndEnabled;
        if (_pending != null && visible)
            _effect.Draw(_pending.Tokens, view, _hud.Target, 0f);

        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            Batch batch = _flights[i];
            float progress = Mathf.Clamp01((Time.time - batch.Start) / _flightDuration);
            if (visible && progress < 1f && batch.Tokens.Count > 0)
            {
                _effect.Draw(batch.Tokens, view, _hud.Target, progress);
                continue;
            }

            _flights.RemoveAt(i);
            _currency.Add(CurrencyType.Credit, batch.Amount);
            CreditScatterEffect.Release(batch.Tokens);
            if (visible) _hud.Pulse(batch.Amount);
            Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.CreditGet);
        }
    }

    private double Outstanding()
    {
        double amount = _pending?.Amount ?? 0;
        foreach (Batch batch in _flights) amount += batch.Amount;
        return amount;
    }

    // Managers가 현재 잔액을 내보낸 뒤 저장본에만 더한다. 플레이 중 잔액은 흡수 시 갱신한다.
    private void IncludePendingCredits()
    {
        double amount = Outstanding();
        if (amount <= 0) return;
        var currencies = _data.Current.Currencies;
        int index = currencies.FindIndex(entry => entry.Type == CurrencyType.Credit);
        if (index < 0) currencies.Add(new CurrencyAmount(CurrencyType.Credit, amount));
        else currencies[index] = new CurrencyAmount(CurrencyType.Credit, currencies[index].Amount + amount);
    }

    public void Flush()
    {
        double amount = Outstanding();
        Discard();
        if (amount > 0) _currency.Add(CurrencyType.Credit, amount);
    }

    private void Discard()
    {
        if (_pending != null) CreditScatterEffect.Release(_pending.Tokens);
        _pending = null;
        foreach (Batch batch in _flights) CreditScatterEffect.Release(batch.Tokens);
        _flights.Clear();
    }

    private void OnApplicationQuit() => Flush();

    private void OnDisable()
    {
        if (_data == null) return;
        _data.OnBeforeSave -= IncludePendingCredits;
        _data.OnLoaded -= Discard;
        Flush();
    }
}
