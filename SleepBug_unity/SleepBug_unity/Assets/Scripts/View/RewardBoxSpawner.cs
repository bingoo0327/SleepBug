using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 海洋随机奖励箱漂浮物 —— 与试用电视 / 海洋垃圾同口径：
/// 从屏幕左右边缘外漂入，缓慢下沉 + 正弦浮动 + 缓慢自转，飘出视野后回收。
/// 同屏最多 1 个，刷新间隔 30~45 秒；点击先弹「是否看广告」确认窗，确认后播放激励视频
/// （独立宝箱广告位 reason=reward-box），看完后按概率开奖（奇观解锁 / 水滴）；
/// 取消或失败不开奖，两种情况都回收并重新计时。
/// </summary>
public class RewardBoxSpawner : MonoBehaviour
{
    // —— 刷新节奏 ——
    const float IntervalMin = 30f;
    const float IntervalMax = 45f;

    // —— 出生 / 漂移 / 回收（与 TrialBubbleSpawner / TrashSpawner 同口径）——
    const float SpawnZ = 1.5f;
    const float EdgeMargin = 0.35f;
    const float DriftSpeedMin = 0.10f;
    const float DriftSpeedMax = 0.18f;
    const float SinkSpeedMin = 0.05f;
    const float SinkSpeedMax = 0.10f;
    const float BobAmplitude = 0.05f;
    const float RecycleMargin = 1.2f;
    const float RecycleBelow = 6f;

    // —— 点击 ——
    const float TapRadiusPx = 110f;

    // —— 开奖后飞向底栏水滴图标（仅水滴档）——
    const float FlyDuration = 0.55f;

    // —— 开奖档位（合计 100%）——
    const float ChanceLegendary = 0.02f;   // L5
    const float ChanceEpic = 0.10f;        // L4（累计 10%）
    const float ChanceRare = 0.25f;        // L1~3（累计 25%）
    const float ChanceBigDrops = 0.50f;    // 大水滴（累计 50%），其余 50% 为小水滴
    const int BigDrops = 200;
    const int SmallDrops = 100;
    const int FallbackDrops = 100;         // 奇观档无未发现目标时降级

    const string ToastTitle = "奖励箱";

    Transform _root;
    Transform _visual;
    Vector3 _visualScale = Vector3.one;
    Material _fallbackMat;
    DriftSystem _drift;
    DepthHUD _hud;
    bool _active;
    bool _tapping;           // 已点击、等待确认/广告回调；期间不再命中
    GameObject _adConfirm;   // 「是否看广告」确认窗；同一时间只允许一个
    Text _adConfirmMsg;      // 确认窗正文；忙锁时借它显示“稍后再试”提示
    float _spawnTimer;
    float _interval;
    float _velX;
    float _sinkSpeed;
    float _phase;

    // —— 水滴档飞行动画（仅显示层：位置/缩放，真实入账在落地时一次性完成）——
    bool _flying;
    float _flyStart;
    Vector3 _flyFrom;
    int _flyDrops;

    /// <summary>false 时不刷新奖励箱（启动 Loading/Cover 展示期关闭，与垃圾/电视同开同关）。</summary>
    public bool SpawningEnabled { get; set; }

    /// <summary>同屏活奖励箱数量（0 或 1；飞行中仍算占位）。</summary>
    public int LiveCount => (_active || _flying) ? 1 : 0;

    public void Bind(Transform scrollRoot, DriftSystem drift, DepthHUD hud)
    {
        _drift = drift;
        _hud = hud;
        _root = new GameObject("RewardBox").transform;
        if (scrollRoot != null)
            _root.SetParent(scrollRoot, false);

        _visual = LoadVisual(_root);
        _visual.gameObject.SetActive(false);
        _active = false;
        ResetTimer();
    }

