using TMPro;
using UnityEngine;

/// <summary> CDX : 노드의 현재 잔량과 최대 잔량을 월드에 표시한다 </summary>
[RequireComponent(typeof(TextMeshPro))]
public sealed class NodeStockLabel : MonoBehaviour
{
    private ResourceNode _node;
    private TextMeshPro _label;
    private bool _started;

    private void Awake()
    {
        _node = GetComponentInParent<ResourceNode>();
        _label = GetComponent<TextMeshPro>();
    }

    private void OnEnable()
    {
        if (_node == null)
        {
            return;
        }

        _node.OnAmountChanged += UpdateLabel;
        if (_started)
        {
            UpdateLabel(_node.CurrentAmount, _node.MaxAmount);
        }
    }

    private void Start()
    {
        _started = true;
        if (_node != null)
        {
            UpdateLabel(_node.CurrentAmount, _node.MaxAmount);
        }
    }

    private void OnDisable()
    {
        if (_node != null)
        {
            _node.OnAmountChanged -= UpdateLabel;
        }
    }

    private void LateUpdate()
    {
        Camera view = Camera.main;
        if (view != null)
        {
            transform.rotation = view.transform.rotation;
        }
    }

    private void UpdateLabel(int current, int maximum)
    {
        _label.text = $"잔량 {current}/{maximum}";
    }
}
