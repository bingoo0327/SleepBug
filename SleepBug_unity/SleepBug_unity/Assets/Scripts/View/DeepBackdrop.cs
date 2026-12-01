using UnityEngine;

public class DeepBackdrop : MonoBehaviour
{
    DepthZoneSystem _zones;
    Material _mat;
    Transform _quad;
    float _wonderUntil;
    const float LocalZ = 16f;

    [Header("径向光斑")]
    [Tooltip("亮斑中心 UV（Y 略偏上）")]
    public Vector2 glowCenterUv = new Vector2(0.5f, 0.55f);

    [Tooltip("越大亮斑越收、边缘越暗")]
    [Range(1f, 12f)]
    public float falloff = 5f;

    [Tooltip("竖屏横向压缩，亮斑更圆")]
    [Range(0.5f, 2.5f)]
    public float stretchY = 1.5f;

    [Header("颗粒噪点")]
    [Tooltip("0=关闭。材质参考默认 0.01")]
    [Range(0f, 0.15f)]
    public float grainStrength = 0.01f;

    [Tooltip("越大颗粒越细。材质参考默认 500")]
    [Range(40f, 800f)]
    public float grainScale = 500f;

    [Tooltip("漂移速度，0=静止颗粒")]
    [Range(0f, 0.3f)]
    public float grainSpeed = 0.1f;

    [Tooltip("颗粒轻闪速度，0=不闪")]
    [Range(0f, 6f)]
    public float grainFlicker = 2.2f;

    public void Bind(DepthZoneSystem zones, Transform jelly)
    {
        _zones = zones;
        _mat = SleepBugShaders.DeepBackdrop();
        if (_mat == null) return;

        var go = SleepBugPrims.Quad("DeepBackdrop", _mat);
        _quad = go.transform;

        var cam = Camera.main;
        if (cam != null)
            _quad.SetParent(cam.transform, false);

        _quad.localRotation = Quaternion.identity;
        _quad.localPosition = new Vector3(0f, 0f, LocalZ);
        FitToCamera();
        ApplyColors();
    }

    void LateUpdate()
    {
        FitToCamera();
        ApplyColors();
    }

    void FitToCamera()
    {
        if (_quad == null) return;
        var cam = Camera.main;
        if (cam == null) return;

        float dist = Mathf.Abs(LocalZ);
        float halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist;
        float halfW = halfH * cam.aspect;
        // 略大于视野，避免边缘漏底色；不再用 42×28 超大面
        _quad.localScale = new Vector3(halfW * 2.08f, halfH * 2.08f, 1f);
        _quad.localPosition = new Vector3(0f, 0f, LocalZ);
    }

    void ApplyColors()
    {
        if (_mat == null) return;

        var fog = Camera.main != null ? Camera.main.backgroundColor : RenderSettings.fogColor;
        float depth01 = 0f;
        if (_zones != null)
            depth01 = Mathf.Clamp01(_zones.CurrentIndex / 6f);

        // 只做中间径向亮斑；屏幕 UV 保证整屏能看到边缘变暗
        var abyssEdge = new Color(0.008f, 0.03f, 0.06f, 1f);
        var abyssCenter = new Color(0.08f, 0.22f, 0.36f, 1f);
        var surfaceEdge = new Color(0.03f, 0.12f, 0.20f, 1f);
        var surfaceCenter = new Color(0.16f, 0.40f, 0.52f, 1f);

        var edge = Color.Lerp(abyssEdge, surfaceEdge, depth01);
        edge = Color.Lerp(edge, fog * 0.5f, 0.3f);
        var centerFloor = Color.Lerp(abyssCenter, surfaceCenter, depth01);
        var center = Color.Lerp(fog, centerFloor, 0.75f) * Mathf.Lerp(1.4f, 1.2f, depth01);
        center = new Color(
            Mathf.Max(center.r, centerFloor.r * 0.9f),
            Mathf.Max(center.g, centerFloor.g * 0.9f),
            Mathf.Max(center.b, centerFloor.b * 0.9f),
            1f);

        edge.a = 1f;
        center.a = 1f;

        // 水面奇迹：短暂提亮中心，不加重粒子
        if (Time.unscaledTime < _wonderUntil)
        {
            float u = Mathf.Clamp01((_wonderUntil - Time.unscaledTime) / 2.5f);
            var gold = new Color(0.55f, 0.72f, 0.55f, 1f);
            center = Color.Lerp(center, gold, 0.55f * u);
            edge = Color.Lerp(edge, new Color(0.12f, 0.28f, 0.32f, 1f), 0.35f * u);
        }

        _mat.SetColor("_EdgeColor", edge);
        _mat.SetColor("_CenterColor", center);
        _mat.SetVector("_Center", new Vector4(glowCenterUv.x, glowCenterUv.y, 0f, 0f));
        _mat.SetFloat("_Falloff", falloff);
        _mat.SetFloat("_StretchY", stretchY);
        if (_mat.HasProperty("_NoiseStrength"))
            _mat.SetFloat("_NoiseStrength", grainStrength);
        if (_mat.HasProperty("_NoiseScale"))
            _mat.SetFloat("_NoiseScale", grainScale);
        if (_mat.HasProperty("_NoiseSpeed"))
            _mat.SetFloat("_NoiseSpeed", grainSpeed);
        if (_mat.HasProperty("_FlickerSpeed"))
            _mat.SetFloat("_FlickerSpeed", grainFlicker);
    }

    /// <summary>通关时背景短暂发亮。</summary>
    public void PulseWonder(float seconds)
    {
        _wonderUntil = Time.unscaledTime + Mathf.Max(0.5f, seconds);
    }

    void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
    }
}
