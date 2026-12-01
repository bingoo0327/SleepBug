# -*- coding: utf-8 -*-
"""
潮涌井（TideWellPreview）柱子 1:1 白模导出。

数据来源（唯一真值，改代码后请同步这里）：
  TideWellPreview.cs:22  const float CylR   = 0.065f;   // 半径
  TideWellPreview.cs:23  const float CylLen = 0.28f;    // 柱长（朝镜头方向）
  TideWellPreview.cs:60  ColsPerRow = {6,5,6,5,6}       // 28 柱
  TideWellPreview.cs:821 float y0 = 1.85f, yStep = 1f
  TideWellPreview.cs:965-983 技能柱缩放倍率
  TideWellPreview.cs:1029 图标板 worldSize = max(0.42, CylR*6.5)

输出 OBJ（单位 = Unity 世界单位/米，Y-up）：
  *_yup.obj   轴沿 +Y，与 SleepBugPrims.CylinderMesh 约定一致，导入后 rotation=(90,0,0) 即可
  *_zaxis.obj 轴沿 +Z，即游戏内最终朝向（相机在 z=-18.5 朝 +Z 看）
"""

import math
import os

CYL_R = 0.065
CYL_LEN = 0.28

# 技能：名 -> (直径倍率, 长度倍率)  见 ApplySkillToPeg()
SKILLS = {
    "Common":    (2.0, 1.00),
    "Drop":      (2.2, 1.15),
    "Split":     (2.4, 1.35),
    "Explosion": (2.6, 1.10),
}

ICON_SIZE = max(0.42, CYL_R * 6.5)   # 0.4225

OUT_DIR = r"I:\NewWork2026\SleepBug\3D文件\TideWell_Peg"
UNITY_DIR = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Art\Models\TideWell"

SIDES = 24


def cylinder_mesh(diameter, length, sides=SIDES):
    """轴沿 +Y、直径 1:1、长度 1:1、中心在原点的圆柱（含两端盖）。"""
    r = diameter * 0.5
    h = length * 0.5
    verts, norms, uvs, faces = [], [], [], []

    # 侧壁
    for i in range(sides + 1):
        u = float(i) / sides
        a = u * math.pi * 2.0
        x, z = math.cos(a) * r, math.sin(a) * r
        nx, nz = math.cos(a), math.sin(a)
        verts.append((x, -h, z)); norms.append((nx, 0.0, nz)); uvs.append((u, 0.0))
        verts.append((x,  h, z)); norms.append((nx, 0.0, nz)); uvs.append((u, 1.0))
    for i in range(sides):
        i0 = i * 2
        faces.append((i0, i0 + 1, i0 + 2))
        faces.append((i0 + 2, i0 + 1, i0 + 3))

    # 顶盖(+Y)
    tc = len(verts)
    verts.append((0.0, h, 0.0)); norms.append((0.0, 1.0, 0.0)); uvs.append((0.5, 0.5))
    ts = len(verts)
    for i in range(sides):
        a = float(i) / sides * math.pi * 2.0
        cx, cz = math.cos(a) * r, math.sin(a) * r
        verts.append((cx, h, cz)); norms.append((0.0, 1.0, 0.0))
        uvs.append((cx / diameter + 0.5, cz / diameter + 0.5))
    for i in range(sides):
        faces.append((tc, ts + i, ts + (i + 1) % sides))

    # 底盖(-Y)
    bc = len(verts)
    verts.append((0.0, -h, 0.0)); norms.append((0.0, -1.0, 0.0)); uvs.append((0.5, 0.5))
    bs = len(verts)
    for i in range(sides):
        a = float(i) / sides * math.pi * 2.0
        cx, cz = math.cos(a) * r, math.sin(a) * r
        verts.append((cx, -h, cz)); norms.append((0.0, -1.0, 0.0))
        uvs.append((cx / diameter + 0.5, cz / diameter + 0.5))
    for i in range(sides):
        faces.append((bc, bs + (i + 1) % sides, bs + i))

    return verts, norms, uvs, faces


def quad_mesh(size):
    """XY 平面上的正方形（法线 +Z），中心原点，用于图标板参照。"""
    h = size * 0.5
    verts = [(-h, -h, 0.0), (h, -h, 0.0), (h, h, 0.0), (-h, h, 0.0)]
    norms = [(0.0, 0.0, 1.0)] * 4
    uvs = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    faces = [(0, 1, 2), (0, 2, 3)]
    return verts, norms, uvs, faces


