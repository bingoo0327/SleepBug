#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// SleepBug 菜单：角色相关聚合入口（接入全部上架形态等）。
/// </summary>
public static class SleepBugMorphMenu
{
    [MenuItem("SleepBug/角色/接入全部上架形态", false, 10)]
    public static void SetupAllShippedMorphs()
    {
        ShuiMuTool.SetupAll(true);
        ZhangyuTool.SetupAll(true);
        PangxieTool.SetupAll(true);
        CannonballTool.SetupAll(true);
        CrownTool.SetupAll(true);
        var report = JellyMorphValidateTool.ValidateAll(logEach: true);
        if (report.FailCount > 0)
            EditorUtility.DisplayDialog("形态接入", "部分失败，见 Console：\n" + report.Summary, "OK");
        else
            EditorUtility.DisplayDialog("形态接入", "上架形态已全部接入并通过校验。", "OK");
    }

    [MenuItem("SleepBug/角色/校验 Controller", false, 12)]
    public static void ValidateMorphs()
    {
        var report = JellyMorphValidateTool.ValidateAll(logEach: true);
        if (report.FailCount == 0)
            Debug.Log("[JellyMorphValidate] 全部通过（检查 " + report.CheckedCount + " 个）");
        else
            Debug.LogError("[JellyMorphValidate] 失败 " + report.FailCount + " / 通过 " + report.OkCount + "\n" + report.Summary);
    }
}
#endif
