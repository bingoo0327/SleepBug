using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 从 Art/Environment/Trash 的 FBX 生成 Resources Prefab。
/// 默认保留 FBX 导入的多材质槽，方便你在 Prefab 上继续调效果；
/// 菜单「环境/垃圾 Prefab」默认转 TrashUnlit；保留原材质请调 BuildAll(keepSourceMaterials: true)。
/// </summary>
public static class TrashPrefabTool
{
    public const string ArtDir = "Assets/Art/Environment/Trash";
    public const string RuntimeDir = "Assets/Resources/Environment/Trash";
    public const string MatDir = "Assets/Resources/Materials/Trash";
    const float TargetHeight = 0.48f;

    static readonly string[] Ids =
    {
        "PlasticBottle",
        "Can",
        "Bag",
        "DriftBottle"
    };

    [MenuItem("SleepBug/环境/垃圾 Prefab", false, 26)]
    public static void BuildAllConvertMenu()
    {
        BuildAll(keepSourceMaterials: false, showDialog: true);
    }

    /// <summary>供 AutoPlay flag 调用：保留原材质。</summary>
    public static void BuildAllQuiet()
    {
        BuildAll(keepSourceMaterials: true, showDialog: false);
    }

    public static void BuildAll(bool keepSourceMaterials, bool showDialog)
    {
        EnsureFolder(ArtDir);
        EnsureFolder(RuntimeDir);
        EnsureFolder(MatDir);

        int ok = 0;
        var log = new StringBuilder();
        var missing = new StringBuilder();

        for (int i = 0; i < Ids.Length; i++)
        {
            string fbx = FindSource(Ids[i]);
            if (string.IsNullOrEmpty(fbx))
            {
                missing.AppendLine("- " + Ids[i] + ".fbx / .obj");
                continue;
            }

            if (BuildOne(fbx, Ids[i], keepSourceMaterials, log))
                ok++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string mode = keepSourceMaterials ? "保留 FBX 多材质（可在 Prefab 上继续调）" : "已转为 TrashUnlit";
        string msg = "垃圾 Prefab 完成 " + ok + "/" + Ids.Length +
                     "\n模式：" + mode +
                     "\n输出：" + RuntimeDir + "\n" + log;
        if (missing.Length > 0)
            msg += "\n尚未找到：\n" + missing;
        Debug.Log(msg);
        if (showDialog)
            EditorUtility.DisplayDialog("接入垃圾 Prefab", msg, "OK");
    }

    static string FindSource(string id)
    {
        string[] exts = { ".fbx", ".FBX", ".obj", ".OBJ" };
        for (int i = 0; i < exts.Length; i++)
        {
            string p = ArtDir + "/" + id + exts[i];
            if (AssetDatabase.LoadAssetAtPath<Object>(p) != null) return p;
            string disk = Path.Combine(Directory.GetCurrentDirectory(), p.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(disk)) return p;
        }
        return null;
    }

    static bool BuildOne(string modelPath, string prefabName, bool keepSourceMaterials, StringBuilder log)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null)
        {
            Debug.LogError("无法加载模型：" + modelPath);
            return false;
        }

        var instance = Object.Instantiate(model);
        instance.name = prefabName;
        StripColliders(instance);
        DisableShadows(instance);

        int matSlots = CountMaterialSlots(instance);
        if (!keepSourceMaterials)
            matSlots = ConvertMaterials(instance, prefabName);

        NormalizeHeight(instance.transform, TargetHeight);

