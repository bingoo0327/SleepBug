# CC 任务书：启动页布局上移 + 适龄/忠告标题字号调大 + 去除版本号

## 一、背景与诉求

工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，手机竖屏）。

启动首屏 `BootstrapCover` 实测需要四处调整（用户原话归纳）：

1. 「任意点击开上浮」文字及其下方下划线，**整体往上移一些**，目前仍与下面的适龄徽章（8+）靠得太近/重叠。
2. **Logo 与水母**再往上移一点点。
3. 「适龄提示 8+」与《健康游戏忠告》标题字号**大一号左右**（现在偏小，审批风险），并把底部这组排版排得更自然。
4. 去掉底部「深海助眠 · V1.0」**版本号整行**。

## 二、现状摸底（主 Agent 已静态回读，设计稿 390×844，Y 距顶；参考分辨率 750×1623.1，K=1.9231）

| 元素 | 代码常量中心 Y | Prefab pos.y(/K 折算设计px) | 字号(设计px) | 备注 |
|---|---|---|---|---|
| Logo | `LogoCenterY=209.4` | 中心 314/1.9231=163.3（两条路径历史数值本就不一致，以 Prefab 运行现状为准） | — | preserveAspect，scale 1.5 |
| EnterHint | `EnterHintCenterY=579.6` | 1114.63/1.9231=579.6 | 15 | Underline 是其子级（anchor 底边、pivot 顶、pos.y=7.8 参考px），hint 上移下划线自动跟随 |
| AgeBadge（8+ 图） | `AgeCenterY=623.4` | 1248/1.9231=648.95 | 44.5 见方 | 徽章图 |
| AgeHint（适龄提示 8+） | `AgeHintCenterY=660` | 1318.39/1.9231=685.55 | 11（prefab fontSize 21） | 本次调大 |
| AdviceTitle（《健康游戏忠告》） | `AdviceTitleCenterY=706.9` | 1359.44/1.9231=706.9 | 11（prefab fontSize 21） | 本次调大 |
| AdviceBody（四行正文） | 顶 `AdviceTopY=726`，高 `AdviceDesignH=87` | 1396.17/1.9231=726.0，高 167.31 参考px | 10（prefab fontSize 19） | **本次不改字号/文案** |
| Version（深海助眠·V1.0） | 中心 821 | 1578.87/1.9231=820.9 | 10（prefab fontSize 19） | **本次整行移除** |

底部 5 元素上一轮已收进运行时新建的 `BottomGroup`（根下 `anchorMin/Max=(0.5,0)`、`pivot=(0.5,0)`）。当前组底锚在 `VersionBottomMargin=14`（版本号现状底距），`AdviceBody` 组内再抬 17、合计距根底 `AdviceBottomMargin=31`。

## 三、允许改动的精确文件清单

- `Assets/Scripts/View/BootstrapCover.cs`（主改）
- `Assets/Scripts/View/BootstrapCoverView.cs`（仅必要时改注释；`version` 字段**必须保留**，避免 Prefab 序列化 missing 引用）
- `Assets/Scripts/View/JellyViewController.cs`（**仅** `screenY` 默认值一处）
- `Assets/Resources/UI/Prefabs/BootstrapCover.prefab`（仅：EnterHint/Logo/AgeHint/AdviceTitle 的位置或字号、移除 Version 节点序列化；不动 HitFull、Logo 图资源、下划线图、其它界面）

不允许新增脚本；不允许改 `DepthHUD / UiModalShell / TidePegPlay / TideWellPreview / SurfaceWonder` 等其它界面。

## 四、实现要求

### 1. 移除版本号 Version

- 代码路径 `BuildCodeRoot()`：不再创建 `ver`，`view.version` 留 null。
- Prefab 路径 `ApplyView()`：若 `view.version` 非空，销毁其 GameObject（`Destroy(view.version.gameObject)`）；不要在 Prefab 里手工删节点导致序列化悬空。
- `BootstrapCoverView.version` 字段保留。
- 删除 `VersionLine` 常量；版本号相关常量/参数一并收敛。
- **关键修正**：当前 `BuildBottomGroup` 里 `if (root == null || version == null) return;` 把 version 当必填兜底——移除 Version 后必须改为以 `adviceBody`（或底部有效元素）判空，不能因为 version 缺失导致整组不建立。
- `BottomGroup` 子级不再包含 Version。

