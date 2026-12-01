# -*- coding: utf-8 -*-
"""测量现有奇观贴图的 alpha 纵向分布，作为新素材的参考口径"""
import numpy as np, os
from PIL import Image

REF = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
names = ["wonder_ut_ridge.png", "wonder_sl_coral.png", "wonder_tw_freighter.png",
         "wonder_ab_pillar.png", "wonder_dn_whalefall.png", "wonder_sf_spray.png"]

for n in names:
    p = os.path.join(REF, n)
    im = Image.open(p).convert("RGBA")
    a = np.asarray(im).astype(np.float32)
    al = a[..., 3] / 255.0
    rgb = a[..., :3].max(axis=2) / 255.0
    ys, xs = np.nonzero(al > 0.05)
    if len(ys) == 0:
        print(n, "empty"); continue
    y0, y1 = ys.min(), ys.max()
    rows = []
    for k in range(10):
        ya = int(y0 + (y1 - y0) * k / 10)
        yb = int(y0 + (y1 - y0) * (k + 1) / 10) + 1
        band = al[ya:yb, :]
        m = band[band > 0.05]
        rows.append((round(float(m.mean()) if m.size else 0, 2), round(float(m.max()) if m.size else 0, 2), int(m.size)))
    cov = (al > 0.05).sum() / (im.width * im.height)
    print(f"{n:24s} bbox_y=({y0},{y1}) 覆盖率={cov:.2f}  行带(mean,max,count):")
    print("   ", rows)
    print(f"    RGB>0.95 的像素占内容的比例: {(rgb[al>0.05] > 0.95).mean():.2f}")
