using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Mofang（魔方）：Idle 建 Avatar，其余 4 段复制；提取 5 段 Clip；生成 Controller（三态 + Idle2/Idle3）；
/// 生成 M_Mofang.mat（SleepBug/JellyGel，albedo = Mofang_Palette.png）；
/// 从 Idle 重建 Prefab 并挂 Animator + 材质。仅新建 Mofang 自己的资源。
/// </summary>
public static class MofangTool
{
    public const string Art = "Assets/Art/Characters/Mofang";
    public const string Runtime = "Assets/Resources/Characters/Mofang";
    public const string IdleFbx = Art + "/Mofang_Idle.fbx";
    public const string Idle2Fbx = Art + "/Mofang_Idle2.fbx";
    public const string Idle3Fbx = Art + "/Mofang_Idle3.fbx";
    public const string ChargeFbx = Art + "/Mofang_Charge.fbx";
    public const string UpFbx = Art + "/Mofang_Up.fbx";
    public const string AvatarAsset = Art + "/MofangAvatar.asset";
    public const string IdleAnim = Runtime + "/Mofang_Idle.anim";
    public const string Idle2Anim = Runtime + "/Mofang_Idle2.anim";
    public const string Idle3Anim = Runtime + "/Mofang_Idle3.anim";
    public const string ChargeAnim = Runtime + "/Mofang_Charge.anim";
    public const string UpAnim = Runtime + "/Mofang_Up.anim";
    public const string Controller = Runtime + "/Mofang.controller";
    public const string Prefab = Runtime + "/Mofang.prefab";
    public const string Mat = Runtime + "/M_Mofang.mat";
    public const string Palette = Runtime + "/Mofang_Palette.png";
    public const string RefGelMat = "Assets/Resources/Characters/Cannonball/M_CannonballGel.mat";

    static bool _building;

    public static bool IsBuilding => _building;

    public static bool IsMofangFbx(string path)
    {
        return path == IdleFbx || path == Idle2Fbx || path == Idle3Fbx ||
               path == ChargeFbx || path == UpFbx;
    }

