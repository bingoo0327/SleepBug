using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// 深海荧光小虾 Xia：Art FBX → Resources Prefab + 游泳循环 +
/// 身 M_XiaGel（JellyGel 白荧光）/ 眼 M_XiaEye（纯黑）。
/// </summary>
[InitializeOnLoad]
public static class XiaTool
{
    public const string ArtFbx = "Assets/Art/Characters/Xia/Xia.fbx";
    public const string RuntimeFolder = "Assets/Resources/Characters/Xia";
    public const string RuntimeFbx = RuntimeFolder + "/Xia.fbx";
    public const string SwimAnim = RuntimeFolder + "/Xia_Swim.anim";
    public const string Controller = RuntimeFolder + "/Xia.controller";
    public const string Prefab = RuntimeFolder + "/Xia.prefab";
    public const string GelMat = RuntimeFolder + "/M_XiaGel.mat";
    public const string EyeMat = RuntimeFolder + "/M_XiaEye.mat";
    const string AutoFlag = "Temp/SleepBugSetupXia.flag";

    static XiaTool()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    static void TryAutoSetup()
    {
        var flag = Path.Combine(Directory.GetCurrentDirectory(), AutoFlag);
        if (!File.Exists(flag)) return;
        try { File.Delete(flag); } catch { /* ignore */ }
        Setup(true);
    }
    [MenuItem("SleepBug/环境/Xia 荧光小虾", false, 9)]
    public static void MenuSetup()
    {
        Setup(true);
    }

    public static void BatchSetup()
    {
        try
        {
            Setup(true);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            EditorApplication.Exit(1);
        }
    }

