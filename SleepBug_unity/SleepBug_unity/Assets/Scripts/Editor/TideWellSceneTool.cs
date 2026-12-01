using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 生成 / 打开潮涌井 3D 预览场景 TideWell（看效果用，未接正式体力局）。
/// </summary>
public static class TideWellSceneTool
{
    public const string ScenePath = "Assets/Scenes/TideWell.unity";

    [MenuItem("SleepBug/潮涌井/打开或创建 3D 预览场景", false, 40)]
    public static void OpenOrCreate()
    {
        EnsureScene(true);
    }

    [MenuItem("SleepBug/潮涌井/重建 3D 预览场景", false, 41)]
    public static void Rebuild()
    {
        EnsureScene(true, forceRebuild: true);
    }

    /// <summary>供命令行：Unity.exe -batchmode -executeMethod TideWellSceneTool.BatchCreate</summary>
    public static void BatchCreate()
    {
        try
        {
            EnsureScene(false, forceRebuild: true);
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError(e);
            EditorApplication.Exit(1);
        }
    }

    public static void EnsureScene(bool open, bool forceRebuild = false)
    {
        EnsureFolder("Assets/Scenes");

        Scene scene;
        bool created = false;
        if (File.Exists(ScenePath) && !forceRebuild)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        else
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            created = true;
        }

        // 清空后重建，保证可重复菜单生成
        if (forceRebuild || created || Object.FindObjectOfType<TideWellPreview>() == null)
        {
            foreach (var root in scene.GetRootGameObjects())
                Object.DestroyImmediate(root);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.05f, 0.1f, 1f);
            cam.fieldOfView = 42f;
            cam.transform.position = new Vector3(0f, 3f, -7.2f);
            cam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);
            camGo.AddComponent<AudioListener>();
            AddUrpCameraData(camGo);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.55f, 0.78f, 0.95f, 1f);
            light.intensity = 1.05f;
            light.transform.rotation = Quaternion.Euler(38f, -28f, 0f);

            var host = new GameObject("TideWellPreview");
            host.AddComponent<TideWellPreview>();
            // ExecuteAlways：立刻在编辑器里搭出板/钉/球，方便 Scene 视图看效果
            EditorUtility.SetDirty(host);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("已写入潮涌井 3D 预览场景：" + ScenePath + "\n按 Play 看水泡球；菜单可反复重建。");
        }
        else if (open)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        AddToBuildSettings();
        var preview = Object.FindObjectOfType<TideWellPreview>();
        if (preview != null)
        {
            Selection.activeGameObject = preview.gameObject;
            EditorGUIUtility.PingObject(preview.gameObject);
        }
    }

    static void AddUrpCameraData(GameObject camGo)
    {
        var urpType = System.Type.GetType(
            "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
        if (urpType != null && camGo.GetComponent(urpType) == null)
            camGo.AddComponent(urpType);
    }

    static void AddToBuildSettings()
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool hasMain = false;
        bool hasTide = false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].path == "Assets/Scenes/SleepBug_Main.unity") hasMain = true;
            if (list[i].path == ScenePath) hasTide = true;
        }
        if (!hasMain && File.Exists("Assets/Scenes/SleepBug_Main.unity"))
            list.Insert(0, new EditorBuildSettingsScene("Assets/Scenes/SleepBug_Main.unity", true));
        if (!hasTide)
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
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
