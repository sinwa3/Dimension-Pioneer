using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoreMove : MonoBehaviour
{
    #region 인스펙터
    [SerializeField, Min(0f)] private float _height = 0.3f;
    [SerializeField, Min(0f)] private float _speed = 0.5f;

    #endregion

    // 내부 변수
    Vector3 _startPosition;
    float elapsed;

    void Start()
    {
        _startPosition = transform.localPosition;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float offset = Mathf.PingPong(elapsed * _speed, _height);
        transform.localPosition = _startPosition + Vector3.up * offset;
    }
}
