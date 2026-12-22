using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// ShuiMu (MorphShop Id=ShuiMu default jelly): Idle avatar, Charge/Up copy,
/// clips, controller, prefab + M_ShuiMuGel with ShuiMu_Base_color.
/// Does not change main scene default binding beyond Prefab rebuild.
/// </summary>
[InitializeOnLoad]
public static class ShuiMuTool
{
    public const string Art = "Assets/Art/Characters/ShuiMu";
    public const string Runtime = "Assets/Resources/Characters/ShuiMu";
    public const string IdleFbx = Art + "/ShuiMu_Idle.fbx";
    public const string ChargeFbx = Art + "/ShuiMu_Charge.fbx";
    public const string UpFbx = Art + "/ShuiMu_Up.fbx";
    public const string Idle2Fbx = Art + "/ShuiMu_Idle2.fbx";
    public const string Idle3Fbx = Art + "/ShuiMu_Idle3.fbx";
    public const string AvatarAsset = Art + "/ShuiMuAvatar.asset";
    public const string IdleAnim = Runtime + "/ShuiMu_Idle.anim";
    public const string ChargeAnim = Runtime + "/ShuiMu_Charge.anim";
    public const string UpAnim = Runtime + "/ShuiMu_Up.anim";
    public const string Idle2Anim = Runtime + "/ShuiMu_Idle2.anim";
    public const string Idle3Anim = Runtime + "/ShuiMu_Idle3.anim";
    public const string Controller = Runtime + "/ShuiMu.controller";
    public const string Prefab = Runtime + "/ShuiMu.prefab";
    public const string GelMat = "Assets/Resources/Characters/ShuiMu/M_ShuiMuGel.mat";
    public const string BaseMap = Runtime + "/ShuiMu_Base_color.png";

    const string AutoFlag = "Temp/SleepBugSetupShuiMu.flag";

    static ShuiMuTool()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    static void TryAutoSetup()
    {
        var flag = Path.Combine(Directory.GetCurrentDirectory(), AutoFlag);
        if (!File.Exists(flag)) return;
        try { File.Delete(flag); } catch { /* ignore */ }
        SetupAll(true);
    }

    [MenuItem("SleepBug/角色/上架/ShuiMu", false, 3)]
    public static void MenuSetupAll()
    {
        SetupAll(true, true);
    }

    [MenuItem("SleepBug/角色/修复 Rig/ShuiMu", false, 4)]
    public static void MenuFixRig()
    {
        if (EnsureAvatar(true) == null) return;
        PrepareAnimFbx(ChargeFbx, true);
        PrepareAnimFbx(UpFbx, true);
        PrepareIdleFbx(true);
        AssetDatabase.SaveAssets();
        Debug.Log("ShuiMu Rig fixed.");
    }

    public static void BatchSetup()
    {
        try
        {
            SetupAll(true);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            EditorApplication.Exit(1);
        }
    }

    public static void SetupAll(bool log, bool rebuildExistingClips = true)
    {
        EnsureFolder(Runtime);
        EnsureGelMaterial(log);
        var avatar = EnsureAvatar(log);
        if (avatar == null) return;

        PrepareIdleFbx(log);
        PrepareAnimFbx(ChargeFbx, log);
        PrepareAnimFbx(UpFbx, log);
        PrepareAnimFbx(Idle2Fbx, log);
        PrepareAnimFbx(Idle3Fbx, log);
        AssetDatabase.Refresh();

        var idle = ExtractFromFbx(IdleFbx, IdleAnim, true, log, rebuildExistingClips);
        var charge = ExtractFromFbx(ChargeFbx, ChargeAnim, false, log, rebuildExistingClips);
        var up = ExtractFromFbx(UpFbx, UpAnim, false, log, rebuildExistingClips);
        var idle2 = ExtractOptionalFromFbx(Idle2Fbx, Idle2Anim, log, rebuildExistingClips);
        var idle3 = ExtractOptionalFromFbx(Idle3Fbx, Idle3Anim, log, rebuildExistingClips);
        if (idle == null || charge == null || up == null)
        {
            if (log) Debug.LogError("ShuiMu clip extract failed. Check Import Animation on FBX.");
            return;
        }

        SetLoop(idle, true);
        SetLoop(charge, false);
        SetLoop(up, false);
        SetLoop(idle2, false);
        SetLoop(idle3, false);

        var controller = BuildController(idle, charge, up, idle2, idle3);
        var prefab = RebuildPrefab(avatar, controller, log);

        if (log)
        {
            Debug.Log(
                "ShuiMu ready:\n" +
                "Idle   " + idle.length.ToString("0.00") + "s <- " + IdleFbx + "\n" +
                "Charge " + charge.length.ToString("0.00") + "s <- " + ChargeFbx + "\n" +
                "Up     " + up.length.ToString("0.00") + "s <- " + UpFbx + "\n" +
                "Idle2  " + (idle2 != null ? idle2.length.ToString("0.00") + "s <- " + Idle2Fbx : "未提供（跳过）") + "\n" +
                "Idle3  " + (idle3 != null ? idle3.length.ToString("0.00") + "s <- " + Idle3Fbx : "未提供（跳过）") + "\n" +
                "Controller " + Controller + "\n" +
                "Prefab     " + Prefab + "\n" +
                "Material   " + GelMat + " + ShuiMu_Base_color");
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }
    }

