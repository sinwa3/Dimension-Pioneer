using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary> CDX : 이동 경로와 실제 판매 결과에 따라 판매대 표지와 이펙트를 갱신한다 </summary>
[DefaultExecutionOrder(110)]
[RequireComponent(typeof(InventorySaleStand), typeof(PlayerMoveTarget), typeof(BoxCollider))]
[DisallowMultipleComponent]
public sealed class SaleStandVisual : MonoBehaviour
{
    public enum State { Idle, Hover, Approaching, Selling, Completed, Empty }

    [SerializeField] private Sprite _creditIcon;
    [SerializeField] private StorageChestVisual _nearbyStorage;
    [SerializeField, Min(0.1f)] private float _ringRadius = 1.55f;
    [SerializeField, Min(0)] private float _floatHeight = 0.15f;
    [SerializeField, Min(0.1f)] private float _period = 1.5f;
    [SerializeField, Min(1)] private float _hoverScale = 1.2f;
    [SerializeField, Min(0.1f)] private float _completionDuration = 0.6f;

    private InventorySaleStand _stand;
    private PlayerMoveTarget _target;
    private BoxCollider _box;
    private NavMeshAgent _player;
    private Transform _root;
    private GroundIndicator _ground;
    private WorldInteractionIndicator _badge;
    private ParticleSystem _sparks;
    private SpriteRenderer _comboWave;
    private float _waveStart;
    private float _scale = 1;
    private float _emphasis;
    private float _finishedAt = float.NegativeInfinity;
    private bool _trading;
    private bool _wasHere;
    private float _emptyUntil;
    private float _approachUntil;

    public State CurrentState { get; private set; }

    private void Awake()
    {
        _stand = GetComponent<InventorySaleStand>();
        _target = GetComponent<PlayerMoveTarget>();
        _box = GetComponent<BoxCollider>();
        Color gold = new Color(1, 0.78f, 0.22f);
        _root = new GameObject("SaleStandVisual").transform;
        _root.SetParent(transform, true);
        _root.position = transform.position + Vector3.up * 0.025f;
        _ground = new GameObject("GroundRing").AddComponent<GroundIndicator>();
        _ground.transform.SetParent(_root, false);
        _ground.Initialize(_ringRadius, gold);
        _badge = new GameObject("Billboard", typeof(RectTransform)).AddComponent<WorldInteractionIndicator>();
        _badge.transform.SetParent(_root, false);
        _badge.Initialize(_creditIcon, gold);
        InitializeParticles(gold);
    }

