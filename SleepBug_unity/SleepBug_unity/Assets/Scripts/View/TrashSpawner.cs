using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 海洋垃圾刷新与点击收集 → 水滴入账（HUD 水滴图标闪白反馈）。
/// 优先用 Resources/Environment/Trash Prefab；缺失时回退占位方块。
/// 种类：bottle / can / bag / driftBottle（原 net 破渔网已换漂流瓶）。
/// </summary>
public class TrashSpawner : MonoBehaviour
{
    struct Item
    {
        public Transform T;
        public int Kind;
        public float VelX;
        public float VelY;
        public float Phase;
        public Vector3 BaseScale;
    }

    struct FlyItem
    {
        public Transform T;
        public int Kind;
        public Vector3 From;
        public Vector3 Scale0;
        public float StartTime;
        public float Duration;
        public bool Flashed;
    }

    public static readonly string[] Names = { "bottle", "can", "bag", "driftBottle" };
    static readonly int[] Drops = { 1, 2, 1, 2 };
    /// <summary>相对权重：塑料瓶 50 / 罐 30 / 袋 15 / 漂流瓶 5。</summary>
    static readonly int[] Weights = { 50, 30, 15, 5 };

    readonly List<Item> _live = new List<Item>(8);
    readonly List<FlyItem> _flying = new List<FlyItem>(4);
    readonly Stack<Transform>[] _pools = new Stack<Transform>[4];
    readonly GameObject[] _prefabs = new GameObject[4];
    Transform _root;
    DriftSystem _drift;
    DepthHUD _hud;
    float _spawnTimer;
    float _guaranteeTimer;
    Material _fallbackMat;
    int _weightSum;

    const string PrefDrops = "sb_drops";
    // 随机：每 RandomCheckInterval 秒（1 秒）判定一次，5% 概率刷 1 件
    // 保底：每隔一段时间，未满员则补 1 件；满员跳过并重计
    const float SpawnChance = 0.05f;
    const float RandomCheckInterval = 1f;
    const float GuaranteeInterval = 10f;
    // 同屏封顶 6 件（含离线补给、开局批量、调试刷满），满 6 后随机判定与保底都不再补
    const int MaxLive = 6;
    // 出生后水平漂移速度，可调
    const float DriftSpeedMin = 0.10f;
    const float DriftSpeedMax = 0.18f;
    // 从顶部出生后的缓慢下沉速度（单位/秒），可调
    const float SinkSpeedMin = 0.05f;
    const float SinkSpeedMax = 0.12f;
    // 水母约在 z≈0；垃圾放更深一层，避免与水母模型穿插
    const float SpawnZ = 1.6f;
    // 飞向水滴：原 1s，提速 50% → ≈0.67s；约 45% 进度时提前打水滴反馈
    const float CollectFlySeconds = 0.667f;
    const float CollectFlashAt = 0.45f;
    const int PoolPerKind = 3;

    public int WaterDrops { get; private set; }
    /// <summary>是否已从存档灌入水滴（供 SleepBugSave 避免 boot 中途 Flush 刷零）。</summary>
    public bool DropsHydrated { get; private set; }

    /// <summary>false 时不刷新垃圾（启动 Loading/Cover 展示期）。已有活物仍会漂移。</summary>
    public bool SpawningEnabled { get; set; } = true;