    static void EnsureGelMaterial(bool log)
    {
        var shader = Shader.Find("SleepBug/JellyGel");
        if (shader == null)
        {
            if (log) Debug.LogError("Missing SleepBug/JellyGel");
            return;
        }

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseMap);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GelMat);
        // 已有材质：保留人工调色；打包 SetupAll 不得覆盖
        if (mat != null)
        {
            if (mat.shader != shader) mat.shader = shader;
            if (tex != null && mat.GetTexture("_BaseMap") == null)
                mat.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(mat);
            if (log) Debug.Log("ShuiMu gel keep tuned: " + GelMat);
            return;
        }

        mat = new Material(shader) { name = "M_ShuiMuGel" };
        AssetDatabase.CreateAsset(mat, GelMat);

        // Texture drives color; keep soft blue tint for gradient + bloom
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(0.85f, 0.95f, 1f, 1f));
        mat.SetColor("_MidColor", new Color(0.55f, 0.82f, 1f, 1f));
        mat.SetColor("_TopColor", new Color(0.75f, 0.95f, 1f, 1f));
        mat.SetColor("_RimTint", new Color(0.55f, 0.35f, 1f, 1f));
        mat.SetColor("_EmissionColor", new Color(0.28f, 0.62f, 1f, 1f));
        mat.SetFloat("_BaseIntensity", 1.35f);
        mat.SetColor("_FresnelColor", new Color(0.45f, 0.75f, 1f, 1f));
        mat.SetFloat("_FresnelPower", 2.0f);
        mat.SetFloat("_FresnelIntensity", 1.8f);
        mat.SetFloat("_FresnelPulseMin", 0.1f);
        mat.SetFloat("_FresnelPulseMax", 1f);
        mat.SetFloat("_FresnelPulseSpeed", 0.8f);
        mat.SetColor("_SweepColor", new Color(0.65f, 0.35f, 1f, 1f));
        mat.SetFloat("_SweepIntensity", 0.35f);
        mat.SetFloat("_SweepSpeed", 0.22f);
        mat.SetFloat("_SweepWidth", 0.18f);
        mat.SetFloat("_Alpha", 0.72f);
        mat.SetFloat("_BloomCarry", 0.6f);
        mat.SetFloat("_NormalSmooth", 0.15f);
        mat.SetFloat("_Cull", 2f);
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        if (log) Debug.Log("ShuiMu gel created: " + GelMat + (tex != null ? " + ShuiMu_Base_color" : " (missing tex)"));
    }

    public static Avatar EnsureAvatar(bool log)
    {
        PrepareIdleFbx(log);
        var nested = AssetDatabase.LoadAllAssetsAtPath(IdleFbx).OfType<Avatar>().FirstOrDefault();
        if (nested != null && nested.isValid)
        {
            WriteStandaloneAvatar(nested);
            return AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset) ?? nested;
        }

        var built = BuildStandaloneAvatar(log);
        if (built == null && log)
            Debug.LogError("Cannot build Avatar from Idle. Need Generic + Create From This Model. " + IdleFbx);
        return built;
    }

    static void PrepareIdleFbx(bool log)
    {
        var importer = AssetImporter.GetAtPath(IdleFbx) as ModelImporter;
        if (importer == null)
        {
            if (log) Debug.LogError("Missing " + IdleFbx);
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
            if (log) Debug.LogError("Missing " + fbxPath);
            return;
        }
        var avatar =
            AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset) ??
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

    static void WriteStandaloneAvatar(Avatar src)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset);
        if (existing != null)
        {
            EditorUtility.CopySerialized(src, existing);
            EditorUtility.SetDirty(existing);
            return;
        }
        var copy = UnityEngine.Object.Instantiate(src);
        copy.name = "ShuiMuAvatar";
        AssetDatabase.CreateAsset(copy, AvatarAsset);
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
                    Debug.LogError("BuildGenericAvatar failed.\n" + string.Join("\n", bones));
                }
                return null;
            }
            avatar.name = "ShuiMuAvatar";
            var existing = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset);
            if (existing != null)
            {
                EditorUtility.CopySerialized(avatar, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(avatar);
                return existing;
            }
            AssetDatabase.CreateAsset(avatar, AvatarAsset);
            return AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    static AnimationClip ExtractFromFbx(string fbxPath, string animPath, bool loop, bool log,
        bool rebuildExistingClips)
    {
        var src = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
        if (src == null)
        {
            if (log) Debug.LogError("FBX has no clip: " + fbxPath);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
        }

        var copy = UnityEngine.Object.Instantiate(src);
        copy.name = Path.GetFileNameWithoutExtension(animPath);
        copy.frameRate = 30f;
        AlignClipPathsToModel(copy);
        ApplyClipSettings(copy, loop);

        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
        if (existing != null)
        {
            if (!rebuildExistingClips)
            {
                // 打包链路沿用现有 .anim（如 Python 瘦身版），不覆盖曲线数据。
                AlignClipPathsToModel(existing);
                ApplyClipSettings(existing, loop);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(copy);
                return existing;
            }
            EditorUtility.CopySerialized(copy, existing);
            existing.name = copy.name;
            existing.frameRate = 30f;
            AlignClipPathsToModel(existing);
            ApplyClipSettings(existing, loop);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(copy);
            return existing;
        }

        AssetDatabase.CreateAsset(copy, animPath);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
    }

    /// <summary>
    /// 可选待机 FBX（Idle2/Idle3）：缺失时静默跳过，不阻断三态接入。
    /// 已有同路径 .anim 时沿用，便于美术分批交付。
    /// </summary>
    static AnimationClip ExtractOptionalFromFbx(string fbxPath, string animPath, bool log,
        bool rebuildExistingClips)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath) == null)
        {
            if (log) Debug.Log("ShuiMu 可选待机 FBX 未提供，跳过：" + fbxPath);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
        }
        PrepareAnimFbx(fbxPath, log);
        return ExtractFromFbx(fbxPath, animPath, false, log, rebuildExistingClips);
    }

    static void SetLoop(AnimationClip clip, bool loop)
    {
        ApplyClipSettings(clip, loop);
    }

    /// <summary>
    /// 保证 stopTime 覆盖全部曲线关键帧。曾出现 Idle stop=1s 而曲线到 ~3s，
    /// 循环接缝 Y 跳变约 4cm，看起来像 Idle「跳动」。
    /// </summary>
    static void ApplyClipSettings(AnimationClip clip, bool loop)
    {
        if (clip == null) return;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        float lastKey = MaxCurveTime(clip);
        if (lastKey > settings.stopTime + 0.001f)
            settings.stopTime = lastKey;
        // Charge 曾 stop=1.67s 而末关键帧约 0.97s，尾部空转；真机 speed 不稳时这段会表现为蓄力卡住。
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
                var pathProp = arr.GetArrayElementAtIndex(i).FindPropertyRelative("path");
                if (pathProp == null || string.IsNullOrEmpty(pathProp.stringValue)) continue;
                pathProp.stringValue = RewriteAnimPath(pathProp.stringValue, ns);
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

    static AnimatorController BuildController(AnimationClip idle, AnimationClip charge, AnimationClip up,
        AnimationClip idle2, AnimationClip idle3)
    {
        return JellyThreeStateAnimGraph.Build(Controller, idle, charge, up, idle2, idle3);
    }

    static GameObject RebuildPrefab(Avatar avatar, RuntimeAnimatorController controller, bool log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx);
        if (fbx == null)
        {
            if (log) Debug.LogError("Missing Idle model: " + IdleFbx);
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

        instance.name = "ShuiMu";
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
        }
        if (log)
            Debug.Log("ShuiMu Prefab skins=" + skinCount + " bones=" + boneCount);

        ApplyGelMaterials(instance, log);

        var anim = instance.GetComponentInChildren<Animator>();
        if (anim == null) anim = instance.AddComponent<Animator>();
        if (avatar != null) anim.avatar = avatar;
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (boneCount == 0 && log)
            Debug.LogError("Prefab has no skinned bones. Set Idle FBX Rig = Generic + Create From This Model.");

        PrefabUtility.SaveAsPrefabAsset(instance, Prefab);
        UnityEngine.Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
    }

    static void ApplyGelMaterials(GameObject instance, bool log)
    {
        var gel = AssetDatabase.LoadAssetAtPath<Material>(GelMat);
        if (gel == null)
        {
            if (log) Debug.LogWarning("Missing " + GelMat);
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
                mats[i] = gel;
                slots++;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        if (log) Debug.Log("ShuiMu applied M_ShuiMuGel slots=" + slots);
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