    private void InitializeParticles(Color gold)
    {
        _sparks = new GameObject("SaleParticle").AddComponent<ParticleSystem>();
        _sparks.transform.SetParent(_root, false);
        _sparks.transform.position = _box.bounds.center + Vector3.up * _box.bounds.extents.y;
        _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var emission = _sparks.emission;
        emission.enabled = false;
        var main = _sparks.main;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.17f);
        main.startRotation = Mathf.PI * 0.25f;
        main.startColor = gold;
        var shape = _sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.radius = 0.34f;
        shape.angle = 40;
        shape.rotation = new Vector3(-90, 0, 0);
        var size = _sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
        _sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = _ground.GetComponent<SpriteRenderer>().sharedMaterial;
    }

    private void OnEnable()
    {
        _root.gameObject.SetActive(true);
        _stand.OnSaleCompleted += OnSold;
        Show(State.Idle);
    }

    private void OnDisable()
    {
        _stand.OnSaleCompleted -= OnSold;
        _root.gameObject.SetActive(false);
        _trading = _wasHere = false;
        _approachUntil = _emptyUntil = 0;
        _finishedAt = float.NegativeInfinity;
    }

    private void Start()
    {
        var player = GameObject.FindGameObjectWithTag(TagKey.Player);
        if (player != null) _player = player.GetComponent<NavMeshAgent>();
    }

    public void Burst(SaleComboData tier)
    {
        if (!isActiveAndEnabled || _sparks == null) return;
        if (_comboWave == null)
        {
            _comboWave = new GameObject("Combo Wave").AddComponent<SpriteRenderer>();
            _comboWave.transform.SetParent(_root, false);
            _comboWave.transform.rotation = _ground.transform.rotation;
            _comboWave.sprite = _ground.GetComponent<SpriteRenderer>().sprite;
        }
        _waveStart = Time.unscaledTime;
        _comboWave.color = tier.Tint;
        _comboWave.enabled = true;
        if (!_sparks.isPlaying) _sparks.Play();
        var burst = new ParticleSystem.EmitParams { startColor = tier.Tint, startSize = 0.18f + tier.Burst * 0.03f };
        _sparks.Emit(burst, 6 * tier.Burst);
    }

    private void OnSold(PlayerInventory seller, IReadOnlyDictionary<string, long> quantities)
    {
        _trading = seller.TotalQuantity > 0;
        _finishedAt = _trading ? float.NegativeInfinity : Time.time;
        _emptyUntil = 0;
        if (!_sparks.isPlaying) _sparks.Play();
        _sparks.Emit(_trading ? 2 : 12);
    }

    private bool IsHovered()
    {
        InputManager input = Managers.Input;
        return input != null && input.CanReceivePlayer && Time.timeScale > 0
            && input.TryRaycast(Physics.DefaultRaycastLayers, out RaycastHit hit)
            && hit.collider == _box && !input.IsPointerOverUI;
    }

    private State ResolveState(Vector3 point)
    {
        PlayerInventory seller = _stand.ReadySeller;
        if (seller != null)
        {
            _approachUntil = 0;
            if (!_wasHere && seller.TotalQuantity == 0 && float.IsNegativeInfinity(_finishedAt))
                _emptyUntil = Time.time + 1.5f;
            _wasHere = true;
            if (seller.TotalQuantity > 0) return _trading ? State.Selling : State.Approaching;
            if (Time.time - _finishedAt < _completionDuration) return State.Completed;
            if (Time.time < _emptyUntil) return State.Empty;
        }
        else
        {
            _wasHere = _trading = false;
            _finishedAt = float.NegativeInfinity;
            _emptyUntil = 0;
            if (_player != null && _player.isActiveAndEnabled && _player.isOnNavMesh && !_player.isStopped)
            {
                // 경로가 먼저 끝나고 다음 물리 프레임에 정지 판정이 들어오는 경우를 연결한다.
                if (_player.hasPath && (_player.destination - point).sqrMagnitude < 0.09f)
                {
                    _approachUntil = Time.time + 0.12f;
                    return State.Approaching;
                }
                if (!_player.hasPath && Time.time < _approachUntil &&
                    (_player.transform.position - point).sqrMagnitude < 0.09f) return State.Approaching;
            }
        }

        return IsHovered() ? State.Hover : State.Idle;
    }

    private void Show(State state)
    {
        CurrentState = state;
        string title = state switch
        {
            State.Hover => "우클릭 판매",
            State.Approaching => "판매대 이동 중",
            State.Selling => "판매 중",
            State.Completed => "판매 완료",
            State.Empty => "판매할 물품 없음",
            _ => "판매"
        };
        _badge.SetLabel(title, state == State.Completed, state == State.Empty);
    }

    private void LateUpdate()
    {
        Camera view = Camera.main;
        if (view == null || !_target.TryGetApproachPosition(out Vector3 point)) return;
        State state = ResolveState(point);
        if (state != CurrentState) Show(state);
        float blend = 1 - Mathf.Exp(-14 * Time.deltaTime);
        bool approaching = state == State.Approaching;
        float pulse = approaching ? 0.5f + 0.5f * Mathf.Sin(Time.time * 7) : 0;
        float progress = state == State.Completed ? Mathf.Clamp01((Time.time - _finishedAt) / _completionDuration) : 0;
        float bounce = Mathf.Sin(progress * Mathf.PI);
        float spin = state == State.Selling ? 0.75f * Mathf.Pow(Mathf.Sin(Time.time * 6), 2) : 0;
        _scale = Mathf.Lerp(_scale, state == State.Hover ? _hoverScale : 1, blend);
        _emphasis = Mathf.Lerp(_emphasis, state == State.Empty ? -0.35f : state == State.Idle ? 0 : 1, blend);
        _ground.Show(point, _emphasis, pulse, bounce, approaching);
        if (_comboWave != null && _comboWave.enabled)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _waveStart) / 0.48f);
            _comboWave.transform.localScale = Vector3.one * (_ringRadius * (2 + 2 * t));
            var tint = _comboWave.color;
            tint.a = 1 - t;
            _comboWave.color = tint;
            _comboWave.enabled = t < 1;
        }
        Vector3 anchor = _box.bounds.center;
        float lift = _player == null ? 0 : Mathf.Clamp01(1 - Vector3.Distance(_player.transform.position, point) / 4f);
        anchor.y = _box.bounds.max.y + 0.1f + 1.35f * lift
            + _floatHeight * (1 + Mathf.Sin(Time.time * 2 * Mathf.PI / _period));
        _badge.FaceCamera(view, anchor, _scale + 0.2f * bounce, spin, pulse);
        if (_nearbyStorage != null && _nearbyStorage.isActiveAndEnabled)
            _badge.LiftAbove(view, _nearbyStorage.Badge);
    }
}