    public void Bind(Transform scrollRoot, DriftSystem drift, DepthHUD hud)
    {
        _drift = drift;
        _hud = hud;
        _root = new GameObject("Trash").transform;
        if (scrollRoot != null)
            _root.SetParent(scrollRoot, false);

        _weightSum = 0;
        for (int i = 0; i < Weights.Length; i++)
            _weightSum += Weights[i];

        _fallbackMat = SleepBugShaders.Unlit();
        if (_fallbackMat == null) _fallbackMat = SleepBugShaders.JellyGel();
        if (_fallbackMat != null)
        {
            Color trashCol = (Color)new Color32(50, 74, 131, 255);
            if (_fallbackMat.HasProperty("_BaseColor")) _fallbackMat.SetColor("_BaseColor", trashCol);
            if (_fallbackMat.HasProperty("_Color")) _fallbackMat.SetColor("_Color", trashCol);
            _fallbackMat.color = trashCol;
        }

        for (int k = 0; k < Names.Length; k++)
        {
            _pools[k] = new Stack<Transform>(PoolPerKind);
            _prefabs[k] = LoadTrashPrefab(Names[k]);
            if (_prefabs[k] == null)
                Debug.LogWarning("垃圾 Prefab 未找到：" + SleepBugAssets.TrashPrefab(Names[k]));
            for (int i = 0; i < PoolPerKind; i++)
                _pools[k].Push(Make(k));
        }

        _spawnTimer = 0f;
        _guaranteeTimer = 0f;
        // 初始件数由 DeepSeaBootstrap 决定（离线补给 or 默认少量）
    }

    /// <summary>刷若干件垃圾（受 MaxLive 限制）。离线归来 / 开局用。</summary>
    public int SpawnBatch(int count)
    {
        if (count <= 0) return 0;
        int n = 0;
        while (n < count && _live.Count < MaxLive)
        {
            Spawn();
            n++;
        }
        return n;
    }

    public int LiveCount => _live.Count;
    public int LiveCap => MaxLive;

    /// <summary>
    /// 只从 Resources/Environment/Trash 的 .prefab 加载。
    /// 网格仍引用 Art 里 FBX（正常）；运行时 Instantiate 在 Hierarchy 里是灰方块也正常。
    /// </summary>
    static GameObject LoadTrashPrefab(string kindId)
    {
        string path = SleepBugAssets.TrashPrefab(kindId);
        string want = System.IO.Path.GetFileName(path); // PlasticBottle / Can / …

        var direct = Resources.Load<GameObject>(path);
        if (IsResourcesTrashPrefab(direct, want, kindId))
        {
            LogTrashLoad(kindId, direct);
            return direct;
        }

        var all = Resources.LoadAll<GameObject>("Environment/Trash");
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                var go = all[i];
                if (!IsResourcesTrashPrefab(go, want, kindId)) continue;
                LogTrashLoad(kindId, go);
                return go;
            }
        }

        if (direct != null)
            Debug.LogWarning("垃圾资源不是可用 Prefab（可能是 FBX 或丢材质）：" + path);
        return null;
    }

    static void LogTrashLoad(string kindId, GameObject asset)
    {
#if UNITY_EDITOR
        string ap = UnityEditor.AssetDatabase.GetAssetPath(asset);
        Debug.Log("垃圾已加载 Prefab：" + kindId + " → " + ap + " matsOK=" + HasAssignedMaterials(asset));
#else
        Debug.Log("垃圾已加载 Prefab：" + kindId + " asset=" + asset.name + " matsOK=" + HasAssignedMaterials(asset));
#endif
    }

    /// <summary>必须是 Resources 下 .prefab，且挂了材质；拒绝 Art FBX / 无材质模型。</summary>
    static bool IsResourcesTrashPrefab(GameObject go, string wantName, string kindId)
    {
        if (go == null) return false;
        if (!string.Equals(go.name, wantName, System.StringComparison.OrdinalIgnoreCase) &&
            !MatchesKindName(go.name, kindId))
            return false;
        if (!HasAssignedMaterials(go)) return false;
#if UNITY_EDITOR
        string ap = UnityEditor.AssetDatabase.GetAssetPath(go);
        if (string.IsNullOrEmpty(ap)) return false;
        if (!ap.StartsWith("Assets/Resources/", System.StringComparison.OrdinalIgnoreCase)) return false;
        if (!ap.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)) return false;
