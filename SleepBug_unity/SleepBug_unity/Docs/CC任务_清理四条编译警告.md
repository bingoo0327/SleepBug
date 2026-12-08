# CC 任务：清理潮涌井 / 音频脚本的四条编译警告

日期：2026-12-07
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这两个**）：

1. `Assets\Scripts\View\TideWellPreview.cs`
2. `Assets\Scripts\Core\SleepBugAudio.cs`

---

## 一、背景

Console 现有 4 条 warning（0 error），全是改版遗留的死代码 / 废弃字段，本次清理消除它们。**只删废弃项，不得改动仍在用的逻辑。**

## 二、逐条清理

### 1. CS0162 不可达代码 — `TideWellPreview.cs:500`

方法 `EnsureFlyerCargoLabel(Flyer f)`（约 L495–520）开头即 `return;`，下面整段是 Point2 改版后遗留的死代码。

- **删除整个 `EnsureFlyerCargoLabel` 方法**（含方法体内全部旧标签逻辑与注释掉的代码）。
- **删除两个调用点**：L2922 `EnsureFlyerCargoLabel(flyer);`、L3162 `EnsureFlyerCargoLabel(flyer);`。
- 调用点所在的 `Flyer` 初始化块、后续 `_flyers.Add` / `UpdateCargoLabels()` 等保持原样。

### 2. CS0414 废弃字段 `_cargo` — `TideWellPreview.cs:212`

- 删除类字段声明 `int _cargo;`（L212）。
- 删除唯一赋值 `_cargo = 0;`（L3371，紧邻 `_cargoBanked = 0;`，**后者保留**）。
- ⚠️ 注意区分：`Flyer.Cargo`（结构体成员，L129）仍在使用（`_cargoBanked += f.Cargo`、求和、`s.Target.Cargo++`、重置等），**绝对不能删**；本项只删类级字段 `_cargo`。

### 3. CS0414 废弃字段 `_settleHint` — `TideWellPreview.cs:228`

- 删除类字段声明 `Text _settleHint;`（L228）。
- 删除两处赋 null：L353 `_settleHint = null;`、L2154 `_settleHint = null;`。
- 全文件无读取，删除安全。

### 4. CS0414 废弃字段 `_sfxSuspectSilent` — `SleepBugAudio.cs:62`

- 删除字段声明 `bool _sfxSuspectSilent;`（L62）。
- 删除三处赋值：L238 `_sfxSuspectSilent = false;`、L436 `_sfxSuspectSilent = false;`、L765 `_sfxSuspectSilent = true;`。
- 三处所在方法的相邻逻辑（静音恢复、重置、一触顶判定）原样保留，只摘掉这一行。

## 三、必须保留、不得误删

- `Flyer.Cargo`、`Flyer.CargoLabel` 结构体成员及其全部读写逻辑。
- `_cargoBanked`、`_cargoLabel`、`_sfxPlayedSinceHealth`、`_oneShotsThisFrame` 等在用字段。
- 不重构无关代码、不改命名风格、不动无关空行；不修改 Prefab / 材质 / Shader；不进 Play、不截图。

## 四、验收标准

1. 编译 0 error；上述 4 条 warning 全部消除，无新增 warning（尤其无“未使用字段/方法”“缺少引用”类）。
2. 全仓检索：`EnsureFlyerCargoLabel`、`_settleHint`、`_sfxSuspectSilent` 无残留；类字段 `_cargo` 无残留（`Flyer.Cargo` 不算）。
3. `SleepBugAudio` 静音恢复 / 重置 / 一触顶限声逻辑保持原行为。
4. 控制台无新增 error / exception。
5. 输出：列出删除的字段/方法/调用点/赋值行号（旧 → 新），说明编译风险。
