using UnityEngine;
using UnityEngine.AI;
using TMPro;

/// <summary> CDX : 바닥의 한 묶음에 아이템 식별 정보와 남은 수량을 보관한다 </summary>
[DisallowMultipleComponent]
public sealed class DroppedInventoryStack : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset _labelFont;
    private TextMeshPro _label;
    private Collider _ownerBody;
    private BoxCollider _trigger;
    public InventoryItem Item { get; private set; }
    public int Quantity { get; private set; }

    /// <summary> CDX : 발밑부터 주변을 탐색해 이동 가능한 바닥의 빈 위치를 찾는다 </summary>
    public bool TryFindPosition(Collider body, out Vector3 position)
    {
        Vector3 halfSize = Vector3.Scale(GetComponent<BoxCollider>().size, transform.localScale) * 0.5f;
        NavMeshAgent agent = body.GetComponent<NavMeshAgent>();
        Physics.SyncTransforms();
        float spacing = Mathf.Max(1f, Mathf.Max(halfSize.x, halfSize.z) * 2.2f);
        for (int ring = 0; ring <= 3; ring++)
        {
            int samples = Mathf.Max(1, ring * 8);
            for (int i = 0; i < samples; i++)
            {
                float angle = i * 2f * Mathf.PI / samples;
                Vector3 origin = body.bounds.center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (spacing * ring);
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit ground, body.bounds.extents.y + 2f,
                        LayerKey.Mask.Ground, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }
                if (agent != null && agent.isOnNavMesh && agent.Raycast(ground.point, out _))
                {
                    continue;
                }
                position = ground.point + Vector3.up * halfSize.y;
                if (IsVacant(position, halfSize, body))
                {
                    return true;
                }
            }
        }
        position = default;
        return false;
    }

    /// <summary> CDX : 다른 묶음이나 장애물과 겹치는 후보를 제외한다 </summary>
    private static bool IsVacant(Vector3 position, Vector3 halfSize, Collider body)
    {
        Collider[] hits = Physics.OverlapBox(position, halfSize + Vector3.one * 0.025f,
            Quaternion.identity, ~LayerKey.Mask.Ground, QueryTriggerInteraction.Collide);
        foreach (Collider hit in hits)
        {
            if (!hit.transform.IsChildOf(body.transform) && (!hit.isTrigger || hit.GetComponent<DroppedInventoryStack>() != null))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary> CDX : 플레이어 발밑에 놓인 묶음의 수거 대기를 시작한다 </summary>
    public void Initialize(InventoryItem item, int quantity, Collider ownerBody)
    {
        Item = item;
        Quantity = quantity;
        _ownerBody = ownerBody;
        _trigger = GetComponent<BoxCollider>();
        _label = new GameObject("Item Label", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        _label.transform.SetParent(transform, false);
        _label.rectTransform.pivot = new Vector2(0.5f, 0f);
        _label.rectTransform.sizeDelta = new Vector2(4f, 1.2f);
        _label.transform.localPosition = Vector3.up * 0.68f;
        _label.font = _labelFont;
        _label.fontSize = 4f;
        _label.alignment = TextAlignmentOptions.Bottom;
        _label.enableWordWrapping = false;
        _label.richText = false;
        UpdateLabel();
    }

    /// <summary> CDX : 각 묶음 바로 위의 이름과 남은 수량을 갱신한다 </summary>
    private void UpdateLabel()
    {
        _label.text = $"{Item.name} ×{Quantity}";
    }

    /// <summary> CDX : 쿼터뷰 카메라의 회전에 맞춰 글자를 읽을 수 있게 한다 </summary>
    private void LateUpdate()
    {
        Camera camera = Camera.main;
        if (_label != null && camera != null)
        {
            _label.transform.rotation = camera.transform.rotation;
        }
    }

    /// <summary> CDX : 버린 플레이어가 묶음에서 벗어나면 다음 접촉부터 수거를 허용한다 </summary>
    private void FixedUpdate()
    {
        if (_ownerBody == null || !_ownerBody.bounds.Intersects(_trigger.bounds))
        {
            _ownerBody = null;
        }
    }

    /// <summary> CDX : 인벤토리에 실제로 들어간 만큼만 바닥에서 차감한다 </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (Quantity <= 0 || other == _ownerBody || other.isTrigger || !other.CompareTag(TagKey.Player)
            || !other.TryGetComponent(out PlayerInventory inventory))
        {
            return;
        }

        Quantity -= inventory.AddItems(Item, Quantity);
        if (Quantity == 0)
        {
            Destroy(gameObject);
        }
        else
        {
            UpdateLabel();
        }
    }
}
