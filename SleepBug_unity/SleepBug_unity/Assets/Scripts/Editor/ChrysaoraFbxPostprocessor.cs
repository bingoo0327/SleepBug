using UnityEditor;
using UnityEngine;

/// <summary>
/// Chrysaora：Idle 自建 Avatar；Charge / Up 复制 Idle Avatar，去掉 Arnold 材质导入。
/// </summary>
public class ChrysaoraFbxPostprocessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        var path = assetPath.Replace("\\", "/");
        if (!path.StartsWith(ChrysaoraTool.Art + "/")) return;

        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.importAnimation = true;

        if (path == ChrysaoraTool.IdleFbx)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            return;
        }

        if (path != ChrysaoraTool.ChargeFbx && path != ChrysaoraTool.UpFbx)
            return;

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        var avatar =
            AssetDatabase.LoadAssetAtPath<Avatar>(ChrysaoraTool.AvatarAsset) ??
            AssetDatabase.LoadAssetAtPath<Avatar>(ChrysaoraTool.IdleFbx);
        if (avatar != null)
            importer.sourceAvatar = avatar;
    }
}
