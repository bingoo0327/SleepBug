using UnityEngine;

/// <summary>
/// 深海荧光小虾：以水母为参照，分前/后刷新，沿对角线左右穿场。
/// 身后小虾亮度与自发光减弱。巡游根与动画模型分离。
/// 模型朝向：眼 pCube8/9 为头（+X），pCube10 为尾 → 鼻尖沿 local +X。
/// </summary>
public class XiaSwimmerField : MonoBehaviour
{
    struct Xia
    {
        public Transform T;
        public float Vx;
        public float Vy;
        public float BobAmp;
        public float BobPhase;
        public float Z;
        public bool FaceRight;
        public bool Behind;
        public float UniformScale;
    }

    const int MaxXia = 2;
    /// <summary>点中一只小虾获得的水滴。</summary>
    public const int DropReward = 2;

    // ---- 七彩稀有小虾：独立槽位，不占普通虾 MaxXia 名额 ----
    /// <summary>场上七彩稀有小虾上限（独立于 MaxXia=2）。</summary>
    const int MaxRareXia = 1;
    /// <summary>点中七彩稀有小虾获得的水滴。</summary>
    public const int RareDropReward = 8;
    /// <summary>七彩稀有小虾出现间隔（秒），可调。</summary>
    const float RareSpawnIntervalMin = 180f;
    const float RareSpawnIntervalMax = 300f;
    /// <summary>FindHitIndex 中代表稀有槽位的哨兵下标（普通池下标 >= 0）。</summary>
    const int RareHitIndex = -2;

    const float DespawnDist = 28f;
    const float SpawnIntervalMin = 14f;
    const float SpawnIntervalMax = 26f;
    const float TargetSize = 0.1925f; // 0.275 × 0.7，再缩小 30%
    const float SpeedMin = 0.5f;
    const float SpeedMax = 0.85f;
    /// <summary>对角线斜率：|Vy|/|Vx|</summary>
    const float DiagSlope = 0.35f;
    /// <summary>身后发光/亮度倍率</summary>
    const float BehindGlowMul = 0.38f;
    const float BehindBaseMul = 0.45f;
    const float BehindFresnelMul = 0.4f;
    const float BehindBloomMul = 0.35f;
    const float BehindAlphaMul = 0.7f;

    Xia[] _pool;
    Transform _follow;
    GameObject _prefab;
    float _nextSpawnAt;

    // 稀有七彩虾独立槽位（T == null 表示场上没有）
    Xia _rare;
    float _nextRareSpawnAt = float.PositiveInfinity;

    // 材质兜底用的共享源（只在实例上克隆，不回写 Resources 素材）
    Material _gelSource;
    Material _eyeSource;

    struct FlyXia
    {
        public Transform T;
        public Vector3 From;
        public Vector3 Scale0;
        public float StartTime;
        public bool Flashed;
        /// <summary>到达水滴图标后入账的奖励；普通虾 2、七彩虾 8。</summary>
        public int Reward;
        /// <summary>是否为七彩稀有虾；决定图鉴入账走哪条计数。</summary>
        public bool Rare;
    }

    readonly System.Collections.Generic.List<FlyXia> _flying =
        new System.Collections.Generic.List<FlyXia>(2);
    // 原 1s，提速 50%；约 45% 进度时提前打水滴反馈
    const float FlySeconds = 0.667f;
    const float FlashAt = 0.45f;

