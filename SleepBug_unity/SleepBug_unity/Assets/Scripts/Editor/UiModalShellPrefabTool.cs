#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 烘焙共用外框 + 各屏 Content +「Shell+Content」编辑 Prefab（所见即所得）。
///
/// 分工：
/// · <c>UiModalShell</c> —— 五屏复用外框（返回/标题/遮罩/底栏）
/// · <c>*Content</c> —— 各屏自己的中间内容（潮井 / 设置 / …）
/// · <c>TideWell_Edit</c> —— 仅编辑用：Shell 变体 + 嵌套 TideWellContent，框尺寸=运行时
/// </summary>
public static class UiModalShellPrefabTool
{
    public const string PrefabDir = "Assets/Resources/UI/Prefabs";
    public const string EditDir = "Assets/UI/Edit";
    public const string ShellPath = PrefabDir + "/UiModalShell.prefab";
    public const string SettingsContentPath = PrefabDir + "/SettingsContent.prefab";
    public const string TideWellContentPath = PrefabDir + "/TideWellContent.prefab";
    public const string TideWellEditPath = EditDir + "/TideWell_Edit.prefab";
    public const string TideSkillContentPath = PrefabDir + "/TideSkillContent.prefab";
    public const string TideSkillEditPath = EditDir + "/TideSkill_Edit.prefab";
    public const string TideSkillListRowPath = PrefabDir + "/TideSkillListRow.prefab";
    public const string MorphShopContentPath = PrefabDir + "/MorphShopContent.prefab";
    public const string MorphShopListRowPath = PrefabDir + "/MorphShopListRow.prefab";
    public const string MorphShopEditPath = EditDir + "/MorphShop_Edit.prefab";
    public const string CleanupRankContentPath = PrefabDir + "/CleanupRankContent.prefab";
    public const string CleanupRankEditPath = EditDir + "/CleanupRank_Edit.prefab";
    public const string TidePickHudPath = PrefabDir + "/TidePickHud.prefab";
    public const string TidePickHudEditPath = EditDir + "/TidePickHud_Edit.prefab";
    public const string TideSettleHudPath = PrefabDir + "/TideSettleHud.prefab";
    public const string TideSettleHudEditPath = EditDir + "/TideSettleHud_Edit.prefab";
    public const string TidePlayHudPath = PrefabDir + "/TidePlayHud.prefab";
    public const string TidePlayHudEditPath = EditDir + "/TidePlayHud_Edit.prefab";

