using System.Collections.Generic;
using UnityEngine;

/// <summary> CDX : 판매량과 독립적으로 화면에 표시할 크레딧만 대여한다 </summary>
[DisallowMultipleComponent]
public sealed class CreditScatterEffect : MonoBehaviour
{
    private const string TokenPath = ResourceKey.Path.Prefab + "CreditToken";
    [SerializeField, Min(1)] private int _maxTokens = 50;
    [SerializeField] private Vector2 _radius = new(0.8f, 2f);

    public void Scatter(List<CreditToken> tokens, Vector3 origin, Transform layer, SaleComboData tier, bool promoted)
    {
        if (promoted)
        {
            foreach (var token in tokens)
                if (token != null) token.Highlight(tier);
        }
        int count = promoted ? 1 + tier.Burst : 1;
        for (int i = 0; i < count && tokens.Count < _maxTokens; i++)
            Spawn(tokens, origin, layer, i == 0 ? null : tier);
    }

    private void Spawn(List<CreditToken> tokens, Vector3 origin, Transform layer, SaleComboData bonus)
    {
        if (!isActiveAndEnabled || tokens.Count >= _maxTokens) return;
        PoolObj pooled = Managers.Pool?.Get(TokenPath);
        if (pooled == null) return;
        if (!pooled.TryGetComponent(out CreditToken token))
        {
            Managers.Pool.Return(pooled);
            return;
        }

        Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(_radius.x, _radius.y + (bonus == null ? 0 : 0.5f));
        Vector3 end = origin + new Vector3(offset.x, 0f, offset.y);
        if (Physics.Raycast(end + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f,
            LayerKey.Mask.Ground, QueryTriggerInteraction.Ignore)) end = hit.point;

        tokens.Add(token);
        token.Launch(pooled, layer, origin + Vector3.up, end + Vector3.up * 0.18f);
        if (bonus != null) token.Highlight(bonus);
    }

    public void Draw(List<CreditToken> tokens, Camera view, Vector2 target, float progress)
    {
        foreach (CreditToken token in tokens)
            if (token != null) token.Draw(view, target, progress);
    }

    public static void Release(List<CreditToken> tokens)
    {
        foreach (CreditToken token in tokens)
            if (token != null && token.Pooled != null)
                Managers.Pool?.Return(token.Pooled);
        tokens.Clear();
    }
}
