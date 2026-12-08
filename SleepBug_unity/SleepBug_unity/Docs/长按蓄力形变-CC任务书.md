长按蓄力时水母现在完全不动（Charge 播完冻在 0.98，位置和旋转都不更新），要在蓄力期间加一层程序化的“活体形变”：持续微幅歪头 + 无限趋近的 Y 轴压缩 + 到一半压缩后开始下沉；松手立刻回正并播 Up。

只改 `Assets\Scripts\View\JellyViewController.cs`，不动任何 controller、不动相机。

一、常量与字段（放在 `camLeadFade` 等常量附近、`_idleHandoff` 附近）
```
const float HoldSquashMax = 0.2f;        // 压缩量上限（scaleY 最低 = 1-0.2 = 0.8，不会压扁）
const float HoldSquashTau = 1.6f;        // 趋近时间常数
const float HoldSinkStart = 0.1f;        // 压缩量到 0.1 才开始下沉
const float HoldSinkMax   = 0.5f;        // 下沉上限（世界单位）
const float HoldSinkTau   = 1.2f;
const float HoldRecoverTau = 0.15f;      // 松手回正
const float HoldRollDeg   = 2.2f;        // 歪头最大角度
const float HoldRollHz    = 0.85f;       // 歪头频率
```
```
Vector3 _baseScale = Vector3.one;   // Spawn 时记下 VisualScale*ScaleMul 的结果
float _holdDeformT;   // 蓄力计时
float _holdSquash;    // 当前压缩量 0–0.2
float _holdSink;      // 当前下沉 0–0.5
float _holdSinkT;     // 下沉计时
```

二、Spawn 里（约 137–147 行，`localScale = Vector3.one * scale` 之后、`_basePos = ...` 附近）
`_baseScale = _instance.transform.localScale;`，并把 `_holdDeformT/_holdSquash/_holdSink/_holdSinkT` 全部清零。

三、新增两个方法
```
void TickHoldDeform()
{
    float dt = Time.deltaTime;
    bool charging = _phase == Phase.Charge && _fingerDown;
    if (charging)
    {
        _holdDeformT += dt;
        float s = 1f - Mathf.Exp(-_holdDeformT / HoldSquashTau);   // 0→1，永不到 1
        _holdSquash = HoldSquashMax * s;                            // →0.2，永不超
        if (_holdSquash >= HoldSinkStart) _holdSinkT += dt;         // 压缩过 0.1 才开始下沉
        _holdSink = HoldSinkMax * (1f - Mathf.Exp(-_holdSinkT / HoldSinkTau)); // →0.5，永不到
    }
    else
    {
        float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.02f, HoldRecoverTau));
        _holdSquash = Mathf.Lerp(_holdSquash, 0f, k);
        _holdSink   = Mathf.Lerp(_holdSink, 0f, k);
        if (_holdSquash < 0.002f) _holdSquash = 0f;
        if (_holdSink < 0.005f)   _holdSink = 0f;
        if (_holdSquash <= 0f) { _holdDeformT = 0f; _holdSinkT = 0f; }
    }
}

void ApplyHoldDeform()
{
    if (_instance == null) return;
    var tr = _instance.transform;
    tr.localScale = new Vector3(_baseScale.x, _baseScale.y * (1f - _holdSquash), _baseScale.z);
    tr.position += Vector3.down * _holdSink;
    float amp = HoldRollDeg * Mathf.Clamp01(_holdSquash / HoldSquashMax);
    if (amp > 0.01f)
    {
        float roll = Mathf.Sin(_holdDeformT * Mathf.PI * 2f * HoldRollHz) * amp;
        tr.rotation = tr.rotation * Quaternion.Euler(0f, 0f, roll);
    }
}
```

四、Update 接线
1. `SyncPhaseFromAnimator();` 之后、`if (_phase == Phase.Up)` 之前插 `TickHoldDeform();`。
2. `Phase.Up` 分支末尾（`FinishRise()` 判定之后、`return` 之前）调 `ApplyHoldDeform();`。
3. 在 `Phase.Up` 的 `else` 之前、Idle 段落之前，补一个 Charge 分支，让蓄力时位置也每帧写一次（避免旧位置僵死）：
```
else if (_phase == Phase.Charge)
{
    _instance.transform.position = _basePos + breathe;
    _instance.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
}
```
4. `Update()` 最末尾（Idle 的 position/rotation 之后）调 `ApplyHoldDeform();`。

五、约束
- 压缩只作用 Y 轴，X/Z 用 `_baseScale` 原值，绝不能用 `Vector3.one` 硬写（`VisualScale` 可能 !=1）。
- 歪头用 `tr.rotation * Quaternion.Euler(0,0,roll)` 叠加，不要覆盖已有 yaw。
- 不碰 Up 的三段式 ease、相机参数、controller、Idle 呼吸曲线。
- 不允许出现瞬移跳变。

六、收尾
1. 编译 0 error，不进 Play、不截图。
2. `Docs\工程工作记录.md` 就地更新今天条目（追加「长按蓄力程序化形变」一句），验证状态「编译 0 error、待实机验收」。
3. 回报：报新增方法行号、Charge 分支插入位置、编译结果。
