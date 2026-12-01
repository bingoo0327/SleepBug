# -*- coding: utf-8 -*-
"""
软著说明书 · 截图批处理（v2 · 实机版）

数据源变更（2026-09-19）：
  旧：软署\\*.png                 —— 9/18 那批，来自早期构建（按钮绿色、文案「弹珠/80升」、
                                    软件名「深浮 SleepBug v0.1」、球面带 S_GlowSoft 水印）
  新：软署\\游戏截图\\*.png        —— 真机（iPhone 14/15 Pro Max，1290×2796）实拍，
                                    全部为当前构建，**无任何开发浮层**

本脚本做的事（顺序固定）：
  1. 读取真机原图（不裁不修，只等比缩放）
  2. 统一缩放至 WIDTH 宽（保留原生 1290:2796 比例，含 iOS 底部手势条 —— 真机原貌，不做移除）
  3. 按说明书图位规范命名，写入 软著材料\\截图\\
  4. 未占用的真机图写入 软著材料\\截图\\备用图\\

用法：改了映射表或换了原图后直接重跑即可（幂等）。
"""
import os
import shutil
from PIL import Image

BASE = r"I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\软著材料"
SRC = r"I:\NewWork2026\SleepBug\软署\游戏截图"
DST = os.path.join(BASE, "截图")
SPARE = os.path.join(DST, "备用图")
ARCHIVE = os.path.join(DST, "_归档-旧构建-20260919")

# 统一输出宽度：640px（在 6.8cm 版式下约 239dpi，比上一版 540px 更清晰）
WIDTH = 640

# 说明书图位 → 真机原图
JOBS = [
    # (源文件名, 输出文件名)
    ("主玩法1.png",                      "01-主界面与深度进度.png"),  # 图2 上浮过程与深度进度
    ("角色图鉴.png",                     "02-形态商城.png"),          # 图4 水母形态列表
    ("物品图鉴.png",                     "03-垃圾图鉴.png"),          # 图5 垃圾图鉴与收集进度
    ("小玩法界面.png",                   "04-潮涌井入口.png"),        # 图6 潮涌井入口与体力状态
    ("小玩法1.png",                      "05-潮涌井局内.png"),        # 图6-2 潮涌井局内玩法
    ("小玩法技能界面.png",                "06-技能库.png"),            # 图6-3 技能库（局外养成）
    ("设置界面.png",                     "07-设置.png"),              # 图9 设置界面
    ("微信图片_20260919144650_1145_41.png", "08-启动首屏.png"),        # 图1 启动首屏（忠告+名称+8+）
    ("主玩法3.png",                      "09-收集垃圾.png"),          # 图3 收集海底垃圾
    ("排行榜.png",                       "10-排行榜.png"),            # 图7 排行榜界面
    # ↓ 图8 目前仍缺。拍好后把真机原图命名为「离线归来.png」丢进 软署\游戏截图\，
    #   跑本脚本 → 生成 截图\11-离线归来.png → 再跑 gen_manual.py / gen_manual_pdf.py 即自动入册。
    ("离线归来.png",                     "11-离线归来.png"),           # 图8 离线归来提示（顶部横幅）
]

# 未被说明书引用的真机图（留档，不参与排版）
SPARES = [
    ("主玩法2.png",   "90-备用-主玩法-浮游密集.png"),
    ("主玩法4.png",   "91-备用-主玩法-垃圾较多.png"),
    ("小玩法2.png",   "92-备用-小玩法-气泡密集.png"),
    ("小玩法3.png",   "93-备用-小玩法-1of5.png"),
    ("小玩法4.png",   "94-备用-小玩法-5of5通关.png"),
    ("小玩法5.png",   "95-备用-小玩法-2of5.png"),
    ("小玩法技能升级.png", "96-备用-技能库-水滴不足态.png"),
    ("小玩法技能选择.png", "97-备用-技能三选一.png"),
]


def archive_old(keep):
    """把「不是本次产出」的旧图移入归档目录，不删除。
    幂等：重跑时本次产出（keep 集合）不会被再移动一次。"""
    os.makedirs(ARCHIVE, exist_ok=True)
    moved = []
    for f in sorted(os.listdir(DST)):
        p = os.path.join(DST, f)
        if os.path.isfile(p) and f.lower().endswith(".png") and f not in keep:
            shutil.move(p, os.path.join(ARCHIVE, f))
            moved.append(f)
    return moved


def run(pairs, out_dir, tag):
    os.makedirs(out_dir, exist_ok=True)
    print(f"\n=== {tag} -> {out_dir}")
    print(f"{'输出':34s} {'原尺寸':>11s} -> {'新尺寸':>11s}  文件大小")
    miss = []
    for src_name, dst_name in pairs:
        src = os.path.join(SRC, src_name)
        if not os.path.exists(src):
            print(f"{dst_name:34s}  ❌ 源文件缺失: {src_name}")
            miss.append(src_name)
            continue
        im = Image.open(src).convert("RGB")
        ow, oh = im.size
        nh = int(round(oh * WIDTH / ow))
        im = im.resize((WIDTH, nh), Image.LANCZOS)
        out = os.path.join(out_dir, dst_name)
        im.save(out, optimize=True)
        print(f"{dst_name:34s} {ow}x{oh:<6d} -> {WIDTH}x{nh:<6d}  {os.path.getsize(out)//1024}KB")
    return miss


if __name__ == "__main__":
    if not os.path.isdir(SRC):
        raise SystemExit(f"源目录不存在：{SRC}")

    keep = {d for _, d in JOBS} | {d for _, d in SPARES}
    moved = archive_old(keep)
    print(f"已归档非本次产出 {len(moved)} 张 -> {ARCHIVE}")
    if moved:
        print("   " + "、".join(moved))

    miss = run(JOBS, DST, "说明书图位")
    run(SPARES, SPARE, "备用图")

    print("\n--- 汇总 ---")
    files = sorted(f for f in os.listdir(DST) if f.lower().endswith(".png"))
    print(f"截图\\ 成品 {len(files)} 张：")
    for f in files:
        im = Image.open(os.path.join(DST, f))
        print(f"   {f:34s} {im.size[0]}x{im.size[1]}")
    if miss:
        print("缺失源文件：" + "、".join(miss))
    if "11-离线归来.png" not in files:
        print("\n!! 图 8「离线归来提示（顶部横幅）」仍缺：真机放置 >=1 小时后重进抓顶部横幅，"
              "存为 软署\\游戏截图\\离线归来.png，再跑本脚本 + 两个 gen_manual 脚本。")
