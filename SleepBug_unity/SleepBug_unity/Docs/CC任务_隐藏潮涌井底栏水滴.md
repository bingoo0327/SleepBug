# CC 任务：隐藏潮涌井三处 Shell 界面的底栏水滴余额

## 背景
潮涌井玩法的门帘、技能库列表、技能升级确认弹窗，底部正下方常驻一个水滴图标 + 水滴余额数字。
用户要求：**这三处界面不再显示水滴余额**。局内 HUD 中上的水滴计数、结算页中央水滴是本局得分反馈，**保留不动**；主玩法形态商城、设置弹窗的底栏水滴也**保留不动**。

## 工程
- 目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 脚本根：`Assets\Scripts`

## 允许修改的文件（仅这两个）
1. `Assets\Scripts\View\TideCurtainPanel.cs`
2. `Assets\Scripts\View\TideSkillPanel.cs`

## 具体改动
把下面三处 `UiModalHost.Page` 定义里的 `ShowFooter = true` 改为 `ShowFooter = false`：

| 文件 | 位置 | 页面 |
|---|---|---|
| `TideCurtainPanel.cs` | 约 L47，`Id = "tide"`（潮涌井门帘） | 门帘 |
| `TideSkillPanel.cs` | 约 L265，`Id = "skill"`（技能库列表） | 技能库列表 |
| `TideSkillPanel.cs` | 约 L656，`Id = "skill-up-" + id`（技能升级确认弹窗） | 升级弹窗 |

## 机理说明（已核对，供你判断，不要改动通用逻辑）
- footer 容器在 `UiModalShell.cs` L259-283 构建，**内部只有** Drop 图标（`footerDropIcon`）+ `DropCount` 文字（`footerDropText`），没有其它按钮或常驻元素。
- `ApplyOptions`（`UiModalShell.cs` L331-332）按 `ShowFooter` 显隐 footer；L345-353 会在无 footer 时把 content 底部留白自动切到紧凑的 `ContentBottom=100f`，无需你手动调留白。
- 因此只改布尔值即可，footer 隐藏后内容底部留白由 Shell 既有逻辑接管。

## 严格约束（不许顺手扩展）
- **不要**改 `MorphShopPanel.cs`、`SettingsPanel.cs` 的 `ShowFooter`（主玩法商城/设置仍显示水滴）。
- **不要**删 `RefreshFooterDrops()` 方法及其调用，也不要删 `UiModalHost.RefreshFooterDrops`：footer 隐藏后给 inactive 节点写 text 无副作用，保留这些逻辑避免误删其它引用。
- **不要**动 `TidePlayHudView.cs`（局内中上水滴计数）、`TideSettleHudView.cs`（结算中央水滴）。
- **不要**改 `UiModalShell.cs` / `UiModalShellView.cs` / `UiModalHost.cs` 的通用 Shell 逻辑。
- 不引入新 API；保持微信 WebGL 兼容；不留下未使用字段/方法导致新警告。

## 验收标准
1. 上述三处 `ShowFooter` 均为 `false`，其余页面 `ShowFooter` 不变。
2. 编译 0 error、0 新增 warning。
3. 改完在简报里列出：每处改动的文件 + 行号 + 前后取值。
