using UnityEngine;

[DefaultExecutionOrder(100)]
public class MarineSnow : MonoBehaviour
{
    ParticleSystem _ps;
    ParticleSystem _wake;
    Transform _follow;
    DepthZoneSystem _zones;
    Material _mat;
    ParticleSystem.Particle[] _wakeBuf;
    bool _rising;
    bool _holdEmit;
    bool _suppressRiseTrail;
    float _trailAcc;
    const float BaseRate = 4.9f;
    const int WakeBurst = 8;
    const float SnowLocalZ = 6f;

    public void Bind(Transform follow, DepthZoneSystem zones)
    {
        _follow = follow;
        _zones = zones;
        if (_ps != null)
        {
            Destroy(_ps.gameObject);
            _ps = null;
        }
        var go = new GameObject("MarineSnow");
        // 挂相机：从屏幕顶部落下，不跟着水母跑
        var cam = Camera.main;
        if (cam != null)
            go.transform.SetParent(cam.transform, false);
        else if (_follow != null)
            go.transform.SetParent(_follow, false);

        go.transform.localRotation = Quaternion.identity;
        _ps = go.AddComponent<ParticleSystem>();
        _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = _ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 10f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
        main.startSpeed = 0.01f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.82f, 0.95f, 1f, 0.85f),
            new Color(1f, 1f, 1f, 1f));
        main.maxParticles = 34;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.gravityModifier = 0.004f;

        var em = _ps.emission;
        em.rateOverTime = BaseRate;

        // 顶部扁盒：宽度约屏宽 1/3，居中（对齐光柱红圈）
        var sh = _ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(1.8f, 0.35f, 1.6f);
        sh.position = Vector3.zero;

        var vol = _ps.velocityOverLifetime;
        vol.enabled = true;
        vol.space = ParticleSystemSimulationSpace.Local;
        // 横向漂移收小，尽量落在光柱红圈走廊里
        vol.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
        vol.y = new ParticleSystem.MinMaxCurve(-0.14f, -0.045f);
        vol.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);

        var noise = _ps.noise;
        noise.enabled = true;
        noise.strength = 0.12f;
        noise.frequency = 0.18f;
        noise.scrollSpeed = 0.06f;
        noise.damping = true;
        noise.octaveCount = 2;
        noise.octaveMultiplier = 0.4f;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        var col = _ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.7f, 0.9f, 1f), 0f),
                new GradientColorKey(Color.white, 0.45f),
                new GradientColorKey(new Color(0.55f, 0.82f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.1f),
                new GradientAlphaKey(0.7f, 0.55f),
                new GradientAlphaKey(0.1f, 1f)
            });
        col.color = g;

        var size = _ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.75f, 1f, 1.15f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        ApplySnowLook(r);
        r.sortingFudge = 2f;

        PlaceTopEmitter();
        BuildWake();
        _ps.Play();
    }

    void PlaceTopEmitter()
    {
        if (_ps == null) return;
        var cam = Camera.main;
        if (cam == null)
        {
            _ps.transform.localPosition = new Vector3(0f, 4.2f, SnowLocalZ);
            return;
        }

        float dist = SnowLocalZ;
        float halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist;
        float halfW = halfH * cam.aspect;
        // 红圈走廊：约屏宽 1/3、居中、屏外上方生成
        var sh = _ps.shape;
        sh.scale = new Vector3(halfW * 0.7f, 0.35f, 1.6f);
        _ps.transform.localPosition = new Vector3(0f, halfH * 1.45f, dist);
        _ps.transform.localRotation = Quaternion.identity;
    }

    void BuildWake()
    {
        if (_wake != null)
        {
            Destroy(_wake.gameObject);
            _wake = null;
        }

        var go = new GameObject("ClickWakeSnow");
        _wake = go.AddComponent<ParticleSystem>();
        _wakeBuf = new ParticleSystem.Particle[28];
        _wake.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = _wake.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.028f, 0.07f);
        main.startColor = new Color(0.85f, 0.96f, 1f, 0.95f);
        main.maxParticles = 96;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.gravityModifier = 0.004f;

        var em = _wake.emission;
        em.rateOverTime = 0f;
        em.enabled = true;

        var sh = _wake.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.42f;

        var vol = _wake.velocityOverLifetime;
        vol.enabled = true;
        vol.space = ParticleSystemSimulationSpace.World;
        vol.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        vol.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.02f);
        vol.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);

        var noise = _wake.noise;
        noise.enabled = true;
        noise.strength = 0.12f;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.1f;
        noise.damping = true;
        noise.octaveCount = 1;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        var col = _wake.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.88f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        ApplySnowLook(r);
        r.sortingFudge = 1f;
        _wake.Play();
    }

    public void BurstAround(Vector3 worldPos)
    {
        if (_wake == null) return;
        _wake.transform.position = worldPos;
        if (!_wake.isPlaying) _wake.Play();
        _wake.Emit(WakeBurst);
    }

    public void BeginRise()
    {
        if (_wake == null) return;
        if (_suppressRiseTrail)
        {
            _suppressRiseTrail = false;
            _rising = false;
            return;
        }
        EnsureWakeBuf();
        _rising = true;
        _trailAcc = 0f;
        var noise = _wake.noise;
        noise.strength = 0.55f;
        noise.frequency = 0.7f;
        int n = _wake.GetParticles(_wakeBuf);
        for (int i = 0; i < n; i++)
        {
            var p = _wakeBuf[i];
            p.velocity += new Vector3(
                Random.Range(-0.35f, 0.35f),
                Random.Range(-0.12f, 0.28f),
                Random.Range(-0.22f, 0.22f));
            _wakeBuf[i] = p;
        }
        if (n > 0) _wake.SetParticles(_wakeBuf, n);
    }

    void EnsureWakeBuf()
    {
        int need = 28;
        if (_wake != null) need = Mathf.Max(need, _wake.main.maxParticles);
        if (_wakeBuf == null || _wakeBuf.Length < need)
            _wakeBuf = new ParticleSystem.Particle[need];
    }

    public void EndRise()
    {
        _rising = false;
        if (_wake == null) return;
        var noise = _wake.noise;
        noise.strength = 0.12f;
        noise.frequency = 0.35f;
    }

    /// <summary>长按：按住期间在水母身上持续冒海雪，松手停止。</summary>
    public void BeginHoldEmit()
    {
        if (_wake == null) return;
        if (!_holdEmit)
        {
            _holdEmit = true;
            _trailAcc = 0f;
        }
        if (_follow != null)
            _wake.transform.position = _follow.position;
        if (!_wake.isPlaying) _wake.Play();
    }

    public void EndHoldEmit()
    {
        if (_holdEmit)
            _suppressRiseTrail = true;
        _holdEmit = false;
    }

    void ApplySnowLook(ParticleSystemRenderer r)
    {
        if (_mat == null)
        {
            _mat = SleepBugShaders.MarineSnow();
            if (_mat == null) _mat = SleepBugShaders.BubbleSprite();
            if (_mat == null) return;
            var tex = Resources.Load<Texture2D>(SleepBugAssets.SnowSprite);
            if (tex != null)
            {
                if (_mat.HasProperty("_BaseMap")) _mat.SetTexture("_BaseMap", tex);
                if (_mat.HasProperty("_MainTex")) _mat.SetTexture("_MainTex", tex);
            }
            if (_mat.HasProperty("_BaseColor"))
                _mat.SetColor("_BaseColor", new Color(0.82f, 0.95f, 1f, 1f));
            if (_mat.HasProperty("_GlowColor"))
                _mat.SetColor("_GlowColor", new Color(0.50f, 0.88f, 1f, 1f));
            if (_mat.HasProperty("_Intensity"))
                _mat.SetFloat("_Intensity", 2.6f);
            // 海雪粒子要圆点外形
            if (_mat.HasProperty("_Radial"))
                _mat.SetFloat("_Radial", 1f);
        }
        r.material = _mat;
        r.alignment = ParticleSystemRenderSpace.View;
        r.allowRoll = false;
    }

    void LateUpdate()
    {
        if (_ps == null) return;
        PlaceTopEmitter();
    }

    void Update()
    {
        if (_zones == null || _ps == null)
        {
            TickWakeEmit();
            return;
        }
        var em = _ps.emission;
        em.rateOverTime = BaseRate * _zones.SnowMul;
        TickWakeEmit();
    }

    void TickWakeEmit()
    {
        if (_wake == null || _follow == null) return;
        if (!_rising && !_holdEmit) return;
        _wake.transform.position = _follow.position;
        if (!_wake.isPlaying) _wake.Play();
        float rate = _holdEmit && !_rising ? 16f : 10f;
        _trailAcc += rate * Time.deltaTime;
        int n = (int)_trailAcc;
        if (n <= 0) return;
        _trailAcc -= n;
        var ep = new ParticleSystem.EmitParams();
        ep.velocity = Vector3.down * Random.Range(0.08f, 0.18f)
                      + new Vector3(Random.Range(-0.08f, 0.08f), 0f, Random.Range(-0.05f, 0.05f));
        ep.startSize = Random.Range(0.035f, 0.07f);
        _wake.Emit(ep, n);
    }

    void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
    }
}
