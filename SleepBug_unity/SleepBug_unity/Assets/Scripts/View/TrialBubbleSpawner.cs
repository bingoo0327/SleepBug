using UnityEngine;

/// <summary>
/// 主界面世界空间「试用皮肤」漂浮物 —— 行为与海洋垃圾一致：
/// 从屏幕左右边缘外漂入，缓慢下沉 + 正弦浮动 + 缓慢自转，飘出视野后回收；点击直连广告试用流程。
/// 同屏最多 1 个，刷新间隔 24~36 秒；有效试用期内不刷新，且生成计时暂停。
/// 视觉为 Resources/Environment/AdFloat/TV 的 3D 电视模型（Flat 低模、TrashUnlit 单材质）。
/// </summary>
public class TrialBubbleSpawner : MonoBehaviour
{
    // —— 刷新节奏（24~36 秒，出现频率为原 12~18 秒的一半）——
    const float IntervalMin = 24f;
    const float IntervalMax = 36f;

    // —— 出生 / 漂移 / 回收（与 TrashSpawner 同口径）——
    const float SpawnZ = 1.4f;
    const float EdgeMargin = 0.35f;      // 屏幕左右边缘外出生
    const float DriftSpeedMin = 0.10f;
    const float DriftSpeedMax = 0.18f;
    const float SinkSpeedMin = 0.05f;
    const float SinkSpeedMax = 0.10f;
    const float BobAmplitude = 0.05f;    // sin 上下浮动速度幅度（单位/秒）
    const float RecycleMargin = 1.2f;    // 水平超出 halfW + 1.2 回收
    const float RecycleBelow = 6f;       // 低于 camY - 6 回收

    // —— 点击 ——
    const float TapRadiusPx = 110f;
    const float BouncePeak = 1.18f;
    const float BounceUp = 0.06f;
    const float BounceDown = 0.14f;

    Transform _root;
    Transform _visual;
    Vector3 _visualScale = Vector3.one;
    Material _fallbackMat;
    DriftSystem _drift;
    bool _active;
    bool _tapping;
    bool _trialPaused;       // 上一次判定时试用是否生效（用于识别试用结束的下降沿）
    float _spawnTimer;
    float _interval;
    float _velX;
    float _sinkSpeed;
    float _phase;

    /// <summary>false 时不刷新气泡（启动 Loading/Cover 展示期关闭，与垃圾开启时机一致）。</summary>
    public bool SpawningEnabled { get; set; }

    /// <summary>同屏活气泡数量（0 或 1）。</summary>
    public int LiveCount => _active ? 1 : 0;

    public void Bind(Transform scrollRoot, DriftSystem drift, DepthHUD hud)
    {
        _drift = drift;
        _root = new GameObject("TrialBubble").transform;
        if (scrollRoot != null)
            _root.SetParent(scrollRoot, false);

        _visual = LoadVisual(_root);
        _visual.gameObject.SetActive(false);
        _active = false;
        ResetTimer();
    }

