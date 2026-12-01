# -*- coding: utf-8 -*-
"""奇观 C 方案 v2：SDF(512/256) + 共享 ramp + 每张参数化雾化 + 保真度实测"""
import os
import json
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v4_SDF"
os.makedirs(OUT, exist_ok=True)

RANGE_PX = 40.0
NORM = 32


def split(path):
    a = np.asarray(Image.open(path).convert("RGBA")).astype(np.float32)[..., 3] / 255.0
    H = a.shape[0]
    comp, n = ndimage.label(a > 0.08, structure=np.ones((3, 3)))
    F = np.zeros_like(a)
    for i in range(1, n + 1):
        m = comp == i
        if m.sum() < 40:
            continue
        rows = np.where(m.any(axis=1))[0]
        f_row = np.zeros(H)
        for y in rows:
            f_row[y] = a[y][m[y]].max()
        f_row = ndimage.median_filter(f_row, 5)
        valid = rows[f_row[rows] > 0.02]
        if not len(valid):
            continue
        fs = np.interp(np.arange(H), valid, f_row[valid])
        ys, xs = m.nonzero()
        F[ys, xs] = fs[ys]
    return np.clip(a / np.where(F > 0.02, F, 1.0), 0, 1), a


def sdf_from(shape, size, alpha=None):
    mask = shape > 0.5
    # 雾化尾部：形状在该列截止后，只要原图还有可见 alpha，就沿列向下延伸到底
    if alpha is not None:
        H, W = mask.shape
        for x in range(W):
            col = mask[:, x]
            if not col.any():
                continue
            last = np.nonzero(col)[0][-1]
            vis = np.nonzero(alpha[:, x] > 0.02)[0]
            if len(vis) and vis[-1] > last:
                mask[last:vis[-1] + 1, x] = True
    d = ndimage.distance_transform_edt(mask) - ndimage.distance_transform_edt(~mask)
    norm = np.clip(0.5 + d / (2 * RANGE_PX), 0, 1)
    img = Image.fromarray((norm * 255).astype(np.uint8), "L")
    if size != norm.shape[0]:
        img = img.resize((size, size), Image.LANCZOS)
    return np.asarray(img).astype(np.float32) / 255


def profile(a, n=NORM):
    """渐变曲线按画布取值：从内容顶端一直到画布底边（底边就是 0），
    这样 shader 里 ramp 乘上去，底部自然归零，不需要形状去表达底边。"""
    rows = np.nonzero(a.max(axis=1) > 0.004)[0]
    t0 = rows[0]
    ys = np.arange(t0, a.shape[0])
    f = a[ys].max(axis=1)
    t = (ys - t0) / max(1, (a.shape[0] - 1) - t0)
    return np.interp(np.linspace(0, 1, n), t, f), t0 / a.shape[0], 1.0


def recon(sdf, soft=0.02):
    t = np.clip((sdf - (0.5 - soft)) / (2 * soft), 0, 1)
    return t * t * (3 - 2 * t)


files = sorted(f for f in os.listdir(SRC) if f.endswith(".png"))
report = []
for f in files:
    name = f.replace("wonder_", "").replace(".png", "")
    shape, a = split(os.path.join(SRC, f))
    s512 = sdf_from(shape, 512, a)
    s256 = sdf_from(shape, 256, a)
    s128 = sdf_from(shape, 128, a)
    for tag, arr in (("512", s512), ("256", s256), ("128", s128)):
        Image.fromarray((arr * 255).astype(np.uint8), "L").save(os.path.join(OUT, f"{name}_sdf_{tag}.png"))
    prof, t0, t1 = profile(a)
    # 保真度：SDF(512)+自身曲线 重建 vs 原图
    fade = np.interp(np.arange(512) / 511.0, [t0 + (t1 - t0) * x for x in np.linspace(0, 1, NORM)], prof)
    out = recon(s512, 0.02) * fade[:, None]
    err = float(np.abs(out - a).mean())
    report.append((name, err, t0, t1, prof))

print(f"{'file':14s}{'重建误差(均值|Δalpha|)':>22s}{'雾化起点':>10s}{'雾化终点':>10s}")
for n, e, t0, t1, _ in report:
    print(f"{n:14s}{e:22.3f}{t0:10.2f}{t1:10.2f}")
print("平均误差", round(float(np.mean([r[1] for r in report])), 3))

# 共享 ramp（各图曲线均值，按 0..1 内容高度）
R = np.mean([r[4] for r in report], axis=0)
rows = 256
ramp = np.zeros((rows, 8), np.uint8)
for y in range(rows):
    ramp[y, :] = int(round(R[int((rows - 1 - y) * (NORM - 1) / (rows - 1))] * 255))
