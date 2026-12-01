using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 奇观贴图「B 方案」：纯形状掩码 + 共享渐变条 a01 8×512（SleepBug/WonderFade）。
/// 菜单：
///   SleepBug/奇观/B方案 生成材质球
///   SleepBug/奇观/B方案 生成缺失 Prefab
///   SleepBug/奇观/B方案 应用到 Prefab
///   SleepBug/奇观/B方案 回退到原材质
/// 原 M_wonder_*.mat 只读复用，绝不修改/删除。
/// </summary>
public static class WonderFadeB
{
    const string ShapeDir = "Assets/Art/Wonders2D/Shape";
    const string RampDir = "Assets/Art/Wonders2D/Ramp";
    const string MatDirB = "Assets/Art/Wonders2D/Materials/B";
    const string MatDirOrig = "Assets/Art/Wonders2D/Materials";
    const string PrefabDir = "Assets/Resources/Wonders/Prefab";
    const string ShaderName = "SleepBug/WonderFade";

    const int ShapeMaxSize = 512;
    const int RampMaxSize = 512;

    // 30 个材质共用同一根渐变条（a01，8×512，顶部白 → 底部近黑）。
    static readonly string SharedRampPath = RampDir + "/wonder_ramp_a01.png";

    static readonly string[] Ids =
    {
        "sl_reefflat", "sl_kelp", "sl_coral",
        "dn_buoy", "dn_whalefall", "dn_irongang",
        "tw_freighter", "tw_flydutch", "tw_pirate",
        "ut_ridge", "ut_coralfossil", "ut_brinepool", "ut_blacksmoker", "ut_bronzetree", "ut_volcano",
        "mn_saltsnow", "mn_moai", "mn_disc", "mn_monolith", "mn_plesiosaur", "mn_beacon",
        "ab_pillar", "ab_glasssponge", "ab_nodule", "ab_hydrate", "ab_gears", "ab_heart",
        "sf_reefedge", "sf_spray", "sf_daybreak",
    };

    // 与 WonderPrefabGenerator 完全一致：直接写 0–255 归一化值，不做 sRGB/Linear 转换。
    static readonly Color BaseColor = new Color(0.121569f, 0.121569f, 0.121569f, 1f);

    static string ShapePath(string id) => ShapeDir + "/wonder_" + id + "_shape.png";
    static string MatPathB(string id) => MatDirB + "/M_wonder_" + id + "_B.mat";
    static string MatPathOrig(string id) => MatDirOrig + "/M_wonder_" + id + ".mat";

    // ———————————————————————————————————————————————
    // 1) 材质球生成（含导入设置 + 回读校验）
    // ———————————————————————————————————————————————
    [MenuItem("SleepBug/奇观/B方案 生成材质球", false, 70)]
    public static void GenerateMaterials()
    {
        var shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError("[WonderB] 找不到 Shader：" + ShaderName);
            return;
        }

        EnsureFolder(MatDirB);

        int shapeOk = ApplyAllImportSettings(reimport: true);
        VerifyImportSettings();

        int made = 0;
        var missing = new List<string>();

        // 共享 ramp 只加载一次，30 个材质都指向它。
        var sharedRamp = AssetDatabase.LoadAssetAtPath<Texture2D>(SharedRampPath);
        if (sharedRamp == null) missing.Add(SharedRampPath);

        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            var shape = AssetDatabase.LoadAssetAtPath<Texture2D>(ShapePath(id));
            if (shape == null) missing.Add(ShapePath(id));
            if (shape == null || sharedRamp == null) continue;