    /// <summary>实质完成判断：5 个 .anim 均存在，且 Idle 曲线数 &gt; 0。</summary>
    public static bool IsComplete()
    {
        string[] anims = { IdleAnim, Idle2Anim, Idle3Anim, ChargeAnim, UpAnim };
        foreach (var p in anims)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(p) == null) return false;
        }
        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleAnim);
        return idle != null && AnimationUtility.GetCurveBindings(idle).Length > 0;
    }

    /// <summary>检查 5 份 FBX 当前是否都已带有效动画曲线（导入完成后再构建）。</summary>
    public static bool SourceClipsReady()
    {
        string[] fbxes = { IdleFbx, Idle2Fbx, Idle3Fbx, ChargeFbx, UpFbx };
        foreach (var fbx in fbxes)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(fbx)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
            if (clip == null) return false;
            if (AnimationUtility.GetCurveBindings(clip).Length == 0) return false;
        }
        return true;
    }

    /// <summary>自动构建入口：由 FBX 导入完成回调延迟触发；已完成则跳过。</summary>
    public static void AutoSetupIfNeeded()
    {
        if (_building) return;
        if (IsComplete()) return;
        if (!SourceClipsReady()) return;
        SetupAll(true);
    }

    [MenuItem("Tools/SleepBug/Build Mofang", false, 0)]
    public static void MenuSetupAll()
    {
        SetupAll(true);
    }

    public static void SetupAll(bool log)
    {
        if (_building) return;
        _building = true;
        try
        {
            SetupAllInternal(log);
        }
        finally
        {
            _building = false;
        }
    }

    static void SetupAllInternal(bool log)
    {
        EnsureFolder(Runtime);
        ReimportPalette(log);
        EnsureMaterial(log);
        var avatar = EnsureAvatar(log);
        if (avatar == null) return;

        PrepareIdleFbx(log);
        PrepareAnimFbx(Idle2Fbx, log);
        PrepareAnimFbx(Idle3Fbx, log);
        PrepareAnimFbx(ChargeFbx, log);
        PrepareAnimFbx(UpFbx, log);
        AssetDatabase.Refresh();

        LogMeshBounds(log);

        // 重建前先清理旧 .anim，避免残留空壳
        string[] oldAnims = { IdleAnim, Idle2Anim, Idle3Anim, ChargeAnim, UpAnim };
        foreach (var p in oldAnims)
        {
            if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)))
                AssetDatabase.DeleteAsset(p);
        }

        var idle = ExtractFromFbx(IdleFbx, IdleAnim, true, log);
        var idle2 = ExtractFromFbx(Idle2Fbx, Idle2Anim, false, log);
        var idle3 = ExtractFromFbx(Idle3Fbx, Idle3Anim, false, log);
        var charge = ExtractFromFbx(ChargeFbx, ChargeAnim, false, log);
        var up = ExtractFromFbx(UpFbx, UpAnim, false, log);
        if (idle == null || idle2 == null || idle3 == null || charge == null || up == null)
        {
            if (log) Debug.LogError("Mofang Clip 提取失败，请确认五份 FBX 已勾选 Import Animation。");
            return;
        }

        var controller = JellyThreeStateAnimGraph.Build(Controller, idle, charge, up, idle2, idle3);
        var prefab = RebuildPrefab(avatar, controller, log);
        LogMaterialCheck(log);

        if (log)
        {
            Debug.Log(
                "Mofang 魔方已接入：\n" +
                "Idle   " + idle.length.ToString("0.00") + "s curves=" + AnimationUtility.GetCurveBindings(idle).Length + " ← " + IdleFbx + "\n" +
                "Idle2  " + idle2.length.ToString("0.00") + "s curves=" + AnimationUtility.GetCurveBindings(idle2).Length + " ← " + Idle2Fbx + "\n" +
                "Idle3  " + idle3.length.ToString("0.00") + "s curves=" + AnimationUtility.GetCurveBindings(idle3).Length + " ← " + Idle3Fbx + "\n" +
                "Charge " + charge.length.ToString("0.00") + "s curves=" + AnimationUtility.GetCurveBindings(charge).Length + " ← " + ChargeFbx + "\n" +
                "Up     " + up.length.ToString("0.00") + "s curves=" + AnimationUtility.GetCurveBindings(up).Length + " ← " + UpFbx + "\n" +
                "Controller " + Controller + "\n" +
                "Prefab     " + Prefab + "\n" +
                "材质       " + Mat);
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }
    }

    static void ReimportPalette(bool log)
    {
        var ti = AssetImporter.GetAtPath(Palette) as TextureImporter;
        if (ti == null)
        {
            if (log) Debug.LogWarning("找不到调色板贴图：" + Palette);
            return;
        }
        ti.SaveAndReimport();
    }

    static void EnsureMaterial(bool log)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Palette);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (mat != null)
        {
            // 已存在：保留现有 shader 与全部参数（如 CharacterGlow），仅在 _BaseMap 为空时补贴图
            if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null && tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
            }
            if (log) Debug.Log("Mofang 材质已存在，保持不变：" + Mat + " shader=" + (mat.shader != null ? mat.shader.name : "null") + (tex != null ? " + Mofang_Palette" : "（缺贴图）"));
            return;
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                     Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null)
        {
            if (log) Debug.LogError("找不到 URP Lit / Simple Lit shader");
            return;
        }

        mat = new Material(shader) { name = "M_Mofang" };
        AssetDatabase.CreateAsset(mat, Mat);

        // 不透明（Opaque）
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = -1;

        if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        if (log) Debug.Log("Mofang 材质就绪：" + Mat + " shader=" + shader.name + (tex != null ? " + Mofang_Palette" : "（缺贴图）"));
    }

    static void LogMaterialCheck(bool log)
    {
        if (!log) return;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (mat == null)
        {
            Debug.LogWarning("Mofang 材质自检：找不到 " + Mat);
            return;
        }
        var tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
        Debug.Log("Mofang 材质自检 shader=" + (mat.shader != null ? mat.shader.name : "null"));
        Debug.Log("Mofang 材质自检 _BaseMap=" + (tex != null ? tex.name : "null"));
        Debug.Log("Mofang 材质自检 filterMode=" + (tex != null ? tex.filterMode.ToString() : "null"));
    }

    public static Avatar EnsureAvatar(bool log)
    {
        PrepareIdleFbx(log);
        var avatar = AssetDatabase.LoadAllAssetsAtPath(IdleFbx).OfType<Avatar>().FirstOrDefault();
        if (avatar != null && avatar.isValid) return avatar;

        avatar = BuildStandaloneAvatar(log);
        if (avatar == null && log)
            Debug.LogError("无法从 Idle 生成 Avatar。请确认 " + IdleFbx + " 含骨骼，Rig=Generic + Create From This Model。");
        return avatar;
    }

    static void PrepareIdleFbx(bool log)
    {
        var importer = AssetImporter.GetAtPath(IdleFbx) as ModelImporter;
        if (importer == null)
        {
            if (log) Debug.LogError("找不到 " + IdleFbx);
            return;
        }
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
    }

    static void PrepareAnimFbx(string fbxPath, bool log)
    {
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            if (log) Debug.LogError("找不到 " + fbxPath);
            return;
        }
        var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(IdleFbx) ??
                     AssetDatabase.LoadAllAssetsAtPath(IdleFbx).OfType<Avatar>().FirstOrDefault();

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        if (avatar != null) importer.sourceAvatar = avatar;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.importAnimation = true;
        importer.resampleCurves = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.animationRotationError = 0.01f;
        importer.animationPositionError = 0.01f;
        importer.animationScaleError = 0.01f;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
    }

    static Avatar BuildStandaloneAvatar(bool log)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx);
        if (prefab == null) return null;
        var instance = UnityEngine.Object.Instantiate(prefab);
        instance.name = prefab.name;
        try
        {
            var avatar = AvatarBuilder.BuildGenericAvatar(instance, "");
            if (avatar == null || !avatar.isValid)
            {
                if (log)
                {
                    var bones = instance.GetComponentsInChildren<Transform>(true).Select(t => t.name).Take(40);
                    Debug.LogError("BuildGenericAvatar 失败。层级：\n" + string.Join("\n", bones));
                }
                return null;
            }
            avatar.name = "MofangAvatar";
            AssetDatabase.CreateAsset(avatar, AvatarAsset);
            return AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    static void LogMeshBounds(bool log)
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(IdleFbx).OfType<Mesh>().ToArray();
        if (meshes.Length == 0)
        {
            if (log) Debug.LogWarning("Mofang Idle FBX 中未找到 Mesh：" + IdleFbx);
            return;
        }
        foreach (var mesh in meshes)
        {
            var size = mesh.bounds.size;
            var center = mesh.bounds.center;
            if (log)
                Debug.Log("Mofang mesh bounds: " + mesh.name +
                          " size=(" + size.x.ToString("0.000") + ", " + size.y.ToString("0.000") + ", " + size.z.ToString("0.000") + ")" +
                          " center=(" + center.x.ToString("0.000") + ", " + center.y.ToString("0.000") + ", " + center.z.ToString("0.000") + ")" +
                          "  (期望约 1.18m)");
        }
    }

    static AnimationClip ExtractFromFbx(string fbxPath, string animPath, bool loop, bool log)
    {
        var src = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
            .Where(a => a is AnimationClip)
            .Cast<AnimationClip>()
            .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
        if (src == null)
        {
            if (log) Debug.LogError("FBX 无动画剪辑：" + fbxPath);
            return null;
        }

        var copy = UnityEngine.Object.Instantiate(src);
        copy.name = Path.GetFileNameWithoutExtension(animPath);
        copy.frameRate = 30f;
        AlignClipPathsToModel(copy);
        ApplyClipSettings(copy, loop);
        AssetDatabase.CreateAsset(copy, animPath);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
        DisableHighQualityCurve(clip);
        return clip;
    }

    static void ApplyClipSettings(AnimationClip clip, bool loop)
    {
        if (clip == null) return;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        float lastKey = MaxCurveTime(clip);
        if (lastKey > settings.stopTime + 0.001f)
            settings.stopTime = lastKey;
        else if (lastKey > 0.05f && settings.stopTime > lastKey + 0.05f)
            settings.stopTime = lastKey;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        DisableHighQualityCurve(clip);
        EditorUtility.SetDirty(clip);
    }

    /// <summary>关闭独立 clip 的高质量曲线切线权重标记（不删键、不改采样率/形态）。</summary>
    static void DisableHighQualityCurve(AnimationClip clip)
    {
        if (clip == null) return;
        var so = new SerializedObject(clip);
        var hq = so.FindProperty("m_UseHighQualityCurve");
        if (hq == null || !hq.boolValue) return;
        hq.boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(clip);
    }

    static float MaxCurveTime(AnimationClip clip)
    {
        float max = 0f;
        if (clip == null) return max;
        foreach (var binding in AnimationUtility.GetCurveBindings(clip))
        {
            var curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null || curve.length == 0) continue;
            max = Mathf.Max(max, curve.keys[curve.length - 1].time);
        }
        foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (keys == null || keys.Length == 0) continue;
            max = Mathf.Max(max, keys[keys.Length - 1].time);
        }
        return max;
    }

    static void AlignClipPathsToModel(AnimationClip clip)
    {
        if (clip == null) return;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx);
        string ns = "";
        if (model != null)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                int c = t.name.IndexOf(':');
                if (c > 0 && t.name.IndexOf("joint", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ns = t.name.Substring(0, c + 1);
                    break;
                }
            }
        }

        var so = new SerializedObject(clip);
        string[] props =
        {
            "m_RotationCurves", "m_CompressedRotationCurves", "m_EulerCurves",
            "m_PositionCurves", "m_ScaleCurves", "m_FloatCurves", "m_EditorCurves", "m_PPtrCurves"
        };
        foreach (var n in props)
        {
            var arr = so.FindProperty(n);
            if (arr == null || !arr.isArray) continue;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var path = arr.GetArrayElementAtIndex(i).FindPropertyRelative("path");
                if (path == null || string.IsNullOrEmpty(path.stringValue)) continue;
                path.stringValue = RewriteAnimPath(path.stringValue, ns);
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(clip);
    }

    static string RewriteAnimPath(string path, string ns)
    {
        var parts = path.Split('/');
        for (int i = 0; i < parts.Length; i++)
        {
            var p = parts[i];
            if (string.IsNullOrEmpty(p)) continue;
            bool isJoint = p.IndexOf("joint", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isJoint) continue;
            if (string.IsNullOrEmpty(ns))
            {
                int c = p.IndexOf(':');
                if (c >= 0) parts[i] = p.Substring(c + 1);
            }
            else if (!p.StartsWith(ns, StringComparison.Ordinal))
            {
                int c = p.IndexOf(':');
                var bare = c >= 0 ? p.Substring(c + 1) : p;
                parts[i] = ns + bare;
            }
        }
        return string.Join("/", parts);
    }

    static GameObject RebuildPrefab(Avatar avatar, RuntimeAnimatorController controller, bool log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx);
        if (fbx == null)
        {
            if (log) Debug.LogError("找不到 Idle 模型：" + IdleFbx);
            return null;
        }

        GameObject instance = null;
        try
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        }
        catch
        {
            instance = null;
        }
        if (instance == null) instance = UnityEngine.Object.Instantiate(fbx);

        instance.name = "Mofang";
        if (PrefabUtility.IsPartOfPrefabInstance(instance))
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        int boneCount = 0;
        int skinCount = 0;
        foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            skinCount++;
            if (skin.bones != null) boneCount += skin.bones.Length;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            if (log)
            {
                var b = skin.localBounds;
                var size = b.size;
                Debug.Log("Mofang SkinnedMeshRenderer: " + skin.name +
                          " localBounds size=(" + size.x.ToString("0.000") + ", " + size.y.ToString("0.000") + ", " + size.z.ToString("0.000") + ")");
            }
        }
        if (log)
            Debug.Log("Mofang Prefab 骨骼：skins=" + skinCount + " bones=" + boneCount);

        ApplyMaterial(instance, log);

        var anim = instance.GetComponentInChildren<Animator>();
        if (anim == null) anim = instance.AddComponent<Animator>();
        if (avatar != null) anim.avatar = avatar;
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (boneCount == 0 && log)
            Debug.LogError("Prefab 没有蒙皮骨骼。请确认 Idle FBX Rig = Generic + Create From This Model。");

        PrefabUtility.SaveAsPrefabAsset(instance, Prefab);
        UnityEngine.Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
    }

    static void ApplyMaterial(GameObject instance, bool log)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (mat == null)
        {
            if (log) Debug.LogWarning("找不到 " + Mat + "，Prefab 暂不换材质。");
            return;
        }

        int slots = 0;
        foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (r.gameObject.name.StartsWith("JellyGlow")) continue;
            var src = r.sharedMaterials;
            int n = Mathf.Max(1, src != null ? src.Length : 0);
            var mats = new Material[n];
            for (int i = 0; i < n; i++)
            {
                mats[i] = mat;
                slots++;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        if (log) Debug.Log("Mofang 已挂 M_Mofang，槽位数=" + slots);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parts = path.Split('/');
        var cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            var next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
