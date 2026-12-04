using UnityEngine;

/// <summary> CDX : 플레이어 몸체가 상호작용 대상에 닿았는지 확인한다 </summary>
[RequireComponent(typeof(BoxCollider))]
[DisallowMultipleComponent]
public sealed class PlayerInteractionContact : MonoBehaviour
{
    private BoxCollider _body;
    private Collider[] _hits = new Collider[8];

    /// <summary> CDX : 접촉 판정에 사용할 몸체를 준비한다 </summary>
    private void Awake()
    {
        InitializeBody();
    }

    /// <summary> CDX : 플레이어의 박스 콜라이더를 캐싱한다 </summary>
    private void InitializeBody()
    {
        _body = GetComponent<BoxCollider>();
    }

    /// <summary> CDX : 몸체와 겹친 콜라이더 또는 그 부모에서 상호작용 태그를 찾는다 </summary>
    public bool IsTouchingInteractable()
    {
        if (!isActiveAndEnabled || !_body.enabled)
        {
            return false;
        }

        Vector3 scale = transform.lossyScale;
        Vector3 halfSize = Vector3.Scale(_body.size * 0.5f,
            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        Vector3 center = transform.TransformPoint(_body.center);
        int count;
        while (true)
        {
            count = Physics.OverlapBoxNonAlloc(center, halfSize, _hits, transform.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            if (count < _hits.Length)
            {
                break;
            }

            System.Array.Resize(ref _hits, _hits.Length * 2);
        }

        for (int i = 0; i < count; i++)
        {
            for (Transform owner = _hits[i].transform; owner != null; owner = owner.parent)
            {
                if (owner.CompareTag(TagKey.Interactable))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