    public void Bind(Transform follow)
    {
        _follow = follow;
        ClearAll();

        _prefab = LoadXiaPrefab();
        if (_prefab == null)
            _prefab = Resources.Load<GameObject>(SleepBugAssets.XiaFbxFallback);
        if (_prefab == null)
        {
            Debug.LogWarning("找不到 Xia Prefab：" + SleepBugAssets.Xia +
                             "。菜单：SleepBug → 接入 Xia 荧光小虾");
            return;
        }

        _gelSource = Resources.Load<Material>("Characters/Xia/M_XiaGel");
        _eyeSource = Resources.Load<Material>("Characters/Xia/M_XiaEye");
        if (_gelSource == null)
            Debug.LogWarning("小虾材质兜底：找不到 Resources/Characters/Xia/M_XiaGel");
        if (_eyeSource == null)
            Debug.LogWarning("小虾材质兜底：找不到 Resources/Characters/Xia/M_XiaEye");

        _pool = new Xia[MaxXia];
        _rare = default;
        _nextSpawnAt = Time.time + Random.Range(2.5f, 5f);
        ScheduleNextRare();
        TrySpawn(force: true);
        _nextSpawnAt = Time.time + Random.Range(SpawnIntervalMin * 0.5f, SpawnIntervalMin);
        Debug.Log("荧光小虾：对角巡游（前/后分层），上限 " + MaxXia +
                  "；七彩稀有上限 " + MaxRareXia + "，间隔 " +
                  RareSpawnIntervalMin + "–" + RareSpawnIntervalMax + "s");
    }

    void LateUpdate()
    {
        if (_pool == null) return;

        Vector3 jelly = _follow != null ? _follow.position : Vector3.zero;
        float dt = Time.deltaTime;
        float t = Time.time;

        for (int i = 0; i < _pool.Length; i++)
        {
            var x = _pool[i];
            if (x.T == null) continue;

            if (!UpdateSwim(ref x, jelly, dt, t))
            {
                DestroyAt(i);
                _nextSpawnAt = Mathf.Max(_nextSpawnAt, Time.time + Random.Range(5f, 10f));
                continue;
            }

            _pool[i] = x;
        }

        // 稀有七彩虾复用同一套巡游参数与逻辑
        if (_rare.T != null)
        {
            var x = _rare;
            if (UpdateSwim(ref x, jelly, dt, t))
                _rare = x;
            else
            {
                Destroy(x.T.gameObject);
                _rare = default;
                ScheduleNextRare();
            }
        }

        if (Time.time >= _nextSpawnAt)
            TrySpawn(force: false);
        if (_rare.T == null && Time.time >= _nextRareSpawnAt)
            TrySpawnRare();

        UpdateFlying();
    }

    /// <summary>普通虾 / 七彩虾共用的巡游推进；返回 false 表示已超出离场距离。</summary>
    bool UpdateSwim(ref Xia x, Vector3 jelly, float dt, float t)
    {
        var pos = x.T.position;
        pos.x += x.Vx * dt;
        pos.y += x.Vy * dt;
        pos.y += Mathf.Sin(t * 0.7f + x.BobPhase) * x.BobAmp * dt * 8f;
        pos.z = x.Z;
        x.T.SetPositionAndRotation(pos, FaceTravel(x.Vx, x.Vy));
        x.T.localScale = Vector3.one * x.UniformScale;

        float dx = pos.x - jelly.x;
        float dy = pos.y - jelly.y;
        return dx * dx + dy * dy <= DespawnDist * DespawnDist;
    }

    public bool HitsAt(Vector3 screenPos)
    {
        // 稀有槽位用 RareHitIndex(-2) 表示，因此不能只判断 >= 0
        return FindHitIndex(screenPos) != -1;
    }

    /// <summary>点中小虾：飞向水滴图标，到达后再入账。</summary>
    public bool TryCollectAt(Vector3 screenPos)
    {
        int i = FindHitIndex(screenPos);

        // 稀有七彩虾：独立槽位，奖励更高，走同一条飞行入账链路
        if (i == RareHitIndex)
        {
            if (_rare.T == null) return false;
            var rareT = _rare.T;
            Vector3 rarePos = rareT.position;
            AddFlying(rareT, rarePos, RareDropReward, rare: true);
            _rare = default;
            ScheduleNextRare();
            PlayClickFx(rarePos);
            return true;
        }

        if (i < 0 || _pool[i].T == null) return false;

        var t = _pool[i].T;
        Vector3 pos = t.position;
        AddFlying(t, pos, DropReward);
        _pool[i] = default;
        _nextSpawnAt = Mathf.Min(_nextSpawnAt, Time.time + Random.Range(6f, 12f));

        PlayClickFx(pos);
        return true;
    }

