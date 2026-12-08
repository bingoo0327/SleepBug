using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 潮涌井技能库：同一 <see cref="UiModalShell"/> 内切换 TideSkillContent（不叠第二层外框）。
/// 列表行来自 <c>UI/Prefabs/TideSkillListRow</c>；运行时只填数据。
/// </summary>
public class TideSkillPanel : MonoBehaviour
{
    public const string PrefPrefix = "sb_tide_sk_";
    public const string ListRowResPath = "UI/Prefabs/TideSkillListRow";

    /// <summary>技能满级（每系 10 级）。</summary>
    public const int MaxLevel = 10;

    /// <summary>设计稿行高；间距单独算，避免行与行叠在一起。</summary>
    const float RowHDesign = 100f;
    const float RowGapDesign = 16f;

    public static readonly string[] Ids = { "boost", "split", "magnet", "buoy", "drop", "explosion" };
    public static readonly string[] Names = { "加速浪", "分裂泡", "垃圾磁", "上浮力", "琥珀球", "爆炸球" };

    /// <summary>
    /// 静态短描述：供 2D 版三选一标签（<c>TidePegPlay</c>）与编辑器烘焙使用，**不含具体数值**、单行不溢出。
    /// 3D 技能库列表请用 <see cref="DescFor"/>（随当前等级显示真实数值）。
    /// </summary>
    public static readonly string[] Descs =
    {
        "撞白点时水泡更快",
        "撞柱有概率复制气泡",
        "吸附附近红垃圾",
        "重力更弱 更易升顶",
        "撞柱变金球 每击翻倍",
        "撞柱即爆炸 周边柱加滴",
    };

    /// <summary>升级确认弹窗用的详细介绍（短句，约两行）。</summary>
    public static readonly string[] DetailIntros =
    {
        "撞白色柱时，水泡获得额外速度，更容易冲顶。",
        "撞分裂柱时有概率再复制气泡。升级提高概率，高等级一次可复制更多。",
        "靠近红色垃圾时会被吸附过来。",
        "整局重力略减，气泡更容易上浮触顶。",
        "撞琥珀柱变为金球；金球每次撞击获得更多水滴。",
        "撞爆炸柱立即爆炸，周边柱额外加滴。",
    };

    // 升级对比色：深海静谧稿——旧值米灰、新值青、装饰金、辅助淡米灰
    static readonly Color CmpCurCol = new Color(0.906f, 0.878f, 0.784f, 0.62f);   // #E7DFC8 62%
    static readonly Color CmpNextCol = new Color(0.663f, 0.784f, 0.780f, 1f);     // #A9C8C7
    static readonly Color CmpQuietCol = new Color(0.906f, 0.878f, 0.784f, 0.35f); // #E7DFC8 35%
    static readonly Color IntroCol = new Color(0.906f, 0.878f, 0.784f, 0.62f);    // #E7DFC8 62%
    static readonly Color InkCol = new Color(0.906f, 0.878f, 0.784f, 1f);         // #E7DFC8
    static readonly Color GoldCol = new Color(0.780f, 0.725f, 0.522f, 1f);        // #C7B985

    /// <summary>3D 潮涌井升级面板里可见的技能。boost/magnet/buoy 仅 2D 版 TidePegPlay 生效、对 3D 无效，
    /// 故在面板隐藏，避免玩家误升无用的技能。</summary>
    public static readonly HashSet<string> PanelVisibleIds = new HashSet<string> { "split", "drop", "explosion" };

    static TideSkillPanel _instance;

    /// <summary>升级确认弹窗字体：思源宋体 SC Heavy（单字重）。加载失败回退到全局无衬线。</summary>
    static Font _serifFont;

    public static Font SerifFont
    {
        get
        {
            if (_serifFont == null)
                _serifFont = Resources.Load<Font>("Font/SourceHanSerifSC-Heavy");
            return _serifFont != null ? _serifFont : DepthHUD.UiFont;
        }
    }

    TideSkillContentView _content;
    TideSkillListRowView _rowPrefab;

    public static bool IsOpen => UiModalHost.IsPageActive("skill")
        || (UiModalHost.CurrentId != null && UiModalHost.CurrentId.StartsWith("skill-up-"));

