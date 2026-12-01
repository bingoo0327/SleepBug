# -*- coding: utf-8 -*-
"""局部 3 倍特写验收图：只截边缘区域，看锯齿/断层/光晕。"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v2_清晰化"
CASES = [("wonder_ab_pillar.png", (60, 200, 260, 400), "岩柱 中段断层检查"),
         ("wonder_sl_coral.png", (330, 120, 530, 320), "珊瑚 枝条锯齿/光晕检查"),
         ("wonder_tw_freighter.png", (20, 300, 220, 500), "沉船 斜边台阶检查")]
Z = 3
CW, CH = 200 * Z, 200 * Z
GAP, HDR = 20, 32
Wc = GAP + CW * 2 + GAP
Hc = GAP + (CH + HDR) * len(CASES) + GAP
top = np.array([6, 34, 56], dtype=np.float32)
bot = np.array([2, 8, 14], dtype=np.float32)
grad = np.zeros((Hc, Wc, 3), dtype=np.uint8)
for y in range(Hc):
    t = y / (Hc - 1)
    grad[y, :, :] = (top * (1 - t) + bot * t).astype(np.uint8)
sheet = Image.fromarray(grad, "RGB").convert("RGBA")
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 18)
except Exception:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 18)
draw = ImageDraw.Draw(sheet)
for i, (n, box, label) in enumerate(CASES):
    y0 = GAP + i * (CH + HDR)
    for j, (src, tag) in enumerate([(SRC, "原"), (OUT, "新")]):
        im = Image.open(os.path.join(src, n)).convert("RGBA")
        im.crop(box).resize((CW, CH), Image.NEAREST)
        sheet.alpha_composite(im.crop(box).resize((CW, CH), Image.NEAREST), (GAP + j * CW, y0))
        draw.text((GAP + j * CW + 4, y0 + CH + 6), f"{label} {tag}", font=font,
                  fill=(228, 238, 246, 255))
p = os.path.join(OUT, "验收_3倍特写.png")
sheet.convert("RGB").save(p)
print(p, sheet.size)
