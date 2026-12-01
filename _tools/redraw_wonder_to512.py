# -*- coding: utf-8 -*-
"""重绘图 → 512 alpha：轮廓取自重绘（干净锐利），雾化曲线逐行直接采样原图（保证一模一样）。"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
RAWD = r"I:\NewWork2026\SleepBug\奇观素材\素材v3_重绘\_raw"
SHARP = r"I:\NewWork2026\SleepBug\奇观素材\素材v2_清晰化"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v3_重绘"
os.makedirs(OUT, exist_ok=True)

PAIRS = [("wonder_ab_pillar.png", "raw_ab_pillar.png"),
         ("wonder_sl_coral.png", "raw_sl_coral.png")]
SIZE = 512


def bbox(m):
    y, x = np.nonzero(m)
    return x.min(), y.min(), x.max(), y.max()


def build(raw_path, orig_al):
    g = np.asarray(Image.open(raw_path).convert("L")).astype(np.float32) / 255.0
    g = ndimage.gaussian_filter(g, 1.2)
    m = g > 0.5
    lab, n = ndimage.label(m)
    if n > 1:
        sizes = ndimage.sum(m, lab, range(1, n + 1))
        keep = np.zeros_like(m)
        for i in np.argsort(sizes)[::-1][:5]:
            if sizes[i] > 500:
                keep |= (lab == (i + 1))
        m = keep
    m = ndimage.binary_fill_holes(m)

    ob = bbox(orig_al > 0.12)         # 含雾化尾部的完整支撑
    nb = bbox(m)
    ow, oh = ob[2] - ob[0] + 1, ob[3] - ob[1] + 1

    crop = Image.fromarray((m[nb[1]:nb[3] + 1, nb[0]:nb[2] + 1] * 255).astype(np.uint8), "L")
    crop = crop.resize((ow, oh), Image.LANCZOS)
    soft = np.asarray(crop).astype(np.float32) / 255.0
    hard = (soft > 0.5).astype(np.float32)
    aa = ndimage.gaussian_filter(hard, 0.7)      # 1px 级抗锯齿
    aa = np.clip((aa - 0.15) / 0.7, 0, 1)

    canvas = np.zeros((SIZE, SIZE), np.float32)
    canvas[ob[1]:ob[1] + oh, ob[0]:ob[0] + ow] = aa

    # 雾化曲线：原图逐行最大值，按 canvas 行号直接采样
    fade = orig_al.max(axis=1)
    fade = ndimage.median_filter(fade, 5)
    out = canvas * fade[:, None]
    return np.clip(out, 0, 1)


for orig_name, raw_name in PAIRS:
    im = Image.open(os.path.join(SRC, orig_name)).convert("RGBA")
    orig_al = np.asarray(im).astype(np.float32)[..., 3] / 255.0
    al = build(os.path.join(RAWD, raw_name), orig_al)

    rgba = np.ones((SIZE, SIZE, 4), dtype=np.uint8) * 255
    rgba[..., 3] = np.clip(al * 255, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").save(os.path.join(OUT, orig_name))

    rows_new = int((al.max(axis=1) > 0.05).sum())
    rows_old = int((orig_al.max(axis=1) > 0.05).sum())
    print(f"{orig_name}: 覆盖 {((al>0.05).mean()):.3f} 行数 {rows_new}/{rows_old} 峰值 {al.max():.3f}")

CASES = [("wonder_ab_pillar.png", (60, 200, 260, 400), "岩柱"),
         ("wonder_sl_coral.png", (330, 120, 530, 320), "珊瑚")]
Z, GAP, HDR = 2, 20, 32
CW, CH = 200 * Z, 200 * Z
Wc = GAP + CW * 3 + GAP
Hc = GAP + (CH + HDR) * len(CASES) + GAP
g = np.zeros((Hc, Wc, 3), np.uint8)
tc = np.array([6, 34, 56], np.float32)
bc = np.array([2, 8, 14], np.float32)
for y in range(Hc):
    t = y / (Hc - 1)
    g[y, :, :] = (tc * (1 - t) + bc * t).astype(np.uint8)
sheet = Image.fromarray(g, "RGB").convert("RGBA")
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 18)
except Exception:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 18)
dr = ImageDraw.Draw(sheet)
for i, (n, box, label) in enumerate(CASES):
    y0 = GAP + i * (CH + HDR)
    for j, (d, tag) in enumerate([(SRC, "原 512（256放大）"), (SHARP, "数值锐化(不可用)"), (OUT, "重绘 512")]):
        im = Image.open(os.path.join(d, n)).convert("RGBA").crop(box).resize((CW, CH), Image.NEAREST)
        sheet.alpha_composite(im, (GAP + j * CW, y0))
        dr.text((GAP + j * CW + 4, y0 + CH + 6), f"{label} {tag}", font=font, fill=(228, 238, 246, 255))
p = os.path.join(OUT, "对比_原vs锐化vs重绘.png")
sheet.convert("RGB").save(p)
print("sheet:", p, sheet.size)

