using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;

/// <summary> KMJ: 보상 상자에서 포물선으로 튀어나온 뒤 사령관에게 흡수되며 재화를 지급하는 드랍 오브젝트 </summary>
public class ExplorationCoinDrop : PoolObj
{
    #region ===== 인스펙터 설정 =====
    [Header("포물선 튕김 연출")]
    [SerializeField, Min(0.1f)] private float _popDuration = 0.45f;
    [SerializeField, Min(0.1f)] private float _popHeight = 1.4f;
    [SerializeField, Min(0.1f)] private float _spreadRadius = 1.3f;

    [Header("대기 및 흡수 연출")]
    [SerializeField, Min(0f)] private float _stayDuration = 0.35f;
    [SerializeField, Min(1f)] private float _magnetSpeed = 14f;
    [SerializeField, Min(0.05f)] private float _collectDistance = 0.35f;
    #endregion

    #region ===== 필드 =====
    private enum DropState
    {
        None,
        Popping,
        Staying,
        Magnetizing
    }

    private DropState _state = DropState.None;
    private Vector3 _startPos;
    private Vector3 _landPos;
    private float _elapsed;
    private Transform _targetTransform;
    private double _rewardAmount;
    private Action _onCollected;
    #endregion

    #region ===== 초기화 및 연출 시작 =====
    /// <summary> KMJ: 코인 튀어나옴 및 흡수 연출 시작 </summary>
    public void Play(Vector3 spawnPos, Transform collectorTarget, double rewardAmount, Action onCollected = null)
    {
        _startPos = spawnPos;
        transform.position = spawnPos;

        Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(_spreadRadius * 0.5f, _spreadRadius);
        _landPos = spawnPos + new Vector3(randomCircle.x, 0.15f, randomCircle.y);

        _targetTransform = collectorTarget;
        _rewardAmount = rewardAmount;
        _onCollected = onCollected;
        _elapsed = 0f;
        _state = DropState.Popping;
    }

    private void Update()
    {
        switch (_state)
        {
            case DropState.Popping:
                UpdatePopping(Time.deltaTime);
                break;

            case DropState.Staying:
                UpdateStaying(Time.deltaTime);
                break;

            case DropState.Magnetizing:
                UpdateMagnetizing(Time.deltaTime);
                break;
        }
    }
    #endregion

    #region ===== 상태별 이동 업데이트 =====
    private void UpdatePopping(float deltaTime)
    {
        _elapsed += deltaTime;
        float t = Mathf.Clamp01(_elapsed / _popDuration);

        Vector3 horizontal = Vector3.Lerp(_startPos, _landPos, t);
        float arc = Mathf.Sin(t * Mathf.PI) * _popHeight;
        transform.position = horizontal + Vector3.up * arc;
        transform.Rotate(Vector3.up, 360f * deltaTime, Space.World);

        if (t >= 1f)
        {
            transform.position = _landPos;
            _elapsed = 0f;
            _state = DropState.Staying;
        }
    }

    private void UpdateStaying(float deltaTime)
    {
        _elapsed += deltaTime;
        transform.Rotate(Vector3.up, 180f * deltaTime, Space.World);

        if (_elapsed >= _stayDuration)
        {
            _state = DropState.Magnetizing;
        }
    }

    private void UpdateMagnetizing(float deltaTime)
    {
        Vector3 destination = _targetTransform != null
            ? _targetTransform.position + Vector3.up * 1.0f
            : _landPos + Vector3.up * 1.5f;

        transform.position = Vector3.MoveTowards(transform.position, destination, _magnetSpeed * deltaTime);

        if ((transform.position - destination).sqrMagnitude <= _collectDistance * _collectDistance)
        {
            CompleteCollect();
        }
    }

    private void CompleteCollect()
    {
        _state = DropState.None;

        if (_rewardAmount > 0 && Managers.Currency != null)
        {
            Managers.Currency.Add(CurrencyType.Credit, _rewardAmount);
        }

        _onCollected?.Invoke();
        _onCollected = null;

        if (Managers.Pool != null)
        {
            Managers.Pool.Return(this);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
    #endregion
}
