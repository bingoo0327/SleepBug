using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DepthZoneSystem : MonoBehaviour
{
    public struct Zone
    {
        public string Name;
        public string Desc;
        public float MinDepth;
        public float MaxDepth;
        public Color Fog;
        public float FogDensity;
        public float Ambient;
        public float GodRay;
        public float Snow;
        public int Plankton;
        public float Bloom;
    }

    public static readonly Zone[] Zones =
    {
        new Zone { Name = "无光深渊", Desc = "黑暗温柔地裹住你", MinDepth = -90000, MaxDepth = -75000, Fog = Hex(0x020B18), FogDensity = 0.055f, Ambient = 0.08f, GodRay = 0f, Snow = 0.75f, Plankton = 0, Bloom = 1.8f },
        new Zone { Name = "午夜带", Desc = "远处亮起一点微光", MinDepth = -75000, MaxDepth = -60000, Fog = Hex(0x03111E), FogDensity = 0.048f, Ambient = 0.12f, GodRay = 0f, Snow = 0.85f, Plankton = 30, Bloom = 1.6f },
        new Zone { Name = "暗流带", Desc = "水流轻轻托着你", MinDepth = -60000, MaxDepth = -45000, Fog = Hex(0x041824), FogDensity = 0.040f, Ambient = 0.22f, GodRay = 0f, Snow = 1.0f, Plankton = 45, Bloom = 1.4f },
        new Zone { Name = "暮光带", Desc = "第一缕光落了下来", MinDepth = -45000, MaxDepth = -30000, Fog = Hex(0x072539), FogDensity = 0.032f, Ambient = 0.35f, GodRay = 0.6f, Snow = 1.0f, Plankton = 60, Bloom = 1.2f },
        new Zone { Name = "晨光带", Desc = "海水渐渐变浅了", MinDepth = -30000, MaxDepth = -15000, Fog = Hex(0x0B3C52), FogDensity = 0.024f, Ambient = 0.55f, GodRay = 0.9f, Snow = 0.9f, Plankton = 50, Bloom = 1.0f },
        new Zone { Name = "阳光带", Desc = "阳光在头顶轻轻晃", MinDepth = -15000, MaxDepth = -5000, Fog = Hex(0x0F5B70), FogDensity = 0.016f, Ambient = 0.80f, GodRay = 1.0f, Snow = 0.7f, Plankton = 35, Bloom = 0.8f },
        new Zone { Name = "水面", Desc = "你浮到了光里", MinDepth = -5000, MaxDepth = 0, Fog = Hex(0x1A869E), FogDensity = 0.008f, Ambient = 1.00f, GodRay = 1.0f, Snow = 0.5f, Plankton = 20, Bloom = 0.6f },
    };

    const float BlendMeters = 3000f;

    DriftSystem _drift;
    Volume _volume;
    Bloom _bloom;
    Light _sun;
    int _zoneIndex = -1;

    /// <summary>
    /// 深度表 Bloom 偏强（1.8→0.6），乘此系数落到移动端友好的约 0.7→0.25。
    /// 编辑器/真机都走同一套；微信若后处理失效，仍靠 JellyGel 自发光。
    /// </summary>
    const float BloomIntensityScale = 0.4f;
    const float BloomThreshold = 0.72f;
    const float BloomThresholdWebGL = 0.58f; // 半透明凝胶 HDR 贡献偏弱，包体略降阈值
    const float BloomScatter = 0.6f;

    public Zone Current { get; private set; }
    public static DepthZoneSystem Instance { get; private set; }
    public int CurrentIndex => _zoneIndex;
    public float GodRayStrength { get; private set; }
    public float SnowMul { get; private set; }
    public int NextZoneIndex { get; private set; }
    public float MetersToNext { get; private set; }
    public float ProgressToNext { get; private set; }

    /// <summary>换深度带时触发（开局首次定位不触发）。</summary>
    public event System.Action<Zone> ZoneChanged;

    public void Bind(DriftSystem drift)
    {
        Instance = this;
        _drift = drift;
        _sun = Object.FindObjectOfType<Light>();
        var vol = Object.FindObjectOfType<Volume>();
        if (vol != null)
        {
            _volume = vol;
            vol.enabled = true;
            var profile = vol.profile;
            if (profile != null && profile.TryGet(out _bloom))
            {
                _bloom.active = true;
                _bloom.threshold.Override(EffectiveBloomThreshold());
                _bloom.scatter.Override(BloomScatter);
                _bloom.highQualityFiltering.Override(false);
                // 少迭代：移动端/微信更稳（maxIterations 范围 2~8）
                _bloom.maxIterations.Override(4);
                _bloom.intensity.Override(Zones[0].Bloom * BloomIntensityScale);
            }
            // 暗角保持关：深海雾已够压边，再叠 Vignette 易脏
            if (profile != null && profile.TryGet<Vignette>(out var vig))
            {
                vig.active = false;
                vig.intensity.Override(0f);
            }
        }
        if (Camera.main != null)
        {
            var urpCam = Camera.main.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam != null) urpCam.renderPostProcessing = true;
        }
        Apply(_drift.Depth);
        _drift.DepthChanged += Apply;
    }

    void OnDestroy()
    {
        if (_drift != null) _drift.DepthChanged -= Apply;
        if (Instance == this) Instance = null;
    }

    void Apply(float depth)
    {
        Locate(depth, out int a, out int b, out float t);
        t = Mathf.SmoothStep(0f, 1f, t);
        var za = Zones[a];
        var zb = Zones[b];
        Current = za;
        if (a != _zoneIndex)
        {
            int prev = _zoneIndex;
            _zoneIndex = a;
            // 只在上浮进入新带时提示；水面循环回深渊不弹
            if (prev >= 0 && a > prev)
                ZoneChanged?.Invoke(za);
        }
        NextZoneIndex = Mathf.Min(Zones.Length - 1, a + 1);
        var nextMax = Zones[a].MaxDepth;
        MetersToNext = Mathf.Max(0f, nextMax - depth);
        var span = Mathf.Max(1f, za.MaxDepth - za.MinDepth);
        ProgressToNext = 1f - Mathf.Clamp01(MetersToNext / span);

        var fog = Color.Lerp(za.Fog, zb.Fog, t);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = Mathf.Lerp(za.FogDensity, zb.FogDensity, t);
        RenderSettings.ambientLight = fog * Mathf.Lerp(za.Ambient, zb.Ambient, t) * 4f;
        RenderSettings.ambientIntensity = Mathf.Lerp(za.Ambient, zb.Ambient, t);

        if (Camera.main != null)
            Camera.main.backgroundColor = fog;

        if (_sun != null)
        {
            _sun.color = Color.Lerp(new Color(0.25f, 0.4f, 0.55f), new Color(0.65f, 0.82f, 0.95f), Mathf.Lerp(za.Ambient, zb.Ambient, t));
            _sun.intensity = Mathf.Lerp(0.15f, 0.9f, Mathf.Lerp(za.Ambient, zb.Ambient, t));
        }

        GodRayStrength = Mathf.Lerp(za.GodRay, zb.GodRay, t);
        SnowMul = Mathf.Lerp(za.Snow, zb.Snow, t);

        if (_bloom != null)
        {
            float bloom = Mathf.Lerp(za.Bloom, zb.Bloom, t) * BloomIntensityScale;
            _bloom.active = true;
            _bloom.threshold.Override(EffectiveBloomThreshold());
            _bloom.intensity.Override(bloom);
        }
        if (_volume != null && !_volume.enabled)
            _volume.enabled = true;

        // 包体里偶发相机后处理被关：每帧深度更新时再钉一次
        if (Camera.main != null)
        {
            var urpCam = Camera.main.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam != null && !urpCam.renderPostProcessing)
                urpCam.renderPostProcessing = true;
        }
    }

    static float EffectiveBloomThreshold()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return BloomThresholdWebGL;
#else
        return BloomThreshold;
#endif
    }

    /// <summary>调试：静默同步当前带索引，避免跳带时重复/漏弹里程碑。</summary>
    public void DebugSetZoneIndex(int index)
    {
        _zoneIndex = Mathf.Clamp(index, -1, Zones.Length - 1);
    }

    public static void Locate(float depth, out int a, out int b, out float t)
    {
        a = Zones.Length - 1;
        for (int i = 0; i < Zones.Length; i++)
        {
            bool last = i == Zones.Length - 1;
            if (depth >= Zones[i].MinDepth && (last || depth < Zones[i].MaxDepth))
            {
                a = i;
                break;
            }
        }
        b = Mathf.Min(Zones.Length - 1, a + 1);
        float edge = Zones[a].MaxDepth;
        t = 0f;
        if (b != a)
        {
            float start = edge - BlendMeters;
            t = Mathf.InverseLerp(start, edge, depth);
        }
    }

    static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
