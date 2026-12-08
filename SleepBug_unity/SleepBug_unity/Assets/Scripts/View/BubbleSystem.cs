using System.Collections.Generic;
using UnityEngine;

public class BubbleSystem : MonoBehaviour
{
    struct Bubble
    {
        public Transform T;
        public Renderer Rend;
        public Material Mat;
        public Vector3 Vel;
        public float Life;
        public float MaxLife;
        public float Phase;
        public float Size;
        public int Layer;
        public bool Burst;
        public bool Seen;
    }

    const int PoolSize = 12;
    const int MaxBubbles = 22;
    const int AmbientTarget = 6;
    // 水母约 z≈0；气泡靠相机一侧，避免与水母模型穿插（垃圾在更深的 +Z）
    const float BubblePlaneZ = -1.4f;

    readonly List<Bubble> _live = new List<Bubble>(24);
    readonly Stack<Transform> _pool = new Stack<Transform>(24);
    Transform _root;
    Material _mat;
    DriftSystem _drift;
    DepthZoneSystem _zones;
    struct Ripple
    {
        public LineRenderer Lr;
        public Vector3 Center;
        public float Life;
        public float MaxLife;
        public Vector3 Axis;
    }

    readonly List<Ripple> _ripples = new List<Ripple>(8);
    readonly Stack<LineRenderer> _ripplePool = new Stack<LineRenderer>(8);
    Material _rippleMat;

    public void Bind(Transform scrollRoot, DriftSystem drift, DepthZoneSystem zones)
    {
        _drift = drift;
        _zones = zones;
        _root = new GameObject("Bubbles").transform;
        _mat = SleepBugShaders.BubbleSprite();
        if (_mat == null) return;
        var tex = Resources.Load<Texture2D>(SleepBugAssets.BubbleSprite);
        if (tex != null)
        {
            if (_mat.HasProperty("_BaseMap")) _mat.SetTexture("_BaseMap", tex);
            if (_mat.HasProperty("_MainTex")) _mat.SetTexture("_MainTex", tex);
        }
        else
            Debug.LogWarning("找不到气泡贴图 Resources/" + SleepBugAssets.BubbleSprite);
        // 白 tint，贴图颜色原样；淡入淡出只走 _Fade
        var col = Color.white;
        if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", col);
        if (_mat.HasProperty("_Color")) _mat.SetColor("_Color", col);
        // 手机包略提亮；贴图必须保留软边灰度（勿用 ETC2 punchthrough）
        if (_mat.HasProperty("_Intensity")) _mat.SetFloat("_Intensity", 1.45f);
        if (_mat.HasProperty("_Fade")) _mat.SetFloat("_Fade", 1f);
        _mat.renderQueue = 3000;
        if (_mat.shader == null || _mat.shader.name.Contains("InternalError"))
            Debug.LogError("[Bubble] SleepBug/Bubble Shader 缺失，气泡不会显示");
        else if (tex == null)
            Debug.LogError("[Bubble] T_Bubble 贴图缺失，加法气泡会完全看不见");
        _rippleMat = SleepBugShaders.SpritesDefault();
        if (_rippleMat == null) _rippleMat = SleepBugShaders.Unlit();
        if (_rippleMat == null) return;
        _rippleMat.color = new Color(0.75f, 0.95f, 1f, 0.85f);
        for (int i = 0; i < 4; i++)
            _ripplePool.Push(MakeRipple());
        for (int i = 0; i < PoolSize; i++)
            _pool.Push(MakeBubble());
        for (int i = 0; i < AmbientTarget; i++)
            SpawnAmbient();
    }

    Transform MakeBubble()
    {
        if (_mat == null || _root == null) return null;
        Material mat;
        try
        {
            mat = new Material(_mat);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("气泡材质复制失败，停止生成：" + e.Message);
            _mat = null;
            return null;
        }
        var go = SleepBugPrims.Quad("Bubble", mat);
        var mr = go.GetComponent<MeshRenderer>();
        if (mat.HasProperty("_Fade")) mat.SetFloat("_Fade", 0f);
        go.transform.SetParent(_root, false);
        go.SetActive(false);
        go.AddComponent<BubbleMatRef>().Mat = mat;
        return go.transform;
    }

    class BubbleMatRef : MonoBehaviour
    {
        public Material Mat;
        void OnDestroy()
        {
            if (Mat != null) Destroy(Mat);
        }
    }

    Transform Take()
    {
        if (_pool.Count == 0)
        {
            var created = MakeBubble();
            if (created == null) return null;
            created.gameObject.SetActive(true);
            return created;
        }
        var t = _pool.Pop();
        t.gameObject.SetActive(true);
        return t;
    }

    void Recycle(Transform t)
    {
        t.gameObject.SetActive(false);
        _pool.Push(t);
    }

