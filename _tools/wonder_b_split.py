# -*- coding: utf-8 -*-
"""B 方案：把 21 张奇观图拆成「纯形状」+ 一张共享 ramp，并量化重建误差"""
import json, os, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v5_形状"
os.makedirs(OUT, exist_ok=True)
NB = 32

files = sorted(glob.glob(os.path.join(SRC, "wonder_*.png")))
print("图数:", len(files))

info = {}
profs = []
for f in files:
    wid = os.path.basename(f)[len("wonder_"):-4]
    A = np.asarray(Image.open(f).convert("RGBA")).astype(np.float32)[..., 3] / 255
    rows = np.nonzero(A.max(axis=1) > 0.004)[0]
    t0 = int(rows[0])
    top = float(A[rows[0]:rows[0] + 24].max()) or 1.0
    prof = (A.max(axis=1) / top).astype(np.float32)
    prof[:t0] = 0.0
    prof = np.clip(prof, 0, 1)
    # 采样到 32 段（沿 t0..511）
    xs = np.linspace(t0, 511, NB)
    p32 = np.interp(xs, np.arange(512), prof)
    info[wid] = dict(t0=t0, t0n=round((t0) / 511, 4), top=round(top, 4), p32=p32.tolist(), A=A)
    profs.append(p32)

ramp32 = np.median(np.array(profs), axis=0)
ramp32[:2] = np.maximum(ramp32[:2], ramp32[2])
print("共享 ramp 32 段:", np.round(ramp32, 3).tolist())

# 共享 ramp 贴图：256 高、8 宽灰度竖条（顶部=1）
ramp_img = Image.new("RGB", (8, 256))
rp = np.interp(np.linspace(0, 1, 256), np.linspace(0, 1, NB), ramp32)[::-1]  # 顶行在上
px = ramp_img.load()
for y in range(256):
    v = int(round(np.clip(rp[y], 0, 1) * 255))
    for x in range(8):
        px[x, y] = (v, v, v)
ramp_img.save(os.path.join(OUT, "ramp_共享渐变_256.png"))

def shape_of(A, prof_full):
    d = np.maximum(prof_full, 1e-4)[:, None]
    return np.clip(A / d, 0, 1)

rows_out = []
for wid, d in info.items():
    A = d["A"]
    S = shape_of(A, np.clip(A.max(axis=1) / max(d["top"], 1e-4), 0, 1) * 0 + np.clip(
        np.interp(np.arange(512), np.linspace(d["t0"], 511, NB), np.array(d["p32"])), 0, 1))
    # 用 32 段插值出的逐行剖面做剥离（与共享 ramp 无关，保证形状干净）
    full = np.interp(np.arange(512), np.linspace(d["t0"], 511, NB), np.array(d["p32"]))
    full[:d["t0"]] = 0
    S = shape_of(A, np.maximum(full, np.where(np.arange(512) < d["t0"], 1e-4, full)))

    for sz in (256, 512):
        u8 = (np.clip(S, 0, 1) * 255).astype(np.uint8)
        im = Image.fromarray(np.stack([u8, u8, u8], -1), "RGB")
        if sz != 512:
            im = im.resize((sz, sz), Image.LANCZOS)
        im.save(os.path.join(OUT, f"wonder_{wid}_shape_{sz}.png"))

    # 重建：形状 × 共享 ramp（按 t0 对位）→ 与原 alpha 比较
    rmap = np.interp(np.linspace(0, 1, 512), np.linspace(0, 1, NB), ramp32[::-1])[::-1]
    yy = (np.arange(512) - d["t0"]) / max(1, 511 - d["t0"])
    rec_ramp = np.interp(np.clip(yy, 0, 1), np.linspace(0, 1, NB), ramp32)
    rec_ramp[np.arange(512) < d["t0"]] = 0
    rec = S * rec_ramp[:, None]
    err = float(np.abs(rec - A).mean())
    rows_out.append((wid, d["t0"], round(d["t0"] / 511, 3), err))

rows_out.sort(key=lambda r: -r[3])
print("\n共享 ramp 重建误差（从大到小，前 8）:")
for r in rows_out[:8]:
    print(f"  {r[0]:<16} t0={r[1]:>3} n={r[2]:<5} err={r[3]:.4f}")
errs = [r[3] for r in rows_out]
print(f"平均 err={np.mean(errs):.4f}  中位={np.median(errs):.4f}  最大={max(errs):.4f}")

json.dump({r[0]: {"t0_px": r[1], "t0_norm": r[2], "err": r[3]} for r in rows_out},
          open(os.path.join(OUT, "参数_每图雾化起点.json"), "w", encoding="utf-8"),
          ensure_ascii=False, indent=1)

# 对比图：取最差 2 张 + 岩柱，836px 宽并排（原图 / 形状×共享ramp）
def compose(A, color=(37, 42, 58)):
    h, w = A.shape
    im = np.zeros((h, w, 4), np.uint8)
    im[..., 0], im[..., 1], im[..., 2] = color
    im[..., 3] = (np.clip(A, 0, 1) * 255).astype(np.uint8)
    return Image.fromarray(im, "RGBA")

worst = [r[0] for r in rows_out[:2]]
picks = ["ab_pillar"] + [w for w in worst if w != "ab_pillar"][:2]
GW = 520
sheet = Image.new("RGBA", (len(picks) * (GW * 2 + 24) + 16, GW + 92), (8, 14, 22, 255))
dr = ImageDraw.Draw(sheet)
try:
    f1 = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 17)
except Exception:
    f1 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 16)
bg = (6, 34, 56, 255)
for i, wid in enumerate(picks):
    d = info[wid]
    A = d["A"]
    full = np.interp(np.arange(512), np.linspace(d["t0"], 511, NB), np.array(d["p32"]))
    full[:d["t0"]] = 0
    S = shape_of(A, np.maximum(full, np.where(np.arange(512) < d["t0"], 1e-4, full)))
    yy = (np.arange(512) - d["t0"]) / max(1, 511 - d["t0"])
    rec_ramp = np.interp(np.clip(yy, 0, 1), np.linspace(0, 1, NB), ramp32)
    rec_ramp[np.arange(512) < d["t0"]] = 0
    rec = S * rec_ramp[:, None]
    x = 12 + i * (GW * 2 + 24)
    for j, (al, lab) in enumerate([(A, "原图"), (rec, "形状 × 共享ramp")]):
        base = Image.new("RGBA", (GW, GW), bg)
        base.alpha_composite(compose(al).resize((GW, GW), Image.BILINEAR))
        sheet.alpha_composite(base, (x + j * GW, 54))
        dr.text((x + j * GW, 30), lab, font=f1, fill=(200, 220, 236, 255))
    dr.text((x, 12), f"{wid}（err {dict((r[0], r[3]) for r in rows_out)[wid]:.3f}）",
            font=f1, fill=(228, 238, 246, 255))
sheet.convert("RGB").save(os.path.join(OUT, "验证_形状加共享ramp.png"))
print("\n产物:", OUT)
