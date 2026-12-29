using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 채집 노드의 실제 잔량과 플레이어 행동을 월드 표지에 반영한다 </summary>
[DefaultExecutionOrder(110)]
[DisallowMultipleComponent]
[RequireComponent(typeof(ResourceNode), typeof(GatheringNode), typeof(PlayerMoveTarget))]
public sealed class GatheringNodeVisual : MonoBehaviour
{
    public enum State { Idle, Hover, Approaching, Gathering, InventoryFull, Depleted, Respawning, Respawned }

    [SerializeField] private string _title = "크리스털 채집";
    [SerializeField] private Color _accent = new Color(0.16f, 0.93f, 1f);
    [SerializeField, Min(0.1f)] private float _ringRadius = 1.5f;
    [SerializeField, Min(0)] private float _height = 1.5f;
    [SerializeField, Min(1)] private float _hoverScale = 1.2f;

    private ResourceNode _resource;
    private GatheringNode _node;
    private PlayerMoveTarget _target;
    private PlayerGathering _player;
    private PlayerMovement _movement;
    private PlayerInventory _inventory;
    private PlayerCargoStack _cargo;
    private float _clearance;
    private NavMeshAgent _agent;
    private Transform _root;
    private GroundIndicator _ground;
    private WorldInteractionIndicator _badge;
    private ParticleSystem _particles;
    private int _stock;
    private int _percent;
    private float _fill;
    private float _scale = 1;
    private float _brightness;
    private float _flash;
    private float _nextSpark;
    private float _transitionEnd;
    private float _arrivalUntil;
    private Canvas _canvas;
    private GatheringOverlayCanvas _overlay;
    private GatheringBadgeView _screenBadge;
    private Rect _screenRect;
    private int _priority;
    private static readonly List<GatheringNodeVisual> Active = new();
    private static readonly List<Rect> Occupied = new();
    private static GatheringNodeVisual _hovered;

    public State CurrentState { get; private set; }

    private void Awake()
    {
        _resource = GetComponent<ResourceNode>();
        _node = GetComponent<GatheringNode>();
        _target = GetComponent<PlayerMoveTarget>();
        _root = new GameObject("GatheringNodeVisual").transform;
        _root.SetParent(transform, true);
        _root.position = transform.position + Vector3.up * 0.025f;
        _ground = new GameObject("GroundRing").AddComponent<GroundIndicator>();
        _ground.transform.SetParent(_root, false);
        _ground.Initialize(_ringRadius, _accent);
        _badge = new GameObject("Billboard", typeof(RectTransform)).AddComponent<WorldInteractionIndicator>();
        _overlay = GetComponentInParent<GatheringOverlayCanvas>();
        if (_overlay != null) _screenBadge = _overlay.Attach(this, _badge, _accent);
        else _badge.transform.SetParent(_root, false);
        _badge.Initialize(_node.Item.Icon, _accent, _overlay == null);
        _badge.AddGauge();
        _canvas = _badge.GetComponent<Canvas>();
        InitializeParticles();
    }

    private void OnEnable()
    {
        Active.Add(this);
        _root.gameObject.SetActive(true);
        _resource.OnAmountChanged += UpdateAmount;
        _resource.OnDepleted += OnDepleted;
        _resource.OnRespawned += OnRespawned;
        _stock = _resource.CurrentAmount;
        _fill = (float)_stock / Mathf.Max(1, _resource.MaxAmount);
        _transitionEnd = _arrivalUntil = _flash = 0;
        Show(_resource.IsDepleted ? State.Respawning : State.Idle);
        _particles.Play();
    }