    public static void Setup(bool log)
    {
        var art = AssetDatabase.LoadAssetAtPath<GameObject>(ArtFbx);
        if (art == null)
        {
            if (log) Debug.LogError("找不到 Art Xia：" + ArtFbx);
            return;
        }

        EnsureFolder(RuntimeFolder);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RuntimeFbx) == null)
        {
            if (!AssetDatabase.CopyAsset(ArtFbx, RuntimeFbx) && log)
                Debug.LogWarning("CopyAsset 失败：" + RuntimeFbx);
            AssetDatabase.Refresh();
        }

        PrepareImport(ArtFbx);
        PrepareImport(RuntimeFbx);
        AssetDatabase.Refresh();

        EnsureMaterials(log);

        var clip = ExtractSwimClip(log);
        if (clip == null)
        {
            if (log) Debug.LogError("Xia 未能提取动画。请确认 FBX 含动画轨并勾选 Import Animation。");
            return;
        }
        SetLoop(clip, true);

        var controller = BuildController(clip);
        var prefab = RebuildPrefab(controller, log);

        if (log)
        {
            Debug.Log(
                "Xia jelly ready:\n" +
                "Swim  " + clip.length.ToString("0.00") + "s\n" +
                "Controller " + Controller + "\n" +
                "Prefab     " + Prefab + "\n" +
                "Body       " + GelMat + "\n" +
                "Eye        " + EyeMat);
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }
    }

    static void PrepareImport(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.optimizeBones = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.SaveAndReimport();
    }

    static void EnsureMaterials(bool log)
    {
        var gelShader = Shader.Find("SleepBug/JellyGel");
        if (gelShader == null)
        {
            if (log) Debug.LogError("Missing SleepBug/JellyGel");
        }
        else
        {
            var gel = AssetDatabase.LoadAssetAtPath<Material>(GelMat);
            // 已有材质：保留人工调色；菜单 Setup 不得覆盖
            if (gel != null)
            {
                if (gel.shader != gelShader) gel.shader = gelShader;
                EditorUtility.SetDirty(gel);
                if (log) Debug.Log("Xia gel keep tuned: " + GelMat);
            }
            else
            {
                gel = new Material(gelShader) { name = "M_XiaGel" };
                AssetDatabase.CreateAsset(gel, GelMat);

                // 白色荧光身（仅新建时写入默认）
                gel.SetTexture("_BaseMap", null);
                gel.SetColor("_BaseColor", new Color(0.92f, 0.98f, 1f, 1f));
                gel.SetColor("_MidColor", new Color(0.75f, 0.95f, 1f, 1f));
                gel.SetColor("_TopColor", new Color(1f, 1f, 1f, 1f));
                gel.SetColor("_RimTint", new Color(0.55f, 0.9f, 1f, 1f));
                gel.SetColor("_EmissionColor", new Color(0.55f, 0.92f, 1f, 1f));
                gel.SetFloat("_BaseIntensity", 1.45f);
                gel.SetColor("_FresnelColor", new Color(0.7f, 0.95f, 1f, 1f));
                gel.SetFloat("_FresnelPower", 1.6f);
                gel.SetFloat("_FresnelIntensity", 2.2f);
                gel.SetFloat("_FresnelPulseMin", 0.15f);
                gel.SetFloat("_FresnelPulseMax", 1f);
                gel.SetFloat("_FresnelPulseSpeed", 0.9f);
                gel.SetColor("_SweepColor", new Color(0.85f, 1f, 1f, 1f));
                gel.SetFloat("_SweepIntensity", 0.4f);
                gel.SetFloat("_SweepSpeed", 0.25f);
                gel.SetFloat("_SweepWidth", 0.2f);
                gel.SetFloat("_Alpha", 0.78f);
                gel.SetFloat("_BloomCarry", 0.7f);
                gel.SetFloat("_NormalSmooth", 0.1f);
                gel.SetFloat("_Cull", 2f);
                gel.renderQueue = 3000;
                EditorUtility.SetDirty(gel);
                if (log) Debug.Log("Xia gel ready: " + GelMat);
            }
        }

        var eyeShader = Shader.Find("SleepBug/ColorUnlit");
        if (eyeShader == null) eyeShader = Shader.Find("Unlit/Color");
        if (eyeShader == null)
        {
            if (log) Debug.LogError("Missing black eye shader");
        }
        else
        {
            var eye = AssetDatabase.LoadAssetAtPath<Material>(EyeMat);
            if (eye != null)
            {
                if (eye.shader != eyeShader) eye.shader = eyeShader;
                EditorUtility.SetDirty(eye);
                if (log) Debug.Log("Xia eye keep tuned: " + EyeMat);
            }
            else
            {
                eye = new Material(eyeShader) { name = "M_XiaEye" };
                AssetDatabase.CreateAsset(eye, EyeMat);

                var black = new Color(0.02f, 0.02f, 0.03f, 1f);
                if (eye.HasProperty("_BaseColor")) eye.SetColor("_BaseColor", black);
                if (eye.HasProperty("_Color")) eye.SetColor("_Color", black);
                eye.color = black;
                EditorUtility.SetDirty(eye);
                if (log) Debug.Log("Xia eye ready: " + EyeMat);
            }
        }

        AssetDatabase.SaveAssets();
    }

    static AnimationClip ExtractSwimClip(bool log)
    {
        var source = AssetDatabase.LoadAllAssetsAtPath(RuntimeFbx)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
        if (source == null)
        {
            source = AssetDatabase.LoadAllAssetsAtPath(ArtFbx)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview__"));
        }
        if (source == null) return null;

        var copy = UnityEngine.Object.Instantiate(source);
        copy.name = "Xia_Swim";
        copy.legacy = false;
        AssetDatabase.DeleteAsset(SwimAnim);
        AssetDatabase.CreateAsset(copy, SwimAnim);
        AssetDatabase.SaveAssets();
        if (log) Debug.Log("已提取 Xia Swim ← " + source.name + " (" + source.length.ToString("0.00") + "s)");
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(SwimAnim);
    }

    static void SetLoop(AnimationClip clip, bool loop)
    {
        if (clip == null) return;
        var so = new SerializedObject(clip);
        var loopTime = so.FindProperty("m_AnimationClipSettings.m_LoopTime");
        if (loopTime != null) loopTime.boolValue = loop;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(clip);
    }

    static AnimatorController BuildController(AnimationClip swim)
    {
        AssetDatabase.DeleteAsset(Controller);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(Controller);
        var sm = ctrl.layers[0].stateMachine;
        var state = sm.AddState("Swim");
        state.motion = swim;
        sm.defaultState = state;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    static GameObject RebuildPrefab(RuntimeAnimatorController controller, bool log)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(RuntimeFbx)
                     ?? AssetDatabase.LoadAssetAtPath<GameObject>(ArtFbx);
        if (source == null) return null;

        var instance = UnityEngine.Object.Instantiate(source);
        instance.name = "Xia";

        var anim = instance.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = instance.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        anim.enabled = true;

        foreach (var legacy in instance.GetComponentsInChildren<Animation>(true))
            UnityEngine.Object.DestroyImmediate(legacy);

        ApplyMats(instance, log);

        EnsureFolder(RuntimeFolder);
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Prefab);
        UnityEngine.Object.DestroyImmediate(instance);
        if (log && prefab == null) Debug.LogError("保存 Xia Prefab 失败：" + Prefab);
        return prefab;
    }

    static void ApplyMats(GameObject root, bool log)
    {
        var gel = AssetDatabase.LoadAssetAtPath<Material>(GelMat);
        var eye = AssetDatabase.LoadAssetAtPath<Material>(EyeMat);
        int bodyN = 0, eyeN = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            bool isEye = IsEyeRenderer(r);
            var mat = isEye ? eye : gel;
            if (mat == null) continue;
            var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            r.sharedMaterials = arr;
            if (isEye) eyeN++; else bodyN++;
        }
        if (log) Debug.Log("Xia mats: body=" + bodyN + " eye=" + eyeN);
    }

    static bool IsEyeRenderer(Renderer r)
    {
        string n = r.name;
        if (ContainsIgnoreCase(n, "eye") || ContainsIgnoreCase(n, "yan") ||
            ContainsIgnoreCase(n, "瞳") || ContainsIgnoreCase(n, "眼"))
            return true;
        // 本 FBX：双眼为同尺寸 pCube8 / pCube9
        if (n.EndsWith("pCube8", StringComparison.OrdinalIgnoreCase) ||
            n.EndsWith("pCube9", StringComparison.OrdinalIgnoreCase) ||
            n.IndexOf(":pCube8", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf(":pCube9", StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null) continue;
            if (ContainsIgnoreCase(mats[i].name, "eye") || ContainsIgnoreCase(mats[i].name, "yan"))
                return true;
        }
        return false;
    }

    static bool ContainsIgnoreCase(string s, string token)
    {
        return s != null && s.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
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
