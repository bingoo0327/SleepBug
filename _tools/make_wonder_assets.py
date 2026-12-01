# -*- coding: utf-8 -*-
"""奇观贴图素材：亮度转 alpha -> 参考现有素材的纵向渐变 -> 裁切 -> 512 归一化。
参考口径（实测 wonder_ut_ridge / coral / freighter）：顶部行带 alpha≈0.85，中段≈0.95，
自约 70% 高度开始衰减，80% 处≈0.40，最底≈0.13；RGB 恒为纯白。
"""
import os, io, urllib.request
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v1"
os.makedirs(OUT, exist_ok=True)
RAW = os.path.join(OUT, "_raw")
os.makedirs(RAW, exist_ok=True)

ITEMS = [
    ("reef_coral_01", "礁石+鹿角珊瑚", "https://aka.doubaocdn.com/s/L9J123chIj"),
    ("kelp_01",       "长叶海草",      "https://aka.doubaocdn.com/s/G2at4LCV7V"),
    ("kelp_02",       "羽状海草",      "https://aka.doubaocdn.com/s/0IDwSDiaQo"),
    ("kelp_03",       "簇生海草",      "https://aka.doubaocdn.com/s/hPlEfB8Ohz"),
    ("wreck_01",      "斜插沉船",      "https://aka.doubaocdn.com/s/r8dNxg3Uym"),
    ("wreck_02",      "沉船（带帆，备选）", "https://aka.doubaocdn.com/s/xlYl6RP4J7"),
]

RAMP_TOP, RAMP_END, GAMMA = 0.66, 0.10, 0.72

def smoothstep(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)

def download(url, path):
    req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
    with urllib.request.urlopen(req, timeout=60) as r:
        data = r.read()
    with open(path, "wb") as f:
        f.write(data)
    return Image.open(io.BytesIO(data)).convert("RGB")

def border_level(arr):
    b = 6
    edges = np.concatenate([arr[:b, :].ravel(), arr[-b:, :].ravel(),
                            arr[:, :b].ravel(), arr[:, -b:].ravel()])
    return float(np.median(edges))

def keep_main_components(alpha, thresh=0.12, min_ratio=0.02):
    """去掉纸纹/雾点这类零散小块，只保留主体（允许内部镂空线条）。"""
    from scipy import ndimage
    mask = alpha > thresh
    lab, n = ndimage.label(mask)
    if n == 0:
        return alpha
    sizes = ndimage.sum(mask, lab, range(1, n + 1))
    keep = [i + 1 for i, s in enumerate(sizes) if s >= sizes.max() * min_ratio]
    keep_mask = np.isin(lab, keep)
    keep_mask = ndimage.binary_dilation(keep_mask, iterations=1)
    return alpha * keep_mask

def process(src_img):
    img = src_img.resize((1024, 1024), Image.LANCZOS)
    a = np.asarray(img).astype(np.float32)
    lum = a.max(axis=2)

    bg = border_level(lum)
    # 生成图自带纸纹与主体投影（lum 40~80），用固定阈值把这两类低亮区域整体切掉
    lo = 118.0
    hi = 178.0
    alpha = np.power(np.clip((lum - lo) / max(1.0, hi - lo), 0, 1), GAMMA)

    # 把主体亮部推到 1.0
    p = np.percentile(alpha[alpha > 0.05], 92) if (alpha > 0.05).any() else 1.0
    alpha = np.clip(alpha / max(p, 1e-3), 0, 1)
    alpha = keep_main_components(alpha)

    # 纵向渐变：以「内容 bbox」为基准（不是整张画布），对齐参考约 66% 处开始衰减、最底 0.10
    h, w = alpha.shape
    rowmask = (alpha > 0.20).sum(axis=1) > max(2, int(w * 0.004))
    idx = np.nonzero(rowmask)[0]
    if len(idx) == 0:
        raise RuntimeError("empty alpha before ramp")
    y0, y1 = int(idx.min()), int(idx.max())
    y = np.clip((np.arange(h, dtype=np.float32) - y0) / max(1.0, float(y1 - y0)), 0, 1)[:, None]
    t = smoothstep((y - RAMP_TOP) / max(1e-3, 1.0 - RAMP_TOP))
    alpha = alpha * (1.0 - t * (1.0 - RAMP_END))

    alpha[alpha < 0.10] = 0.0
    alpha[alpha > 0.995] = 1.0

    rgba = np.ones((h, w, 4), dtype=np.uint8)
    rgba[..., :3] = 255
    rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA"), bg

