using UnityEngine;

/// <summary> GYH : 징후와 폭풍인 구역을 색 안개로 덮는다 </summary>
public sealed class ZoneStormFog : MonoBehaviour
{
    private const float FadeSeconds = 1.5f;
    private const float WarningWeight = 0.45f;

    // 색 판 두 겹의 높이와 농도
    private const float LowHeight = -0.6f;
    private const float HighHeight = 7f;
    private const float LowAlpha = 0.28f;
    private const float HighAlpha = 0.12f;

    // 흘러가는 안개 덩어리
    private const float PuffHeight = 1.6f;
    private const float PuffAlpha = 0.5f;
    private const float PuffLifeMin = 6f;
    private const float PuffLifeMax = 9f;
    private const float PuffSizeMin = 7f;
    private const float PuffSizeMax = 13f;
    private const float PuffSpeedXMin = 1.2f;
    private const float PuffSpeedXMax = 2.4f;
    private const float PuffSpeedZMin = 0.3f;
    private const float PuffSpeedZMax = 0.9f;
    // 덩어리 하나가 맡는 넓이
    private const float PuffArea = 45f;
    private const int PuffCountMin = 30;
    private const int PuffCountMax = 200;

    private const float FlashSeconds = 0.3f;
    private const float FlashStrength = 0.35f;
    private const float FlashGapMin = 2.5f;
    private const float FlashGapMax = 6f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private static readonly Color WarningColor = new Color(1f, 0.62f, 0.1f);
    private static readonly Color StormColor = new Color(0.5f, 0.28f, 0.85f);
    private static readonly Color FlashColor = new Color(0.9f, 0.85f, 1f);

    private GameObject _view;
    private Material _lowMaterial;
    private Material _highMaterial;
    private Material _puffMaterial;
    private Color _color;
    private int _zoneId;
    private float _weight;
    private float _flash;
    private float _flashWait;

    /// <summary> GYH : 구역 안개 판과 같은 자리에 폭풍 안개를 만든다 </summary>
    public static void Create(ZoneFog fog)
    {
        MeshRenderer plate = fog.GetComponentInChildren<MeshRenderer>(true);

        if (plate == null || plate.sharedMaterial == null)
        {
            CPrint.Warning($"[ZoneStormFog] {fog.ZoneId}구역 안개 판이 없어 폭풍 안개를 만들지 않습니다.");
            return;
        }

        GameObject root = new GameObject($"StormFog_Zone{fog.ZoneId}");
        root.transform.SetParent(fog.transform, false);

        ParticleSystemRenderer puff = fog.GetComponentInChildren<ParticleSystemRenderer>(true);
        root.AddComponent<ZoneStormFog>().Initialize(fog.ZoneId, plate, puff != null ? puff.sharedMaterial : null);
    }

    private void Initialize(int zoneId, MeshRenderer plate, Material puffMaterial)
    {
        _zoneId = zoneId;
        _flashWait = Random.Range(FlashGapMin, FlashGapMax);

        // 켤 때마다 덩어리가 새로 도는 묶음
        _view = new GameObject("View");
        _view.transform.SetParent(transform, false);
        _view.SetActive(false);

        _lowMaterial = MakeLayer(plate, LowHeight);
        _highMaterial = MakeLayer(plate, HighHeight);

        if (puffMaterial != null)
        {
            MakePuffs(plate, puffMaterial);
        }
        else
        {
            CPrint.Warning($"[ZoneStormFog] {zoneId}구역 안개 입자 재질이 없어 덩어리 없이 만듭니다.");
        }
    }

    /// <summary> GYH : 구역 안개 판을 복제해 색 판을 만든다 </summary>
    private Material MakeLayer(MeshRenderer plate, float height)
    {
        Vector3 position = plate.transform.position + Vector3.up * height;
        MeshRenderer layer = Instantiate(plate, position, plate.transform.rotation, _view.transform);

        // 열린 구역은 원본 판이 꺼진 상태
        layer.enabled = true;
        return CopyMaterial(layer, plate.sharedMaterial, 1);
    }

