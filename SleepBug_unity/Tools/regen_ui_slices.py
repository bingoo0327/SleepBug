# -*- coding: utf-8 -*-
"""Regenerate deep-sea UI slice placeholders: GlowSoft / BtnPrimary / BtnGhost."""
from PIL import Image, ImageDraw, ImageFilter
import math
import os

ui = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI"
art = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Art\UI_Placeholders"


def save_both(name, img):
    for d in (ui, art):
        os.makedirs(d, exist_ok=True)
        p = os.path.join(d, name)
        img.save(p, "PNG")
        print("wrote", p, img.size, os.path.getsize(p))


# --- Soft cyan radial glow (no watermark) ---
size = 192
glow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
cx = cy = (size - 1) / 2.0
max_r = size * 0.48
px = glow.load()
for y in range(size):
    for x in range(size):
        d = math.hypot(x - cx, y - cy) / max_r
        if d >= 1.0:
            continue
        t = 1.0 - d
        t = t * t * (3 - 2 * t)
        a = int(55 * t + 120 * (t ** 2.4))
        r = int(160 + 70 * t)
        g = int(210 + 40 * t)
        b = 255
        px[x, y] = (r, g, b, min(255, a))
glow = glow.filter(ImageFilter.GaussianBlur(radius=6))
px = glow.load()
for y in range(size):
    for x in range(size):
        r, g, b, a = px[x, y]
        if a > 0:
            px[x, y] = (r, g, b, min(255, int(a * 1.15)))
save_both("S_GlowSoft.png", glow)

# --- Primary button: deep-sea fill + soft cyan edge ---
bw, bh = 78, 81
radius = 14
btn = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
d = ImageDraw.Draw(btn)
fill = (28, 54, 68, 255)
edge = (120, 200, 220, 200)
d.rounded_rectangle([0, 0, bw - 1, bh - 1], radius=radius, fill=edge)
d.rounded_rectangle([2, 2, bw - 3, bh - 3], radius=max(1, radius - 2), fill=fill)
for y in range(3, 12):
    for x in range(4, bw - 4):
        a = int(18 * (1 - (y - 3) / 9.0))
        r, g, b, oa = btn.getpixel((x, y))
        if oa > 200:
            btn.putpixel((x, y), (min(255, r + 8), min(255, g + 12), min(255, b + 14), oa))
save_both("S_BtnPrimary.png", btn)

# --- Ghost button: quieter sibling ---
ghost = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
d2 = ImageDraw.Draw(ghost)
gfill = (40, 58, 70, 220)
gedge = (110, 160, 180, 140)
d2.rounded_rectangle([0, 0, bw - 1, bh - 1], radius=radius, fill=gedge)
d2.rounded_rectangle([2, 2, bw - 3, bh - 3], radius=max(1, radius - 2), fill=gfill)
save_both("S_BtnGhost.png", ghost)

print("done")
