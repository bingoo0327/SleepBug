using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 月光水母 MoonJellyfish_01：Idle 建 Avatar，Charge/Up 复制；提取三态 Clip；生成 Controller + Prefab。
/// 凝胶：M_MoonJellyfish_01Gel / M_MoonJellyfish_01Body（对应 moon6 / aiStandardSurface）。
/// </summary>
[InitializeOnLoad]
public static class MoonJellyfish01Tool
{
    public const string Art = "Assets/Art/Characters/MoonJellyfish_01";
    public const string Runtime = "Assets/Resources/Characters/MoonJellyfish_01";
    public const string IdleFbx = Art + "/MoonJellyfish_01_Idle.fbx";
    public const string ChargeFbx = Art + "/MoonJellyfish_01_Charge.fbx";
    public const string AvatarAsset = Art + "/MoonJellyfish_01Avatar.asset";
    public const string IdleAnim = Runtime + "/MoonJellyfish_01_Idle.anim";
    public const string ChargeAnim = Runtime + "/MoonJellyfish_01_Charge.anim";
    public const string UpAnim = Runtime + "/MoonJellyfish_01_Up.anim";
    public const string Controller = Runtime + "/MoonJellyfish_01.controller";
    public const string Prefab = Runtime + "/MoonJellyfish_01.prefab";
    public const string GelMoon = Runtime + "/M_MoonJellyfish_01Gel.mat";
    public const string GelBody = Runtime + "/M_MoonJellyfish_01Body.mat";
    public const string BaseMap = Runtime + "/MoonJellyfish_01_Base_color.png";

    const string AutoFlag = "Temp/SleepBugSetupMoonJellyfish.flag";

    public static string UpFbx
    {
        get
        {
            const string titled = Art + "/MoonJellyfish_01_Up.fbx";
            const string lower = Art + "/MoonJellyfish_01_up.fbx";
            return File.Exists(ToDisk(titled)) ? titled : lower;
        }
    }

    static MoonJellyfish01Tool()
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

    [MenuItem("SleepBug/角色/遗留/MoonJellyfish_01", false, 5)]
    public static void MenuSetupAll()
    {
        SetupAll(true);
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

    public static void SetupAll(bool log)
    {
        EnsureFolder(Runtime);
        var avatar = EnsureAvatar(log);
        if (avatar == null) return;

        PrepareIdleFbx(log);
        PrepareAnimFbx(ChargeFbx, log);
        PrepareAnimFbx(UpFbx, log);
        AssetDatabase.Refresh();

        var idle = ExtractFromFbx(IdleFbx, IdleAnim, true, log);
        var charge = ExtractFromFbx(ChargeFbx, ChargeAnim, false, log);
        var up = ExtractFromFbx(UpFbx, UpAnim, false, log);
        if (idle == null || charge == null || up == null)
        {
            if (log) Debug.LogError("月光水母 Clip 提取失败，请确认 Idle/Charge/Up 三份 FBX 已勾选 Import Animation。");
            return;
        }

        SetLoop(idle, true);
        SetLoop(charge, false);
        SetLoop(up, false);

        var controller = BuildController(idle, charge, up);
        var prefab = RebuildPrefab(avatar, controller, log);

        if (log)
        {
            Debug.Log(
                "月光水母 MoonJellyfish_01 已接入：\n" +
                "Idle   " + idle.length.ToString("0.00") + "s ← " + IdleFbx + "\n" +
                "Charge " + charge.length.ToString("0.00") + "s ← " + ChargeFbx + "\n" +
                "Up     " + up.length.ToString("0.00") + "s ← " + UpFbx + "\n" +
                "Controller " + Controller + "\n" +
                "Prefab     " + Prefab);
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }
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
            Debug.LogError("无法从 Idle 生成 Avatar。请确认 " + IdleFbx + " 含骨骼，Rig=Generic + Create From This Model。");
        return built;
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
        copy.name = "MoonJellyfish_01Avatar";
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
                    Debug.LogError("BuildGenericAvatar 失败。层级：\n" + string.Join("\n", bones));
                }
                return null;
            }
            avatar.name = "MoonJellyfish_01Avatar";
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

    static AnimationClip ExtractFromFbx(string fbxPath, string animPath, bool loop, bool log)
    {
        var src = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
        if (src == null)
        {
            if (log) Debug.LogError("FBX 无动画剪辑：" + fbxPath);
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

    static void SetLoop(AnimationClip clip, bool loop)
    {
        ApplyClipSettings(clip, loop);
    }

    /// <summary>
    /// stopTime 必须等于曲线末关键帧（见文档 33）。FBX 提取常把 stop 截成 1s。
    /// </summary>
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

    static AnimatorController BuildController(AnimationClip idle, AnimationClip charge, AnimationClip up)
    {
        return JellyThreeStateAnimGraph.Build(Controller, idle, charge, up);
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

        instance.name = "MoonJellyfish_01";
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
            Debug.Log("月光水母 Prefab 骨骼：skins=" + skinCount + " bones=" + boneCount);

        ApplyGelMaterials(instance, log);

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

    static void ApplyGelMaterials(GameObject instance, bool log)
    {
        var moon = AssetDatabase.LoadAssetAtPath<Material>(GelMoon);
        var body = AssetDatabase.LoadAssetAtPath<Material>(GelBody);
        if (moon == null && body == null)
        {
            if (log) Debug.LogWarning("找不到月光凝胶材质，Prefab 保留 FBX 槽。");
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
                mats[i] = PickGel(r, src != null && i < src.Length ? src[i] : null, moon, body);
                slots++;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        if (log) Debug.Log("月光水母已挂凝胶材质，槽位数=" + slots);
    }

    static Material PickGel(Renderer r, Material src, Material moon, Material body)
    {
        var n = r.gameObject.name.ToLowerInvariant();
        var srcName = src != null ? src.name.ToLowerInvariant() : "";
        bool useMoon = n.Contains("moon") || srcName.Contains("moon");
        if (useMoon && moon != null) return moon;
        if (body != null) return body;
        return moon != null ? moon : src;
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

    static string ToDisk(string assetPath)
    {
        return Path.Combine(
            Directory.GetCurrentDirectory(),
            assetPath.Replace("/", Path.DirectorySeparatorChar.ToString()));
    }
}
