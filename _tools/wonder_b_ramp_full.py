# -*- coding: utf-8 -*-
"""把渐变条改为占满整条 UV 高度（满高 0..1），便于材质用 _FadeStart/_FadeEnd 直接缩放"""
import glob, os
import numpy as np
from PIL import Image

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v5_形状"

for f in sorted(glob.glob(os.path.join(SRC, "wonder_*.png"))):
    wid = os.path.basename(f)[len("wonder_"):-4]
    A = np.asarray(Image.open(f).convert("RGBA")).astype(np.float32)[..., 3] / 255
    rows = np.nonzero(A.max(axis=1) > 0.004)[0]
    t0 = int(rows[0])
    top = float(A[rows[0]:rows[0] + 24].max()) or 1.0
    prof = np.ones(512, np.float32)
    prof[t0:] = np.clip(A.max(axis=1)[t0:] / top, 0, 1)
    # 满高 256 行；Unity 纹理 v=0 在下，故图像顶行对应 v=1
    p256 = np.interp(np.linspace(0, 511, 256), np.arange(512), prof)
    strip = p256[::-1]
    v = (strip * 255).astype(np.uint8)
    arr = np.repeat(v[:, None], 8, axis=1)
    Image.fromarray(np.stack([arr, arr, arr], -1), "RGB").save(os.path.join(OUT, f"ramp_{wid}_256.png"))

print("满高渐变条已重出 21 张")
