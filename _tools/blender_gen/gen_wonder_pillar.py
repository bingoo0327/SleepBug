# -*- coding: utf-8 -*-
"""
wonder_ab_pillar「暗涌岩柱」v4 —— 一整块三峰叠石岩体 / 厚岩檐断块 / 横纹层理 / 竖屏精确构图
Blender 5.3 headless 程序化生成

用法：
  & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" ^
      -b --factory-startup -P "I:\\NewWork2026\\SleepBug\\_tools\\blender_gen\\gen_wonder_pillar.py"

  -b --factory-startup -P <script> -- --no-render   # 仅生成几何并打印自检，不写文件不渲染

只生成资产，不读写 Unity 工程 Assets 下的任何文件，不安装任何扩展。

v4 相对 v3 的改动（按第四轮需求，彻底废弃 v3 的"五根细柱 + 细枝"结构）：
  1. 3 个主峰（左 3.20 / 中 2.35 / 右 1.70），底部连成一体，只在上半段留 1–2 条 0.06–0.14 窄缝
  2. 每峰 3–5 个 8–10 边不规则棱柱"块段"叠出，底径 0.90/0.70/0.52，层间缩径 9–10%，
     少数层错台 0.03–0.06，层顶挑檐 1.09–1.14，隔层内缩环挖 1–2 道 0.048–0.062 横槽
  3. 横枝改厚岩檐：只在左主峰/中峰各 2 根，根径 0.17–0.21，长 0.26–0.34，末端斜切、上翘 16–21°
  4. 三峰顶各一块 11–18° 斜断口，互不平行，断口面顶点色 ×0.78
  5. 基座加厚成不规则岩台，顶面 0.12–0.31 起伏、两端略低；主峰根部埋入 0.15 左右
  6. 石块 18 块，边长 0.12–0.32，9 块半埋，堆在峰间与两侧缺口
  7. 竖屏相机改为看向 Z=2.52（底边离画面底 0.15 m，顶边落在 62.8% 处，符合 60%±3%）
  8. 新增几何光栅化剪影填充率自检（不只靠肉眼）
"""

import array
import bpy
import hashlib
import json
import math
import os
import random
import struct
import sys
import time

from mathutils import Vector, Euler, noise
from mathutils.bvhtree import BVHTree

# ---------------------------------------------------------------------------
# 参数区
# ---------------------------------------------------------------------------
T0 = time.time()

SEED = 20261129
NO_OUTPUT = "--no-render" in sys.argv

OUT_DIR = r"I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar"
NAME = "wonder_ab_pillar"

BLEND_PATH = os.path.join(OUT_DIR, NAME + ".blend")
FBX_PATH = os.path.join(OUT_DIR, NAME + ".fbx")
GLB_PATH = os.path.join(OUT_DIR, NAME + ".glb")
README_PATH = os.path.join(OUT_DIR, "README.md")
PREVIEW_PATHS = {
    "front": os.path.join(OUT_DIR, "preview_front.png"),
    "threequarter": os.path.join(OUT_DIR, "preview_threequarter.png"),
    "side": os.path.join(OUT_DIR, "preview_side.png"),
    "portrait": os.path.join(OUT_DIR, "preview_portrait.png"),
    "silhouette": os.path.join(OUT_DIR, "portrait_silhouette.png"),
}

# 硬约束尺寸（Blender 单位 = 米）
TOTAL_H = 3.20
TOTAL_W = 2.40
TOTAL_D = 1.40

# 顶点色（冷灰蓝：R=0.90B, G=0.93B；底部亮、顶部暗；断口面 ×0.78）
COLOR_BOTTOM = 0.300
COLOR_TOP = 0.100
COLOR_NOISE = 0.015
BREAK_DARKEN = 0.78
COLOR_MIN, COLOR_MAX = 0.06, 0.35

# 预览
PREVIEW_RES = 512
PREVIEW_SAMPLES = 32
PREVIEW_ORTHO_SCALE = 3.90
PREVIEW_CAM_Z = 1.60
PREVIEW_TARGET = (0.0, 0.0, 1.60)
PREVIEW_DIST = 6.0
BG_SRGB = (0x0A, 0x14, 0x1C)   # #0A141C

PORTRAIT_W = 1080
PORTRAIT_H = 1920
PORTRAIT_ORTHO = 5.33
PORTRAIT_CAM_Z = 2.52          # 看向 Z=2.52：底边上方 0.145 m，顶边 62.8%
PORTRAIT_SAMPLES = 32
PORTRAIT_MODEL_BOTTOM = 0.0

TWO_PI = math.pi * 2.0
RNG = random.Random(SEED)

# ---------------------------------------------------------------------------
# 三主峰：块段叠石
#   off = 整层相对峰心的水平错台（少数层 0.03–0.06）
#   k   = 本层底径 / 上一层底径（0.90–0.91 -> 层间缩径 9–10%）
#   flare = 层顶挑檐倍率（1.09–1.14）
#   grooves = [(层内高度比例, 内缩深度)]，隔层 1–2 道
# ---------------------------------------------------------------------------
PEAKS = [
    dict(key="p0", label="左主峰", x=-0.48, y=0.02, H=3.20, D0=0.90,
         sides=10, phase=0.37, seed=11,
         drop=0.015, tilt_deg=15.0, tilt_phi=28.0,
         layers=[
             dict(h=0.70, k=1.00, flare=1.12, off=(0.000, 0.000), grooves=[]),
             dict(h=0.66, k=0.91, flare=1.10, off=(-0.030, 0.012), grooves=[(0.46, 0.056)]),
             dict(h=0.62, k=0.90, flare=1.13, off=(-0.005, 0.020), grooves=[]),
             dict(h=0.64, k=0.91, flare=1.09, off=(-0.005, 0.030), grooves=[(0.33, 0.062), (0.67, 0.048)]),
             dict(h=0.62, k=0.90, flare=1.14, off=(-0.010, 0.015), grooves=[]),
         ]),
    dict(key="p1", label="中部次峰", x=0.16, y=-0.085, H=2.35, D0=0.70,
         sides=10, phase=3.91, seed=23,
         drop=0.014, tilt_deg=11.0, tilt_phi=157.0,
         layers=[
             dict(h=0.64, k=1.00, flare=1.11, off=(0.000, 0.000), grooves=[]),
             dict(h=0.60, k=0.90, flare=1.13, off=(0.020, 0.016), grooves=[(0.50, 0.052)]),
             dict(h=0.58, k=0.91, flare=1.09, off=(0.000, 0.010), grooves=[]),
             dict(h=0.53, k=0.90, flare=1.12, off=(0.025, 0.024), grooves=[(0.40, 0.058)]),
         ]),
    dict(key="p2", label="右峰", x=0.63, y=0.10, H=1.70, D0=0.52,
         sides=9, phase=5.37, seed=37,
         drop=0.014, tilt_deg=18.0, tilt_phi=286.0,
         layers=[
             dict(h=0.62, k=1.00, flare=1.12, off=(0.000, 0.000), grooves=[]),
             dict(h=0.58, k=0.91, flare=1.10, off=(0.030, -0.014), grooves=[(0.52, 0.050)]),
             dict(h=0.50, k=0.90, flare=1.13, off=(0.055, -0.008), grooves=[]),
         ]),
]

# 厚岩檐 / 断块：左主峰 2 根 + 中峰 2 根（最多 4 根）
# dir 已在参数里归一化前的分量；上翘角 16–21°
BRANCHES = [
    dict(key="b0", peak="p0", z=2.10, L=0.32, root_d=0.21, dir=(-0.68, -0.68, 0.28), sides=6, phase=0.35),
    dict(key="b1", peak="p0", z=1.20, L=0.28, root_d=0.19, dir=(-0.45, -0.85, 0.28), sides=6, phase=1.85),
    dict(key="b2", peak="p1", z=1.76, L=0.26, root_d=0.185, dir=(0.55, -0.75, 0.36), sides=6, phase=3.10),
    dict(key="b3", peak="p1", z=1.08, L=0.34, root_d=0.22, dir=(-0.55, -0.78, 0.31), sides=6, phase=4.75),
]

# 石块：18 块，整体尺度 0.12–0.32，8 块半埋；优先堆在峰间前袋与两侧缺口
ROCKS = [
    # 左端侧缺口
    (-1.030, -0.180, 0.28, False),
    (-0.980,  0.260, 0.20, True),
    (-1.090,  0.040, 0.12, False),
    # 左-中峰间前袋
    (-0.300, -0.470, 0.32, True),
    (-0.180, -0.560, 0.24, False),
    (-0.380, -0.360, 0.22, True),
    (-0.120,  0.360, 0.20, False),
    # 中-右峰间前袋
    ( 0.460, -0.430, 0.30, True),
    ( 0.360, -0.560, 0.22, False),
    ( 0.560, -0.300, 0.18, True),
    ( 0.440,  0.300, 0.16, False),
    # 右端侧缺口
    ( 0.980, -0.300, 0.26, False),
    ( 1.060,  0.120, 0.18, True),
    ( 0.860,  0.420, 0.15, False),
    # 前缘铺底
    (-0.720, -0.560, 0.22, True),
    ( 0.060, -0.600, 0.16, False),
    ( 0.700, -0.540, 0.20, True),
    (-0.520,  0.420, 0.14, False),
]
ROCK_SIDES = 5

