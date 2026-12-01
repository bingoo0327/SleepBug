using UnityEditor;
using UnityEngine;

/// <summary>
/// PacificSeaNettle：Idle 自建 Avatar；Charge / Up 复制 Idle Avatar，并保留骨骼层级。
/// </summary>
public class PacificSeaNettleFbxPostprocessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        var path = assetPath.Replace("\\", "/");
        if (!path.StartsWith(PacificSeaNettleTool.Art + "/")) return;

        var importer = (ModelImporter)assetImporter;
        if (path == PacificSeaNettleTool.IdleFbx)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeBones = false;
            importer.preserveHierarchy = true;
            importer.optimizeGameObjects = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            return;
        }

        if (path != PacificSeaNettleTool.ChargeFbx && path != PacificSeaNettleTool.UpFbx)
            return;

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        var avatar =
            AssetDatabase.LoadAssetAtPath<Avatar>(PacificSeaNettleTool.AvatarAsset) ??
            AssetDatabase.LoadAssetAtPath<Avatar>(PacificSeaNettleTool.IdleFbx);
        if (avatar != null)
            importer.sourceAvatar = avatar;
    }
}
