using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 用水滴静态图标 <c>S_DropDot</c> 生成场景 Prefab（无序列动画）。
/// </summary>
public static class WaterDropPrefabTool
{
    public const string RuntimeDir = "Assets/Resources/Characters/WaterDrop";
    public const string PrefabPath = RuntimeDir + "/WaterDrop.prefab";
    const string DotAssetPath = "Assets/Resources/UI/S_DropDot.png";

    [MenuItem("SleepBug/环境/水滴 Prefab", false, 15)]
    public static void Build()
    {
        EnsureFolder(RuntimeDir);

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DotAssetPath);
        if (sprite == null)
        {
            Debug.LogError("缺少 " + DotAssetPath + "。请先跑 SleepBug → UI → 导入九宫格。");
            return;
        }

        var root = new GameObject("WaterDrop");
        try
        {
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;
            root.transform.localScale = Vector3.one * 0.45f;
            root.AddComponent<WaterDropView>();

            EnsureFolder(RuntimeDir);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log("水滴 Prefab 已生成（静态 S_DropDot）：\n" + PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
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