BASE_SIDES = 24

# 基座顶面隆起（峰间 / 两侧缺口），保证顶面 0.12–0.35 内有起伏
BASE_HUMPS = [
    (-0.22, -0.48, 0.115, 0.20),
    ( 0.45, -0.44, 0.105, 0.18),
    ( 0.92, -0.30, 0.205, 0.16),
    (-0.92,  0.32, 0.195, 0.16),
    ( 0.10,  0.36, 0.055, 0.20),
]

# ---------------------------------------------------------------------------
# 基础工具
# ---------------------------------------------------------------------------
def lerp(a, b, t):
    return a + (b - a) * t


def clamp(v, lo, hi):
    return lo if v < lo else (hi if v > hi else v)


def smoothstep(a, b, x):
    t = clamp((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def srgb_to_linear(c):
    c = c / 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


# ---------------------------------------------------------------------------
# 主峰：叠石块段
# ---------------------------------------------------------------------------
def layer_heights(spec):
    n = len(spec["layers"])
    raw = [L["h"] for L in spec["layers"]]
    target = spec["H"] + (n - 1) * spec["drop"]
    k = target / sum(raw)
    return [h * k for h in raw]


def lobe_factor(a, lobes):
    """不规则棱柱横截面：两个低频瓣 + 一个三阶瓣，幅度总和约 ±7%。"""
    return (1.0
            + lobes[0] * math.cos(2.0 * a + lobes[1])
            + lobes[2] * math.cos(3.0 * a + lobes[3]))


def add_ring(verts, cx, cy, r, z, phase, lobes, n):
    base = len(verts)
    for i in range(n):
        a = TWO_PI * i / n + phase
        f = lobe_factor(a, lobes)
        verts.append([cx + math.cos(a) * r * f,
                      cy + math.sin(a) * r * f,
                      z])
    return list(range(base, base + n))


def build_peak(spec, verts, faces, dark):
    n = spec["sides"]
    x0, y0 = spec["x"], spec["y"]
    H = spec["H"]
    drop = spec["drop"]
    rng = random.Random(SEED + spec["seed"] * 7919)
    hs = layer_heights(spec)

    rings = []
    layers = []
    z = 0.0
    prev_r = spec["D0"] * 0.5

    for li, L in enumerate(spec["layers"]):
        r = prev_r if li == 0 else prev_r * L["k"]
        h = hs[li]
        z_b, z_t = z, z + h
        cx = x0 + L["off"][0]
        cy = y0 + L["off"][1]
        phase = spec["phase"] + 0.040 * li + rng.uniform(-0.012, 0.012)
        lobes = (0.042 + rng.uniform(-0.007, 0.007),
                 0.90 + li * 0.37 + rng.uniform(-0.08, 0.08),
                 0.026 + rng.uniform(-0.005, 0.005),
                 2.40 + li * 0.53 + rng.uniform(-0.12, 0.12))
        r_t = r * L["flare"]

        idx_b = add_ring(verts, cx, cy, r, z_b, phase, lobes, n)
        rings.append(dict(idx=idx_b, z=z_b, r=r, cx=cx, cy=cy,
                          kind="bottom", layer=li))

        for (t, dep) in sorted(L.get("grooves", []), key=lambda g: g[0]):
            # 双内缩环 -> 平底横槽（单环只会是浅 V）
            rg = lerp(r, r_t, t) - dep
            for k, dt in enumerate((-0.045, 0.045)):
                zg = z_b + clamp(t + dt, 0.06, 0.94) * h
                idx_g = add_ring(verts, cx, cy, rg, zg, phase + 0.010 + 0.006 * k, lobes, n)
                rings.append(dict(idx=idx_g, z=zg, r=rg, cx=cx, cy=cy,
                                  kind="groove", layer=li))

        idx_t = add_ring(verts, cx, cy, r_t, z_t, phase + 0.020, lobes, n)
        rings.append(dict(idx=idx_t, z=z_t, r=r_t, cx=cx, cy=cy,
                          kind="top", layer=li))

        layers.append(dict(r_b=r, r_t=r_t, z_b=z_b, z_t=z_t,
                           off=L["off"], flare=L["flare"], grooves=L.get("grooves", [])))
        prev_r = r
        z = z_t - drop if li < len(spec["layers"]) - 1 else z_t

    # 顶部斜切断口：z 为 x/y 的线性函数 -> 顶环严格共面；dmax 处仍为 H
    top = rings[-1]
    ux, uy = math.cos(math.radians(spec["tilt_phi"])), math.sin(math.radians(spec["tilt_phi"]))
    projs = [(verts[i][0] - top["cx"]) * ux + (verts[i][1] - top["cy"]) * uy
             for i in top["idx"]]
    dmin, dmax = min(projs), max(projs)
    amp = (dmax - dmin) * math.tan(math.radians(spec["tilt_deg"]))
    for i, d in zip(top["idx"], projs):
        verts[i][2] = H - amp * (dmax - d) / max(1e-9, dmax - dmin)

    # 断口面：复制顶环单独成面，便于只给切面加深
    cap = []
    for i in top["idx"]:
        cap.append(len(verts))
        verts.append(list(verts[i]))
    faces.append(tuple(cap))
    dark.update(cap)

    # 侧壁（z 下降的挑檐底面翻转绕序）
    for j in range(len(rings) - 1):
        A, B = rings[j], rings[j + 1]
        desc = B["z"] < A["z"] - 1e-9
        for i in range(n):
            a = A["idx"][i]
            b = A["idx"][(i + 1) % n]
            c = B["idx"][(i + 1) % n]
            d = B["idx"][i]
            faces.append((a, d, c, b) if desc else (a, b, c, d))

    # 底封口（藏在基座里）
    faces.append(tuple(reversed(rings[0]["idx"])))

    all_idx = []
    for ring in rings:
        all_idx.extend(ring["idx"])
    all_idx.extend(cap)

    return dict(spec=spec, key=spec["key"], label=spec["label"],
                n=n, rings=rings, layers=layers,
                bottom_idx=rings[0]["idx"], top_idx=rings[-1]["idx"],
                all_idx=all_idx, cap_idx=set(cap),
                branch_idx=[])


def surf_center_radius(rec, z):
    spec = rec["spec"]
    x0, y0 = spec["x"], spec["y"]
    for L in rec["layers"]:
        if L["z_b"] - 1e-9 <= z <= L["z_t"] + 1e-9:
            t = (z - L["z_b"]) / max(1e-9, L["z_t"] - L["z_b"])
            return (x0 + L["off"][0], y0 + L["off"][1],
                    lerp(L["r_b"], L["r_t"], t))
    L = rec["layers"][-1] if z > rec["layers"][-1]["z_t"] else rec["layers"][0]
    return x0 + L["off"][0], y0 + L["off"][1], L["r_b"]


# ---------------------------------------------------------------------------
# 厚岩檐 / 断块
# ---------------------------------------------------------------------------
def build_branch(spec, rec, verts, faces, dark):
    n = spec["sides"]
    d = Vector(spec["dir"]).normalized()
    u = Vector((d.x, d.y, 0.0))
    if u.length < 1e-6:
        u = Vector((1.0, 0.0, 0.0))
    u.normalize()

    cx, cy, r_at = surf_center_radius(rec, spec["z"])
    rr = spec["root_d"] * 0.5
    # 根部埋入峰体
    root = Vector((cx, cy, spec["z"])) + u * (r_at * 0.88) - d * 0.020
    L = spec["L"]
    mid = root + d * (L * 0.58)
    tip = root + d * L
    r_tip = rr * 0.80

    e1 = Vector((0.0, 0.0, 1.0)).cross(d)
    if e1.length < 1e-6:
        e1 = Vector((1.0, 0.0, 0.0))
    e1.normalize()
    e2 = d.cross(e1).normalized()

    # 末端斜切面：法线相对轴向偏 30°
    ang = math.radians(30.0)
    n_tip = (d * math.cos(ang) + e1 * math.sin(ang)).normalized()
    e1t = e1 - n_tip * e1.dot(n_tip)
    if e1t.length < 1e-6:
        e1t = e2.copy()
    e1t.normalize()
    e2t = n_tip.cross(e1t).normalized()

    def ring(center, radius, phase, f=0.05):
        out = []
        for i in range(n):
            a = TWO_PI * i / n + phase
            j = 1.0 + f * noise.noise(Vector((a * 1.7 + spec["phase"], radius * 3.0, 0.4)))
            p = center + e1 * (radius * j * math.cos(a)) + e2 * (radius * j * math.sin(a))
            out.append([p.x, p.y, p.z])
        return out

    def tip_ring(center, radius, phase):
        out = []
        for i in range(n):
            a = TWO_PI * i / n + phase
            j = 1.0 + 0.05 * noise.noise(Vector((a * 1.7 + spec["phase"], radius * 3.0, 0.9)))
            p = center + e1t * (radius * j * math.cos(a)) + e2t * (radius * j * math.sin(a))
            out.append([p.x, p.y, p.z])
        return out

    pts_rings = [
        ring(root, rr, spec["phase"]),
        ring(mid, rr * 0.93, spec["phase"] + 0.18),
        tip_ring(tip, r_tip, spec["phase"] + 0.34),
    ]
    idx = []
    for pts in pts_rings:
        base = len(verts)
        verts.extend(pts)
        idx.append(list(range(base, base + n)))

    for j in range(2):
        for i in range(n):
            a = idx[j][i]
            b = idx[j][(i + 1) % n]
            c = idx[j + 1][(i + 1) % n]
            d2 = idx[j + 1][i]
            faces.append((a, b, c, d2))

    # 根部封口（藏在峰体内）
    faces.append(tuple(reversed(idx[0])))

    # 末端断口面（加深）
    cap = []
    for i in idx[-1]:
        cap.append(len(verts))
        verts.append(list(verts[i]))
    faces.append(tuple(cap))
    dark.update(cap)

    rec["all_idx"].extend(cap)
    for ri in idx:
        rec["all_idx"].extend(ri)
    rec["branch_idx"].extend(sum(idx, []) + cap)

    tilt_deg = math.degrees(math.asin(clamp(d.z, -1.0, 1.0)))
    return dict(key=spec["key"], peak=rec["key"], L=L, exposed=L - 0.045,
                root_d=spec["root_d"], tilt=tilt_deg,
                root_idx=idx[0], tip_idx=idx[-1], cap_idx=cap)


# ---------------------------------------------------------------------------
# 基座：不规则岩台
# ---------------------------------------------------------------------------
def base_outline(a, level):
    return (1.0
            + 0.035 * math.sin(3.0 * a + 0.70 + 0.25 * level)
            + 0.022 * math.sin(5.0 * a + 2.00 - 0.20 * level)
            + 0.014 * math.sin(7.0 * a + 4.20))


def base_surface_h(x, y):
    h = 0.150
    h += 0.018 * math.sin(3.2 * x + 1.1) * math.cos(2.6 * y - 0.7)
    h += 0.014 * noise.noise(Vector((x * 2.3 + 5.0, y * 2.3 - 2.0, 1.3)))
    for hx, hy, amp, sig in BASE_HUMPS:
        h += amp * math.exp(-((x - hx) ** 2 + (y - hy) ** 2) / (2.0 * sig * sig))
    h -= 0.030 * smoothstep(0.86, 1.18, abs(x))
    return clamp(h, 0.12, 0.35)


def build_base(verts, faces):
    n = BASE_SIDES
    levels = [
        (1.000, "ground"),
        (0.972, "skirt"),
        (0.944, "top"),
        (0.640, "mid"),
        (0.330, "inner"),
    ]
    ring_idx = []
    local = []

    for li, (f, kind) in enumerate(levels):
        idxs = []
        for i in range(n):
            a = TWO_PI * i / n + 0.055 * li
            lobe = base_outline(a, li)
            x = 1.20 * f * lobe * math.cos(a)
            y = 0.70 * f * lobe * math.sin(a)
            if kind == "ground":
                z = 0.0
            elif kind == "skirt":
                z = 0.055 + 0.012 * math.sin(4.0 * a + 0.5) + 0.010 * abs(math.cos(a))
            else:
                z = base_surface_h(x, y)
                if kind == "mid":
                    z += 0.006
                elif kind == "inner":
                    z += 0.014
            idxs.append(len(local))
            local.append([x, y, z])
        ring_idx.append(idxs)

    center_i = len(local)
    local.append([0.0, 0.0, base_surface_h(0.0, 0.0) + 0.026])

    # 外轮廓精确归一为 ±1.20 / ±0.70
    outer = ring_idx[0]
    oxs = [local[i][0] for i in outer]
    oys = [local[i][1] for i in outer]
    cx = (min(oxs) + max(oxs)) * 0.5
    cy = (min(oys) + max(oys)) * 0.5
    kx = 1.20 / ((max(oxs) - min(oxs)) * 0.5)
    ky = 0.70 / ((max(oys) - min(oys)) * 0.5)
    for v in local:
        v[0] = (v[0] - cx) * kx
        v[1] = (v[1] - cy) * ky

    lfaces = []
    for k in range(len(levels) - 1):
        for i in range(n):
            a = ring_idx[k][i]
            b = ring_idx[k][(i + 1) % n]
            c = ring_idx[k + 1][(i + 1) % n]
            d = ring_idx[k + 1][i]
            lfaces.append((a, b, c, d))
    last = len(levels) - 1
    for i in range(n):
        a = ring_idx[last][i]
        b = ring_idx[last][(i + 1) % n]
        lfaces.append((a, b, center_i))
    lfaces.append(tuple(reversed(ring_idx[0])))

    off = len(verts)
    verts.extend(local)
    for f in lfaces:
        faces.append(tuple(i + off for i in f))

    top_z = [local[i][2] for i in ring_idx[2] + ring_idx[3] + ring_idx[4]]
    return dict(verts=local, faces=lfaces,
                top_ring=[i + off for i in ring_idx[2]],
                mid_ring=[i + off for i in ring_idx[3]],
                inner_ring=[i + off for i in ring_idx[4]],
                outer_ring=[i + off for i in ring_idx[0]],
                center=center_i + off,
                top_z_min=min(top_z), top_z_max=max(top_z))


# ---------------------------------------------------------------------------
# 石块
# ---------------------------------------------------------------------------
def build_rock(verts, faces, cx, cy, cz, size, rng):
    """5 边不规则块石：两段侧壁 + 微斜平顶，读作厚石块而不是尖锥。"""
    n = ROCK_SIDES
    h = 0.72 * size
    r_b = 0.50 * size
    angs = [TWO_PI * i / n + rng.uniform(-0.16, 0.16) for i in range(n)]
    rot = rng.uniform(0.0, TWO_PI)
    ca, sa = math.cos(rot), math.sin(rot)

    def place(px, py, pz):
        return [cx + px * ca - py * sa, cy + px * sa + py * ca, cz + pz]

    def ring(z, f_lo, f_hi, jit):
        out = []
        for i in range(n):
            f = rng.uniform(f_lo, f_hi)
            a = angs[i] + rng.uniform(-jit, jit)
            out.append(place(math.cos(a) * r_b * f,
                             math.sin(a) * r_b * f,
                             z + rng.uniform(-0.025, 0.025) * size))
        return out

    bot = ring(-0.50 * h, 0.86, 1.00, 0.06)
    mid = ring(0.06 * h, 0.98, 1.12, 0.08)

    # 微斜平顶：低倾角，避免尖锥
    tphi = rng.uniform(0.0, TWO_PI)
    tux, tuy = math.cos(tphi), math.sin(tphi)
    tilt = rng.uniform(0.04, 0.10) * size
    top = []
    for i in range(n):
        f = rng.uniform(0.55, 0.74)
        a = angs[i] + rng.uniform(-0.08, 0.08)
        px = math.cos(a) * r_b * f
        py = math.sin(a) * r_b * f
        pz = 0.50 * h + tilt * ((px * tux + py * tuy) / max(1e-6, r_b))
        top.append(place(px, py, pz))

    base = len(verts)
    verts.extend(bot)
    verts.extend(mid)
    verts.extend(top)
    i_mid = base + n
    i_top = base + 2 * n

    faces.append(tuple(reversed(range(base, base + n))))
    for j in range(2):
        a0 = base + j * n
        b0 = i_mid if j == 0 else i_top
        for i in range(n):
            k = (i + 1) % n
            faces.append((a0 + i, a0 + k, b0 + k, b0 + i))
    faces.append(tuple(range(i_top, i_top + n)))


# ---------------------------------------------------------------------------
# 场景 / 模型
# ---------------------------------------------------------------------------
def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    for mat in list(bpy.data.materials):
        if mat.users == 0:
            bpy.data.materials.remove(mat)


def ring_span(mesh, idxs):
    xs = [mesh.vertices[i].co.x for i in idxs]
    ys = [mesh.vertices[i].co.y for i in idxs]
    return (max(xs) - min(xs)), (max(ys) - min(ys))


def ring_max_diag(mesh, idxs):
    pts = [mesh.vertices[i].co for i in idxs]
    best = 0.0
    for a in pts:
        for b in pts:
            d = math.hypot(a.x - b.x, a.y - b.y)
            if d > best:
                best = d
    return best


def build_mesh():
    verts, faces = [], []
    dark = set()

    peak_records = [build_peak(p, verts, faces, dark) for p in PEAKS]
    by_key = {r["key"]: r for r in peak_records}
    branch_records = [build_branch(b, by_key[b["peak"]], verts, faces, dark)
                      for b in BRANCHES]

    # 每个峰按底环实测最大直径精确校正到 D0（同时把所有枝干一起缩）
    for rec in peak_records:
        idx = rec["bottom_idx"]
        bxs = [verts[i][0] for i in idx]
        bys = [verts[i][1] for i in idx]
        cx = (min(bxs) + max(bxs)) * 0.5
        cy = (min(bys) + max(bys)) * 0.5
        diag = 0.0
        for a in idx:
            for b in idx:
                dd = math.hypot(verts[a][0] - verts[b][0], verts[a][1] - verts[b][1])
                if dd > diag:
                    diag = dd
        k = rec["spec"]["D0"] / max(1e-9, diag)
        for i in rec["all_idx"]:
            verts[i][0] = cx + (verts[i][0] - cx) * k
            verts[i][1] = cy + (verts[i][1] - cy) * k

    base = build_base(verts, faces)
    bvh = BVHTree.FromPolygons([Vector(v) for v in base["verts"]], base["faces"])

    rock_records = []
    for k, (rx, ry, size, half) in enumerate(ROCKS):
        x = rx + RNG.uniform(-0.012, 0.012)
        y = ry + RNG.uniform(-0.012, 0.012)
        hit = bvh.ray_cast(Vector((x, y, 2.8)), Vector((0.0, 0.0, -1.0)))
        surf = hit[0].z if hit[0] is not None else 0.10
        if half:
            cz = surf + 0.05 * size          # 约 45% 埋入
        else:
            cz = surf + 0.33 * size          # 略微嵌入地表
        build_rock(verts, faces, x, y, cz, size, RNG)
        rock_records.append(dict(index=k, pos=(x, y, cz), size=size,
                                 half_buried=half, surf=surf))

    # 主峰根部被岩台包住的深度（用射线量基座顶面）
    seat = {}
    for rec in peak_records:
        samples = []
        for dx, dy in ((0.0, 0.0), (0.16, 0.0), (-0.16, 0.0), (0.0, 0.16), (0.0, -0.16)):
            px = rec["spec"]["x"] + dx
            py = rec["spec"]["y"] + dy
            hit = bvh.ray_cast(Vector((px, py, 2.8)), Vector((0.0, 0.0, -1.0)))
            if hit[0] is not None:
                samples.append(hit[0].z)
        seat[rec["key"]] = (sum(samples) / len(samples)) if samples else 0.0

    # 地面压平
    for v in verts:
        if v[2] < 0.0:
            v[2] = 0.0

    # 全局硬约束归一（设计上应 ≈ 1.0）
    xs = [v[0] for v in verts]
    ys = [v[1] for v in verts]
    zs = [v[2] for v in verts]
    minx, maxx = min(xs), max(xs)
    miny, maxy = min(ys), max(ys)
    minz, maxz = min(zs), max(zs)
    sx = TOTAL_W / (maxx - minx)
    sy = TOTAL_D / (maxy - miny)
    sz = TOTAL_H / (maxz - minz)
    ox = (minx + maxx) * 0.5
    oy = (miny + maxy) * 0.5
    for v in verts:
        v[0] = (v[0] - ox) * sx
        v[1] = (v[1] - oy) * sy
        v[2] = (v[2] - minz) * sz

    mesh = bpy.data.meshes.new(NAME)
    mesh.from_pydata(verts, [], faces)
    mesh.update(calc_edges=True)

    for poly in mesh.polygons:
        poly.use_smooth = False

    ca = mesh.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='POINT')
    for i, v in enumerate(mesh.vertices):
        t = clamp(v.co.z / TOTAL_H, 0.0, 1.0)
        val = COLOR_TOP + (COLOR_BOTTOM - COLOR_TOP) * ((1.0 - t) ** 1.25)
        val += noise.noise(Vector((v.co.x * 4.2, v.co.y * 4.2, v.co.z * 3.1))) * COLOR_NOISE
        if i in dark:
            val *= BREAK_DARKEN
        val = clamp(val, COLOR_MIN, COLOR_MAX)
        ca.data[i].color = (0.90 * val, 0.93 * val, 1.00 * val, 1.0)
    try:
        mesh.color_attributes.active_color = ca
        mesh.color_attributes.default_color_name = "Col"
        mesh.color_attributes.render_color_index = 0
    except Exception as exc:
        print("COLOR_ATTR_ACTIVE_WARN", repr(exc))

    uv = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            uv.data[li].uv = ((co.x + TOTAL_W * 0.5) / TOTAL_W,
                              (co.y + TOTAL_D * 0.5) / TOTAL_D)

    mat = bpy.data.materials.new(NAME + "_mat")
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.9
    bsdf.inputs["Metallic"].default_value = 0.0
    vcol = nodes.new("ShaderNodeVertexColor")
    vcol.layer_name = "Col"
    vcol.location = (-320, 60)
    links.new(vcol.outputs["Color"], bsdf.inputs["Base Color"])
    mesh.materials.append(mat)

    for extra in list(bpy.data.materials):
        if extra is not mat:
            bpy.data.materials.remove(extra, do_unlink=True)

    obj = bpy.data.objects.new(NAME, mesh)
    bpy.context.scene.collection.objects.link(obj)

    return (obj, mesh, peak_records, branch_records, rock_records, base, seat,
            (sx, sy, sz))


def geometry_hash(mesh):
    h = hashlib.sha256()
    for v in mesh.vertices:
        h.update(("%.6f,%.6f,%.6f;" % (v.co.x, v.co.y, v.co.z)).encode())
    for p in mesh.polygons:
        h.update((",".join(str(i) for i in p.vertices) + ";").encode())
    return h.hexdigest()


# ---------------------------------------------------------------------------
# 正视图剪影填充率（几何光栅化，精确，不受灯光影响）
# ---------------------------------------------------------------------------
def raster_silhouette(mesh, gw=480, gh=640):
    grid = bytearray(gw * gh)
    vco = [(v.co.x, v.co.z) for v in mesh.vertices]

    def to_px(x):
        return (x + TOTAL_W * 0.5) / TOTAL_W * gw

    def to_py(z):
        return z / TOTAL_H * gh

    for lt in mesh.loop_triangles:
        i0, i1, i2 = lt.vertices
        p0 = (to_px(vco[i0][0]), to_py(vco[i0][1]))
        p1 = (to_px(vco[i1][0]), to_py(vco[i1][1]))
        p2 = (to_px(vco[i2][0]), to_py(vco[i2][1]))
        den = (p1[1] - p2[1]) * (p0[0] - p2[0]) + (p2[0] - p1[0]) * (p0[1] - p2[1])
        if abs(den) < 1e-12:
            continue
        minx = max(0, int(math.floor(min(p0[0], p1[0], p2[0]))))
        maxx = min(gw - 1, int(math.ceil(max(p0[0], p1[0], p2[0]))))
        miny = max(0, int(math.floor(min(p0[1], p1[1], p2[1]))))
        maxy = min(gh - 1, int(math.ceil(max(p0[1], p1[1], p2[1]))))
        inv = 1.0 / den
        for py in range(miny, maxy + 1):
            yy = py + 0.5
            row = py * gw
            for px in range(minx, maxx + 1):
                xx = px + 0.5
                a = ((p1[1] - p2[1]) * (xx - p2[0]) + (p2[0] - p1[0]) * (yy - p2[1])) * inv
                if a < 0.0:
                    continue
                b = ((p2[1] - p0[1]) * (xx - p2[0]) + (p0[0] - p2[0]) * (yy - p2[1])) * inv
                if b < 0.0 or a + b > 1.0:
                    continue
                grid[row + px] = 1

    filled = sum(grid)
    fill = filled / float(gw * gh)

    # 行内空档（缝）测量
    gaps = []
    for py in range(gh):
        row = py * gw
        runs = []
        start = -1
        for px in range(gw):
            if grid[row + px]:
                if start < 0:
                    start = px
            else:
                if start >= 0:
                    runs.append((start, px))
                    start = -1
        if start >= 0:
            runs.append((start, gw))
        for a, b in zip(runs[:-1], runs[1:]):
            w = (b[0] - a[1]) * (TOTAL_W / gw)
            if w > 0.02:
                gaps.append((w, (py + 0.5) / gh * TOTAL_H))

    gap_max = max((g[0] for g in gaps), default=0.0)
    gap_z = [g[1] for g in gaps]
    return dict(fill=fill, filled=filled, total=gw * gh, gw=gw, gh=gh,
                gap_max=gap_max,
                gap_z_min=(min(gap_z) if gap_z else None),
                gap_z_max=(max(gap_z) if gap_z else None))


# ---------------------------------------------------------------------------
# 导出
# ---------------------------------------------------------------------------
def select_only(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def export_fbx(obj):
    select_only(obj)
    kwargs = dict(
        filepath=FBX_PATH,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=False,
        apply_scale_options='FBX_SCALE_NONE',
        axis_forward='-Z',
        axis_up='Y',
        object_types={'MESH'},
        use_mesh_modifiers=True,
        mesh_smooth_type='OFF',
        colors_type='SRGB',
        prioritize_active_color=True,
        use_triangles=True,
        use_tspace=False,
        bake_anim=False,
        add_leaf_bones=False,
        use_custom_props=False,
        embed_textures=False,
        path_mode='AUTO',
    )
    try:
        bpy.ops.export_scene.fbx(**kwargs)
    except TypeError as exc:
        print("FBX_EXPORT_RETRY_NO_OBJECT_TYPES", repr(exc))
        kwargs.pop("object_types", None)
        bpy.ops.export_scene.fbx(**kwargs)


def export_glb(obj):
    select_only(obj)
    bpy.ops.export_scene.gltf(
        filepath=GLB_PATH,
        export_format='GLB',
        use_selection=True,
        export_apply=False,
        export_texcoords=True,
        export_normals=True,
        export_vertex_color='MATERIAL',
        export_all_vertex_colors=True,
        export_cameras=False,
        export_lights=False,
        export_animations=False,
        export_yup=True,
        export_materials='EXPORT',
    )


def check_export_contents():
    fbx_has_color = False
    try:
        with open(FBX_PATH, "rb") as f:
            data = f.read()
        fbx_has_color = (b"LayerElementColor" in data) or (b"Colors" in data)
    except Exception as exc:
        print("FBX_READ_WARN", repr(exc))

    glb_info = {}
    try:
        with open(GLB_PATH, "rb") as f:
            raw = f.read()
        magic, version, total = struct.unpack_from("<III", raw, 0)
        json_len, json_type = struct.unpack_from("<II", raw, 12)
        doc = json.loads(raw[20:20 + json_len].decode("utf-8"))
        attrs = []
        for m in doc.get("meshes", []):
            for prim in m.get("primitives", []):
                attrs.extend(prim.get("attributes", {}).keys())
        glb_info = dict(magic=hex(magic), version=version, size=total,
                        attributes=sorted(set(attrs)),
                        meshes=len(doc.get("meshes", [])),
                        nodes=len(doc.get("nodes", [])),
                        materials=len(doc.get("materials", [])),
                        has_color0="COLOR_0" in attrs,
                        has_uv="TEXCOORD_0" in attrs)
    except Exception as exc:
        print("GLB_READ_WARN", repr(exc))
    return fbx_has_color, glb_info


# ---------------------------------------------------------------------------
# 预览场景
# ---------------------------------------------------------------------------
def add_camera(name, pos, target, ortho_scale, sensor_fit=None):
    cam_data = bpy.data.cameras.new(name)
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = ortho_scale
    cam_data.clip_start = 0.1
    cam_data.clip_end = 100.0
    if sensor_fit is not None:
        cam_data.sensor_fit = sensor_fit
    cam = bpy.data.objects.new(name, cam_data)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = pos
    direction = Vector(target) - Vector(pos)
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return cam


def add_area_light(name, pos, size, power, color):
    ld = bpy.data.lights.new(name, type='AREA')
    ld.shape = 'SQUARE'
    ld.size = size
    ld.energy = power
    ld.color = color
    lo = bpy.data.objects.new(name, ld)
    bpy.context.scene.collection.objects.link(lo)
    lo.location = pos
    direction = Vector((0.0, 0.0, 1.5)) - Vector(pos)
    lo.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return lo


def setup_scene():
    scene = bpy.context.scene

    world = scene.world
    if world is None:
        world = bpy.data.worlds.new("WonderWorld")
        scene.world = world
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (
        srgb_to_linear(BG_SRGB[0]), srgb_to_linear(BG_SRGB[1]),
        srgb_to_linear(BG_SRGB[2]), 1.0)
    bg.inputs["Strength"].default_value = 1.0

    try:
        scene.view_settings.view_transform = 'Standard'
        scene.view_settings.look = 'None'
        scene.view_settings.exposure = 0.0
        scene.view_settings.gamma = 1.0
        print("VIEW_TRANSFORM", scene.view_settings.view_transform)
    except Exception as exc:
        print("VIEW_TRANSFORM_WARN", repr(exc))

    add_area_light("key_light", (-3.0, -4.0, 5.0), 5.0, 500.0, (1.0, 0.98, 0.95))
    add_area_light("fill_light", (4.5, -3.0, 2.0), 4.0, 140.0, (0.88, 0.94, 1.0))
    add_area_light("rim_light", (1.0, 5.0, 4.5), 3.0, 550.0, (0.80, 0.90, 1.0))

    cams = {
        "front": add_camera("cam_front", (0.0, -PREVIEW_DIST, PREVIEW_CAM_Z),
                            PREVIEW_TARGET, PREVIEW_ORTHO_SCALE),
        "threequarter": add_camera("cam_threequarter",
                                   (PREVIEW_DIST * 0.7071, -PREVIEW_DIST * 0.7071, PREVIEW_CAM_Z),
                                   PREVIEW_TARGET, PREVIEW_ORTHO_SCALE),
        "side": add_camera("cam_side", (PREVIEW_DIST, 0.0, PREVIEW_CAM_Z),
                           PREVIEW_TARGET, PREVIEW_ORTHO_SCALE),
        "portrait": add_camera("cam_portrait", (0.0, -PREVIEW_DIST, PORTRAIT_CAM_Z),
                               (0.0, 0.0, PORTRAIT_CAM_Z), PORTRAIT_ORTHO, 'VERTICAL'),
    }

    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = PREVIEW_SAMPLES
    scene.cycles.use_denoising = True
    try:
        scene.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception:
        pass
    scene.cycles.max_bounces = 4
    scene.cycles.diffuse_bounces = 3
    scene.cycles.glossy_bounces = 2
    scene.cycles.transmission_bounces = 0
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.render.image_settings.color_depth = '8'
    scene.render.use_file_extension = True
    scene.render.use_persistent_data = True

    scene.camera = cams["front"]
    set_resolution(PREVIEW_RES, PREVIEW_RES)
    scene.render.filepath = PREVIEW_PATHS["front"]
    return cams


def set_resolution(rx, ry):
    scene = bpy.context.scene
    scene.render.resolution_x = rx
    scene.render.resolution_y = ry


def render_previews(cams):
    scene = bpy.context.scene
    for key in ("front", "threequarter", "side"):
        set_resolution(PREVIEW_RES, PREVIEW_RES)
        scene.camera = cams[key]
        scene.render.filepath = PREVIEW_PATHS[key]
        t = time.time()
        bpy.ops.render.render(write_still=True)
        print("RENDER_OK", key, "%.2fs" % (time.time() - t), PREVIEW_PATHS[key])

    render_portrait(cams["portrait"])


def render_portrait(cam):
    scene = bpy.context.scene
    set_resolution(PORTRAIT_W, PORTRAIT_H)
    scene.camera = cam
    scene.render.filepath = PREVIEW_PATHS["portrait"]
    t = time.time()
    bpy.ops.render.render(write_still=True)
    print("RENDER_OK portrait", "%.2fs" % (time.time() - t), PREVIEW_PATHS["portrait"])


def load_pixels(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size
    buf = array.array('f', [0.0]) * (w * h * 4)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    return w, h, buf


def background_ref(buf, w, h):
    oo = (2 * w + 2) * 4
    cv = (buf[oo], buf[oo + 1], buf[oo + 2])
    bg_lin = (srgb_to_linear(BG_SRGB[0]), srgb_to_linear(BG_SRGB[1]),
              srgb_to_linear(BG_SRGB[2]))
    bg_srgb = (BG_SRGB[0] / 255.0, BG_SRGB[1] / 255.0, BG_SRGB[2] / 255.0)
    d_lin = sum(abs(cv[k] - bg_lin[k]) for k in range(3))
    d_srgb = sum(abs(cv[k] - bg_srgb[k]) for k in range(3))
    if d_lin <= d_srgb:
        return bg_lin, 0.0040, "linear"
    return bg_srgb, 0.0120, "srgb"


def analyze_image_mask(path, xstride=2, min_count=4):
    try:
        w, h, buf = load_pixels(path)
        bg, tol, space = background_ref(buf, w, h)
        min_col, max_col = w, -1
        rows = []
        for y in range(h):
            off = y * w * 4
            cnt = 0
            rmin = w
            rmax = -1
            for x in range(0, w, xstride):
                o = off + x * 4
                if (abs(buf[o] - bg[0]) > tol or abs(buf[o + 1] - bg[1]) > tol
                        or abs(buf[o + 2] - bg[2]) > tol):
                    cnt += 1
                    if x < rmin:
                        rmin = x
                    if x > rmax:
                        rmax = x
            if cnt >= min_count:
                rows.append(y)
                if rmin < min_col:
                    min_col = rmin
                if rmax > max_col:
                    max_col = rmax
        if not rows:
            return None
        return dict(w=w, h=h, space=space,
                    row_min=min(rows), row_max=max(rows),
                    col_min=min_col, col_max=max_col)
    except Exception as exc:
        print("IMAGE_ANALYZE_WARN", path, repr(exc))
        return None


def analyze_front_render(path):
    st = analyze_image_mask(path, xstride=1, min_count=3)
    if not st:
        return None
    # 512 画幅、ortho 3.90、2.40x3.20 包围矩形对应的像素面积
    rect_w = TOTAL_W / PREVIEW_ORTHO_SCALE * st["w"]
    rect_h = TOTAL_H / PREVIEW_ORTHO_SCALE * st["h"]
    mask_count = 0
    w, h, buf = load_pixels(path)
    bg, tol, space = background_ref(buf, w, h)
    for y in range(h):
        off = y * w * 4
        for x in range(w):
            o = off + x * 4
            if (abs(buf[o] - bg[0]) > tol or abs(buf[o + 1] - bg[1]) > tol
                    or abs(buf[o + 2] - bg[2]) > tol):
                mask_count += 1
    return dict(fill=mask_count / (rect_w * rect_h),
                mask_count=mask_count, rect_px=rect_w * rect_h,
                bbox_w_m=(st["col_max"] - st["col_min"] + 1) / st["w"] * PREVIEW_ORTHO_SCALE,
                bbox_h_m=(st["row_max"] - st["row_min"] + 1) / st["h"] * PREVIEW_ORTHO_SCALE,
                space=space)


def analyze_portrait(path):
    """竖屏构图：底边距、顶边高度、左右留白。row 0 = 画面底部。"""
    st = analyze_image_mask(path, xstride=2, min_count=4)
    if not st:
        return None
    w, h = st["w"], st["h"]
    view_w_m = PORTRAIT_ORTHO * w / float(h)
    px_m = view_w_m / w
    return dict(
        w=w, h=h, space=st["space"],
        bottom_frac=(st["row_min"] + 0.5) / h,
        top_frac=(st["row_max"] + 0.5) / h,
        left_m=st["col_min"] * px_m,
        right_m=(w - 1 - st["col_max"]) * px_m,
        left_pct=st["col_min"] / float(w),
        right_pct=(w - 1 - st["col_max"]) / float(w),
        view_w_m=view_w_m,
    )


def render_silhouette(obj, original_mat):
    """纯黑剪影：材质本身发光为 0，仅按视角菲涅耳加极淡冷色轮廓。"""
    scene = bpy.context.scene
    mat_sil = bpy.data.materials.new("silhouette_mat")
    mat_sil.use_nodes = True
    nt = mat_sil.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (0.22, 0.36, 0.62, 1.0)
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.5
    pw = nt.nodes.new("ShaderNodeMath")
    pw.operation = 'POWER'
    pw.inputs[1].default_value = 5.0
    mu = nt.nodes.new("ShaderNodeMath")
    mu.operation = 'MULTIPLY'
    mu.inputs[1].default_value = 0.32
    nt.links.new(lw.outputs["Facing"], pw.inputs[0])
    nt.links.new(pw.outputs[0], mu.inputs[0])
    nt.links.new(mu.outputs[0], em.inputs["Strength"])
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])

    obj.data.materials[0] = mat_sil

    set_resolution(PORTRAIT_W, PORTRAIT_H)
    scene.camera = bpy.data.objects["cam_portrait"]
    scene.render.filepath = PREVIEW_PATHS["silhouette"]
    t = time.time()
    bpy.ops.render.render(write_still=True)
    print("RENDER_OK silhouette", "%.2fs" % (time.time() - t), PREVIEW_PATHS["silhouette"])

    obj.data.materials[0] = original_mat
    bpy.data.materials.remove(mat_sil, do_unlink=True)
    set_resolution(PREVIEW_RES, PREVIEW_RES)
    scene.camera = bpy.data.objects["cam_front"]
    scene.render.filepath = PREVIEW_PATHS["front"]


# ---------------------------------------------------------------------------
# 测量
# ---------------------------------------------------------------------------
def measure_peak(mesh, rec):
    bd = ring_max_diag(mesh, rec["bottom_idx"])
    td = ring_max_diag(mesh, rec["top_idx"])
    bx, by = ring_span(mesh, rec["bottom_idx"])
    tx, ty = ring_span(mesh, rec["top_idx"])
    hz = max(mesh.vertices[i].co.z for i in rec["all_idx"])
    ratios = []
    for a, b in zip(rec["layers"][:-1], rec["layers"][1:]):
        ratios.append((a["r_b"] - b["r_b"]) / a["r_b"])
    return dict(label=rec["label"], segments=len(rec["layers"]),
                bottom_diag=bd, bottom_span=(bx, by), top_diag=td, top_span=(tx, ty),
                height=hz, ratios=ratios)


def measure_peak_gaps(mesh, peak_records):
    """相邻主峰在正视投影下的净缝宽（逐层求包络：挑檐重叠处取并集）。"""
    layers = {}
    for rec in peak_records:
        arr = []
        for li, L in enumerate(rec["layers"]):
            rb = next(r for r in rec["rings"] if r["kind"] == "bottom" and r["layer"] == li)
            rt = next(r for r in rec["rings"] if r["kind"] == "top" and r["layer"] == li)
            xb = [mesh.vertices[i].co.x for i in rb["idx"]]
            xt = [mesh.vertices[i].co.x for i in rt["idx"]]
            arr.append((L["z_b"], min(xb), max(xb), L["z_t"], min(xt), max(xt)))
        layers[rec["key"]] = arr

    def ext(key, z):
        eq = layers[key]
        xmin, xmax, found = 1e9, -1e9, False
        for (zb, xb0, xb1, zt, xt0, xt1) in eq:
            if zb - 1e-9 <= z <= zt + 1e-9:
                t = (z - zb) / max(1e-9, zt - zb)
                xmin = min(xmin, lerp(xb0, xt0, t))
                xmax = max(xmax, lerp(xb1, xt1, t))
                found = True
        if not found:
            if z < eq[0][0]:
                return eq[0][1], eq[0][2]
            return eq[-1][4], eq[-1][5]
        return xmin, xmax

    out = []
    for ka, kb in (("p0", "p1"), ("p1", "p2")):
        zmax = min(layers[ka][-1][3], layers[kb][-1][3])
        best = (-1e9, None, None, None)
        open_z = []
        open_z06 = []
        for s in range(400):
            z = 0.02 + (zmax - 0.02) * s / 399.0
            _, amax = ext(ka, z)
            bmin, _ = ext(kb, z)
            g = bmin - amax
            if g > 0.02:
                open_z.append(z)
            if g > 0.06:
                open_z06.append(z)
            if g > best[0]:
                best = (g, z, amax, bmin)
        out.append(dict(pair=ka + "-" + kb, max_gap=best[0], max_z=best[1],
                        a_max=best[2], b_min=best[3],
                        open_z=(min(open_z), max(open_z)) if open_z else None,
                        open_z06=(min(open_z06), max(open_z06)) if open_z06 else None))
    return out


def write_readme(stats, sizes):
    p = stats["peaks"]
    peak_lines = "\n".join(
        "- `{k}` {label}：{segs} 段，底径 **{bd:.3f}**（最大对角）/ X 跨度 {bsx:.3f}，"
        "顶径 **{td:.3f}**，实测高 **{h:.3f}**，层间缩径 {ratios}".format(
            k=k, label=p[k]["label"], segs=p[k]["segments"],
            bd=p[k]["bottom_diag"], bsx=p[k]["bottom_span"][0],
            td=p[k]["top_diag"], h=p[k]["height"],
            ratios=" / ".join("%.1f%%" % (r * 100) for r in p[k]["ratios"]))
        for k in ("p0", "p1", "p2"))

    text = f"""# wonder_ab_pillar「暗涌岩柱」低模替身（v4）

Blender 5.3 无头模式程序化生成的 3D 替身，仅资产，未改动 Unity 工程 Assets。

## v4 结构（一整块三峰叠石岩体）
- 尺寸（米）：总高 **{stats['dims'][2]:.3f}**，总宽 **{stats['dims'][0]:.3f}**，进深 **{stats['dims'][1]:.3f}**（高/宽 = {stats['dims'][2]/stats['dims'][0]:.2f}）
- 原点：底部中心 (0, 0, 0)，Z 向上；正面朝 Blender **-Y**
- 三角面：**{stats['tris']}**（上限 1600 / 目标 1300–1550）；顶点 {stats['verts']}
- 对象：单个 mesh `{NAME}`（3 主峰 + 4 厚岩檐 + 基座 + {stats['rocks']} 块石合并）
{peak_lines}
- 三峰底部 x 区间相互重叠，连成一体；只在上半段留窄缝（正视峰间净缝，{stats['gap_text']}）
- 块段：8–10 边不规则棱柱，层顶挑檐 1.09–1.14，隔层内缩环挖 1–2 道 0.048–0.062 m 横槽
- 断口：三峰顶各一块斜切面，倾角 15°/11°/18°、朝向 28°/157°/286°（互不平行），切面顶点色 ×0.78
- 厚岩檐：**{stats['branches']}** 根（左主峰 2 / 中峰 2），根径 {stats['branch_dia'][0]:.3f}–{stats['branch_dia'][1]:.3f} m，
  轴向长 {stats['branch_len'][0]:.3f}–{stats['branch_len'][1]:.3f} m（最大 ≤0.36），末端斜切、上翘 {stats['branch_tilt'][0]:.1f}–{stats['branch_tilt'][1]:.1f}°
- 基座：横跨 2.40 的不规则岩台，顶面高度 **{stats['base_top'][0]:.3f}–{stats['base_top'][1]:.3f} m**，两端略低
- 主峰根部埋入岩台 **{stats['seat'][0]:.3f}–{stats['seat'][1]:.3f} m**
- 石块：**{stats['rocks']}** 块，尺度 {stats['rock_size'][0]:.2f}–{stats['rock_size'][1]:.2f} m，其中半埋 {stats['rock_half']} 块
- 材质：仅 1 个，无贴图；Principled BSDF，Roughness 0.9，Metallic 0，Base Color ← 顶点色 `Col`
- 顶点色：`Col`（FLOAT_COLOR / POINT），R {stats['color'][0]:.3f}–{stats['color'][1]:.3f}、G {stats['color'][2]:.3f}–{stats['color'][3]:.3f}、B {stats['color'][4]:.3f}–{stats['color'][5]:.3f}
- 着色：flat shading（全部硬边）；UV：`UVMap` 平面投影

## 判据自检
- 正视图剪影填充率（几何光栅化，{stats['fill_grid'][0]}×{stats['fill_grid'][1]} 网格，分母 = 2.40×3.20 包围矩形）：
  **{stats['fill']*100:.2f}%**（{stats['fill_filled']} / {stats['fill_total']} 格）→ ≥55% **{'通过' if stats['fill'] >= 0.55 else '未通过'}**
- 渲染图像素法交叉校验：**{stats['fill_render']*100:.2f}%**
- 立柱数量 3（左 3.20 / 中 2.35 / 右 1.70）；横枝 4 根，最大轴向长 {stats['branch_len'][1]:.3f} m ≤0.36，根径最小 {stats['branch_dia'][0]:.3f} m ≥0.16
- 三角面 {stats['tris']} ≤1600

## 导出参数
### FBX（Unity）
- Apply Unit：off，米制；Forward：-Z，Up：Y
- 顶点色：包含（`colors_type='SRGB'`，实测 LayerElementColor 存在 = {stats['fbx_color']}）
- 不导出相机 / 灯光；仅选中 `{NAME}`；三角化导出
- 文件：`{FBX_PATH}`

### GLB（备用）
- Y-up，包含 COLOR_0 顶点色与 UV；attributes = {stats['glb_attrs']}
- 文件：`{GLB_PATH}`

## 预览
- 三视图：512×512 PNG，Cycles CPU，{PREVIEW_SAMPLES} samples + 降噪，背景 #0A141C
- 三台正交相机 ortho_scale = {PREVIEW_ORTHO_SCALE:.2f}，Z = {PREVIEW_CAM_Z:.2f}，距离 {PREVIEW_DIST:.2f} m
- `preview_portrait.png`：1080×1920，正交，sensor_fit=VERTICAL，ortho_scale={PORTRAIT_ORTHO:.2f}（竖向 5.33 m / 横向 {stats['portrait']['view_w_m']:.2f} m），相机看向 Z={PORTRAIT_CAM_Z:.2f}
- 竖屏像素自检（row 0 = 画面底部）：
  - 模型上边缘 **{stats['portrait']['top_frac']*100:.2f}%**（要求 60%±3% → {'通过' if 0.57 <= stats['portrait']['top_frac'] <= 0.63 else '未通过'}）
  - 模型底边距画面底部 **{stats['portrait']['bottom_frac']*100:.2f}%**（要求 ≥2% → {'通过' if stats['portrait']['bottom_frac'] >= 0.02 else '未通过'}）
  - 左右留白 **{stats['portrait']['left_m']:.3f} m / {stats['portrait']['right_m']:.3f} m**（要求各 ≥0.25 m → {'通过' if stats['portrait']['left_m'] >= 0.25 and stats['portrait']['right_m'] >= 0.25 else '未通过'}）
- `portrait_silhouette.png`：同构图，纯黑材质 + 极淡冷色轮廓光

## 输出清单
- `{BLEND_PATH}` — {sizes.get("blend", 0)} bytes
- `{FBX_PATH}` — {sizes.get("fbx", 0)} bytes
- `{GLB_PATH}` — {sizes.get("glb", 0)} bytes
- `{PREVIEW_PATHS["front"]}` — {sizes.get("front", 0)} bytes
- `{PREVIEW_PATHS["threequarter"]}` — {sizes.get("threequarter", 0)} bytes
- `{PREVIEW_PATHS["side"]}` — {sizes.get("side", 0)} bytes
- `{PREVIEW_PATHS["portrait"]}` — {sizes.get("portrait", 0)} bytes
- `{PREVIEW_PATHS["silhouette"]}` — {sizes.get("silhouette", 0)} bytes
- `{README_PATH}` — {sizes.get("readme", 0)} bytes

## 复现
```bat
& "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup -P "I:\\NewWork2026\\SleepBug\\_tools\\blender_gen\\gen_wonder_pillar.py"
```
- 固定随机种子：`random.seed({SEED})` + `mathutils.noise.seed_set({SEED})`
"""
    with open(README_PATH, "w", encoding="utf-8") as f:
        f.write(text)


# ---------------------------------------------------------------------------
# 主流程
# ---------------------------------------------------------------------------
def main():
    print("BLENDER_VERSION", bpy.app.version_string)
    print("SEED", SEED, "NO_OUTPUT", NO_OUTPUT)

    if not NO_OUTPUT:
        os.makedirs(OUT_DIR, exist_ok=True)

    clear_scene()
    (obj, mesh, peak_records, branch_records, rock_records, base, seat,
     scales) = build_mesh()

    mesh.calc_loop_triangles()
    tri_count = len(mesh.loop_triangles)
    vert_count = len(mesh.vertices)

    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    dims = (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))

    peak_stats = {r["key"]: measure_peak(mesh, r) for r in peak_records}

    branch_dia = []
    branch_len = []
    branch_tilt = []
    for br in branch_records:
        branch_dia.append(ring_max_diag(mesh, br["root_idx"]))
        branch_len.append(br["L"])
        branch_tilt.append(br["tilt"])

    rock_sizes = [r["size"] for r in rock_records]
    rock_half = sum(1 for r in rock_records if r["half_buried"])

    ca = mesh.color_attributes.get("Col")
    ch_min = [1.0, 1.0, 1.0]
    ch_max = [0.0, 0.0, 0.0]
    val_min, val_max = 1.0, 0.0
    for d in ca.data:
        c = d.color
        for k in range(3):
            ch_min[k] = min(ch_min[k], c[k])
            ch_max[k] = max(ch_max[k], c[k])
        val_min = min(val_min, c[0])
        val_max = max(val_max, c[2])

    fill = raster_silhouette(mesh)
    peak_gaps = measure_peak_gaps(mesh, peak_records)
    seat_vals = [seat[r["key"]] for r in peak_records]

    print("=== SELF CHECK v4 ===")
    print("TRIANGLES", tri_count)
    print("VERTICES", vert_count)
    print("MESH_OBJECTS", len([o for o in bpy.context.scene.objects if o.type == 'MESH']))
    print("BBOX_DIMS", "X=%.4f Y=%.4f Z=%.4f" % dims)
    print("BBOX_MIN", "X=%.4f Y=%.4f Z=%.4f" % (min(xs), min(ys), min(zs)))
    print("BBOX_MAX", "X=%.4f Y=%.4f Z=%.4f" % (max(xs), max(ys), max(zs)))
    print("GLOBAL_SCALE", "SX=%.5f SY=%.5f SZ=%.5f" % scales)
    print("PEAK_COUNT", len(PEAKS))
    for key in ("p0", "p1", "p2"):
        s = peak_stats[key]
        print("PEAK", key, s["label"], "SEGMENTS=%d" % s["segments"],
              "BOTTOM_D=%.4f BOTTOM_SPAN_X=%.4f BOTTOM_SPAN_Y=%.4f" % (
                  s["bottom_diag"], s["bottom_span"][0], s["bottom_span"][1]),
              "TOP_D=%.4f TOP_SPAN=(%.4f,%.4f)" % (
                  s["top_diag"], s["top_span"][0], s["top_span"][1]),
              "HEIGHT=%.4f" % s["height"],
              "RATIOS=" + ",".join("%.1f%%" % (r * 100) for r in s["ratios"]))
    print("SEAT_DEPTH", " ".join("%s=%.4f" % (r["key"], seat[r["key"]])
                                  for r in peak_records))
    for g in peak_gaps:
        print("PEAK_GAP", g["pair"], "MAX=%.4f" % g["max_gap"],
              "AT_Z=%.3f" % g["max_z"],
              "A_RIGHT=%.3f B_LEFT=%.3f" % (g["a_max"], g["b_min"]),
              "GAP>0.02_Z", ("%.3f..%.3f" % g["open_z"]) if g["open_z"] else "closed",
              "GAP>=0.06_Z", ("%.3f..%.3f" % g["open_z06"]) if g["open_z06"] else "none")
    print("BASE_TOP_Z", "MIN=%.4f MAX=%.4f" % (base["top_z_min"], base["top_z_max"]))
    print("ROCKS", len(rock_records), "HALF_BURIED", rock_half,
          "SIZE_MIN=%.3f SIZE_MAX=%.3f" % (min(rock_sizes), max(rock_sizes)))
    print("BRANCHES", len(branch_records),
          "LEN_MIN=%.3f LEN_MAX=%.3f" % (min(branch_len), max(branch_len)),
          "ROOT_DIA_MIN=%.4f ROOT_DIA_MAX=%.4f" % (min(branch_dia), max(branch_dia)),
          "TILT=%.1f..%.1f" % (min(branch_tilt), max(branch_tilt)))
    print("COLOR_LAYER", ca.name, ca.data_type, ca.domain, len(ca.data))
    print("COLOR_RANGE", "R=%.3f..%.3f G=%.3f..%.3f B=%.3f..%.3f" % (
        ch_min[0], ch_max[0], ch_min[1], ch_max[1], ch_min[2], ch_max[2]))
    print("FRONT_FILL_GEOM %.4f (%d/%d grid %dx%d)" % (
        fill["fill"], fill["filled"], fill["total"], fill["gw"], fill["gh"]))
    print("ROW_HOLE_MAX_ALL_GEOM %.4f" % fill["gap_max"],
          "(silhouette row holes incl. isolated boulders; NOT the peak slit)",
          "Z_RANGE", ("%.3f..%.3f" % (fill["gap_z_min"], fill["gap_z_max"])
                      if fill["gap_z_min"] is not None else "none"))
    print("MATERIALS", len(bpy.data.materials), [m.name for m in bpy.data.materials])
    print("GEOM_HASH", geometry_hash(mesh))

    gap_best = max(peak_gaps, key=lambda g: g["max_gap"])
    gap_z = gap_best["open_z"] if gap_best["open_z"] else (0.0, 0.0)

    def gap_line(g):
        if g["open_z06"]:
            return "%s 最大 %.3f m（≥0.06 m 缝宽在 Z %.2f–%.2f）" % (
                g["pair"], g["max_gap"], g["open_z06"][0], g["open_z06"][1])
        return "%s 最大 %.3f m（<0.06 m 发丝缝，视为连体）" % (g["pair"], g["max_gap"])

    gap_text = "；".join(gap_line(g) for g in peak_gaps)

    stats = dict(tris=tri_count, verts=vert_count, dims=dims, peaks=peak_stats,
                 rocks=len(rock_records), rock_size=(min(rock_sizes), max(rock_sizes)),
                 rock_half=rock_half,
                 branches=len(branch_records),
                 branch_len=(min(branch_len), max(branch_len)),
                 branch_dia=(min(branch_dia), max(branch_dia)),
                 branch_tilt=(min(branch_tilt), max(branch_tilt)),
                 base_top=(base["top_z_min"], base["top_z_max"]),
                 seat=(min(seat_vals), max(seat_vals)),
                 color=(ch_min[0], ch_max[0], ch_min[1], ch_max[1], ch_min[2], ch_max[2]),
                 fill=fill["fill"], fill_filled=fill["filled"], fill_total=fill["total"],
                 fill_grid=(fill["gw"], fill["gh"]),
                 gap_max=gap_best["max_gap"], gap_z=gap_z,
                 gap_text=gap_text, row_gap_max=fill["gap_max"],
                 fill_render=0.0, fbx_color=False, glb_attrs=[],
                 portrait=dict(top_frac=0.0, bottom_frac=0.0, left_m=0.0, right_m=0.0,
                               left_pct=0.0, right_pct=0.0, view_w_m=0.0))

    if NO_OUTPUT:
        print("NO_OUTPUT_MODE_DONE", "%.2fs" % (time.time() - T0))
        return stats

    export_fbx(obj)
    export_glb(obj)
    fbx_has_color, glb_info = check_export_contents()
    print("FBX_HAS_VERTEX_COLOR", fbx_has_color)
    print("GLB_INFO", glb_info)

    cams = setup_scene()
    scene = bpy.context.scene
    scene.camera = cams["front"]
    scene.render.filepath = PREVIEW_PATHS["front"]

    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("SAVED_BLEND", BLEND_PATH)
    select_only(obj)

    render_previews(cams)

    # 正视图像素法交叉校验
    fr = analyze_front_render(PREVIEW_PATHS["front"])
    if fr:
        stats["fill_render"] = fr["fill"]
        print("FRONT_FILL_RENDER %.4f (mask=%d rect_px=%.0f bbox=%.2fx%.2f m %s)" % (
            fr["fill"], fr["mask_count"], fr["rect_px"],
            fr["bbox_w_m"], fr["bbox_h_m"], fr["space"]))

    # 竖屏构图自检（不达标自动微调相机再渲，最多 3 次）
    portrait = None
    for attempt in range(3):
        portrait = analyze_portrait(PREVIEW_PATHS["portrait"])
        if portrait:
            ok = (0.57 <= portrait["top_frac"] <= 0.63
                  and portrait["bottom_frac"] >= 0.02
                  and portrait["left_m"] >= 0.25 and portrait["right_m"] >= 0.25)
            print("PORTRAIT_TRY", attempt + 1,
                  "TOP=%.4f BOTTOM=%.4f LEFT_M=%.4f RIGHT_M=%.4f" % (
                      portrait["top_frac"], portrait["bottom_frac"],
                      portrait["left_m"], portrait["right_m"]))
            if ok:
                break
        cam = cams["portrait"]
        # 在 底边≥2% / 顶边≤63% 的交集内取中值 2.532（相机水平，只改 Z）
        cam.location.z = 2.532
        render_portrait(cam)

    if portrait:
        stats["portrait"] = portrait
        print("PORTRAIT_SIZE", portrait["w"], portrait["h"], "PIXEL_SPACE", portrait["space"])
        print("PORTRAIT_MODEL_BOTTOM_FRAC %.4f" % portrait["bottom_frac"])
        print("PORTRAIT_MODEL_TOP_FRAC %.4f" % portrait["top_frac"])
        print("PORTRAIT_MODEL_HEIGHT_FRAC %.4f" % (portrait["top_frac"] - portrait["bottom_frac"]))
        print("PORTRAIT_SIDE_MARGIN_M L=%.4f R=%.4f (view width %.4f m)" % (
            portrait["left_m"], portrait["right_m"], portrait["view_w_m"]))

    # 可选：纯黑剪影
    try:
        render_silhouette(obj, obj.data.materials[0])
        print("SILHOUETTE_OK", PREVIEW_PATHS["silhouette"])
    except Exception as exc:
        print("SILHOUETTE_SKIP", repr(exc))

    # 文件清单
    paths = {
        "blend": BLEND_PATH, "fbx": FBX_PATH, "glb": GLB_PATH,
        "front": PREVIEW_PATHS["front"],
        "threequarter": PREVIEW_PATHS["threequarter"],
        "side": PREVIEW_PATHS["side"],
        "portrait": PREVIEW_PATHS["portrait"],
        "silhouette": PREVIEW_PATHS["silhouette"],
    }
    sizes = {}
    for key, path in paths.items():
        size = os.path.getsize(path) if os.path.exists(path) else -1
        sizes[key] = size
        print("FILE", key, path, size)

    stats["fbx_color"] = fbx_has_color
    stats["glb_attrs"] = glb_info.get("attributes", [])
    sizes["readme"] = 0
    write_readme(stats, sizes)
    # 自引用字节数会随数字长度变化，迭代到稳定
    for _ in range(3):
        new_size = os.path.getsize(README_PATH)
        if new_size == sizes["readme"]:
            break
        sizes["readme"] = new_size
        write_readme(stats, sizes)
    sizes["readme"] = os.path.getsize(README_PATH)
    print("FILE readme", README_PATH, sizes["readme"])

    print("CAMERAS", "ORTHO scale=%.2f z=%.2f dist=%.2f target_z=%.2f" % (
        PREVIEW_ORTHO_SCALE, PREVIEW_CAM_Z, PREVIEW_DIST, PREVIEW_TARGET[2]))
    print("PORTRAIT_CAMERA", "ORTHO scale=%.2f z=%.2f res=%dx%d sensor_fit=VERTICAL" % (
        PORTRAIT_ORTHO, PORTRAIT_CAM_Z, PORTRAIT_W, PORTRAIT_H))
    print("TOTAL_SECONDS", "%.2f" % (time.time() - T0))
    print("EXIT_OK")
    return stats


if __name__ == "__main__":
    random.seed(SEED)
    try:
        noise.seed_set(SEED)
    except Exception as exc:
        print("NOISE_SEED_WARN", repr(exc))
    main()
