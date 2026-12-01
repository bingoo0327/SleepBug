using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 在 Art/VFX/Bubble 生成气泡预览片 Prefab（片 + M_Bubble + T_Bubble），并放到当前场景便于调贴图。
/// </summary>
public static class BubblePreviewTool
{
    public const string Folder = "Assets/Art/VFX/Bubble";
    public const string MeshPath = Folder + "/BubbleQuad.asset";
    public const string PrefabPath = Folder + "/Bubble.prefab";
    public const string MatPath = "Assets/Resources/Materials/M_Bubble.mat";
    public const string TexPath = "Assets/Resources/UI/T_Bubble.png";

    [MenuItem("SleepBug/环境/气泡预览片", false, 25)]
    public static void CreateAndPlace()
    {
        var prefab = EnsurePrefab(true);
        if (prefab == null) return;

        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogWarning("请先打开场景，再执行「创建气泡预览片」。");
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            return;
        }

        var existing = GameObject.Find("BubblePreview");
        GameObject instance;
        if (existing != null)
        {
            instance = existing;
        }
        else
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "BubblePreview";
            PlaceInFrontOfSceneView(instance.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Create Bubble Preview");
            EditorSceneManager.MarkSceneDirty(scene);
        }

        PingKit(instance);
    }

    static void PingKit(Object instance)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Selection.objects = System.Array.FindAll(new Object[] { instance, mesh, mat, tex, prefab }, o => o != null);
        if (prefab != null) EditorGUIUtility.PingObject(prefab);
        Debug.Log("气泡预览片已就绪。改 M_Bubble / T_Bubble 即可看效果。\n" +
                  PrefabPath + "\n" + MatPath + "\n" + TexPath);
    }

    public static GameObject EnsurePrefab(bool log)
    {
        EnsureFolder(Folder);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            if (log) Debug.LogError("找不到气泡材质：" + MatPath);
            return null;
        }

        // 确保材质挂着 T_Bubble
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        if (tex != null && mat.HasProperty("_BaseMap"))
        {
            if (mat.GetTexture("_BaseMap") != tex)
            {
                mat.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(mat);
            }
        }

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (mesh == null)
        {
            mesh = Object.Instantiate(SleepBugPrims.QuadMesh());
            mesh.name = "BubbleQuad";
            AssetDatabase.CreateAsset(mesh, MeshPath);
        }

        var root = new GameObject("Bubble");
        try
        {
            var mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            root.transform.localScale = Vector3.one * 0.35f;

            // 标记：仅编辑预览，不进运行时气泡池
            root.AddComponent<BubblePreviewSheet>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (log) Debug.Log("已写入 " + PrefabPath);
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void PlaceInFrontOfSceneView(Transform t)
    {
        var view = SceneView.lastActiveSceneView;
        if (view != null && view.camera != null)
        {
            var cam = view.camera.transform;
            t.position = cam.position + cam.forward * 2.5f;
            t.rotation = Quaternion.LookRotation(cam.forward, cam.up);
            return;
        }
        t.position = new Vector3(0f, 0f, 2f);
        t.rotation = Quaternion.identity;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parts = path.Split('/');
        var cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            var next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
