using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主界面世界空间「试用皮肤」漂浮气泡 —— 行为与海洋垃圾一致：
/// 从屏幕左右边缘外漂入，缓慢下沉，飘出视野后回收；点击直连广告试用流程。
/// 同屏最多 1 个，刷新间隔 24~36 秒；有效试用期内不刷新，且生成计时暂停。
/// 视觉为运行时构建的 World Space Canvas：气泡底托 + 广告图标 + 「试用皮肤」文字。
/// </summary>
public class TrialBubbleSpawner : MonoBehaviour
{
    // —— 世界空间 Canvas（像素尺寸 → 世界尺寸的换算基准）——
    const float CanvasPxW = 100f;
    const float CanvasPxH = 132f;
    const float WorldWidth = 0.5f;       // 气泡整体宽约 0.5 世界单位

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
    const float SwayDegrees = 5f;        // 缓慢摆动幅度
    const float RecycleMargin = 1.2f;    // 水平超出 halfW + 1.2 回收
    const float RecycleBelow = 6f;       // 低于 camY - 6 回收

    // —— 点击 ——
    const float TapRadiusPx = 110f;

    Transform _root;
    Transform _visual;
    Vector3 _visualScale;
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

        _visual = BuildVisual(_root);
        _visual.gameObject.SetActive(false);
        _active = false;
        ResetTimer();
    }

    Transform BuildVisual(Transform parent)
    {
        var go = new GameObject("Bubble", typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 15;

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(CanvasPxW, CanvasPxH);
        _visualScale = Vector3.one * (WorldWidth / CanvasPxW);
        rt.localScale = _visualScale;

        // ① 底托：S_Bubble 圆形气泡，75% 不透明，保持纵横比。
        var bg = UiSlices.NewImage(rt, "BubbleBg", UiSlices.Bubble, false);
        var bgRt = bg.rectTransform;
        bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 1f);
        bgRt.pivot = new Vector2(0.5f, 1f);
        bgRt.anchoredPosition = Vector2.zero;
        bgRt.sizeDelta = new Vector2(CanvasPxW, CanvasPxW);
        bg.color = new Color(1f, 1f, 1f, 0.75f);
        bg.preserveAspect = true;

        // ② 中间：广告图标，约为气泡边长的 48%。
        var icon = UiSlices.NewImage(rt, "AdIcon", UiSlices.IconAd, false);
        var iconRt = icon.rectTransform;
        iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 1f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(0f, -CanvasPxW * 0.5f);
        iconRt.sizeDelta = new Vector2(CanvasPxW * 0.48f, CanvasPxW * 0.48f);
        icon.color = Color.white;
        icon.preserveAspect = true;

        // ③ 下方文字：试用皮肤（与 HUD 同一套字体）。
        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(rt, false);
        var label = labelGo.AddComponent<Text>();
        label.font = DepthHUD.UiFont;
        label.text = "试用皮肤";
        label.fontSize = 22;
        label.fontStyle = FontStyle.Normal;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        label.raycastTarget = false;
        var labelRt = label.rectTransform;
        labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 1f);
        labelRt.pivot = new Vector2(0.5f, 1f);
        labelRt.anchoredPosition = new Vector2(0f, -CanvasPxW);
        labelRt.sizeDelta = new Vector2(CanvasPxW, CanvasPxH - CanvasPxW);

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

        // 每帧朝向主摄像机，再叠加缓慢摆动。
        if (cam != null)
        {
            _visual.rotation = cam.transform.rotation;
            _visual.Rotate(0f, 0f, Mathf.Sin(Time.time * 0.5f + _phase) * SwayDegrees, Space.Self);
        }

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

    /// <summary>屏幕像素点是否命中气泡（半径 110 px）。</summary>
    public bool HitsAt(Vector3 screenPos)
    {
        if (!_active || _visual == null) return false;
        var cam = Camera.main;
        if (cam == null) return false;

        var sp = cam.WorldToScreenPoint(_root.position);
        if (sp.z < 0.1f) return false;
        float dx = sp.x - screenPos.x;
        float dy = sp.y - screenPos.y;
        return dx * dx + dy * dy <= TapRadiusPx * TapRadiusPx;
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
        const float Peak = 1.18f;
        const float Up = 0.06f;
        const float Down = 0.14f;

        for (float t = 0f; t < Up; t += Time.unscaledDeltaTime)
        {
            _visual.localScale = _visualScale * Mathf.LerpUnclamped(1f, Peak, t / Up);
            yield return null;
        }
        for (float t = 0f; t < Down; t += Time.unscaledDeltaTime)
        {
            _visual.localScale = _visualScale * Mathf.LerpUnclamped(Peak, 1f, t / Down);
            yield return null;
        }

        _tapping = false;
        Recycle();
    }
}
