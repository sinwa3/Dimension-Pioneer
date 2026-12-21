using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(LineRenderer))]
[AddComponentMenu("Dimension Pioneer/Storm Lightning")]
public sealed class StormLightning : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float _flashInterval = 4.5f;
    [SerializeField, Min(0.01f)] private float _flashDuration = 0.1f;

    [SerializeField, Min(0.01f)] private float _width = 0.38f;

    private LineRenderer _line;

    private void Reset()
    {
        LineRenderer line = GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = false;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.widthMultiplier = _width;
        line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.35f);
        line.startColor = new Color(0.94f, 0.88f, 1f);
        line.endColor = new Color(0.68f, 0.44f, 1f, 0.75f);
        line.enabled = true;

        // The last point is the local origin so the object can be placed at the mist impact point.
        Vector3[] positions =
        {
            new Vector3(2.65f, 5.75f, 1.20f),
            new Vector3(1.98f, 4.86f, 0.89f),
            new Vector3(2.17f, 4.16f, 0.80f),
            new Vector3(1.14f, 3.14f, 0.65f),
            new Vector3(1.33f, 2.32f, 0.51f),
            new Vector3(0.49f, 1.15f, 0.19f),
            Vector3.zero
        };

        line.positionCount = positions.Length;
        line.SetPositions(positions);
    }

    private void OnEnable()
    {
        _line = GetComponent<LineRenderer>();
        _line.widthMultiplier = _width;
        _line.enabled = false;
        StartCoroutine(FlashRepeatedly());
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        if (_line != null)
        {
            _line.enabled = false;
        }
    }

    private IEnumerator FlashRepeatedly()
    {
        var waitBetweenFlashes = new WaitForSeconds(Mathf.Max(0.1f, _flashInterval - _flashDuration));
        var waitWhileVisible = new WaitForSeconds(Mathf.Max(0.01f, _flashDuration));

        while (true)
        {
            yield return waitBetweenFlashes;
            _line.enabled = true;
            yield return waitWhileVisible;
            _line.enabled = false;
        }
    }
}