    /// <summary>加载 3D 电视模型；缺失时回退到占位方块，保证点击入口仍可用。</summary>
    Transform LoadVisual(Transform parent)
    {
        var prefab = Resources.Load<GameObject>(SleepBugAssets.AdFloatPrefab("TV"));
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab);
            go.name = "TrialTV";
        }
        else
        {
            Debug.LogWarning("试用电视 Prefab 未找到：" + SleepBugAssets.AdFloatPrefab("TV"));
            _fallbackMat = SleepBugShaders.Unlit();
            if (_fallbackMat == null) _fallbackMat = SleepBugShaders.JellyGel();
            if (_fallbackMat != null)
            {
                Color col = (Color)new Color32(86, 112, 140, 255);
                if (_fallbackMat.HasProperty("_BaseColor")) _fallbackMat.SetColor("_BaseColor", col);
                if (_fallbackMat.HasProperty("_Color")) _fallbackMat.SetColor("_Color", col);
            }
            go = SleepBugPrims.Cube("TrialTV", _fallbackMat);
            go.transform.localScale = new Vector3(0.44f, 0.48f, 0.28f);
        }

        go.transform.SetParent(parent, false);
        _visualScale = go.transform.localScale;
        return go.transform;
    }

    void LateUpdate()
    {
        if (_drift == null) return;

        var cam = Camera.main;

        if (SpawningEnabled)
        {
            // 试用生效期间：生成计时暂停（不累积、不刷新）。
            // 广告被取消 / 未看完失败不会真正开始试用，IsTrialActive 保持 false，按正常节奏继续。
            if (MorphShop.IsTrialActive)
            {
                _trialPaused = true;
            }
            else if (_trialPaused)
            {
                // 试用刚结束：重置计时后重新倒计时，避免结束后立刻刷出。
                _trialPaused = false;
                ResetTimer();
            }
            else
            {
                _spawnTimer += Time.deltaTime;
                if (_spawnTimer >= _interval)
                {
                    // 到点只刷 1 个；已有气泡（含回弹中的）或试用生效时跳过，并重新计时。
                    if (!_active && !_tapping && !MorphShop.IsTrialActive)
                        Spawn(cam);
                    ResetTimer();
                }
            }
        }

        if (!_active || _visual == null) return;

        float dt = Time.deltaTime;
        float bob = Mathf.Sin(Time.time * 0.7f + _phase) * BobAmplitude;
        var pos = _root.position;
        pos.x += _velX * dt;
        pos.y += (-_sinkSpeed + bob) * dt;
        _root.position = pos;

        // 缓慢自转（与垃圾同口径），不再朝向摄像机。
        _visual.Rotate(0.2f, 10f * dt, 0.1f, Space.Self);

        float camY = cam != null ? cam.transform.position.y : 0f;
        float halfW = HalfWidth(cam);
        if (Mathf.Abs(pos.x) > halfW + RecycleMargin || pos.y < camY - RecycleBelow)
            Recycle();
    }

    void Spawn(Camera cam)
    {
        float camY = 0f;
        float halfH = 4f;
        float halfW = 3.5f;
        if (cam != null)
        {
            camY = cam.transform.position.y;
            float dist = Mathf.Abs(SpawnZ - cam.transform.position.z);
            halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist;
            halfW = halfH * cam.aspect;
        }

        bool fromLeft = Random.value < 0.5f;
        float x = fromLeft ? -(halfW + EdgeMargin) : (halfW + EdgeMargin);
        float y = camY + halfH * Random.Range(0.85f, 1.05f);

        _root.position = new Vector3(x, y, SpawnZ);
        float speed = Random.Range(DriftSpeedMin, DriftSpeedMax);
        _velX = fromLeft ? speed : -speed;   // 驶向对侧
        _sinkSpeed = Random.Range(SinkSpeedMin, SinkSpeedMax);
        _phase = Random.value * 10f;

        _visual.localScale = _visualScale;
        _visual.rotation = Random.rotation;
        _visual.gameObject.SetActive(true);
        _active = true;
    }

    static float HalfWidth(Camera cam)
    {
        if (cam == null) return 3.5f;
        float dist = Mathf.Abs(SpawnZ - cam.transform.position.z);
        float halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist;
        return halfH * cam.aspect;
    }

    /// <summary>
    /// 调试：立刻强制刷出一只试用电视，绕过刷新间隔与同屏限制。
    /// 试用进行中不重复刷、也不打断当前试用；场上已有活体时先回收再刷。
    /// </summary>
    public void DebugForceSpawn()
    {
        if (MorphShop.IsTrialActive)
        {
            Debug.Log("[调试] 试用进行中，跳过刷出试用电视（不打断当前试用）");
            return;
        }
        if (_root == null || _visual == null)
        {
            Debug.LogWarning("[调试] TrialBubbleSpawner 尚未 Bind，无法刷出试用电视");
            return;
        }

        if (_active) Recycle();
        Spawn(Camera.main);
        Debug.Log("[调试] 已强制刷出试用电视");
    }

    void ResetTimer()
    {
        _spawnTimer = 0f;
        _interval = Random.Range(IntervalMin, IntervalMax);
    }

    void Recycle()
    {
        _active = false;
        if (_visual != null)
        {
            _visual.localScale = _visualScale;
            _visual.gameObject.SetActive(false);
        }
        ResetTimer();
    }

    /// <summary>屏幕像素点是否命中电视模型（半径 110 px + 射线包围盒兜底）。</summary>
    public bool HitsAt(Vector3 screenPos)
    {
        if (!_active || _visual == null) return false;
        var cam = Camera.main;
        if (cam == null) return false;

        var sp = cam.WorldToScreenPoint(_root.position);
        if (sp.z >= 0.1f)
        {
            float dx = sp.x - screenPos.x;
            float dy = sp.y - screenPos.y;
            if (dx * dx + dy * dy <= TapRadiusPx * TapRadiusPx) return true;
        }

        if (!TryWorldBounds(_visual, out var bounds)) return false;
        bounds.Expand(0.35f);
        return bounds.IntersectRay(cam.ScreenPointToRay(screenPos));
    }

    static bool TryWorldBounds(Transform t, out Bounds bounds)
    {
        bounds = new Bounds(t.position, Vector3.zero);
        var rends = t.GetComponentsInChildren<Renderer>();
        bool any = false;
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            if (!any) { bounds = rends[i].bounds; any = true; }
            else bounds.Encapsulate(rends[i].bounds);
        }
        if (!any)
            bounds = new Bounds(t.position, t.lossyScale);
        return true;
    }

    /// <summary>命中则播点击音、做一次放大回弹并进入广告试用流程；气泡立即退出活体列表。</summary>
    public bool TryTapAt(Vector3 screenPos)
    {
        if (!HitsAt(screenPos)) return false;

        // 立即不可再命中，也不占刷新名额；回弹动画播完后回收隐藏。
        _active = false;
        SleepBugAudio.I?.Tap();

        if (!_tapping)
            StartCoroutine(TapBounce());

        MorphShopPanel.StartTrialFlow();
        return true;
    }

    System.Collections.IEnumerator TapBounce()
    {
        _tapping = true;

        for (float t = 0f; t < BounceUp; t += Time.unscaledDeltaTime)
        {
            if (_visual != null)
                _visual.localScale = _visualScale * Mathf.LerpUnclamped(1f, BouncePeak, t / BounceUp);
            yield return null;
        }
        for (float t = 0f; t < BounceDown; t += Time.unscaledDeltaTime)
        {
            if (_visual != null)
                _visual.localScale = _visualScale * Mathf.LerpUnclamped(BouncePeak, 1f, t / BounceDown);
            yield return null;
        }

        _tapping = false;
        Recycle();
    }

    void OnDestroy()
    {
        if (_fallbackMat != null) Destroy(_fallbackMat);
    }
}
