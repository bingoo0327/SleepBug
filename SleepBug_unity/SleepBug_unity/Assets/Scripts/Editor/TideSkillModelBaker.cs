using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// 潮涌井技能模型 Prefab 生成器。
/// 从美术源 FBX（Assets/Art/Models/TideWell/a1~a3.fbx）生成带【真实材质资产 + 真实动画资产】的
/// 可编辑 Prefab 到 Assets/Resources/TideWell/，运行时 TideWellPreview 直接加载这些 Prefab。
///
/// 层级：SkillXxx(根, Animation 组件) → Anim(动画作用节点) → Model(FBX 实例, 已归一化+居中)
///   - 归一化与居中烘在 Model 节点，动画只动 Anim 节点，两者互不干扰；
///   - 材质在 Assets/Art/Models/TideWell/Materials/（独立资产，改了不影响水母本体的 M_JellyGel）；
///   - 动画在 Assets/Art/Models/TideWell/Animations/（Legacy .anim，Animation 窗口可直接调关键帧）。
///
/// 映射（用户拍板）：A1=炸弹(爆炸) A2=复制(分裂) A3=琥珀水滴(金球)。
/// 用法：Unity 菜单 SleepBug/潮涌井/生成技能模型Prefab（可重复执行，覆盖旧 Prefab/材质/动画）。
/// </summary>
public class TideSkillModelBaker : Editor
{
    const string FbxDir = "Assets/Art/Models/TideWell";
    const string MatDir = "Assets/Art/Models/TideWell/Materials";
    const string AnimDir = "Assets/Art/Models/TideWell/Animations";
    const string OutDir = "Assets/Resources/TideWell";
    const string JellyGelPath = "Assets/Resources/Materials/M_JellyGel.mat";
    const string JellyGlowPath = "Assets/Resources/Materials/M_JellyGlow.mat";

    // 技能视觉直径(m)：与 TideWellPreview.SkillModelDiameter 保持一致（缩小 50% 后 0.30）。
    const float TargetDiameter = 0.30f;

    // A1=炸弹(爆炸, 双材质槽) A2=复制(分裂) A3=琥珀水滴(金球)。
    static readonly (string fbx, string name, PegSkill skill, int matSlots)[] Map =
    {
        ("a1", "SkillBomb",  PegSkill.Explosion, 2),
        ("a2", "SkillSplit", PegSkill.Split,     1),
        ("a3", "SkillDrop",  PegSkill.Drop,      1),
    };

    [MenuItem("SleepBug/潮涌井/生成技能模型Prefab")]
    static void Bake()
    {
        var gel = AssetDatabase.LoadAssetAtPath<Material>(JellyGelPath);
        var glow = AssetDatabase.LoadAssetAtPath<Material>(JellyGlowPath);
        if (gel == null) { Debug.LogError("[TideSkillModelBaker] 缺少 " + JellyGelPath); return; }

        foreach (var (fbx, name, skill, matSlots) in Map)
        {
            string fbxPath = $"{FbxDir}/{fbx}.fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (src == null) { Debug.LogError("[TideSkillModelBaker] 找不到 " + fbxPath); continue; }

            // —— 材质：独立资产副本（JellyGel 为主；炸弹第二槽用 JellyGlow），可 tint 技能色 ——
            Material matA, matB = null;
            if (skill == PegSkill.Explosion)
            {
                matA = EnsureMat(gel, $"{MatDir}/M_SkillBomb_A.mat", Color.white);
                matB = EnsureMat(glow != null ? glow : gel, $"{MatDir}/M_SkillBomb_B.mat", Color.white);
            }
            else if (skill == PegSkill.Split)
            {
                matA = EnsureMat(gel, $"{MatDir}/M_SkillSplit.mat", new Color(0.35f, 0.92f, 0.78f, 1f)); // 青绿
            }
            else
            {
                matA = EnsureMat(gel, $"{MatDir}/M_SkillDrop.mat", new Color(1f, 0.78f, 0.28f, 1f));     // 琥珀
            }

            // —— 动画：真实 .anim 资产（Legacy，循环）——
            AnimationClip clip;
            switch (skill)
            {
                case PegSkill.Explosion: clip = EnsureScaleAnim($"{AnimDir}/SkillBomb_Pulse.anim",  "Anim", 1.2f, 0.80f); break; // 100%↔80% 缩放浮动
                case PegSkill.Split:     clip = EnsureSpinAnim($"{AnimDir}/SkillSplit_Spin.anim",   "Anim", 3.0f);          break; // 绕 Y 旋转一圈
                default:                 clip = EnsureScaleAnim($"{AnimDir}/SkillDrop_Breath.anim", "Anim", 1.6f, 0.92f); break; // 呼吸
            }

            // —— 组装层级：root → Anim → Model ——
            var root = new GameObject(name);
            var animNode = new GameObject("Anim");
            animNode.transform.SetParent(root.transform, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src, animNode.transform);
            inst.name = "Model";

            // 归一化 + 居中（几何中心归到 Anim 原点，旋转/缩放才绕中心）
            Bounds b = new Bounds();
            bool first = true;
            var renderers = inst.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float s = (maxDim > 1e-4f) ? TargetDiameter / maxDim : 1f;
            inst.transform.localScale = Vector3.one * s;
            inst.transform.localPosition = -b.center * s;

            // 材质按槽填充：炸弹双槽 A/B 轮填；其余单槽全填 A
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) { r.sharedMaterial = matA; continue; }
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = (matSlots >= 2 && matB != null && i % 2 == 1) ? matB : matA;
                r.sharedMaterials = mats;
            }

