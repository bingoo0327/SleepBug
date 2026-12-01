using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class SleepBugAutoPlay
{
    const string PlayFlag = "Temp/SleepBugPlay.flag";
    const string StopFlag = "Temp/SleepBugStopPlay.flag";
    const string SetupAnimFlag = "Temp/SleepBugSetupAnim.flag";
    const string SetupChrysaoraFlag = "Temp/SleepBugSetupChrysaora.flag";
    const string SetupMoonJellyfishFlag = "Temp/SleepBugSetupMoonJellyfish.flag";
    const string SetupCannonballFlag = "Temp/SleepBugSetupCannonball.flag";
    const string SetupCrownFlag = "Temp/SleepBugSetupCrown.flag"; // Crown jelly auto-setup
    const string SetupShuiMuFlag = "Temp/SleepBugSetupShuiMu.flag";
    const string SetupZhangyuFlag = "Temp/SleepBugSetupZhangyu.flag";
    const string SetupPangxieFlag = "Temp/SleepBugSetupPangxie.flag";
    const string TrashPrefabFlag = "Temp/SleepBugTrashPrefab.flag";
    const string TrashMatRenameFlag = "Temp/SleepBugTrashMatRename.flag";
    const string BakeSettingsContentFlag = "Temp/SleepBugBakeSettingsContent.flag";
    const string BakeDepthHudFlag = "Temp/SleepBugBakeDepthHud.flag";

    static double _nextSetupTry;

    static SleepBugAutoPlay()
    {
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling) return;

        var stop = Path.Combine(Directory.GetCurrentDirectory(), StopFlag);
        if (File.Exists(stop))
        {
            File.Delete(stop);
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            return;
        }

        var matRename = Path.Combine(Directory.GetCurrentDirectory(), TrashMatRenameFlag);
        if (File.Exists(matRename))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(matRename);
            TrashMaterialRenameTool.RenameAllQuiet();
            return;
        }

        var bakeSettings = Path.Combine(Directory.GetCurrentDirectory(), BakeSettingsContentFlag);
        if (File.Exists(bakeSettings))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(bakeSettings);
            UiModalShellPrefabTool.GenerateSettingsContent();
            Debug.Log("[SleepBug] 已烘焙 SettingsContent Prefab");
            return;
        }

        var bakeHud = Path.Combine(Directory.GetCurrentDirectory(), BakeDepthHudFlag);
        if (File.Exists(bakeHud))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(bakeHud);
            DepthHudPrefabTool.GenerateQuiet();
            Debug.Log("[SleepBug] 已烘焙 DepthHUD Prefab");
            return;
        }

        var trash = Path.Combine(Directory.GetCurrentDirectory(), TrashPrefabFlag);
        if (File.Exists(trash))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(trash);
            TrashPrefabTool.BuildAllQuiet();
            return;
        }

        var moon = Path.Combine(Directory.GetCurrentDirectory(), SetupMoonJellyfishFlag);
        if (File.Exists(moon))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(moon);
            MoonJellyfish01Tool.SetupAll(true);
            return;
        }

        var chrys = Path.Combine(Directory.GetCurrentDirectory(), SetupChrysaoraFlag);
        if (File.Exists(chrys))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(chrys);
            ChrysaoraTool.SetupAll(true);
            return;
        }

        var cannon = Path.Combine(Directory.GetCurrentDirectory(), SetupCannonballFlag);
        if (File.Exists(cannon))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(cannon);
            CannonballTool.SetupAll(true);
            return;
        }

        var crown = Path.Combine(Directory.GetCurrentDirectory(), SetupCrownFlag);
        if (File.Exists(crown))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(crown);
            CrownTool.SetupAll(true);
            return;
        }

        var shuiMu = Path.Combine(Directory.GetCurrentDirectory(), SetupShuiMuFlag);
        if (File.Exists(shuiMu))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(shuiMu);
            ShuiMuTool.SetupAll(true);
            return;
        }

        var zhangyu = Path.Combine(Directory.GetCurrentDirectory(), SetupZhangyuFlag);
        if (File.Exists(zhangyu))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(zhangyu);
            ZhangyuTool.SetupAll(true);
            return;
        }

        var pangxie = Path.Combine(Directory.GetCurrentDirectory(), SetupPangxieFlag);
        if (File.Exists(pangxie))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            File.Delete(pangxie);
            PangxieTool.SetupAll(true);
            return;
        }

        var setup = Path.Combine(Directory.GetCurrentDirectory(), SetupAnimFlag);
        if (File.Exists(setup))
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            if (EditorApplication.timeSinceStartup < _nextSetupTry)
                return;
            if (!SleepBugAssetLayout.Migrate(false))
            {
                _nextSetupTry = EditorApplication.timeSinceStartup + 2.0;
                return;
            }
            File.Delete(setup);
            ShuiMuTool.SetupAll(true);
            return;
        }

        var play = Path.Combine(Directory.GetCurrentDirectory(), PlayFlag);
        if (!File.Exists(play)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(play);

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.IsValid() && scene.isDirty)
            EditorSceneManager.SaveScene(scene);

        Debug.Log("[SleepBug] 自动进入 Play");
        EditorApplication.EnterPlaymode();
    }
}