            if (CreateOrUpdateMaterial(shader, id, shape, sharedRamp)) made++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (missing.Count > 0)
            Debug.LogError("[WonderB] 缺贴图 " + missing.Count + " 张：\n" + string.Join("\n", missing));
        Debug.Log("[WonderB] 生成材质球完成：成功 " + made + " / " + Ids.Length +
                  "（shape 导入回读 " + shapeOk + "/" + Ids.Length + " + ramp 1/1，详见上方回读校验）");
    }

    static bool CreateOrUpdateMaterial(Shader shader, string id, Texture2D shape, Texture2D ramp)
    {
        string path = MatPathB(id);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = mat == null;
        if (isNew) mat = new Material(shader);
        else if (mat.shader != shader) mat.shader = shader;

        if (!mat.HasProperty("_BaseMap"))
        {
            Debug.LogError("[WonderB] Shader 缺属性 _BaseMap：" + path);
            return false;
        }

        mat.SetTexture("_BaseMap", shape);
        mat.SetTexture("_RampTex", ramp);
        mat.SetColor("_BaseColor", BaseColor);
        mat.SetFloat("_FadeStart", 0f);
        mat.SetFloat("_FadeEnd", 1f);
        mat.SetFloat("_FadePower", 1f);
        mat.SetFloat("_Opacity", 1f);
        mat.SetFloat("_AlphaCut", 0.025f);

        // 照现有 M_wonder_*.mat 的透明设置显式写入。
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);      // 5
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); // 10
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", (float)CullMode.Off);                // 0
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 2450;
        mat.enableInstancing = false;

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
        return true;
    }

    // ———————————————————————————————————————————————
    // 2) 应用到 Prefab
    // ———————————————————————————————————————————————
    [MenuItem("SleepBug/奇观/B方案 应用到 Prefab", false, 71)]
    public static void ApplyToPrefabs()
    {
        int ok = 0;
        var bad = new List<string>();
        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPathB(id));
            if (mat == null)
            {
                bad.Add("缺材质 " + MatPathB(id));
                continue;
            }
            int n = ReplacePrefabMaterial(id, mat, "B");
            if (n > 0) ok++;
            else bad.Add("Prefab 缺层或文件 " + PrefabAssetPath(id));
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (bad.Count > 0)
            Debug.LogWarning("[WonderB] 应用到 Prefab 有 " + bad.Count + " 项异常：\n" + string.Join("\n", bad));
        Debug.Log("[WonderB] 应用到 Prefab 完成：" + ok + "/" + Ids.Length + " 已指向 B 材质。");
    }

    // ———————————————————————————————————————————————
    // 3) 回退到原材质
    // ———————————————————————————————————————————————
    [MenuItem("SleepBug/奇观/B方案 回退到原材质", false, 72)]
    public static void RevertToOriginals()
    {
        int ok = 0;
        var bad = new List<string>();
        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPathOrig(id));
            if (mat == null)
            {
                bad.Add("缺原材质 " + MatPathOrig(id));
                continue;
            }
            int n = ReplacePrefabMaterial(id, mat, "原");
            if (n > 0) ok++;
            else bad.Add("Prefab 缺层或文件 " + PrefabAssetPath(id));
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (bad.Count > 0)
            Debug.LogWarning("[WonderB] 回退有 " + bad.Count + " 项异常：\n" + string.Join("\n", bad));
        Debug.Log("[WonderB] 回退完成：" + ok + "/" + Ids.Length + " 已指回原材质。");
    }

    /// <summary>实际预制体文件名兼容两种：wonder_&lt;id&gt;.prefab（现有生成器）与 &lt;id&gt;.prefab。</summary>
    static string PrefabAssetPath(string id)
    {
        string a = PrefabDir + "/wonder_" + id + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(a) != null) return a;
        string b = PrefabDir + "/" + id + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(b) != null) return b;
        return a;
    }

    // 兼容单层 layer_body（新）与旧层名 layer_mid；按顺序取第一个命中的层。
    static readonly string[] LayerNames = { "layer_body", "layer_mid" };

    /// <summary>把根下第一个命中层 Renderer 的 sharedMaterial 换成 mat；返回替换的层数（0 表示失败）。</summary>
    static int ReplacePrefabMaterial(string id, Material mat, string label)
    {
        string path = PrefabAssetPath(id);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            return 0;

        var root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) return 0;

        int replaced = 0;
        try
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            Transform layer = null;
            for (int l = 0; l < LayerNames.Length && layer == null; l++)
            {
                for (int t = 0; t < all.Length; t++)
                {
                    if (all[t].name == LayerNames[l]) { layer = all[t]; break; }
                }
            }

            if (layer == null)
            {
                Debug.LogWarning("[WonderB] " + path + " 找不到任何层（" + string.Join(" / ", LayerNames) + "）");
                return 0;
            }

            var r = layer.GetComponent<Renderer>();
            if (r == null)
            {
                Debug.LogWarning("[WonderB] " + path + " 的 " + layer.name + " 无 Renderer");
                return 0;
            }

            r.sharedMaterial = mat;
            replaced = 1;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return replaced;
    }

    // ———————————————————————————————————————————————
    // 4) 一次性迁移：三层 → 单层 layer_body（幂等）
    // ———————————————————————————————————————————————
    [MenuItem("SleepBug/奇观/收敛为单层", false, 73)]
    public static void CollapseToSingleLayer()
    {
        int changed = 0;
        int already = 0;
        var bad = new List<string>();

        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            string path = PrefabAssetPath(id);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                bad.Add("缺 Prefab：" + path);
                continue;
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
            {
                bad.Add("无法加载：" + path);
                continue;
            }

            bool dirty = false;
            try
            {
                Transform body = FindChildByName(root.transform, "layer_body");
                Transform mid = FindChildByName(root.transform, "layer_mid");

                // 优先保留已有的 layer_body；否则把 layer_mid 改名。
                if (body == null && mid != null)
                {
                    mid.name = "layer_body";
                    body = mid;
                    dirty = true;
                }

                if (body == null)
                {
                    bad.Add("无 layer_body / layer_mid：" + path);
                    continue;
                }

                // 删除根下除 layer_body 外的所有 layer_* 子对象（含旧 layer_far/near 与
                // 历史重复项如 "layer_mid (1)"），保证最终只剩一层渲染对象。
                for (int c = root.transform.childCount - 1; c >= 0; c--)
                {
                    var child = root.transform.GetChild(c);
                    if (child == body) continue;
                    if (!child.name.StartsWith("layer_", System.StringComparison.Ordinal)) continue;
                    Object.DestroyImmediate(child.gameObject);
                    dirty = true;
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changed++;
                }
                else
                {
                    already++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (bad.Count > 0)
            Debug.LogWarning("[WonderB] 收敛为单层有 " + bad.Count + " 项异常：\n" + string.Join("\n", bad));
        Debug.Log("[WonderB] 收敛为单层完成：改动 " + changed + "，已是单层 " + already + "，总计 " + Ids.Length);
    }

    // ———————————————————————————————————————————————
    // 5) 生成缺失 Prefab（仅新建缺失项，结构同现有单层 Prefab）
    // ———————————————————————————————————————————————
    [MenuItem("SleepBug/奇观/B方案 生成缺失 Prefab", false, 74)]
    public static void GenerateMissingPrefabs()
    {
        int created = 0;
        int skipped = 0;
        var failed = new List<string>();

        Mesh quad = GetBuiltinQuadMesh();
        if (quad == null)
        {
            Debug.LogError("[WonderB] 无法获取内置 Quad Mesh");
            return;
        }

        EnsureFolder(PrefabDir);

        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            string path = PrefabAssetPath(id);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                skipped++;
                continue;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPathB(id));
            if (mat == null)
            {
                Debug.LogError("[WonderB] 缺 B 材质，未生成 Prefab：" + MatPathB(id));
                failed.Add(id);
                continue;
            }

            int level = 1;
            var entry = WonderCodex.Find("wonder_" + id);
            if (string.IsNullOrEmpty(entry.Id))
                Debug.LogWarning("[WonderB] WonderCodex 找不到 wonder_" + id + "，Level 按 1 处理。");
            else
                level = entry.Level;

            if (CreateSingleLayerPrefab(id, level, mat, quad)) created++;
            else failed.Add(id);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (failed.Count > 0)
            Debug.LogError("[WonderB] 生成缺失 Prefab 失败 " + failed.Count + " 项：\n" + string.Join("\n", failed));
        Debug.Log("[WonderB] 生成缺失 Prefab 完成：新建 " + created + " / 跳过 " + skipped + " / 总计 " + Ids.Length);
    }

    static bool CreateSingleLayerPrefab(string id, int level, Material mat, Mesh quad)
    {
        // 与既有单层 Prefab 同尺寸：L1=3.6 / L2=3.1 / L3=2.6 / L4=2.1 / L5=1.6。
        float baseSize = 3.6f - (level - 1) * 0.5f;
        float baseY = baseSize * 0.5f;

        var root = new GameObject("wonder_" + id);
        try
        {
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var layer = new GameObject("layer_body");
            layer.transform.SetParent(root.transform, false);
            layer.transform.localPosition = new Vector3(0f, baseY, 0f);
            layer.transform.localRotation = Quaternion.identity;
            layer.transform.localScale = new Vector3(baseSize, baseSize, 1f);

            var mf = layer.AddComponent<MeshFilter>();
            mf.sharedMesh = quad;

            var mr = layer.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            string path = PrefabDir + "/wonder_" + id + ".prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (saved == null)
            {
                Debug.LogError("[WonderB] 保存 Prefab 失败：" + path);
                return false;
            }
            return true;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static Mesh GetBuiltinQuadMesh()
    {
        // 用 CreatePrimitive 取内置 Quad 的共享 Mesh，再删掉临时对象（含自带 Collider）。
        var temp = GameObject.CreatePrimitive(PrimitiveType.Quad);
        try
        {
            var col = temp.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mf = temp.GetComponent<MeshFilter>();
            return mf != null ? mf.sharedMesh : null;
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
    }

    static Transform FindChildByName(Transform root, string name)
    {
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == name) return all[i];
        }
        return null;
    }

    // ———————————————————————————————————————————————
    // 导入设置
    // ———————————————————————————————————————————————
    /// <summary>对 30 张 shape + 1 张共享 ramp 强制导入设置；返回本次重导成功的 shape 张数。</summary>
    static int ApplyAllImportSettings(bool reimport)
    {
        int n = 0;
        for (int i = 0; i < Ids.Length; i++)
        {
            if (ApplyOneSetting(ShapePath(Ids[i]), isRamp: false, reimport)) n++;
        }
        ApplyOneSetting(SharedRampPath, isRamp: true, reimport);
        return n;
    }

    static bool ApplyOneSetting(string path, bool isRamp, bool reimport)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            Debug.LogError("[WonderB] 无法读取贴图导入器：" + path);
            return false;
        }

        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = false;                 // 线性掩码
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.maxTextureSize = isRamp ? RampMaxSize : ShapeMaxSize;
        ti.mipmapEnabled = true;
        ti.alphaSource = TextureImporterAlphaSource.None;
        ti.alphaIsTransparency = false;
        ti.npotScale = TextureImporterNPOTScale.None;      // 宽高不裁
        ti.textureCompression = isRamp
            ? TextureImporterCompression.Uncompressed        // 共享 ramp a01 8×512
            : TextureImporterCompression.Compressed;         // shape 用压缩
        ti.isReadable = false;
        ti.anisoLevel = 1;

        // 清掉可能存在的平台覆盖，避免 Default 设置被覆盖。
        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "DefaultTexturePlatform",
            overridden = false,
            maxTextureSize = isRamp ? RampMaxSize : ShapeMaxSize,
            format = TextureImporterFormat.Automatic,
            compressionQuality = 50,
        });

        if (reimport) ti.SaveAndReimport();
        else EditorUtility.SetDirty(ti);
        return true;
    }

    /// <summary>全量回读，逐项核对；返回完全合规的贴图数，并打印不合规清单。</summary>
    public static int VerifyImportSettings()
    {
        var bad = new List<string>();
        int shapeOk = 0;
        int rampOk = 0;

        for (int i = 0; i < Ids.Length; i++)
            shapeOk += VerifyOne(ShapePath(Ids[i]), isRamp: false, bad);
        rampOk += VerifyOne(SharedRampPath, isRamp: true, bad);

        if (bad.Count == 0)
            Debug.Log("[WonderB] 导入回读：shape " + shapeOk + "/" + Ids.Length + " + ramp " + rampOk + "/1 张设置生效（shape sRGB off / Clamp / 512 / mip on / alpha none / compressed；共享 ramp a01 sRGB off / Clamp / 512 / mip on / alpha none / uncompressed）。");
        else
            Debug.LogError("[WonderB] 导入回读发现 " + bad.Count + " 张不合规：\n" + string.Join("\n", bad));

        return shapeOk + rampOk;
    }

    static int VerifyOne(string path, bool isRamp, List<string> bad)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            bad.Add(path + "（无导入器）");
            return 0;
        }

        var issues = new List<string>();
        if (ti.textureType != TextureImporterType.Default) issues.Add("type=" + ti.textureType);
        if (ti.sRGBTexture) issues.Add("sRGB=true");
        if (ti.wrapMode != TextureWrapMode.Clamp) issues.Add("wrap=" + ti.wrapMode);
        int want = isRamp ? RampMaxSize : ShapeMaxSize;
        if (ti.maxTextureSize != want) issues.Add("maxSize=" + ti.maxTextureSize);
        if (!ti.mipmapEnabled) issues.Add("mip=off");
        if (ti.alphaSource != TextureImporterAlphaSource.None) issues.Add("alphaSource=" + ti.alphaSource);
        if (ti.npotScale != TextureImporterNPOTScale.None) issues.Add("npot=" + ti.npotScale);
        var wantComp = isRamp ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
        if (ti.textureCompression != wantComp) issues.Add("compression=" + ti.textureCompression);

        if (issues.Count == 0) return 1;
        bad.Add(path + " → " + string.Join(", ", issues));
        return 0;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = System.IO.Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    /// <summary>新建/重新导入到 Shape、Ramp 目录的 PNG 自动套用 B 方案设置。</summary>
    class Postprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            bool shape = p.StartsWith(ShapeDir + "/", System.StringComparison.OrdinalIgnoreCase);
            bool ramp = p.StartsWith(RampDir + "/", System.StringComparison.OrdinalIgnoreCase);
            if (!shape && !ramp) return;
            if (!p.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = ramp ? RampMaxSize : ShapeMaxSize;
            ti.mipmapEnabled = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = ramp
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.Compressed;
        }
    }
}