    void AddFlying(Transform t, Vector3 pos, int reward, bool rare = false)
    {
        _flying.Add(new FlyXia
        {
            T = t,
            From = pos,
            Scale0 = t.localScale,
            StartTime = Time.time,
            Reward = reward,
            Rare = rare
        });
    }

    void PlayClickFx(Vector3 pos)
    {
        var bubbles = FindObjectOfType<BubbleSystem>();
        if (bubbles != null)
        {
            bubbles.ClearClickFx();
            bubbles.BurstAt(pos);
        }

        SleepBugAudio.I?.Click();
    }

    void UpdateFlying()
    {
        if (_flying.Count == 0) return;
        var cam = Camera.main;
        var hud = FindObjectOfType<DepthHUD>();
        Vector3 dropScreen = hud != null
            ? hud.DropIconScreenPosition()
            : new Vector3(Screen.width * 0.5f, Screen.height * 0.12f, 0f);

        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            var f = _flying[i];
            if (f.T == null)
            {
                _flying.RemoveAt(i);
                continue;
            }

            float u = Mathf.Clamp01((Time.time - f.StartTime) / FlySeconds);
            float ease = 1f - (1f - u) * (1f - u);
            Vector3 to = f.From;
            if (cam != null)
            {
                float zDist = Vector3.Dot(f.From - cam.transform.position, cam.transform.forward);
                zDist = Mathf.Max(0.5f, zDist);
                to = cam.ScreenToWorldPoint(new Vector3(dropScreen.x, dropScreen.y, zDist));
            }

            f.T.position = Vector3.LerpUnclamped(f.From, to, ease);
            f.T.localScale = f.Scale0 * (1f - ease);
            f.T.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);

            if (!f.Flashed && u >= FlashAt)
            {
                f.Flashed = true;
                DropIconAnim.NotifyCollect(flash: true);
                _flying[i] = f;
            }

