# 水母游戏 UI 分层资源

## 文件列表

| 文件 | 说明 | 使用方式 |
|------|------|----------|
| `01_background_underwater.png` | 纯水下背景（遗迹、光束、海草、鱼群），无任何前景元素 | 直接作为游戏背景层 |
| `02_small_jellyfish_decor.png` | 小水母装饰精灵（黑底） | 引擎中用 Additive/透明混合模式去除黑底，复制多个散布在场景中 |
| `03_title_art.png` | "深海助眠"标题美术字（黑底，含小水母图标+英文副标题+装饰弧线） | 标题层，Additive 混合去除黑底 |
| `04_button_click_start.png` | "点击开始"按钮装饰（黑底，含两侧横线+菱形） | 交互按钮层，Additive 混合去除黑底 |
| `05_HUD_ui_reference.html` | 游戏内 HUD UI 参考稿（顶部数字、右侧进度条、底部三按钮） | 浏览器打开预览，SVG 图标可直接导出使用 |

## 分层结构（从底到顶）

```
Layer 5: 底部小字（版本号 / 健康忠告）— 引擎内文字渲染
Layer 4: 底部三个圆形按钮 + 数字（5/5, 100.22M）— SVG 图标，见 HTML
Layer 3: 右侧竖进度条 + 奖杯 + 百分比 — SVG 线条，见 HTML
Layer 2: 顶部数字 "90000.00M" + 分隔线 — SVG，见 HTML
Layer 1: 中央主水母 — 使用你的 3D 模型（ShuiMu01），不使用 2D 贴图
Layer 0: 背景图 01_background_underwater.png
```

## 标题画面分层

```
Layer 4: 版本号 "Version 1.0.0" — 引擎文字
Layer 3: 标题美术字 03_title_art.png
Layer 2: 主水母（3D 模型，居中）
Layer 1: 小水母装饰 02_small_jellyfish_decor.png（散布在背景中）
Layer 0: 背景图 01_background_underwater.png
Layer 2.5: "点击开始"按钮 04_button_click_start.png
Layer 1.5: 8+ 适龄提示圆圈 — 引擎内绘制
```

## 黑底精灵处理说明

`02`、`03`、`04` 三张图为黑底发光素材，在 Unity/Unreal 中使用：
- **Unity**: Material 选 `Unlit/Transparent`，Rendering Mode 改 `Fade`，或用 `Additive` 混合模式
- **Unreal**: Blend Mode 选 `Additive` 或 `Transparent`
- 黑底会被发光效果自然叠加掉，不需要抠图
