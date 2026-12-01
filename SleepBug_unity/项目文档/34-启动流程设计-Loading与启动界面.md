# 34 · 启动流程设计：Loading 页 → 启动界面

- 日期：2026-09-19
- 状态：方案评估 + 实施规格
- 关联：32-启动首屏实现方案.md、08-变现与合规.md、30-微信小游戏备案填表内容.md
- 工程路径：`SleepBug_unity\SleepBug_unity`
- 小游戏产物：`Builds\SleepBug_WX\minigame`

---

## 1. 结论先说

**老黄提的两段式（Loading → 启动界面，共用背景图和 logo，Loading 有进度条）方向完全正确，而且工程里已经天然支持。**

但有一个必须纠正的认知：

> **这个 Loading 不能用 Unity UI 做，它是微信小游戏原生层的 `loadingPageConfig`。**
> Unity 第一帧跑起来的时候，wasm 和 data 早已经加载完了 —— 那时再画进度条只能画假的。
>
> 而且**它现在就在跑，只是用的是 Unity 默认素材**（Unity logo + Unity 默认背景 + 微信绿进度条），跟《深海助眠》的视觉完全不搭。

所以真正要做的是：**把已有的原生 Loading 换成我们的素材，再让 Unity 首屏跟它对齐**，而不是新写一个 Unity Loading 界面。

---

## 2. 三层启动时序（关键认知）

Unity 微信小游戏的启动是三层，不是两层：

| 层 | 由谁控制 | 显示内容 | 大致耗时 | 玩家感知 |
|---|---|---|---|---|
| **L1 平台加载层** | 微信原生（`game.js` + UnityPlugin） | 背景图 + logo + **进度条** + 阶段文案 | 大头，2～6s | 「正在加载」 |
| **L2 Unity 首屏** | `BootstrapCover`（Unity UI） | 背景 + logo + 忠告 + 适龄 + 进入按钮 | 等玩家点击 | 「开始画面」 |
| **L3 游戏主场景** | `DeepSeaBootstrap` | 玩法 | — | 「进游戏了」 |

**L1 与 L2 的分界点是 `callmain`**：
`game.js` 里 `hideAfterCallmain: true` —— 引擎一 callmain，原生封面立刻隐藏，Unity 首帧顶上来。
只要两层共用同一套背景和 logo，玩家看到的就是**同一个画面在变化**：进度条消失 → 按钮浮现。**这正是想要的效果，不需要额外写代码。**

### 为什么不能在 Unity 里再做一层 Loading

1. Unity 首帧时 wasm + data 已加载完毕，`Assets/Resources`（33MB）全在首包里，没有"待加载的东西"可显示进度
2. 做一个假进度条 = 让玩家在原生 Loading 之外再等一次，且两段进度条体验割裂
3. 与上一轮性能诊断的"首包瘦身 + 缩短首屏"目标直接冲突

**唯一例外**：如果后续把资源改成 Addressables + CDN 按需加载，那才需要在 Unity 内做真正的第二级 Loading（那时进度才有意义）。

---

## 3. 当前工程实测现状

### L1 原生加载页（`minigame\game.js` L70-128）

| 配置项 | 当前值 | 问题 |
|---|---|---|
| `materialConfig.backgroundImage` | `images/background.jpg`（8.9KB） | Unity 默认背景 |
| `materialConfig.iconImage` | `images/unity_logo.png`（1.2KB） | ❌ **Unity 官方 logo**，注释写"一般不更换"——我们必须换 |
| `barConfig.style.backgroundColor` | `#07C160` | ❌ 微信绿，与深海调性严重冲突 |
| `barConfig.style` | 宽240 / 高24 / bottom64 | 需按竖屏核对 |
| `textConfig.downloadingText` | `['正在加载资源']` | 可保留，或改更贴主题 |
| `textConfig.completeText` | `'开始游戏'` | 与 L2 的"点击进入深海"语义重复 |
| `designWidth` / `designHeight` | `0` / `0` | ⚠️ 默认设计尺寸是 **667×375（横屏）**，我们是竖屏（`game.json` = portrait），需核对缩放模式 |
| `totalLaunchTime` | `7000` | ⚠️ 进度条动画的预估总时长，需按真机实测回填 |
| `hideAfterCallmain` | `true` | ✅ 保持，这是两屏衔接的关键 |

### L2 Unity 首屏（`Assets\Scripts\View\BootstrapCover.cs`）

