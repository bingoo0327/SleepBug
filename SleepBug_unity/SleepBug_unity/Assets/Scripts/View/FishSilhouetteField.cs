using UnityEngine;

/// <summary>
/// 深海背景大鱼剪影：单向巡游，离水母过远销毁；
/// 在水母上方按冷却随机补新，避免刷太密。
/// 巡游根节点与带动画的模型分离，避免动画轨把位移写死。
/// </summary>
public class FishSilhouetteField : MonoBehaviour
{
    struct Fish
    {
        public Transform T;          // 巡游根（只负责位移朝向）
        public Material[] Mats;
        public float X;
        public float Speed;
        public float BobAmp;
        public float BobPhase;
        public float HomeY;
        public float HomeZ;
        public bool FaceRight;
        public float UniformScale;
        public Color Tint;
        public float YawOffset;
        public float TargetSize;
    }

    struct SpawnRecipe
    {
        public float TargetSize;
        public float Alpha;
        public float Z;
    }

    const int MaxFish = 3;
    const float CruiseRef = 2.8f;
    const float DespawnDist = 26f;
    const float SpawnAboveMin = 4.5f;
    const float SpawnAboveMax = 9.5f;
    const float SpawnIntervalMin = 12f;
    const float SpawnIntervalMax = 22f;
    const float InitialStagger = 2.0f;
    /// <summary>HomeY 缓慢跟上水母，避免上浮后鱼停在旧高度像卡住。</summary>
    const float HomeYFollow = 0.35f;

    static readonly SpawnRecipe[] Recipes =
    {
        new SpawnRecipe { TargetSize = 3.6f, Alpha = 0.50f, Z = 9.0f },
        new SpawnRecipe { TargetSize = 2.0f, Alpha = 0.38f, Z = 6.5f },
        new SpawnRecipe { TargetSize = 1.5f, Alpha = 0.34f, Z = 5.2f },
        new SpawnRecipe { TargetSize = 2.4f, Alpha = 0.40f, Z = 7.8f },
    };

    Fish[] _fish;
    Transform _follow;
    DepthZoneSystem _zones;
    Material _shared;
    GameObject _prefab;
    float _nextSpawnAt;
    int _spawnSeq;

    public void Bind(Transform follow, DepthZoneSystem zones)
    {
        _follow = follow;
        _zones = zones;

        // 换形态会再次 Bind：先清掉旧鱼，否则无人更新会“卡死”在场上
        ClearAllFish();

        _shared = SleepBugShaders.Unlit();
        if (_shared == null) return;

        _prefab = Resources.Load<GameObject>(SleepBugAssets.BigFish);
        if (_prefab == null)
            _prefab = Resources.Load<GameObject>(SleepBugAssets.BigFishFbxFallback);
        if (_prefab == null)
        {
            Debug.LogWarning("找不到 BigFish：" + SleepBugAssets.BigFish +
                             "，回退程序剪影。菜单：SleepBug → 接入 BigFish 剪影");
        }

        _fish = new Fish[MaxFish];
        _nextSpawnAt = Time.time + 1.2f;
        _spawnSeq = 0;

        TrySpawn(force: true);
        _nextSpawnAt = Time.time + InitialStagger + Random.Range(SpawnIntervalMin * 0.4f, SpawnIntervalMin);
        Debug.Log("背景鱼：距离销毁 + 上方低频补新，上限 " + MaxFish);
    }

