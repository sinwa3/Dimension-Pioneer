using System.Collections.Generic;
using UnityEngine;

/// <summary> CDX : 플레이어가 채집할 수 있는 자원과 채집 설정을 제공한다 </summary>
[DisallowMultipleComponent]
public sealed class GatheringNode : MonoBehaviour
{
    private static readonly List<GatheringNode> _activeNodes = new();
    public static IReadOnlyList<GatheringNode> ActiveNodes => _activeNodes;

    [SerializeField, Tooltip("채집 결과로 지급할 아이템 데이터")]
    private InventoryItem _item;
    [SerializeField, Min(1), Tooltip("Gathering 테이블의 채집 설정 ID")]
    private int _settingsId = 1;

    private ResourceNode _resource;
    public bool CanGather => _resource == null || _resource.CanGather;

    private void Awake()
    {
        _resource = GetComponent<ResourceNode>();
    }

    public int GatherInto(PlayerInventory inventory, int amount)
    {
        return _resource != null ? _resource.GatherInto(inventory, _item, amount) : inventory.AddItems(_item, amount);
    }

    public InventoryItem Item => _item;
    public int SettingsId => _settingsId;

    /// <summary> CDX : 활성화된 채집 노드를 등록한다 </summary>
    private void OnEnable()
    {
        _activeNodes.Add(this);
    }

    /// <summary> CDX : 비활성화된 채집 노드를 제외한다 </summary>
    private void OnDisable()
    {
        _activeNodes.Remove(this);
    }
}
