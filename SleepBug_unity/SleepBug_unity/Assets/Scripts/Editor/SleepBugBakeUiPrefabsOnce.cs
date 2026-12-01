#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ??? Bake flag ??? SettingsContent / DepthHUD ?? Prefab?????????
/// </summary>
[InitializeOnLoad]
public static class SleepBugBakeUiPrefabsOnce
{
    const string SettingsFlag = "Temp/SleepBugBakeSettingsContent.flag";
    const string HudFlag = "Temp/SleepBugBakeDepthHud.flag";
    const string SkillRowFlag = "Temp/SleepBugBakeTideSkillListRow.flag";
    const string SkillIconFlag = "Temp/SleepBugReimportSkillIcons.flag";
    const string SkillPreviewFlag = "Temp/SleepBugSyncTideSkillPreview.flag";

    static SleepBugBakeUiPrefabsOnce()
    {
        EditorApplication.delayCall += TryBake;
    }

    static void TryBake()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += TryBake;
            return;
        }

        string root = Directory.GetCurrentDirectory();
        bool bakeSettings = File.Exists(Path.Combine(root, SettingsFlag));
        bool bakeHud = File.Exists(Path.Combine(root, HudFlag));
        bool bakeSkillRow = File.Exists(Path.Combine(root, SkillRowFlag));
        bool reimportIcons = File.Exists(Path.Combine(root, SkillIconFlag));
        bool syncSkillPreview = File.Exists(Path.Combine(root, SkillPreviewFlag));
        if (!bakeSettings && !bakeHud && !bakeSkillRow && !reimportIcons && !syncSkillPreview) return;

        if (reimportIcons)
        {
            File.Delete(Path.Combine(root, SkillIconFlag));
            SleepBugUiSliceImporter.ReimportSkillIcons();
            Debug.Log("[SleepBugBake] Skill circular icons reimported.");
        }
        if (bakeSettings)
        {
            File.Delete(Path.Combine(root, SettingsFlag));
            UiModalShellPrefabTool.GenerateSettingsContent();
            Debug.Log("[SleepBugBake] SettingsContent Prefab written.");
        }
        if (bakeHud)
        {
            File.Delete(Path.Combine(root, HudFlag));
            DepthHudPrefabTool.GenerateQuiet();
            Debug.Log("[SleepBugBake] DepthHUD Prefab written.");
        }
        if (bakeSkillRow)
        {
            File.Delete(Path.Combine(root, SkillRowFlag));
            UiModalShellPrefabTool.GenerateTideSkillListRow();
            UiModalShellPrefabTool.GenerateTideSkillContent();
            Debug.Log("[SleepBugBake] TideSkillListRow + TideSkillContent Prefab written.");
        }
        if (syncSkillPreview)
        {
            File.Delete(Path.Combine(root, SkillPreviewFlag));
            UiModalShellPrefabTool.SyncTideSkillContentPreviewRows();
            Debug.Log("[SleepBugBake] TideSkillContent preview rows synced from ListRow.");
        }
    }

    [MenuItem("SleepBug/UI/????/?? Content????? Prefab?", false, 36)]
    public static void MenuBakeSettings()
    {
        UiModalShellPrefabTool.GenerateSettingsContent();
    }

    /// <summary>? -executeMethod ??????</summary>
    public static void BakeFromCli()
    {
        UiModalShellPrefabTool.GenerateSettingsContent();
        DepthHudPrefabTool.GenerateQuiet();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SleepBugBake] CLI bake done: SettingsContent + DepthHUD");
    }
}
#endif
