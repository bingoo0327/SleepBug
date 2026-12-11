# CC任务：底栏三按钮点击音更换为「06_海沙轻点.wav」

## 日期
2026-12-08

## 背景
底栏三个功能按钮（水滴→商城、潮涌井→潮涌面板、设置→设置面板）的点击音当前使用 `sb_ui_tap.wav`（上一轮由 `02_水滴落下.wav` 覆盖）。用户现要求改用新样音 `06_海沙轻点.wav`。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许改动的精确文件清单
1. **覆盖素材**：把
   - 源：`I:\NewWork2026\SleepBug\音效样音_20261207_深海点击\06_海沙轻点.wav`
   - 目标：`Assets/Resources/Audio/Sfx/sb_ui_tap.wav`
   以源文件二进制原样覆盖目标 wav（两文件参数已核对一致：PCM16 / 44100Hz / 立体声 / 0.28s / data 49392B，无需转码）。
2. **保留 meta，不要重建**：`Assets/Resources/Audio/Sfx/sb_ui_tap.wav.meta` 必须原样保留，尤其：
   - `guid: c787c915e2cbe8a448e7bd9510805199` 不变；
   - `preloadAudioData: 1` 等导入设置不变；
   - 不得删除、不得重新生成、不得改动 meta 内任何字段。

## 明确不要做
- 不改任何 `.cs` 脚本（`SleepBugAudio.cs` 等一律不动）。
- 不调整点击音量数值、不改动 SFX 预热清单与总线口径（上一轮已落地：Tap 音量 0.50，`_ui`/`_drop` 启动预热入缓存，本次沿用）。
- 不动其它任何音效文件、不替换其它样音、不重构无关资源。
- 不提交 git。

## 验收标准
1. 覆盖后 `sb_ui_tap.wav` 与源样音字节一致（49392B 音频数据，0.28s，PCM16/44100/立体声），非静音。
2. `sb_ui_tap.wav.meta` guid 仍为 `c787c915e2cbe8a448e7bd9510805199`，preloadAudioData=1。
3. 工程编译 0 error（CS），无新增 warning CS；存量豁免 warning 维持原状。
4. 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期 + 主题 + 涉及文件 + 要点 + 验证状态。

## 备注
- 本任务仅素材替换，运行时 Tap() 接口仍指向 `sb_ui_tap`，映射链路无需改动。
- UI 实机听感由用户在游戏内验收，CC 不进 Play 截图。