| 元素 | 当前实现 | 与 L1 对齐情况 |
|---|---|---|
| 背景 | **纯色** `new Color(0.02f, 0.06f, 0.1f, 1f)`（`bg.sprite = UiSlices.White()` 染色） | ❌ L1 是图，L2 是纯色 → 视觉断层 |
| Logo | **无 logo 图**，只有文字标题「深海助眠」36pt Bold | ❌ L1 有 logo 图，L2 没有 |
| 健康游戏忠告 | ✅ 4 句全文，居中上部 | 合规必需 |
| 适龄 8+ | ✅ `UiSlices.Age8` 图 + 文字 | 合规必需 |
| 进入按钮 | ✅ `UiSlices.BtnPrimary` + 「点击进入深海」 | ✅ |
| 版本号 | ✅ 「深海助眠 · V1.0」 | ✅ |

**结论：现在两屏视觉完全不同 —— L1 是 Unity 官方样式的绿进度条页，L2 是深海蓝黑纯色页。切换时会明显闪一下。**

---

## 4. 目标设计：两屏视觉无缝

### 4.1 共用素材定义（唯一真源）

| 素材 | 用途 | 规格要求 |
|---|---|---|
| `brand_bg`（背景） | L1 `backgroundImage` + L2 背景底 | 深海渐变（上深黑蓝 → 下略亮青），**竖屏 750×1624 或渐变条** |
| `brand_logo`（Logo） | L1 `iconImage` + L2 标题下方/上方 | 透明 PNG，主视觉为《深海助眠》字标 + 水母剪影 |
| `brand_bar`（进度条底/填充） | L1 `barConfig` | 淡青 `#8CD9FF` 系，与 L2 的 `Cyan` 色一致 |

> **关键**：L2 里 `BootstrapCover` 已定义 `static readonly Color Cyan = new Color(0.55f, 0.85f, 1f, 1f)`。
> L1 的进度条颜色**必须取同一个色值**（`#8CD9FF`），两屏才算真正统一。

### 4.2 两屏元素对照

| 元素 | L1 原生加载页 | L2 Unity 首屏 |
|---|---|---|
| 背景 | ✅ 同一张 | ✅ 同一张 |
| Logo | ✅ 同一个 | ✅ 同一个 |
| 进度条 | ✅ 有 | ❌ 无 |
| 健康游戏忠告 | 🟡 见第 5 节（合规） | ✅ 有 |
| 适龄 8+ | 🟡 见第 5 节（合规） | ✅ 有 |
| 进入按钮 | ❌ 无 | ✅ 有 |
| 版本号 | 可选 | ✅ 有 |

**变化的就是：进度条 → 换成进入按钮 + 忠告/适龄浮出。** 完全符合老黄的描述。

---

## 5. 合规红线：忠告与适龄放哪一屏 ⚠️

### 风险点

备案/审核要求：**《健康游戏忠告》全文登载于"开始画面"显著位置，适龄提示标识展示于开始画面。**

现在忠告和适龄**只出现在 L2**。但如果 L1 带游戏名和 logo 停留 3～7 秒，玩家看到的第一屏是 L1，**审核存在认定 L1 为"开始画面"的风险**，从而判忠告未登载在开始画面。

### 两个可选方案

| 方案 | 做法 | 优点 | 缺点 |
|---|---|---|---|
| **A · 保守（推荐）** | 把《健康游戏忠告》4 句 + 适龄 8+ **直接烘焙进 L1 的背景图** `background.jpg` | 两屏都合规，零风险；L1 内容更饱满 | 背景图带文字，需按设计宽高精确排版；改文案要重出图 |
| **B · 现状维持** | 忠告只在 L2；同时把 `totalLaunchTime` 调到贴近真实值，避免 L1 空转过久 | 改动最小 | 存在被认定"开始画面缺失忠告"的审核风险 |

**建议走 A**，理由：备案被驳回的成本远高于多出一张图。且 L1 背景图烘焙文字后，L2 仍保留动态文字版，双保险。

> 注意：若走 A，L1 背景图上的忠告文字**必须 ≥ 最小可读字号**，且设计宽高（`designWidth/designHeight`）要先定死，否则不同机型下文字会被裁切。

---

## 6. 实施清单

### P0 · L1 原生加载页改造（`minigame\game.js`）

