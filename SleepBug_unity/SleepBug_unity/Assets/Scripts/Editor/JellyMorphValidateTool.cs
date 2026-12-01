using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// 校验可玩形态资源是否齐全、Controller 是否完整三态图。
/// 新角色接入后跑一次菜单，避免残缺图进包。
/// </summary>
public static class JellyMorphValidateTool
{
    public struct Report
    {
        public int CheckedCount;
        public int OkCount;
        public int FailCount;
        public string Summary;
    }

    public static Report ValidateAll(bool logEach)
    {
        var fails = new List<string>();
        int ok = 0;
        int checkedCount = 0;

        // 1) MorphShop 上架：必须齐全
        foreach (var form in MorphShop.Forms)
        {
            checkedCount++;
            if (TryValidatePaths(
                    "Assets/Resources/" + form.Controller + ".controller",
                    "Assets/Resources/" + form.Prefab + ".prefab",
                    FormClipPath(form, "Idle"),
                    FormClipPath(form, "Charge"),
                    FormClipPath(form, "Up"),
                    out var err))
            {
                ok++;
                if (logEach) Debug.Log("[JellyMorphValidate] OK  MorphShop." + form.Id);
            }
            else
            {
                fails.Add("MorphShop." + form.Id + ": " + err);
                if (logEach) Debug.LogError("[JellyMorphValidate] FAIL MorphShop." + form.Id + " — " + err);
            }
        }

        // 2) Resources/Characters 下一层子目录（含未上架）
        var root = "Assets/Resources/Characters";
        if (AssetDatabase.IsValidFolder(root))
        {
            foreach (var folder in AssetDatabase.GetSubFolders(root))
            {
                var name = Path.GetFileName(folder);
                var controllerPath = folder + "/" + name + ".controller";
                if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) == null)
                    continue;

                // 仅三态形态：必须同时有 Idle/Charge/Up clip（虾/大鱼/水滴等跳过）
                var idlePath = folder + "/" + name + "_Idle.anim";
                var chargePath = folder + "/" + name + "_Charge.anim";
                var upPath = folder + "/" + name + "_Up.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath) == null ||
                    AssetDatabase.LoadAssetAtPath<AnimationClip>(chargePath) == null ||
                    AssetDatabase.LoadAssetAtPath<AnimationClip>(upPath) == null)
                    continue;

                bool inShop = false;
                foreach (var form in MorphShop.Forms)
                {
                    if (("Assets/Resources/" + form.Controller + ".controller") == controllerPath)
                    {
                        inShop = true;
                        break;
                    }
                }
                if (inShop) continue;

                checkedCount++;
                if (TryValidatePaths(
                        controllerPath,
                        folder + "/" + name + ".prefab",
                        idlePath,
                        chargePath,
                        upPath,
                        out var err))
                {
                    ok++;
                    if (logEach) Debug.Log("[JellyMorphValidate] OK  " + name);
                }
                else
                {
                    fails.Add(name + ": " + err);
                    if (logEach) Debug.LogError("[JellyMorphValidate] FAIL " + name + " — " + err);
                }
            }
        }

        var sb = new StringBuilder();
        foreach (var f in fails) sb.AppendLine("• " + f);
        return new Report
        {
            CheckedCount = checkedCount,
            OkCount = ok,
            FailCount = fails.Count,
            Summary = sb.ToString()
        };
    }

    static string FormClipPath(MorphShop.Form form, string state)
    {
        var ctrl = "Assets/Resources/" + form.Controller + ".controller";
        var dir = System.IO.Path.GetDirectoryName(ctrl)?.Replace('\\', '/');
        var name = System.IO.Path.GetFileNameWithoutExtension(ctrl);
        return dir + "/" + name + "_" + state + ".anim";
    }

    public static bool TryValidatePaths(
        string controllerPath,
        string prefabPath,
        string idlePath,
        string chargePath,
        string upPath,
        out string error)
    {
        error = null;
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (ctrl == null)
        {
            error = "缺少 Controller " + controllerPath;
            return false;
        }
        if (!JellyThreeStateAnimGraph.TryValidate(ctrl, out var graphErr))
        {
            error = graphErr;
            return false;
        }
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath) == null)
        {
            error = "缺少 Idle " + idlePath;
            return false;
        }
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(chargePath) == null)
        {
            error = "缺少 Charge " + chargePath;
            return false;
        }
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(upPath) == null)
        {
            error = "缺少 Up " + upPath;
            return false;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
        {
            error = "缺少 Prefab " + prefabPath;
            return false;
        }
        return true;
    }
}
