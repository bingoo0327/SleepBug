using UnityEngine;

/// <summary>
/// 深度奇观单片剪影：弹窗之后在角色下方渐现；固定世界坐标（身后 + 略偏左右）；
/// 角色继续上浮、剪影落到镜头底外后销毁。
/// 贴图规范：正方 256×256；方片 UV 0–1。
/// </summary>
public class WonderSilhouetteField : MonoBehaviour
{
    /// <summary>角色比剪影高出这么多（米）后，视为已出镜头下方，销毁。</summary>
    public static float DespawnBelowY = 14f;
    public static float FadeInDur = 1.4f;

    /// <summary>暗涌岩柱改走 3D 模型；回退只需改 false（其它 20 个奇观不受影响）。</summary>
    public static bool UseModelForAbPillar = false;

    /// <summary>奇观统一走 Resources/Wonders/Prefab/&lt;Id&gt; 三层 Prefab；默认开启，缺 Prefab 时回退原路径。</summary>
    public static bool UsePrefabForWonders = true;

    Transform _follow;
    WonderCodex.Entry _entry;
    Material _mat;
    Color _tintTarget;
    float _fadeT;
    bool _fading;
    bool _isModel; // 3D 模型实例：不做 alpha 渐隐（URP Unlit 为 opaque）

    /// <summary>正式流程：角色下方渐现（奖励/弹窗已由 WonderDirector 处理）。</summary>
    public static WonderSilhouetteField CreateBelow(Transform follow, WonderCodex.Entry entry)
    {
        return CreateInternal(follow, entry, previewNear: false);
    }

    /// <summary>调试预览：角色下方近处渐现。</summary>
    public static WonderSilhouetteField CreatePreview(Transform follow, WonderCodex.Entry entry)
    {
        return CreateInternal(follow, entry, previewNear: true);
    }

    static WonderSilhouetteField CreateInternal(Transform follow, WonderCodex.Entry entry, bool previewNear)
    {
        // 新方案开关：优先用三层 Prefab 骨架；找不到则继续走原有 2D/3D 路径。
        if (UsePrefabForWonders)
        {
            var prefabField = BuildPrefabInternal(follow, entry, previewNear);
            if (prefabField != null) return prefabField;
            Debug.LogWarning("[Wonder] 缺 Prefab，回退原路径：" + entry.Id);
        }

        // 「暗涌岩柱」优先用 3D 模型；加载失败则继续走原 2D 剪影兜底。
        if (entry.Id == "wonder_ab_pillar" && UseModelForAbPillar)
        {
            var model = BuildModelInternal(follow, entry, previewNear);
            if (model != null) return model;
            Debug.LogWarning("[Wonder] 3D 模型不可用，回退 2D 剪影：" + entry.Id);
        }

        var tex = LoadWonderTex(entry.Id);
        if (tex == null)
        {
            Debug.LogWarning("[Wonder] 缺剪影 PNG：" + entry.Id + "（Resources/UI/Wonders/）");
            return null;
        }

        float levelAlpha = LevelAlpha(entry.Level);
        float fog = FogMul();
        float a = Mathf.Clamp01(levelAlpha * fog * (previewNear ? 1.55f : 1f));
        var tint = new Color(0.04f, 0.08f, 0.12f, a);
        var mat = MakeWonderMat(tex, new Color(tint.r, tint.g, tint.b, 0f));
        if (mat == null) return null;

        float size = 3.6f - (entry.Level - 1) * 0.5f; // L1 大 ~3.6，L5 小 ~1.6（相对上轮再缩 50%）
        if (previewNear) size = Mathf.Max(size, 2.8f);

        // 单片：角色下方身后（不在头顶），可左右偏一点；相对旧版整体上移
        Vector3 jelly = follow != null ? follow.position : Vector3.zero;
        float yBelow = previewNear ? Random.Range(1.0f, 2.0f) : Random.Range(1.8f, 4.0f);
        float zBehind = previewNear ? Random.Range(4.5f, 6.0f) : Random.Range(5.5f, 9.5f);
        float flip = Random.value < 0.5f ? 1f : -1f;
        float xOff = flip * Random.Range(0.35f, 1.1f);

        var go = SleepBugPrims.Quad("Wonder_" + entry.Id, mat);
        go.transform.position = new Vector3(
            jelly.x + xOff,
            jelly.y - yBelow,
            jelly.z + zBehind);
        go.transform.localScale = Vector3.one * size;
        go.transform.rotation = Quaternion.identity;
        mat.renderQueue = 2450;

        var wf = go.AddComponent<WonderSilhouetteField>();
        wf._follow = follow;
        wf._entry = entry;
        wf._mat = mat;
        wf._tintTarget = tint;
        wf._fading = true;
        wf._fadeT = 0f;
        return wf;
    }