- [ ] 换 `materialConfig.backgroundImage` → 深海品牌背景图（竖屏）
- [ ] 换 `materialConfig.iconImage` → 《深海助眠》logo（**不要再用 unity_logo.png**）
- [ ] 改 `barConfig.style.backgroundColor`：`#07C160` → 淡青 `#8CD9FF`
- [ ] 核对 `designWidth` / `designHeight` / `scaleMode`：默认基准 667×375 是横屏，**竖屏必须改**，否则进度条和文字位置错乱
- [ ] 同步 `iconConfig.style`（宽高/bottom）到新 logo 比例
- [ ] `textConfig` 文案可微调：`'正在加载资源'` → 保持或改更贴合主题（如「潜入深海中…」），`completeText` 因 `hideAfterCallmain=true` 基本看不到，可置空
- [ ] `totalLaunchTime` 按真机实测回填（当前 7000）

### P0 · L2 Unity 首屏对齐（`BootstrapCover.cs`）

- [ ] 背景从纯色改为**共用背景图**（见第 7 节体积对策，**不要直接塞全屏大 JPG**）
- [ ] 标题上方或细分线处加 **logo 图**（与 L1 同一张）
- [ ] 保留忠告 4 句 + 适龄 8+（合规，不动）
- [ ] 保留「点击进入深海」按钮 + 版本号

### P1 · 验收

- [ ] **真机冷启动录屏**：确认 L1 → L2 切换无明显闪屏/跳色
- [ ] 弱网（4G）下复测：确认 L1 进度条不长时间卡在同一百分比
- [ ] iOS + 安卓各一台
- [ ] 用 `onLaunchProgress` 的 6 个阶段（`launchPlugin` / `loadWasm` / `compileWasm` / `loadAssets` / `readAssets` / `prepareGame`）打点，回填 `totalLaunchTime`
  - 该回调在 `game.js` L132 已存在，各阶段 `if` 块目前是空的，**直接在里面加日志即可**

---

## 7. 体积代价与规避 ⚠️

**冲突点**：上一轮性能诊断要求瘦首包（data 包 13.61MB 已偏大），现在为了两屏视觉一致要加背景图 + logo，会往首包里再塞东西。

**规避办法**（推荐组合）：

