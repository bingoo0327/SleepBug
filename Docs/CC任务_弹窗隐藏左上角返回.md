# CC 任务 · 所有弹窗页隐藏左上角「返回」

- 日期：2026-12-07
- 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 背景：弹窗统一靠「点空白关闭」（`UiModalHost.DefaultDimClose`），左上角「返回」是重复入口，用户要求全部隐藏。

## 一、现状（已核实，不要重复研究）

- `UiModalHost.Show` / 入栈两处都会构建 `UiModalShell.Options`，其中 `HideBack = page.HideBack`。
- `Page.OnDim` 为空时统一补 `DefaultDimClose`（点遮罩 → `Back()`），所以每个弹窗页都已经有「点空白退出」。
- 只有 `tide`、`skill-up-*` 两页显式设了 `HideBack = true`；`morph`（图鉴）、`settings`（设置）、`skill`（技能库）等仍会显示返回。
- `UiModalShellView.backButton` 除 `UiModalShell.ApplyOptions` 内部外，没有任何外部代码引用（`hud.backButton` 是弹珠/结算 HUD 的字段，与此无关）。

## 二、改动清单（只允许改这两个文件）

### 文件 1：`Assets/Scripts/View/UiModalHost.cs`

两处 `HideBack = page.HideBack,`（约 167 行、329 行）改为：

```csharp
            HideBack = true,   // 统一隐藏左上角返回：所有弹窗页都靠点空白退出
```

其余不动（`OnDim`、`OnBack`、`SetChromeBlocksRaycasts` 保持原逻辑）。

`Page.HideBack` 字段保留，只把它的 XML 注释改成：

```csharp
        /// <summary>已废弃：宿主统一隐藏左上角返回（点空白退出）。保留字段仅兼容旧调用。</summary>
```

### 文件 2：`Assets/Scripts/View/UiModalShell.cs`

`Options.HideBack` 的注释同步改为：

```csharp
        /// <summary>为 true 时隐藏左上角返回；UiModalHost 现已统一传 true（弹窗一律点空白退出）。</summary>
```

实现逻辑（`view.backButton.gameObject.SetActive(!opt.HideBack)`）不要改。

## 三、明确不改的部分

- **不要动** `TidePegPlay.cs` 里弹珠玩法的 `Back` 圆钮（`退出游戏`）：那是玩法 HUD，不是弹窗返回，玩法中点空白还要用于瞄准。
- 不要动 `TideWellPreview` 的结算页隐藏逻辑、`TideSettleHudView` / `TidePlayHudView` 的 `backButton`。
- 不要删 prefab 节点、不要改 `S_IconBack` 资源、不要改任何布局常量（标题仍居中，返回原本就是左上角独立节点）。

## 四、验收

1. 编译 0 条 `error CS`，无新增 warning CS。
2. 全工程复查：`HideBack = page.HideBack` 已不存在；`Assets` 下其余 `HideBack` 只剩字段声明与 `UiModalShell` 内部判断。
3. 在 `I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\17-工程工作记录.md` 末尾追加一条：
   - `### 2026-12-07（CC，弹窗统一隐藏左上角返回）`
   - `#### ...` 一行说明
   - `- 涉及文件（改）：...`
   - `- 要点：...`（写清两处映射改为 true、哪些页面受影响、弹珠玩法 Back 未动）
   - `- 验证状态：...`（0 error、未进 Play、未截图、未提交 git）
4. **不要**进 Play、不要截图、不要 git commit/push。
