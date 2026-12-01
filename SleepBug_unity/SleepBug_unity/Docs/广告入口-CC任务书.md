# 潮涌井：广告入口（体力恢复 + 结算双倍）— CC 任务书

日期：2026-12-01
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
执行模型：deepseek-flash

**只允许改这 5 个代码文件（不许动 Prefab / 场景 / 材质 / 其它脚本 / 文档）：**

1. `Assets\Scripts\View\UiSlices.cs`
2. `Assets\Scripts\View\TideWellContentView.cs`
3. `Assets\Scripts\View\TideCurtainPanel.cs`
4. `Assets\Scripts\View\TideSettleHudView.cs`
5. `Assets\Scripts\View\TideWellPreview.cs`

资源已由主 Agent 放好，**不要修改**：
- `Assets\Resources\UI\S_IconAd.png`（120×120 纯白占位，待美术替换）
- `Assets\Resources\UI\S_IconAd.png.meta`（已按 S_IconVideo 同款配置成 Sprite / ppu 100 / Clamp / mipmap off）

---

## 一、需求（用户原话要点）

看广告的地方共两个：

**A. 恢复体力（潮涌井开始界面 / 门帘）**
1. 在「体力 3/3」数值后面加一个广告图标，**视觉尺寸 120×120**（1080×1920 实机视图口径 → 参考分辨率约 83px → 设计稿 `UiSlices.D(43f)`，下文统一用这个换算）。
2. 点图标 → 弹确认窗：问是否看广告获得 1 点体力；下面是「取消 / 确定」两个纯文字按钮（带下划线），样式沿用现有弹窗（退出确认 / 技能升级确认同一套文字按钮风格）。
3. 弹窗全屏遮罩：**纯黑 + 85% 不透明度** `new Color(0f, 0f, 0f, 0.85f)`，把其它 UI 全部挡住（遮罩本身可点，点遮罩 = 取消）。
4. 原来是「点体力下方倒计时就是看广告」，现在入口改成这个图标；倒计时变成纯文本，不再可点。

**B. 结算双倍**
1. 结算页的「双倍获得」这一项要带上同一个广告图标（图标就放在该按钮文字左侧，整颗按钮都可点）。
2. 点它 → **不再弹确认窗，直接播广告**（当前仍是 stub，直接走发放逻辑，留 TODO）。
3. 看完广告回到结算页，分数要有一个**翻转动画**（纵向压扁 → 换数字 → 弹回），从原值翻成双倍。
4. 动画结束后玩家再点「确定」才离开结算（现在双倍会立刻离场，必须改掉）。

---

## 二、`UiSlices.cs`

在资源名常量区（`IconVideo` 附近）加一行：

```csharp
public const string IconAd = "S_IconAd";   // 120×120 广告入口图标（白色占位，待替换）
```

---

## 三、`TideWellContentView.cs`

加一个字段（供运行时补节点用，Prefab 里没有也不报错）：

```csharp
public RectTransform adIcon;
```

---

## 四、`TideCurtainPanel.cs`

### 4.1 新增图标节点（Prefab 与代码两条路径都要有）

新增方法 `EnsureAdIcon(TideWellContentView c)`，在 `WireContent(c)` 里、`EnsureRegenAndStaminaHit(c)` 之后调用：

- 先在 `c.staminaText.transform.parent` 下找名为 `AdIcon` 的子节点；找不到就新建：
  ```csharp
  var img = UiSlices.NewImage(parent, "AdIcon", UiSlices.IconAd, false);
  img.color = Color.white;
  img.preserveAspect = true;
  img.raycastTarget = true;
  var rt = img.rectTransform;
  rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
  rt.pivot = new Vector2(0.5f, 0.5f);
  rt.sizeDelta = UiSlices.Ds(43f, 43f);   // ≈83 参考像素 ≈ 120 实机像素
  ```
