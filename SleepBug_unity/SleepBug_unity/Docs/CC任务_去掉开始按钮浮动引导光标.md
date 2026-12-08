# CC 任务：去掉潮涌井「开始游戏」按钮右侧浮动青色菱形引导光标

日期：2026-12-07
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这一个**）：

- `Assets\Scripts\Core\NewbieGuide.cs`

---

## 一、需求（用户已拍板：只去浮动菱形点）

潮涌井门帘「开始游戏」按钮右侧挂了一个浅青色菱形引导光标（`GuideCursor`），会上下浮动。本次**移除这个浮动菱形光标**；按钮的**青色描边（Outline）与呼吸缩放脉动保留不动**。

## 二、现状定位

全部光标逻辑都在 `NewbieGuide.cs`：

- 字段 `GameObject _playCursor;`（L24）
- `OnDestroy` L60：`ClearPlayCursor();`
- `OnTidePlayClicked` L152：`ClearPlayCursor();`
- `PulsePlayButton(Button play)`（L262–297）：
  - L268–272：加青色 Outline 描边 —— **保留**
  - L274：`EnsurePlayCursor(rt);` —— **删除**
  - L276–283：按钮呼吸缩放 —— **保留**
  - L284–290：光标上下浮动更新（`bob = Sin(t*6)*D(6)`，改 `crt.anchoredPosition`）—— **删除**
  - L293–294：复位缩放、关 Outline —— **保留**
  - L295：`ClearPlayCursor();` —— **删除**
- `EnsurePlayCursor(RectTransform playRt)`（L299–321）：创建 `GuideCursor` 菱形 Image —— **整段删除**
- `ClearPlayCursor()`（L323–330）：销毁 `_playCursor` —— **整段删除**

## 三、改动要求

1. **删除光标相关死代码**（不留未使用字段/方法，避免 CS 警告与冗余）：
   - 删 `_playCursor` 字段；
   - 删 `EnsurePlayCursor` 方法；
   - 删 `ClearPlayCursor` 方法；
   - 删 `OnDestroy`、`OnTidePlayClicked`、`PulsePlayButton` 内对 `ClearPlayCursor()` / `EnsurePlayCursor(...)` 的调用。
2. **`PulsePlayButton` 保留**：Outline 青色描边（`effectColor (0.55,0.95,1,0.95)`、`effectDistance (3,-3)`）、`1±0.06·Sin(t·5)` 呼吸缩放、结束时复位缩放并关 Outline，全部原样不动。
3. 协程退出条件 `!SleepBugSave.I.IsTideStartGuideDone`、`_pulsePlay` 停止逻辑不动。
4. 不要动 `PulseHudButton`（HUD 潮涌井入口按钮的高亮，另一套）；不要动其它新手引导提示、存档标记、音效。
5. 不改命名风格、不动无关空行与格式化；不修改 Prefab。

## 四、验收标准

1. 编译 0 error、无新增 warning（尤其无“未使用字段/方法”类警告）。
2. 全仓不再出现 `GuideCursor` / `_playCursor` / `EnsurePlayCursor` / `ClearPlayCursor` 残留引用。
3. 开始按钮仍有青色描边与呼吸缩放；按钮右侧不再出现上下浮动的青色菱形。
4. 控制台无新增 error / exception。
5. 输出：列出删除的字段/方法/调用点，以及 `PulsePlayButton` 保留段；说明编译风险；**不进 Play、不截图**（画面验收由用户本人在游戏内做）。
