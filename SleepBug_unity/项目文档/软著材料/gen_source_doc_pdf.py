# -*- coding: utf-8 -*-
"""
生成软著「源程序文档」PDF 版（与 01-源程序文档_深海助眠V1.0.docx 同源同规格）
- 取材：正式工程 Assets/Scripts 下的运行时原创代码（Core/ + View/，剔除 Editor）
- 规格：前 30 页 + 后 30 页，共 60 页；每页 60 行
- 页眉：《深海助眠》V1.0  源代码
- 页脚：第 X 页  共 60 页
- 字体：代码用 Consolas（等宽），中文注释用宋体（逐字符混排）
用法：直接运行；改了 SRC/OUT 或页数规格后重跑即可。
"""
import os, glob, re
from reportlab.pdfgen import canvas
from reportlab.lib.pagesizes import A4
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont

# ---------------- 配置 ----------------
SRC   = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts"
OUT   = r"I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\软著材料\01-源程序文档_深海助眠V1.0.pdf"
TITLE = "《深海助眠》V1.0  源代码"

LINES_PER_PAGE = 60
FRONT_PAGES, BACK_PAGES = 30, 30
TOTAL_PAGES = FRONT_PAGES + BACK_PAGES

FONT_MONO = "Consola"      # 代码/半角
FONT_CJK  = "SimSun"       # 中文
FONT_FILE = {
    FONT_MONO: r"C:\Windows\Fonts\consola.ttf",
    FONT_CJK:  r"C:\Windows\Fonts\simsun.ttc",
}
FONT_SIZE   = 8.0          # 正文基准字号
LINE_HEIGHT = 12.5         # 行距（60 行/页）
TAB = 4                    # tab 展开宽度
MARGIN = 42.5              # 上下左右边距（pt，≈1.5cm）

pdfmetrics.registerFont(TTFont(FONT_MONO, FONT_FILE[FONT_MONO]))
pdfmetrics.registerFont(TTFont(FONT_CJK,  FONT_FILE[FONT_CJK], subfontIndex=0))

CJK_RE = re.compile(r"[\u1100-\u11ff\u2e80-\u9fff\u3000-\u303f\uac00-\ud7af\uf900-\ufaff\ufe30-\ufe4f\uff00-\uffef]")


def split_runs(text):
    """把一行按 中文/半角 切成若干段，便于逐段用不同字体绘制。"""
    out = []
    for ch in text:
        key = FONT_CJK if CJK_RE.match(ch) else FONT_MONO
        if out and out[-1][0] == key:
            out[-1][1] += ch
        else:
            out.append([key, ch])
    return out


def line_width(text, size):
    w = 0.0
    for font, seg in split_runs(text):
        w += pdfmetrics.stringWidth(seg, font, size)
    return w


def draw_line(c, x, y, text, size):
    for font, seg in split_runs(text):
        c.setFont(font, size)
        c.drawString(x, y, seg)
        x += pdfmetrics.stringWidth(seg, font, size)


# ---------------- 采集源码 ----------------
files = []
for p in glob.glob(os.path.join(SRC, "**", "*.cs"), recursive=True):
    rp = p.replace("\\", "/")
    if "/Editor/" in rp:                 # 剔除编辑器工具脚本
        continue
    files.append(p)
files.sort(key=lambda p: p.replace("\\", "/").lower())

listing = []
for p in files:
    rel = p.replace("\\", "/").split("/Assets/")[-1]
    listing.append(f"// ==================== File: {rel} ====================")
    with open(p, encoding="utf-8", errors="ignore") as f:
        for ln in f.read().split("\n"):
            listing.append(ln.rstrip("\r").replace("\t", " " * TAB))

total_lines = len(listing)
need = LINES_PER_PAGE * FRONT_PAGES
front = listing[:need]
back = listing[-need:] if total_lines > need * 2 else []
print(f"[info] 运行时文件 {len(files)} 个 / 原始行 {total_lines}")
print(f"[info] 前段 {len(front)} 行 + 后段 {len(back)} 行")

pages = [front[i:i + LINES_PER_PAGE] for i in range(0, len(front), LINES_PER_PAGE)]
pages += [back[i:i + LINES_PER_PAGE] for i in range(0, len(back), LINES_PER_PAGE)]
pages = pages[:TOTAL_PAGES]
print(f"[info] 输出页数 {len(pages)}")

# ---------------- 排版参数 ----------------
W, H = A4
avail_w = W - MARGIN * 2
body_top = H - MARGIN - FONT_SIZE          # 首页第一行基线
HEADER_Y = H - 27
FOOTER_Y = 30

os.makedirs(os.path.dirname(OUT), exist_ok=True)
c = canvas.Canvas(OUT, pagesize=A4)
c.setTitle("《深海助眠》V1.0 源程序文档")
c.setAuthor("李荣")

shrunk = 0
for pi, pg in enumerate(pages, 1):
    # 页眉
    c.setFont(FONT_CJK, 9)
    c.setFillColorRGB(0, 0, 0)
    c.drawCentredString(W / 2, HEADER_Y, TITLE)
    # 页眉分隔线
    c.setLineWidth(0.4)
    c.line(MARGIN, HEADER_Y - 6, W - MARGIN, HEADER_Y - 6)

    # 正文
    for li, text in enumerate(pg):
        if not text:
            continue
        y = body_top - li * LINE_HEIGHT
        size = FONT_SIZE
        w = line_width(text, size)
        if w > avail_w:                    # 超宽自动缩字，保证不溢出
            size = max(5.0, size * avail_w / w)
            shrunk += 1
        draw_line(c, MARGIN, y, text, size)

    # 页脚
    c.setFont(FONT_CJK, 8.5)
    c.drawCentredString(W / 2, FOOTER_Y, f"第 {pi} 页  共 {TOTAL_PAGES} 页")

    c.showPage()

c.save()
print(f"[info] 超宽行自动缩放 {shrunk} 行")
print("[done] ->", OUT)
