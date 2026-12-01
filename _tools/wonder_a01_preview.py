# -*- coding: utf-8 -*-
"""用用户给的 a01.png 作为共享渐变，出 6 个奇观『每图ramp vs a01』对比预览。"""
import os
import numpy as np
from PIL import Image

A01 = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Art\Wonders2D\Shape\a01.png"
SRC = r"I:\NewWork2026\SleepBug\奇观素材\素材v5_形状"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v6_a01"
os.makedirs(OUT, exist_ok=True)

a01 = np.asarray(Image.open(A01).convert("L")).astype(np.float32) / 255.0
col = a01[:, 256]                      # 512 行，第 256 列
ramp = np.repeat(col[:, None], 8, axis=1)   # 8x512，行序=图像行序
Image.fromarray((ramp * 255).astype(np.uint8)).save(os.path.join(OUT, "ramp_a01.png"))

ids = ["wonder_ab_pillar", "wonder_sl_coral", "wonder_sl_kelp",
       "wonder_mn_monolith", "wonder_dn_whalefall", "wonder_tw_freighter"]
base = np.array([37, 42, 58], dtype=np.float32)
bg = np.array([38, 66, 92], dtype=np.float32)

def comp(sh, r):
    alpha = (sh * r[:, None])[:, :, None]
    return (base[None, None, :] * alpha + bg[None, None, :] * (1 - alpha)).astype(np.uint8)

rows = []
for i in ids:
    sh = np.asarray(Image.open(os.path.join(SRC, i + "_shape_512.png")).convert("L")).astype(np.float32) / 255.0
    oldp = os.path.join(SRC, "ramp_" + i.replace("wonder_", "") + "_256.png")
    old = np.asarray(Image.open(oldp).convert("L")).astype(np.float32) / 255.0
    old = old[:, 0]
    old512 = np.interp(np.linspace(0, 255, 512), np.arange(256), old)
    rows.append((comp(sh, old512), comp(sh, ramp[:, 0]), i))

H = W = 512
out = Image.new("RGB", (W * 2 + 12, H * len(rows)), (15, 15, 15))
for k, (o, n, _) in enumerate(rows):
    out.paste(Image.fromarray(o), (0, k * H))
    out.paste(Image.fromarray(n), (W + 12, k * H))
out.resize((out.width // 2, out.height // 2), Image.LANCZOS).save(os.path.join(OUT, "对比_每图ramp_vs_a01.png"))
print("ok", out.size)
for k, (o, n, i) in enumerate(rows):
    a_old = (np.asarray(Image.open(os.path.join(SRC, i + "_shape_512.png")).convert("L")) / 255.0)
    print(i, "ok")
