using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// 从 Art/Characters/Bigfish/BigFish.fbx 导入骨骼动画，生成游泳循环 Controller + Prefab。
/// </summary>
public static class BigFishSilhouetteTool
{
    public const string ArtFbx = "Assets/Art/Characters/Bigfish/BigFish.fbx";
    public const string RuntimeFolder = "Assets/Resources/Characters/BigFish";
    public const string RuntimeFbx = RuntimeFolder + "/BigFish.fbx";
    public const string SwimAnim = RuntimeFolder + "/BigFish_Swim.anim";
    public const string Controller = RuntimeFolder + "/BigFish.controller";
    public const string Prefab = RuntimeFolder + "/BigFishSilhouette.prefab";

    [MenuItem("SleepBug/环境/BigFish 剪影", false, 8)]
    public static void MenuSetup()
    {
        Setup(true);
    }

    public static void Setup(bool log)
    {
        var art = AssetDatabase.LoadAssetAtPath<GameObject>(ArtFbx);
        if (art == null)
        {
            if (log) Debug.LogError("找不到 Art BigFish：" + ArtFbx);
            return;
        }

        EnsureFolder(RuntimeFolder);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RuntimeFbx) == null)
        {
            if (!AssetDatabase.CopyAsset(ArtFbx, RuntimeFbx) && log)
                Debug.LogWarning("CopyAsset 失败：" + RuntimeFbx);
            AssetDatabase.Refresh();
        }

        PrepareImport(ArtFbx);
        PrepareImport(RuntimeFbx);
        AssetDatabase.Refresh();

        var clip = ExtractSwimClip(log);
        if (clip == null)
        {
            if (log) Debug.LogError("BigFish 未能提取游泳动画。请确认 FBX 含动画轨，并勾选 Import Animation。");
            return;
        }
        SetLoop(clip, true);

        var controller = BuildController(clip);
        var prefab = RebuildPrefab(controller, log);

        if (log)
        {
            Debug.Log(
                "BigFish 已接入：\n" +
                "Swim  " + clip.length.ToString("0.00") + "s\n" +
                "Controller " + Controller + "\n" +
                "Prefab     " + Prefab +
                "\n运行时 Resources/" + SleepBugAssets.BigFish);
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }
    }

    static void PrepareImport(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.SaveAndReimport();
    }

    static AnimationClip ExtractSwimClip(bool log)
    {
        var source = AssetDatabase.LoadAllAssetsAtPath(RuntimeFbx)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
        if (source == null)
        {
            source = AssetDatabase.LoadAllAssetsAtPath(ArtFbx)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
        }
        if (source == null) return null;

        var copy = Object.Instantiate(source);
        copy.name = "BigFish_Swim";
        copy.legacy = false;
        AssetDatabase.DeleteAsset(SwimAnim);
        AssetDatabase.CreateAsset(copy, SwimAnim);
        AssetDatabase.SaveAssets();
        if (log) Debug.Log("已提取 BigFish 游泳 Clip ← " + source.name + " (" + source.length.ToString("0.00") + "s)");
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(SwimAnim);
    }

    static void SetLoop(AnimationClip clip, bool loop)
    {
        if (clip == null) return;
        var so = new SerializedObject(clip);
        var loopTime = so.FindProperty("m_AnimationClipSettings.m_LoopTime");
        if (loopTime != null) loopTime.boolValue = loop;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(clip);
    }

    static AnimatorController BuildController(AnimationClip swim)
    {
        AssetDatabase.DeleteAsset(Controller);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(Controller);
        var sm = ctrl.layers[0].stateMachine;
        var state = sm.AddState("Swim");
        state.motion = swim;
        sm.defaultState = state;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    static GameObject RebuildPrefab(RuntimeAnimatorController controller, bool log)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(RuntimeFbx)
                     ?? AssetDatabase.LoadAssetAtPath<GameObject>(ArtFbx);
        if (source == null) return null;

        var instance = Object.Instantiate(source);
        instance.name = "BigFishSilhouette";

        var anim = instance.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = instance.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        anim.enabled = true;

        // 去掉可能自带的多余 Animation
        foreach (var legacy in instance.GetComponentsInChildren<Animation>(true))
            Object.DestroyImmediate(legacy);

        EnsureFolder(RuntimeFolder);
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Prefab);
        Object.DestroyImmediate(instance);
        if (log && prefab == null) Debug.LogError("保存 BigFish Prefab 失败：" + Prefab);
        return prefab;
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
