# CC 任务 · 图鉴试用横幅 / 潮涌井体力广告入口：去图标与底板，改纯文字按钮

- 日期：2026-12-07
- 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 目标：两处「看广告」入口改成纯文字，不带底板、不带广告图标，点击热区保留。
- 说明：两处 UI 均为运行时用 C# 构建，`Assets` 下**没有** `TrialBanner` / `AdIcon` / `StaminaHit` 的 prefab 节点，只改 C# 即生效，**不要**新建或修改 prefab。

## 一、设计稿基准（已与用户确认）

1. 图鉴页（随机体验试用）：
   - 第一行：`随机体验一只生物 · 30 分钟`，13 号，常规字重，颜色 `(0.81, 0.88, 0.93, 0.95)`。
   - 第二行：`（看广告获得试用）`，15 号，粗体，纯白。
   - 无底板、无图标，两行居中。
2. 潮涌井（体力）：
   - `体力 1/3` 右侧的小广告图标删除。
   - 在 `恢复 1:45:27` 下方新增一行：`（看广告恢复1点体力）`，13 号，粗体，纯白，居中，可点。
   - 原 `白天潮涌已开`（Hint）整行下移，不许与新增行重叠。

## 二、改动清单（只允许改这 3 个文件）

### 文件 1：`Assets/Scripts/View/MorphShopContentView.cs`

现有字段保留不动，新增一行（放在 `trialText` 之后）：

```csharp
    /// <summary>试用横幅第二行（看广告获得试用），15 号粗体纯白。</summary>
    public Text trialSubLabel;
```

同时把 `trialIcon`、`trialButtonLabel` 的注释标注为「已停用，保留字段仅为兼容」，不删字段。

### 文件 2：`Assets/Scripts/View/MorphShopPanel.cs`

#### 2.1 重写 `EnsureTrialBanner`（当前在 819–909 行，整段替换）

要求：
- 节点名仍为 `TrialBanner`，尺寸仍 `sizeDelta = (-D(8), D(52))`，`anchoredPosition = (0, -D(36))`，锚点 `(0,1)-(1,1)` 不变 —— 列表 offset 依赖该结构，`TrialListTop => -UiSlices.D(92f)` **不改**。
- 底板 Image：`raycastTarget = false`，颜色 alpha 改 `0f`（透明，但保留节点避免布局变化）。
- 删除 `Icon` 子节点与 `TrialBtn` 子节点（连同其 `AdIcon`、`T` 标签）整块创建代码。
- 新增 `Hit` 子节点承接点击：`UiSlices.Anchor(hitRt, (0.5,0.5), (0.5,0.5), (0.5,0.5), Vector2.zero, UiSlices.Ds(240f, 52f))`；`Image.sprite = UiSlices.White()`，`color = new Color(1,1,1,0f)`，`raycastTarget = true`；`Button.transition = Selectable.Transition.None`，`targetGraphic = 该 Image`，`onClick` 仍调用 `_instance.OnTrialButton()`；`view.trialButton = 该 Button`。
- 两行文字都用既有的 `MakeLabel(...)`：
  - 第一行节点名 `Text`，`MakeLabel(rt, "Text", "", 13, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(0.5f,1f), Vector2.zero, Vector2.zero)`，之后把 `rectTransform` 改为 `anchorMin = anchorMax = new Vector2(0.5f, 1f)`、`pivot = (0.5f,1f)`、`sizeDelta = UiSlices.Ds(320f, 22f)`、`anchoredPosition = new Vector2(0f, -UiSlices.D(4f))`；颜色 `(0.81,0.88,0.93,0.95)`。
  - 第二行节点名 `Sub`，`MakeLabel(rt, "Sub", "（看广告获得试用）", 15, FontStyle.Bold, TextAnchor.MiddleCenter, ...)`，同样 `anchorMin = anchorMax = (0.5,1)`、`pivot = (0.5,1)`、`sizeDelta = UiSlices.Ds(320f, 24f)`、`anchoredPosition = new Vector2(0f, -UiSlices.D(26f))`；颜色 `Color.white`；赋给 `view.trialSubLabel`。
- 末尾 `view.trialIcon = null; view.trialButtonLabel = null;`。

#### 2.2 改 `RefreshTrialBanner`（911 行起）

- 试用中：`trialText` = 形态名 + `" · 试用剩余 "` + 剩余时间（沿用现有写法）；`trialSubLabel.text = "（试用中）"`；`trialButton.interactable = false`。
- 非试用：`trialText.text = "随机体验一只生物 · 30 分钟"`；`trialSubLabel.text = "（看广告获得试用）"`；`trialButton.interactable = true`。
- 删掉对 `trialIcon`、`trialButtonLabel` 的赋值与 `SetActive` 调用（这两个字段现在恒为 null；如别处有引用请一并清掉，但不要改动其它逻辑）。

### 文件 3：`Assets/Scripts/View/TideCurtainPanel.cs`

#### 3.1 `TideWellContentView.cs` 增字段（同属本任务）

```csharp
    /// <summary>（看广告恢复1点体力）文字按钮，13 号粗体纯白。</summary>
    public Text adHint;
    /// <summary>adHint 的透明点击热区。</summary>
    public Button adHintButton;
```

并把 `adIcon` 字段注释改为「已停用（旧广告图标），保留字段仅为兼容」。

#### 3.2 `CreateContent`（约 179–190 行）

在 `regen` 创建之后、`y -= UiSlices.D(26f);` 之前插入：

