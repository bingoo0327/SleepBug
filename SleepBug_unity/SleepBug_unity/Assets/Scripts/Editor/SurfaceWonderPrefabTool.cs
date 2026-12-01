#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// 生成到达提示 Prefab + 默认淡入淡出 AnimationClip / AnimatorController。
/// 深度带 / 破水面 / 离线等共用这一套动画，只换 Title/Body。
/// </summary>
public static class SurfaceWonderPrefabTool
{
    public const string PrefabDir = "Assets/Resources/UI/Prefabs";
    public const string AnimDir = "Assets/Art/UI/SurfaceWonder";
    public const string EditDir = "Assets/UI/Edit";
    public const string PrefabPath = PrefabDir + "/SurfaceWonder.prefab";
    public const string EditPath = EditDir + "/SurfaceWonder_Edit.prefab";
    public const string ClipPath = AnimDir + "/SurfaceWonder_Play.anim";
    public const string ControllerPath = AnimDir + "/SurfaceWonder.controller";

    const float Duration = 4.9f;
    const float FadeIn = 1.4f;
    const float FadeOut = 1.4f;

    [MenuItem("SleepBug/UI/重新生成/到达提示", false, 56)]
    public static void Generate()
    {
        EnsureFolders();
        var clip = EnsureClip();
        var controller = EnsureController(clip);

        var go = SurfaceWonderView.CreateHierarchyForPrefab();
        var view = go.GetComponent<SurfaceWonderView>();
        if (view == null)
        {
            Debug.LogError("[SurfaceWonder] 构建失败");
            Object.DestroyImmediate(go);
            return;
        }

        if (view.animator == null)
            view.animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        view.animator.runtimeAnimatorController = controller;
        view.animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        view.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var sample = SurfaceWonderCatalog.Get(SurfaceWonderCatalog.SurfaceFirst, 1);
        view.ApplyCopy(sample.Title, sample.Body);

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[SurfaceWonder] 已生成：\n" + PrefabPath +
                  "\n动画：" + ClipPath +
                  "\n调布局/曲线：SleepBug → UI → 打开编辑 → 到达提示");
    }

    [MenuItem("SleepBug/UI/打开编辑/到达提示", false, 57)]
    public static void OpenEdit()
    {
        EnsureFolders();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            Generate();

        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (contentPrefab == null)
        {
            Debug.LogError("[SurfaceWonder_Edit] Prefab 缺失");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab);
        instance.name = "SurfaceWonder_Edit";
        instance.SetActive(true);
        var view = instance.GetComponent<SurfaceWonderView>();
        if (view != null && view.group != null)
            view.group.alpha = 1f;

        var saved = PrefabUtility.SaveAsPrefabAsset(instance, EditPath);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[SurfaceWonder_Edit] 已打开：\n" + EditPath +
                  "\n· 调 Title/Body/Orn；Animation 改 Play 曲线" +
                  "\n· 深度带/破水面/离线共用此动画，文案见 SurfaceWonderCatalog");
    }

    static AnimationClip EnsureClip()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip { name = "SurfaceWonder_Play", frameRate = 60f };
            AssetDatabase.CreateAsset(clip, ClipPath);
        }

        // CanvasGroup.alpha：淡入 → 持平 → 淡出（Unscaled）
        var curve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(FadeIn, 1f),
            new Keyframe(Duration - FadeOut, 1f),
            new Keyframe(Duration, 0f));
        // 平滑端点
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
        }

        clip.ClearCurves();
        clip.SetCurve("", typeof(CanvasGroup), "m_Alpha", curve);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController EnsureController(AnimationClip clip)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        // 清成单状态 Play
        var sm = controller.layers[0].stateMachine;
        while (sm.states.Length > 0)
            sm.RemoveState(sm.states[0].state);

        var play = sm.AddState(SurfaceWonderView.PlayState);
        play.motion = clip;
        sm.defaultState = play;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static void EnsureFolders()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/UI");
        EnsureFolder(PrefabDir);
        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Art/UI");
        EnsureFolder(AnimDir);
        EnsureFolder("Assets/UI");
        EnsureFolder(EditDir);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        var name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        if (!string.IsNullOrEmpty(parent))
            AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
