#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>生成 / 打开模态页签标题条 Prefab（图标 + 标题）。</summary>
[InitializeOnLoad]
public static class ModalTitleBarPrefabTool
{
    public const string PrefabDir = "Assets/Resources/UI/Prefabs";
    public const string PrefabPath = PrefabDir + "/ModalTitleBar.prefab";
    const string FlagPath = "Temp/SleepBugBakeModalTitleBar.flag";

    static ModalTitleBarPrefabTool()
    {
        EditorApplication.delayCall += TryBakeFlag;
    }

    static void TryBakeFlag()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += TryBakeFlag;
            return;
        }
        string root = Directory.GetCurrentDirectory();
        string flag = Path.Combine(root, FlagPath);
        if (!File.Exists(flag)) return;
        File.Delete(flag);
        Generate();
    }

    [MenuItem("SleepBug/UI/重新生成/页签标题条 ModalTitleBar", false, 33)]
    public static void Generate()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/UI");
        EnsureFolder(PrefabDir);

        var root = new GameObject("ModalTitleBar");
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = UiSlices.Ds(220f, 40f);

        // Icon — 默认用技能相关图（分裂泡），可在 Prefab 里换成别的
        Image icon;
        if (UiSlices.Has(UiSlices.IconSkillSplit))
            icon = UiSlices.NewImage(rt, "Icon", UiSlices.IconSkillSplit, false);
        else if (UiSlices.Has(UiSlices.IconTide))
            icon = UiSlices.NewImage(rt, "Icon", UiSlices.IconTide, false);
        else
        {
            icon = UiOpenStyle.AddFlatPlate(rt, "Icon", Color.white);
        }
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var irt = icon.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.pivot = new Vector2(1f, 0.5f);
        irt.anchoredPosition = new Vector2(-UiSlices.D(36f), 0f);
        irt.sizeDelta = UiSlices.Ds(28f, 28f);

        // Title
        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(rt, false);
        var trt = titleGo.AddComponent<RectTransform>();
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.pivot = new Vector2(0f, 0.5f);
        trt.anchoredPosition = new Vector2(-UiSlices.D(28f), 0f);
        trt.sizeDelta = UiSlices.Ds(160f, 40f);
        var title = titleGo.AddComponent<Text>();
        title.font = DepthHUD.UiFontBold != null ? DepthHUD.UiFontBold
            : (DepthHUD.UiFont != null ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        title.fontStyle = FontStyle.Normal;
        title.fontSize = Mathf.RoundToInt(UiSlices.D(28f));
        title.alignment = TextAnchor.MiddleLeft;
        title.color = new Color(0.91f, 0.957f, 1f, 1f);
        title.text = "技能库";
        title.raycastTarget = false;
        title.horizontalOverflow = HorizontalWrapMode.Overflow;
        title.verticalOverflow = VerticalWrapMode.Overflow;

        var view = root.AddComponent<ModalTitleBarView>();
        view.icon = icon;
        view.titleText = title;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[ModalTitleBar] 已生成：\n" + PrefabPath +
                  "\n可在 Prefab 里调 Icon 大小/换图、Title 字号；技能库打开时会挂到 Shell 顶栏。");
    }

    [MenuItem("SleepBug/UI/打开编辑/页签标题条 ModalTitleBar", false, 34)]
    public static void OpenEdit()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            Generate();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        AssetDatabase.OpenAsset(prefab);
    }

    /// <summary>供命令行：Unity.exe -batchmode -quit -executeMethod ModalTitleBarPrefabTool.BakeFromCli</summary>
    public static void BakeFromCli()
    {
        Generate();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ModalTitleBar] CLI bake done.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        var name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        if (!string.IsNullOrEmpty(parent))
            AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