    /// <summary>LateUpdate：在 Animator 之后写巡游根位移，避免动画轨覆盖。</summary>
    void LateUpdate()
    {
        if (_fish == null) return;

        Vector3 jelly = _follow != null ? _follow.position : Vector3.zero;
        float fogMul = FogMul();
        float dt = Time.deltaTime;
        float t = Time.time;

        for (int i = 0; i < _fish.Length; i++)
        {
            var f = _fish[i];
            if (f.T == null) continue;

            // 速度异常（损坏/未初始化）时强制给一个巡游速度，避免永远原地
            if (Mathf.Abs(f.Speed) < 0.01f)
                f.Speed = CruiseRef * (f.FaceRight ? 1f : -1f);

            f.X += f.Speed * dt;

            // 目标高度：保持相对水母的大致上方带
            float wantY = jelly.y + Mathf.Clamp(f.HomeY - jelly.y, SpawnAboveMin * 0.4f, SpawnAboveMax);
            f.HomeY = Mathf.Lerp(f.HomeY, wantY, 1f - Mathf.Exp(-HomeYFollow * dt));

            float y = f.HomeY + Mathf.Sin(t * 0.55f + f.BobPhase) * f.BobAmp;
            var pos = new Vector3(f.X, y, f.HomeZ);

            // 模型鱼用 yaw；程序剪影用子节点 ±X 翻转，根保持 identity
            var rot = Mathf.Abs(f.YawOffset) > 0.01f
                ? FaceRotation(f.FaceRight, f.YawOffset)
                : Quaternion.identity;
            f.T.SetPositionAndRotation(pos, rot);
            f.T.localScale = Vector3.one * f.UniformScale;

            ApplyTint(ref f, fogMul);

            float dx = pos.x - jelly.x;
            float dy = pos.y - jelly.y;
            if (dx * dx + dy * dy > DespawnDist * DespawnDist)
            {
                DestroyFish(i);
                _nextSpawnAt = Mathf.Max(_nextSpawnAt, Time.time + Random.Range(4f, 9f));
                continue;
            }

            _fish[i] = f;
        }

        if (Time.time >= _nextSpawnAt)
            TrySpawn(force: false);
    }

    void TrySpawn(bool force)
    {
        if (_fish == null) return;
        int slot = FindEmptySlot();
        if (slot < 0) return;
        if (!force && AliveCount() >= MaxFish) return;

        Vector3 jelly = _follow != null ? _follow.position : Vector3.zero;
        var recipe = Recipes[_spawnSeq % Recipes.Length];
        _spawnSeq++;

        if (_prefab != null)
            SpawnModel(slot, jelly, recipe);
        else
            SpawnMeshFallback(slot, jelly, recipe);

        _nextSpawnAt = Time.time + Random.Range(SpawnIntervalMin, SpawnIntervalMax);
    }

    int FindEmptySlot()
    {
        for (int i = 0; i < _fish.Length; i++)
            if (_fish[i].T == null) return i;
        return -1;
    }

    int AliveCount()
    {
        int n = 0;
        for (int i = 0; i < _fish.Length; i++)
            if (_fish[i].T != null) n++;
        return n;
    }

    void ClearAllFish()
    {
        if (_fish == null) return;
        for (int i = 0; i < _fish.Length; i++)
            DestroyFish(i);
        _fish = null;
    }

    void DestroyFish(int i)
    {
        if (_fish == null || i < 0 || i >= _fish.Length) return;
        var f = _fish[i];
        if (f.Mats != null)
        {
            for (int m = 0; m < f.Mats.Length; m++)
                if (f.Mats[m] != null) Destroy(f.Mats[m]);
        }
        if (f.T != null) Destroy(f.T.gameObject);
        _fish[i] = default;
    }

    void SpawnModel(int i, Vector3 jelly, SpawnRecipe recipe)
    {
        // 巡游根：只做位移/朝向；模型挂子节点播动画，避免根位移曲线把鱼钉死
        var cruise = new GameObject("BigFishCruise_" + i).transform;
        cruise.SetParent(null, true);

        var go = Object.Instantiate(_prefab, cruise, false);
        go.name = "Model";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        EnsureSwimAnim(go);

        float meshSize = MeasureSize(go);
        float uniform = recipe.TargetSize / Mathf.Max(meshSize, 0.01f);
        bool faceRight = Random.value > 0.45f;
        float yawOffset = 90f;

        PlaceNew(jelly, recipe, faceRight, out float x, out float y, out float z);

        var col = new Color(0.02f, 0.05f, 0.09f, recipe.Alpha);
        var mats = ApplySilhouetteMats(go, col);
        float speedMag = CruiseRef / Mathf.Max(recipe.TargetSize * 0.72f, 1.0f);

        cruise.localScale = Vector3.one * uniform;
        cruise.SetPositionAndRotation(new Vector3(x, y, z), FaceRotation(faceRight, yawOffset));

        _fish[i] = new Fish
        {
            T = cruise,
            Mats = mats,
            X = x,
            Speed = speedMag * (faceRight ? 1f : -1f),
            BobAmp = Random.Range(0.08f, 0.20f),
            BobPhase = Random.value * 10f,
            HomeY = y,
            HomeZ = z,
            FaceRight = faceRight,
            UniformScale = uniform,
            Tint = col,
            YawOffset = yawOffset,
            TargetSize = recipe.TargetSize
        };
    }

