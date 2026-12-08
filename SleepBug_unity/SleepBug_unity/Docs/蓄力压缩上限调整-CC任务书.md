用户反馈 Y 轴压到 0.2 变形太狠，压缩上限改成 0.1（scaleY 最低 0.9）；下沉起点按比例跟着改到 0.05。

只改 `Assets\Scripts\View\JellyViewController.cs` 的两个常量，别动其它：
1. `const float HoldSquashMax = 0.2f;` → `0.1f`，注释改成「压缩量上限（scaleY 最低 0.9）」。
2. `const float HoldSinkStart = 0.1f;` → `0.05f`，注释保持「压缩量到 0.05 才开始下沉（上限的一半）」。
3. 其它常量（Tau 1.6 / 1.2、SinkMax 0.5、Recover 0.15、Roll 2.2° / 0.85Hz）与逻辑一律不动。

收尾：编译 0 error；`Docs\工程工作记录.md` 就地更新今天条目里「压缩量上限 0.2」为 0.1、下沉起点 0.05；不进 Play 不截图；回报行号与编译结果。
