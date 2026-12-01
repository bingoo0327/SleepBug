using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 把垃圾 Maya 临时材质名改成 M_{物品}_{部件}，保留 GUID（Prefab 不断引用）。
/// </summary>
public static class TrashMaterialRenameTool
{
    const string ArtMatDir = "Assets/Art/Environment/Trash/Materials";
    const string RuntimeMatDir = "Assets/Resources/Materials/Trash";

    // Art 当前名 → 正式名（按 Prefab 槽位对应）
    static readonly (string from, string to)[] Map =
    {
        ("blinn3", "M_PlasticBottle_Body"),
        ("lambert1", "M_PlasticBottle_Cap"),
        ("blinn5", "M_Can_Body"),
        ("blinn6", "M_Can_Lid"),
        ("blinn4", "M_Bag"),
        ("blinn1", "M_DriftBottle_Glass"),
        ("blinn2", "M_DriftBottle_Cork"),
        ("aiStandardSurface2", "M_DriftBottle_Paper"),
    };

    [MenuItem("SleepBug/环境/重命名垃圾材质", false, 27)]
    public static void RenameMenu()
    {
        RenameAll(true);
    }

    public static void RenameAllQuiet()
    {
        RenameAll(false);
    }

    public static void RenameAll(bool dialog)
    {
        EnsureFolder(RuntimeMatDir);
        int ok = 0;
        var log = new System.Text.StringBuilder();

        for (int i = 0; i < Map.Length; i++)
        {
            string from = Map[i].from;
            string to = Map[i].to;
            string src = ArtMatDir + "/" + from + ".mat";
            string dst = RuntimeMatDir + "/" + to + ".mat";

            // 也处理误拷在 Resources/Environment/Trash/Materials 下的副本
            string alt = "Assets/Resources/Environment/Trash/Materials/" + from + ".mat";

            if (AssetDatabase.LoadAssetAtPath<Material>(src) != null)
            {
                // 先改内部名，再 Move（保留 GUID）
                var mat = AssetDatabase.LoadAssetAtPath<Material>(src);
                if (mat != null && mat.name != to)
                {
                    mat.name = to;
                    EditorUtility.SetDirty(mat);
                }

                if (AssetDatabase.LoadAssetAtPath<Object>(dst) != null)
                {
                    // 目标已存在：若 GUID 不同则删目标再搬
                    string dstGuid = AssetDatabase.AssetPathToGUID(dst);
                    string srcGuid = AssetDatabase.AssetPathToGUID(src);
                    if (dstGuid != srcGuid)
                        AssetDatabase.DeleteAsset(dst);
                }

                string err = AssetDatabase.MoveAsset(src, dst);
                if (!string.IsNullOrEmpty(err))
                {
                    // 同目录改名兜底
                    string local = ArtMatDir + "/" + to + ".mat";
                    err = AssetDatabase.RenameAsset(src, to);
                    if (string.IsNullOrEmpty(err) && AssetDatabase.LoadAssetAtPath<Object>(local) != null)
                        err = AssetDatabase.MoveAsset(local, dst);
                }

                if (string.IsNullOrEmpty(err))
                {
                    ok++;
                    log.AppendLine(from + " → " + to);
                }
                else
                    log.AppendLine("失败 " + from + ": " + err);
            }
            else if (AssetDatabase.LoadAssetAtPath<Material>(dst) != null)
            {
                log.AppendLine("已是 " + to);
                ok++;
            }
            else
                log.AppendLine("缺少 " + src);

            // 清理重复的 Maya 名副本
            if (AssetDatabase.LoadAssetAtPath<Object>(alt) != null)
                AssetDatabase.DeleteAsset(alt);
        }

        // 清空残留目录
        TryDeleteEmpty("Assets/Resources/Environment/Trash/Materials");
        TryDeleteEmpty(ArtMatDir);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg = "垃圾材质重命名 " + ok + "/" + Map.Length + "\n输出：" + RuntimeMatDir + "\n" + log;
        Debug.Log(msg);
        if (dialog)
            EditorUtility.DisplayDialog("重命名垃圾材质", msg, "OK");
    }

    static void TryDeleteEmpty(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;
        string[] left = AssetDatabase.FindAssets("", new[] { folder });
        if (left != null && left.Length > 0) return;
        AssetDatabase.DeleteAsset(folder);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
