using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Chrysaora：Idle 建 Avatar，Charge/Up 复制；提取三态 Clip；生成 Controller；
/// 从 Idle 重建 Prefab 并挂 JellyGel（M_ChrysaoraGel）。不改主场景默认水母。
/// </summary>
[InitializeOnLoad]
public static class ChrysaoraTool
{
    public const string Art = "Assets/Art/Characters/Chrysaora";
    public const string Runtime = "Assets/Resources/Characters/Chrysaora";
    public const string IdleFbx = Art + "/Chrysaora_Idle.fbx";
    public const string ChargeFbx = Art + "/Chrysaora_Charge.fbx";
    public const string UpFbx = Art + "/Chrysaora_Up.fbx";
    public const string AvatarAsset = Art + "/ChrysaoraAvatar.asset";
    public const string IdleAnim = Runtime + "/Chrysaora_Idle.anim";
    public const string ChargeAnim = Runtime + "/Chrysaora_Charge.anim";
    public const string UpAnim = Runtime + "/Chrysaora_Up.anim";
    public const string Controller = Runtime + "/Chrysaora.controller";
    public const string Prefab = Runtime + "/Chrysaora.prefab";
    public const string GelMat = "Assets/Resources/Characters/Chrysaora/M_ChrysaoraGel.mat";

    const string AutoFlag = "Temp/SleepBugSetupChrysaora.flag";

    static ChrysaoraTool()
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

    [MenuItem("SleepBug/角色/遗留/Chrysaora", false, 7)]
    public static void MenuSetupAll()
    {
        SetupAll(true);
    }

    [MenuItem("SleepBug/角色/修复 Rig/Chrysaora", false, 8)]
    public static void MenuFixRig()
    {
        if (EnsureAvatar(true) == null) return;
        PrepareAnimFbx(ChargeFbx, true);
        PrepareAnimFbx(UpFbx, true);
        PrepareIdleFbx(true);
        AssetDatabase.SaveAssets();
        Debug.Log("Chrysaora Rig 已修复。Project 里展开 Charge FBX 应能看到骨骼。");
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
            if (log) Debug.LogError("Chrysaora Clip 提取失败，请确认三份 FBX 已勾选 Import Animation。");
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
                "Chrysaora 已接入：\n" +
                "Idle   " + idle.length.ToString("0.00") + "s ← " + IdleFbx + "\n" +
                "Charge " + charge.length.ToString("0.00") + "s ← " + ChargeFbx + "\n" +
                "Up     " + up.length.ToString("0.00") + "s ← " + UpFbx + "\n" +
                "Controller " + Controller + "\n" +
                "Prefab     " + Prefab + "\n" +
                "材质       " + GelMat);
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
        var copy = Object.Instantiate(src);
        copy.name = "ChrysaoraAvatar";
        AssetDatabase.CreateAsset(copy, AvatarAsset);
    }

    static Avatar BuildStandaloneAvatar(bool log)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx);
        if (prefab == null) return null;
        var instance = Object.Instantiate(prefab);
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
            avatar.name = "ChrysaoraAvatar";
            var existing = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset);
            if (existing != null)
            {
                EditorUtility.CopySerialized(avatar, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(avatar);
                return existing;
            }
            AssetDatabase.CreateAsset(avatar, AvatarAsset);
            return AssetDatabase.LoadAssetAtPath<Avatar>(AvatarAsset);
        }
        finally
        {
            Object.DestroyImmediate(instance);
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

        var copy = Object.Instantiate(src);
        copy.name = Path.GetFileNameWithoutExtension(animPath);
        copy.frameRate = 30f;
        AlignClipPathsToModel(copy);
        var settings = AnimationUtility.GetAnimationClipSettings(copy);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(copy, settings);

        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(copy, existing);
            existing.name = copy.name;
            existing.frameRate = 30f;
            AlignClipPathsToModel(existing);
            var s2 = AnimationUtility.GetAnimationClipSettings(existing);
            s2.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(existing, s2);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(copy);
            return existing;
        }

        AssetDatabase.CreateAsset(copy, animPath);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
    }

    static void SetLoop(AnimationClip clip, bool loop)
    {
        if (clip == null) return;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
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
                if (c > 0 && t.name.IndexOf("joint", System.StringComparison.OrdinalIgnoreCase) >= 0)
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
            bool isJoint = p.IndexOf("joint", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isJoint) continue;
            if (string.IsNullOrEmpty(ns))
            {
                int c = p.IndexOf(':');
                if (c >= 0) parts[i] = p.Substring(c + 1);
            }
            else if (!p.StartsWith(ns, System.StringComparison.Ordinal))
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
        if (instance == null) instance = Object.Instantiate(fbx);

        instance.name = "Chrysaora";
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
            Debug.Log("Chrysaora Prefab 骨骼：skins=" + skinCount + " bones=" + boneCount);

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
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
    }

    static void ApplyGelMaterials(GameObject instance, bool log)
    {
        var gel = AssetDatabase.LoadAssetAtPath<Material>(GelMat);
        if (gel == null)
        {
            if (log) Debug.LogWarning("找不到 " + GelMat + "，Prefab 暂不换凝胶材质。");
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
        if (log) Debug.Log("Chrysaora 已挂 M_ChrysaoraGel，槽位数=" + slots);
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