    /// <summary>
    /// Prefab 骨架版剪影：Resources/Wonders/Prefab/&lt;Id&gt;，根节点原点为贴图底边中心。
    /// x 偏移 / 身后 z 复用现有 2D 剪影；y 取现有 2D 剪影底边（原中心 y − 原半高），不缩放、不额外旋转。
    /// 不做 alpha 逐帧渐隐（交给美术）；销毁仍由 LateUpdate 的 DespawnBelowY 统一处理。
    /// </summary>
    static WonderSilhouetteField BuildPrefabInternal(Transform follow, WonderCodex.Entry entry, bool previewNear)
    {
        var prefab = Resources.Load<GameObject>("Wonders/Prefab/" + entry.Id);
        if (prefab == null) return null;

        var go = Object.Instantiate(prefab);
        go.name = "WonderPrefab_" + entry.Id;

        // x 偏移 / 角色下方中心 y / 身后 z 沿用现有 2D 剪影。
        Vector3 jelly = follow != null ? follow.position : Vector3.zero;
        float yBelow = previewNear ? Random.Range(1.0f, 2.0f) : Random.Range(1.8f, 4.0f);
        float zBehind = previewNear ? Random.Range(4.5f, 6.0f) : Random.Range(5.5f, 9.5f);
        float flip = Random.value < 0.5f ? 1f : -1f;
        float xOff = flip * Random.Range(0.35f, 1.1f);

        // 现有 2D 剪影是中心锚点 + 整体缩放 size；其底边 = 中心 y − size/2。
        float size = 3.6f - (entry.Level - 1) * 0.5f;
        if (previewNear) size = Mathf.Max(size, 2.8f);
        float bottomY = (jelly.y - yBelow) - size * 0.5f;

        go.transform.position = new Vector3(
            jelly.x + xOff,
            bottomY,
            jelly.z + zBehind);
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var wf = go.AddComponent<WonderSilhouetteField>();
        wf._follow = follow;
        wf._entry = entry;
        wf._fading = false; // Prefab 分支不做 alpha 渐隐
        return wf;
    }

    /// <summary>
    /// 3D 模型版剪影：从 Resources/Models/Wonders/&lt;Id&gt; 实例化，高度占屏幕 60%，
    /// 底边贴屏幕底，角色上浮出镜后销毁。任何一步失败返回 null 交给 2D 兜底。
    /// </summary>
    static WonderSilhouetteField BuildModelInternal(Transform follow, WonderCodex.Entry entry, bool previewNear)
    {
        var prefab = Resources.Load<GameObject>("Models/Wonders/" + entry.Id);
        if (prefab == null)
        {
            Debug.LogWarning("[Wonder] 缺 3D 模型：Resources/Models/Wonders/" + entry.Id);
            return null;
        }

        var go = Object.Instantiate(prefab);
        go.name = "WonderModel_" + entry.Id;

        var cam = Camera.main;
        if (cam == null)
        {
            Destroy(go);
            return null;
        }

        // 模型正面朝 -Z，正对相机。注意保留 FBX 导入自带的轴转换旋转（根节点约 -90°X），
        // 在其之上叠加世界 Y 轴 180°，否则模型会躺倒。
        go.transform.position = Vector3.zero;
        Quaternion baseRot = go.transform.rotation;
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * baseRot;
        Vector3 baseScale = go.transform.localScale;

        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0)
        {
            Destroy(go);
            return null;
        }
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        if (b.size.y <= 1e-4f)
        {
            Destroy(go);
            return null;
        }

