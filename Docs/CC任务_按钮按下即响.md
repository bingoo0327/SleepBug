# CC任务：UI 按钮改为“按下即响”（PointerDown 播音，覆盖底栏 + 所有弹窗面板按钮）

## 日期
2026-12-08

## 背景
当前所有 UI 按钮走 `Button.onClick`（抬手才派发），点击音在抬手时才播，触屏按下→抬手的间隔造成可感知延迟。用户要求改为**手指按下瞬间就播音**（`IPointerDownHandler.OnPointerDown`），不等抬手。覆盖范围：**底栏三按钮 + 图鉴/商城/潮涌/设置等所有弹窗面板按钮**。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 一、新增通用组件
新建 `Assets/Scripts/View/UiButtonPressSound.cs`：
- 命名空间/程序集与现有 View 脚本一致（参照同目录 `DepthHUD.cs` 的 using 与类风格）。
- `public enum PressSoundKind { Tap, Ui }`
- 组件类 `UiButtonPressSound : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler`
  - `[SerializeField] PressSoundKind kind = PressSoundKind.Ui;`
  - `public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)`：
    - `if (kind == PressSoundKind.Tap) SleepBugAudio.I?.Tap(); else SleepBugAudio.I?.Ui();`
    - 空引用保护，不抛异常。
  - 只在 PointerDown 播一次；不实现 PointerUp/Click 重复播音。

## 二、挂接按钮（按现有初始化路径 EnsureComponent，避免手改大量 prefab）
优先在各按钮现有初始化/绑定处，用 `GetComponent<UiButtonPressSound>() ?? gameObject.AddComponent<UiButtonPressSound>()` 确保挂上，并设置 `kind`：

### 底栏三按钮（Tap 型）
`Assets/Scripts/View/DepthHUD.cs` 的 `_tideBtn / _dropBtn / _gearBtn`（BindClick 处）：挂 `kind = Tap`。

### 弹窗 / 面板按钮（Ui 型）
盘点并挂 `kind = Ui`，已知入口：
- 图鉴：`SurfaceWonder.cs`
- 商城：`MorphShopPanel.cs`、`MorphShopListRowView.cs`（行内 actionButton / _rowButton）
- 潮涌：`TideCurtainPanel.cs`、`TideSkillPanel.cs`、`TideSkillListRowView.cs`、`TidePegPlay.cs`、`TideWellPreview.cs`
- 设置：`SettingsPanel.cs`（resetButton / guideButton）
- 通用弹窗壳：`UiModalHost.cs`、`UiModalShell.cs` 内的按钮
- 其余玩家可见、回调里调过 `Ui()`/`Tap()` 的 Button，一并补齐

## 三、去重，防止 down/up 双响
- 组件已在 PointerDown 播音；**移除原 onClick 回调里的 `SleepBugAudio.I?.Tap()` / `SleepBugAudio.I?.Ui()` 播音语句**，回调里的打开面板、切换、回弹等其余逻辑原样保留。
- 底栏 `OnHudTap`：图标放大回弹（`IconPunch`）与 `action?.Invoke()` 保留；其中的 `Tap()` 播音删除，改由组件 down 触发。
- 一个按钮只保留一个 `UiButtonPressSound`，EnsureComponent 不得重复叠加。

## 明确不要做
- 不动音效素材、音量口径、BGM、环境音、角色反应音、撞柱音。
- 不改 `Tap()`/`Ui()`/`OneShot()` 等音频接口签名与实现。
- **调试面板 `SleepBugDebugHud.cs` 一律不动**（正式包不注入宏）。
- 列表行/可拖拽区域按钮若 PointerDown 与拖拽存在冲突，保留其原有拖拽行为，不要为播音破坏拖拽；拿不准的按钮在工作记录里列出。
- 不重构无关代码，不提交 git。

## 验收标准
1. 底栏三按钮 down 播 Tap 音；其余弹窗面板按钮 down 播 Ui 音；onClick 不再重复播音，无 down/up 双响。
2. 编译 0 error（CS），无新增 warning CS；存量豁免 warning（`TideWellPreview.cs` CS0162、CS0414×3）维持原状。
3. `Docs/工程工作记录.md` 末尾追加：日期 + 主题 + 涉及文件（组件 + 各挂接入口）+ 要点（按下即响、去重）+ 验证状态；列出未能挂接或保留抬手响的按钮及原因。
4. 不进 Play 截图、不保存场景；实机起播手感由用户在微信工具/真机验收。
