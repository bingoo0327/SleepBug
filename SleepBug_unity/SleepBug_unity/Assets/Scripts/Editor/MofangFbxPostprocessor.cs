using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Mofang（魔方）：Idle 自建 Avatar；Idle2 / Idle3 / Charge / Up 复制 Idle 的 Avatar。
/// 不抽取材质到 FBX 目录；保留动画导入，clip 名与 FBX 文件名一致。
/// </summary>
public class MofangFbxPostprocessor : AssetPostprocessor
{
    /// <summary>调色板是硬边色块：点采样 + Clamp + 无 mipmap，避免色块边缘渗色。</summary>
    void OnPreprocessTexture()
    {
        var path = assetPath.Replace("\\", "/");
        if (path != MofangTool.Palette) return;

        var importer = (TextureImporter)assetImporter;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.sRGBTexture = true;
        importer.alphaIsTransparency = false;
        importer.maxTextureSize = 512;
    }

    void OnPreprocessModel()
    {
        var path = assetPath.Replace("\\", "/");
        if (!path.StartsWith(MofangTool.Art + "/")) return;
        if (!MofangTool.IsMofangFbx(path)) return;

        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.importAnimation = true;

        if (path == MofangTool.IdleFbx)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            return;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(MofangTool.IdleFbx);
        if (avatar == null)
            avatar = AssetDatabase.LoadAssetAtPath<Avatar>(MofangTool.AvatarAsset);
        if (avatar != null)
            importer.sourceAvatar = avatar;
    }

    /// <summary>
    /// 五份 FBX 的 take 名均为 Maya 默认 "Take 001"；统一改名为 FBX 文件名。
    /// 显式 clipAnimations 的 firstFrame/lastFrame 不会自动推断，需按 30fps 帧数写入
    /// （Idle 90 / Idle2 90 / Idle3 60 / Charge 30 / Up 60）。
    /// </summary>
    void OnPreprocessAnimation()
    {
        var path = assetPath.Replace("\\", "/");
        if (!path.StartsWith(MofangTool.Art + "/")) return;
        if (!MofangTool.IsMofangFbx(path)) return;

        int lastFrame;
        if (path == MofangTool.IdleFbx) lastFrame = 90;
        else if (path == MofangTool.Idle2Fbx) lastFrame = 90;
        else if (path == MofangTool.Idle3Fbx) lastFrame = 60;
        else if (path == MofangTool.ChargeFbx) lastFrame = 30;
        else if (path == MofangTool.UpFbx) lastFrame = 60;
        else return;

        var importer = (ModelImporter)assetImporter;
        string clipName = Path.GetFileNameWithoutExtension(path);
        importer.clipAnimations = new[]
        {
            new ModelImporterClipAnimation
            {
                takeName = "Take 001",
                name = clipName,
                firstFrame = 0f,
                lastFrame = lastFrame,
                loopTime = path == MofangTool.IdleFbx
            }
        };
    }

    static int _retryLeft;

    /// <summary>Mofang FBX 导入完成后（延迟到下一次更新）触发构建；构建自身的资产变动不触发。</summary>
    void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
        string[] movedAssets, string[] movedFromAssetPaths)
    {
        if (MofangTool.IsBuilding) return;

        bool hit = false;
        foreach (var p in importedAssets)
        {
            if (IsMofangFbxPath(p)) { hit = true; break; }
        }
        if (!hit && movedAssets != null)
        {
            foreach (var p in movedAssets)
            {
                if (IsMofangFbxPath(p)) { hit = true; break; }
            }
        }
        if (!hit) return;

        _retryLeft = 5;
        EditorApplication.delayCall += DelayedAutoSetup;
    }

    static bool IsMofangFbxPath(string p)
    {
        if (string.IsNullOrEmpty(p)) return false;
        p = p.Replace("\\", "/");
        return p.StartsWith(MofangTool.Art + "/") &&
               p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);
    }

    static void DelayedAutoSetup()
    {
        if (MofangTool.IsBuilding) return;
        if (MofangTool.IsComplete()) return;
        if (!MofangTool.SourceClipsReady())
        {
            if (_retryLeft-- > 0)
                EditorApplication.delayCall += DelayedAutoSetup;
            return;
        }
        MofangTool.AutoSetupIfNeeded();
    }
}
