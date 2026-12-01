using UnityEditor;
using UnityEngine;

/// <summary>
/// 月光水母：Idle 自建 Avatar；Charge / Up 复制 Idle Avatar。保留材质重映射（M_MoonJellyfish_01Gel/Body）。
/// </summary>
public class MoonJellyfish01FbxPostprocessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        var path = assetPath.Replace("\\", "/");
        if (!path.StartsWith(MoonJellyfish01Tool.Art + "/")) return;

        var importer = (ModelImporter)assetImporter;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.importAnimation = true;

        if (path == MoonJellyfish01Tool.IdleFbx)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            return;
        }

        bool isCharge = path == MoonJellyfish01Tool.ChargeFbx;
        bool isUp = path.EndsWith("/MoonJellyfish_01_up.fbx") || path.EndsWith("/MoonJellyfish_01_Up.fbx");
        if (!isCharge && !isUp) return;

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        var avatar =
            AssetDatabase.LoadAssetAtPath<Avatar>(MoonJellyfish01Tool.AvatarAsset) ??
            AssetDatabase.LoadAssetAtPath<Avatar>(MoonJellyfish01Tool.IdleFbx);
        if (avatar != null)
            importer.sourceAvatar = avatar;
    }
}
