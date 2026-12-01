# -*- coding: utf-8 -*-
"""诊断底部过渡：原图 alpha / 当前 B 重建 / 软尾保留法 三者剖面对比"""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders\wonder_ab_pillar.png"
SH = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Art\Wonders2D\Shape\wonder_ab_pillar_shape.png"
RP = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Art\Wonders2D\Ramp\ramp_ab_pillar.png"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v5_形状\诊断_底部过渡.png"

A = np.asarray(Image.open(SRC).convert("RGBA")).astype(np.float32)[..., 3] / 255
S = np.asarray(Image.open(SH).convert("L")).astype(np.float32) / 255
r = np.asarray(Image.open(RP).convert("L")).astype(np.float32) / 255
ramp = np.interp(np.linspace(0, 1, 512), np.linspace(0, 1, r.shape[0]), r[:, 4])

now = S * ramp[:, None]                    # 当前做法：形状全除 + 乘 ramp
tail = ramp < 0.06                          # 软尾区间
fix = now.copy()
fix[tail] = A[tail]                         # 软尾直接取原 alpha

print("原 alpha 底部逐行 max:", [round(float(A[y].max()), 4) for y in range(440, 512, 8)])
print("当前 alpha 底部逐行 max:", [round(float(now[y].max()), 4) for y in range(440, 512, 8)])
print("软尾法 误差:", round(float(np.abs(fix - A).mean()), 4), " 当前做法 误差:", round(float(np.abs(now - A).mean()), 4))

BOX = (120, 380, 400, 512)
Z = 3
W, H = (BOX[2] - BOX[0]) * Z, (BOX[3] - BOX[1]) * Z

def comp(al):
    im = np.zeros((512, 512, 4), np.uint8)
    im[..., 0], im[..., 1], im[..., 2] = 37, 42, 58
    im[..., 3] = (np.clip(al, 0, 1) * 255).astype(np.uint8)
    return Image.fromarray(im, "RGBA")

bg = (6, 34, 56, 255)
sheet = Image.new("RGBA", (W * 3 + 80, H + 110), (8, 14, 22, 255))
dr = ImageDraw.Draw(sheet)
try:
    f1 = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 18)
except Exception:
    f1 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 17)
labels = [("原图（平滑渐隐到 0）", A), ("当前做法（462 行硬断）", now), ("软尾保留法（修）", fix)]
for i, (lab, al) in enumerate(labels):
    base = Image.new("RGBA", (W, H), bg)
    base.alpha_composite(comp(al).crop(BOX).resize((W, H), Image.BILINEAR))
    sheet.alpha_composite(base, (20 + i * (W + 20), 56))
    dr.text((20 + i * (W + 20), 22), lab, font=f1, fill=(228, 238, 246, 255))
sheet.convert("RGB").save(OUT)
print("出图:", OUT)