    static void EnsureSwimAnim(GameObject go)
    {
        var anim = go.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = go.AddComponent<Animator>();
        anim.enabled = true;
        anim.applyRootMotion = false;
        anim.updateMode = AnimatorUpdateMode.Normal;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        anim.speed = Random.Range(0.85f, 1.15f);

        if (anim.runtimeAnimatorController == null)
        {
            var ctrl = Resources.Load<RuntimeAnimatorController>("Characters/BigFish/BigFish");
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        }

        if (anim.runtimeAnimatorController != null)
            anim.Play(0, 0, Random.value);
    }

    void SpawnMeshFallback(int i, Vector3 jelly, SpawnRecipe recipe)
    {
        if (_shared == null) return;
        var mesh = recipe.TargetSize > 2.5f
            ? SleepBugPrims.SharkSilhouetteMesh()
            : SleepBugPrims.FishSilhouetteMesh();
        var mat = new Material(_shared);
        var col = new Color(0.02f, 0.05f, 0.09f, recipe.Alpha);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        mat.color = col;

        var cruise = new GameObject("FishSilhouetteCruise_" + i).transform;
        var go = SleepBugPrims.Mesh("FishSilhouette", mesh, mat);
        go.transform.SetParent(cruise, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;

        bool faceRight = Random.value > 0.45f;
        PlaceNew(jelly, recipe, faceRight, out float x, out float y, out float z);
        float scale = recipe.TargetSize;
        float speedMag = CruiseRef / Mathf.Max(scale * 0.72f, 1.0f);
        // 程序剪影用负 X 翻转；巡游根统一朝向，子节点再翻
        go.transform.localScale = new Vector3(faceRight ? 1f : -1f, 1f, 1f);
        cruise.localScale = Vector3.one * scale;
        cruise.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.identity);

        _fish[i] = new Fish
        {
            T = cruise,
            Mats = new[] { mat },
            X = x,
            Speed = speedMag * (faceRight ? 1f : -1f),
            BobAmp = Random.Range(0.08f, 0.22f),
            BobPhase = Random.value * 10f,
            HomeY = y,
            HomeZ = z,
            FaceRight = faceRight,
            UniformScale = scale,
            Tint = col,
            YawOffset = 0f,
            TargetSize = recipe.TargetSize
        };
    }

    static void PlaceNew(Vector3 jelly, SpawnRecipe recipe, bool faceRight,
        out float x, out float y, out float z)
    {
        y = jelly.y + Random.Range(SpawnAboveMin, SpawnAboveMax);
        z = jelly.z + recipe.Z + Random.Range(-0.8f, 0.8f);
        float side = Random.Range(2.5f, 6.5f);
        x = jelly.x + (faceRight ? -side : side);
    }

    float FogMul()
    {
        if (_zones == null) return 1f;
        float d = DriftSystem.Instance != null ? DriftSystem.Instance.Depth : -90000f;
        return Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(-20000f, -90000f, d));
    }

    static void ApplyTint(ref Fish f, float fogMul)
    {
        if (f.Mats == null) return;
        var c = f.Tint;
        c.a = f.Tint.a * fogMul;
        for (int m = 0; m < f.Mats.Length; m++)
        {
            if (f.Mats[m] == null) continue;
            if (f.Mats[m].HasProperty("_BaseColor")) f.Mats[m].SetColor("_BaseColor", c);
            if (f.Mats[m].HasProperty("_Color")) f.Mats[m].SetColor("_Color", c);
        }
    }

    Material[] ApplySilhouetteMats(GameObject root, Color col)
    {
        var rends = root.GetComponentsInChildren<Renderer>(true);
        var list = new System.Collections.Generic.List<Material>(rends.Length);
        foreach (var r in rends)
        {
            var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++)
            {
                var m = new Material(_shared);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                m.color = col;
                m.renderQueue = 2900;
                mats[i] = m;
                list.Add(m);
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return list.ToArray();
    }

    static float MeasureSize(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return 1f;
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
    }

    static Quaternion FaceRotation(bool faceRight, float yawOffset)
    {
        float yaw = (faceRight ? 90f : -90f) + yawOffset;
        return Quaternion.Euler(0f, yaw, 0f);
    }

    void OnDestroy()
    {
        ClearAllFish();
        if (_shared != null) Destroy(_shared);
    }
}
