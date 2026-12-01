# -*- coding: utf-8 -*-
"""同一奇观：256 导入 vs 512 导入 的实机截图裁切对比（1:1 与 2x 各一组）。"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

A = r"I:\NewWork2026\SleepBug\_shots\prefab_ab_pillar_252a3a.png"
B = r"I:\NewWork2026\SleepBug\_shots\prefab_ab_pillar_512.png"
OUT = r"I:\NewWork2026\SleepBug\_shots\compare_pillar_256_vs_512.png"

# 两次随机构图不同，取各自的岩柱区域
BOX_A = (150, 820, 700, 1520)
BOX_B = (150, 880, 700, 1580)
W, H = 550, 700

Z = 2
CW, CH = 260 * Z, 260 * Z   # 2x 局部（取主峰左缘）
EDGE_A = (330, 940, 590, 1200)
EDGE_B = (330, 1000, 590, 1260)

sheet_w = W * 2 + 80
sheet_h = H + CH + 140
g = np.zeros((sheet_h, sheet_w, 3), np.uint8)
g[:, :, :] = (10, 16, 24)
sheet = Image.fromarray(g, "RGB").convert("RGBA")
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 20)
except Exception:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 20)
dr = ImageDraw.Draw(sheet)

a = Image.open(A).convert("RGBA").crop(BOX_A)
b = Image.open(B).convert("RGBA").crop(BOX_B)
sheet.alpha_composite(a.resize((W, H), Image.NEAREST), (20, 40))
sheet.alpha_composite(b.resize((W, H), Image.NEAREST), (40 + W, 40))
dr.text((20, 10), "256 导入（旧）", font=font, fill=(240, 244, 250, 255))
dr.text((40 + W, 10), "512 导入（现）", font=font, fill=(240, 244, 250, 255))

ea = Image.open(A).convert("RGBA").crop(EDGE_A).resize((CW, CH), Image.NEAREST)
eb = Image.open(B).convert("RGBA").crop(EDGE_B).resize((CW, CH), Image.NEAREST)
y2 = H + 70
sheet.alpha_composite(ea, (20, y2))
sheet.alpha_composite(eb, (40 + W, y2))
dr.text((20, y2 - 26), "同一位置 2 倍放大 —— 边缘过渡", font=font, fill=(240, 244, 250, 255))

sheet.convert("RGB").save(OUT)
print(OUT, sheet.size)
