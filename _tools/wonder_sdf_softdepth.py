# -*- coding: utf-8 -*-
"""验证「soft 随雾化深度变化」能否还原底部雾化轮廓（避免硬矩形）"""
import json
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders\wonder_ab_pillar.png"
SDF = r"I:\NewWork2026\SleepBug\奇观素材\素材v4_SDF\ab_pillar_sdf_256.png"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v4_SDF\对比_底部雾化_soft随深度.png"
NORM = 32

a = np.asarray(Image.open(SRC).convert("RGBA")).astype(np.float32)[..., 3] / 255
s = np.asarray(Image.open(SDF).convert("L")).astype(np.float32) / 255
s = np.asarray(Image.fromarray((s * 255).astype(np.uint8), "L").resize((512, 512), Image.BILINEAR)).astype(np.float32) / 255

rows = np.nonzero(a.max(axis=1) > 0.004)[0]
t0 = rows[0]
prof = a[np.arange(t0, 512)].max(axis=1)
prof = np.interp(np.linspace(0, 1, NORM), (np.arange(t0, 512) - t0) / max(1, 511 - t0), prof)

tt = np.clip((np.arange(512) - t0) / max(1, 511 - t0), 0, 1)
ramp = np.interp(tt, np.linspace(0, 1, NORM), prof)

SOFT_MIN, SOFT_MAX = 0.012, 0.06
soft = SOFT_MIN + (SOFT_MAX - SOFT_MIN) * np.clip(1.0 - ramp, 0, 1) ** 1.5

alpha = np.empty((512, 512), np.float32)
for y in range(512):
    sy = soft[y]
    t = np.clip((s[y] - (0.5 - sy)) / (2 * sy), 0, 1)
    alpha[y] = (t * t * (3 - 2 * t)) * ramp[y]

diff = float(np.abs(alpha - a).mean())
print("soft 随深度变化的还原误差:", round(diff, 4))

# 三栏：原图 / 固定软边（旧）/ 随深度软边（新）；都取底部 40% 区域 2x
BOX = (90, 300, 470, 512)
Z = 2
W, H = (BOX[2] - BOX[0]) * Z, (BOX[3] - BOX[1]) * Z
bg = (6, 34, 56, 255)
fixed = np.empty_like(alpha)
for y in range(512):
    t = np.clip((s[y] - (0.5 - 0.012)) / (2 * 0.012), 0, 1)
    fixed[y] = (t * t * (3 - 2 * t)) * ramp[y]

def to_img(al):
    im = np.zeros((512, 512, 4), np.uint8)
    im[..., :3] = 255
    im[..., 3] = (al * 255).astype(np.uint8)
    return Image.fromarray(im, "RGBA")

sheet = Image.new("RGBA", (W * 3 + 80, H + 80), (8, 14, 22, 255))
dr = ImageDraw.Draw(sheet)
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 18)
except Exception:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 18)
for i, (label, img) in enumerate([("原图", Image.open(SRC).convert("RGBA")),
                                  ("SDF 固定软边（有硬矩形）", to_img(fixed)),
                                  ("SDF soft 随雾化加深", to_img(alpha))]):
    base = Image.new("RGBA", (W, H), bg)
    base.alpha_composite(img.crop(BOX).resize((W, H), Image.NEAREST))
    sheet.alpha_composite(base, (20 + i * (W + 20), 46))
    dr.text((20 + i * (W + 20), 16), label, font=font, fill=(230, 240, 248, 255))
sheet.convert("RGB").save(OUT)
print("输出:", OUT, sheet.size)