    public void BurstFrom(Transform jelly)
    {
        if (jelly == null) return;
        BurstAt(jelly.position);
    }

    public void BurstAt(Vector3 worldPos)
    {
        worldPos = OnBubblePlane(worldPos);
        SpawnRipple(worldPos);
        SpawnBurstBubbles(worldPos, Random.Range(1, 3), 0.12f, 0.12f, 0.22f, 0.08f, 0.16f, 2.4f, 3.8f);
    }

    /// <summary>点到垃圾时取消点击光圈/爆发汽泡，避免和水母点击效果叠在一起。</summary>
    public void ClearClickFx()
    {
        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            var r = _ripples[i];
            if (r.Lr != null)
            {
                r.Lr.gameObject.SetActive(false);
                _ripplePool.Push(r.Lr);
            }
        }
        _ripples.Clear();

        for (int i = _live.Count - 1; i >= 0; i--)
        {
            if (!_live[i].Burst) continue;
            Recycle(_live[i].T);
            _live.RemoveAt(i);
        }
    }

    public void RiseStart(Vector3 worldPos)
    {
        worldPos = OnBubblePlane(worldPos);
        SpawnRipple(worldPos);
        SpawnBurstBubbles(worldPos, 2, 0.16f, 0.08f, 0.16f, 0.14f, 0.26f, 1.6f, 2.4f);
    }

    public void RiseTrail(Vector3 worldPos)
    {
        worldPos = OnBubblePlane(worldPos + Vector3.down * 0.28f);
        while (_live.Count >= MaxBubbles)
        {
            int oldest = -1;
            for (int i = 0; i < _live.Count; i++)
            {
                if (!_live[i].Burst) continue;
                oldest = i;
                break;
            }
            if (oldest < 0) return;
            Recycle(_live[oldest].T);
            _live.RemoveAt(oldest);
        }
        // 拖尾：每颗大小独立随机，小到中都有
        SpawnBurstBubbles(worldPos, 1, 0.08f, 0.03f, 0.14f, 0.02f, 0.06f, 0.7f, 1.15f);
    }

    static Vector3 OnBubblePlane(Vector3 p)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            p.z = BubblePlaneZ;
            return p;
        }

        // 保持屏幕落点不变，只改到气泡深度（硬改 z 会因透视让光圈偏离点击处）
        var screen = cam.WorldToScreenPoint(p);
        if (screen.z < 0.05f)
        {
            p.z = BubblePlaneZ;
            return p;
        }

        var ray = cam.ScreenPointToRay(screen);
        if (Mathf.Abs(ray.direction.z) > 1e-4f)
        {
            float t = (BubblePlaneZ - ray.origin.z) / ray.direction.z;
            if (t > 0.05f)
                return ray.GetPoint(t);
        }

        p.z = BubblePlaneZ;
        return p;
    }

    void SpawnBurstBubbles(Vector3 worldPos, int n, float spread, float sizeMin, float sizeMax,
        float speedMin, float speedMax, float lifeMin, float lifeMax)
    {
        n = Mathf.Min(n, MaxBubbles - _live.Count);
        for (int i = 0; i < n; i++)
        {
            var t = Take();
            var p = worldPos + Random.insideUnitSphere * spread;
            p.z = BubblePlaneZ + Random.Range(-0.12f, 0.12f);
            t.position = p;
            float s = Random.Range(sizeMin, sizeMax);
            t.localScale = Vector3.one * s;
            _live.Add(new Bubble
            {
                T = t,
                Rend = t.GetComponent<Renderer>(),
                Mat = t.GetComponent<BubbleMatRef>()?.Mat,
                Vel = Vector3.up * Random.Range(speedMin, speedMax)
                      + new Vector3(Random.Range(-0.1f, 0.1f), 0f, 0f),
                Life = 0f,
                MaxLife = Random.Range(lifeMin, lifeMax),
                Phase = Random.value * 10f,
                Size = s,
                Layer = 1,
                Burst = true
            });
        }
    }

    LineRenderer MakeRipple()
    {
        var go = new GameObject("ClickRing");
        go.transform.SetParent(_root, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.loop = true;
        lr.useWorldSpace = true;
        lr.positionCount = 40;
        lr.widthMultiplier = 0.028f;
        lr.numCornerVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.material = _rippleMat;
        lr.startColor = Color.white;
        lr.endColor = Color.white;
        go.SetActive(false);
        return lr;
    }

    void SpawnRipple(Vector3 center)
    {
        LineRenderer lr = _ripplePool.Count > 0 ? _ripplePool.Pop() : MakeRipple();
        lr.gameObject.SetActive(true);
        var cam = Camera.main;
        var axis = cam != null ? -cam.transform.forward : Vector3.forward;
        _ripples.Add(new Ripple
        {
            Lr = lr,
            Center = center,
            Life = 0f,
            MaxLife = 0.45f,
            Axis = axis
        });
        WriteRipple(lr, center, axis, 0.12f, 0.9f);
    }

    static void WriteRipple(LineRenderer lr, Vector3 center, Vector3 axis, float radius, float alpha)
    {
        axis.Normalize();
        var tangent = Vector3.Cross(axis, Vector3.up);
        if (tangent.sqrMagnitude < 0.001f) tangent = Vector3.Cross(axis, Vector3.right);
        tangent.Normalize();
        var bitangent = Vector3.Cross(axis, tangent);
        int n = lr.positionCount;
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            lr.SetPosition(i, center + (tangent * Mathf.Cos(a) + bitangent * Mathf.Sin(a)) * radius);
        }
        var c = new Color(0.78f, 0.96f, 1f, alpha);
        lr.startColor = c;
        lr.endColor = c;
        lr.widthMultiplier = 0.022f + radius * 0.02f;
    }

    void SpawnAmbient()
    {
        var cam = Camera.main;
        int layer = Random.Range(0, 3);
        float z, baseSpeed, minSize, maxSize;
        if (layer == 0) { minSize = 0.05f; maxSize = 0.35f; z = 8f; baseSpeed = 0.08f; }
        else if (layer == 1) { minSize = 0.08f; maxSize = 0.22f; z = BubblePlaneZ; baseSpeed = 0.12f; }
        else { minSize = 0.12f; maxSize = 0.40f; z = -4f; baseSpeed = 0.16f; }

        // 近层约 18% 概率出「大泡」，与周围小泡拉开对比
        bool big = layer == 2 && Random.value < 0.18f;
        float size = big ? Random.Range(0.42f, 0.62f) : Random.Range(minSize, maxSize);
        // 尺寸越大升得略慢：按本层区间归一化，倍率下限 0.6
        float norm = Mathf.Clamp01((size - minSize) / Mathf.Max(0.0001f, maxSize - minSize));
        float speed = baseSpeed * Mathf.Clamp(1f - 0.18f * norm, 0.6f, 1f);

        // 沿相机视野纵向分布生成（下缘略外 ~ 画面 90% 高度），靠淡入避免"突然冒出来"
        float camY = 0f, halfH = 4f, halfW = 7f;
        if (cam != null)
        {
            camY = cam.transform.position.y;
            if (cam.orthographic)
            {
                halfH = cam.orthographicSize;
                halfW = halfH * cam.aspect;
            }
            else
            {
                float dist = Mathf.Max(0.5f, Mathf.Abs(z - cam.transform.position.z));
                halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist;
                halfW = halfH * cam.aspect;
            }
        }
        float x = Random.Range(-halfW * 0.85f, halfW * 0.85f);
        float y = camY - halfH + Random.Range(-0.3f, halfH * 1.7f);

        var t = Take();
        if (t == null) return;
        t.position = new Vector3(x, y, z);
        t.localScale = Vector3.one * size;
        _live.Add(new Bubble
        {
            T = t,
            Rend = t.GetComponent<Renderer>(),
            Mat = t.GetComponent<BubbleMatRef>()?.Mat,
            Vel = Vector3.up * speed + new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(-0.02f, 0.03f), Random.Range(-0.03f, 0.03f)),
            Life = 0f,
            MaxLife = 240f,
            Phase = Random.value * 10f,
            Size = size,
            Layer = layer,
            Burst = false
        });

        if (!big) return;

        // 大泡同帧带 1-2 颗小泡，位置在大泡附近 ±0.35；池只有 12 个，池空即跳过，不扩容
        int extra = Random.Range(1, 3);
        for (int i = 0; i < extra; i++)
        {
            if (_pool.Count == 0 || _live.Count >= MaxBubbles) break;
            var et = Take();
            if (et == null) continue;

            float es = Random.Range(0.04f, 0.08f);
            float enorm = Mathf.Clamp01((es - minSize) / Mathf.Max(0.0001f, maxSize - minSize));
            float espeed = baseSpeed * Mathf.Clamp(1f - 0.18f * enorm, 0.6f, 1f);
            et.position = new Vector3(
                x + Random.Range(-0.35f, 0.35f),
                y + Random.Range(-0.35f, 0.35f),
                z);
            et.localScale = Vector3.one * es;
            _live.Add(new Bubble
            {
                T = et,
                Rend = et.GetComponent<Renderer>(),
                Mat = et.GetComponent<BubbleMatRef>()?.Mat,
                Vel = Vector3.up * espeed + new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(-0.02f, 0.03f), Random.Range(-0.03f, 0.03f)),
                Life = 0f,
                MaxLife = 240f,
                Phase = Random.value * 10f,
                Size = es,
                Layer = layer,
                Burst = false
            });
        }
    }

    void Update()
    {
        // Bind 之前或材质失败时不跑：否则 new Material(null) 每帧抛错，编辑器 Error Pause 会卡死加载
        if (_mat == null || _root == null) return;

        var cam = Camera.main;
        float camY = cam != null ? cam.transform.position.y : 0f;
        Plane[] planes = cam != null ? GeometryUtility.CalculateFrustumPlanes(cam) : null;
        float t = Time.time;
        int ambientCount = 0;

        for (int i = _live.Count - 1; i >= 0; i--)
        {
            var b = _live[i];
            b.Life += Time.deltaTime;
            var p = b.T.position;
            float swirl = Mathf.Sin(t * 0.32f + b.Phase) + Mathf.Sin(t * 0.81f + b.Phase * 1.6f) * 0.55f;
            float hitch = Mathf.Sin(t * 0.47f + b.Phase * 0.7f);
            b.Vel *= Mathf.Exp(-0.55f * Time.deltaTime);
            b.Vel.y += 0.07f * Time.deltaTime;   // 浮力：平衡上浮速度约 0.13 m/s，保证能漂出画面
            p += b.Vel * Time.deltaTime;
            p.x += swirl * 0.07f * Time.deltaTime;
            p.y += hitch * 0.035f * Time.deltaTime;
            p.z += Mathf.Cos(t * 0.38f + b.Phase) * 0.04f * Time.deltaTime;
            b.T.position = p;
            float pulse = 1f + Mathf.Sin(t * 1.1f + b.Phase) * 0.04f;
            b.T.localScale = Vector3.one * (b.Size * pulse);
            if (cam != null)
            {
                float tilt = Mathf.Sin(t * 0.6f + b.Phase) * 12f;
                b.T.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, tilt);
            }

            // 透明度：淡入 + 淡出，任何情况下都不会硬切
            float alpha;
            if (b.Burst)
            {
                float fadeIn = Mathf.Clamp01(b.Life / 0.2f);
                float fadeOut = 1f - Mathf.Clamp01((b.Life - b.MaxLife * 0.7f) / (b.MaxLife * 0.3f));
                alpha = fadeIn * fadeOut;
            }
            else
            {
                float fadeIn = Mathf.Clamp01(b.Life / 2f);
                float fadeOut = b.Life > b.MaxLife - 6f
                    ? Mathf.Clamp01((b.MaxLife - b.Life) / 6f)
                    : 1f;
                alpha = fadeIn * fadeOut * 0.9f;
                ambientCount++;
            }
            if (b.Mat != null)
            {
                if (b.Mat.HasProperty("_Fade")) b.Mat.SetFloat("_Fade", alpha);
                else if (b.Mat.HasProperty("_BaseColor"))
                {
                    var c = b.Mat.GetColor("_BaseColor");
                    c.a = alpha;
                    b.Mat.SetColor("_BaseColor", c);
                }
            }
            _live[i] = b;

            // 视锥判定：进入过视野后，漂出视野才回收（在屏内绝不消失）
            if (planes != null)
            {
                var bounds = new Bounds(p, Vector3.one * (b.Size * 2f + 0.4f));
                bool inView = GeometryUtility.TestPlanesAABB(planes, bounds);
                if (inView) b.Seen = true;
                _live[i] = b;

                // 寿命兜底（此时 alpha 已淡到 0）
                if (b.Life >= b.MaxLife || (b.Seen && !inView))
                {
                    Recycle(b.T);
                    _live.RemoveAt(i);
                    continue;
                }
            }
            else
            {
                _live[i] = b;
                if (b.Life >= b.MaxLife)
                {
                    Recycle(b.T);
                    _live.RemoveAt(i);
                }
            }
        }

        // 环境气泡补足到目标数量，总数不超过 MaxBubbles
        while (ambientCount < AmbientTarget && _live.Count < MaxBubbles)
        {
            SpawnAmbient();
            ambientCount++;
        }

        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            var r = _ripples[i];
            r.Life += Time.deltaTime;
            float u = Mathf.Clamp01(r.Life / r.MaxLife);
            float ease = 1f - (1f - u) * (1f - u);
            float radius = Mathf.Lerp(0.12f, 0.55f, ease);
            float a = (1f - u) * 0.85f;
            WriteRipple(r.Lr, r.Center, r.Axis, radius, a);
            _ripples[i] = r;
            if (u >= 1f)
            {
                r.Lr.gameObject.SetActive(false);
                _ripplePool.Push(r.Lr);
                _ripples.RemoveAt(i);
            }
        }
    }

    void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
        if (_rippleMat != null) Destroy(_rippleMat);
    }
}