        // 沿用旧版左右偏移 / 身后距离
        Vector3 jelly = follow != null ? follow.position : Vector3.zero;
        float flip = Random.value < 0.5f ? 1f : -1f;
        float xOff = flip * Random.Range(0.35f, 1.1f);
        float zBehind = previewNear ? Random.Range(4.5f, 6.0f) : Random.Range(5.5f, 9.5f);
        Vector3 pos = new Vector3(jelly.x + xOff, 0f, jelly.z + zBehind);

        // 模型所在 z 处的可视高度与视口中心 y
        float visibleH;
        float centerY;
        if (cam.orthographic)
        {
            visibleH = 2f * cam.orthographicSize;
            centerY = cam.transform.position.y;
        }
        else
        {
            float dist = Mathf.Abs(Vector3.Dot(pos - cam.transform.position, cam.transform.forward));
            visibleH = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            centerY = (cam.transform.position + cam.transform.forward * dist).y;
        }

        float targetH = 0.6f * visibleH;           // 占屏幕高度 60%
        float scale = targetH / b.size.y;

        // 让缩放后的包围盒底边贴屏幕底
        float bottomLocalY = b.min.y * scale;
        pos.y = (centerY - visibleH * 0.5f) - bottomLocalY;

        go.transform.position = pos;
        go.transform.localScale = baseScale * scale;

        // 每个实例独立材质（不共用）
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        Material mat = shader != null ? new Material(shader) : SleepBugShaders.Unlit();
        if (mat == null)
        {
            Destroy(go);
            return null;
        }
        var col = new Color(0.039f, 0.078f, 0.110f, 1f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        mat.color = col;
        mat.renderQueue = 2450;
        for (int i = 0; i < rends.Length; i++)
        {
            var slots = rends[i].sharedMaterials;
            for (int j = 0; j < slots.Length; j++) slots[j] = mat;
            rends[i].sharedMaterials = slots;
        }

        var wf = go.AddComponent<WonderSilhouetteField>();
        wf._follow = follow;
        wf._entry = entry;
        wf._mat = mat;
        wf._isModel = true;
        wf._fading = false; // 立即可见，不做 alpha 渐隐
        return wf;
    }

    static Texture LoadWonderTex(string id)
    {
        string path = SleepBugAssets.WonderSilhouette(id);
        var sp = Resources.Load<Sprite>(path);
        if (sp != null && sp.texture != null) return sp.texture;
        return Resources.Load<Texture2D>(path);
    }

    static Material MakeWonderMat(Texture tex, Color tint)
    {
        var mat = SleepBugShaders.IconSprite();
        if (mat == null) mat = SleepBugShaders.SpritesDefault();
        if (mat == null) mat = SleepBugShaders.Unlit();
        if (mat == null) return null;

        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        mat.mainTexture = tex;
        ApplyTint(mat, tint);
        if (mat.HasProperty("_Fade")) mat.SetFloat("_Fade", 1f);
        mat.renderQueue = 3000;
        return mat;
    }

    static void ApplyTint(Material mat, Color tint)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        mat.color = tint;
    }

    void LateUpdate()
    {
        if (!_isModel && _fading && _mat != null)
        {
            _fadeT += Time.deltaTime;
            float u = Mathf.Clamp01(_fadeT / Mathf.Max(0.05f, FadeInDur));
            // smoothstep
            u = u * u * (3f - 2f * u);
            var c = _tintTarget;
            c.a = _tintTarget.a * u;
            ApplyTint(_mat, c);
            if (u >= 1f) _fading = false;
        }

        if (_follow == null) return;
        Vector3 jelly = _follow.position;

        // 剪影在角色下方：角色继续上浮、相对间距过大后出镜销毁
        if (jelly.y - transform.position.y > DespawnBelowY)
            Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
        _mat = null;
    }

    static float LevelAlpha(int level)
    {
        switch (level)
        {
            case 1: return 0.55f;
            case 2: return 0.50f;
            case 3: return 0.46f;
            case 4: return 0.42f;
            case 5: return 0.38f;
            default: return 0.48f;
        }
    }

    static float FogMul()
    {
        float d = DriftSystem.Instance != null ? DriftSystem.Instance.Depth : -90000f;
        return Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(-20000f, -90000f, d));
    }
}
