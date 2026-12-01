#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 烘焙启动页 Prefab：<c>Assets/Resources/UI/Prefabs/BootstrapCover.prefab</c>
/// </summary>
public static class BootstrapCoverPrefabTool
{
    public const string PrefabDir = "Assets/Resources/UI/Prefabs";
    public const string PrefabPath = PrefabDir + "/BootstrapCover.prefab";

    [MenuItem("SleepBug/UI/重新生成/启动页", false, 34)]
    public static void Generate()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/UI");
        EnsureFolder(PrefabDir);

        GameObject go = null;
        try
        {
            go = BootstrapCover.CreateHierarchyForPrefab();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            Debug.LogError("[BootstrapCover Prefab] 构建失败：" + e.Message);
            return;
        }

        if (go == null)
        {
            Debug.LogError("[BootstrapCover Prefab] CreateHierarchyForPrefab 返回 null");
            return;
        }

        var view = go.GetComponent<BootstrapCoverView>();
        if (view == null || view.hitFull == null || (view.logo == null && view.titleFallback == null))
        {
            Debug.LogError("[BootstrapCover Prefab] 引用未填全（hitFull / logo）");
            Object.DestroyImmediate(go);
            return;
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (prefab == null)
        {
            Debug.LogError("[BootstrapCover Prefab] SaveAsPrefabAsset 失败：" + PrefabPath);
            return;
        }

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[BootstrapCover Prefab] 已生成：\n" + PrefabPath +
                  "\n双击打开调 Logo / 提示 / 适龄 / 忠告 的大小位置；" +
                  "运行时 BootstrapCover 会优先加载此 Prefab。");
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