    /// <summary>加载 3D 奖励箱模型；缺失时回退到占位方块。</summary>
    Transform LoadVisual(Transform parent)
    {
        var prefab = Resources.Load<GameObject>(SleepBugAssets.AdFloatPrefab("Box"));
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab);
            go.name = "RewardBoxModel";
        }
        else
        {
            Debug.LogWarning("奖励箱 Prefab 未找到：" + SleepBugAssets.AdFloatPrefab("Box"));
            _fallbackMat = SleepBugShaders.Unlit();
            if (_fallbackMat == null) _fallbackMat = SleepBugShaders.JellyGel();
            if (_fallbackMat != null)
            {
                Color col = (Color)new Color32(96, 84, 64, 255);
                if (_fallbackMat.HasProperty("_BaseColor")) _fallbackMat.SetColor("_BaseColor", col);
                if (_fallbackMat.HasProperty("_Color")) _fallbackMat.SetColor("_Color", col);
            }
            go = SleepBugPrims.Cube("RewardBoxModel", _fallbackMat);
            go.transform.localScale = new Vector3(0.62f, 0.52f, 0.52f);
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
            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= _interval)
            {
                // 到点只刷 1 个；已有箱子（含等待广告/飞行中）或广告占用时跳过，并重新计时。
                if (!_active && !_flying && !_tapping && !SleepBugAd.Busy)
                    Spawn(cam);
                ResetTimer();
            }
        }

        // 水滴档开奖后：箱子飞向底栏水滴图标并同步缩小，落地即隐藏并回收计时。
        if (_flying)
        {
            UpdateDropFly(cam);
            return;
        }

        if (!_active || _visual == null) return;

        float dt = Time.deltaTime;
        float bob = Mathf.Sin(Time.time * 0.7f + _phase) * BobAmplitude;
        var pos = _root.position;
        pos.x += _velX * dt;
        pos.y += (-_sinkSpeed + bob) * dt;
        _root.position = pos;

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
        _velX = fromLeft ? speed : -speed;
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
    /// 调试：立刻强制刷出一只奖励箱，绕过刷新间隔与同屏限制。
    /// 广告播放中不重复刷、也不打断当前广告；场上已有活体时先回收再刷。
    /// </summary>
    public void DebugForceSpawn()
    {
        if (SleepBugAd.Busy)
        {
            Debug.Log("[调试] 广告播放中，跳过刷出奖励箱（不打断当前广告）");
            return;
        }
        if (_root == null || _visual == null)
        {
            Debug.LogWarning("[调试] RewardBoxSpawner 尚未 Bind，无法刷出奖励箱");
            return;
        }

        if (_active) Recycle();
        else if (_flying) FinishDropFly();
        Spawn(Camera.main);
        Debug.Log("[调试] 已强制刷出奖励箱");
    }

    void ResetTimer()
    {
        _spawnTimer = 0f;
        _interval = Random.Range(IntervalMin, IntervalMax);
    }

    void Recycle()
    {
        // 飞行被外部打断（如调试强制刷新 / 场景切换）时不丢水滴：按无动画口径立即入账。
        if (_flying && _flyDrops > 0)
        {
            int pending = _flyDrops;
            _flyDrops = 0;
            DepositDrops(pending, false);
        }
        _flying = false;
        _active = false;
        if (_visual != null)
        {
            _visual.localScale = _visualScale;
            _visual.gameObject.SetActive(false);
        }
        ResetTimer();
    }

    /// <summary>水滴档开奖：箱子从当前位置起飞，飞向底栏水滴图标并等比缩小。</summary>
    void StartDropFly(int n)
    {
        _flyDrops = n;
        _flyFrom = _root.position;
        _flyStart = Time.time;
        _flying = true;
        _active = false; // 停止常规漂移与点击命中
    }

    /// <summary>飞行推进（口径对齐 TrashSpawner.UpdateFlying）：缓动到水滴屏幕坐标对应的世界点，同时缩到 0。</summary>
    void UpdateDropFly(Camera cam)
    {
        if (_visual == null)
        {
            FinishDropFly();
            return;
        }

        float u = Mathf.Clamp01((Time.time - _flyStart) / Mathf.Max(0.05f, FlyDuration));
        float ease = 1f - (1f - u) * (1f - u);

        Vector3 to = _flyFrom;
        if (cam != null)
        {
            Vector3 dropScreen = _hud != null
                ? _hud.DropIconScreenPosition()
                : new Vector3(Screen.width * 0.5f, Screen.height * 0.12f, 0f);
            float zDist = Vector3.Dot(_flyFrom - cam.transform.position, cam.transform.forward);
            zDist = Mathf.Max(0.5f, zDist);
            to = cam.ScreenToWorldPoint(new Vector3(dropScreen.x, dropScreen.y, zDist));
        }

        _root.position = Vector3.LerpUnclamped(_flyFrom, to, ease);
        _visual.localScale = _visualScale * (1f - ease);

        if (u >= 1f)
            FinishDropFly();
    }

    /// <summary>箱子缩到消失：隐藏并回收计时，随后入账并触发 HUD 图标脉冲 + 数字逐档跳加（时长对齐滴答音）。</summary>
    void FinishDropFly()
    {
        _flying = false;
        int n = _flyDrops;
        _flyDrops = 0;
        Recycle();
        if (n > 0)
            DepositDrops(n, true);
    }

    /// <summary>屏幕像素点是否命中奖励箱（半径 110 px + 射线包围盒兜底）。</summary>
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

    /// <summary>命中后先弹「是否看广告」确认窗；确认才播激励视频，取消不开奖并回收。</summary>
    public bool TryTapAt(Vector3 screenPos)
    {
        if (!HitsAt(screenPos)) return false;
        if (_tapping) return false;
        if (SleepBugAd.Busy) return false;
        if (_adConfirm != null)
        {
            _adConfirm.transform.SetAsLastSibling();
            return false;
        }

        Transform parent = ResolveOverlayParent();
        if (parent == null)
        {
            Debug.LogWarning("[RewardBox] 没有可用的 Canvas，奖励箱确认窗无法显示。");
            return false;
        }

        // 立即退出活体列表，重复点击不会重复弹窗；取消/广告回调落地后回收。
        _active = false;
        _tapping = true;
        SleepBugAudio.I?.Tap();

        ShowAdConfirm(parent);
        return true;
    }

    /// <summary>看广告确认窗（黑 92% 遮罩 + 取消/看广告文字按钮），口径对齐试用电视确认窗。</summary>
    void ShowAdConfirm(Transform parent)
    {
        var go = new GameObject("RewardBoxAdConfirmOverlay");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        Stretch(rt);
        go.transform.SetAsLastSibling();

        var dimGo = new GameObject("Dim");
        dimGo.transform.SetParent(rt, false);
        var dimRt = dimGo.AddComponent<RectTransform>();
        Stretch(dimRt);
        // 2026-12-12：遮罩外扩到物理屏幕。父 Canvas 根已由 UiSafeArea 收进安全区，
        // 只铺满父矩形会在刘海 / Home 指示条一带露出背景（对齐 TidePickHudView 口径）。
        UiSafeArea.StretchToScreen(dimRt);
        var dimImg = dimGo.AddComponent<Image>();
        dimImg.sprite = UiSlices.White();
        dimImg.color = new Color(0f, 0f, 0f, 0.92f);
        dimImg.raycastTarget = true;
        var dimBtn = dimGo.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.targetGraphic = dimImg;
        UiButtonPressSound.Attach(dimBtn, PressSoundKind.Ui);
        dimBtn.onClick.AddListener(CancelAdConfirm);

        var msgText = MakeLabel(rt, "Msg", "看完广告可开启奖励箱\n随机获得奇观或水滴", 18,
            FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
            new Vector2(0f, UiSlices.D(30f)), UiSlices.Ds(320f, 150f));
        msgText.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        // 2026-12-12：字号略收后拉开字距与行距，缓解两行挤在一起（对齐/颜色/文案不变）。
        msgText.lineSpacing = 1.2f;
        // 2026-12-12：字距在 0.09 基础上再放宽 50%（0.09 × 1.5 = 0.135），行距与字号不动。
        SurfaceWonderLetterSpacing.Ensure(msgText, 0.135f, true);
        _adConfirmMsg = msgText;

        // 2026-12-12：按钮整体 ×1.2。两按钮间距等比放大（36 → 43.2），
        // 中心横移 ±(144 + 43.2) / 2 = ±93.6；纵向下移 4.4 使按钮顶边保持在原位，不压提示文字。
        MakeConfirmButton(rt, "Cancel", "取消",
            new Vector2(-UiSlices.D(93.6f), -UiSlices.D(64.4f)),
            new Color(0.72f, 0.86f, 0.94f, 0.88f), CancelAdConfirm);
        MakeConfirmButton(rt, "Confirm", "看广告",
            new Vector2(UiSlices.D(93.6f), -UiSlices.D(64.4f)),
            new Color(0.91f, 0.957f, 1f, 0.95f), ConfirmAd, adIcon: true);

        _adConfirm = go;
    }

    /// <summary>取消（遮罩 / 取消按钮）：关窗、回收箱子、不开奖，解除点击占用。</summary>
    void CancelAdConfirm()
    {
        if (!_tapping) return;
        DestroyAdConfirm();
        _tapping = false;
        Recycle();
    }

    /// <summary>确认：关窗后再请求激励视频；看完开奖，取消/失败不开奖。</summary>
    void ConfirmAd()
    {
        if (!_tapping) return;
        if (SleepBugAd.Busy)
        {
            // 忙锁时不得静默回收宝箱：保留确认窗与入口，在现窗正文提示稍后再试。
            if (_adConfirmMsg != null)
                _adConfirmMsg.text = "广告加载中，请稍后再试";
            return;
        }
        DestroyAdConfirm();
        SleepBugAd.ShowRewarded(SleepBugAd.ReasonRewardBox, OnAdDone);
    }

    void DestroyAdConfirm()
    {
        if (_adConfirm == null) return;
        Destroy(_adConfirm);
        _adConfirm = null;
        _adConfirmMsg = null;
    }

    void OnAdDone(bool ok)
    {
        if (this == null) return;
        _tapping = false;
        // 取消 / 广告失败 / 奇观档：直接回收。
        // 水滴档（GrantReward 返回 true）：箱子先飞向水滴图标并缩小，落地后再入账并回收。
        if (ok && GrantReward()) return;
        Recycle();
    }

    /// <summary>开奖。返回 true 表示水滴档已进入飞行，调用方不要立刻回收。</summary>
    bool GrantReward()
    {
        int zone = DepthZoneSystem.Instance != null ? DepthZoneSystem.Instance.CurrentIndex : 0;
        float roll = Random.value;

        if (roll < ChanceLegendary)
        {
            GrantWonder(zone, 5, 5);
            return false;
        }
        if (roll < ChanceEpic)
        {
            GrantWonder(zone, 4, 4);
            return false;
        }
        if (roll < ChanceRare)
        {
            GrantWonder(zone, 1, 3);
            return false;
        }
        if (roll < ChanceBigDrops)
            return GrantDrops(BigDrops);
        return GrantDrops(SmallDrops);
    }

    /// <summary>在指定等级区间内抽一个当前带未发现的奇观；没有候选时降级发 100 水滴。</summary>
    void GrantWonder(int zone, int minLevel, int maxLevel)
    {
        var pick = PickUndiscovered(zone, minLevel, maxLevel);
        if (pick.Id == null)
        {
            // 奇观档降级发水滴：仍走开奖结果，但不飞行、不触发水滴缩放动画（奇观分支隔离）。
            GrantDrops(FallbackDrops, animateGain: false);
            return;
        }
        GrantWonderEntry(pick);
    }

    static WonderCodex.Entry PickUndiscovered(int zone, int minLevel, int maxLevel)
    {
        var pool = WonderCodex.PoolForZone(zone);
        int count = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            var e = pool[i];
            if (e.Level < minLevel || e.Level > maxLevel) continue;
            if (WonderCodexProgress.IsDiscovered(e.Id)) continue;
            count++;
        }
        if (count == 0) return default;

        int target = Random.Range(0, count);
        int seen = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            var e = pool[i];
            if (e.Level < minLevel || e.Level > maxLevel) continue;
            if (WonderCodexProgress.IsDiscovered(e.Id)) continue;
            if (seen == target) return e;
            seen++;
        }
        return default;
    }

    /// <summary>奇观入账 + 弹窗 + 生成海中剪影，口径对齐 WonderDirector.GrantAndToast / EncounterRoutine。</summary>
    void GrantWonderEntry(WonderCodex.Entry e)
    {
        WonderCodexProgress.MarkSeen(e.Id, _drift != null ? _drift.Depth : 0f);

        if (SurfaceWonder.I == null)
        {
            _hud?.ShowMilestone(e.Title, e.Desc);
            SpawnWonderSilhouette(e);
            return;
        }

        var narrative = SurfaceWonderCatalog.ForWonder(e.Title, e.Desc);
        if (!string.IsNullOrEmpty(e.UnlocksForm) && !MorphShop.IsUnlocked(e.UnlocksForm))
        {
            narrative.UnlockFormId = e.UnlocksForm;
            var form = MorphShop.Find(e.UnlocksForm);
            var hint = SurfaceWonderCatalog.ForWonderUnlock(e.Title, form.Name);
            SurfaceWonder.I.PlayEntry(narrative);
            SurfaceWonder.I.PlayEntry(hint);
        }
        else
        {
            if (!string.IsNullOrEmpty(e.UnlocksForm))
                MorphShop.Unlock(e.UnlocksForm);
            SurfaceWonder.I.PlayEntry(narrative);
        }

        // 与文字卡同帧开始渐入（两者 FadeIn 均 1.4s，正好同步），对齐 WonderDirector.EncounterRoutine。
        SpawnWonderSilhouette(e);
    }

    /// <summary>角色下方渐现奇观剪影；剪影资源缺失（CreateBelow 返回 null）不阻断后续流程。</summary>
    void SpawnWonderSilhouette(WonderCodex.Entry e)
    {
        Transform follow = null;
        var jelly = FindObjectOfType<JellyViewController>();
        if (jelly != null && jelly.Jelly != null) follow = jelly.Jelly;
        if (follow == null && _drift != null) follow = _drift.transform;

        if (follow == null)
        {
            Debug.LogWarning("[RewardBox] 找不到角色/漂移根节点，跳过奇观海中剪影：" + e.Id);
            return;
        }

        WonderSilhouetteField.CreateBelow(follow, e);
    }

    /// <summary>
    /// 水滴档（animateGain=true）：箱子先飞向底栏水滴图标并缩小，落地后再一次性入账 +
    /// 触发 HUD 图标脉冲/数字逐档跳加（时长对齐滴答音）。返回 true 表示已进入飞行、调用方不要立刻 Recycle。
    /// 奇观降级档（animateGain=false）：立即入账，不飞行、不触发水滴缩放。
    /// </summary>
    bool GrantDrops(int n, bool animateGain = true)
    {
        if (!animateGain)
        {
            DepositDrops(n, false);
            return false;
        }
        StartDropFly(n);
        return true;
    }

    /// <summary>
    /// 真实入账：<see cref="TrashSpawner.AddDrops"/> 一次性写入存档，动画只作用于显示层。
    /// 入账前记旧值、入账后取新值交给 HUD 做「逐档跳加」；入账音改用滴答音（水撞水滴图标），
    /// 与 HUD 图标/数字动画同为落地帧触发，节奏对齐音效 clip.length。
    /// </summary>
    void DepositDrops(int n, bool notifyHud)
    {
        var trash = FindObjectOfType<TrashSpawner>();
        int from = trash != null ? trash.WaterDrops : 0;
        if (trash != null)
        {
            trash.AddDrops(n);
            RankBridge.Ensure().RecordDropGain(n, "reward-box");
        }
        int to = trash != null ? trash.WaterDrops : from + n;

        SleepBugAudio.I?.PlaySfx(SleepBugAssets.SfxDropTick, 0.40f);
        if (notifyHud) _hud?.OnDropsGranted(from, to);

        string body = "打开" + ToastTitle + "，获得 " + n + " 水滴";
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayCustom(ToastTitle, body);
        else
            _hud?.ShowMilestone(ToastTitle, "+" + n + " 水滴");
    }

    /// <summary>
    /// 确认窗父节点：优先模态 Shell Canvas；否则回退 HUD 根 Canvas / 任意屏幕空间 Canvas。
    /// </summary>
    static Transform ResolveOverlayParent()
    {
        if (UiModalHost.Shell != null && UiModalHost.Shell.canvas != null)
            return UiModalHost.Shell.canvas.transform;

        var hudGroup = DepthHUD.TryGetRootCanvasGroup();
        if (hudGroup != null)
        {
            var hudCanvas = hudGroup.GetComponent<Canvas>();
            if (hudCanvas != null) return hudCanvas.transform;
        }

        var canvases = FindObjectsOfType<Canvas>();
        Canvas best = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            var c = canvases[i];
            if (c == null || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            if (!c.isActiveAndEnabled || c.GetComponent<GraphicRaycaster>() == null) continue;
            if (best == null || c.sortingOrder > best.sortingOrder) best = c;
        }
        return best != null ? best.transform : null;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text MakeLabel(Transform parent, string name, string text, int designSize, FontStyle style,
        TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.AddComponent<Text>();
        bool wantBold = style == FontStyle.Bold;
        if (wantBold && DepthHUD.UiFontBold != null)
        {
            t.font = DepthHUD.UiFontBold;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont != null
                ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = style;
        }
        t.fontSize = Mathf.RoundToInt(UiSlices.D(designSize));
        t.alignment = align;
        t.color = Color.white;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static void MakeConfirmButton(RectTransform parent, string name, string label,
        Vector2 anchoredPos, Color color, System.Action onClick, bool adIcon = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = UiSlices.Ds(144f, 52.8f); // 2026-12-12：120×44 ×1.2

        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.AddListener(() => onClick());

        var t = MakeLabel(rt, "T", label, 24, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(144f, 52.8f)); // 2026-12-12：字号 20 ×1.2
        t.color = color;

        if (adIcon)
        {
            // 2026-12-12：文字在左、图标在右。文字贴左侧并整体左移，图标贴按钮右侧；
            // 左右偏移取对称值，整组在按钮内保持原视觉居中。
            var trt = t.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 0.5f);
            trt.pivot = new Vector2(0f, 0.5f);
            trt.anchoredPosition = new Vector2(-UiSlices.D(19.2f), 0f); // 2026-12-12：16 ×1.2

            var icon = UiSlices.NewImage(rt, "AdIcon", UiSlices.IconAd, false);
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var irt = icon.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(1f, 0.5f);
            irt.pivot = new Vector2(1f, 0.5f);
            irt.anchoredPosition = new Vector2(-UiSlices.D(20.4f), 0f); // 2026-12-12：17 ×1.2
            irt.sizeDelta = UiSlices.Ds(28.8f, 28.8f); // 2026-12-12：24 ×1.2
        }
    }

    void OnDestroy()
    {
        DestroyAdConfirm();
        if (_fallbackMat != null) Destroy(_fallbackMat);
    }
}