```csharp
        var adHint = MakeLabel(rt, "AdHint", "（看广告恢复1点体力）",
            13, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 24f));
        adHint.color = Color.white;
        adHint.raycastTarget = false;
        y -= UiSlices.D(26f);
```

即：`regen` → 26 → `AdHint` → 26 → `Hint`（Hint 及以下整体下移 26，符合设计稿）。原 `y -= UiSlices.D(26f)` 保留在下移之后再进 Hint。

在 `view` 赋值区补 `view.adHint = adHint;`、`view.adHintButton = null;`。

#### 3.3 把 `EnsureAdIcon` 整段替换为 `EnsureAdHint`

```csharp
    /// <summary>「（看广告恢复1点体力）」文字按钮：无图标、无底板，只在文字上压一层透明热区。</summary>
    static void EnsureAdHint(TideWellContentView c)
    {
        if (c == null || c.staminaText == null) return;
        var parent = c.staminaText.transform.parent as RectTransform;
        if (parent == null) return;

        // 旧版运行时补的广告图标：隐藏，不再参与布局与点击
        var legacy = parent.Find("AdIcon");
        if (legacy != null) legacy.gameObject.SetActive(false);

        if (c.adHint == null)
        {
            var existing = parent.Find("AdHint");
            if (existing != null) c.adHint = existing.GetComponent<Text>();
        }
        if (c.adHint == null)
        {
            float y = c.regenText != null
                ? c.regenText.rectTransform.anchoredPosition.y - UiSlices.D(26f)
                : c.staminaText.rectTransform.anchoredPosition.y - UiSlices.D(54f);
            c.adHint = MakeLabel(parent, "AdHint", "（看广告恢复1点体力）",
                13, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 24f));
            c.adHint.color = Color.white;
        }
        c.adHint.raycastTarget = false;

        var hit = c.adHint.transform.Find("Hit") as RectTransform;
        if (hit == null)
        {
            var go = new GameObject("Hit");
            go.transform.SetParent(c.adHint.transform, false);
            hit = go.AddComponent<RectTransform>();
            hit.anchorMin = hit.anchorMax = new Vector2(0.5f, 0.5f);
            hit.pivot = new Vector2(0.5f, 0.5f);
            hit.anchoredPosition = Vector2.zero;
            hit.sizeDelta = UiSlices.Ds(240f, 44f);
            var img = go.AddComponent<Image>();
            img.sprite = UiSlices.White();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;
            var b = go.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            var inst = c.GetComponentInParent<TideCurtainPanel>();
            b.onClick.AddListener(() => { if (inst != null) inst.ShowAdConfirm(); });
        }
        c.adHintButton = c.adHint.GetComponentInChildren<Button>(true);
    }
```

注意：`ShowAdConfirm()` 是私有实例方法，若 `EnsureAdHint` 为 static，用上面的实例查找方式；若你改为实例方法则直接 `b.onClick.AddListener(ShowAdConfirm);`，二者取其一，保持原有调用风格。

同时把 `EnsureHint` 里旧 Prefab 的兜底 y 改为：

```csharp
        float y = c.adHint != null
            ? c.adHint.rectTransform.anchoredPosition.y - UiSlices.D(30f)
            : (c.regenText != null
                ? c.regenText.rectTransform.anchoredPosition.y - UiSlices.D(56f)
                : c.staminaText.rectTransform.anchoredPosition.y - UiSlices.D(84f));
```

#### 3.4 `WireContent`

`EnsureAdIcon(c);` 改为 `EnsureAdHint(c);`（若已有 `EnsureHint(c);` 在其后，保持不变）。

#### 3.5 `RefreshLabels`（684–692 行）

把 `adIcon` 的淡出逻辑换成文字淡化 + 置灰按钮：

```csharp
        if (_content.adHint != null)
        {
            bool full = s >= SleepBugSave.TideStaminaMax;
            _content.adHint.color = full ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            if (_content.adHintButton != null) _content.adHintButton.interactable = !full;
        }
```

#### 3.6 文案同步

约 635 行：`"体力不足。点体力旁的广告图标恢复。"` → `"体力不足。点下方「看广告恢复1点体力」恢复。"`

其余「看广告恢复了 1 点体力。」为 toast，保留原词不改。

## 三、验收（必须全部做到）

1. 编译通过：Unity 编辑器自动重编译后，Console 0 条 `error CS`；不得新增 warning CS。
2. 不得新增/删除 prefab、贴图、meta；不得改 `UiSlices.cs`；不得动 `TrialListTop` 数值。
3. 在 `I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\17-工程工作记录.md` 末尾追加一条记录，沿用文件里既有的小节格式：
   - 标题：`### 2026-12-07（CC，图鉴试用横幅与潮涌井体力广告入口改纯文字按钮）`
   - 子标题一行 `#### ...`
   - `- 涉及文件（改）：...`
   - `- 要点：...`（写清两处的位置数值、字号、颜色、热区尺寸、Hint 下移量）
   - `- 验证状态：...`（编译结果、0 error、未进 Play、未截图、未提交 git）
4. **不要**进 Play 模式，**不要**截图，**不要** git commit/push。

## 四、禁止项

- 不要保留任何「底板 / 胶囊底 / 按钮底图」视觉；两处都必须是纯文字（热区透明）。
- 不要保留广告小图标（图鉴侧 `AdIcon`、潮涌井侧 `AdIcon` 都不许再显示）。
- 不要改文案措辞（除 3.6 指定的一处指代修正）。
- 不要重排 `体力 / 恢复 / 白天潮涌已开 / 开始游戏` 的其它间距，只允许为新增行腾出的那一次下移。
