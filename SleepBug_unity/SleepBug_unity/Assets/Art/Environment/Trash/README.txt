# 垃圾模型投放说明

把 4 个 FBX 拖进本目录（已就位即可）：

| 文件名 | 对应种类 | 水滴 | 材质注意 |
|--------|----------|------|----------|
| `PlasticBottle.fbx` | bottle | 3 | 可多材质（瓶身/瓶盖） |
| `Can.fbx` | can | 5 | 1–2 材质 |
| `Bag.fbx` | bag | 8 | 通常 1 材质 |
| `DriftBottle.fbx` | driftBottle | 15 | 常 2–3 材质（玻璃/软木/信纸） |

**多材质会按槽保留**，接入时转成 `SleepBug/TrashUnlit`（不合并成一个材质）。

放好后 Unity 菜单：

**SleepBug → 接入垃圾 Prefab**

注意：`Resources/Environment/Trash` **只放 Prefab**，不要放同名 `.fbx`（否则运行时可能误加载模型导致丢材质）。源 FBX 只放在 `Art/Environment/Trash`。

输出：
- Prefab → `Assets/Resources/Environment/Trash/`
- 材质 → `Assets/Resources/Materials/Trash/M_{物品}_{部件}.mat`

| 材质 | 用途 |
|------|------|
| `M_PlasticBottle_Body` / `M_PlasticBottle_Cap` | 塑料瓶身 / 瓶盖 |
| `M_Can_Body` / `M_Can_Lid` | 易拉罐身 / 顶盖 |
| `M_Bag` | 袋 |
| `M_DriftBottle_Glass` / `_Cork` / `_Paper` | 漂流瓶玻璃 / 软木 / 信纸 |
