using UnityEditor;
using UnityEngine;

/// <summary>
/// 垃圾 FBX：导入材质（可多槽），不做动画。
/// </summary>
public class TrashFbxPostprocessor : AssetPostprocessor
{
    const string TrashArt = "Assets/Art/Environment/Trash/";

    void OnPreprocessModel()
    {
        if (assetPath == null || !assetPath.StartsWith(TrashArt)) return;
        if (!assetPath.EndsWith(".fbx") && !assetPath.EndsWith(".FBX") &&
            !assetPath.EndsWith(".obj") && !assetPath.EndsWith(".OBJ"))
            return;

        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importAnimation = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.External;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialSearch = ModelImporterMaterialSearch.Local;
        importer.optimizeMeshPolygons = true;
        importer.optimizeMeshVertices = true;
        importer.isReadable = false;
        importer.meshCompression = ModelImporterMeshCompression.Low;
    }
}
