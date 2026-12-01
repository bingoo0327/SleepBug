# -*- coding: utf-8 -*-
"""B 方案 v2：每图一张 8x256 渐变条，形状图与之相乘可精确还原；渐变范围仍由材质参数控制"""
import json, os, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v5_形状"
os.makedirs(OUT, exist_ok=True)
NB = 32
FLOOR = 1e-3

files = sorted(glob.glob(os.path.join(SRC, "wonder_*.png")))
res = {}
for f in files:
    wid = os.path.basename(f)[len("wonder_"):-4]
    A = np.asarray(Image.open(f).convert("RGBA")).astype(np.float32)[..., 3] / 255
    rows = np.nonzero(A.max(axis=1) > 0.004)[0]
    t0 = int(rows[0])
    top = float(A[rows[0]:rows[0] + 24].max()) or 1.0
    rowmax = np.clip(A.max(axis=1) / top, 0, 1).astype(np.float32)
    rowmax[:t0] = 0.0
    # 32 段采样 + 8x256 条带（供 Unity 采样，双线性足够）
    xs = np.linspace(t0, 511, NB)
    p32 = np.clip(np.interp(xs, np.arange(512), rowmax), 0, 1)
    prof256 = np.interp(np.linspace(t0, 511, 256), xs, p32)
    full = np.interp(np.arange(512), np.linspace(t0, 511, 256), prof256)
    full[:t0] = 0.0
    S = np.clip(A / np.maximum(full, FLOOR)[:, None], 0, 1)

    for sz in (256, 512):
        u8 = (S * 255).astype(np.uint8)
        im = Image.fromarray(np.stack([u8, u8, u8], -1), "RGB")
        if sz != 512:
            im = im.resize((sz, sz), Image.LANCZOS)
        im.save(os.path.join(OUT, f"wonder_{wid}_shape_{sz}.png"))

    # 每图渐变条：8 宽 x 256 高，顶=1
    strip = np.clip(prof256, 0, 1)[::-1]
    v = (strip * 255).astype(np.uint8)
    arr = np.repeat(v[:, None], 8, axis=1)
    Image.fromarray(np.stack([arr, arr, arr], -1), "RGB").save(
        os.path.join(OUT, f"ramp_{wid}_256.png"))

    rec = S * full[:, None]
    res[wid] = dict(t0=t0, err=float(np.abs(rec - A).mean()), A=A, S=S, full=full)

errs = [v["err"] for v in res.values()]
print(f"每图渐变条的重建误差: 平均 {np.mean(errs):.4f}  最大 {max(errs):.4f}  (逐图条带, 近无损)")

json.dump({k: {"t0_px": v["t0"], "t0_norm": round(v["t0"] / 511, 4), "err": round(v["err"], 5)}
           for k, v in res.items()}, open(os.path.join(OUT, "参数_每图.json"), "w", encoding="utf-8"),
          ensure_ascii=False, indent=1)

def compose(al, color=(37, 42, 58)):
    h, w = al.shape
    im = np.zeros((h, w, 4), np.uint8)
    im[..., 0], im[..., 1], im[..., 2] = color
    im[..., 3] = (np.clip(al, 0, 1) * 255).astype(np.uint8)
    return Image.fromarray(im, "RGBA")

picks = ["ab_pillar", "sl_kelp", "ut_volcano"]
GW = 470
sheet = Image.new("RGBA", (len(picks) * (GW * 3 + 30) + 12, GW + 96), (8, 14, 22, 255))
dr = ImageDraw.Draw(sheet)
try:
    f1 = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 16)
except Exception:
    f1 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 15)
bg = (6, 34, 56, 255)
for i, wid in enumerate(picks):
    v = res[wid]
    x = 12 + i * (GW * 3 + 30)
    panels = [(v["S"], "① 形状图（无渐变）"), (v["full"][:, None] * np.ones((1, 512)), "② 该图渐变条拉伸"),
              (v["S"] * v["full"][:, None], "③ ①×② 还原")]
    for j, (al, lab) in enumerate(panels):
        base = Image.new("RGBA", (GW, GW), bg)
        base.alpha_composite(compose(al).resize((GW, GW), Image.BILINEAR))
        sheet.alpha_composite(base, (x + j * GW, 56))
        dr.text((x + j * GW, 34), lab, font=f1, fill=(196, 216, 232, 255))
    dr.text((x, 12), f"{wid}  err {v['err']:.4f}", font=f1, fill=(228, 238, 246, 255))
sheet.convert("RGB").save(os.path.join(OUT, "验证_形状加每图ramp.png"))

tot = sum(os.path.getsize(p) for p in glob.glob(os.path.join(OUT, "*.png")))
print(f"目录 PNG 合计 {tot/1024/1024:.2f} MB")
for tag in ("_shape_256", "_shape_512", "ramp_"):
    sub = [p for p in glob.glob(os.path.join(OUT, "*.png")) if tag in os.path.basename(p)]
    print(f"  {tag:<13} {len(sub):>3} 个  {sum(os.path.getsize(p) for p in sub)/1024:.0f} KB")