def rotate_x90(verts, norms):
    """Unity Rx(90)：(x,y,z)->(x,-z,y)，轴由 +Y 转到 +Z（行列式 +1，绕序不变）。"""
    v = [(x, -z, y) for (x, y, z) in verts]
    n = [(x, -z, y) for (x, y, z) in norms]
    return v, n


def write_obj(path, groups, header):
    """groups: [(name, verts, norms, uvs, faces), ...]"""
    lines = [header, ""]
    voff = 0
    for name, verts, norms, uvs, faces in groups:
        lines.append("o %s" % name)
        for (x, y, z) in verts:
            lines.append("v %.6f %.6f %.6f" % (x, y, z))
        for (u, v) in uvs:
            lines.append("vt %.6f %.6f" % (u, v))
        for (x, y, z) in norms:
            lines.append("vn %.6f %.6f %.6f" % (x, y, z))
        for (a, b, c) in faces:
            ia, ib, ic = a + 1 + voff, b + 1 + voff, c + 1 + voff
            lines.append("f %d/%d/%d %d/%d/%d %d/%d/%d" % (
                ia, ia, ia, ib, ib, ib, ic, ic, ic))
        voff += len(verts)
        lines.append("")
    with open(path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print("  ->", path)


def build(diameter, length, name, note):
    v, n, uv, f = cylinder_mesh(diameter, length)
    header = ("# %s | diameter=%.4f length=%.4f | %s | unit=meter(Unity)\n"
              "# exported by _tools/export_peg_model.py" % (name, diameter, length, note))
    write_obj(os.path.join(OUT_DIR, "%s_yup.obj" % name),
              [("%s_yup" % name, v, n, uv, f)], header + "\n# axis=+Y, origin=center")
    v2, n2 = rotate_x90(v, n)
    write_obj(os.path.join(OUT_DIR, "%s_zaxis.obj" % name),
              [("%s_zaxis" % name, v2, n2, uv, f)], header + "\n# axis=+Z (in-game facing)")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(UNITY_DIR, exist_ok=True)

    print("[1] 单柱导出")
    for name, (dm, lm) in SKILLS.items():
        build(CYL_R * dm, CYL_LEN * lm, "Peg_%s" % name,
              "CylR*%.1f x CylLen*%.2f" % (dm, lm))

    print("[2] 图标板参照 %.4f x %.4f" % (ICON_SIZE, ICON_SIZE))
    v, n, uv, f = quad_mesh(ICON_SIZE)
    write_obj(os.path.join(OUT_DIR, "Peg_IconPlate.obj"),
              [("IconPlate", v, n, uv, f)],
              "# 技能图标片参照 % .4f 见方 | 贴在柱端面外 0.55(单位柱) 处\n"
              "# unit=meter(Unity)" % ICON_SIZE)

    print("[3] 28 柱整场排布参照")
    cols_per_row = [6, 5, 6, 5, 6]
    y0, y_step, x_span = 1.85, 1.0, 5.045   # _boardW 运行时值(1080x1920)
    groups = []
    for row, cols in enumerate(cols_per_row):
        y = y0 + row * y_step
        for c in range(cols):
            t = (c + 1.0) / (cols + 1.0)
            x = (t - 0.5) * x_span
            v, n, uv, f = cylinder_mesh(CYL_R * 2.0, CYL_LEN)
            v = [(vx + x, vy + y, vz) for (vx, vy, vz) in v]
            groups.append(("peg_r%d_c%d" % (row, c), v, n, uv, f))
    write_obj(os.path.join(OUT_DIR, "PegLayout_28.obj"), groups,
              "# 潮涌井 28 柱整场排布参照 | xSpan=%.3f y0=%.2f yStep=%.2f\n"
              "# 列间距=%.3f 行间距=%.2f | 单位=米 | 仅供美术看密度与间距，勿导入工程"
              % (x_span, y0, y_step, x_span / 7.0, y_step))

    print("[4] 复制到 Unity 工程 Assets/Art/Models/TideWell/")
    import shutil
    for fn in os.listdir(OUT_DIR):
        if fn.endswith(".obj") and fn != "PegLayout_28.obj":
            shutil.copy2(os.path.join(OUT_DIR, fn), os.path.join(UNITY_DIR, fn))
            print("  copy", fn)

    print("\n尺寸速查（直径 x 长度，米）：")
    for name, (dm, lm) in SKILLS.items():
        print("  %-12s %.4f x %.4f" % (name, CYL_R * dm, CYL_LEN * lm))
    print("  IconPlate    %.4f x %.4f" % (ICON_SIZE, ICON_SIZE))


if __name__ == "__main__":
    main()
