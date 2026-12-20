#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>烘焙签到 Content / 深海榜 Content Prefab（只生成中间 Content，挂进共用 UiModalShell）。</summary>
public static class SignInRankPrefabTool
{
    public const string PrefabDir = "Assets/Resources/UI/Prefabs";
    public const string SignInContentPath = PrefabDir + "/SignInContent.prefab";
    public const string RankContentPath = PrefabDir + "/RankContent.prefab";

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
        if (!AssetDatabase.IsValidFolder(PrefabDir))
            AssetDatabase.CreateFolder("Assets/Resources/UI", "Prefabs");
    }

    [MenuItem("SleepBug/UI/重新生成/签到 Content", false, 45)]
    public static void GenerateSignInContent()
    {
        EnsureFolders();
        var go = SignInPanel.CreateContentHierarchyForPrefab();
        if (go == null || go.GetComponent<SignInContentView>() == null)
        {
            Debug.LogError("[SignInContent] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, SignInContentPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[SignInContent] 已生成：\n" + SignInContentPath);
    }

    [MenuItem("SleepBug/UI/重新生成/深海榜 Content", false, 46)]
    public static void GenerateRankContent()
    {
        EnsureFolders();
        var go = RankPanel.CreateContentHierarchyForPrefab();
        if (go == null || go.GetComponent<RankContentView>() == null)
        {
            Debug.LogError("[RankContent] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, RankContentPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[RankContent] 已生成：\n" + RankContentPath);
    }

    /// <summary>供命令行 -executeMethod 调用。</summary>
    public static void GenerateAll()
    {
        GenerateSignInContent();
        GenerateRankContent();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
#endif
