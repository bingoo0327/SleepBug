# -*- coding: utf-8 -*-
"""
生成软著「源程序文档」（代码说明书）
- 取材：正式工程 Assets/Scripts 下的运行时原创代码（Core/ + View/，剔除 Editor）
- 规格：前 30 页 + 后 30 页，共 60 页；每页 60 行
- 页眉：《深海助眠》V1.0  源代码
- 页脚：第 X 页  共 60 页
用法：修改 SRC / OUT 后直接运行。
"""
import os, glob
from docx import Document
from docx.shared import Pt, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.enum.section import WD_SECTION
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

# ---------------- 配置 ----------------
SRC   = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts"
OUT   = r"I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\软著材料\01-源程序文档_深海助眠V1.0.docx"
TITLE = "《深海助眠》V1.0  源代码"
FOOT  = "第 {} 页  共 60 页"
LINES_PER_PAGE = 60
FRONT_PAGES, BACK_PAGES = 30, 30
FONT_ASCII, FONT_EA, FONT_SIZE = "Consolas", "宋体", 8
MARGIN_CM = 1.6

# ---------------- 采集源码 ----------------
files = []
for p in glob.glob(os.path.join(SRC, "**", "*.cs"), recursive=True):
    rp = p.replace("\\", "/")
    if "/Editor/" in rp:          # 剔除编辑器工具脚本
        continue
    files.append(p)
files.sort(key=lambda p: p.replace("\\", "/").lower())

listing = []
for p in files:
    rel = p.replace("\\", "/").split("/Assets/")[-1]
    listing.append(f"// ==================== File: {rel} ====================")
    with open(p, encoding="utf-8", errors="ignore") as f:
        for ln in f.read().split("\n"):
            listing.append(ln.rstrip("\r"))

total_lines = len(listing)
need = LINES_PER_PAGE * FRONT_PAGES           # 1800
front = listing[:need]
back = listing[-need:] if total_lines > need * 2 else []
print(f"[info] 运行时文件 {len(files)} 个 / 原始行 {total_lines}")
print(f"[info] 前段 {len(front)} 行 + 后段 {len(back)} 行")

pages = [front[i:i + LINES_PER_PAGE] for i in range(0, len(front), LINES_PER_PAGE)]
pages += [back[i:i + LINES_PER_PAGE] for i in range(0, len(back), LINES_PER_PAGE)]
print(f"[info] 输出页数 {len(pages)}")

# ---------------- 样式工具 ----------------
def set_font(run, ascii_font=FONT_ASCII, ea_font=FONT_EA, size=FONT_SIZE, bold=False):
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.name = ascii_font
    rpr = run._element.get_or_add_rPr()
    rf = rpr.find(qn("w:rFonts"))
    if rf is None:
        rf = OxmlElement("w:rFonts"); rpr.append(rf)
    rf.set(qn("w:ascii"), ascii_font)
    rf.set(qn("w:hAnsi"), ascii_font)
    rf.set(qn("w:eastAsia"), ea_font)

def add_field(paragraph, instr):
    r = paragraph.add_run()
    fc = OxmlElement("w:fldChar"); fc.set(qn("w:fldCharType"), "begin"); r._element.append(fc)
    r2 = paragraph.add_run()
    it = OxmlElement("w:instrText"); it.set(qn("xml:space"), "preserve"); it.text = instr
    r2._element.append(it)
    r3 = paragraph.add_run()
    fc2 = OxmlElement("w:fldChar"); fc2.set(qn("w:fldCharType"), "end"); r3._element.append(fc2)

# ---------------- 生成文档 ----------------
doc = Document()
doc.core_properties.author = "李荣"
doc.core_properties.title = TITLE
sec = doc.sections[0]
sec.top_margin = sec.bottom_margin = Cm(MARGIN_CM)
sec.left_margin = sec.right_margin = Cm(MARGIN_CM)

# 页眉
hp = sec.header.paragraphs[0]
hp.alignment = WD_ALIGN_PARAGRAPH.CENTER
set_font(hp.add_run(TITLE), size=9, bold=True)

# 页脚：第 X 页 共 60 页
fp = sec.footer.paragraphs[0]
fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
set_font(fp.add_run("第 "), size=8.5)
add_field(fp, " PAGE ")
for r in fp.runs:
    set_font(r, size=8.5)
set_font(fp.add_run(" 页  共 60 页"), size=8.5)

# 正文
first_para = True
for pi, pg in enumerate(pages):
    for li, text in enumerate(pg):
        para = doc.add_paragraph()
        pf = para.paragraph_format
        pf.space_before = Pt(0); pf.space_after = Pt(0)
        pf.line_spacing = Pt(FONT_SIZE + 1.6)
        if first_para:
            pf.page_break_before = False
            first_para = False
        elif li == 0:
            pf.page_break_before = True
        run = para.add_run(text if text else "")
        set_font(run)

os.makedirs(os.path.dirname(OUT), exist_ok=True)
doc.save(OUT)
print("[done] ->", OUT)
