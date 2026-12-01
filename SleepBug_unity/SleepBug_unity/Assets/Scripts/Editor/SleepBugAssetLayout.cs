using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Resources = 运行时正式资源；Art = Maya 源文件。
/// 整夹 MoveAsset 在父目录未导入时会失败，因此按文件合并迁移。
/// </summary>
[InitializeOnLoad]
public static class SleepBugAssetLayout
{
    public const string ArtJelly = "Assets/Art/Characters/ShuiMu";
    public const string RuntimeJelly = "Assets/Resources/Characters/ShuiMu";
    public const string ModelFbx = ArtJelly + "/ShuiMu_Idle.fbx";
    public const string AvatarAsset = ArtJelly + "/ShuiMuAvatar.asset";
    public const string IdleFbx = ArtJelly + "/ShuiMu_Idle.fbx";
    public const string ChargeFbx = ArtJelly + "/ShuiMu_Charge.fbx";
    public const string UpFbx = ArtJelly + "/ShuiMu_Up.fbx";
    public const string IdleAnim = RuntimeJelly + "/ShuiMu_Idle.anim";
    public const string ChargeAnim = RuntimeJelly + "/ShuiMu_Charge.anim";
    public const string UpAnim = RuntimeJelly + "/ShuiMu_Up.anim";
    public const string Controller = RuntimeJelly + "/ShuiMu.controller";
    public const string JellyPrefab = RuntimeJelly + "/ShuiMu.prefab";
    const string OldJelly = "Assets/Art/MOD/MoonJelly";
    const string LegacyArtJelly = "Assets/Art/Characters/MoonJelly";
    const string LegacyRuntimeJelly = "Assets/Resources/Characters/MoonJelly";

    static readonly string[] RuntimeFolders =
    {
        "Assets/Art/Characters",
        "Assets/Art/Environment",
        "Assets/Art/Environment/Trash",
        "Assets/Art/VFX",
        "Assets/Resources/Characters/ShuiMu",
        "Assets/Resources/Characters/MoonJellyfish_01",
        "Assets/Art/Characters/MoonJellyfish_01",
        "Assets/Art/Characters/ShuiMu",
        "Assets/Resources/Characters/PacificSeaNettle",
        "Assets/Resources/Characters/Chrysaora",
        "Assets/Art/Characters/Chrysaora",
        "Assets/Resources/Characters/BigFish",
        "Assets/Art/Characters/PacificSeaNettle",
        "Assets/Art/Characters/Bigfish",
        "Assets/Resources/Materials",
        "Assets/Resources/Environment/Trash",
        "Assets/Resources/Environment/Rocks",
        "Assets/Resources/VFX",
        "Assets/Resources/UI",
        "Assets/Resources/Audio/Sfx",
        "Assets/Resources/Audio/Amb",
    };

    static SleepBugAssetLayout()
    {
        EditorApplication.delayCall += () => Migrate(false);
    }

    [MenuItem("SleepBug/工具/整理资源目录", false, 20)]
    public static void MenuMigrate()
    {
        var ok = Migrate(true);
        Debug.Log(ok
            ? "资源目录已就绪（命名见 .cursor/rules/naming-assets.mdc）：\nResources  " + JellyPrefab + "\nArt        " + ModelFbx
            : "资源目录整理未完成。请看 Console Warning。");
    }

    public static bool HasAnimFbx()
    {
        return DiskFileExists(IdleFbx) && DiskFileExists(ChargeFbx) && DiskFileExists(UpFbx);
    }

    public static bool HasRuntimeClips()
    {
        return DiskFileExists(IdleAnim) && DiskFileExists(ChargeAnim) && DiskFileExists(UpAnim);
    }