            // Animation 组件：开机自动循环播放
            var anim = root.AddComponent<Animation>();
            anim.AddClip(clip, clip.name);
            anim.clip = clip;
            anim.playAutomatically = true;
            anim.wrapMode = WrapMode.Loop;

            string outPath = $"{OutDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, outPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[TideSkillModelBaker] 生成 {outPath}（{skill}，原始最大边 {maxDim:F3}m → 缩放 {s:F3}，材质 {matSlots} 槽，动画 {clip.name}）");
        }
        AssetDatabase.Refresh();
    }

    /// <summary>创建（或复用）独立材质资产：拷贝 source 的 shader/参数，再按 tint 调 _BaseColor/_MidColor/_TopColor。</summary>
    static Material EnsureMat(Material source, string path, Color tint)
    {
        EnsureDir(Path.GetDirectoryName(path));
        if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
        {
            var m = new Material(source);
            if (tint != Color.white)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
                if (m.HasProperty("_MidColor")) m.SetColor("_MidColor", tint);
                if (m.HasProperty("_TopColor")) m.SetColor("_TopColor", Color.Lerp(tint, Color.white, 0.45f));
            }
            AssetDatabase.CreateAsset(m, path);
        }
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    /// <summary>缩放浮动动画：100% → minScale → 100%（时长 duration 秒，循环）。</summary>
    static AnimationClip EnsureScaleAnim(string path, string nodePath, float duration, float minScale)
    {
        EnsureDir(Path.GetDirectoryName(path));
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null) return clip;

        clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(path) };
        clip.legacy = true;
        clip.wrapMode = WrapMode.Loop;
        var down = AnimationCurve.EaseInOut(0f, 1f, duration * 0.5f, minScale);
        var up = AnimationCurve.EaseInOut(duration * 0.5f, minScale, duration, 1f);
        var curve = new AnimationCurve(down.keys[0], down.keys[1], up.keys[1]);
        clip.SetCurve(nodePath, typeof(Transform), "localScale.x", curve);
        clip.SetCurve(nodePath, typeof(Transform), "localScale.y", curve);
        clip.SetCurve(nodePath, typeof(Transform), "localScale.z", curve);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    /// <summary>旋转动画：绕 Y 轴 0°→360°（时长 duration 秒，循环）。</summary>
    static AnimationClip EnsureSpinAnim(string path, string nodePath, float duration)
    {
        EnsureDir(Path.GetDirectoryName(path));
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null) return clip;

        clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(path) };
        clip.legacy = true;
        clip.wrapMode = WrapMode.Loop;
        clip.SetCurve(nodePath, typeof(Transform), "localEulerAngles.y",
            AnimationCurve.Linear(0f, 0f, duration, 360f));
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static void EnsureDir(string dir)
    {
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }
}