def normalize(img, size=512, pad_ratio=0.04, bottom_margin=0.03):
    a = np.asarray(img)[..., 3]
    ys, xs = np.nonzero(a > 30)
    if len(xs) == 0:
        raise RuntimeError("empty alpha")
    crop = img.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    pad = int(round(max(crop.width, crop.height) * pad_ratio))
    canvas = Image.new("RGBA", (crop.width + pad * 2, crop.height + pad * 2), (255, 255, 255, 0))
    canvas.paste(crop, (pad, pad))
    inner = int(size * (1.0 - bottom_margin * 2))
    scale = min(inner / canvas.width, inner / canvas.height)
    nw, nh = max(1, int(round(canvas.width * scale))), max(1, int(round(canvas.height * scale)))
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    out.paste(canvas.resize((nw, nh), Image.LANCZOS), ((size - nw) // 2, size - nh - int(size * bottom_margin)))
    return out

def profile(img, bands=10):
    al = np.asarray(img)[..., 3].astype(np.float32) / 255.0
    ys, _ = np.nonzero(al > 0.05)
    y0, y1 = ys.min(), ys.max()
    out = []
    for k in range(bands):
        ya = int(y0 + (y1 - y0) * k / bands)
        yb = int(y0 + (y1 - y0) * (k + 1) / bands) + 1
        m = al[ya:yb, :]
        m = m[m > 0.05]
        out.append(round(float(m.mean()), 2) if m.size else 0.0)
    return out

results = []
for name, title, url in ITEMS:
    raw_path = os.path.join(RAW, name + "_raw.png")
    src = download(url, raw_path) if not os.path.exists(raw_path) else Image.open(raw_path).convert("RGB")
    rgba, bg = process(src)
    final = normalize(rgba)
    final.save(os.path.join(OUT, name + ".png"))
    prof = profile(final)
    results.append((name, title, os.path.join(OUT, name + ".png")))
    print(f"{name:14s} bg={bg:5.1f}  band_alpha={prof}")

# 预览板
S = 512; GAP = 26; COLS = 3
CELL_W = S + GAP; CELL_H = S + GAP + 46
rows = (len(results) + COLS - 1) // COLS
Wc, Hc = CELL_W * COLS + GAP, CELL_H * rows + GAP
top = np.array([6, 34, 56], dtype=np.float32)
bot = np.array([2, 8, 14], dtype=np.float32)
grad = np.zeros((Hc, Wc, 3), dtype=np.uint8)
for y in range(Hc):
    t = y / (Hc - 1)
    grad[y, :, :] = (top * (1 - t) + bot * t).astype(np.uint8)
sheet = Image.fromarray(grad, "RGB").convert("RGBA")
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 22)
except Exception:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 22)
draw = ImageDraw.Draw(sheet)
for i, (name, title, dst) in enumerate(results):
    c, r = i % COLS, i // COLS
    x, y = GAP + c * CELL_W, GAP + r * CELL_H
    sheet.alpha_composite(Image.open(dst).convert("RGBA"), (x, y))
    draw.text((x + 4, y + S + 10), f"{i+1}. {title}", font=font, fill=(228, 238, 246, 255))

sheet_path = os.path.join(OUT, "预览_合成演示.png")
sheet.convert("RGB").save(sheet_path)
print("sheet:", sheet_path, sheet.size)



