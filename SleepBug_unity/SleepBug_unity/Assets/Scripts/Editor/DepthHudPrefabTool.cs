#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 把当前代码布局烘焙成可编辑 Prefab：
/// <c>Assets/Resources/UI/Prefabs/DepthHUD.prefab</c>
/// 之后在 Prefab 里改位置/大小，运行时自动加载。
/// </summary>
public static class DepthHudPrefabTool
{
    public const string PrefabDir = "Assets/Resources/UI/Prefabs";
    public const string PrefabPath = PrefabDir + "/DepthHUD.prefab";

    [MenuItem("SleepBug/UI/重新生成/主界面 HUD", false, 32)]
    public static void Generate()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            bool ok = EditorUtility.DisplayDialog(
                "重新生成 DepthHUD",
                "会用代码默认布局覆盖你手调的 DepthHUD Prefab！\n\n" +
                "日常请只打开 Prefab 改 RectTransform，不要点「重新生成」。\n\n确定覆盖吗？",
                "覆盖", "取消");
            if (!ok) return;
        }
        GenerateQuiet();
    }

    /// <summary>无弹窗（CLI / flag 烘焙用）。</summary>
    public static void GenerateQuiet()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/UI");
        EnsureFolder(PrefabDir);

        var go = DepthHUD.CreateHierarchyForPrefab();
        if (go == null)
        {
            Debug.LogError("[DepthHUD Prefab] CreateHierarchyForPrefab 返回 null");
            return;
        }

        var view = go.GetComponent<DepthHudView>();
        if (view == null || view.depthText == null || view.dropButton == null)
        {
            Debug.LogError("[DepthHUD Prefab] 引用未填全，请检查 CreateHierarchyForPrefab");
            Object.DestroyImmediate(go);
            return;
        }

        // 烘焙右侧进度条渐变进 Prefab
        if (view.riseBarStyle != null)
            view.riseBarStyle.Apply();
        else if (view.barFill != null && view.barFill.transform.parent != null)
        {
            var style = view.barFill.transform.parent.GetComponent<UiGlowBarStyle>();
            if (style != null)
            {
                style.Apply();
                view.riseBarStyle = style;
            }
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[DepthHUD Prefab] 已生成：\n" + PrefabPath +
                  "\n在 Project 双击打开，调 RectTransform / Image 大小位置即可；" +
                  "运行时 DepthHUD.Build() 会优先加载此 Prefab。");
    }

    /// <summary>兼容旧调用名。</summary>
    public static void GenerateFromCode() => GenerateQuiet();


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
