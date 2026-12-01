using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 兼容壳：旧流程 / Prefab 工具仍可能调用本类。
/// 三态 Controller 只允许经 <see cref="JellyThreeStateAnimGraph"/> /
/// <see cref="ShuiMuTool.SetupAll"/> 写入，禁止在此手写残缺状态机。
/// </summary>
public static class MoonJellyAnimatorTool
{
    public const string PulseParam = "Pulse";
    public const string GoParam = JellyThreeStateAnimGraph.GoParam;
    public const string HoldParam = JellyThreeStateAnimGraph.HoldParam;

    const string ModelFbx = SleepBugAssetLayout.ModelFbx;

    /// <summary>转发到 ShuiMu 完整接入，避免旧 AutoPlay flag 再写出残缺图。</summary>
    public static void Setup(bool log)
    {
        Setup(log, false);
    }

    public static void Setup(bool log, bool extractFromFbx)
    {
        SleepBugAssetLayout.Migrate(false);
        if (log)
            Debug.Log("[MoonJellyAnimatorTool] 已转发 → ShuiMuTool.SetupAll（唯一建图入口）");
        ShuiMuTool.SetupAll(log);
    }

    public static Avatar EnsureMoonJellyAvatar(bool log)
    {
        var fbxPath = ModelFbx;
        if (AssetImporter.GetAtPath(fbxPath) == null)
            fbxPath = SleepBugAssetLayout.RuntimeJelly + "/ShuiMu.fbx";

        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            if (log) Debug.LogError("找不到模型 FBX：" + ModelFbx);
            return null;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.SaveAndReimport();

        var nested = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().FirstOrDefault();
        if (nested != null && nested.isValid)
        {
            WriteStandaloneAvatar(nested);
            return AssetDatabase.LoadAssetAtPath<Avatar>(SleepBugAssetLayout.AvatarAsset) ?? nested;
        }

        var built = BuildStandaloneAvatar(fbxPath, log);
        if (built == null && log)
        {
            Debug.LogError(
                "模型导入后仍没有 Avatar。请选中 " + fbxPath +
                " → Rig → Generic → Create From This Model → Apply。");
        }
        return built;
    }

    static void WriteStandaloneAvatar(Avatar src)
    {
        var path = SleepBugAssetLayout.AvatarAsset;
        var existing = AssetDatabase.LoadAssetAtPath<Avatar>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(src, existing);
            EditorUtility.SetDirty(existing);
            return;
        }
        var copy = Object.Instantiate(src);
        copy.name = "ShuiMuAvatar";
        AssetDatabase.CreateAsset(copy, path);
    }

    static Avatar BuildStandaloneAvatar(string fbxPath, bool log)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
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
                    var bones = instance.GetComponentsInChildren<Transform>(true)
                        .Select(t => t.name).Take(40);
                    Debug.LogError("BuildGenericAvatar 失败。层级前几项：\n" + string.Join("\n", bones));
                }
                return null;
            }
            avatar.name = "ShuiMuAvatar";
            var path = SleepBugAssetLayout.AvatarAsset;
            var existing = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(avatar, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(avatar);
                return existing;
            }
            AssetDatabase.CreateAsset(avatar, path);
            return AssetDatabase.LoadAssetAtPath<Avatar>(path);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }
}
