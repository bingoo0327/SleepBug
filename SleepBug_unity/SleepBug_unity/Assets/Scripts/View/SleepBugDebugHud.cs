using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 运行时调试面板：改里程 / 跳深度带 / 重播里程碑 / 刷垃圾 / 解锁深度奇观。
/// 左上角「调试」开关；点面板按钮不会误触水母（走 Button 射线）。
/// </summary>
public class SleepBugDebugHud : MonoBehaviour
{
    DriftSystem _drift;
    DepthZoneSystem _zones;
    DepthHUD _hud;
    TrashSpawner _trash;
    XiaSwimmerField _xia;
    TrialBubbleSpawner _trialBubble;
    RewardBoxSpawner _rewardBox;

    GameObject _panel;
    Text _info;
    Slider _roseSlider;
    InputField _wonderIndexField;
    Text _wonderPickLabel;
    bool _sliderDrag;
    bool _built;

    public void Bind(DriftSystem drift, DepthZoneSystem zones, DepthHUD hud, TrashSpawner trash = null)
    {
        _drift = drift;
        _zones = zones;
        _hud = hud;
        _trash = trash;
        if (!_built) Build();
    }

    public void SetTrash(TrashSpawner trash)
    {
        _trash = trash;
    }

    void Build()
    {
        _built = true;
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        var root = new GameObject("SleepBugDebugHud");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // 高于 Loading(120)/Cover(100)，进游戏前后都能看到「调试」
        canvas.sortingOrder = 130;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSlices.RefRes;
        scaler.matchWidthOrHeight = 1f;   // 高度优先：纵向按屏高缩放，iPad 竖屏不裁上下
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<UiSafeArea>();

        // 根归一化为整屏（根 Canvas 无父矩形，走单点锚 + 尺寸/中心写法）。
        var canvasRt = root.GetComponent<RectTransform>() ?? root.AddComponent<RectTransform>();
        UiSafeArea.StretchFull(canvasRt);

        // 开关
        var toggle = MakeButton(root.transform, "调试", new Vector2(8f, -8f), new Vector2(72f, 40f),
            new Vector2(0f, 1f), new Vector2(0f, 1f));
        toggle.onClick.AddListener(() =>
        {
            if (_panel != null) _panel.SetActive(!_panel.activeSelf);
        });

        _panel = new GameObject("Panel");
        _panel.transform.SetParent(root.transform, false);
        var prt = _panel.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(0f, 1f);
        prt.anchorMax = new Vector2(0f, 1f);
        prt.pivot = new Vector2(0f, 1f);
        prt.anchoredPosition = new Vector2(8f, -52f);
        prt.sizeDelta = new Vector2(340f, 520f);
        var bg = _panel.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.06f, 0.1f, 0.88f);
        bg.raycastTarget = true;

        float y = -10f;
        _info = MakeLabel(_panel.transform, "Info", 18, TextAnchor.UpperLeft,
            new Vector2(10f, y), new Vector2(320f, 70f));
        y -= 78f;

        MakeLabel(_panel.transform, "RoseLabel", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(80f, 28f)).text = "已上浮";
        _roseSlider = MakeSlider(_panel.transform, new Vector2(90f, y), new Vector2(230f, 28f));
        _roseSlider.minValue = 0f;
        _roseSlider.maxValue = DriftSystem.TotalSpan;
        _roseSlider.wholeNumbers = true;
        _roseSlider.onValueChanged.AddListener(OnRoseSlider);
        var se = _roseSlider.gameObject.AddComponent<EventTrigger>();
        AddTrigger(se, EventTriggerType.BeginDrag, () => _sliderDrag = true);
        AddTrigger(se, EventTriggerType.EndDrag, () => _sliderDrag = false);
        AddTrigger(se, EventTriggerType.PointerDown, () => _sliderDrag = true);
        AddTrigger(se, EventTriggerType.PointerUp, () => _sliderDrag = false);
        y -= 40f;

        // 置顶：紧贴「已上浮」滑块，首屏即可点，不用滚过 79 条奇观序号表
        MakeButton(_panel.transform, "解锁全部角色",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugUnlockAllForms);
        y -= 44f;

