# -*- coding: utf-8 -*-
"""奇观图 512 清晰化 v5（最终）：
- 按连通体各自还原雾化 F(y)，形状内 alpha≈F
- 吸附前对 shape 做 σ=1.0 几何平滑，消掉 256→512 的 2px 阶梯
- 只在边缘环带吸附；F<0.26 的深雾化区不吸附（避免底部亮点）
- 环带外逐像素保持原 alpha（内部灰阶体感、雾化曲线不变）
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v2_清晰化"
os.makedirs(OUT, exist_ok=True)

BAND_GATE = 0.018
BAND_DILATE = 5
SNAP_LO, SNAP_HI = 0.32, 0.68
FADE_GUARD = 0.26
SMOOTH_SIGMA = 1.0
UNSHARP = 0.45


def soft_ratio(al):
    """软过渡像素占比：越小越锐。"""
    sup = (al > 0.05).sum()
    return ((al > 0.15) & (al < 0.85)).sum() / max(sup, 1)


def process(al):
    H, W = al.shape
    comp, ncomp = ndimage.label(al > 0.08, structure=np.ones((3, 3)))
    F = np.zeros_like(al)
    for i in range(1, ncomp + 1):
        m = comp == i
        if m.sum() < 40:
            continue
        rows = np.where(m.any(axis=1))[0]
        f_row = np.zeros(H)
        for y in rows:
            f_row[y] = al[y][m[y]].max()
        f_row = ndimage.median_filter(f_row, size=7)
        f_row[rows] = ndimage.gaussian_filter1d(f_row[rows], 6)
        valid = rows[f_row[rows] > 0.02]
        if len(valid) == 0:
            continue
        f_safe = np.interp(np.arange(H), valid, f_row[valid])
        ys, xs = m.nonzero()
        F[ys, xs] = f_safe[ys]

    shape = np.clip(al / np.where(F > 0.02, F, 1.0), 0, 1)
    smooth = ndimage.gaussian_filter(shape, SMOOTH_SIGMA)

    gy = ndimage.sobel(smooth, axis=0)
    gx = ndimage.sobel(smooth, axis=1)
    g = np.hypot(gx, gy) / 8.0
    band = ndimage.binary_dilation(g > BAND_GATE, iterations=BAND_DILATE) & (F > FADE_GUARD)

    snapped = np.clip((smooth - SNAP_LO) / (SNAP_HI - SNAP_LO), 0, 1)
    snapped = snapped * snapped * (3 - 2 * snapped)
    snapped = ndimage.gaussian_filter(snapped, 0.55)   # 吸附后补 1px 级抗锯齿

    shape_c = shape.copy()
    shape_c[band] = snapped[band]
    out = np.clip(shape_c * F, 0, 1)
    out[shape_c < 0.05] = 0.0
    return out, F, band


rows = []
for name in sorted(f for f in os.listdir(SRC) if f.endswith(".png")):
    im = Image.open(os.path.join(SRC, name)).convert("RGBA")
    al = np.asarray(im).astype(np.float32)[..., 3] / 255.0
    new, F, band = process(al)

    out = np.ones((im.height, im.width, 4), dtype=np.uint8) * 255
    out[..., 3] = np.clip(new * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(out, "RGBA").save(os.path.join(OUT, name))

    interior = ndimage.binary_erosion(al > 0.55, iterations=6)
    inner_diff = np.abs(new - al)[interior].mean() if interior.any() else 0.0
    rows.append((name, soft_ratio(al), soft_ratio(new), inner_diff, band.sum() / max(1, (al > 0.05).sum())))

print(f"{'file':28s} {'原软边占比':>10s} {'新软边占比':>10s} {'锐度提升':>8s} {'内部改动':>9s} {'环带%':>7s}")
for n, b, a, d, r in rows:
    print(f"{n:28s} {b:10.2%} {a:10.2%} {(b / max(a, 1e-9)):7.2f}x {d:9.4f} {r:7.1%}")

SAMPLES = ["wonder_ab_pillar.png", "wonder_tw_freighter.png",
           "wonder_sl_coral.png", "wonder_ut_ridge.png"]
CROP, Z, GAP, HDR = 256, 2, 20, 34
TILE = CROP * Z
Wc = GAP + TILE * 2 + GAP
Hc = GAP + (TILE + HDR) * len(SAMPLES) + GAP
top = np.array([6, 34, 56], dtype=np.float32)
bot = np.array([2, 8, 14], dtype=np.float32)
grad = np.zeros((Hc, Wc, 3), dtype=np.uint8)
for y in range(Hc):
    t = y / (Hc - 1)
    grad[y, :, :] = (top * (1 - t) + bot * t).astype(np.uint8)
sheet = Image.fromarray(grad, "RGB").convert("RGBA")
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 20)
except Exception:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 20)
draw = ImageDraw.Draw(sheet)
for i, n in enumerate(SAMPLES):
    y0 = GAP + i * (TILE + HDR)
    for j, (src, label) in enumerate([(SRC, "原图 512（256 放大）"), (OUT, "清晰化 512")]):
        im = Image.open(os.path.join(src, n)).convert("RGBA")
        cx, cy = im.width // 2, im.height // 2
        crop = im.crop((cx - CROP // 2, cy - CROP // 2, cx + CROP // 2, cy + CROP // 2))
        crop = crop.resize((TILE, TILE), Image.NEAREST)
        sheet.alpha_composite(crop, (GAP + j * TILE, y0))
        draw.text((GAP + j * TILE + 4, y0 + TILE + 6),
                  f"{n.replace('wonder_', '').replace('.png', '')}  {label}",
                  font=font, fill=(228, 238, 246, 255))
sheet_path = os.path.join(OUT, "对比_原图vs清晰化.png")
sheet.convert("RGB").save(sheet_path)
print("sheet:", sheet_path, sheet.size)