Image.fromarray(ramp, "L").save(os.path.join(OUT, "ramp_共享渐变_256.png"))
json.dump({"curve_0top_to_1bottom": [round(float(x), 3) for x in R]},
          open(os.path.join(OUT, "ramp_参数.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("共享 ramp 曲线(顶→底):", np.round(R, 2).tolist())

# ---- 演示图：用 256 SDF + 自身曲线（等价于 shader 带参数）----
NAME = "ab_pillar"
orig = Image.open(os.path.join(SRC, f"wonder_{NAME}.png")).convert("RGBA")
s256 = np.asarray(Image.open(os.path.join(OUT, f"{NAME}_sdf_256.png")).convert("L")).astype(np.float32) / 255
s256up = np.asarray(Image.fromarray((s256 * 255).astype(np.uint8), "L").resize((512, 512), Image.BILINEAR)).astype(np.float32) / 255
rec = recon(s256up, 0.02)
prof_acc = [r for r in report if r[0] == NAME][0]
prof, t0, t1 = prof_acc[4], prof_acc[2], prof_acc[3]
fade = np.interp(np.arange(512) / 511.0, [t0 + (t1 - t0) * x for x in np.linspace(0, 1, NORM)], prof)
final = rec * fade[:, None]

W = 470
sheet = Image.new("RGBA", (W * 4 + 60, W + 100), (8, 14, 22, 255))
dr = ImageDraw.Draw(sheet)
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 19)
    font2 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 15)
except Exception:
    font = font2 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 17)


def on_bg(im, w, h):
    base = Image.new("RGBA", (w, h), (6, 34, 56, 255))
    base.alpha_composite(im.convert("RGBA").resize((w, h), Image.LANCZOS))
    return base


sdf_vis = Image.fromarray((np.clip(0.5 + (s256up - 0.5) * 3.0, 0, 1) * 255).astype(np.uint8), "L").convert("RGBA")
rec_img = Image.fromarray((rec * 255).astype(np.uint8), "L").convert("RGBA")
fin = np.ones((512, 512, 4), np.uint8) * 255
fin[..., 3] = (final * 255).astype(np.uint8)
fin_img = Image.fromarray(fin, "RGBA")

items = [("① 原图（RGBA 带渐变）", orig, "21 张源图现状：形状与雾化混在一个 alpha 里"),
         ("② SDF 256（灰度=到轮廓的距离）", sdf_vis, "中灰=轮廓，白=内部，黑=外部；与分辨率解耦"),
         ("③ 阈值重建（去掉雾化）", rec_img, "shader 里 smoothstep 取出轮廓，边缘数学级锐利"),
         ("④ 重建 + 共享 ramp（带参数）", fin_img, "雾化由 1×256 共享贴图给出，各奇观用参数对位")]
for i, (label, im, note) in enumerate(items):
    x = 20 + i * (W + 10)
    sheet.alpha_composite(on_bg(im, W, W), (x, 52))
    dr.text((x, 16), label, font=font, fill=(228, 238, 246, 255))
    dr.text((x, 30), note, font=font2, fill=(150, 176, 198, 255))
p = os.path.join(OUT, "原理_拆图示例.png")
sheet.convert("RGB").save(p)
print("原理图:", p, sheet.size)

# ---- 实机尺度对比：836px 宽下的原图 vs SDF 重建 ----
GAME_W = 836
oh = int(round(orig.height * GAME_W / orig.width))
a_view = Image.open(os.path.join(SRC, f"wonder_{NAME}.png")).convert("RGBA").resize((GAME_W, oh), Image.BILINEAR)
fin2 = Image.fromarray(fin, "RGBA").resize((GAME_W, oh), Image.BILINEAR)
bg = (6, 34, 56, 255)
cmp = Image.new("RGBA", (GAME_W * 2 + 30, oh + 70), (8, 14, 22, 255))
for i, (im, lab) in enumerate([(a_view, "原 512 PNG（游戏内 836px）"), (fin2, "SDF 256 + ramp（同尺寸）")]):
    base = Image.new("RGBA", (GAME_W, oh), bg)
    base.alpha_composite(im)
    cmp.alpha_composite(base, (10 + i * (GAME_W + 10), 48))
    dr2 = ImageDraw.Draw(cmp)
    dr2.text((10 + i * (GAME_W + 10), 20), lab, font=font, fill=(228, 238, 246, 255))
p2 = os.path.join(OUT, "对比_游戏内尺寸.png")
cmp.convert("RGB").save(p2)
print("尺寸对比:", p2, cmp.size)



