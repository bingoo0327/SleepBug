# -*- coding: utf-8 -*-
"""量技能库描述文案的渲染宽度，确认不溢出技能框（诊断文字出框问题）。"""
from PIL import ImageFont

FONT = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\Font\NotoSansSC-Regular.otf"
BOX_W = 230.0     # 新 Desc 框宽（px，参考分辨率 750）
SIZE = 21         # 新 Desc 字号
LINE_H = SIZE * 1.2
BOX_H = 56.0

font = ImageFont.truetype(FONT, SIZE)
f23 = ImageFont.truetype(FONT, 23)


def verdict(w, box=BOX_W):
    if w <= box:
        return "OK"
    return "溢出 %.0fpx" % (w - box)


print("新描述（字号 %d，框 %.0f x %.0f，单行容量 %.0f px）" % (SIZE, BOX_W, BOX_H, BOX_W))
print("=" * 72)

for lv in (1, 3, 10, 20):
    p = round(30 + 2.5 * (lv - 1))
    n = 1 + (lv - 1) // 9
    d = 2 + (lv - 1) // 2
    h = max(1, 3 - (lv - 1) // 8)
    g = 1 + (lv - 1) // 7
    texts = [
        "撞白点时水泡更快",
        f"撞柱 {p}% 复制 {n} 颗",
        "吸附附近红垃圾",
        "重力更弱 更易升顶",
        f"撞柱变金球 每击 +{d}",
        f"撞满 {h} 下爆炸 每柱 +{g}",
    ]
    print(f"--- Lv{lv} ---")
    for t in texts:
        w = font.getlength(t)
        print("  %6.1f px  %-10s  %s" % (w, verdict(w), t))

print()
print("旧描述（字号 23，框 300 x 34.4 = 只容 1.2 行）")
print("=" * 72)
olds = [
    ("分裂泡", "撞分裂柱时 30% 起复制气泡，每级 +2.5%（Lv20 概率 77.5%）；Lv10 起一次分裂 2 颗、Lv19 起 3 颗"),
    ("琥珀球", "撞到琥珀柱后变金球，金球每击 +2 起、每 2 级 +1（Lv10=+6 / Lv20=+11）"),
    ("爆炸球", "撞满次数触发爆炸：Lv1 需 3 下、Lv9 起 2 下、Lv17 起 1 下；爆炸半径随等级扩大至 Lv20 全屏；范围内每根圆柱 +1 起，Lv8 起 +2、Lv15 起 +3"),
]
for name, t in olds:
    w = f23.getlength(t)
    print("  %s: %.0f px = %.1f 行(300宽) = 需 %.0f px 高(行高27.6)，框只有 34.4 px"
          % (name, w, w / 300.0, (w / 300.0) * 23 * 1.2))