- 位置：紧贴体力文字右侧、与文字行垂直居中。用真实文字宽度算，不要写死：
  ```csharp
  Canvas.ForceUpdateCanvases();
  var stamRt = c.staminaText.rectTransform;
  float iconH = UiSlices.Ds(43f, 43f).y;
  float x = stamRt.anchoredPosition.x + c.staminaText.preferredWidth * 0.5f
          + UiSlices.D(4f) + UiSlices.D(43f) * 0.5f;
  float y = stamRt.anchoredPosition.y - UiSlices.D(14f) + iconH * 0.5f;  // 行高 28 居中
  rt.anchoredPosition = new Vector2(x, y);
  ```
  若与 `Regen` 文案重叠，把 Regen 及其下方的 Hint 整体下移 `UiSlices.D(8f)` 即可（只允许这一处微调）。
- 给节点加 `Button`（`transition = None`，`targetGraphic = img`），`onClick` 清空后绑定 `ShowAdConfirm`，并 `SetAsLastSibling()`。
- 结果存回 `c.adIcon = rt;`

图标显隐/状态：`RefreshLabels()` 里
```csharp
if (_content.adIcon != null)
{
    var img = _content.adIcon.GetComponent<Image>();
    bool full = s >= SleepBugSave.TideStaminaMax;
    img.color = full ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
}
```

### 4.2 确认弹窗

新增 `ShowAdConfirm()`：

- 已有一层就直接复用，没有就建。父节点：`UiModalHost.Shell != null && UiModalHost.Shell.canvas != null ? UiModalHost.Shell.canvas.transform : _content.transform`，命名 `AdConfirmOverlay`，`SetAsLastSibling()`，铺满父级（anchorMin 0 / anchorMax 1 / offset 0）。
- 结构：
  1. `Dim`：`Image`（`UiSlices.White()`），`color = new Color(0f,0f,0f,0.85f)`，`raycastTarget = true`，加 `Button`（`transition None`）→ 点 = 取消。
  2. `Msg`：两行文案 `"想通过看广告\n获得 1 点体力吗？"`，居中，字号 26，颜色 `new Color(0.91f,0.957f,1f,0.95f)`，尺寸约 `(560, 100)`，中心往上偏 `UiSlices.D(30f)`。
  3. `Sub`：`"看一次广告恢复 1 点体力"`，字号 16，颜色 `(0.72f,0.86f,0.94f,0.6f)`，放在 Msg 下方。
  4. `Cancel` / `Confirm`：纯文字按钮（透明 Image 热区 200×72 + 文字 + `UiOpenStyle.AddOrnDepthUnderline`），位置 `(-UiSlices.D(88f), -UiSlices.D(60f))` / `(+UiSlices.D(88f), -UiSlices.D(60f))`；取消用次级色 `(0.72f,0.86f,0.94f,0.88f)`，确定用主色 `(0.91f,0.957f,1f,0.95f)`，字号 20。
- 交互：
  - 取消：`SleepBugAudio.I?.Ui();` + 销毁/隐藏弹窗。
  - 确定：`SleepBugAudio.I?.Ui();` 先关弹窗，再
    ```csharp
    // TODO: 接激励视频；当前 stub 直接发放
    Debug.Log("[TideCurtain] 播放激励视频（stub）：恢复 1 点体力");
    if (save.TryGrantTideStaminaFromVideo()) { SetStickyHint("看广告恢复了 1 点体力。", 2.5f); RefreshLabels(); }
    else SetStickyHint("体力已满。", 2.5f);
    ```
  - 体力已满时点图标：不弹窗，直接 `SetStickyHint("体力已满。", 2.5f)`。
- 生命周期：`OnHidden` 里销毁/隐藏该弹窗，避免跨页面残留；`Open()` 时若已存在先销毁重建。

### 4.3 倒计时改成纯文本（删掉旧的隐藏入口）