#endif
        return true;
    }

    static bool MatchesKindName(string goName, string kindId)
    {
        if (string.IsNullOrEmpty(goName)) return false;
        if (kindId == "bottle") return goName == "PlasticBottle" || goName == "bottle";
        if (kindId == "driftBottle") return goName == "DriftBottle" || goName == "driftBottle";
        return string.Equals(goName, kindId, System.StringComparison.OrdinalIgnoreCase);
    }

    static bool HasAssignedMaterials(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return false;
        for (int i = 0; i < rends.Length; i++)
        {
            var mats = rends[i].sharedMaterials;
            if (mats == null) continue;
            for (int m = 0; m < mats.Length; m++)
                if (mats[m] != null) return true;
        }
        return false;
    }

    public void ApplySavedDrops(int drops)
    {
        WaterDrops = Mathf.Clamp(drops, 0, 999999);
        DropsHydrated = true;
    }

    void PersistDrops(bool flushNow, int gained = 0)
    {
        if (SleepBugSave.I != null)
            SleepBugSave.I.NotifyDroplets(WaterDrops, flushNow, gained);
        else
        {
            PlayerPrefs.SetInt(PrefDrops, WaterDrops);
            PlayerPrefs.Save();
        }
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0) return false;
        if (WaterDrops < amount) return false;
        WaterDrops -= amount;
        PersistDrops(true);
        return true;
    }

    public void AddDrops(int n)
    {
        if (n == 0) return;
        WaterDrops = Mathf.Clamp(WaterDrops + n, 0, 999999);
        PersistDrops(true, n > 0 ? n : 0);
    }

    Transform Make(int kind)
    {
        kind = Mathf.Clamp(kind, 0, Names.Length - 1);
        GameObject go;
        if (_prefabs[kind] != null)
        {
            go = Object.Instantiate(_prefabs[kind]);
            // 保留 Resources Prefab 名；尺寸以 Prefab 为准（不再运行时压成 0.48）
            go.name = _prefabs[kind].name;
        }
        else
        {
            go = SleepBugPrims.Cube(Names[kind], _fallbackMat);
            go.transform.localScale = FallbackScale(kind);
        }

        go.transform.SetParent(_root, false);
        go.SetActive(false);
        return go.transform;
    }

    static Vector3 FallbackScale(int kind)
    {
        if (kind == 2) return new Vector3(0.55f, 0.04f, 0.4f);
        if (kind == 0) return new Vector3(0.18f, 0.45f, 0.18f);
        if (kind == 3) return new Vector3(0.22f, 0.5f, 0.22f); // driftBottle
        return Vector3.one * 0.28f;
    }

    int PickKind()
    {
        int r = Random.Range(0, Mathf.Max(1, _weightSum));
        int acc = 0;
        for (int i = 0; i < Weights.Length; i++)
        {
            acc += Weights[i];
            if (r < acc) return i;
        }
        return 0;
    }

    bool HasPooled()
    {
        for (int i = 0; i < _pools.Length; i++)
            if (_pools[i] != null && _pools[i].Count > 0) return true;
        return false;
    }

    void Recycle(Transform t, int kind, Vector3 baseScale)
    {
        if (t == null) return;
        t.gameObject.SetActive(false);
        t.localScale = baseScale;
        kind = Mathf.Clamp(kind, 0, Names.Length - 1);
        if (_pools[kind] != null)
            _pools[kind].Push(t);
    }

    void LateUpdate()
    {
        if (_drift == null) return;

        if (SpawningEnabled)
        {
            // 随机：每 RandomCheckInterval 秒（1 秒）判定一次，5% 概率刷 1 件
            _spawnTimer += Time.deltaTime;
            while (_spawnTimer >= RandomCheckInterval)
            {
                _spawnTimer -= RandomCheckInterval;
                if (_live.Count < MaxLive && Random.value < SpawnChance)
                    Spawn();
            }

            // 保底：每 GuaranteeInterval 秒，未满员则补 1 件；满员跳过并重计
            _guaranteeTimer += Time.deltaTime;
            if (_guaranteeTimer >= GuaranteeInterval)
            {
                _guaranteeTimer = 0f;
                if (_live.Count < MaxLive)
                    Spawn();
            }
        }

        var cam = Camera.main;
        float camY = cam != null ? cam.transform.position.y : 0f;
        float halfW = 3.5f;
        if (cam != null)
        {
            float dist = Mathf.Abs(SpawnZ - cam.transform.position.z);
            float halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist;
            halfW = halfH * cam.aspect;
        }
        float edgeX = halfW + 1.2f;
        float dt = Time.deltaTime;

        for (int i = _live.Count - 1; i >= 0; i--)
        {
            var it = _live[i];
            float bob = Mathf.Sin(Time.time * 0.7f + it.Phase) * 0.04f;
            it.T.position += new Vector3(it.VelX * dt, (it.VelY + bob) * dt, 0f);
            it.T.Rotate(0.2f, 10f * dt, 0.1f, Space.Self);

            bool pastSide = Mathf.Abs(it.T.position.x) > edgeX;
            bool belowView = it.T.position.y < camY - 6f;
            if (pastSide || belowView)
            {
                Recycle(it.T, it.Kind, it.BaseScale);
                _live.RemoveAt(i);
            }
            else _live[i] = it;
        }

        UpdateFlying();
    }

    void UpdateFlying()
    {
        if (_flying.Count == 0) return;
        var cam = Camera.main;
        Vector3 dropScreen = _hud != null
            ? _hud.DropIconScreenPosition()
            : new Vector3(Screen.width * 0.5f, Screen.height * 0.12f, 0f);

        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            var f = _flying[i];
            if (f.T == null)
            {
                _flying.RemoveAt(i);
                continue;
            }

            float u = Mathf.Clamp01((Time.time - f.StartTime) / Mathf.Max(0.05f, f.Duration));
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

            if (!f.Flashed && u >= CollectFlashAt)
            {
                f.Flashed = true;
                DropIconAnim.NotifyCollect(flash: true);
            }

            if (u >= 1f)
            {
                int gain = Drops[Mathf.Clamp(f.Kind, 0, Drops.Length - 1)];
                bool firstTrashEver = SleepBugSave.I != null
                    && SleepBugSave.I.TotalTrashMeets() <= 0
                    && !SleepBugSave.I.IsFirstTrashToastDone;

                WaterDrops = Mathf.Clamp(WaterDrops + gain, 0, 999999);
                PersistDrops(true, gain);
                SleepBugSave.I?.NotifyTrashCollected(f.Kind);
                _hud?.OnCollected(gain);
                SleepBugAudio.I?.Collect();

                if (firstTrashEver)
                    NewbieGuide.Ensure().NotifyFirstTrashUnlock(f.Kind);
                NewbieGuide.Ensure().OnDropletsChanged(WaterDrops);

                Recycle(f.T, f.Kind, f.Scale0);
                _flying.RemoveAt(i);
            }
            else
                _flying[i] = f;
        }
    }

    void Spawn()
    {
        if (_live.Count >= MaxLive) return;
        SpawnKind(PickKind());
    }

    void SpawnKind(int kind)
    {
        if (_live.Count >= MaxLive) return;
        kind = Mathf.Clamp(kind, 0, Names.Length - 1);
        if (_pools[kind] == null || _pools[kind].Count == 0)
        {
            // 该种类池空：补做一个
            _pools[kind].Push(Make(kind));
        }
        if (_pools[kind].Count == 0) return;

        var t = _pools[kind].Pop();
        t.gameObject.SetActive(true);

        var cam = Camera.main;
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
        // margin：垃圾出生点相对视野左右边缘的外移量（世界单位）
        float margin = 0.8f;
        float x = fromLeft ? -(halfW + margin) : (halfW + margin);
        // 从视野顶部（及略上方）出生，再缓慢下沉
        float y = camY + halfH * Random.Range(0.85f, 1.05f);
        float speed = Random.Range(DriftSpeedMin, DriftSpeedMax);
        float velX = fromLeft ? speed : -speed;
        float velY = -Random.Range(SinkSpeedMin, SinkSpeedMax);

        Vector3 baseScale = t.localScale;
        // Prefab 已在接入工具里归一化尺寸；占位方块用 FallbackScale
        if (_prefabs[kind] == null)
        {
            baseScale = FallbackScale(kind);
            t.localScale = baseScale;
        }

        t.position = new Vector3(x, y, SpawnZ + Random.Range(-0.15f, 0.35f));
        t.rotation = Random.rotation;
        if (_prefabs[kind] != null)
            t.name = _prefabs[kind].name;
        else
            t.name = Names[kind];
        _live.Add(new Item
        {
            T = t,
            Kind = kind,
            VelX = velX,
            VelY = velY,
            Phase = Random.value * 10f,
            BaseScale = baseScale
        });
    }

    public int DebugSpawnFill()
    {
        int n = 0;
        while (_live.Count < MaxLive && HasPooled())
        {
            Spawn();
            n++;
        }
        return n;
    }

    public void DebugSpawnKind(int kind)
    {
        if (_live.Count >= MaxLive && _live.Count > 0)
        {
            var old = _live[0];
            Recycle(old.T, old.Kind, old.BaseScale);
            _live.RemoveAt(0);
        }
        SpawnKind(kind);
    }

    public void DebugClearAll()
    {
        for (int i = _live.Count - 1; i >= 0; i--)
            Recycle(_live[i].T, _live[i].Kind, _live[i].BaseScale);
        _live.Clear();
        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            if (_flying[i].T != null)
                Recycle(_flying[i].T, _flying[i].Kind, _flying[i].Scale0);
        }
        _flying.Clear();
    }

    public int DebugLiveCount => _live.Count;

    public bool HitsAt(Vector3 screenPos)
    {
        return FindHitIndex(screenPos) >= 0;
    }

    public bool TryCollectAt(Vector3 screenPos)
    {
        int best = FindHitIndex(screenPos);
        if (best < 0) return false;

        var hit = _live[best];
        _live.RemoveAt(best);

        var bubbles = FindObjectOfType<BubbleSystem>();
        if (bubbles != null)
        {
            bubbles.ClearClickFx();
            bubbles.BurstAt(hit.T.position);
        }

        SleepBugAudio.I?.TrashChime();

        _flying.Add(new FlyItem
        {
            T = hit.T,
            Kind = hit.Kind,
            From = hit.T.position,
            Scale0 = hit.BaseScale,
            StartTime = Time.time,
            Duration = CollectFlySeconds
        });
        return true;
    }

    int FindHitIndex(Vector3 screenPos)
    {
        var cam = Camera.main;
        if (cam == null) return -1;

        int best = -1;
        float bestDist = float.MaxValue;
        for (int i = 0; i < _live.Count; i++)
        {
            var it = _live[i];
            var sp = cam.WorldToScreenPoint(it.T.position);
            if (sp.z < 0.1f) continue;
            float dx = sp.x - screenPos.x;
            float dy = sp.y - screenPos.y;
            float d2 = dx * dx + dy * dy;
            if (d2 > 160f * 160f) continue;
            if (d2 < bestDist) { bestDist = d2; best = i; }
        }
        if (best >= 0) return best;

        var ray = cam.ScreenPointToRay(screenPos);
        for (int i = 0; i < _live.Count; i++)
        {
            if (!TryWorldBounds(_live[i].T, out var bounds)) continue;
            bounds.Expand(0.35f);
            if (!bounds.IntersectRay(ray)) continue;
            return i;
        }
        return -1;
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

    void OnDestroy()
    {
        if (_fallbackMat != null) Destroy(_fallbackMat);
    }
}
