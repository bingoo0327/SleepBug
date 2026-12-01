# -*- coding: utf-8 -*-
"""对比：带渐变 RGBA vs 纯色形状+共享渐变（磁盘 PNG 体积 / GPU 压缩纹理体积）"""
import os, io
import numpy as np
from PIL import Image
from scipy import ndimage

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders"
TMP = r"I:\NewWork2026\SleepBug\_tools\_tmp_binary"
os.makedirs(TMP, exist_ok=True)

files = sorted(f for f in os.listdir(SRC) if f.endswith(".png"))
tot_now = sum(os.path.getsize(os.path.join(SRC, f)) for f in files)
size_now = [os.path.getsize(os.path.join(SRC, f)) for f in files]

tot_bin = 0
for f in files:
    im = Image.open(os.path.join(SRC, f)).convert("RGBA")
    al = np.asarray(im).astype(np.float32)[..., 3] / 255.0
    # 去掉纵向渐变：形状=1，边缘保留 1px 抗锯齿
    shape = (al > 0.5).astype(np.float32)
    shape = ndimage.gaussian_filter(shape, 0.8)
    shape = np.clip((shape - 0.2) / 0.6, 0, 1)
    out = np.ones((im.height, im.width, 4), np.uint8) * 255
    out[..., 3] = (shape * 255).astype(np.uint8)
    p = os.path.join(TMP, f)
    Image.fromarray(out, "RGBA").save(p, optimize=True)
    tot_bin += os.path.getsize(p)

px = 512 * 512
print(f"{'项':38s}{'体积':>12s}")
print(f"{'当前 21 张 PNG 合计（磁盘）':34s}{tot_now/1024/1024:10.2f} MB")
print(f"{'去渐变后 21 张 PNG 合计':34s}{tot_bin/1024/1024:10.2f} MB")
print(f"{'磁盘减少':34s}{(tot_now-tot_bin)/1024/1024:10.2f} MB  ({(1-tot_bin/tot_now)*100:.0f}%)")
print()
for name, bpp in [("ETC2/ASTC RGBA8（8bit/px，要 alpha）", 8),
                  ("ETC2 RGB（4bit/px，无 alpha）", 4),
                  ("单通道 Alpha8/SDF（8bit/px）", 8),
                  ("单通道 4bit 量化 SDF", 4)]:
    per = px * bpp / 8
    print(f"{'打包纹理 ' + name:38s}{per*21/1024/1024:10.2f} MB /21张")
print()
print("提示：Unity WebGL 包里存的是压缩纹理，不是源 PNG；PNG 体积只影响仓库与首包下载前的冗余，不直接决定包体。")
