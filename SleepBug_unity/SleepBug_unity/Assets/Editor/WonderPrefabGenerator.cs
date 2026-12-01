using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 21 个奇观 2D 骨架批量生成器：每个 Id 生成一张 URP Unlit 材质 + 单层 Quad Prefab。
/// 菜单：SleepBug/奇观/生成 21 个 Prefab。
/// 幂等：材质复用并刷新参数；Prefab 覆盖同名文件。
/// </summary>
public static class WonderPrefabGenerator
{
    const string MatDir = "Assets/Art/Wonders2D/Materials";
    const string PrefabDir = "Assets/Resources/Wonders/Prefab";
    const string TexDir = "Assets/Resources/UI/Wonders";

    // 统一基色：Inspector 显示 RGB(37,42,58) / Hex 252A3A。
    // 直接写 0–255 归一化值，不做任何 sRGB/Linear 转换（Inspector 按存储值 ×255 显示）。
    static readonly Color BaseColor = new Color(37f / 255f, 42f / 255f, 58f / 255f, 1f);

    [MenuItem("SleepBug/奇观/生成 21 个 Prefab")]
    public static void GenerateAll()
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            Debug.LogError("[WonderPrefab] 找不到 Shader: Universal Render Pipeline/Unlit");
            return;
        }

        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Art/Wonders2D");
        EnsureFolder(MatDir);
        EnsureFolder("Assets/Resources/Wonders");
        EnsureFolder(PrefabDir);

        Mesh quad = GetBuiltinQuadMesh();
        if (quad == null)
        {
            Debug.LogError("[WonderPrefab] 无法获取内置 Quad Mesh");
            return;
        }

        int ok = 0;
        int fail = 0;
        var entries = WonderCodex.Entries;
        for (int i = 0; i < entries.Length; i++)
        {
            string id = entries[i].Id;
            string texPath = TexDir + "/" + id + ".png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                Debug.LogError("[WonderPrefab] 缺贴图：" + texPath);
                fail++;
                continue;
            }

            var mat = CreateOrUpdateMaterial(shader, id, tex);
            if (mat == null)
            {
                fail++;
                continue;
            }

            if (CreateOrUpdatePrefab(id, entries[i].Level, mat, quad)) ok++;
            else fail++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[WonderPrefab] 完成：成功 " + ok + " / 失败 " + fail + " / 总计 " + entries.Length);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = System.IO.Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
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

    static Material CreateOrUpdateMaterial(Shader shader, string id, Texture tex)
    {
        string path = MatDir + "/M_" + id + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = mat == null;
        if (isNew) mat = new Material(shader);
        else if (mat.shader != shader) mat.shader = shader;

        // 对齐 SleepBugShaders.IconSprite()：_BaseMap + 白色 _BaseColor，透明、ZWrite Off、Cull Off。
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", BaseColor);

        // URP Unlit 的透明设置（Surface=Transparent / Alpha Blend / ZWrite Off / Cull Off）。
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);

        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHAMODULATE_ON");
        // URP 的 BaseShaderGUI 会把透明材质的队列重置为 3000 + _QueueOffset；
        // 这里用 -550 让最终 RenderQueue 稳定落在 2450。
        if (mat.HasProperty("_QueueOffset")) mat.SetFloat("_QueueOffset", -550f);
        mat.renderQueue = 2450;

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    static bool CreateOrUpdatePrefab(string id, int level, Material mat, Mesh quad)
    {
        // 与旧 2D 剪影同尺寸：L1=3.6 / L2=3.1 / L3=2.6 / L4=2.1 / L5=1.6。
        float baseSize = 3.6f - (level - 1) * 0.5f;
        // 内置 Quad 以中心为轴心（local 范围 ±0.5）；根原点要落在贴图底边中心，
        // 子层 localPos.y 必须等于自身缩放高度的一半，因此这里随 baseSize 一起放大。
        float baseY = baseSize * 0.5f;

        var root = new GameObject(id);
        try
        {
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            AddLayer(root.transform, "layer_body", quad, mat,
                new Vector3(0f, baseY, 0f), new Vector3(baseSize, baseSize, 1f), true);

            string path = PrefabDir + "/" + id + ".prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (saved == null)
            {
                Debug.LogError("[WonderPrefab] 保存失败：" + path);
                return false;
            }
            return true;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void AddLayer(Transform parent, string layerName, Mesh quad, Material mat,
        Vector3 localPos, Vector3 localScale, bool active)
    {
        var go = new GameObject(layerName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = quad;

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        go.SetActive(active);
    }
}