| 素材 | 做法 | 体积 |
|---|---|---|
| L1 背景图 | 放 `minigame\images\`，**不进 Unity data 包** | 仅占小游戏包体 |
| L2 背景 | **不要**再放一张全屏 JPG 进 `Resources`；改用**竖向渐变条**（如 8×512 的小图，靠 Image 拉伸）+ 纯色底 | 几十 KB |
| L2 Logo | 小尺寸透明 PNG（如 512×160），走 `UiSlices` 九宫格或直接 Image | 几十 KB |

> 即：**L1 和 L2 用"视觉等价"的素材，而不是"文件同一"的素材。**
> 玩家看不出区别，但首包不为此付出代价。

---

## 8. 工程约定（其他 AI / 新会话照做）

改这个项目时**必须**遵守以下约定，否则会踩已踩过的坑：

### 8.1 UI 构建

- **UI 全部纯代码构建**（uGUI），**不用 Prefab**。入口在 `DeepSeaBootstrap.Start()`
- **字体必须用 `DepthHUD.UiFont` / `DepthHUD.UiFontBold`**（Noto Sans SC），**严禁系统字体**
- **尺寸一律包 `UiSlices.D()` / `UiSlices.Ds()`**，禁止手写死数字
- 设计稿基准 **390×844** → 参考分辨率 **750×1624**，`K = 1.9231`
- 九宫格取图统一走 `UiSlices.Get` / `NewImage` / `Has`
  - ⚠️ `UiSlices.NewImage(parent, goName, slice, sliced)` 第 3 个参数是**贴图名字符串**，不是 `Sprite`
  - 要纯白矩形需手动 `new GameObject` + `AddComponent<Image>()`
- 排布辅助：`PlaceRow`（中心距顶）/ `PlaceRowTop`（顶边距顶，多行文本用）/ `StretchFull`

### 8.2 首屏 / 遮罩类 UI

- 必须加 `[DefaultExecutionOrder(-500)]`（早于所有玩法脚本）
- Canvas 必须挂在**场景根**（挂嵌套节点下会让 sortingOrder 失效 + 二次缩放，表现为"首屏不出来"）
- `sortingOrder`：**首屏/遮罩 = 100**；HUD = 20；DebugHUD = 80
- `RenderMode.ScreenSpaceOverlay` + `CanvasScaler.ScaleWithScreenSize` + `referenceResolution = UiSlices.RefRes`
- 无 `EventSystem` 时要自己补（`FindObjectOfType<EventSystem>() == null`）

### 8.3 音频

- 首屏期间由 `BootstrapCover.Suspending` 独占全局音量，其它写 `AudioListener.volume` 的脚本必须让路
- 三方抢写音量是已踩过的坑

### 8.4 验证方式（重要）

**Unity 项目无法命令行验证编译**：
- `Unity.exe -batchmode` 会被编辑器锁（`Temp/UnityLockfile`）挡住
- `dotnet build *.csproj` 因旧式 csproj 报 `Value cannot be null`
- `dotnet <csc.dll>` 直调被沙箱拦截

→ **改完 `.cs` 后必须切回 Unity 窗口触发重编译，再看 Console 或 `%LOCALAPPDATA%\Unity\Editor\Editor.log` 有无 `error CS`。**

### 8.5 素材与截图

- 运行时目录 = `Assets/Resources/UI/`；`Assets/Art/UI_Placeholders/` 只是**备份副本**
- 判断素材是不是占位图，**必须直接读 `Resources/UI/*.png` 的像素**，不能只看旧截图
- 换完 PNG 要跑 Unity 菜单 **`SleepBug → 导入 UI 九宫格资源`**
- 调试 HUD 归 `SleepBugDebugHud`，已包 `#if UNITY_EDITOR || SLEEPBUG_DEV`
  - → WX 构建干净，但**编辑器 Game 视图一定有调试浮层**
  - → 拍干净截图只能走 WX 构建 + 微信开发者工具

---

## 9. 决策记录

| # | 决策 | 理由 |
|---|---|---|
| 1 | Loading 用微信原生层，不新写 Unity Loading UI | Unity 首帧时资源已加载完，假进度条无意义且拖长首屏 |
| 2 | L1 与 L2 共用视觉但**不共用文件** | 视觉无缝 + 不为首包付体积代价 |
| 3 | 忠告/适龄建议烘焙进 L1 背景图（方案 A） | 避免"开始画面缺失忠告"的备案驳回风险 |
| 4 | 进度条颜色必须与 `BootstrapCover.Cyan` 同值 | 两屏色彩统一 |
| 5 | `designWidth/designHeight` 必须按竖屏重设 | 默认基准 667×375 是横屏，竖屏下位置会错乱 |

---

## 10. 实装修订（2026-09-20 · Unity 两屏打磨）

> 设计稿确认：**Loading + 启动页共用「主玩法实景」作背景效果**，不是静态海报。微信 L1 原生层仍按上文换素材；本文补齐 Unity 侧 L2 路径。

### 10.1 玩家感知时序

| 阶段 | UI | 3D 场景内容 | 交互 |
|---|---|---|---|
| **Loading** | logo + 进度条 +「游戏加载中…」 | 主玩法背景 + 气泡 + 海雪/光柱 + **普通水母 Idle（3s 循环，随机相位）** | 无 |
| **启动页** | logo +「任意点击开上浮」+ 适龄 8+ +《健康游戏忠告》 | **同上**（仍不刷垃圾/鱼/虾） | 任意点击 |
| **正式玩法** | HUD 显现 | 开刷垃圾；挂鱼剪影 / 虾场；换回玩家装备形态 | 正常点击上浮 |

### 10.2 代码落点

| 文件 | 改动 |
|---|---|
| `BootstrapLoading.cs` | 去掉不透实心底 → vignette + 透出场景；文案「游戏加载中…」 |
| `BootstrapCover.cs` | 提示改为「任意点击开上浮」 |
| `DeepSeaBootstrap.cs` | 展示期 `TrashSpawner.SpawningEnabled=false`；延后 `SpawnBatch` / `FishSilhouetteField` / `XiaSwimmerField` 到 Cover 消失后；启动强制 `ShuiMu` |
| `JellyViewController.cs` | `Spawn(formOverride, randomIdlePhase)` + `PlayAmbientIdle` |
| `TrashSpawner.cs` | `SpawningEnabled` 门控 |
| `ShuiMu_Idle.anim` | `m_StopTime` 1 → **3**（曲线本就到 3s，此前被截成 1s） |

### 10.3 铁律（后续勿破）

1. Loading / Cover **禁止**刷垃圾、挂鱼/虾、露出 HUD。
2. 两屏水母固定 **普通水母（ShuiMu）Idle**；进游戏后再 `RespawnEquipped`。
3. Idle 必须 **Loop + 满 3s**（`stopTime ≈ lastKey`），相位可随机。

