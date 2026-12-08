# CC 任务 · 图鉴图标 150 + 修复 Face 被 prefab 锁在 80 + 摆动减速

## 背景（已定位）

实机上图标仍然小：`Resources/UI/Prefabs/MorphShopListRow.prefab` 里 `Icon` 与 `Icon/Face` 都是 **80×80**。上一轮运行时只改了 `Icon` 为 148，子节点 `Face` 仍是 prefab 里的固定 80，遮罩实际只画在 80 的 quad 上（线稿约 66），所以看起来没变大。

用户在 Inspector 里手动把 Face 改成 150 才看到正常大小。

## 一、`Assets/Scripts/View/MorphShopListRowView.cs` → `ApplyBioLayout()`

1. Icon 尺寸 `Ds(148f,148f)` → **`Ds(150f,150f)`**，位置保持 `(D(80f), 0f)`、pivot `(0.5,0.5)`、anchor 左中。
2. 在 `iconTf` 归一化之后，**强制 Face 拉伸铺满 Icon**（这是本任务的关键修复）：

```csharp
var faceTf = iconTf.Find("Face") as RectTransform;
if (faceTf != null)
{
    faceTf.anchorMin = Vector2.zero;
    faceTf.anchorMax = Vector2.one;
    faceTf.offsetMin = Vector2.zero;
    faceTf.offsetMax = Vector2.zero;
}
```

不要再设 Face 的 `anchoredPosition`/`sizeDelta`（拉伸后由 offset 决定），也不要改 Face 的 scale。

3. 摆动频率 `public float wobbleHz = 0.22f;` → **`0.11f`**（左右摆动整体慢 50%），`wobbleAmp = 15f` 不变，`Update()` 逻辑不变。

## 二、`Assets/Scripts/View/MorphShopPanel.cs` → `BuildListRowHierarchy`

`Icon` 的 `Ds(148f,148f)` → **`Ds(150f,150f)`**，位置 `(D(80f), 0f)` 不变。

（`Icon/Face` 在该方法里已经是 `Stretch(faceRt)` + offsets 0，保持原样。）

## 三、材质（已由主 Agent 改好，CC 不要动）

`Assets/Resources/Materials/M_CodexHolo_*.mat` 的 `_SheenSpeed` 已由 0.55 改为 **0.275**（扫光慢 50%），六份都已落盘。本任务**不要**再改材质。

## 四、验收

1. 编译 0 error（`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 无 `error CS`）。
2. `Docs/工程工作记录.md` 追加：

```
## 2026-12-03 图鉴图标 150、Face 拉伸修复、摆动与扫光减速
- 文件：MorphShopPanel.cs / MorphShopListRowView.cs / M_CodexHolo_*.mat（材质由主 Agent 改）
- 根因：prefab 里 Icon/Face 均为 80，运行时只改了 Icon 尺寸，Face 仍固定 80，遮罩实际画在 80 的 quad 上
- 要点：Icon 148→150；ApplyBioLayout 强制 Face anchor 0-1 + offsets 0 铺满父级；wobbleHz 0.22→0.11；材质 _SheenSpeed 0.55→0.275（六份）
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不进 Play、不截图。

## 五、禁止

- 不改 prefab 资源文件本身（只做运行时归一化）。
- 不改页签、ModalDim、事件图鉴、shader。
- 不改材质与其它资源。
