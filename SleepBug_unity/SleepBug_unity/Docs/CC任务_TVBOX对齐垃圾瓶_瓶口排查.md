# CC 任务：TV/BOX 材质对齐场景实心垃圾瓶 + 排查塑料瓶瓶口内圈可见

## 一、目标目录
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 涉及：TV/BOX 两个漂浮物材质对齐垃圾瓶；塑料瓶 `PlasticBottle` 瓶口内圈可见问题排查。

## 二、已摸底事实（直接采信，先核对再动手）
- 画面里横放的圆柱垃圾瓶 = `PlasticBottle`：
  - 预制体 `Assets/Resources/Environment/Trash/PlasticBottle.prefab`
  - 源 FBX `Assets/Art/Environment/Trash/PlasticBottle.fbx`（guid `40a06a54a7419404eb4a604bba4d0e06`，`isReadable: 0`）
  - 实体瓶身材质参照 `Assets/Resources/Materials/Trash/M_PlasticBottle_Body.mat`，shader `SleepBug/TrashUnlit`（guid `f8a2c1d4e5b64789a0c1d2e3f4a5b6c7`）。
- `TrashUnlit` 口径：队列 Transparent、`ZWrite Off`、`Blend One OneMinusSrcAlpha`；但片元在 `_Alpha>=0.98` 时 alpha=1，实体瓶身 `_Alpha=1` 看着是实心深蓝。Pass 为 `Cull Back`。
- 待对齐漂浮物：
  - `Assets/Resources/Materials/AdFloat/M_TV_lambert1.mat`
  - `Assets/Resources/Materials/AdFloat/M_Box_lambert1.mat`
  （当前两者都是 `SleepBug/CharacterGlow`，本轮按用户最新口径回退到垃圾瓶同款 TrashUnlit。）

## 三、任务 A：TV/BOX 材质照搬垃圾瓶（完全一样）

### 步骤
1. 先在 Unity 里核对 `PlasticBottle.prefab` Renderer 实际引用的材质实例及其全部参数；**以预制体实际渲染材质为准**，`M_PlasticBottle_Body.mat` 作为对照基准。若实际实例与该 .mat 不一致，在简报里写明差异。
2. 把 TV / BOX 两个材质改成与垃圾瓶完全同款：
   - shader = `SleepBug/TrashUnlit`（guid `f8a2c1d4e5b64789a0c1d2e3f4a5b6c7`）。
   - 参照基准参数（`M_PlasticBottle_Body.mat`，以实际实例核对后为准）：
     - `_Alpha: 1`、`_AlphaClip: 0`、`_Cutoff: 0.1`
     - `_FresnelIntensity: 1.45`、`_FresnelPower: 2.3`、`_Glow: 0.28`、`_Wrap: 0.62`
     - `_BaseColor: (0.19607843, 0.2901961, 0.5137255, 1)`
     - `_FresnelColor: (0.19344074, 0.24177131, 0.254717, 1)`
     - `_MidColor: (0.034531865, 0.061610177, 0.0754717, 1)`
     - `_BaseMap: null`
   - TV 与 BOX 两材质参数逐项一致。
3. 直接编辑 .mat 的 YAML 文本；改完回读文件核对：shader guid、`_Alpha=1`、上述参数齐全、无 CharacterGlow 残留字段（`_BloomCarry`、`_EmissionIntensity`、`_FresnelIntensity` 在 TrashUnlit 下无效，不要保留悬空项）。

## 四、任务 B：排查塑料瓶瓶口内圈轮廓仍可见

### 现象
截图里近处瓶子（PlasticBottle）外侧仍能看到瓶口那一圈内轮廓，按设计应看不到。

### 排查方向
1. 先确认该瓶 `PlasticBottle`（必要时比对 `DriftBottle`），定位瓶口/瓶颈处多出的内圈面。
2. 区分成因：
   - **材质/剔除层**：`TrashUnlit` Pass 为 `Cull Back`；确认是否存在法线朝内、本应被剔除的内壁面透出。可在材质或 shader 层面处理的（不影响其它垃圾物），给出最小改动。
   - **模型网格层**：FBX `isReadable: 0`，脚本读不到顶点；若问题是瓶口多余圆环面/法线翻转/双面壳，需要在 3D 源模型（Maya/FBX）里删面或翻法线。
3. 边界：
   - 不擅自修改 `Assets/Art/Environment/Trash/` 下 FBX 网格拓扑与 Maya 源文件。
   - 若结论是必须改 FBX 模型，在简报里明确写出：具体是哪个面/法线问题、建议的模型修法、需要用户在 Maya 侧处理，不要用材质 hack 硬盖。
   - 不要为了藏瓶口去调 TV/BOX 或其它垃圾物的材质参数。

## 五、明确不做（边界）
- 不改 TV/BOX 的 FBX 模型、Mesh、预制体结构、命中/开奖逻辑、广告位常量与调用方。
- 不动 Bag/Can/DriftBottle 等其它垃圾物的现有材质，除非任务 B 定位到必须共用的 shader 剔除项；若涉及 shader 本体改动，先在简报说明影响面。
- 不进 Play 截图、不提交 git、不打包。

## 六、验收标准
1. `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo` 0 error；存量豁免 warning（`TideWellPreview.cs` CS0649×7、`WxEditor` CS0414×1）不得新增。
2. 回读两个 AdFloat .mat：shader=TrashUnlit、参数与垃圾瓶一致、无 CharacterGlow 残留字段。
3. 任务 B 给出明确结论：成因（材质剔除 / 模型面 / 法线）、已做的处理或需用户在 Maya 侧处理的建议。
4. `Docs/工程工作记录.md` 追加一条：日期 + 主题 + 涉及文件 + 要点（TV/BOX 对齐口径、瓶口排查结论）+ 编译状态 + 待实机验收项。
5. 简报写清 TV/BOX 复制自哪个实际材质实例、瓶口问题结论与处理方式；未通过项贴原始文件内容/报错。
