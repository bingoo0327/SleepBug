# 潮涌体力：上限 3 / 2h 回 1 / 看视频不限次数 — CC 任务书

日期：2026-12-01
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这两个，其它一律不动**）：

1. `Assets\Scripts\Core\SleepBugSave.cs`
2. `Assets\Scripts\View\TideCurtainPanel.cs`

---

## 一、需求（已由用户拍板）

| 项 | 旧值 | 新值 |
|---|---|---|
| 体力上限 `TideStaminaMax` | 5 | **3** |
| 自然恢复 | 1 点 / 2 小时 | **不变**（`TideStaminaSeconds = 2*3600`） |
| 看视频恢复 | +1，每天限 2 次 | **+1，不限次数**（只受 3 点上限约束） |
| 单局消耗 | 1 点 | 不变 |

设计意图：体力整体更稀缺，广告不是主要来源（广告不保证随时可看），一天最多 3 局 + 看视频补到 3 点为止。

---

## 二、`SleepBugSave.cs` 逐条改动

### 1. 常量（约 L26–L29）

- `TideStaminaMax = 5` → `3`，注释改为：`/// <summary>潮涌体力上限（可玩次数）；2026-12-01 由 5 回落到 3，回到 doc18/35 的稀缺设计。</summary>`
- `TideStaminaSeconds = 2 * 3600;` **保持不动**（已满足 2h/点）。
- `TideStaminaVideoMaxPerDay = 2;` 及其注释 **删除**（改为不限次数）。
- 新增私有常量（放在 `TideStaminaMax` 附近）：

```csharp
/// <summary>旧版体力上限，仅用于「损坏存档是否仍可保留」的宽松判定；迁移/Clamp 会收敛到 TideStaminaMax。</summary>
const int TideStaminaLegacyMax = 5;
```

### 2. `Version = 9` → `10`，并追加迁移分支

`Migrate(SaveData d)` 里，在现有 `if (d.version < 9) {...}` 之后、`d.version = Version;` 之前插入：

```csharp
if (d.version < 10)
{
    // 2026-12-01 潮涌体力上限 5→3：老档按新上限收敛（Clamp 亦兜底）
    if (d.tideStamina > TideStaminaMax) d.tideStamina = TideStaminaMax;
    d.version = 10;
}
```

同时把 L218–L224 的 v4 分支注释改准确（**行为不变，仍为 `if (d.tideStamina >= 3) d.tideStamina = TideStaminaMax;`**）：

```csharp
// 历史迁移：当时的体力上限是 3→5，满体力抬到新上限；
// 2026-12-01 上限已回落到 3，本分支只对 v<4 老档生效且结果仍被 Clamp 收敛到 3。
```

### 3. `LooksSane()` 的体力判定（约 L333）

```csharp
if (d.tideStamina < 0 || d.tideStamina > TideStaminaLegacyMax) return false;
```

原因：老档剩余 4/5 点在改上限后必须仍被视为「可保留、可迁移」，否则校验和不匹配时会误清档。真正的收敛靠 `Migrate` 与 `Clamp`。

### 4. 看视频不限次数

- 删除方法 `TideStaminaVideoLeftToday()` 及其注释（约 L433–L439）。
- `TryGrantTideStaminaFromVideo()`：
  - 删除 `if (_data.tideStaminaVideoUsed >= TideStaminaVideoMaxPerDay) return false;`
  - 其余保持：满体力返回 `false`；成功时 `tideStaminaVideoUsed++`（**保留计数，仅作统计，不再设闸**）、`tideStamina = Mathf.Min(TideStaminaMax, tideStamina + 1)`、`Flush("tide-stam-video")`。
  - 方法注释改为：`/// 激励视频补 1 点体力（stub：直接发放）。满体力返回 false；不限每日次数。`
- `RefreshTideStaminaVideoDay()` 保留原样（继续按本地日切重置计数，供后续埋点）。
- `Clamp()` 里的 `tideStaminaVideoUsed/Day` 负值保护保留。

### 5. 不要动的地方

`RefreshTideStamina()`、`TideStaminaRegenRemainSeconds()`、`TrySpendTideStamina()`、`DebugFillTideStamina()`、`Clamp()` 的 `tideStamina` 钳制、校验和函数（`ComputeChecksum*`）全部保持原样。

---

## 三、`TideCurtainPanel.cs` 逐条改动

### 1. `OnStaminaClicked()`（约 L416–L455）

- 删除这两段：`int left = save.TideStaminaVideoLeftToday();` 和 `if (left <= 0) { SetStickyHint("今日看视频次数已用完，明天 0 点再来。", 3.5f); _videoConfirmArmed = false; return; }`
- 二次确认提示（原 L453）改为：

```csharp
SetStickyHint("看视频可 +1 体力。再点一次确认。", 5f);
```

- 其余逻辑（满体力提示、确认后 `TryGrantTideStaminaFromVideo()`、成功/失败提示）保持原样。

### 2. 不需要改的地方（已按常量动态显示，会自动变 3/3）

L173 初始文案、L511–L515 的 `"体力  s/max"` 与 `notFull` 判定、L521 恢复倒计时、L545 按钮文案。

---

## 四、硬约束

1. 只改上面两个文件，**不许**顺手改 Prefab、场景、材质、贴图、其它脚本、文档。
2. 不许重构、不许改命名风格、不许动格式化无关的空行。
3. 改完自查：全仓 `Assets\Scripts` 内不得再有 `TideStaminaVideoMaxPerDay`、`TideStaminaVideoLeftToday` 的引用。
4. 输出：逐个文件列出改动行（旧 → 新）与最终关键代码块，并说明是否有编译风险。