        // 背景音乐（调试专用：不走正式埋点）
        MakeLabel(_panel.transform, "MusicTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(300f, 24f)).text = "背景音乐";
        y -= 26f;
        MakeButton(_panel.transform, "解锁全部曲目",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugUnlockAllMusic);
        y -= 40f;
        var musicTracks = MusicService.Catalog();
        int musicCount = musicTracks.Length;
        float musicW = musicCount > 0 ? (320f - 8f * (musicCount - 1)) / musicCount : 100f;
        for (int i = 0; i < musicCount; i++)
        {
            string trackId = musicTracks[i].Id;
            string trackName = musicTracks[i].Name;
            MakeButton(_panel.transform, trackName,
                new Vector2(10f + (musicW + 8f) * i, y), new Vector2(musicW, 32f),
                new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => DebugPlayMusic(trackId, trackName));
        }
        y -= 38f;
        MakeButton(_panel.transform, "重置音乐",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugResetMusic);
        y -= 44f;

        // 快捷 ±
        y = AddRow(y, "+100m", () => Nudge(100f), "+1km", () => Nudge(1000f), "+5km", () => Nudge(5000f));
        y = AddRow(y, "-100m", () => Nudge(-100f), "-1km", () => Nudge(-1000f), "-5km", () => Nudge(-5000f));
        y -= 6f;

        MakeLabel(_panel.transform, "ZonesTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(300f, 24f)).text = "跳到深度带（并弹出里程碑）";
        y -= 30f;

        var zones = DepthZoneSystem.Zones;
        for (int i = 0; i < zones.Length; i++)
        {
            int idx = i;
            var z = zones[i];
            var btn = MakeButton(_panel.transform, z.Name,
                new Vector2(10f, y), new Vector2(320f, 34f),
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            btn.onClick.AddListener(() => JumpZone(idx));
            y -= 38f;
        }

        y -= 4f;
        var replay = MakeButton(_panel.transform, "重播当前里程碑",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f));
        replay.onClick.AddListener(ReplayMilestone);
        y -= 44f;

        MakeLabel(_panel.transform, "TrashTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(300f, 24f)).text = "海洋垃圾";
        y -= 30f;
        MakeButton(_panel.transform, "刷满垃圾(最多6)",
            new Vector2(10f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugSpawnFill);
        MakeButton(_panel.transform, "清空垃圾",
            new Vector2(174f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugClearTrash);
        y -= 40f;
        y = AddRow(y,
            "瓶+3", () => DebugSpawnKind(0),
            "罐+5", () => DebugSpawnKind(1),
            "袋+8", () => DebugSpawnKind(2));
        MakeButton(_panel.transform, "漂流瓶+15",
            new Vector2(10f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => DebugSpawnKind(3));
        MakeButton(_panel.transform, "模拟离线+1h",
            new Vector2(174f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugOfflinePlusHour);
        y -= 40f;

        MakeLabel(_panel.transform, "DropTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(300f, 24f)).text = "水滴";
        y -= 30f;
        MakeButton(_panel.transform, "+50 水滴",
            new Vector2(10f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugAddDrops50);
        MakeButton(_panel.transform, "+500 水滴",
            new Vector2(174f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugAddDrops500);
        y -= 40f;
        MakeButton(_panel.transform, "触发水面奇观",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugSurfaceWonder);
        y -= 40f;
        MakeButton(_panel.transform, "触发鱼群（50 条）",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => FishSilhouetteField.DebugForceSchool());
        y -= 40f;
        MakeButton(_panel.transform, "刷出七彩稀有虾",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugSpawnRareXia);
        y -= 40f;

        MakeLabel(_panel.transform, "AdFloatTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(300f, 24f)).text = "漂浮广告物";
        y -= 30f;
        MakeButton(_panel.transform, "刷出试用电视",
            new Vector2(10f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugSpawnTrialBubble);
        MakeButton(_panel.transform, "刷出奖励箱",
            new Vector2(174f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugSpawnRewardBox);
        y -= 40f;

        // 深度奇观：全量 79 条（编号随 WonderCodex.Entries 动态）
        int wonderCount = WonderCount;
        MakeLabel(_panel.transform, "WonderTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(320f, 24f)).text =
            "本版奇观 编号 1–" + wonderCount + "（共 " + wonderCount + "）";
        y -= 26f;
        MakeLabel(_panel.transform, "WonderIdxHint", 14, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(40f, 32f)).text = "编号";
        _wonderIndexField = MakeInput(_panel.transform, new Vector2(52f, y), new Vector2(72f, 32f), "1");
        _wonderIndexField.contentType = InputField.ContentType.IntegerNumber;
        _wonderIndexField.onValueChanged.AddListener(_ => RefreshWonderPickLabel());
        MakeButton(_panel.transform, "−",
            new Vector2(132f, y), new Vector2(40f, 32f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => NudgeWonderIndex(-1));
        MakeButton(_panel.transform, "+",
            new Vector2(180f, y), new Vector2(40f, 32f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => NudgeWonderIndex(1));
        MakeButton(_panel.transform, "解锁+剪影",
            new Vector2(228f, y), new Vector2(102f, 32f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugUnlockWonderSelected);
        y -= 34f;
        _wonderPickLabel = MakeLabel(_panel.transform, "WonderPick", 13, TextAnchor.UpperLeft,
            new Vector2(10f, y), new Vector2(320f, 44f));
        RefreshWonderPickLabel();
        y -= 48f;
        MakeButton(_panel.transform, "解锁全部奇观",
            new Vector2(10f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugUnlockAllWonders);
        MakeButton(_panel.transform, "刷出当前编号",
            new Vector2(174f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugSpawnWonderSelected);
        y -= 38f;
        MakeButton(_panel.transform, "打印序号表到日志",
            new Vector2(10f, y), new Vector2(320f, 30f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugLogWonderCatalog);
        y -= 34f;

        MakeButton(_panel.transform, "打开潮涌井",
            new Vector2(10f, y), new Vector2(156f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() =>
            {
                SleepBugAudio.I?.Ui();
                TideCurtainPanel.Open();
            });
        MakeButton(_panel.transform, "补满体力",
            new Vector2(174f, y), new Vector2(156f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugFillTideStamina);
        y -= 44f;

        MakeLabel(_panel.transform, "SaveTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(300f, 24f)).text = "存档 / 引导";
        y -= 30f;
        MakeButton(_panel.transform, "重置进度",
            new Vector2(10f, y), new Vector2(156f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugResetProgress);
        MakeButton(_panel.transform, "再看引导",
            new Vector2(174f, y), new Vector2(156f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugReplayGuide);
        y -= 40f;
        MakeButton(_panel.transform, "重置本轮签到",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugResetSignInCycle);
        y -= 40f;
        MakeButton(_panel.transform, "切到第 1 轮",
            new Vector2(10f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => DebugSetSignInCycle(1));
        MakeButton(_panel.transform, "切到第 2 轮",
            new Vector2(174f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => DebugSetSignInCycle(2));
        y -= 38f;
        MakeButton(_panel.transform, "模拟明天 Day2",
            new Vector2(10f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => DebugPreviewSignInDay(2));
        MakeButton(_panel.transform, "模拟 Day7",
            new Vector2(174f, y), new Vector2(156f, 34f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => DebugPreviewSignInDay(7));
        y -= 38f;
        MakeButton(_panel.transform, "模拟满轮下一轮",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugPreviewSignInNextCycle);
        y -= 40f;
        MakeButton(_panel.transform, "模拟 D3 领取",
            new Vector2(10f, y), new Vector2(320f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(DebugClaimSignInD3);
        y -= 40f;

        // —— 反应表情池陈列：仅预览 Resources/UI 下的占位图，不接头顶反应逻辑 ——
        var alertPool = SleepBugAssets.AlertSpritePool;
        int alertCount = alertPool != null ? alertPool.Length : 0;
        int alertHit = 0;
        for (int i = 0; i < alertCount; i++)
        {
            if (Resources.Load<Sprite>(alertPool[i]) != null) alertHit++;
        }

        MakeLabel(_panel.transform, "AlertPoolTitle", 16, TextAnchor.MiddleLeft,
            new Vector2(10f, y), new Vector2(200f, 24f)).text =
            "反应表情池（" + alertCount + "）";
        MakeLabel(_panel.transform, "AlertPoolMeta", 12, TextAnchor.MiddleRight,
            new Vector2(210f, y), new Vector2(120f, 24f)).text =
            "命中 " + alertHit + " / 缺失 " + (alertCount - alertHit);
        y -= 30f;

        const float cellW = 60f;
        const float cellH = 68f;
        const float cellGap = 5f;
        var cellSize = new Vector2(cellW, cellH);
        for (int i = 0; i < alertCount; i++)
        {
            int col = i % 5;
            int row = i / 5;
            MakeAlertThumb(_panel.transform, alertPool[i], i,
                new Vector2(10f + col * (cellW + cellGap), y - row * (cellH + cellGap)),
                cellSize);
        }
        int alertRows = (alertCount + 4) / 5;
        y -= alertRows * (cellH + cellGap) + 4f;

        // —— 可滚动面板：面板内只留 Viewport → Content，原控件整体搬进 Content ——
        var kids = new Transform[_panel.transform.childCount];
        for (int i = 0; i < kids.Length; i++)
            kids[i] = _panel.transform.GetChild(i);

        var vpGo = new GameObject("Viewport");
        vpGo.transform.SetParent(_panel.transform, false);
        var vpRt = vpGo.AddComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.pivot = new Vector2(0.5f, 1f);
        vpRt.anchoredPosition = Vector2.zero;
        vpRt.sizeDelta = Vector2.zero;
        var vpImg = vpGo.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0f);
        vpImg.raycastTarget = true;
        vpGo.AddComponent<RectMask2D>();

        var contentGo = new GameObject("Content");
        contentGo.transform.SetParent(vpGo.transform, false);
        var contentRt = contentGo.AddComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;

        // 旧父节点 Panel 的 pivot 在左上，新父节点 Content 的 pivot 在顶部居中：
        // SetParent(false) 只保留 localPosition，不恢复 anchoredPosition 会使整组控件右移半个面板宽；
        // 这里逐个记录并还原 anchoredPosition（锚点 min/max 不变，仍贴 Content 左上角）。
        foreach (var kid in kids)
        {
            var krt = kid as RectTransform;
            Vector2 anchored = krt != null ? krt.anchoredPosition : Vector2.zero;
            kid.SetParent(contentGo.transform, false);
            if (krt != null) krt.anchoredPosition = anchored;
        }

        var scroll = vpGo.AddComponent<ScrollRect>();
        scroll.content = contentRt;
        scroll.viewport = vpRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 28f;

        // 高度取「内容高度」与「画布可视高度 - 60」的小值；Content 高 = 内容高度
        Canvas.ForceUpdateCanvases();
        var rootRt = root.GetComponent<RectTransform>();
        float canvasH = rootRt != null ? rootRt.rect.height : 1624f;
        float contentH = Mathf.Abs(y) + 10f;
        contentRt.sizeDelta = new Vector2(0f, contentH);
        prt.sizeDelta = new Vector2(340f, Mathf.Min(contentH + 10f, canvasH - 60f));

        // 默认折叠，点左上角「调试」或 F1 展开
        _panel.SetActive(false);
    }

    float AddRow(float y, string a, System.Action aa, string b, System.Action bb, string c, System.Action cc)
    {
        float x = 10f;
        float w = 100f;
        MakeButton(_panel.transform, a, new Vector2(x, y), new Vector2(w, 32f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => aa());
        MakeButton(_panel.transform, b, new Vector2(x + w + 8f, y), new Vector2(w, 32f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => bb());
        MakeButton(_panel.transform, c, new Vector2(x + (w + 8f) * 2f, y), new Vector2(w, 32f),
            new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => cc());
        return y - 38f;
    }

    void Update()
    {
        if (_drift == null || _info == null) return;
        if (Input.GetKeyDown(KeyCode.F1) && _panel != null)
            _panel.SetActive(!_panel.activeSelf);

        string zone = _zones != null ? _zones.Current.Name : "?";
        int live = _trash != null ? _trash.DebugLiveCount : 0;
        int drops = _trash != null ? _trash.WaterDrops : 0;
        int stam = SleepBugSave.I != null ? SleepBugSave.I.TideStamina : 0;
        _info.text = "深度 " + _drift.Depth.ToString("0", CultureInfo.InvariantCulture) + " m\n" +
                     "已上浮 " + _drift.Rose.ToString("0", CultureInfo.InvariantCulture) + " / " +
                     DriftSystem.TotalSpan.ToString("0", CultureInfo.InvariantCulture) + "\n" +
                     "当前带 " + zone + "  垃圾 " + live + "  水滴 " + drops +
                     "  体力 " + stam + "/" + SleepBugSave.TideStaminaMax;

        if (_roseSlider != null && !_sliderDrag)
            _roseSlider.SetValueWithoutNotify(_drift.Rose);
    }

    void OnRoseSlider(float rose)
    {
        if (_drift == null || !_sliderDrag) return;
        _drift.DebugSetRose(rose);
    }

    void Nudge(float deltaRose)
    {
        if (_drift == null) return;
        _drift.DebugSetRose(_drift.Rose + deltaRose);
    }

    void JumpZone(int index)
    {
        if (_drift == null || _zones == null) return;
        var z = DepthZoneSystem.Zones[index];
        float span = z.MaxDepth - z.MinDepth;
        float depth = z.MinDepth + Mathf.Clamp(span * 0.15f, 50f, 800f);
        if (index == DepthZoneSystem.Zones.Length - 1)
            depth = Mathf.Min(z.MaxDepth - 1f, z.MinDepth + 200f);

        // 静默对齐索引，再手动弹里程碑（避免依赖上浮方向）
        _zones.DebugSetZoneIndex(index);
        _drift.DebugSetDepth(depth);
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayZone(z);
        else
            _hud?.ShowMilestone(z.Name, z.Desc);
    }

    void ReplayMilestone()
    {
        if (_zones == null) return;
        var z = _zones.Current;
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayZone(z);
        else
            _hud?.ShowMilestone(z.Name, z.Desc);
    }

    void DebugSpawnFill()
    {
        EnsureTrash();
        if (_trash == null) return;
        int n = _trash.DebugSpawnFill();
        SleepBugAudio.I?.Ui();
        Debug.Log("调试刷垃圾 +" + n + "，场上 " + _trash.DebugLiveCount);
    }

    void DebugSpawnKind(int kind)
    {
        EnsureTrash();
        if (_trash == null) return;
        _trash.DebugSpawnKind(kind);
        SleepBugAudio.I?.Ui();
    }

    void DebugClearTrash()
    {
        EnsureTrash();
        if (_trash == null) return;
        _trash.DebugClearAll();
        SleepBugAudio.I?.Ui();
    }

    /// <summary>当场按离线规则补 1 件（等同离开满 1 小时归来），最多补到上限。</summary>
    void DebugOfflinePlusHour()
    {
        EnsureTrash();
        if (_trash == null) return;
        int room = Mathf.Max(0, _trash.LiveCap - _trash.LiveCount);
        int n = _trash.SpawnBatch(Mathf.Min(1, room));
        if (n > 0)
            _hud?.ShowMilestone("离线归来", "海里多了 " + n + " 件漂浮物，点一点收集水滴");
        SleepBugAudio.I?.Ui();
        Debug.Log("调试模拟离线+1h → 刷垃圾 " + n + "，场上 " + _trash.LiveCount + "/" + _trash.LiveCap);
    }

    void DebugAddDrops50() => DebugAddDrops(50);

    void DebugAddDrops500() => DebugAddDrops(500);

    void DebugAddDrops(int n)
    {
        EnsureTrash();
        if (_trash == null) return;
        _trash.AddDrops(n);
        SleepBugAudio.I?.Ui();
        Debug.Log("调试水滴 +" + n + "，当前 " + _trash.WaterDrops);
    }

    /// <summary>调试：立刻强制刷出一只七彩稀有虾（小虾场进游戏后才挂载，故按需查找）。</summary>
    void DebugSpawnRareXia()
    {
        EnsureXia();
        if (_xia == null)
        {
            Debug.LogWarning("[调试] 场景中没有 XiaSwimmerField，无法触发七彩虾");
            return;
        }
        _xia.DebugSpawnRare();
        SleepBugAudio.I?.Ui();
        Debug.Log("[调试] 触发七彩稀有虾");
    }

    /// <summary>调试：立刻刷出一只试用电视（试用进行中则跳过，不打断当前试用）。</summary>
    void DebugSpawnTrialBubble()
    {
        EnsureTrialBubble();
        if (_trialBubble == null)
        {
            Debug.LogWarning("[调试] 场景中没有 TrialBubbleSpawner，无法刷出试用电视");
            return;
        }
        SleepBugAudio.I?.Ui();
        _trialBubble.DebugForceSpawn();
    }

    /// <summary>调试：立刻刷出一只奖励箱（广告播放中则跳过，不打断当前广告）。</summary>
    void DebugSpawnRewardBox()
    {
        EnsureRewardBox();
        if (_rewardBox == null)
        {
            Debug.LogWarning("[调试] 场景中没有 RewardBoxSpawner，无法刷出奖励箱");
            return;
        }
        SleepBugAudio.I?.Ui();
        _rewardBox.DebugForceSpawn();
    }

    void DebugSurfaceWonder()
    {
        if (_drift == null) return;
        SleepBugAudio.I?.Ui();
        _drift.DebugForceSurface();
    }

    void DebugFillTideStamina()
    {
        SleepBugSave.Ensure()?.DebugFillTideStamina();
        SleepBugAudio.I?.Ui();
        Debug.Log("调试补满潮涌体力 " + (SleepBugSave.I != null ? SleepBugSave.I.TideStamina : 0) + "/" + SleepBugSave.TideStaminaMax);
    }

    /// <summary>调试：清空进度并立刻重播新手引导（正式设置无此入口）。</summary>
    void DebugResetProgress()
    {
        SleepBugAudio.I?.Ui();
        var save = SleepBugSave.Ensure();
        // 先取消待播的「揭开潮涌井」：否则它可能在重置后补显入口并重写 tideUnlockToast
        NewbieGuide.Ensure().CancelTideReveal();
        if (save != null)
            save.ResetProgress();

        var jelly = FindObjectOfType<JellyViewController>();
        if (jelly != null)
            jelly.RespawnEquipped();

        if (MorphShopPanel.IsOpen)
            MorphShopPanel.Close();
        if (SettingsPanel.IsOpen)
            SettingsPanel.Close();

        ResetTideRuntime();

        if (_hud != null)
            _hud.Refresh(_drift, _zones, _trash);

        // 按新存档重算底栏门控：水滴/生涯归零 → 潮涌入口隐藏（不得残留重置前的可见状态）
        NewbieGuide.Ensure().ApplyHudGates();

        NewbieGuide.Ensure().Replay();
        Debug.Log("调试重置进度完成 → 已关闭潮涌并重播引导；guideDone=" +
                  (SleepBugSave.I != null && SleepBugSave.I.IsGuideDone ? 1 : 0));
    }

    /// <summary>
    /// 调试重置：收掉潮涌模态与局内状态；若正处于潮涌局场景则回退主场景。
    /// 只做关闭/回退，不改任何玩法判定。
    /// </summary>
    static void ResetTideRuntime()
    {
        // 2D 回退潮涌局（主场景内的叠加层）：复用 Abort → EndRun 停掉本局并收起局内 HUD。
        // EndRun 会顺手拉起门帘，下面的统一 CloseAll 会一并收掉。
        if (TidePegPlay.IsPlaying)
            TidePegPlay.Abort();

        // 潮涌门帘 / 技能库 / 升级确认与商城、设置共用 UiModalHost：
        // 先用各自的公开 Close 收页，再由 CloseAll 兜底清栈（升级确认等子页不是根页）。
        if (TideCurtainPanel.IsOpen)
            TideCurtainPanel.Close();
        if (TideSkillPanel.IsOpen)
            TideSkillPanel.Close();
        if (UiModalHost.HasShell)
            UiModalHost.CloseAll(restoreHud: true);

        // 3D 潮涌局场景：回主场景；局内得分/体力显示、三选一选中技能、结算 HUD 都是场景对象，
        // 随场景卸载一起复位，无需额外静态状态。
        if (SceneManager.GetActiveScene().name != TideWellPreview.SceneName)
            return;

        SleepBugAudio.I?.ExitTideBgm();
        DeepSeaBootstrap.SkipCoverOnce = true;
        if (Application.CanStreamedLevelBeLoaded("SleepBug_Main"))
            SceneManager.LoadScene("SleepBug_Main");
        else
            Debug.LogWarning("[调试] Build Settings 缺 SleepBug_Main，无法退出潮涌场景");
    }

    void DebugReplayGuide()
    {
        SleepBugAudio.I?.Ui();
        if (SettingsPanel.IsOpen)
            SettingsPanel.Close();
        NewbieGuide.Ensure().Replay();
        Debug.Log("调试：再看引导");
    }

    /// <summary>调试：把本轮签到复位到「今日未领取」的初始演示态（正式流程无此入口）。</summary>
    void DebugResetSignInCycle()
    {
        SleepBugAudio.I?.Ui();
        SignInService.DebugResetCycle();
        if (SignInPanel.IsOpen)
            SignInPanel.Open();   // 同一 Page Id 复用内部 OnShown → Refresh + RefreshAll
        Debug.Log("调试重置本轮签到完成");
    }

    /// <summary>调试：切到指定签到周期（仅预览该周期 7 天档位，不发奖、不写正式埋点）。</summary>
    void DebugSetSignInCycle(int cycleIndex)
    {
        SleepBugAudio.I?.Ui();
        SignInService.DebugSetCycle(cycleIndex);
        if (SignInPanel.IsOpen)
            SignInPanel.Open();   // 同一 Page Id 复用内部 OnShown → Refresh + RefreshAll
        Debug.Log("调试切换到签到第 " + cycleIndex + " 轮");
    }

    /// <summary>调试：预览跨天后第 dayIndex 天待签状态（不发奖、不写正式埋点）。</summary>
    void DebugPreviewSignInDay(int dayIndex)
    {
        SleepBugAudio.I?.Ui();
        SignInService.DebugPreviewDay(dayIndex);
        if (SignInPanel.IsOpen)
            SignInPanel.Open();   // 同一 Page Id 复用内部 OnShown → Refresh + RefreshAll
        Debug.Log("调试模拟签到第 " + dayIndex + " 天待签完成");
    }

    /// <summary>调试：预览本轮签满后进入下一轮 Day1 待签状态（不发奖、不写正式埋点）。</summary>
    void DebugPreviewSignInNextCycle()
    {
        SleepBugAudio.I?.Ui();
        SignInService.DebugPreviewNextCycle();
        if (SignInPanel.IsOpen)
            SignInPanel.Open();   // 同一 Page Id 复用内部 OnShown → Refresh + RefreshAll
        Debug.Log("调试模拟签到满轮进入下一轮完成");
    }

    /// <summary>调试：按当前周期真实发放 D3 奖励（音乐档解锁曲目，不写正式 signin_* 埋点）。</summary>
    void DebugClaimSignInD3()
    {
        SleepBugAudio.I?.Ui();
        SignInService.DebugClaimD3();
        if (SignInPanel.IsOpen)
            SignInPanel.Open();   // 同一 Page Id 复用内部 OnShown → Refresh + RefreshAll
        Debug.Log("调试模拟领取当前周期 D3 奖励完成");
    }

    void DebugUnlockAllForms()
    {
        SleepBugAudio.I?.Ui();
        int n = MorphShop.DebugUnlockAll();
        if (MorphShopPanel.IsOpen)
            MorphShopPanel.Close();
        Debug.Log("调试解锁全部角色 ×" + n + "（可在形态商城切换）");
    }

    /// <summary>调试：一键解锁全部曲目（不上报 music_unlock）。</summary>
    void DebugUnlockAllMusic()
    {
        SleepBugAudio.I?.Ui();
        MusicService.DebugUnlockAll();
        Debug.Log("调试解锁全部曲目 ×" + MusicService.Catalog().Length +
                  "（当前 " + MusicService.NameOf(MusicService.CurrentId()) + "）");
    }

    /// <summary>调试：逐首试听切歌（不上报 music_select）。</summary>
    void DebugPlayMusic(string id, string name)
    {
        SleepBugAudio.I?.Ui();
        MusicService.DebugUnlockAll();
        if (MusicService.DebugSetCurrent(id))
            Debug.Log("调试试听切歌：" + name + " (" + id + ")");
        else
            Debug.LogWarning("调试切歌失败：" + name + " (" + id + ")");
    }

    /// <summary>调试：重置音乐进度到仅默认曲目（不上报埋点）。</summary>
    void DebugResetMusic()
    {
        SleepBugAudio.I?.Ui();
        MusicService.DebugResetMusic();
        Debug.Log("调试重置音乐完成（当前 " + MusicService.NameOf(MusicService.CurrentId()) + "）");
    }

    int WonderCount => WonderCodex.Entries != null ? WonderCodex.Entries.Length : 0;

    /// <summary>读取输入框编号（1-based），非法则夹到合法范围；失败返回 0。</summary>
    int ReadWonderOneBased()
    {
        int n = WonderCount;
        if (n <= 0) return 0;
        int v = 1;
        if (_wonderIndexField != null)
            int.TryParse(_wonderIndexField.text, out v);
        return Mathf.Clamp(v, 1, n);
    }

    void NudgeWonderIndex(int delta)
    {
        int n = WonderCount;
        if (n <= 0 || _wonderIndexField == null) return;
        int v = ReadWonderOneBased() + delta;
        _wonderIndexField.text = Mathf.Clamp(v, 1, n).ToString(CultureInfo.InvariantCulture);
        RefreshWonderPickLabel();
    }

    void RefreshWonderPickLabel()
    {
        if (_wonderPickLabel == null) return;
        int one = ReadWonderOneBased();
        if (one <= 0)
        {
            _wonderPickLabel.text = "（无奇观表）";
            return;
        }
        var e = WonderCodex.Entries[one - 1];
        string zone = ZoneNameOf(e.ZoneIndex);
        string form = string.IsNullOrEmpty(e.UnlocksForm) ? "无解锁" : ("解锁 " + e.UnlocksForm);
        bool seen = WonderCodexProgress.IsDiscovered(e.Id);
        int count = WonderCodexProgress.CountOf(e.Id);
        _wonderPickLabel.text =
            "#" + one.ToString("00") + "  L" + e.Level + "  " + e.Title + "\n" +
            zone + " · " + form + (seen ? (" · 遇见×" + count) : " · 未见");
    }

    void DebugLogWonderCatalog()
    {
        SleepBugAudio.I?.Ui();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("[调试] 本版奇观序号表（共 " + WonderCount + "）");
        sb.Append(BuildWonderCatalogText(ReadWonderOneBased()));
        Debug.Log(sb.ToString());
    }

    static string ZoneNameOf(int zoneIndex)
    {
        var zones = DepthZoneSystem.Zones;
        if (zoneIndex < 0 || zoneIndex >= zones.Length) return "带" + zoneIndex;
        return zones[zoneIndex].Name ?? ("带" + zoneIndex);
    }

    static string BuildWonderCatalogText(int highlightOne)
    {
        var entries = WonderCodex.Entries;
        if (entries == null || entries.Length == 0) return "（空）";
        var sb = new System.Text.StringBuilder(entries.Length * 40);
        for (int i = 0; i < entries.Length; i++)
        {
            var e = entries[i];
            int one = i + 1;
            string mark = one == highlightOne ? "►" : " ";
            string unlock = string.IsNullOrEmpty(e.UnlocksForm) ? "" : (" →" + e.UnlocksForm);
            sb.Append(mark)
              .Append(one.ToString("00"))
              .Append(" L").Append(e.Level)
              .Append(' ')
              .Append(ZoneNameOf(e.ZoneIndex))
              .Append(' ')
              .Append(e.Title)
              .Append(unlock);
            if (i < entries.Length - 1) sb.Append('\n');
        }
        return sb.ToString();
    }

    void DebugUnlockWonderSelected()
    {
        int one = ReadWonderOneBased();
        if (one <= 0) return;
        if (_wonderIndexField != null)
            _wonderIndexField.text = one.ToString(CultureInfo.InvariantCulture);
        DebugUnlockWonderAt(one - 1, playToast: true);
        DebugShowWonderSilhouette(one - 1);
        RefreshWonderPickLabel();
    }

    void DebugUnlockAllWonders()
    {
        int n = WonderCount;
        if (n <= 0) return;
        SleepBugAudio.I?.Ui();
        for (int i = 0; i < n; i++)
            DebugUnlockWonderAt(i, playToast: false);
        // 只播最后一条 toast，并刷出末条剪影预览
        var last = WonderCodex.Entries[n - 1];
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayEntry(SurfaceWonderCatalog.ForWonder("全部解锁", "已标记 " + n + " 个深度奇观"));
        DebugShowWonderSilhouette(n - 1);
        RefreshWonderPickLabel();
        Debug.Log("调试解锁全部奇观 ×" + n + "，末条 " + last.Id);
    }

    /// <summary>标记遇见；L5 解锁形态；可选播 toast（对齐 WonderDirector.GrantAndToast）。</summary>
    void DebugUnlockWonderAt(int index0, bool playToast)
    {
        var entries = WonderCodex.Entries;
        if (entries == null || index0 < 0 || index0 >= entries.Length) return;
        var e = entries[index0];
        float depth = _drift != null ? _drift.Depth : 0f;
        WonderCodexProgress.MarkSeen(e.Id, depth);

        if (playToast && SurfaceWonder.I != null)
        {
            var narrative = SurfaceWonderCatalog.ForWonder(e.Title, e.Desc);
            if (!string.IsNullOrEmpty(e.UnlocksForm) && !MorphShop.IsUnlocked(e.UnlocksForm))
            {
                narrative.UnlockFormId = e.UnlocksForm;
                var form = MorphShop.Find(e.UnlocksForm);
                var hint = SurfaceWonderCatalog.ForWonderUnlock(e.Title, form.Name);
                SurfaceWonder.I.PlayEntry(narrative);
                SurfaceWonder.I.PlayEntry(hint);
            }
            else
            {
                // 已解锁形态时仍写图鉴，并补一次 Unlock（幂等）
                if (!string.IsNullOrEmpty(e.UnlocksForm))
                    MorphShop.Unlock(e.UnlocksForm);
                SurfaceWonder.I.PlayEntry(narrative);
            }
        }
        else if (!string.IsNullOrEmpty(e.UnlocksForm))
        {
            MorphShop.Unlock(e.UnlocksForm);
        }

        SleepBugSave.I?.Flush("debug-wonder");
        if (playToast)
        {
            SleepBugAudio.I?.Ui();
            Debug.Log("调试解锁奇观 #" + (index0 + 1) + " " + e.Id + " " + e.Title);
        }
    }

    /// <summary>角色下方立刻渐现剪影预览（不走弹窗）。</summary>
    void DebugShowWonderSilhouette(int index0)
    {
        var entries = WonderCodex.Entries;
        if (entries == null || index0 < 0 || index0 >= entries.Length) return;
        Transform follow = null;
        var jelly = FindObjectOfType<JellyViewController>();
        if (jelly != null && jelly.Jelly != null) follow = jelly.Jelly;
        if (follow == null && _drift != null) follow = _drift.transform;
        if (follow == null) return;
        WonderSilhouetteField.CreatePreview(follow, entries[index0]);
    }

    /// <summary>正式流程：先弹窗，再在角色下方渐现剪影。</summary>
    void DebugSpawnWonderSelected()
    {
        int one = ReadWonderOneBased();
        if (one <= 0) return;
        var e = WonderCodex.Entries[one - 1];
        if (WonderDirector.I != null)
        {
            WonderDirector.I.DebugForceEncounter(e);
        }
        else
        {
            // 无导演时降级：弹窗 + 下方预览
            DebugUnlockWonderAt(one - 1, playToast: true);
            DebugShowWonderSilhouette(one - 1);
        }
        SleepBugAudio.I?.Ui();
        RefreshWonderPickLabel();
        Debug.Log("调试触发奇观流程 #" + one + " " + e.Id + "（弹窗→下方渐现）");
    }

    void EnsureTrash()
    {
        if (_trash == null) _trash = FindObjectOfType<TrashSpawner>();
    }

    void EnsureXia()
    {
        if (_xia == null) _xia = FindObjectOfType<XiaSwimmerField>();
    }

    void EnsureTrialBubble()
    {
        if (_trialBubble == null) _trialBubble = FindObjectOfType<TrialBubbleSpawner>();
    }

    void EnsureRewardBox()
    {
        if (_rewardBox == null) _rewardBox = FindObjectOfType<RewardBoxSpawner>();
    }

    // ——— UI 小工厂 ———
    static Text MakeLabel(Transform parent, string name, int size, TextAnchor align, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var t = go.AddComponent<Text>();
        t.font = DebugFont();
        t.fontSize = size;
        t.alignment = align;
        t.color = new Color(0.85f, 0.93f, 1f, 1f);
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.12f, 0.35f, 0.48f, 0.95f);
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.pressedColor = new Color(0.2f, 0.55f, 0.7f, 1f);
        btn.colors = colors;

        var txGo = new GameObject("Text");
        txGo.transform.SetParent(go.transform, false);
        var trt = txGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        var t = txGo.AddComponent<Text>();
        t.font = DebugFont();
        t.fontSize = 16;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.text = label;
        t.raycastTarget = false;
        return btn;
    }

    /// <summary>
    /// 表情池预览格：浅灰白底 + 48×48 图标（保纵横比）+ 12 号编号。
    /// 与 JellyViewController.PickAlertSprite 同口径用 Resources.Load&lt;Sprite&gt;；
    /// 缺图时底色转灰、文字标「缺失」，不抛异常。返回是否命中。
    /// </summary>
    static bool MakeAlertThumb(Transform parent, string path, int index, Vector2 pos, Vector2 cell)
    {
        var go = new GameObject("AlertThumb_" + index.ToString("00", CultureInfo.InvariantCulture));
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = cell;
        var bg = go.AddComponent<Image>();
        bg.type = Image.Type.Simple;
        bg.raycastTarget = false;

        var iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(go.transform, false);
        var irt = iconGo.AddComponent<RectTransform>();
        irt.anchorMin = new Vector2(0.5f, 1f);
        irt.anchorMax = new Vector2(0.5f, 1f);
        irt.pivot = new Vector2(0.5f, 1f);
        irt.anchoredPosition = new Vector2(0f, -2f);
        irt.sizeDelta = new Vector2(48f, 48f);
        var icon = iconGo.AddComponent<Image>();
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        var cap = MakeLabel(go.transform, "No", 12, TextAnchor.MiddleCenter,
            new Vector2(0f, -52f), new Vector2(cell.x, 14f));
        cap.raycastTarget = false;

        var sprite = Resources.Load<Sprite>(path);
        if (sprite != null)
        {
            icon.sprite = sprite;
            bg.color = new Color(0.88f, 0.90f, 0.92f, 1f);
            cap.text = index.ToString("00", CultureInfo.InvariantCulture);
            cap.color = new Color(0.15f, 0.2f, 0.25f, 1f);
            return true;
        }

        bg.color = new Color(0.5f, 0.5f, 0.5f, 1f);
        cap.text = "缺失";
        cap.color = Color.white;
        Debug.LogWarning("反应表情池缺图：" + path);
        return false;
    }

    static InputField MakeInput(Transform parent, Vector2 pos, Vector2 size, string initial)
    {
        var go = new GameObject("Input");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.06f, 0.14f, 0.2f, 1f);

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var trt = textGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(6f, 2f);
        trt.offsetMax = new Vector2(-6f, -2f);
        var t = textGo.AddComponent<Text>();
        t.font = DebugFont();
        t.fontSize = 16;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.supportRichText = false;

        var input = go.AddComponent<InputField>();
        input.textComponent = t;
        input.text = initial ?? "";
        input.caretColor = Color.white;
        input.selectionColor = new Color(0.3f, 0.6f, 0.8f, 0.5f);
        return input;
    }

    static Slider MakeSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("RoseSlider");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var bg = new GameObject("Background");
        bg.transform.SetParent(go.transform, false);
        var bgr = bg.AddComponent<RectTransform>();
        bgr.anchorMin = new Vector2(0f, 0.25f);
        bgr.anchorMax = new Vector2(1f, 0.75f);
        bgr.offsetMin = Vector2.zero;
        bgr.offsetMax = Vector2.zero;
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.16f, 0.22f, 1f);

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(go.transform, false);
        var far = fillArea.AddComponent<RectTransform>();
        far.anchorMin = new Vector2(0f, 0.25f);
        far.anchorMax = new Vector2(1f, 0.75f);
        far.offsetMin = new Vector2(5f, 0f);
        far.offsetMax = new Vector2(-5f, 0f);

        var fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        var fr = fill.AddComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        var fImg = fill.AddComponent<Image>();
        fImg.color = new Color(0.3f, 0.75f, 0.9f, 1f);

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(go.transform, false);
        var har = handleArea.AddComponent<RectTransform>();
        har.anchorMin = Vector2.zero;
        har.anchorMax = Vector2.one;
        har.offsetMin = new Vector2(10f, 0f);
        har.offsetMax = new Vector2(-10f, 0f);

        var handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        var hr = handle.AddComponent<RectTransform>();
        hr.sizeDelta = new Vector2(20f, 20f);
        var hImg = handle.AddComponent<Image>();
        hImg.color = Color.white;

        var slider = go.AddComponent<Slider>();
        slider.fillRect = fr;
        slider.handleRect = hr;
        slider.targetGraphic = hImg;
        slider.direction = Slider.Direction.LeftToRight;
        UiGlowBar.ApplyToSlider(slider);
        return slider;
    }

    static void AddTrigger(EventTrigger et, EventTriggerType type, System.Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        et.triggers.Add(entry);
    }

    static Font _font;

    /// <summary>
    /// 调试 HUD 字体：直接复用 UI 字库（Noto Sans SC / SIL OFL 1.1）。
    /// 原本这里引用 SimHei / Microsoft YaHei / PingFang SC，已删除 —— 动态字体会被
    /// Unity 内嵌进包（WebGL 平台强制内嵌），等于分发方正/Apple 的版权字体。
    /// </summary>
    static Font DebugFont()
    {
        if (_font != null) return _font;
        _font = DepthHUD.UiFont;
        if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return _font;
    }
}