            if (u >= 1f)
            {
                var trash = FindObjectOfType<TrashSpawner>();
                bool firstXia = !f.Rare
                    && SleepBugSave.I != null
                    && SleepBugSave.I.GetXiaMeetCount() <= 0
                    && !SleepBugSave.I.IsFirstXiaToastDone;

                trash?.AddDrops(f.Reward);
                if (f.Rare) SleepBugSave.I?.NotifyXiaRareCollected(1);
                else SleepBugSave.I?.NotifyXiaCollected(1);
                if (hud == null) hud = FindObjectOfType<DepthHUD>();
                hud?.OnCollected(f.Reward);
                SleepBugAudio.I?.Collect();

                if (firstXia)
                    NewbieGuide.Ensure().NotifyFirstXiaUnlock();
                if (trash != null)
                    NewbieGuide.Ensure().OnDropletsChanged(trash.WaterDrops);

                Destroy(f.T.gameObject);
                _flying.RemoveAt(i);
            }
            else
                _flying[i] = f;
        }
    }

    int FindHitIndex(Vector3 screenPos)
    {
        if (_pool == null) return -1;
        var cam = Camera.main;
        if (cam == null) return -1;

        int best = -1;
        float bestDist = 150f * 150f;
        for (int i = 0; i < _pool.Length; i++)
        {
            if (_pool[i].T == null) continue;
            var sp = cam.WorldToScreenPoint(_pool[i].T.position);
            if (sp.z < 0.1f) continue;
            float dx = sp.x - screenPos.x;
            float dy = sp.y - screenPos.y;
            float d2 = dx * dx + dy * dy;
            if (d2 < bestDist)
            {
                bestDist = d2;
                best = i;
            }
        }

        if (_rare.T != null)
        {
            var sp = cam.WorldToScreenPoint(_rare.T.position);
            if (sp.z >= 0.1f)
            {
                float dx = sp.x - screenPos.x;
                float dy = sp.y - screenPos.y;
                float d2 = dx * dx + dy * dy;
                if (d2 < bestDist) best = RareHitIndex;
            }
        }

        return best;
    }

    void TrySpawn(bool force)
    {
        if (_pool == null || _prefab == null) return;
        int slot = -1;
        int alive = 0;
        for (int i = 0; i < _pool.Length; i++)
        {
            if (_pool[i].T != null) alive++;
            else if (slot < 0) slot = i;
        }
        if (slot < 0) return;
        if (!force && alive >= MaxXia) return;

        _pool[slot] = SpawnAt(false, slot);
        _nextSpawnAt = Time.time + Random.Range(SpawnIntervalMin, SpawnIntervalMax);
    }

    /// <summary>七彩稀有小虾：独立槽位，最多 MaxRareXia 只。</summary>
    void TrySpawnRare()
    {
        if (_pool == null || _prefab == null) return;
        if (_rare.T != null) return;

        _rare = SpawnAt(true, 0);
        if (_rare.T != null)
            _nextRareSpawnAt = float.PositiveInfinity; // 离场/收集后再排下一只
        else
            ScheduleNextRare();
    }

    /// <summary>调试：立刻强制刷出一只七彩稀有虾；场上已有则先清旧，便于连点重播。仅调试面板调用。</summary>
    public void DebugSpawnRare()
    {
        if (_pool == null)
        {
            Debug.LogWarning("[Xia] 调试触发七彩虾：XiaSwimmerField 未初始化");
            return;
        }

        if (_prefab == null)
        {
            Debug.LogWarning("[Xia] 调试刷七彩虾失败：prefab 不可用");
            return;
        }

        // 对齐 FishSilhouetteField.DebugForceSchool：先清旧再刷新，便于连点重播
        if (_rare.T != null)
        {
            Destroy(_rare.T.gameObject);
            _rare = default;
        }

        _rare = SpawnAt(true, 0);
        if (_rare.T != null)
            ScheduleNextRare(); // 离场/被收集后仍按 90–150s 正常排下一只
        else
            Debug.LogWarning("[Xia] 调试刷七彩虾失败：prefab 不可用");
    }

    /// <summary>七彩虾离场或被收集后，重新随机一个 90–150s 的间隔。</summary>
    void ScheduleNextRare()
    {
        _nextRareSpawnAt = Time.time + Random.Range(RareSpawnIntervalMin, RareSpawnIntervalMax);
    }

    Xia SpawnAt(bool rare, int i)
    {
        Vector3 jelly = _follow != null ? _follow.position : Vector3.zero;
        var cam = Camera.main;
        Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;

        bool faceRight = Random.value > 0.5f;
        bool behind = Random.value > 0.5f;
        float speed = Random.Range(SpeedMin, SpeedMax);
        float dir = faceRight ? 1f : -1f;
        float vx = speed * dir;
        float vy = speed * DiagSlope * (Random.value > 0.5f ? 1f : -1f);

        float side = Random.Range(5.5f, 9.5f);
        float x0 = jelly.x + (faceRight ? -side : side);
        float y0 = jelly.y + Random.Range(-1.2f, 3.5f);
        float depth = behind
            ? Random.Range(3.8f, 6.5f)
            : Random.Range(1.2f, 2.8f);
        Vector3 pos0 = jelly + forward * (behind ? depth : -depth);
        pos0.x = x0;
        pos0.y = y0;

        var cruise = new GameObject(rare ? "XiaCruise_rare" : "XiaCruise_" + i).transform;
        var go = Object.Instantiate(_prefab, cruise, false);
        go.name = "Model";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        EnsureSwimAnim(go);
        ApplyMaterialFallback(go);
        if (behind)
            DimGelMats(go);

        // 七彩稀有虾：本实例 Gel 材质逐帧循环色相（眼珠 M_XiaEye 不参与）
        if (rare)
            go.AddComponent<RainbowXiaColorizer>().Bind(go);

        float meshSize = MeasureSize(go);
        float uniform = TargetSize / Mathf.Max(meshSize, 0.01f);

        cruise.localScale = Vector3.one * uniform;
        cruise.SetPositionAndRotation(pos0, FaceTravel(vx, vy));

        return new Xia
        {
            T = cruise,
            Vx = vx,
            Vy = vy,
            BobAmp = Random.Range(0.04f, 0.1f),
            BobPhase = Random.value * 10f,
            Z = pos0.z,
            FaceRight = faceRight,
            Behind = behind,
            UniformScale = uniform,
        };
    }

    /// <summary>
    /// 模型鼻尖 = local +X（眼 pCube8/9 → 尾 pCube10）。
    /// 让 +X 对齐游动方向，并用世界 +Y 锁肚皮朝向。
    /// 不能用纯绕 Z 的 Atan2：转 180° 面向左侧时会把上下一起翻过去。
    /// </summary>
    static Quaternion FaceTravel(float vx, float vy)
    {
        var dir = new Vector3(vx, vy, 0f);
        if (dir.sqrMagnitude < 1e-8f)
            dir = Vector3.right;
        dir.Normalize();

        // LookRotation 对齐的是 +Z；构造 forward 使最终 +X = dir，且 +Y 尽量贴世界向上
        Vector3 up = Vector3.up;
        Vector3 forward = Vector3.Cross(dir, up);
        if (forward.sqrMagnitude < 1e-6f)
            forward = Vector3.forward; // 几乎竖直游时的兜底
        else
            forward.Normalize();
        up = Vector3.Cross(forward, dir);
        return Quaternion.LookRotation(forward, up);
    }

    /// <summary>
    /// Resources/Characters/Xia 下同名 Xia.fbx 与 Xia.prefab 并存，
    /// Resources.Load&lt;GameObject&gt;("Characters/Xia/Xia") 实测会命中 FBX（材质全为 URP/Lit），
    /// 导致小虾看起来像“材质丢失”。这里显式挑选带 JellyGel 材质的 Prefab。
    /// </summary>
    static GameObject LoadXiaPrefab()
    {
        var direct = Resources.Load<GameObject>(SleepBugAssets.Xia);
        if (IsXiaPrefab(direct)) return direct;

        var all = Resources.LoadAll<GameObject>("Characters/Xia");
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (IsXiaPrefab(all[i])) return all[i];
            }
        }

        if (direct != null)
            Debug.LogWarning("小虾：未找到带 JellyGel 的 Xia Prefab，回退 FBX（材质为 URP/Lit）：" +
                             SleepBugAssets.Xia);
        return direct;
    }

    static bool IsXiaPrefab(GameObject go)
    {
        if (go == null) return false;
        var rends = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            var mats = rends[i].sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                var mat = mats[m];
                if (mat != null && mat.shader != null &&
                    mat.shader.name == "SleepBug/JellyGel")
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 实例化后的材质兜底：只补 null / shader 丢失的槽位，已有效的材质一律保持原样，
    /// 不会把 Gel 覆盖到 Eye 或反之。眼部（pCube8 / pCube9）补 M_XiaEye，其余补 M_XiaGel；
    /// 只在运行时实例上克隆，不回写 Resources 源素材。
    /// </summary>
    void ApplyMaterialFallback(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            var r = rends[i];
            if (r == null) continue;

            // 先用共享材质只读检查，健康 Renderer 不制造实例材质；确有缺失才取实例副本。
            var shared = r.sharedMaterials;
            bool needsFix = false;
            for (int m = 0; m < shared.Length; m++)
            {
                var sm = shared[m];
                if (sm == null || sm.shader == null) { needsFix = true; break; }
            }
            if (!needsFix) continue;

            var mats = r.materials;
            if (mats == null || mats.Length == 0) continue;

            bool dirty = false;
            for (int m = 0; m < mats.Length; m++)
            {
                var mat = mats[m];
                if (mat != null && mat.shader != null) continue;

                bool eye = IsEyeRenderer(r);
                var src = eye ? _eyeSource : _gelSource;
                if (src == null || src.shader == null)
                {
                    Debug.LogWarning("小虾材质兜底：缺少可用源材质 " +
                                     (eye ? "M_XiaEye" : "M_XiaGel") +
                                     "，Renderer " + r.name + " 槽 " + m + " 仍为空");
                    continue;
                }

                mats[m] = Object.Instantiate(src);
                dirty = true;
                Debug.LogWarning("小虾材质兜底：Renderer " + r.name + " 槽 " + m +
                                 " → " + src.name);
            }

            if (dirty) r.materials = mats;
        }
    }

    /// <summary>Prefab 中 pCube8 / pCube9 为眼睛，其余为身体。</summary>
    static bool IsEyeRenderer(Renderer r)
    {
        string n = r.gameObject.name;
        return n.EndsWith("pCube8", System.StringComparison.Ordinal)
            || n.EndsWith("pCube9", System.StringComparison.Ordinal)
            || n.IndexOf("eye", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>身后小虾：压低凝胶亮度 / 自发光（眼珠不动）。</summary>
    static void DimGelMats(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            var r = rends[i];
            if (r == null) continue;
            var mats = r.materials;
            bool dirty = false;
            for (int m = 0; m < mats.Length; m++)
            {
                var mat = mats[m];
                if (mat == null || mat.shader == null) continue;
                if (mat.shader.name != "SleepBug/JellyGel") continue;
                if (mat.HasProperty("_BaseIntensity"))
                    mat.SetFloat("_BaseIntensity", mat.GetFloat("_BaseIntensity") * BehindBaseMul);
                if (mat.HasProperty("_FresnelIntensity"))
                    mat.SetFloat("_FresnelIntensity", mat.GetFloat("_FresnelIntensity") * BehindFresnelMul);
                if (mat.HasProperty("_BloomCarry"))
                    mat.SetFloat("_BloomCarry", mat.GetFloat("_BloomCarry") * BehindBloomMul);
                if (mat.HasProperty("_Alpha"))
                    mat.SetFloat("_Alpha", mat.GetFloat("_Alpha") * BehindAlphaMul);
                if (mat.HasProperty("_EmissionColor"))
                {
                    var e = mat.GetColor("_EmissionColor");
                    mat.SetColor("_EmissionColor", e * BehindGlowMul);
                }
                if (mat.HasProperty("_SweepIntensity"))
                    mat.SetFloat("_SweepIntensity", mat.GetFloat("_SweepIntensity") * BehindGlowMul);
                dirty = true;
            }
            if (dirty) r.materials = mats;
        }
    }

    static void EnsureSwimAnim(GameObject go)
    {
        var anim = go.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = go.AddComponent<Animator>();
        anim.enabled = true;
        anim.applyRootMotion = false;
        anim.updateMode = AnimatorUpdateMode.Normal;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        anim.speed = Random.Range(0.85f, 1.1f);

        if (anim.runtimeAnimatorController == null)
        {
            var ctrl = Resources.Load<RuntimeAnimatorController>("Characters/Xia/Xia");
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        }

        if (anim.runtimeAnimatorController != null)
            anim.Play(0, 0, Random.value);
    }

    static float MeasureSize(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return 1f;
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
            b.Encapsulate(rends[i].bounds);
        return Mathf.Max(b.size.x, b.size.y, b.size.z);
    }

    void DestroyAt(int i)
    {
        if (_pool == null || i < 0 || i >= _pool.Length) return;
        if (_pool[i].T != null) Destroy(_pool[i].T.gameObject);
        _pool[i] = default;
    }

    void ClearAll()
    {
        if (_pool != null)
        {
            for (int i = 0; i < _pool.Length; i++)
                DestroyAt(i);
            _pool = null;
        }
        if (_rare.T != null)
            Destroy(_rare.T.gameObject);
        _rare = default;
        _nextRareSpawnAt = float.PositiveInfinity;

        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            if (_flying[i].T != null) Destroy(_flying[i].T.gameObject);
        }
        _flying.Clear();
    }

    void OnDestroy()
    {
        ClearAll();
    }
}
