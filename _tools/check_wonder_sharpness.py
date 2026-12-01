# -*- coding: utf-8 -*-
"""判断 21 张奇观图是否为「256 放大到 512」（无额外高频信息），并测边缘过渡宽度。"""
import os
import numpy as np
from PIL import Image

D = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
names = sorted([f for f in os.listdir(D) if f.endswith(".png")])

def edge_width(alpha):
    """用 alpha 的梯度集中度估计边缘过渡宽度（像素）。"""
    g = np.abs(np.diff(alpha, axis=1))
    if g.max() <= 0:
        return 0.0
    # 取梯度最强的 2% 像素，统计其两侧还能走多远才降到峰值的 10%
    thr = np.percentile(g, 98)
    ys, xs = np.nonzero(g >= thr)
    widths = []
    for y, x in list(zip(ys, xs))[::max(1, len(xs) // 400)]:
        row = alpha[y]
        peak = row[x]
        # 往左右各找回到 10%/90% 的距离（粗略用半高宽）
        left = x
        while left > 0 and abs(row[left] - peak) > 0 and abs(row[left] - row[max(0, x - 1)]) < 0.2:
            left -= 1
            if x - left > 12:
                break
        widths.append(x - left)
    return float(np.mean(widths)) if widths else 0.0

print(f"{'file':26s} {'size':9s} {'256往返差':>9s} {'判断':16s} {'边缘px':>7s}")
for n in names:
    im = Image.open(os.path.join(D, n)).convert("RGBA")
    a = np.asarray(im).astype(np.float32) / 255.0
    al = a[..., 3]

    # 512 与「256 往返」的差异：差异越小说明没有 512 的真实细节
    im256 = im.resize((256, 256), Image.LANCZOS)
    back = im256.resize(im.size, Image.LANCZOS)
    back_a = np.asarray(back).astype(np.float32)[..., 3] / 255.0
    diff = np.abs(al - back_a).mean() / max(1e-6, al.mean())
    verdict = "疑似256放大" if diff < 0.06 else "有512细节"

    print(f"{n:26s} {im.width}x{im.height:<5d} {diff:9.3f} {verdict:16s} {edge_width(al):7.1f}")
