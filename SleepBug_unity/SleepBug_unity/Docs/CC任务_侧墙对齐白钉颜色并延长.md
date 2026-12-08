# CC 任务：潮涌井左右侧墙对齐白钉颜色 + 上下延长 20%

日期：2026-12-07
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这一个**）：

- `Assets\Scripts\View\TideWellPreview.cs`

不改 Prefab、不改材质文件、不改碰撞/反弹逻辑。

---

## 一、现状梳理（已核实）

### 白钉（普通白点）
- 运行时材质 `_cylMat`，色值 `new Color(0.92f, 0.97f, 1f, 1f)`（L547）。
- prefab `Resources/TideWell/TideWellBoard.prefab` 里白点与墙原本引用同一个缺失/内置默认材质 guid；代码 `BuildBoardFromPrefab` 已把普通白点 `sharedMaterial` 强制覆盖为 `_cylMat`（L881–886）。

### 左右墙（WallL / WallR）
- **prefab 路径**：墙是 TideWellBoard 根节点直接子节点，`inst.transform.Find("WallL")` / `Find("WallR")` 可取到；当前 `position=(±3.02, 4.85, 0)`、`scale=(0.22, 9.7, 0.55)`，材质仍是 prefab 里那个缺失默认材质，**未被代码覆盖**。
- **回退路径**：`BuildBackdropAndWalls()`（L896）用 `_wallMat`（L546，浅蓝 `0.75,0.88,0.95,1`）建墙；`wallH = ScoreWallY + 0.5f = 9.7`，`MakeWall` 位置 `y=wallH*0.5`、`scale.y=wallH`。
- 弹珠左右/底部反弹由代码硬判定（`halfW` / `BallReadyY`），墙只是视觉体；延长墙体**不改动**任何碰撞判定。

## 二、改动内容

### 1. 墙颜色与白钉一致（两条路径统一）

- `_cylMat` 先创建；`_wallMat` **复用 `_cylMat` 同一实例**，不再单独 `MakeColorMat` 浅蓝材质：
  ```csharp
  _cylMat = MakeColorMat(new Color(0.92f, 0.97f, 1f, 1f));
  _wallMat = _cylMat;   // 侧墙与普通白点同色，后续改白钉色墙自动跟随
  ```
  （注意 `_wallMat` 字段类型为 `Material`，共享实例即可；保持字段声明不变。）

### 2. 墙体上下对称延长 20%

- 新增常量（放在 CylR/CylLen 等常量区附近）：
  ```csharp
  const float WallHeightMul = 1.2f;   // 侧墙高度在基高基础上上下对称延长 20%
  ```
- 墙基高 `wallBaseH = ScoreWallY + 0.5f`（=9.7，与现状一致）；实际墙高：
  ```csharp
  float wallH = (ScoreWallY + 0.5f) * WallHeightMul;   // 9.7 × 1.2 = 11.64
  ```
- **回退路径** `BuildBackdropAndWalls`：`wallH` 用上式；`MakeWall("WallL"/"WallR", pos=(±wallX, wallH*0.5, 0), scale=(0.22, wallH, 0.55), visible:true)` 跟随新 `wallH`。`ScoreWall`（隐藏体）不动。
- **prefab 路径** `BuildBoardFromPrefab`：实例化 `inst` 后，对 `Find("WallL")`、`Find("WallR")` 两个 Transform（找不到则跳过、不报错）：
  - `GetComponent<MeshRenderer>().sharedMaterial = _cylMat;`（覆盖 prefab 缺失材质引用）；
  - `localScale = new Vector3(0.22f, wallH, 0.55f)`；
  - `localPosition = new Vector3(原 x, wallH * 0.5f, 0f)`（左右 x 保持 prefab 原值 ±3.02，不要改 x/z）。
  - 可在该方法内局部计算 `wallH`，或复用与回退路径同一表达式；不要引入新字段。

### 3. 几何口径（对称延长）

- 原墙覆盖 y∈[0, 9.7]；延长后覆盖 y∈[-0.97, 11.64]，中心 y=5.82。上下两端各外伸约 0.97（基高的 10%），总高 +20%。
- 侧墙厚度 `scale.x=0.22`、纵深 `scale.z=0.55`、左右 x 位置均保持现状，只改高度与材质。

## 三、不许做

- 不改 `TideWellBoard.prefab`、不改任何 `.mat` 文件；不新增材质。
- 不动 `ScoreWall`、`Backdrop`、柱体/技能柱、弹珠反弹边界、得分判定、收集角光点等逻辑。
- 不改 `_cylMat` 自身色值；不重构无关代码；不进 Play、不截图、不提交 git。

## 四、验收标准

1. 仅 `TideWellPreview.cs` 改动；`_wallMat` 与 `_cylMat` 同实例；两条路径墙高均为 `(ScoreWallY+0.5)×1.2 = 11.64`、中心 y=5.82。
2. 编译 0 error、0 新增 warning；无未使用字段/方法。
3. 输出：改动前后墙颜色/高度/位置对照、prefab 与回退两条路径各自落点、编译风险与视觉提示（墙上端 11.64 高于背板 10.0，实机若露背景再回调倍率）。
