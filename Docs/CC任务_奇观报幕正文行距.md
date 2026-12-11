# CC 任务：奇观报幕正文行距加大（lineSpacing 1 → 1.2）

## 背景
奇观（SurfaceWonder）报幕弹窗的正文描述行与行之间上下间距太密，影响阅读。当前正文 legacy `UnityEngine.UI.Text` 的 `lineSpacing` 用默认值 1（Prefab `SurfaceWonder.prefab` 里 Body `m_LineSpacing: 1`）。标题行距不动。

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 现状（已核实）
- 报幕视图：`Assets/Scripts/View/SurfaceWonderView.cs`；正文字段 `bodyText`，标题 `titleText`。
- 运行时装配：`Assets/Scripts/View/SurfaceWonder.cs` 的 `EnsureView()`，当前在末行 `SurfaceWonderLetterSpacing.Ensure(_view.bodyText);` 挂正文水平字距。
- Prefab：`Assets/Resources/UI/Prefabs/SurfaceWonder.prefab`，Body 字号 36、框 500×359.5、`m_LineSpacing: 1`、MiddleCenter、VerticalOverflow Overflow。
- 正文水平字距由 `BodyTrackingEm = 0.12f` 控制（上一轮已改），本次不动。

## 允许改的文件（仅限这两个脚本）

### 1. `Assets/Scripts/View/SurfaceWonderView.cs`
在 `BodyTrackingEm` 常量附近新增一个正文行距常量：
```csharp
/// <summary>
/// 描述正文行距乘数（1 = 标准行距）。1.2 ≈ 行距 +20%；标题不加。
/// 只改正文，不动字号/颜色/对齐/文案/字距。
/// </summary>
public const float BodyLineSpacing = 1.2f;
```

### 2. `Assets/Scripts/View/SurfaceWonder.cs`
在 `EnsureView()` 里，紧接现有 `SurfaceWonderLetterSpacing.Ensure(_view.bodyText);` 之后，给正文行距赋值（与字距同一处收口，Prefab 路径与 BuildCode 兜底路径都生效）：
```csharp
if (_view.bodyText != null) _view.bodyText.lineSpacing = SurfaceWonderView.BodyLineSpacing;
```

## 严禁改动
- 标题 `titleText` 的字号、行距、颜色、对齐一律不动。
- 不改正文字号、颜色、对齐、文案、水平字距 `BodyTrackingEm`。
- 不手改 Prefab 的 `m_LineSpacing`（由代码收口覆盖即可）；不碰奖励飘字（WaterDropView / DropIconAnim 等独立系统，与本次报幕正文无关）。
- 不动动画时长、渐入渐出、队列逻辑；不重构无关代码。

## 验收标准（缺一项不算完成）
1. 正文 `lineSpacing = 1.2`，标题行距保持默认 1；代码常量集中在 `SurfaceWonderView`，不在脚本里写死第二个数值。
2. 编译 `Assembly-CSharp.csproj`：0 error CS；存量 warning 豁免（TideWellPreview CS0162/CS0414×3/CS0649×7、WxEditor CS0414×1），不得新增 warning。
3. 在 `Docs/工程工作记录.md` 追加：日期（2026-12-10）+ 主题（奇观报幕正文行距加大）+ 涉及文件 + 要点 + 验证状态（编译 0 error）。
4. 不提交 git、不进 Play 截图；UI/真机观感由用户自行验收。

## 备注
行距乘数 1.2 为起步值；若实机仍偏密，可再上调到 1.25~1.3，待用户实机反馈后微调。
