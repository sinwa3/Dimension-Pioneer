using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary> KMJ: 자원 노드 채집 및 고갈/재생 연출 수치 데이터 </summary>
[CreateAssetMenu(fileName = "NodeVisualSO", menuName = "DimensionPioneer/Node/NodeVisualSO")]
public class NodeVisualSO : ScriptableObject
{
	#region ==== 인스펙터 설정 ====
	[Header("고갈 및 재생 스케일 연출")]
	[SerializeField] private float _depletedScaleRatio = 0.25f;
	[SerializeField] private float _scaleTransitionDuration = 0.3f;

	[Header("채집 타격 흔들림 연출")]
	[SerializeField] private float _shakeDuration = 0.15f;
	[SerializeField] private float _shakeStrength = 0.12f;
	#endregion

	#region ==== 프로퍼티 ====
	public float DepletedScaleRatio => _depletedScaleRatio;
	public float ScaleTransitionDuration => _scaleTransitionDuration;
	public float ShakeDuration => _shakeDuration;
	public float ShakeStrength => _shakeStrength;
	#endregion
}
