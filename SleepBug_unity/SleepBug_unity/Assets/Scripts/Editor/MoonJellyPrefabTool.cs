using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 从 An01 FBX 生成可在 Project 里点开的 Prefab，并挂上三态 Animator。
/// </summary>
public static class MoonJellyPrefabTool
{
    public const string ModelPath = SleepBugAssetLayout.ModelFbx;
    public const string VisiblePrefabPath = SleepBugAssetLayout.JellyPrefab;
    public const string ResourcesPrefabPath = SleepBugAssetLayout.JellyPrefab;
    const string ClipPath = SleepBugAssetLayout.IdleAnim;
    const string ScenePath = "Assets/Scenes/SleepBug_Main.unity";

    // 旧菜单「创建/生成水母 Prefab」已下线，请用 SleepBug/Setup ShuiMu。
    // EnsureAssets 仍供 SleepBugBuild / 自动流程调用。

    public static GameObject EnsureAssets(bool log)
    {
        SleepBugAssetLayout.Migrate(log);
        var avatar = MoonJellyAnimatorTool.EnsureMoonJellyAvatar(log);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (fbx == null)
        {
            if (log) Debug.LogError("找不到模型：" + ModelPath);
            return null;
        }

        EnsureFolder("Assets/Resources/Characters/ShuiMu/Prefabs");

        GameObject instance = null;
        try
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        }
        catch
        {
            instance = null;
        }
        if (instance == null)
            instance = Object.Instantiate(fbx);

        instance.name = "ShuiMu";
        if (PrefabUtility.IsPartOfPrefabInstance(instance))
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
        int boneCount = skin != null && skin.bones != null ? skin.bones.Length : 0;
        int jointCount = 0;
        foreach (var t in instance.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf("joint", System.StringComparison.OrdinalIgnoreCase) >= 0)
                jointCount++;
        }
        if (log)
            Debug.Log("Prefab 骨骼检查：SkinnedMeshRenderer.bones=" + boneCount + "  joint节点=" + jointCount);

        var anim = instance.GetComponentInChildren<Animator>();
        if (anim == null) anim = instance.AddComponent<Animator>();
        if (avatar != null) anim.avatar = avatar;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (boneCount == 0 && log)
            Debug.LogError("Prefab 没有蒙皮骨骼。请看 " + ModelPath + " 的 Rig：必须 Generic + Create From This Model，不要 Copy From Other。");

        PrefabUtility.SaveAsPrefabAsset(instance, ResourcesPrefabPath);
        Object.DestroyImmediate(instance);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 重建 Prefab 会清空 Controller，立刻挂回三态动画
        ShuiMuTool.SetupAll(false, false);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisiblePrefabPath);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        var moonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MoonJellyfish01Tool.Prefab);
        var moonClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(MoonJellyfish01Tool.IdleAnim);
        BindScene(moonPrefab != null ? moonPrefab : prefab, moonClip != null ? moonClip : clip);

        if (log)
        {
            if (prefab == null)
                Debug.LogError("Prefab 写入失败。");
            else
                Debug.Log("水母 Prefab：" + ResourcesPrefabPath);
        }

        return prefab;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace("\\", "/");
        var name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static void BindScene(GameObject prefab, AnimationClip clip)
    {
        var scene = EditorSceneManager.GetActiveScene();
        var preview = Object.FindObjectOfType<MoonJellyPreview>();
        var boot = Object.FindObjectOfType<DeepSeaBootstrap>();
        if (preview == null && boot == null && scene.path == ScenePath)
            return;

        if (preview != null)
        {
            var so = new SerializedObject(preview);
            if (prefab != null) so.FindProperty("jellyPrefab").objectReferenceValue = prefab;
            if (clip != null) so.FindProperty("swimClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(preview.gameObject.scene);
        }

        if (boot != null)
        {
            var so = new SerializedObject(boot);
            if (boot != null && so.FindProperty("jellyPrefab") != null)
            {
                if (prefab != null) so.FindProperty("jellyPrefab").objectReferenceValue = prefab;
                if (clip != null) so.FindProperty("swimClip").objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(boot.gameObject.scene);
            }
        }
    }
}