    public static bool Migrate(bool log)
    {
        foreach (var folder in RuntimeFolders)
            EnsureFolder(folder);

        RenameMoonJellyToShuiMu();

        if (Directory.Exists(ToDisk(OldJelly)))
            MergeFolder(OldJelly, ArtJelly);

        EnsureFolder(ArtJelly + "/Source");
        EnsureFolder(ArtJelly + "/Anim");
        EnsureFolder(ArtJelly + "/Animators");

        MoveFile(ArtJelly + "/MoonJelly_An01.fbx", ModelFbx);
        MoveFile(ArtJelly + "/Prefabs/ShuiMu.prefab", JellyPrefab);
        MoveFile("Assets/Resources/MoonJelly.prefab", JellyPrefab);
        MoveFile("Assets/Resources/Characters/MoonJelly.prefab", JellyPrefab);
        MoveFile("Assets/Resources/Characters/ShuiMu/Prefabs/ShuiMu.prefab", JellyPrefab);

        // 旧命名 → 规范命名
        MoveFile("Assets/Resources/UI/Qipao01.png", "Assets/Resources/UI/T_Bubble.png");
        MoveFile("Assets/Resources/UI/Dian01.png", "Assets/Resources/UI/T_SnowDot.png");
        MoveFile("Assets/Resources/SleepBug/Mat_BubbleSprite.mat", "Assets/Resources/Materials/M_Bubble.mat");
        MoveFile("Assets/Resources/SleepBug/Mat_JellyGel.mat", "Assets/Resources/Materials/M_JellyGel.mat");
        MoveFile("Assets/Resources/SleepBug/Mat_MarineSnow.mat", "Assets/Resources/Materials/M_MarineSnow.mat");
        MoveFile("Assets/Resources/SleepBug/Mat_DeepBackdrop.mat", "Assets/Resources/Materials/M_DeepBackdrop.mat");
        MoveFile("Assets/Resources/SleepBug/Mat_ColorUnlit.mat", "Assets/Resources/Materials/M_ColorUnlit.mat");
        MoveFile("Assets/Scenes/SampleScene.unity", "Assets/Scenes/SleepBug_Main.unity");
        MoveFile("Assets/Settings/SampleSceneProfile.asset", "Assets/Settings/SleepBug_MainProfile.asset");
        MoveFile("Assets/Shaders/BubbleSprite.shader", "Assets/Shaders/Bubble.shader");

        DeleteAsset("Assets/Resources/MoonJelly_An01.prefab");
        DeleteAsset("Assets/Resources/MoonJellySwim.anim");
        DeleteAsset(ArtJelly + "/ShuiMu_Charge.anim");
        DeleteAsset(ArtJelly + "/ShuiMu_Idle.anim");
        DeleteEmptyFolder(ArtJelly + "/Prefabs");
        DeleteEmptyFolder("Assets/Resources/SleepBug");
        DeleteEmptyFolder("Assets/Resources/Characters/ShuiMu/Prefabs");
        DeleteEmptyFolder("Assets/Resources/Characters/ShuiMu/Materials");
        DeleteEmptyFolder(LegacyArtJelly);
        DeleteEmptyFolder(LegacyRuntimeJelly);
        DeleteEmptyFolder(OldJelly);
        DeleteEmptyFolder("Assets/Art/MOD");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        var ok = HasRuntimeClips();
        if (log && !ok)
            Debug.LogWarning("还找不到运行时三态 Clip：" + IdleAnim);
        return ok;
    }

    static void RenameMoonJellyToShuiMu()
    {
        EnsureFolder(ArtJelly);
        EnsureFolder(RuntimeJelly);
        MoveFile(LegacyArtJelly + "/MoonJelly_Idle.fbx", IdleFbx);
        MoveFile(LegacyArtJelly + "/MoonJelly_Charge.fbx", ChargeFbx);
        MoveFile(LegacyArtJelly + "/MoonJelly_Up.fbx", UpFbx);
        MoveFile(LegacyArtJelly + "/MoonJellyAvatar.asset", AvatarAsset);
        MoveFile(LegacyRuntimeJelly + "/MoonJelly_Idle.anim", IdleAnim);
        MoveFile(LegacyRuntimeJelly + "/MoonJelly_Charge.anim", ChargeAnim);
        MoveFile(LegacyRuntimeJelly + "/MoonJelly_Up.anim", UpAnim);
        MoveFile(LegacyRuntimeJelly + "/MoonJelly.controller", Controller);
        MoveFile(LegacyRuntimeJelly + "/MoonJelly.prefab", JellyPrefab);
        MergeFolder(LegacyArtJelly + "/Source", ArtJelly + "/Source");
        MergeFolder(LegacyArtJelly + "/Anim", ArtJelly + "/Anim");
        MergeFolder(LegacyArtJelly + "/Animators", ArtJelly + "/Animators");
    }