    public static int GetLevel(string id)
    {
        var save = SleepBugSave.I;
        if (save == null) save = SleepBugSave.Ensure();
        if (save != null && save.Data != null)
            return save.GetSkillLevel(id);
        // 存档未就绪时回退 Prefs
        return Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix + id, 1), 1, MaxLevel);
    }

    // ===== 技能数值：单一来源 =====
    // 3D 潮涌井（TideWellPreview）与技能库文案共用这一组公式，改数值只改这里，避免两处漂移。

    /// <summary>分裂泡：复制概率（0~1）。Lv1=30%，每级 +2.5%。</summary>
    public static float SplitChance01() => SplitChance01At(GetLevel("split"));

    public static float SplitChance01At(int lv)
    {
        lv = Mathf.Clamp(lv, 1, MaxLevel);
        return Mathf.Clamp01(0.30f + 0.025f * (lv - 1));
    }

    /// <summary>分裂泡：概率的整数百分比（UI 显示用）。</summary>
    public static int SplitPercent() => SplitPercentAt(GetLevel("split"));

    public static int SplitPercentAt(int lv)
    {
        return Mathf.RoundToInt(SplitChance01At(lv) * 100f);
    }

    /// <summary>分裂泡：一次复制几颗子球。Lv1-9=1 / Lv10=2（满级 10）。</summary>
    public static int SplitChildren() => SplitChildrenAt(GetLevel("split"));

    public static int SplitChildrenAt(int lv)
    {
        lv = Mathf.Clamp(lv, 1, MaxLevel);
        return 1 + (lv - 1) / 9;
    }

    /// <summary>琥珀球：金球每击水滴数。Lv1=2，每级 +1（满级 Lv10=+11）。</summary>
    public static int DropPerHit() => DropPerHitAt(GetLevel("drop"));

    public static int DropPerHitAt(int lv)
    {
        lv = Mathf.Clamp(lv, 1, MaxLevel);
        return 2 + (lv - 1);
    }

    /// <summary>爆炸球：一碰即爆，无蓄力击数。</summary>
    public static int ExplodeHits()
    {
        return 1;
    }

    /// <summary>爆炸球：周边每柱加滴。Lv1=+1 … Lv10=+10（封顶 10）。</summary>
    public static int ExplodePerPeg() => ExplodePerPegAt(GetLevel("explosion"));

    public static int ExplodePerPegAt(int lv)
    {
        return Mathf.Clamp(lv, 1, 10);
    }

    /// <summary>
    /// 技能库列表的动态描述：随当前等级显示真实数值，控制在单行内、不溢出技能框。
    /// 入参是 <see cref="Ids"/> 下标。
    /// </summary>
    public static string DescFor(int i)
    {
        switch (i)
        {
            case 1: return "撞柱 " + SplitPercent() + "% 复制 " + SplitChildren() + " 颗";
            case 4: return "撞柱变金球 每击 +" + DropPerHit();
            case 5: return "一碰即爆 周边每柱 +" + ExplodePerPeg();
            default: return (i >= 0 && i < Descs.Length) ? Descs[i] : "";
        }
    }

    /// <summary>升级确认：技能详细介绍文案（短、两行内）。</summary>
    public static string DetailIntroFor(int i)
    {
        if (i >= 0 && i < DetailIntros.Length) return DetailIntros[i];
        return DescFor(i);
    }

    public struct UpgradeAttr
    {
        public string Label;
        public string Cur;
        public string Next;
    }

    /// <summary>升级确认：属性对比行（当前 → 升级后）。</summary>
    public static UpgradeAttr[] UpgradeAttrsFor(string id, int lv)
    {
        int next = Mathf.Min(MaxLevel, lv + 1);
        switch (id)
        {
            case "split":
                return new[]
                {
                    new UpgradeAttr { Label = "复制概率", Cur = SplitPercentAt(lv) + "%", Next = SplitPercentAt(next) + "%" },
                };
            case "drop":
                return new[]
                {
                    new UpgradeAttr { Label = "金球每击", Cur = "+" + DropPerHitAt(lv), Next = "+" + DropPerHitAt(next) },
                };
            case "explosion":
                return new[]
                {
                    new UpgradeAttr { Label = "周边每柱加滴", Cur = "+" + ExplodePerPegAt(lv), Next = "+" + ExplodePerPegAt(next) },
                };
            default:
                return new[]
                {
                    new UpgradeAttr { Label = "等级", Cur = "Lv" + lv, Next = "Lv" + next },
                };
        }
    }

    static int IndexOfId(string id)
    {
        for (int i = 0; i < Ids.Length; i++)
            if (Ids[i] == id) return i;
        return -1;
    }

    public static void Open()
    {
        EnsureInstance();
        _instance.Show();
    }

    public static void Close()
    {
        if (!IsOpen) return;
        UiModalHost.Back();
    }

    static void EnsureInstance()
    {
        if (_instance != null) return;
        var host = new GameObject("TideSkillPanelHost");
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<TideSkillPanel>();
    }

    /// <summary>
    /// 从 lv 升到 lv+1 的花费：
    /// 1→2 = 100；之后 n→n+1 =（上一档费用）×（n+1）。
    /// 例：2→3=100×3=300，3→4=300×4=1200，4→5=1200×5=6000 …
    /// </summary>
    public static int UpgradeCost(int lv)
    {
        if (lv < 1) return 0;
        if (lv >= MaxLevel) return 0;   // 已满级
        // 递推：cost(1)=100；cost(k)=cost(k-1)*(k+1)
        long cost = 100;
        for (int k = 2; k <= lv; k++)
        {
            cost *= (k + 1);
            if (cost > int.MaxValue) return int.MaxValue;
        }
        return (int)cost;
    }

    /// <summary>从 lv 升到 target 的累计花费（用于面板展示「还差多少」）。</summary>
    public static int UpgradeCostSum(int lv, int target)
    {
        int sum = 0;
        for (int i = Mathf.Max(1, lv); i < Mathf.Clamp(target, 1, MaxLevel); i++)
            sum += UpgradeCost(i);
        return sum;
    }

    void Show()
    {
        var page = new UiModalHost.Page
        {
            Id = "skill",
            Title = "技能库",
            // 页签标题只要文字，不要图标（图标只在列表行 / 玩法钉上）
            TitleIcon = null,
            ShowFooter = false,
            Build = parent =>
            {
                _content = BuildOrLoadContent(parent);
                // 首帧前就铺好列表，避免先露出 Content 里烘焙的旧宽行再闪成 Prefab 行
                if (_content != null)
                    RebuildList();
                return _content != null ? _content.gameObject : null;
            },
            OnShown = () =>
            {
                // 仅刷新水滴；列表已在 Build 时建好
                RefreshFooterDrops();
            },
            OnHidden = () => { _content = null; },
        };

        if (UiModalHost.HasShell)
            UiModalHost.Push(page);
        else
            UiModalHost.Show(page);
    }

    void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    TideSkillContentView BuildOrLoadContent(RectTransform parent)
    {
        const string res = "UI/Prefabs/TideSkillContent";
        var prefab = Resources.Load<GameObject>(res);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "TideSkillContent";
            UiModalShell.StretchToContentRoot(go.transform as RectTransform);
            var view = go.GetComponent<TideSkillContentView>();
            if (view != null)
            {
                HideLegacyNote(view);
                CacheRowPrefab(view);
                // 立刻清掉 Content Prefab 里烘焙的示意行，防止开屏闪一帧旧布局
                ClearListChildren(view.listRoot);
                return view;
            }
        }
        return BuildContentCode(parent);
    }

    static void HideLegacyNote(TideSkillContentView view)
    {
        if (view == null) return;
        if (view.noteText != null)
            view.noteText.gameObject.SetActive(false);
        var note = view.transform.Find("Note");
        if (note != null)
            note.gameObject.SetActive(false);
        // List 的 Top/Bottom 留白交给 TideSkillContent Prefab 调，这里不再改 offset
    }

    void CacheRowPrefab(TideSkillContentView view)
    {
        if (view != null && view.rowPrefab != null)
            _rowPrefab = view.rowPrefab;
        EnsureRowPrefab();
        if (view != null && view.rowPrefab == null && _rowPrefab != null)
            view.rowPrefab = _rowPrefab;
    }

    void EnsureRowPrefab()
    {
        if (_rowPrefab != null) return;
        var go = Resources.Load<GameObject>(ListRowResPath);
        if (go != null)
            _rowPrefab = go.GetComponent<TideSkillListRowView>();
    }

    /// <summary>供编辑器烘焙 TideSkillContent Prefab。</summary>
    public static GameObject CreateContentHierarchyForPrefab()
    {
        var host = new GameObject("_TideSkillContentBake");
        var rt = host.AddComponent<RectTransform>();
        UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: true);
        var view = BuildContentCodeStatic(rt);
        var go = view.gameObject;
        go.transform.SetParent(null, false);
        go.name = "TideSkillContent";
        UiModalShell.ApplyContentSlotRoot(go.transform as RectTransform, showTabs: false, showFooter: true);
        Object.DestroyImmediate(host);
        return go;
    }

    /// <summary>供编辑器烘焙 TideSkillListRow Prefab。</summary>
    public static GameObject CreateListRowHierarchyForPrefab()
    {
        var go = BuildRowHierarchy();
        go.name = "TideSkillListRow";
        return go;
    }

    TideSkillContentView BuildContentCode(RectTransform parent)
    {
        return BuildContentCodeStatic(parent);
    }

    static TideSkillContentView BuildContentCodeStatic(RectTransform parent)
    {
        var root = new GameObject("TideSkillContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        float y = -UiSlices.D(8f);

        var listGo = new GameObject("List");
        listGo.transform.SetParent(rt, false);
        var listRt = listGo.AddComponent<RectTransform>();
        listRt.anchorMin = new Vector2(0f, 0f);
        listRt.anchorMax = new Vector2(1f, 1f);
        listRt.offsetMin = new Vector2(UiSlices.D(4f), UiSlices.D(8f));
        listRt.offsetMax = new Vector2(-UiSlices.D(4f), y);
        listRt.pivot = new Vector2(0.5f, 1f);
        EnsureListLayout(listRt);

        // 预览行不在这里用代码铺（会和手调 TideSkillListRow 脱节）。
        // 由编辑器 GenerateTideSkillContent / 同步预览行 嵌套 ListRow Prefab。

        var view = root.AddComponent<TideSkillContentView>();
        view.noteText = null;
        view.listRoot = listRt;
        view.rowPrefab = null;
        return view;
    }

    void RebuildList()
    {
        if (_content == null || _content.listRoot == null) return;
        EnsureRowPrefab();
        var list = _content.listRoot;
        EnsureListLayout(list);
        ClearListChildren(list);

        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            if (!PanelVisibleIds.Contains(id)) continue;   // 2D 专属技能对 3D 无效，不在面板显示
            int lv = GetLevel(id);
            bool maxed = lv >= MaxLevel;
            int cost = maxed ? 0 : UpgradeCost(lv);
            string capturedId = id;
            int capturedCost = cost;
            SpawnRow(list, id, Names[i] + "  Lv" + lv, DescFor(i),
                UiSlices.SkillIconSlice(id), maxed, cost, () =>
                {
                    OpenUpgradeConfirm(capturedId, capturedCost);
                });
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(list);
    }

    /// <summary>立刻清掉子节点（Destroy 会拖到帧末，开屏会闪一帧旧宽行）。</summary>
    static void ClearListChildren(RectTransform list)
    {
        if (list == null) return;
        for (int i = list.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(list.GetChild(i).gameObject);
    }

    void SpawnRow(RectTransform list, string id, string title, string desc,
        string iconSlice, bool maxed, int cost, System.Action onUpgrade)
    {
        TideSkillListRowView row;
        bool fromPrefab;
        if (_rowPrefab != null)
        {
            row = Object.Instantiate(_rowPrefab, list, false);
            row.gameObject.name = id;
            fromPrefab = true;
        }
        else
        {
            var go = BuildRowHierarchy();
            go.name = id;
            go.transform.SetParent(list, false);
            row = go.GetComponent<TideSkillListRowView>();
            fromPrefab = false;
        }
        // Prefab 行：保留你在编辑器里调的宽高 / LayoutElement / 子节点布局
        // 代码构建行：才用默认尺寸
        PrepareRowForList(row.transform as RectTransform, forceSizeFromCode: !fromPrefab);
        Sprite iconSp = null;
        if (!string.IsNullOrEmpty(iconSlice) && UiSlices.Has(iconSlice))
            iconSp = UiSlices.Get(iconSlice);
        int drops = CurrentDrops();
        row.Bind(title, desc, iconSp, maxed, cost, drops, onUpgrade);
    }

    static int CurrentDrops()
    {
        var trash = Object.FindObjectOfType<TrashSpawner>();
        if (trash != null) return trash.WaterDrops;
        var save = SleepBugSave.Ensure();
        return (save != null && save.Data != null) ? save.Data.droplet : 0;
    }

    /// <summary>
    /// 保证 List 有 VerticalLayoutGroup；已有组件时不改 Padding/Spacing（交给 Prefab 调）。
    /// </summary>
    static void EnsureListLayout(RectTransform list)
    {
        if (list == null) return;
        var vlg = list.GetComponent<VerticalLayoutGroup>();
        if (vlg != null) return; // Prefab 已配好，运行时别覆盖

        vlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;
        vlg.spacing = UiSlices.D(RowGapDesign);
        vlg.padding = new RectOffset(0, 0, Mathf.RoundToInt(UiSlices.D(4f)), 0);
    }

    /// <summary>
    /// 挂进 List：只校正锚点，方便 VerticalLayoutGroup 从上往下排。
    /// forceSizeFromCode=false 时不改 Prefab 的 sizeDelta / LayoutElement 数值。
    /// </summary>
    static void PrepareRowForList(RectTransform rowRt, bool forceSizeFromCode)
    {
        if (rowRt == null) return;
        rowRt.anchorMin = new Vector2(0.5f, 1f);
        rowRt.anchorMax = new Vector2(0.5f, 1f);
        rowRt.pivot = new Vector2(0.5f, 1f);
        rowRt.anchoredPosition = Vector2.zero;
        rowRt.localScale = Vector3.one;
        rowRt.localRotation = Quaternion.identity;

        var le = rowRt.GetComponent<LayoutElement>();
        if (forceSizeFromCode)
        {
            float rowH = UiSlices.D(RowHDesign);
            float rowW = UiSlices.D(310f);
            rowRt.sizeDelta = new Vector2(rowW, rowH);
            if (le == null) le = rowRt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = rowW;
            le.preferredHeight = rowH;
            le.minHeight = rowH;
        }
        else if (le != null)
        {
            // Prefab 若只改了 Rect 高度、LayoutElement 仍是旧值，以 Rect 为准同步一次
            float h = rowRt.sizeDelta.y;
            if (h > 1f)
            {
                if (le.preferredHeight > 0f && Mathf.Abs(le.preferredHeight - h) > 0.5f)
                    le.preferredHeight = h;
                if (le.minHeight > 0f && le.minHeight > h)
                    le.minHeight = h;
            }
        }

        if (le != null)
        {
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;
        }
    }

    // 旧名兼容：烘焙预览仍走代码尺寸
    static void PlaceRow(RectTransform rowRt)
    {
        PrepareRowForList(rowRt, forceSizeFromCode: true);
    }

    /// <summary>代码构建一行（烘焙 Prefab / Prefab 缺失时回退）。</summary>
    public static GameObject BuildRowHierarchy()
    {
        float rowH = UiSlices.D(RowHDesign);
        float rowW = UiSlices.D(310f);

        var row = new GameObject("TideSkillListRow");
        var rowRt = row.AddComponent<RectTransform>();
        rowRt.sizeDelta = new Vector2(rowW, rowH);

        var plate = UiOpenStyle.AddFlatPlate(rowRt, "Plate", UiOpenStyle.CardFill);
        Stretch(plate.rectTransform);
        plate.raycastTarget = false;
        float inset = UiSlices.D(8f);
        float leg = UiSlices.D(14f);
        float thick = Mathf.Max(1.5f, UiSlices.D(1.2f));
        UiOpenStyle.AddCornerBrackets(rowRt, inset, leg, thick);

        // 左侧圆形技能图标（烘焙默认用加速浪；运行时 Bind 换各技能图）
        Image iconImg;
        string defSlice = UiSlices.Has(UiSlices.IconSkillBoost) ? UiSlices.IconSkillBoost
            : (UiSlices.Has(UiSlices.IconSkillSplit) ? UiSlices.IconSkillSplit : null);
        if (!string.IsNullOrEmpty(defSlice) && UiSlices.Has(defSlice))
            iconImg = UiSlices.NewImage(rowRt, "Icon", defSlice, false);
        else
        {
            iconImg = UiOpenStyle.AddFlatPlate(rowRt, "Icon", Color.white);
            iconImg.color = new Color(0.4f, 0.85f, 0.9f, 1f);
        }
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        UiSlices.Anchor(iconImg.rectTransform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(UiSlices.D(14f), 0f), UiSlices.Ds(56f, 56f));

        float textLeft = UiSlices.D(80f);
        var title = MakeLabel(rowRt, "Name", "加速浪  Lv1", 16, FontStyle.Bold,
            TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(textLeft, -UiSlices.D(10f)), UiSlices.Ds(140f, 28f));
        title.color = new Color(0.91f, 0.957f, 1f, 0.92f);

        var d = MakeLabel(rowRt, "Desc", "撞白点时水泡更快", 12, FontStyle.Normal, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(textLeft, -UiSlices.D(41f)), UiSlices.Ds(120f, 30f));
        d.color = new Color(0.72f, 0.83f, 0.89f, 0.88f);

        var fullGo = new GameObject("Full");
        fullGo.transform.SetParent(rowRt, false);
        var fullRt = fullGo.AddComponent<RectTransform>();
        UiSlices.Anchor(fullRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-UiSlices.D(18f), 0f), UiSlices.Ds(80f, 32f));
        var full = MakeLabel(fullRt, "Label", "满级", 15, FontStyle.Bold, TextAnchor.MiddleRight,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(80f, 32f));
        full.color = new Color(0.5f, 0.9f, 1f, 0.9f);
        full.alignment = TextAnchor.MiddleRight;
        fullGo.SetActive(false);

        var upGo = new GameObject("Upgrade");
        upGo.transform.SetParent(rowRt, false);
        var upRt = upGo.AddComponent<RectTransform>();
        UiSlices.Anchor(upRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-UiSlices.D(16f), 0f), UiSlices.Ds(100f, 48f));
        var hitImg = upGo.AddComponent<Image>();
        hitImg.sprite = UiSlices.White();
        hitImg.color = new Color(1f, 1f, 1f, 0f);
        hitImg.raycastTarget = true;
        var btn = upGo.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hitImg;

        var costLabel = MakeLabel(upRt, "Cost", "80 水滴", 14, FontStyle.Bold,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.55f), Vector2.zero, UiSlices.Ds(96f, 28f));
        costLabel.color = new Color(0.8f, 0.95f, 1f, 0.92f);
        UiOpenStyle.AddOrnDepthUnderline(costLabel.transform, 88f, 14f, 2f);

        var view = row.AddComponent<TideSkillListRowView>();
        view.root = rowRt;
        view.icon = iconImg;
        view.nameText = title;
        view.descText = d;
        view.fullRoot = fullGo;
        view.fullText = full;
        view.upgradeRoot = upGo;
        view.upgradeButton = btn;
        view.upgradeHit = hitImg;
        view.costText = costLabel;

        var le = row.AddComponent<LayoutElement>();
        le.preferredWidth = rowW;
        le.preferredHeight = rowH;
        le.minHeight = rowH;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;
        return row;
    }

    void OpenUpgradeConfirm(string id, int cost)
    {
        if (UiModalHost.IsBusy) return;
        int idx = IndexOfId(id);
        if (idx < 0) return;
        int lv = GetLevel(id);
        if (lv >= MaxLevel) return;

        string title = Names[idx];
        string intro = DetailIntroFor(idx);
        var attrs = UpgradeAttrsFor(id, lv);
        int nextLv = lv + 1;
        int drops = CurrentDrops();
        bool canAfford = drops >= cost;

        var page = new UiModalHost.Page
        {
            Id = "skill-up-" + id,
            Title = title,
            TitleIcon = null,   // 标题只要名字
            ShowFooter = false,
            HideBack = true,    // 取消即返回，不显示左上角返回
            Build = parent => BuildUpgradeConfirmContent(parent, id, lv, nextLv, intro, attrs, cost, canAfford),
            OnShown = RefreshFooterDrops,
        };

        if (UiModalHost.HasShell)
            UiModalHost.Push(page);
        else
            UiModalHost.Show(page);
    }

    /// <summary>
    /// 升级确认：开放式排版——上简介、中大号对比、下花费+操作，避免字块等权堆叠。
    /// </summary>
    GameObject BuildUpgradeConfirmContent(RectTransform parent, string id, int lv, int nextLv,
        string intro, UpgradeAttr[] attrs, int cost, bool canAfford)
    {
        var root = new GameObject("SkillUpgradeConfirm");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        // —— 上：等级 + 简介下移，避开 Shell 标题区 ——
        var lvLine = MakeLabel(rt, "LvLine", "Lv" + lv + "  →  Lv" + nextLv, 17, FontStyle.Normal,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(24f)), UiSlices.Ds(240f, 30f), serif: true);
        lvLine.color = CmpNextCol;

        var introT = MakeLabel(rt, "Intro", intro ?? "", 17, FontStyle.Normal,
            TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(58f)), UiSlices.Ds(300f, 76f), serif: true);
        introT.color = IntroCol;
        introT.horizontalOverflow = HorizontalWrapMode.Wrap;
        introT.verticalOverflow = VerticalWrapMode.Overflow;
        introT.lineSpacing = 1.75f;

        // —— 中：提升对比 ——
        float midY = -UiSlices.D(164f);
        var eyebrow = MakeLabel(rt, "CmpTitle", "提升效果", 15, FontStyle.Normal,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, midY), UiSlices.Ds(220f, 26f), serif: true);
        eyebrow.color = GoldCol;
        UiOpenStyle.AddOrnDepthUnderline(eyebrow.transform, 72f, 12f, 2f);

        float rowY = midY - UiSlices.D(52f);
        if (attrs != null)
        {
            for (int i = 0; i < attrs.Length; i++)
            {
                bool primary = i == 0;
                float blockH = PlaceAttrCompare(rt, "Attr" + i, attrs[i], rowY, primary);
                rowY -= blockH + UiSlices.D(primary ? 16f : 12f);
            }
        }

        // —— 下：花费（数值 + 单位）——
        var costHint = MakeLabel(rt, "CostHint", "升级花费", 13, FontStyle.Normal,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0f, UiSlices.D(202f)), UiSlices.Ds(180f, 24f), serif: true);
        costHint.color = CmpQuietCol;

        var costRow = new GameObject("CostRow");
        costRow.transform.SetParent(rt, false);
        var costRt = costRow.AddComponent<RectTransform>();
        costRt.anchorMin = costRt.anchorMax = new Vector2(0.5f, 0f);
        costRt.pivot = new Vector2(0.5f, 0.5f);
        costRt.anchoredPosition = new Vector2(0f, UiSlices.D(156f));
        costRt.sizeDelta = UiSlices.Ds(260f, 46f);
        var costLayout = costRow.AddComponent<HorizontalLayoutGroup>();
        costLayout.childAlignment = TextAnchor.MiddleCenter;
        costLayout.spacing = UiSlices.D(6f);
        costLayout.childControlWidth = true;
        costLayout.childControlHeight = true;
        costLayout.childForceExpandWidth = false;
        costLayout.childForceExpandHeight = false;

        var costT = MakeLabel(costRt, "Cost", cost.ToString(), 30, FontStyle.Bold,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(160f, 44f), serif: true);
        costT.color = canAfford
            ? InkCol
            : new Color(1f, 0.42f, 0.45f, 0.95f);
        costT.horizontalOverflow = HorizontalWrapMode.Overflow;

        var costUnit = MakeLabel(costRt, "Unit", "水滴", 15, FontStyle.Normal,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(44f, 28f), serif: true);
        costUnit.color = CmpCurCol;
        costUnit.horizontalOverflow = HorizontalWrapMode.Overflow;
        LayoutRebuilder.ForceRebuildLayoutImmediate(costRt);

        MakeConfirmTextBtn(rt, "Cancel", "取消",
            new Vector2(-UiSlices.D(88f), UiSlices.D(64f)), false, () =>
            {
                SleepBugAudio.I?.Ui();
                UiModalHost.Back();
            });
        string captureId = id;
        int captureCost = cost;
        MakeConfirmTextBtn(rt, "Confirm", "确定",
            new Vector2(UiSlices.D(88f), UiSlices.D(64f)), true, () =>
            {
                if (TryUpgrade(captureId, captureCost))
                    UiModalHost.Back();
                else
                    RefreshFooterDrops();
            });

        return root;
    }

    /// <returns>该对比块占用的设计高度（已 ×K 的像素高度，供下排定位）。</returns>
    static float PlaceAttrCompare(RectTransform parent, string name, UpgradeAttr attr, float topY, bool primary)
    {
        var block = new GameObject(name);
        block.transform.SetParent(parent, false);
        var brt = block.AddComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        float h = primary ? UiSlices.D(78f) : UiSlices.D(68f);
        brt.anchoredPosition = new Vector2(0f, topY);
        brt.sizeDelta = new Vector2(UiSlices.D(300f), h);

        // 属性名副标签：数值正上方居中
        var label = MakeLabel(brt, "Label", attr.Label ?? "", 14, FontStyle.Normal,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), Vector2.zero, UiSlices.Ds(240f, 22f), serif: true);
        label.color = CmpQuietCol;

        int curSize = primary ? 27 : 22;
        int nextSize = primary ? 38 : 30;
        float numY = -UiSlices.D(primary ? 30f : 28f);
        float numH = UiSlices.D(primary ? 46f : 38f);
        float numW = UiSlices.D(primary ? 100f : 88f);
        float gap = UiSlices.D(primary ? 58f : 50f);

        var cur = MakeLabel(brt, "Cur", attr.Cur ?? "", curSize, FontStyle.Bold,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(-gap, numY), new Vector2(numW, numH), serif: true);
        cur.color = CmpCurCol;

        var arrow = MakeLabel(brt, "Arrow", "→", 22, FontStyle.Normal,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, numY), new Vector2(UiSlices.D(36f), numH), serif: true);
        arrow.color = GoldCol;

        bool changed = attr.Cur != attr.Next;
        var next = MakeLabel(brt, "Next", attr.Next ?? "", nextSize, FontStyle.Bold,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(gap, numY), new Vector2(numW, numH), serif: true);
        next.color = changed ? CmpNextCol : CmpQuietCol;
        next.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (changed)
            AddCyanGlow(next);

        return h;
    }

    /// <summary>新值青字挂一层低透明青色微光（Shadow），不新增素材。</summary>
    static void AddCyanGlow(Text t)
    {
        if (t == null) return;
        var glow = t.gameObject.AddComponent<Shadow>();
        glow.effectColor = new Color(0.663f, 0.784f, 0.780f, 0.35f);
        glow.effectDistance = new Vector2(0f, UiSlices.D(1f));
        glow.useGraphicAlpha = true;
    }

    static void MakeConfirmTextBtn(RectTransform parent, string name, string label,
        Vector2 anchoredPos, bool primary, System.Action onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = UiSlices.Ds(132f, 58f);

        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        if (onClick != null)
            btn.onClick.AddListener(() => onClick());

        var t = MakeLabel(rt, "T", label, 19, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, UiSlices.D(6f)), UiSlices.Ds(110f, 34f), serif: true);
        t.color = primary ? InkCol : CmpCurCol;
        UiOpenStyle.AddOrnDepthUnderline(t.transform, primary ? 108f : 88f, 14f, 2f);
    }

    /// <returns>是否成功扣费并升一级。</returns>
    bool TryUpgrade(string id, int cost)
    {
        var trash = Object.FindObjectOfType<TrashSpawner>();
        if (trash == null || !trash.TrySpend(cost))
        {
            SleepBugAudio.I?.Ui();
            RefreshFooterDrops();
            return false;
        }
        int lv = Mathf.Min(MaxLevel, GetLevel(id) + 1);
        var save = SleepBugSave.I;
        if (save == null) save = SleepBugSave.Ensure();
        if (save != null)
            save.SetSkillLevel(id, lv);
        else
        {
            PlayerPrefs.SetInt(PrefPrefix + id, lv);
            PlayerPrefs.Save();
        }
        SleepBugAudio.I?.Ui();
        // 列表在 Back 回技能页时会重新 Build → RebuildList
        RefreshFooterDrops();
        return true;
    }

    void RefreshFooterDrops()
    {
        var trash = Object.FindObjectOfType<TrashSpawner>();
        int n = trash != null ? trash.WaterDrops : 0;
        UiModalHost.RefreshFooterDrops(n);
    }

    /// <param name="serif">true 时走思源宋体（升级确认弹窗）；默认 false 保持列表页 Noto Sans SC。</param>
    static Text MakeLabel(Transform parent, string name, string text, int designSize, FontStyle style,
        TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 size, bool serif = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(
            Mathf.Approximately(anchor.x, 0f) ? 0f : (Mathf.Approximately(anchor.x, 1f) ? 1f : 0.5f),
            Mathf.Approximately(anchor.y, 1f) ? 1f : 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.AddComponent<Text>();
        if (serif)
        {
            // 宋体 Heavy 本身已是粗字重，不再叠 Unity 伪粗
            var f = SerifFont;
            t.font = f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = FontStyle.Normal;
        }
        else if (style == FontStyle.Bold && DepthHUD.UiFontBold != null)
        {
            t.font = DepthHUD.UiFontBold;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont != null
                ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = style;
        }
        t.fontSize = Mathf.RoundToInt(UiSlices.D(designSize));
        t.alignment = align;
        t.color = Color.white;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