### 2. 底部组组底基准改为 AdviceBody 底边

- 组底锚在距安全区根底 `AdviceBottomMargin=31` 设计px（Body 现状底边距），不再以版本号 14 为组底。
- 组内「距组底」坐标按公式 `844 − 元素中心Y − 31`（设计px）重算，两条路径各自对齐各自现状：

  | 元素 | 代码路径距组底 | Prefab 路径距组底 |
  |---|---|---|
  | AdviceBody 底边 | 0 | 0 |
  | AdviceTitle 中心 | 106.1（844−706.9−31） | 106.1 |
  | AgeHint 中心 | 153.0（844−660−31） | 127.45（844−685.55−31） |
  | AgeBadge 中心 | 189.6（844−623.4−31） | 164.05（844−648.95−31） |

- 字号变大后，组内 Badge / AgeHint / Title / Body 间距可在底部组内微调，保证互不重叠、纵向节奏自然；不得外溢挤压到 EnterHint。

### 3. 适龄提示 / 忠告标题字号大一号

- AgeHint、AdviceTitle：**11 → 12 设计px**。
  - 代码 `MakeText` 字号参数同步改；Prefab `fontSize` 由 21 改为 `round(12 × K)=23` 参考px。
- AdviceBody 四行正文保持 10 设计px，**不改**。
- 字体仍用 `DepthHUD.UiFont / UiFontBold`，禁止换回雅黑 / 苹方 / SimHei。

### 4. 点击提示 + 下划线整体上移

- `EnterHintCenterY` 由 579.6 上移约 **24 设计px**（落到约 555.6；可在 20–26 之间取值），使提示底缘与 AgeBadge 顶缘留 ≥12 设计px 间隙。
- Prefab EnterHint `pos.y` 同步上移同量（参考px = 设计量 × K）。
- Underline 是 hint 子级，自动跟随，不要单独改下划线位置。

### 5. Logo 上移一点点

- 以 Prefab 现状中心 163.3 设计px 为基准，上移约 **12–15 设计px**；代码 `LogoCenterY` 同方向调整。两条路径历史数值本就不一致，不要强行对齐，保持各自现状基准同方向上移即可。

### 6. 水母上移一点点

- `JellyViewController.screenY` 由 `0.52f` 改为约 `0.55f`（视口纵向对齐点，上升约屏幕高 3%）。
- 动手前先确认该 public 字段未被场景文件 /  Prefab 序列化覆盖；若有覆盖需同步改。
- 注意：`screenY` 是全局跟随相机对齐点，封面与正式玩法一致生效，玩法里水母也会略上移。这是预期内的；不要为此新增封面期单独偏移逻辑。

## 五、坐标换算与红线

- 所有布局数值必须走 `UiSlices.D(designPx)` / `UiSlices.Ds(w,h)` 换算，禁止写死参考像素。
- 不改 AdviceBody 文案、字号、行距；不改玩法数值、垃圾刷新、音效、存档、相机 pitch/distance/距离；不改其它界面。
- 不保存编辑器场景；不提交 git；不进 Play 截图交付（UI 观感由用户进游戏验收）。

## 六、验收标准（缺一项不算完成）

1. 编译 **0 error CS**、**0 新增 warning CS**；存量豁免 TideWellPreview.cs CS0162、CS0414×3，不得新增。
2. 回读确认：运行时 Version 节点不显示；`BottomGroup` 不含 Version；AgeHint/AdviceTitle 字号落 12 设计px；EnterHint、Logo 已上移；`screenY≈0.55`；无 `version==null 整组不建` 的残留兜底。
3. `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于本轮改动源码。
4. 在 `Docs/工程工作记录.md` **文件尾部**追加本轮条目：日期 2026-12-07，标注（CC 执行），含标题、涉及文件、要点、验证状态；保持 UTF-8 BOM。**认准 `工程工作记录.md`，勿碰 `Docs/深海弹珠工作记录.md`。**

## 七、回报格式

- 改动文件绝对路径清单；
- 最终各元素坐标 / 字号落位（代码路径 + Prefab 路径分列）；
- 编译结果（error / warning 计数与命中 CS 编号）；
- `screenY` 是否存在场景/Prefab 覆盖；
- 遗留观察项与待实机验收点。
