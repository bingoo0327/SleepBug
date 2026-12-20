# CC 任务：修复微信包左上「音乐」入口标签缺「乐」字

## 一、现象（真机/开发者工具导出包复现）

微信小游戏导出包（产物 `Builds/SleepBug_WX/minigame`）左上角竖排三入口：
「签到」「海榜」「音乐」。

- **音乐标签只渲染出一个「音」字，「乐」字缺失/不可见**；
- 在 Unity Editor 预览里，「音乐」两个字都正常显示；
- 同排的「签到」「海榜」两个标签，在微信包里都完整显示，只有音乐这一格丢字。

## 二、相关位置（只读先定位，再对症改）

### 1. `Assets/Scripts/View/DepthHUD.cs`

- `MakeTopEntry(goName, label, slot, withDot, out dot)`：
  - 槽位常量 `entryW = 64f`、`entryH = 44f`（设计 px，经 `UiSlices.D / Ds` 换算）；
  - 子节点 `Label` 的 RectTransform：`UiSlices.Ds(64f, 28f)`，中心对齐 `TextAnchor.MiddleCenter`；
  - 字号 `Mathf.RoundToInt(UiSlices.D(15f))`，粗体走 `FontStyle.Bold`（内部映射到 `UiFontBold`，fontStyle 归 Normal）；
  - 三标签分别在 slot 0/1/2：`签到`、`海榜`、`音乐`。
- `NewText(...)`：
  - `horizontalOverflow = HorizontalWrapMode.Overflow`；
  - `verticalOverflow = VerticalWrapMode.Overflow`；
  - 字体 `Resources/Font/XiaolaiSC-Regular`（`UiFont` / `UiFontBold`）。

### 2. 字体资源

- `Assets/Resources/Font/XiaolaiSC-Regular.ttf`，对应 `.meta`（`includeFontData: 1`，Dynamic 字体）。

## 三、排查步骤（先判断根因，不要一上来盲改字号）

1. **判断是排版裁切还是字形缺失**：在导出包/工具里观察「乐」的去向——
   - 是否两字宽度超出 Label 宽度后换行，「乐」掉到第二行，被 28 高的 Label / 44 槽位裁掉；
   - 还是水平方向被裁掉；
   - 还是该字形在包里根本没被渲染出来（缺字）。
2. **核对字体字符表**：确认 TTF 是否包含「乐(U+4E50)」「音(U+97F3)」「签」「到」「海」「榜」。
   - 若「乐」字形在字体里缺失：**不要自行更换版权字体**，把缺失结论记录下来回报，由主 Agent 决定字体方案。
3. **若根因是宽度/高度不足导致换行裁切**：在不破坏三标签对齐、不动现有错峰入场/退场动画的前提下，选择最小改动修：
   - 加宽 Label 与槽位（必要时三标签同比例一起加宽，保持对齐），或略微下调字号；
   - 目标：两字单行完整、水平垂直居中、不被裁切；三标签口径一致。
4. 保持 `HorizontalWrapMode.Overflow` 不换行；如确认需要，可显式固定该 Label 不换行。

## 四、允许修改的文件（精确范围）

- `Assets/Scripts/View/DepthHUD.cs`（入口槽位/Label 尺寸、字号、对齐、溢出模式）；
- 仅当确认是字体导入设置问题时，才允许改 `XiaolaiSC-Regular.ttf.meta`。

## 五、不许做的事（边界）

- 不改其他面板、其他按钮的排版；
- 不动三标签错峰动画时长/错峰间隔/位移/缩放参数；
- 不改埋点、广告、排行、签到、音乐业务逻辑；
- 不重构无关代码、不顺带"优化"；
- 不更换/替换 TTF 字体文件本身。

## 六、验收标准

- `dotnet build Assembly-CSharp.csproj`（或工程现行编译方式）**0 error**，既有 warning 不新增；
- 三标签「签到 / 海榜 / 音乐」在导出包内两字单行完整、居中、无裁切；
- **不进 Play、不出包、不 git 提交**；画面与真机效果由用户自行验收；
- 在 `Docs/工程工作记录.md` 追加本次改动记录（改了什么、根因判断、改动文件、能否回滚）。

## 七、回滚

改动仅限上述文件，回滚方式：还原 `DepthHUD.cs`（及必要时的字体 .meta）即可。