    static void MergeFolder(string from, string to)
    {
        var abs = ToDisk(from);
        if (!Directory.Exists(abs)) return;
        EnsureFolder(to);

        foreach (var dir in Directory.GetDirectories(abs))
        {
            var name = Path.GetFileName(dir);
            MergeFolder(from + "/" + name, to + "/" + name);
        }

        foreach (var file in Directory.GetFiles(abs))
        {
            if (file.EndsWith(".meta")) continue;
            var name = Path.GetFileName(file);
            MoveFile(from + "/" + name, to + "/" + name);
        }

        DeleteEmptyFolder(from);
    }

    static void EnsureFolder(string path)
    {
        path = path.Replace("\\", "/").TrimEnd('/');
        if (AssetDatabase.IsValidFolder(path)) return;

        var parts = path.Split('/');
        var cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            var next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                var guid = AssetDatabase.CreateFolder(cur, parts[i]);
                if (string.IsNullOrEmpty(guid))
                {
                    Directory.CreateDirectory(ToDisk(next));
                    AssetDatabase.Refresh();
                    AssetDatabase.ImportAsset(next);
                }
            }
            cur = next;
        }
    }

    static void MoveFile(string from, string to)
    {
        from = from.Replace("\\", "/");
        to = to.Replace("\\", "/");
        if (from == to || Exists(to)) return;
        if (!Exists(from) && !DiskFileExists(from)) return;

        EnsureFolder(Path.GetDirectoryName(to).Replace("\\", "/"));
        var err = AssetDatabase.MoveAsset(from, to);
        if (string.IsNullOrEmpty(err)) return;

        var src = ToDisk(from);
        var dst = ToDisk(to);
        if (!File.Exists(src))
        {
            Debug.LogWarning("资源移动失败 " + from + " → " + to + "\n" + err);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(dst) ?? "");
        File.Move(src, dst);
        var srcMeta = src + ".meta";
        var dstMeta = dst + ".meta";
        if (File.Exists(srcMeta) && !File.Exists(dstMeta))
            File.Move(srcMeta, dstMeta);
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(to);
    }

    static void DeleteAsset(string path)
    {
        if (Exists(path) || DiskFileExists(path))
            AssetDatabase.DeleteAsset(path);
    }

    static void DeleteEmptyFolder(string path)
    {
        if (!Directory.Exists(ToDisk(path))) return;
        if (FolderHasNonMetaFiles(path)) return;
        if (AssetDatabase.IsValidFolder(path))
            AssetDatabase.DeleteAsset(path);
        else
        {
            var abs = ToDisk(path);
            try { Directory.Delete(abs, true); }
            catch { /* Unity may still hold it */ }
            var meta = abs + ".meta";
            if (File.Exists(meta)) File.Delete(meta);
        }
    }

    static bool FolderHasNonMetaFiles(string folder)
    {
        var abs = ToDisk(folder);
        if (!Directory.Exists(abs)) return false;
        return Directory.GetFiles(abs, "*", SearchOption.AllDirectories)
            .Any(f => !f.EndsWith(".meta"));
    }

    static bool Exists(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Object>(path) != null
               || AssetDatabase.IsValidFolder(path)
               || DiskFileExists(path);
    }

    static bool DiskFileExists(string assetPath)
    {
        return File.Exists(ToDisk(assetPath));
    }

    static string ToDisk(string assetPath)
    {
        return Path.Combine(
            Directory.GetCurrentDirectory(),
            assetPath.Replace("/", Path.DirectorySeparatorChar.ToString()));
    }
}