        string prefabPath = RuntimeDir + "/" + prefabName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);

        string line = prefabName + " ← " + Path.GetFileName(modelPath) + "  材质槽=" + matSlots;
        log.AppendLine(line);
        Debug.Log("已写入 " + prefabPath + "  材质槽=" + matSlots);
        return true;
    }

    static int CountMaterialSlots(GameObject root)
    {
        int n = 0;
        var rends = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            var mats = rends[i].sharedMaterials;
            if (mats != null) n += mats.Length;
        }
        return n;
    }

    static int ConvertMaterials(GameObject root, string prefabName)
    {
        var shader = Shader.Find("SleepBug/TrashUnlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        int totalSlots = 0;
        var rends = root.GetComponentsInChildren<Renderer>(true);
        var cache = new Dictionary<Material, Material>();

        for (int r = 0; r < rends.Length; r++)
        {
            var rend = rends[r];
            var src = rend.sharedMaterials;
            if (src == null || src.Length == 0) continue;

            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                totalSlots++;
                var s = src[i];
                if (s == null)
                {
                    dst[i] = MakeFallback(shader, prefabName, i);
                    continue;
                }

                if (cache.TryGetValue(s, out var existing))
                {
                    dst[i] = existing;
                    continue;
                }

                var converted = ConvertOne(s, shader, prefabName, i);
                cache[s] = converted;
                dst[i] = converted;
            }

            rend.sharedMaterials = dst;
        }

        return totalSlots;
    }

    static Material ConvertOne(Material src, Shader shader, string prefabName, int slot)
    {
        string safeName = Sanitize(src.name);
        if (string.IsNullOrEmpty(safeName) || safeName == "Material")
            safeName = "Slot" + slot;

        string matPath = MatDir + "/M_" + prefabName + "_" + safeName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
            mat.shader = shader;

        Color col = ReadColor(src);
        Texture tex = ReadTexture(src);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material MakeFallback(Shader shader, string prefabName, int slot)
    {
        string matPath = MatDir + "/M_" + prefabName + "_Slot" + slot + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = shader;
        Color c = GuessColor(prefabName, slot);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Color ReadColor(Material src)
    {
        if (src == null) return Color.gray;
        if (src.HasProperty("_BaseColor")) return src.GetColor("_BaseColor");
        if (src.HasProperty("_Color")) return src.GetColor("_Color");
        return src.color;
    }

    static Texture ReadTexture(Material src)
    {
        if (src == null) return null;
        if (src.HasProperty("_BaseMap")) return src.GetTexture("_BaseMap");
        if (src.HasProperty("_MainTex")) return src.GetTexture("_MainTex");
        return src.mainTexture;
    }

    static Color GuessColor(string prefabName, int slot)
    {
        switch (prefabName)
        {
            case "PlasticBottle":
                return slot == 0 ? new Color(0.25f, 0.55f, 0.85f, 1f) : new Color(0.92f, 0.94f, 0.96f, 1f);
            case "Can":
                return new Color(0.65f, 0.12f, 0.12f, 1f);
            case "Bag":
                return new Color(0.78f, 0.78f, 0.76f, 1f);
            case "DriftBottle":
                if (slot == 0) return new Color(0.12f, 0.35f, 0.28f, 1f);
                if (slot == 1) return new Color(0.45f, 0.28f, 0.14f, 1f);
                return new Color(0.9f, 0.86f, 0.72f, 1f);
            default:
                return new Color(0.4f, 0.4f, 0.4f, 1f);
        }
    }

    static string Sanitize(string name)
    {
        if (string.IsNullOrEmpty(name)) return "Mat";
        var sb = new StringBuilder(name.Length);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
            else if (c == ' ' || c == '-') sb.Append('_');
        }
        return sb.Length > 0 ? sb.ToString() : "Mat";
    }

    static void NormalizeHeight(Transform root, float targetH)
    {
        var rends = root.GetComponentsInChildren<Renderer>();
        if (rends == null || rends.Length == 0) return;
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
            b.Encapsulate(rends[i].bounds);
        float h = Mathf.Max(0.001f, b.size.y);
        root.localScale = root.localScale * (targetH / h);
    }

    static void StripColliders(GameObject go)
    {
        var cols = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            Object.DestroyImmediate(cols[i]);
    }

    static void DisableShadows(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rends[i].receiveShadows = false;
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