- 删除 `WireRegenVideo(c)` 方法及 `WireContent` 里对它的调用；
- `EnsureRegenAndStaminaHit` 里保持 `c.regenText.raycastTarget = false`（可点与否由图标接管）；
- 删除 `OnStaminaClicked()`、字段 `_videoConfirmArmed`，以及 `OnShown/OnHidden/RefreshLabels` 里所有 `_videoConfirmArmed` 相关行；
- `RefreshLabels` 里删掉 `_content.staminaButton.interactable` 那段（`staminaButton` 字段保留不动，值为 null）。

### 4.4 文案

`TryEnterPlay()` 里体力不足的提示改为：

```csharp
SetStickyHint("体力不足。点体力旁的广告图标恢复。", 3f);
```

---

## 五、`TideSettleHudView.cs`

1. 加字段：`public Image adIcon;`
2. `MakeOpenBtn` 生成的 Double 按钮：宽 `340 → 420`，位置 `(180f,-280f) → (200f,-280f)`，文案 `"双倍获得" → "看广告双倍"`，字号 `64 → 52`。
3. 在 Double 按钮内部加图标：
   ```csharp
   var icon = UiSlices.NewImage(btnRt, "AdIcon", UiSlices.IconAd, false);
   icon.color = Color.white;
   icon.preserveAspect = true;
   icon.raycastTarget = false;
   var irt = icon.rectTransform;
   irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
   irt.pivot = new Vector2(0f, 0.5f);
   irt.anchoredPosition = new Vector2(16f, 0f);
   irt.sizeDelta = new Vector2(84f, 84f);   // ≈120 实机像素
   ```
4. 文字块右移让开图标：`lrt.offsetMin = new Vector2(100f, 14f); lrt.offsetMax = new Vector2(-10f, 0f);` 对齐 `MiddleCenter`；下划线宽度改 `size.x * 0.60f`。
5. `view.adIcon = icon;`

---

## 六、`TideWellPreview.cs`

### 6.1 运行时补图标（旧 Prefab 没有该节点也能用）

新增 `EnsureSettleAdIcon(TideSettleHudView hud)`，在 `ApplySettleHudLayout(hud)` 开头调用：

- 若 `hud.doubleButton` 下没有 `AdIcon`，按第五节第 3 条同样参数新建；
- 同时把 Double 按钮尺寸改成 `420×120`、位置 `(200f,-280f)`，文字 `offsetMin.x = 100f`、`offsetMax.x = -10f`，字号 52，按钮宽 420；
- 文案设为 `"看广告双倍"`。

### 6.2 `ShowSettlePanel()` 重置

- `_settleHud.doubleLabel.text = "看广告双倍";`（原来写死「双倍获得」）
- 图标透明度恢复 `1.0`，`_settleDoubleBtn.interactable = _settleBaseScore > 0;`
- `_adPlaying = false;`

### 6.3 `OnSettleDouble()` 重写（**不要立刻离场**）

```csharp
void OnSettleDouble()
{
    if (_leaving || _settleDoubled || _adPlaying || _settleBaseScore <= 0) return;
    _adPlaying = true;
    EnsureAudio()?.Ui();
    if (_settleDoubleBtn != null) _settleDoubleBtn.interactable = false;
    if (_settleHud != null && _settleHud.confirmButton != null)
        _settleHud.confirmButton.interactable = false;   // 翻转动画期间锁「确定」

    // TODO: 接激励视频；当前 stub 直接发放
    Debug.Log("[TideSettle] 播放激励视频（stub）：本局双倍");
    GrantSettleBonus(_settleBaseScore);

    _settleDoubled = true;
    _score = _settleBaseScore * 2;
    if (_settleHud != null && _settleHud.doubleLabel != null)
        _settleHud.doubleLabel.text = "已双倍";
    if (_settleHud != null && _settleHud.adIcon != null)
        _settleHud.adIcon.color = new Color(1f, 1f, 1f, 0.4f);
    RefreshSideHud();
    _flipCo = StartCoroutine(CoFlipSettleScore(_settleBaseScore, _score, 0.55f));
}
```

### 6.4 翻转动画

