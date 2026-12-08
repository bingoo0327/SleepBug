# CC 任务：主界面底栏三按钮 · 点击音 + 图标放大回弹动画

日期：2026-12-07
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这两个**）：

- `Assets\Scripts\View\DepthHUD.cs`
- `Assets\Scripts\Core\SleepBugAudio.cs`

---

## 一、背景（已核实）

主界面 HUD（`DepthHUD`）底栏三个功能按钮：

| 按钮 | 字段 | 图标引用 | 点击打开 |
|---|---|---|---|
| 左 · 潮涌井四瓣 | `_tideBtn` | `view.tideIcon` | `TideCurtainPanel.Open()` |
| 中 · 水滴 → 形态商城 | `_dropBtn` | `view.dropIconRect`（挂 `DropIconAnim`） | `MorphShopPanel.Open()` |
| 右 · 设置齿轮 | `_gearBtn` | `view.gearIcon` | `SettingsPanel.Open()` |

现状：
- 三按钮点击都调 `SleepBugAudio.I?.Ui()`，而 `Ui()` 底层播的是水滴音 `sb_water_drop`（0.30 音量）；项目另有专门 UI 点击音素材 `sb_ui_tap.wav`，已加载到 `SleepBugAudio._ui` 字段（`Init` L97），但当前没被按钮点击使用。
- 按钮 `transition = None`，点击无任何缩放/反馈动画。

## 二、改动内容

### 1. 音频类新增专门按钮点击音方法（`SleepBugAudio.cs`）

在 `Ui()` 方法附近新增：

```csharp
/// <summary>按钮点击：专门 UI tap 音（sb_ui_tap）；素材缺失回退水滴音。</summary>
public void Tap(float vol = 0.35f)
{
    OneShot(_ui != null ? _ui : _drop, vol, 1f);
}
```

- 复用现有 `OneShot(AudioClip, vol, pitch)` 私有方法；不改 `_ui` / `_drop` 加载逻辑。
- **不要改现有 `Ui()` / `Click()` / `PlayDrop()` 及其它任何调用**；`Tap()` 是新增独立方法，供主界面底栏三按钮使用。

### 2. DepthHUD 补存三个图标 RectTransform 引用

- 新增私有字段：`RectTransform _tideIcon, _gearIcon, _dropIconIcon;`
- 在 `ApplyView(DepthHudView view)` 中回填：
  - `_tideIcon = view.tideIcon;`
  - `_gearIcon = view.gearIcon;`
  - `_dropIconIcon = view.dropIconRect;`（若为空，回退 `_dropBtn.transform.Find("Icon")`）
- 与现有 `_dropIcon`（DropIconAnim）并存，不要互相覆盖。

### 3. 统一点击包装：Tap 音 + 图标放大回弹 + 原打开逻辑

在 `DepthHUD` 新增私有包装方法：

```csharp
void OnHudTap(RectTransform icon, UnityEngine.Events.UnityAction action)
{
    SleepBugAudio.I?.Tap();
    if (icon != null) StartCoroutine(IconPunch(icon));
    action?.Invoke();
}
```

新增 punch 协程（中心 pivot 缩放，可重入：每次点击重新计时，不叠加叠加态）：

```csharp
System.Collections.IEnumerator IconPunch(RectTransform icon)
{
    const float Peak = 1.18f;      // 放大峰值
    const float Up = 0.07f;        // 快速放大时长
    const float Down = 0.18f;      // 回弹时长
    Vector3 from = icon.localScale;
    // 放大段
    for (float t = 0f; t < Up; t += Time.unscaledDeltaTime)
    {
        icon.localScale = Vector3.LerpUnclamped(from, Vector3.one * Peak, t / Up);
        yield return null;
    }
    // 回弹段
    for (float t = 0f; t < Down; t += Time.unscaledDeltaTime)
    {
        icon.localScale = Vector3.LerpUnclamped(Vector3.one * Peak, Vector3.one, t / Down);
        yield return null;
    }
    icon.localScale = Vector3.one;
}
```

### 4. 重绑三个按钮（`WireInteractions`）

- 潮涌井：`BindClick(_tideBtn, () => OnHudTap(_tideIcon, () => TideCurtainPanel.Open()));`
- 水滴：`BindClick(_dropBtn, () => OnHudTap(_dropIconIcon, OnDropChipClicked));`
- 设置：`BindClick(_gearBtn, () => OnHudTap(_gearIcon, () => SettingsPanel.Open()));`

- `OnDropChipClicked()` 内现有 `SleepBugAudio.I?.Ui();` **移除**（避免与 `OnHudTap` 里的 `Tap()` 重复播音），只保留 `MorphShopPanel.Open();`。
- 水滴图标上的 `DropIconAnim`：**不要**在点击时调用 `PlayCollectPunch/PlayCollect/FlashWhite`；通用 punch 协程直接作用于其 RectTransform。`DropIconAnim.Update` 仅在收集 punch 计时未到时才覆盖 scale，平时不干预，二者不冲突。

## 三、不许做

- 不改全局 `Ui()` 的行为与其它界面的调用；不动 `DropIconAnim.cs`、不动 Prefab、不改材质/音效素材文件。
- 不新增按钮、不改三按钮位置/尺寸/文案；不动里程碑、深度数字、水滴数量刷新逻辑。
- 不进 Play、不截图、不提交 git；不重构无关代码。

## 四、验收标准

1. 仅 `DepthHUD.cs`、`SleepBugAudio.cs` 两文件改动；`SleepBugAudio` 新增 `Tap()`，`DepthHUD` 补存三图标引用 + `OnHudTap`/`IconPunch`，三按钮重绑。
2. 编译 0 error、0 新增 warning；无未使用字段/方法；`OnDropChipClicked` 不再重复播音。
3. 输出：三按钮最终点击链路（音效→动画→打开页面）、punch 参数、受影响文件清单与编译风险。
