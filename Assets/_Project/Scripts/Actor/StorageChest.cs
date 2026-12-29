using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 우클릭으로 예약한 보관함에 도착한 경우에만 상호작용한다 </summary>
[RequireComponent(typeof(PlayerMoveTarget), typeof(StorageInventory), typeof(StorageChestVisual))]
[DisallowMultipleComponent]
public sealed class StorageChest : MonoBehaviour
{
    private PlayerMovement _player;
    private NavMeshAgent _agent;
    private PlayerMoveTarget _target;
    private StorageInventory _storage;
    private StorageChestVisual _visual;
    private StoragePopup _popup;
    private bool _opening;
    private bool _consumed;

    private void Start()
    {
        _player = GameObject.FindGameObjectWithTag(TagKey.Player).GetComponent<PlayerMovement>();
        _agent = _player.GetComponent<NavMeshAgent>();
        _target = GetComponent<PlayerMoveTarget>();
        _storage = GetComponent<StorageInventory>();
        _visual = GetComponent<StorageChestVisual>();
        _player.OnDestinationChanged += ResetRequest;
    }

    private void ResetRequest()
    {
        _consumed = false;
        _opening = false;
    }

    private void Update()
    {
        if (_player == null || !_target.TryGetApproachPosition(out Vector3 point)) return;
        bool selected = _player.InteractionTarget == _target;
        Vector3 velocity = _agent.velocity;
        velocity.y = 0;
        bool arrived = selected && _agent.isOnNavMesh && !_agent.pathPending &&
            (!_agent.hasPath || _agent.remainingDistance <= _agent.stoppingDistance + 0.3f) &&
            (_player.transform.position - point).sqrMagnitude <= 0.09f && velocity.sqrMagnitude <= 0.01f;
        if (!arrived && _popup != null) _popup.RequestClose();
        _opening = arrived && !_consumed && Managers.UI.CurrentPopup == null;
        _visual.Animate(_opening || (_popup != null && arrived), selected && !_consumed && !arrived, point);
        if (!_opening || _visual.Progress < 0.6f) return;
        _consumed = true;
        _popup = Managers.UI.OpenPopup<StoragePopup>();
        if (_popup == null) return;
        _popup.BindStorage(_player.GetComponent<PlayerInventory>(), _storage);
        Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
    }

    private void OnDisable()
    {
        if (!Managers.IsQuit && _popup != null) _popup.RequestClose();
        _consumed = true;
    }

    private void OnDestroy()
    {
        if (_player != null) _player.OnDestinationChanged -= ResetRequest;
    }
}
