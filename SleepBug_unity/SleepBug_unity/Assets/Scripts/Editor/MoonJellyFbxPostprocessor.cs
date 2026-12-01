using UnityEditor;
using UnityEngine;

/// <summary>
/// Idle 是带网格的基础模型：Create From This Model。
/// Charge / Up 只复制 Idle 的 Avatar。
/// </summary>
public class MoonJellyFbxPostprocessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        var path = assetPath.Replace("\\", "/");
        var importer = (ModelImporter)assetImporter;
        if (path == SleepBugAssetLayout.ModelFbx)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeBones = false;
            importer.preserveHierarchy = true;
            importer.optimizeGameObjects = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            return;
        }

        if (path != SleepBugAssetLayout.ChargeFbx && path != SleepBugAssetLayout.UpFbx)
            return;

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(SleepBugAssetLayout.ModelFbx);
        if (avatar != null)
            importer.sourceAvatar = avatar;
    }
}
