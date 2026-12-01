# -*- coding: utf-8 -*-
"""用最终参数（soft 随雾化深度）重出两张讲解/对比图"""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SRC = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders\wonder_ab_pillar.png"
OUT = r"I:\NewWork2026\SleepBug\奇观素材\素材v4_SDF"
NORM = 32
SOFT_MIN, SOFT_MAX = 0.012, 0.06

a = np.asarray(Image.open(SRC).convert("RGBA")).astype(np.float32)[..., 3] / 255
s256 = np.asarray(Image.open(rf"{OUT}\ab_pillar_sdf_256.png").convert("L")).astype(np.float32) / 255
s256 = np.asarray(Image.fromarray((s256 * 255).astype(np.uint8), "L").resize((512, 512), Image.BILINEAR)).astype(np.float32) / 255

rows = np.nonzero(a.max(axis=1) > 0.004)[0]
t0 = rows[0]
prof = a[np.arange(t0, 512)].max(axis=1)
prof = np.interp(np.linspace(0, 1, NORM), (np.arange(t0, 512) - t0) / max(1, 511 - t0), prof)
tt = np.clip((np.arange(512) - t0) / max(1, 511 - t0), 0, 1)
ramp = np.interp(tt, np.linspace(0, 1, NORM), prof)
soft = SOFT_MIN + (SOFT_MAX - SOFT_MIN) * np.clip(1.0 - ramp, 0, 1) ** 2.0
recon_raw = np.empty((512, 512), np.float32)
alpha = np.empty((512, 512), np.float32)
for y in range(512):
    sy = soft[y]
    t = np.clip((s256[y] - (0.5 - sy)) / (2 * sy), 0, 1)
    v = t * t * (3 - 2 * t)
    recon_raw[y] = v
    alpha[y] = v * ramp[y]
print("还原误差:", round(float(np.abs(alpha - a).mean()), 4))

def rgba(al):
    im = np.zeros((512, 512, 4), np.uint8)
    im[..., :3] = 255
    im[..., 3] = (np.clip(al, 0, 1) * 255).astype(np.uint8)
    return Image.fromarray(im, "RGBA")

fin = rgba(alpha)
orig = Image.open(SRC).convert("RGBA")
sdf_vis = Image.fromarray((np.clip(0.5 + (s256 - 0.5) * 3.0, 0, 1) * 255).astype(np.uint8), "L").convert("RGBA")
rec_img = rgba(recon_raw)

W = 470
sheet = Image.new("RGBA", (W * 4 + 60, W + 100), (8, 14, 22, 255))
dr = ImageDraw.Draw(sheet)
try:
    f1 = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 19)
    f2 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 15)
except Exception:
    f1 = f2 = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 17)
bg = (6, 34, 56, 255)
items = [("① 原图（RGBA 自带渐变）", orig, "形状与雾化混在同一个 alpha 通道"),
         ("② SDF 256（灰度=到轮廓距离）", sdf_vis, "中灰=轮廓线；与分辨率解耦，可任意放大"),
         ("③ 阈值重建（不含雾化）", rec_img, "shader 用 smoothstep 取轮廓，边缘数学级锐利"),
         ("④ 重建 + 共享渐变", fin, "雾化来自 1×256 共享 ramp；越深越软")]
for i, (lab, im, note) in enumerate(items):
    x = 20 + i * (W + 10)
    base = Image.new("RGBA", (W, W), bg)
    base.alpha_composite(im.resize((W, W), Image.LANCZOS))
    sheet.alpha_composite(base, (x, 52))
    dr.text((x, 16), lab, font=f1, fill=(228, 238, 246, 255))
    dr.text((x, 34), note, font=f2, fill=(150, 176, 198, 255))
sheet.convert("RGB").save(rf"{OUT}\原理_拆图示例.png")

GW = 836
oh = GW
a1 = orig.resize((GW, oh), Image.BILINEAR)
a2 = fin.resize((GW, oh), Image.BILINEAR)
cmp = Image.new("RGBA", (GW * 2 + 30, oh + 70), (8, 14, 22, 255))
dr2 = ImageDraw.Draw(cmp)
for i, (im, lab) in enumerate([(a1, "原 512 PNG（游戏内 836px）"), (a2, "SDF 256 + 共享渐变（同尺寸）")]):
    base = Image.new("RGBA", (GW, oh), bg)
    base.alpha_composite(im)
    cmp.alpha_composite(base, (10 + i * (GW + 10), 48))
    dr2.text((10 + i * (GW + 10), 20), lab, font=f1, fill=(228, 238, 246, 255))
cmp.convert("RGB").save(rf"{OUT}\对比_游戏内尺寸.png")
print("两张图已更新")