    /// <summary> GYH : 구역 안을 흐르는 안개 덩어리를 만든다 </summary>
    private void MakePuffs(MeshRenderer plate, Material source)
    {
        // 판 배율의 x, y가 가로와 세로
        Vector3 size = plate.transform.lossyScale;
        int count = Mathf.Clamp(Mathf.RoundToInt(size.x * size.y / PuffArea), PuffCountMin, PuffCountMax);

        GameObject puffs = new GameObject("Puffs");
        puffs.transform.SetParent(_view.transform, false);
        puffs.transform.SetPositionAndRotation(plate.transform.position + Vector3.up * PuffHeight, plate.transform.rotation);

        ParticleSystem particle = puffs.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particle.main;
        main.prewarm = true;
        main.maxParticles = count;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(PuffLifeMin, PuffLifeMax);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(PuffSizeMin, PuffSizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        // 평균 수명 동안 count개 유지
        ParticleSystem.EmissionModule emission = particle.emission;
        emission.rateOverTime = count / ((PuffLifeMin + PuffLifeMax) * 0.5f);

        // 누운 판이라 로컬 z가 두께
        ParticleSystem.ShapeModule shape = particle.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(size.x, size.y, 1.5f);

        // 세 축 모두 같은 범위 꼴
        ParticleSystem.VelocityOverLifetimeModule velocity = particle.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(PuffSpeedXMin, PuffSpeedXMax);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(PuffSpeedZMin, PuffSpeedZMax);

        Gradient fade = new Gradient();
        fade.alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) };

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particle.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = fade;

        _puffMaterial = CopyMaterial(puffs.GetComponent<ParticleSystemRenderer>(), source, 2);
    }

    /// <summary> GYH : 구역 안개 위에 그려질 재질을 복사해 입힌다 </summary>
    private static Material CopyMaterial(Renderer renderer, Material source, int queueOffset)
    {
        Material material = new Material(source);
        material.renderQueue = source.renderQueue + queueOffset;

        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return material;
    }

    private void Update()
    {
        FogStormState state = Managers.Exploration.FogStorm.GetState(_zoneId);
        float target = 0f;

        // 걷히는 동안 마지막 색 유지
        if (state == FogStormState.Active)
        {
            target = 1f;
            _color = StormColor;
        }
        else if (state == FogStormState.Warning)
        {
            target = WarningWeight;
            _color = WarningColor;
        }

        if (_weight <= 0f && target <= 0f)
        {
            return;
        }

        _weight = Mathf.MoveTowards(_weight, target, Time.deltaTime / FadeSeconds);
        UpdateFlash(state == FogStormState.Active);
        Apply();
    }

    /// <summary> GYH : 폭풍 중에 가끔 번쩍이게 한다 </summary>
    private void UpdateFlash(bool isStorm)
    {
        _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime / FlashSeconds);

        if (!isStorm)
        {
            return;
        }

        _flashWait -= Time.deltaTime;

        if (_flashWait <= 0f)
        {
            _flash = 1f;
            _flashWait = Random.Range(FlashGapMin, FlashGapMax);
        }
    }

    private void Apply()
    {
        bool isShown = _weight > 0f;

        if (_view.activeSelf != isShown)
        {
            _view.SetActive(isShown);
        }

        if (!isShown)
        {
            return;
        }

        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 1.7f);
        Color color = Color.Lerp(_color, FlashColor, _flash * FlashStrength);

        if (_puffMaterial != null)
        {
            color.a = _weight * PuffAlpha;
            _puffMaterial.SetColor(BaseColorId, color);
        }

        color.a = _weight * LowAlpha * pulse;
        _lowMaterial.SetColor(BaseColorId, color);

        color.a = _weight * HighAlpha * (1f + _flash * FlashStrength);
        _highMaterial.SetColor(BaseColorId, color);
    }

    private void OnDestroy()
    {
        Destroy(_lowMaterial);
        Destroy(_highMaterial);
        Destroy(_puffMaterial);
    }
}
