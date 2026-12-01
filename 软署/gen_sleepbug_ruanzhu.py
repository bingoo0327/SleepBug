# -*- coding: utf-8 -*-
"""深海助眠游戏软件 V1.0.0 —— 软著申请材料生成器"""
import os
from pathlib import Path
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from PIL import Image

# 路径
SCRIPTS_DIR = Path(r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts")
SHOTS_DIR = Path(r"I:\NewWork2026\SleepBug\软署")
OUT = Path(r"I:\NewWork2026\SleepBug\软署\补正材料")
OUT.mkdir(parents=True, exist_ok=True)

APP_NAME = "深海助眠游戏软件"
VER = "V1.0.0"

# 注册字体
FONT = "Helvetica"
for fp in [r"C:\Windows\Fonts\simsun.ttc", r"C:\Windows\Fonts\simhei.ttf"]:
    if os.path.exists(fp):
        try:
            pdfmetrics.registerFont(TTFont("CNFont", fp))
            FONT = "CNFont"
            break
        except: pass

PAGES = 30      # 前/后各30页
LINES = 50      # 每页50行

# ---------- 1. 收集源代码 ----------
cs_files = sorted(SCRIPTS_DIR.rglob("*.cs"))
print(f"找到 {len(cs_files)} 个C#文件")

all_lines = []
for f in cs_files:
    try:
        text = f.read_text(encoding="utf-8", errors="ignore")
        all_lines.append(f"// ============================================================")
        all_lines.append(f"// 文件: {f.name}")
        all_lines.append(f"// ============================================================")
        all_lines.extend(text.splitlines())
        all_lines.append("")
    except Exception as e:
        print(f"跳过 {f.name}: {e}")

print(f"总行数: {len(all_lines)}")

front = all_lines[:PAGES*LINES]
back = all_lines[-PAGES*LINES:] if len(all_lines) > PAGES*LINES*2 else all_lines[PAGES*LINES:]

def write_source_pdf(lines, tag, outname):
    c = canvas.Canvas(str(OUT / outname), pagesize=A4)
    W, H = A4
    ml, mt = 20*mm, 20*mm
    line_h = 12  # 像素行高
    for i, line in enumerate(lines):
        page_num = i // LINES
        line_in_page = i % LINES
        if line_in_page == 0 and i > 0:
            c.showPage()
        # 页眉
        c.setFont(FONT, 9)
        c.drawString(ml, H - 12*mm, f"{APP_NAME} {VER} · 源程序鉴别材料（{tag}30页）")
        c.setFont(FONT, 7)
        c.drawRightString(W - ml, H - 12*mm, f"第 {page_num+1} 页")
        # 代码行
        c.setFont("Courier", 7)
        safe = line[:100]  # 截断过长行
        c.drawString(ml, H - 18*mm - line_in_page*line_h, safe)
    c.save()
    print(f"生成: {outname}")

write_source_pdf(front, "前", "源程序_前30页.pdf")
write_source_pdf(back, "后", "源程序_后30页.pdf")

# 合并前后
from pypdf import PdfWriter
w = PdfWriter()
for fn in ["源程序_前30页.pdf", "源程序_后30页.pdf"]:
    r = __import__("pypdf").PdfReader(str(OUT/fn))
    for p in r.pages: w.add_page(p)
with open(OUT/"源程序_前后各30页_共60页.pdf","wb") as f: w.write(f)
print("合并完成: 源程序_前后各30页_共60页.pdf")

# ---------- 2. 操作说明书 ----------
shots = sorted([p for p in (SHOTS_DIR/"_tmpimg").glob("*.jpg")])
print(f"\n操作说明书用图: {len(shots)} 张")

c = canvas.Canvas(str(OUT / f"{APP_NAME}操作说明书.pdf"), pagesize=A4)
W, H = A4

# 封面
c.setFont(FONT, 28)
c.drawCentredString(W/2, H*0.6, APP_NAME)
c.setFont(FONT, 16)
c.drawCentredString(W/2, H*0.52, f"{VER} 操作说明书")
c.showPage()

# 每页放2张图+说明
ml = 20*mm
chapters = [
    ("启动界面", "游戏启动后进入主界面，展示游戏标题与开始按钮。"),
    ("主玩法", "核心玩法场景，玩家操控水母在深海中移动。"),
    ("小玩法入口", "从主界面进入各种小游戏玩法的入口。"),
    ("小玩法场景", "小游戏玩法的实际游玩场景。"),
    ("小玩法技能", "技能选择与释放界面。"),
    ("游戏角色切换", "切换不同水母角色的界面。"),
    ("游戏设置", "游戏设置界面，可调节音效等。"),
    ("排行榜", "排行榜界面展示玩家成绩。"),
    ("游戏物品图鉴", "收集物品的图鉴界面。"),
    ("主玩法过关", "主玩法关卡过关界面。"),
]

si = 0
for ch_title, desc in chapters:
    # 找对应截图
    matched = [p for p in shots if ch_title.replace("游戏","").replace("主玩法","主玩法") in p.name or p.name.startswith(ch_title[:4])]
    if not matched:
        # 按顺序取
        matched = shots[si:si+2] if si < len(shots) else []
    for img_path in matched[:2]:
        if not img_path.exists(): continue
        c.setFont(FONT, 14)
        c.drawString(ml, H-25*mm, ch_title)
        c.setFont(FONT, 10)
        c.drawString(ml, H-32*mm, desc)
        # 插图
        try:
            im = Image.open(img_path)
            iw, ih = im.size
            max_w = W - 40*mm
            max_h = H - 70*mm
            ratio = min(max_w/iw, max_h/ih)
            dw, dh = iw*ratio, ih*ratio
            x = (W-dw)/2
            y = H - 40*mm - dh
            c.drawImage(str(img_path), x, y, width=dw, height=dh)
        except Exception as e:
            c.drawString(ml, H-50*mm, f"[图片加载失败: {img_path.name}]")
        c.showPage()
        si += 1

c.save()
print(f"生成: {APP_NAME}操作说明书.pdf")
print(f"\n=== 全部完成，输出目录: {OUT} ===")
for f in OUT.glob("*.pdf"):
    print(f"  {f.name}  ({round(f.stat().st_size/1024)}KB)")
