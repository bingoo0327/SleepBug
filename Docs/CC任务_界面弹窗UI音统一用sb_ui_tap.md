# CC任务：界面/弹窗 UI 音统一改用 sb_ui_tap

## 日期
2026-12-08

## 背景
当前工程里 UI 音分两颗：
- `sb_ui_tap.wav`（`_ui`，路径常量 `SleepBugAssets.SfxUi = "Audio/Sfx/sb_ui_tap"`）：仅底栏三按钮 `Tap()` 使用。
- `sb_water_drop.wav`（`_drop`，`SfxDrop`）：`Ui()` → `PlayDrop()` 使用，覆盖界面进入/关闭、弹窗、图鉴、商城、潮涌面板等约 40 处面板按钮。

用户要求：**其他界面和弹窗也统一用 `sb_ui_tap.wav` 这颗音**。即把 `Ui()` 的播放源从水滴音 `_drop` 切到 `_ui`，素材缺失时回退 `_drop`。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许改动的精确文件
- `Assets/Scripts/Core/SleepBugAudio.cs`（仅 `Ui()` 方法）
- `Docs/工程工作记录.md`（末尾追加一条记录）

## 具体改动
定位 `public void Ui()`（现约 574–578 行）：
```csharp
public void Ui()
{
    // 游戏内按钮点击统一用 sfx_drop
    PlayDrop(0.45f);
}
```
改为与 `Tap()` 同模式，优先播 `_ui`，`_ui` 缺失回退 `_drop`：
```csharp
public void Ui()
{
    // 界面进入/关闭及面板按钮统一用 sb_ui_tap；素材缺失回退水滴音
    OneShot(_ui != null ? _ui : _drop, 0.45f, 1f);
}
```
- 音量保持 0.45f，播放倍速 1f 不变。
- 同步更新该方法上方注释，说明 UI 音统一为 `sb_ui_tap`。

## 明确不要做
- 不改 `Tap()`、`PlayDrop()`、`Click()`、`Collect()`、`TrashChime()`、`PlayReaction()`、`TidePegHit()` 等其它任何接口的播放源与音量。
- 不改任何调用点（约 40 处 `Ui()` 调用保持原样，自动跟随新播放源生效）。
- 不替换/覆盖任何 wav 素材文件，不改 meta，不改加载/缓存逻辑、音量口径、BGM。
- 不重构无关代码，不提交 git。

## 验收标准
1. `Ui()` 实际播放 `_ui`（sb_ui_tap），`_ui==null` 时回退 `_drop`；音量 0.45f。
2. 编译 0 error（CS），无新增 warning CS；存量豁免 warning（`TideWellPreview.cs` CS0162、CS0414×3）维持原状。
3. 在 `Docs/工程工作记录.md` 末尾追加：日期 + 主题 + 涉及文件 + 要点 + 验证状态。
4. 不进 Play 截图、不保存场景；实机观感/听感由用户验收。