    [MenuItem("SleepBug/UI/重新生成/模态外框", false, 36)]
    public static void GenerateShell()
    {
        EnsureFolders();
        var go = UiModalShell.CreateHierarchyForPrefab();
        if (go == null || go.GetComponent<UiModalShellView>() == null)
        {
            Debug.LogError("[UiModalShell] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, ShellPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[UiModalShell] 已生成（五屏复用外框）：\n" + ShellPath);
    }

    [MenuItem("SleepBug/UI/重新生成/设置 Content", false, 37)]
    public static void GenerateSettingsContent()
    {
        EnsureFolders();
        var go = SettingsPanel.CreateContentHierarchyForPrefab();
        if (go == null || go.GetComponent<SettingsContentView>() == null)
        {
            Debug.LogError("[SettingsContent] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }

        // 烘焙时立刻 Apply 各划杆渐变，写入 Prefab 可见结构
        var view = go.GetComponent<SettingsContentView>();
        if (view != null)
        {
            BakeSliderStyle(view.masterSlider);
            BakeSliderStyle(view.bgmSlider);
            BakeSliderStyle(view.sfxSlider);
            view.masterBarStyle = view.masterSlider != null ? view.masterSlider.GetComponent<UiGlowBarStyle>() : null;
            view.bgmBarStyle = view.bgmSlider != null ? view.bgmSlider.GetComponent<UiGlowBarStyle>() : null;
            view.sfxBarStyle = view.sfxSlider != null ? view.sfxSlider.GetComponent<UiGlowBarStyle>() : null;
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, SettingsContentPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[SettingsContent] 已生成（光感划杆 + UiGlowBarStyle）：\n" + SettingsContentPath);

        // 同步 Settings_Edit 预览，避免 Edit 还是旧结构
        try { OpenSettingsEdit(); }
        catch (System.Exception e) { Debug.LogWarning("[SettingsContent] 同步 Settings_Edit 跳过：" + e.Message); }
    }

    static void BakeSliderStyle(Slider slider)
    {
        if (slider == null) return;
        UiGlowBar.ApplyToSlider(slider);
        var style = slider.GetComponent<UiGlowBarStyle>();
        if (style != null) style.Apply();
    }

    [MenuItem("SleepBug/UI/重新生成/潮涌井 Content", false, 39)]
    public static void GenerateTideWellContent()
    {
        EnsureFolders();
        var go = TideCurtainPanel.CreateContentHierarchyForPrefab();
        if (go == null || go.GetComponent<TideWellContentView>() == null)
        {
            Debug.LogError("[TideWellContent] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, TideWellContentPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[TideWellContent] 已生成（仅潮井中间内容，会覆盖手工布局）：\n" +
                  TideWellContentPath +
                  "\n调位置请用：SleepBug → UI → 打开编辑 → 潮涌井");
    }

    /// <summary>
    /// 只改 Content 根节点尺寸 → 与运行时 contentRoot 同框；不覆盖子物体布局。
    /// </summary>
    [MenuItem("SleepBug/潮涌井/校准 Content 根尺寸", false, 43)]
    public static void FixTideWellContentRootSize()
    {
        EnsureFolders();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideWellContentPath) == null)
        {
            GenerateTideWellContent();
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(TideWellContentPath);
        try
        {
            var rt = root.GetComponent<RectTransform>();
            if (rt == null)
            {
                Debug.LogError("[TideWellContent] 根上无 RectTransform");
                return;
            }
            UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: true);
            PrefabUtility.SaveAsPrefabAsset(root, TideWellContentPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(TideWellContentPath);
            Selection.activeObject = saved;
            EditorGUIUtility.PingObject(saved);
            AssetDatabase.OpenAsset(saved);
            var size = UiModalShell.ContentSlotSizeDelta(false, true);
            Debug.Log("[TideWellContent] 根已锁为 Content 槽 " + size.x.ToString("F1") + "×" + size.y.ToString("F1") +
                      "（与运行时 contentRoot 同框）。\n" +
                      "子物体位置未改；之后请在此框内调，运行时会一致。\n" +
                      "带外框预览：SleepBug → UI → 打开编辑 → 潮涌井");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>
    /// 所见即所得：Shell 变体 + 嵌套 TideWellContent。
    /// contentRoot 留白与运行时一致；改 Content 子物体会写回 TideWellContent.prefab。
    /// </summary>
    [MenuItem("SleepBug/UI/打开编辑/潮涌井", false, 41)]
    public static void OpenTideWellEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath) == null)
            GenerateShell();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideWellContentPath) == null)
            GenerateTideWellContent();
        else
            FixTideWellContentRootSizeSilent();

        var shellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TideWellContentPath);
        if (shellPrefab == null || contentPrefab == null)
        {
            Debug.LogError("[TideWell_Edit] Shell 或 TideWellContent 缺失");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefab);
        instance.name = "TideWell_Edit";

        var view = instance.GetComponent<UiModalShellView>();
        if (view == null)
        {
            Debug.LogError("[TideWell_Edit] 缺 UiModalShellView");
            Object.DestroyImmediate(instance);
            return;
        }

        // 与运行时 TideCurtainPanel.Show 相同的 contentRoot 尺寸
        UiModalShell.ApplyOptions(view, new UiModalShell.Options
        {
            Title = "潮涌井",
            ShowTabs = false,
            ShowFooter = true,
        });

        if (view.contentRoot == null)
        {
            Debug.LogError("[TideWell_Edit] 缺 contentRoot");
            Object.DestroyImmediate(instance);
            return;
        }

        for (int i = view.contentRoot.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(view.contentRoot.GetChild(i).gameObject);

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, view.contentRoot);
        content.name = "TideWellContent";
        StretchFull(content.transform as RectTransform);

        var saved = PrefabUtility.SaveAsPrefabAsset(instance, TideWellEditPath);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (saved == null)
        {
            Debug.LogError("[TideWell_Edit] 保存失败：" + TideWellEditPath);
            return;
        }

        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[TideWell_Edit] 已打开编辑 Prefab（框=运行时 ContentRoot）：\n" + TideWellEditPath +
                  "\n· 调潮井内容：选中嵌套的 TideWellContent 子物体直接改（会写回 TideWellContent）" +
                  "\n· 调共用外框：另开「选中模态外框 Prefab」改 UiModalShell" +
                  "\n· 勿单独开 TideWellContent（整屏 Canvas，位置会对不齐）");
    }

    [MenuItem("SleepBug/UI/打开编辑/设置", false, 42)]
    public static void OpenSettingsEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath) == null)
            GenerateShell();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SettingsContentPath) == null)
            GenerateSettingsContent();

        const string settingsEditPath = EditDir + "/Settings_Edit.prefab";
        var shellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsContentPath);
        if (shellPrefab == null || contentPrefab == null)
        {
            Debug.LogError("[Settings_Edit] Shell 或 SettingsContent 缺失");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefab);
        instance.name = "Settings_Edit";
        var view = instance.GetComponent<UiModalShellView>();
        UiModalShell.ApplyOptions(view, new UiModalShell.Options
        {
            Title = "设置",
            ShowTabs = false,
            ShowFooter = true,
        });

        for (int i = view.contentRoot.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(view.contentRoot.GetChild(i).gameObject);

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, view.contentRoot);
        content.name = "SettingsContent";
        StretchFull(content.transform as RectTransform);

        var saved = PrefabUtility.SaveAsPrefabAsset(instance, settingsEditPath);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[Settings_Edit] 已打开：\n" + settingsEditPath);
    }

    [MenuItem("SleepBug/UI/重新生成/技能库 Content", false, 44)]
    public static void GenerateTideSkillContent()
    {
        EnsureFolders();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillListRowPath) == null)
        {
            Debug.LogError("[TideSkillContent] 请先有 TideSkillListRow Prefab（不要误点「重新生成列表行」覆盖你手调的布局）");
            return;
        }
        var go = TideSkillPanel.CreateContentHierarchyForPrefab();
        if (go == null || go.GetComponent<TideSkillContentView>() == null)
        {
            Debug.LogError("[TideSkillContent] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var rowPf = AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillListRowPath);
        var view = go.GetComponent<TideSkillContentView>();
        if (view != null && rowPf != null)
            view.rowPrefab = rowPf.GetComponent<TideSkillListRowView>();
        FillListWithRowPrefabInstances(view, rowPf);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, TideSkillContentPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[TideSkillContent] 已生成：\n" + TideSkillContentPath +
                  "\nList 预览行为嵌套的 TideSkillListRow；调行样式请改 ListRow。");
    }

    /// <summary>
    /// 把 Content/List 里旧烘焙行换成当前 TideSkillListRow Prefab 实例（保留 List 的 Top/Spacing）。
    /// 改完 ListRow 后点这个，编辑器预览才会一致。运行时本来就会用 ListRow。
    /// </summary>
    [MenuItem("SleepBug/UI/同步技能库 Content 预览行←ListRow", false, 44)]
    public static void SyncTideSkillContentPreviewRows()
    {
        var rowPf = AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillListRowPath);
        if (rowPf == null)
        {
            Debug.LogError("[TideSkillContent] 缺少 " + TideSkillListRowPath);
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillContentPath) == null)
        {
            GenerateTideSkillContent();
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(TideSkillContentPath);
        try
        {
            var view = root.GetComponent<TideSkillContentView>();
            if (view == null)
            {
                Debug.LogError("[TideSkillContent] 无 TideSkillContentView");
                return;
            }
            view.rowPrefab = rowPf.GetComponent<TideSkillListRowView>();
            FillListWithRowPrefabInstances(view, rowPf);
            PrefabUtility.SaveAsPrefabAsset(root, TideSkillContentPath);
            Debug.Log("[TideSkillContent] 已用当前 TideSkillListRow 刷新 List 预览行。\n" +
                      "日常只改 TideSkillListRow；改完再点本菜单同步预览。");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        var content = AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillContentPath);
        Selection.activeObject = content;
        EditorGUIUtility.PingObject(content);
    }

    static void FillListWithRowPrefabInstances(TideSkillContentView view, GameObject rowPrefab)
    {
        if (view == null || view.listRoot == null || rowPrefab == null) return;
        var list = view.listRoot;
        for (int i = list.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(list.GetChild(i).gameObject);

        string[] ids = TideSkillPanel.Ids;
        string[] names = TideSkillPanel.Names;
        string[] descs = TideSkillPanel.Descs;
        for (int i = 0; i < ids.Length; i++)
        {
            if (!TideSkillPanel.PanelVisibleIds.Contains(ids[i])) continue;   // 与运行时面板一致：隐藏 2D 专属技能
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(rowPrefab, list);
            inst.name = ids[i];
            var rowRt = inst.transform as RectTransform;
            if (rowRt != null)
            {
                rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 1f);
                rowRt.pivot = new Vector2(0.5f, 1f);
                rowRt.anchoredPosition = Vector2.zero;
                rowRt.localScale = Vector3.one;
            }
            var rowView = inst.GetComponent<TideSkillListRowView>();
            if (rowView != null)
            {
                var slice = UiSlices.SkillIconSlice(ids[i]);
                Sprite sp = UiSlices.Has(slice) ? UiSlices.Get(slice) : null;
                rowView.Bind(names[i] + "  Lv1", descs[i], sp, false, 80, int.MaxValue, null);
            }
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(list);
    }

    [MenuItem("SleepBug/UI/重新生成/技能库列表行", false, 43)]
    public static void GenerateTideSkillListRow()
    {
        EnsureFolders();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillListRowPath) != null)
        {
            bool ok = EditorUtility.DisplayDialog(
                "重新生成 TideSkillListRow",
                "会覆盖你手调的 TideSkillListRow 布局！\n\n一般只需改 Prefab 本身，不要重新生成。\n确定要覆盖吗？",
                "覆盖", "取消");
            if (!ok) return;
        }
        var go = TideSkillPanel.BuildRowHierarchy();
        if (go == null || go.GetComponent<TideSkillListRowView>() == null)
        {
            Debug.LogError("[TideSkillListRow] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, TideSkillListRowPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[TideSkillListRow] 已生成：\n" + TideSkillListRowPath);
    }

    [MenuItem("SleepBug/UI/打开编辑/技能库列表行", false, 44)]
    public static void OpenTideSkillListRow()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillListRowPath) == null)
            GenerateTideSkillListRow();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillListRowPath);
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        AssetDatabase.OpenAsset(prefab);
    }

    [MenuItem("SleepBug/UI/打开编辑/技能库", false, 45)]
    public static void OpenTideSkillEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath) == null)
            GenerateShell();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillListRowPath) == null)
            GenerateTideSkillListRow();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillContentPath) == null)
            GenerateTideSkillContent();

        var shellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TideSkillContentPath);
        if (shellPrefab == null || contentPrefab == null)
        {
            Debug.LogError("[TideSkill_Edit] Shell 或 TideSkillContent 缺失");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefab);
        instance.name = "TideSkill_Edit";
        var view = instance.GetComponent<UiModalShellView>();
        UiModalShell.ApplyOptions(view, new UiModalShell.Options
        {
            Title = "技能库",
            ShowTabs = false,
            ShowFooter = true,
        });

        for (int i = view.contentRoot.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(view.contentRoot.GetChild(i).gameObject);

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, view.contentRoot);
        content.name = "TideSkillContent";
        StretchFull(content.transform as RectTransform);

        var saved = PrefabUtility.SaveAsPrefabAsset(instance, TideSkillEditPath);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[TideSkill_Edit] 已打开：\n" + TideSkillEditPath);
    }

    [MenuItem("SleepBug/UI/重新生成/图鉴列表行", false, 45)]
    public static void GenerateMorphShopListRow()
    {
        EnsureFolders();
        var go = MorphShopPanel.CreateListRowHierarchyForPrefab();
        if (go == null || go.GetComponent<MorphShopListRowView>() == null)
        {
            Debug.LogError("[MorphShopListRow] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, MorphShopListRowPath);
        Object.DestroyImmediate(go);
        WireMorphShopContentRowPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[MorphShopListRow] 已生成：\n" + MorphShopListRowPath +
                  "\n调行布局：直接打开该 Prefab，改 Icon/Name/Desc/Action/Status 的 RectTransform。");
    }

    [MenuItem("SleepBug/UI/重新生成/图鉴 Content", false, 46)]
    public static void GenerateMorphShopContent()
    {
        EnsureFolders();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopListRowPath) == null)
            GenerateMorphShopListRow();
        var go = MorphShopPanel.CreateContentHierarchyForPrefab();
        if (go == null || go.GetComponent<MorphShopContentView>() == null)
        {
            Debug.LogError("[MorphShopContent] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var contentView = go.GetComponent<MorphShopContentView>();
        var rowGo = AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopListRowPath);
        if (rowGo != null)
            contentView.rowPrefab = rowGo.GetComponent<MorphShopListRowView>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, MorphShopContentPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[MorphShopContent] 已生成：\n" + MorphShopContentPath +
                  "\n调列表行：直接打开 MorphShopListRow Prefab\n" +
                  "调整页：SleepBug → UI → 打开编辑 → 图鉴");
    }

    [MenuItem("SleepBug/UI/打开编辑/图鉴", false, 47)]
    public static void OpenMorphShopEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath) == null)
            GenerateShell();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopListRowPath) == null)
            GenerateMorphShopListRow();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopContentPath) == null)
            GenerateMorphShopContent();
        else
            WireMorphShopContentRowPrefab();

        var shellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopContentPath);
        var rowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopListRowPath);
        if (shellPrefab == null || contentPrefab == null)
        {
            Debug.LogError("[MorphShop_Edit] Shell 或 MorphShopContent 缺失");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefab);
        instance.name = "MorphShop_Edit";
        var view = instance.GetComponent<UiModalShellView>();
        UiModalShell.ApplyOptions(view, new UiModalShell.Options
        {
            Title = "图鉴",
            ShowTabs = true,
            Tab0 = "生物图鉴",
            Tab1 = "事件图鉴",
            ActiveTab = 0,
            ShowFooter = true,
        });

        for (int i = view.contentRoot.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(view.contentRoot.GetChild(i).gameObject);

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, view.contentRoot);
        content.name = "MorphShopContent";
        StretchFull(content.transform as RectTransform);

        // 编辑预览：在 List 下挂两条 Prefab 实例，方便对照调行布局
        var contentView = content.GetComponent<MorphShopContentView>();
        if (contentView != null && contentView.listRoot != null && rowPrefab != null)
        {
            for (int i = contentView.listRoot.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(contentView.listRoot.GetChild(i).gameObject);
            for (int i = 0; i < 2; i++)
            {
                var sample = (GameObject)PrefabUtility.InstantiatePrefab(rowPrefab, contentView.listRoot);
                sample.name = "SampleRow_" + i;
            }
        }

        var saved = PrefabUtility.SaveAsPrefabAsset(instance, MorphShopEditPath);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[MorphShop_Edit] 已打开：\n" + MorphShopEditPath +
                  "\n行布局请改 MorphShopListRow.prefab（Edit 里 SampleRow 是嵌套实例）。");
    }

    static void WireMorphShopContentRowPrefab()
    {
        var content = AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopContentPath);
        var row = AssetDatabase.LoadAssetAtPath<GameObject>(MorphShopListRowPath);
        if (content == null || row == null) return;
        var view = content.GetComponent<MorphShopContentView>();
        var rowView = row.GetComponent<MorphShopListRowView>();
        if (view == null || rowView == null) return;
        if (view.rowPrefab == rowView) return;
        view.rowPrefab = rowView;
        EditorUtility.SetDirty(content);
        PrefabUtility.SavePrefabAsset(content);
    }

    [MenuItem("SleepBug/UI/重新生成/清理榜 Content", false, 48)]
    public static void GenerateCleanupRankContent()
    {
        EnsureFolders();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CleanupRankContentPath) != null)
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "CleanupRankContent 已存在",
                CleanupRankContentPath + "\n\n布局请在 Prefab / CleanupRank_Edit 里调。\n" +
                "用代码重建会覆盖你改过的位置与字号。\n\n仍要覆盖吗？",
                "覆盖重建",
                "取消");
            if (!overwrite)
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(CleanupRankContentPath);
                return;
            }
        }
        var go = CleanupRankPanel.CreateContentHierarchyForPrefab();
        if (go == null || go.GetComponent<CleanupRankContentView>() == null)
        {
            Debug.LogError("[CleanupRankContent] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, CleanupRankContentPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[CleanupRankContent] 已生成：\n" + CleanupRankContentPath +
                  "\n之后请只改此 Prefab，或改 CleanupRank_Edit 后「写回运行时」");
    }

    [MenuItem("SleepBug/UI/打开编辑/清理榜", false, 49)]
    public static void OpenCleanupRankEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath) == null)
            GenerateShell();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CleanupRankContentPath) == null)
            GenerateCleanupRankContent();

        var shellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CleanupRankContentPath);
        if (shellPrefab == null || contentPrefab == null)
        {
            Debug.LogError("[CleanupRank_Edit] Shell 或 CleanupRankContent 缺失");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefab);
        instance.name = "CleanupRank_Edit";
        var view = instance.GetComponent<UiModalShellView>();
        UiModalShell.ApplyOptions(view, new UiModalShell.Options
        {
            Title = "排行榜",
            ShowTabs = false,
            ShowFooter = true,
        });

        for (int i = view.contentRoot.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(view.contentRoot.GetChild(i).gameObject);

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, view.contentRoot);
        content.name = "CleanupRankContent";
        StretchFull(content.transform as RectTransform);

        var saved = PrefabUtility.SaveAsPrefabAsset(instance, CleanupRankEditPath);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log(
            "[CleanupRank_Edit] 已打开（仅预览合成，运行时不读此文件）：\n" + CleanupRankEditPath +
            "\n运行时加载：\n· " + ShellPath + "\n· " + CleanupRankContentPath +
            "\n改完布局后请跑：SleepBug → UI → Edit 写回运行时");
    }

    /// <returns>成功 Apply 的嵌套实例数。</returns>
    static int ApplyNestedPrefabOverrides(GameObject root, string targetPrefabPath)
    {
        if (root == null || string.IsNullOrEmpty(targetPrefabPath)) return 0;
        var target = AssetDatabase.LoadAssetAtPath<GameObject>(targetPrefabPath);
        if (target == null) return 0;

        int n = 0;
        var transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            var go = transforms[i].gameObject;
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(go)) continue;
            var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
            if (src == null) continue;
            var path = AssetDatabase.GetAssetPath(src);
            if (path != targetPrefabPath) continue;

            PrefabUtility.ApplyPrefabInstance(go, InteractionMode.AutomatedAction);
            n++;
            Debug.Log("[ModalEdit] Apply → " + targetPrefabPath + "  (instance=" + go.name + ")");
        }
        return n;
    }

    /// <summary>
    /// Edit 合成里 Content 挂在 Shell.contentRoot 下；若误 Apply 进 UiModalShell，
    /// 运行时会自带一层旧 Content。打开 Shell 资产清掉 contentRoot 子节点。
    /// </summary>
    static void StripContentRootChildrenInShellAsset()
    {
        var shell = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        if (shell == null) return;
        var root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            var view = root.GetComponent<UiModalShellView>();
            if (view == null || view.contentRoot == null) return;
            bool dirty = false;
            for (int i = view.contentRoot.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(view.contentRoot.GetChild(i).gameObject);
                dirty = true;
            }
            if (dirty)
            {
                PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
                Debug.Log("[ModalEdit] 已清空 UiModalShell.contentRoot 误嵌子节点");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("SleepBug/UI/Edit 写回运行时", false, 35)]
    public static void ApplyAllModalEditsToRuntime()
    {
        int total = 0;
        total += ApplyEditContentOverrides(CleanupRankEditPath, CleanupRankContentPath, "CleanupRank");
        total += ApplyEditContentOverrides(MorphShopEditPath, MorphShopContentPath, "MorphShop");
        total += ApplyEditContentOverrides(TideWellEditPath, TideWellContentPath, "TideWell");
        total += ApplyEditContentOverrides(TideSkillEditPath, TideSkillContentPath, "TideSkill");
        total += ApplyEditContentOverrides(EditDir + "/Settings_Edit.prefab", SettingsContentPath, "Settings");
        StripContentRootChildrenInShellAsset();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ModalEdit] 共写回 " + total + " 个 Content 嵌套实例。Shell chrome 请直接改 " + ShellPath);
    }

    static int ApplyEditContentOverrides(string editPath, string contentPath, string tag)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(editPath) == null)
        {
            Debug.Log("[ModalEdit] 跳过（无 Edit）：" + editPath);
            return 0;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(contentPath) == null)
        {
            Debug.LogWarning("[ModalEdit] 跳过（无 Content）：" + contentPath);
            return 0;
        }
        var root = PrefabUtility.LoadPrefabContents(editPath);
        int n;
        try
        {
            n = ApplyNestedPrefabOverrides(root, contentPath);
            PrefabUtility.SaveAsPrefabAsset(root, editPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        if (n > 0) Debug.Log("[ModalEdit] " + tag + " → " + contentPath + " ×" + n);
        return n;
    }

    [MenuItem("SleepBug/UI/重新生成/潮涌三选一 HUD", false, 50)]
    public static void GenerateTidePickHud()
    {
        EnsureFolders();
        var go = TidePickHudView.CreateHierarchyForPrefab();
        if (go == null || go.GetComponent<TidePickHudView>() == null)
        {
            Debug.LogError("[TidePickHud] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, TidePickHudPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[TidePickHud] 已生成：\n" + TidePickHudPath +
                  "\n调布局：SleepBug → UI → 打开编辑 → 潮涌三选一 HUD");
    }

    [MenuItem("SleepBug/UI/打开编辑/潮涌三选一 HUD", false, 51)]
    public static void OpenTidePickHudEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TidePickHudPath) == null)
            GenerateTidePickHud();

        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TidePickHudPath);
        if (contentPrefab == null)
        {
            Debug.LogError("[TidePickHud_Edit] TidePickHud 缺失");
            return;
        }

        // 与 TidePreviewHud 一致：1080×1920，所见即所得调三卡位置/尺寸
        var canvasGo = new GameObject("TidePickHud_Edit");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, canvasGo.transform);
        content.name = "TidePickHud";
        StretchFull(content.transform as RectTransform);

        var saved = PrefabUtility.SaveAsPrefabAsset(canvasGo, TidePickHudEditPath);
        Object.DestroyImmediate(canvasGo);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[TidePickHud_Edit] 已打开（Canvas 1080×1920）：\n" + TidePickHudEditPath +
                  "\n· 调三卡：选中嵌套 TidePickHud 下的 Pick_Split / Pick_Explosion / Pick_Drop" +
                  "\n· 改子物体会写回 TidePickHud.prefab；勿单独开 TidePickHud 当整屏调");
    }

    [MenuItem("SleepBug/UI/重新生成/潮涌结算 HUD", false, 52)]
    public static void GenerateTideSettleHud()
    {
        EnsureFolders();
        var go = TideSettleHudView.CreateHierarchyForPrefab();
        if (go == null || go.GetComponent<TideSettleHudView>() == null)
        {
            Debug.LogError("[TideSettleHud] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, TideSettleHudPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[TideSettleHud] 已生成：\n" + TideSettleHudPath +
                  "\n调布局：SleepBug → UI → 打开编辑 → 潮涌结算 HUD");
    }

    [MenuItem("SleepBug/UI/打开编辑/潮涌结算 HUD", false, 53)]
    public static void OpenTideSettleHudEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TideSettleHudPath) == null)
            GenerateTideSettleHud();

        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TideSettleHudPath);
        if (contentPrefab == null)
        {
            Debug.LogError("[TideSettleHud_Edit] TideSettleHud 缺失");
            return;
        }

        var canvasGo = new GameObject("TideSettleHud_Edit");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, canvasGo.transform);
        content.name = "TideSettleHud";
        StretchFull(content.transform as RectTransform);

        var saved = PrefabUtility.SaveAsPrefabAsset(canvasGo, TideSettleHudEditPath);
        Object.DestroyImmediate(canvasGo);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[TideSettleHud_Edit] 已打开（Canvas 1080×1920）：\n" + TideSettleHudEditPath +
                  "\n· 调：Title / Drop / Score / Confirm / Double / Orn*" +
                  "\n· 改子物体会写回 TideSettleHud.prefab");
    }

    [MenuItem("SleepBug/UI/重新生成/潮涌局内 HUD", false, 54)]
    public static void GenerateTidePlayHud()
    {
        EnsureFolders();
        var go = TidePlayHudView.CreateHierarchyForPrefab();
        if (go == null || go.GetComponent<TidePlayHudView>() == null)
        {
            Debug.LogError("[TidePlayHud] 构建失败");
            if (go != null) Object.DestroyImmediate(go);
            return;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, TidePlayHudPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("[TidePlayHud] 已生成：\n" + TidePlayHudPath +
                  "\n调布局：SleepBug → UI → 打开编辑 → 潮涌局内 HUD");
    }

    [MenuItem("SleepBug/UI/打开编辑/潮涌局内 HUD", false, 55)]
    public static void OpenTidePlayHudEdit()
    {
        EnsureFolders();
        EnsureEditFolder();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TidePlayHudPath) == null)
            GenerateTidePlayHud();

        var contentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TidePlayHudPath);
        if (contentPrefab == null)
        {
            Debug.LogError("[TidePlayHud_Edit] TidePlayHud 缺失");
            return;
        }

        var canvasGo = new GameObject("TidePlayHud_Edit");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var content = (GameObject)PrefabUtility.InstantiatePrefab(contentPrefab, canvasGo.transform);
        content.name = "TidePlayHud";
        StretchFull(content.transform as RectTransform);

        var saved = PrefabUtility.SaveAsPrefabAsset(canvasGo, TidePlayHudEditPath);
        Object.DestroyImmediate(canvasGo);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        AssetDatabase.OpenAsset(saved);
        Debug.Log("[TidePlayHud_Edit] 已打开（Canvas 1080×1920）：\n" + TidePlayHudEditPath +
                  "\n· 调：BackMain / BallsBar / SideStats / AimVideo" +
                  "\n· 改子物体会写回 TidePlayHud.prefab");
    }

    static void FixTideWellContentRootSizeSilent()
    {
        var root = PrefabUtility.LoadPrefabContents(TideWellContentPath);
        try
        {
            var rt = root.GetComponent<RectTransform>();
            if (rt == null) return;
            UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: true);
            PrefabUtility.SaveAsPrefabAsset(root, TideWellContentPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void StretchFull(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    static void EnsureFolders()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/UI");
        EnsureFolder(PrefabDir);
    }

    static void EnsureEditFolder()
    {
        EnsureFolder("Assets/UI");
        EnsureFolder(EditDir);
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