新增字段 `Coroutine _flipCo;`、`bool _adPlaying;`（在清空字段处一并复位）。

```csharp
IEnumerator CoFlipSettleScore(int from, int to, float dur)
{
    if (_settleScore == null) { if (_settleHud?.confirmButton != null) _settleHud.confirmButton.interactable = true; _adPlaying = false; yield break; }
    var rt = _settleScore.rectTransform;
    var baseCol = _settleScore.color;
    float half = Mathf.Max(0.08f, dur * 0.5f);
    _settleScore.text = from.ToString();

    // 前半：数字不动，纵向压扁到 0.04
    float t = 0f;
    while (t < half)
    {
        t += Time.unscaledDeltaTime;
        float u = Mathf.Clamp01(t / half);
        rt.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.04f, u), 1f);
        yield return null;
    }

    // 中点：换成双倍值 + 亮一下
    _settleScore.text = to.ToString();
    _settleScore.color = Color.white;

    // 后半：弹回 1，末段轻微过冲 1.06 → 1
    t = 0f;
    while (t < half)
    {
        t += Time.unscaledDeltaTime;
        float u = Mathf.Clamp01(t / half);
        float sy = u < 0.7f ? Mathf.Lerp(0.04f, 1f, u / 0.7f) : Mathf.Lerp(1f, 1.06f, (u - 0.7f) / 0.3f);
        rt.localScale = new Vector3(1f, sy, 1f);
        _settleScore.color = Color.Lerp(Color.white, baseCol, u);
        yield return null;
    }

    rt.localScale = Vector3.one;
    _settleScore.text = to.ToString();
    _settleScore.color = baseCol;
    if (_settleHud != null && _settleHud.confirmButton != null)
        _settleHud.confirmButton.interactable = true;
    _flipCo = null;
    _adPlaying = false;
}
```

### 6.5 清场

`HideSettlePanel()` 里：`if (_flipCo != null) { StopCoroutine(_flipCo); _flipCo = null; }`，并把 `_settleScore.localScale` 复位 `Vector3.one`、`_adPlaying = false`。`OnSettleConfirm` 不变（动画结束才允许点确定）。

---

## 七、硬约束

1. 不许改 Prefab、场景、材质、贴图、资源导入设置、其它脚本、文档。
2. 不许改结算页已有排版锚点（除本任务书写明的 Double 按钮宽度/位置/文字偏移）。
3. 不许改激励视频以外的发放逻辑（`GrantSettleBonus`、`TryGrantTideStaminaFromVideo` 保持）。
4. 数值一律走 `UiSlices.D/Ds` 或上述参考像素，不许再引入第 4 套换算。
5. 改完自查：全仓无 `WireRegenVideo`、`OnStaminaClicked`、`_videoConfirmArmed` 残留引用；`S_IconAd` 只在 `UiSlices` 常量、`TideCurtainPanel`、`TideSettleHudView`、`TideWellPreview` 出现。

## 八、验收（你交付时逐条说明）

1. Unity 编译 0 error（贴编译结果）。
2. 门帘页：图标在「体力 x/3」右侧、不压字；点图标弹确认窗（黑 85% 遮罩 + 取消/确定文字按钮）；取消可关；确定后体力 +1、提示「看广告恢复了 1 点体力。」。
3. 倒计时已不可点；旧的双击确认逻辑已删干净。
4. 结算页：Double 按钮内左侧有图标、文字「看广告双倍」；点按钮直接走发放、不离场、分数由原值翻成双倍（有压扁→换数→弹回）；「确定」在动画结束后才可点，点了才回门帘。
5. 控制台 error 0。
6. 截图（1080×1920）存到 `I:\NewWork2026\SleepBug\_shots\`：`ad_icon_curtain.png`（门帘带图标）、`ad_confirm_dialog.png`（确认窗打开）、`ad_settle_icon.png`（结算带图标）、`ad_settle_doubled.png`（翻转完成后的双倍数字）。