    private void OnDisable()
    {
        _screenBadge?.Hide();
        Active.Remove(this);
        if (_hovered == this) _hovered = null;
        _resource.OnAmountChanged -= UpdateAmount;
        _resource.OnDepleted -= OnDepleted;
        _resource.OnRespawned -= OnRespawned;
        _root.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_overlay != null) _overlay.Detach(_screenBadge);
    }

    internal static GatheringNodeVisual BadgeAt(Vector2 pointer)
    {
        foreach (var node in Active)
            if (node._screenBadge != null && node._screenBadge.Contains(pointer)) return node;
        return null;
    }

    private void Start()
    {
        var player = GameObject.FindGameObjectWithTag(TagKey.Player);
        if (player == null) return;
        _player = player.GetComponent<PlayerGathering>();
        _movement = player.GetComponent<PlayerMovement>();
        _inventory = player.GetComponent<PlayerInventory>();
        _cargo = player.GetComponent<PlayerCargoStack>();
        _agent = player.GetComponent<NavMeshAgent>();
    }

    private void UpdateAmount(int current, int maximum)
    {
        if (current < _stock)
        {
            _flash = 1;
            Emit(6, _accent, false);
        }
        _stock = current;
        _badge.SetQuantity($"{current} / {maximum}");
    }

    private void OnDepleted(ResourceNode node)
    {
        _transitionEnd = Time.time + 0.55f;
        _particles.Clear();
        Emit(15, _accent, false);
        Show(State.Depleted);
    }

    private void OnRespawned(ResourceNode node)
    {
        _transitionEnd = Time.time + 0.7f;
        _fill = 1;
        _particles.Clear();
        Emit(24, _accent, false);
        Show(State.Respawned);
    }

    private State ResolveState(Vector3 point)
    {
        if (Time.time < _transitionEnd) return CurrentState;
        if (_resource.IsDepleted) return State.Respawning;
        if (_player != null && _player.CurrentNode == _node)
            return _inventory.CanStore(_node.Item) ? State.Gathering : State.InventoryFull;

        if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh && !_agent.isStopped)
        {
            if (_agent.hasPath && (_agent.destination - point).sqrMagnitude < 0.09f)
            {
                _arrivalUntil = Time.time + 0.12f;
                return State.Approaching;
            }
            if (!_agent.hasPath && Time.time < _arrivalUntil &&
                (_agent.transform.position - point).sqrMagnitude < 0.09f) return State.Approaching;
        }

        return _hovered == this ? State.Hover : State.Idle;
    }

    private void Show(State state)
    {
        CurrentState = state;
        string title = state switch
        {
            State.Hover => "우클릭으로 채집",
            State.Approaching => "채집지 이동 중",
            State.Gathering => "채집 중",
            State.InventoryFull => "인벤토리 가득 참",
            State.Depleted => "자원 고갈",
            State.Respawning => "재생 중",
            State.Respawned => "재생 완료",
            _ => _title
        };
        _badge.SetLabel(title, false, _resource.IsDepleted);
        _percent = -1;
        if (state != State.Respawning) _badge.SetQuantity($"{_stock} / {_resource.MaxAmount}");
    }

    private void LateUpdate()
    {
        // 모든 표지의 위치를 갱신한 뒤 화면에서 겹치는 표지만 숨긴다.
        if (Active.Count == 0 || Active[0] != this) return;
        Camera view = Camera.main;
        if (view == null) return;
        _hovered = null;
        InputManager input = Managers.Input;
        if (input != null && input.CanReceivePlayer && Time.timeScale > 0 && !input.IsPointerOverUI)
        {
            _hovered = BadgeAt(input.MousePosition);
            if (_hovered == null && input.TryRaycast(Physics.DefaultRaycastLayers, out RaycastHit hit) &&
                hit.collider.TryGetComponent<GatheringNode>(out _))
            {
                var selected = PlayerMoveInput.ResolveNodeHit(view.ScreenPointToRay(input.MousePosition), hit);
                _hovered = selected.collider.GetComponent<GatheringNodeVisual>();
            }
        }

        foreach (var node in Active) node.UpdateVisual(view);
        Occupied.Clear();
        for (int priority = 3; priority >= 0; priority--)
        {
            foreach (var node in Active)
            {
                if (node._overlay != null || node._priority != priority) continue;
                bool visible = true;
                foreach (Rect rect in Occupied)
                {
                    if (!rect.Overlaps(node._screenRect)) continue;
                    visible = false;
                    break;
                }
                node._canvas.enabled = visible;
                if (visible) Occupied.Add(node._screenRect);
            }
        }
    }

    private void UpdateVisual(Camera view)
    {
        if (!_target.TryGetApproachPosition(out Vector3 point)) return;
        if (_movement != null && _movement.RequestedTarget == point &&
            _agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh && _agent.hasPath)
            point = _agent.destination;
        State state = ResolveState(point);
        if (state != CurrentState) Show(state);
        float blend = 1 - Mathf.Exp(-12 * Time.deltaTime);
        bool approaching = state == State.Approaching;
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 3);
        float pulse = approaching ? 0.5f + 0.5f * Mathf.Sin(Time.time * 7) : state == State.Idle ? wave * 0.25f : 0;
        float burst = state == State.Respawned ? Mathf.Sin(Mathf.PI * (_transitionEnd - Time.time) / 0.7f) : 0;
        float light = state == State.Idle ? 0 : state == State.InventoryFull ? -0.2f : 1;
        if (_resource.IsDepleted) light = Mathf.Lerp(-0.55f, 0.45f, _resource.RespawnProgress);
        _brightness = Mathf.Lerp(_brightness, light, blend);
        _scale = Mathf.Lerp(_scale, state == State.Hover ? _hoverScale : 1, blend);
        _ground.Show(point, _brightness, pulse, burst, approaching);
        float lift = _agent == null ? 0 : Mathf.Clamp01(1 - Vector3.Distance(_agent.transform.position, point) / 4);
        Vector3 anchor = transform.position + Vector3.up * (_height + wave * 0.16f + lift * 1.4f);
        float scale = _scale + burst * 0.15f;
        if (_overlay != null)
        {
            _screenBadge.Prepare(view, anchor, scale, _hovered == this);
        }
        else
        {
            anchor = PositionBadge(view, anchor, blend, scale);
            _badge.FaceCamera(view, anchor, scale, 0, pulse);
            Vector3 screen = view.WorldToViewportPoint(_badge.transform.position);
            _priority = _hovered == this ? 3 : state == State.Idle ? 0 : state == State.Respawning ? 1 : 2;
            if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1)
            {
                _priority = -1;
                _canvas.enabled = false;
            }
            Vector2 size = new Vector2(222f / view.aspect, 110f) * (scale / 900f);
            _screenRect = new Rect((Vector2)screen - size * 0.5f, size);
        }

        RefreshGauge(blend, wave);
        if (Time.time >= _nextSpark && (state == State.Idle || state == State.Hover || state == State.Respawning))
        {
            bool inward = state == State.Respawning;
            Emit(1, inward ? RegenerationColor : _accent, inward);
            _nextSpark = Time.time + (state == State.Idle ? 0.25f : 0.09f);
        }
    }

    /// <summary> CDX : 줌을 바꿔도 노드와 표지 사이의 여백을 유지하고 등짐을 피한다 </summary>
    private Vector3 PositionBadge(Camera view, Vector3 anchor, float blend, float scale)
    {
        Vector3 position = view.WorldToViewportPoint(anchor);
        Vector3 node = view.WorldToViewportPoint(transform.position);
        if (node.z <= 0 || node.x < 0 || node.x > 1 || node.y < 0 || node.y > 1) return anchor;
        if (position.z <= view.nearClipPlane)
            position = new Vector3(node.x, 1, node.z);

        position.y = Mathf.Max(position.y, node.y + 0.065f);
        float lift = 0;
        float cargoX = 0;
        if (_cargo != null && _cargo.isActiveAndEnabled && _inventory.TotalQuantity > 0)
        {
            Vector3 top = view.WorldToViewportPoint(_cargo.TopPosition);
            cargoX = top.x;
            float distance = Mathf.Abs(top.x - position.x) * view.aspect;
            if (top.z > 0 && distance < 0.16f)
                lift = Mathf.Max(0, top.y - position.y + 0.025f);
        }
        _clearance = Mathf.Lerp(_clearance, lift, blend);
        position.y += _clearance;
        Rect combo = SaleComboFeedback.ReservedArea;
        float halfWidth = 111f * scale / (900f * view.aspect);
        // 판매 중에는 좌측 크레딧 정산 문구부터 중앙 콤보 패널까지 비워 둔다.
        if (combo.width > 0 && position.x - halfWidth < combo.xMax)
        {
            float ceiling = combo.yMin - 110f * scale / 900f;
            // 등짐 위로 올릴 공간이 없으면 노드가 있는 쪽으로 표지를 비킨다.
            if (lift > 0 && position.y > ceiling)
            {
                float gap = halfWidth + 0.03f / view.aspect;
                position.x = node.x >= 0.5f ? Mathf.Max(position.x, cargoX + gap) : Mathf.Min(position.x, cargoX - gap);
            }
            position.y = Mathf.Min(position.y, ceiling);
        }
        return _badge.FitGauge(view, position, scale);
    }

    private static readonly Color RegenerationColor = new Color(0.76f, 0.62f, 1f);

    private void RefreshGauge(float blend, float wave)
    {
        _flash = Mathf.MoveTowards(_flash, 0, Time.deltaTime * 4);
        if (CurrentState == State.Respawning)
        {
            _fill = _resource.RespawnProgress;
            int percent = Mathf.FloorToInt(_fill * 100);
            if (_percent != percent)
            {
                _percent = percent;
                _badge.SetQuantity($"{percent}%");
            }
            _badge.SetGauge(_fill, RegenerationColor, 0);
            return;
        }

        float ratio = (float)_stock / Mathf.Max(1, _resource.MaxAmount);
        _fill = Mathf.Lerp(_fill, ratio, blend);
        Color tint = ratio > 0.5f ? _accent : ratio > 0.2f ? new Color(1, 0.8f, 0.18f)
            : new Color(1, 0.43f, 0.12f, 0.65f + 0.35f * wave);
        _badge.SetGauge(_fill, tint, _flash);
    }

    private void InitializeParticles()
    {
        _particles = new GameObject("CrystalParticles").AddComponent<ParticleSystem>();
        _particles.transform.SetParent(_root, false);
        _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = _particles.main;
        main.playOnAwake = false;
        main.maxParticles = 48;
        var emission = _particles.emission;
        emission.enabled = false;
        var shape = _particles.shape;
        shape.enabled = false;
        var size = _particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
        _particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = _ground.GetComponent<SpriteRenderer>().sharedMaterial;
    }

    /// <summary> CDX : 하나의 입자 시스템으로 채집 파편과 재생 중 모이는 빛을 표현한다 </summary>
    private void Emit(int count, Color tint, bool inward)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 direction = Random.onUnitSphere;
            direction.y = Mathf.Abs(direction.y);
            bool ambient = count == 1;
            Vector3 offset = direction * (inward ? 1.5f : ambient ? 0.85f : 0.3f);
            var particle = new ParticleSystem.EmitParams
            {
                position = Vector3.up * 0.45f + offset,
                velocity = inward ? -offset / 0.8f : ambient ? Vector3.up * 0.6f : direction * Random.Range(1.4f, 3.2f),
                startLifetime = ambient ? 0.8f : 0.48f,
                startSize = Random.Range(0.09f, 0.18f),
                startColor = Color.Lerp(tint, Color.white, Random.value * 0.6f),
                rotation = 45
            };
            _particles.Emit(particle, 1);
        }
    }
}
