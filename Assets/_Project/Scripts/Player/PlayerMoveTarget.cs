using UnityEngine;

/// <summary> CDX : 노드와 시설을 클릭했을 때 사령관이 설 자리를 제공한다 </summary>
[DisallowMultipleComponent]
public sealed class PlayerMoveTarget : MonoBehaviour
{
    private const string ApproachPointName = "ApproachPoint";
    private Transform _approachPoint;

    /// <summary> CDX : 시설 바로 아래의 접근 지점을 캐싱한다 </summary>
    private void Awake()
    {
        InitializeApproachPoint();
    }

    /// <summary> CDX : 접근 지점이 배치되었는지 확인한다 </summary>
    private void InitializeApproachPoint()
    {
        _approachPoint = transform.Find(ApproachPointName);
        if (_approachPoint == null)
        {
            CPrint.Error($"[PlayerMoveTarget] {name}에 {ApproachPointName} 자식이 없습니다.");
        }
    }

    /// <summary> CDX : 사용 가능한 시설 접근 지점의 월드 좌표를 반환한다 </summary>
    public bool TryGetApproachPosition(out Vector3 position)
    {
        position = default;
        if (!isActiveAndEnabled || _approachPoint == null)
        {
            return false;
        }

        position = _approachPoint.position;
        return true;
    }
}
