# -*- coding: utf-8 -*-
"""
生成软著「软件使用说明书」
- 页眉：《深海助眠》V1.0  软件使用说明书
- 页脚：第 X 页  共 Y 页
- 已插入真实运行截图（取自 软著材料/截图/），未提供的槽位保留占位框
"""
import os
from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

BASE = r"I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\软著材料"
OUT = os.path.join(BASE, "02-软件使用说明书_深海助眠V1.0.docx")
SHOT_DIR = os.path.join(BASE, "截图")

NAME, VER = "深海助眠", "V1.0"
HEADER = f"《{NAME}》{VER}  软件使用说明书"

# 缺图时正文是否留「占位框」：
#   True  = 开发期用（框内写"请补拍后插入本框"，属内部说明）
#   False = 交付期用（正文不出现任何内部说明文字，该图直接跳过）
PLACEHOLDER = False

doc = Document()
doc.core_properties.author = "李荣"
doc.core_properties.title = f"《{NAME}》{VER} 软件使用说明书"
sec = doc.sections[0]
sec.top_margin = sec.bottom_margin = Cm(2.2)
sec.left_margin = sec.right_margin = Cm(2.4)


def set_font(run, ascii_font="Times New Roman", ea_font="宋体", size=10.5, bold=False, color=None):
    run.font.size = Pt(size); run.font.bold = bold
    run.font.name = ascii_font
    if color is not None:
        run.font.color.rgb = color
    rpr = run._element.get_or_add_rPr()
    rf = rpr.find(qn("w:rFonts"))
    if rf is None:
        rf = OxmlElement("w:rFonts"); rpr.append(rf)
    rf.set(qn("w:ascii"), ascii_font); rf.set(qn("w:hAnsi"), ascii_font); rf.set(qn("w:eastAsia"), ea_font)


def add_field(paragraph, instr):
    r = paragraph.add_run(); fc = OxmlElement("w:fldChar"); fc.set(qn("w:fldCharType"), "begin"); r._element.append(fc)
    r2 = paragraph.add_run(); it = OxmlElement("w:instrText"); it.set(qn("xml:space"), "preserve"); it.text = instr; r2._element.append(it)
    r3 = paragraph.add_run(); fc2 = OxmlElement("w:fldChar"); fc2.set(qn("w:fldCharType"), "end"); r3._element.append(fc2)


# 页眉 / 页脚
hp = sec.header.paragraphs[0]; hp.alignment = WD_ALIGN_PARAGRAPH.CENTER
set_font(hp.add_run(HEADER), size=9, bold=True)
fp = sec.footer.paragraphs[0]; fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
set_font(fp.add_run("第 "), size=9); add_field(fp, " PAGE ")
for r in fp.runs: set_font(r, size=9)
set_font(fp.add_run(" 页  共 "), size=9); add_field(fp, " NUMPAGES ")
for r in fp.runs: set_font(r, size=9)
set_font(fp.add_run(" 页"), size=9)


def para(text, size=10.5, bold=False, align=None, indent=True, ea="宋体", color=None, space_after=6):
    p = doc.add_paragraph()
    if align is not None: p.alignment = align
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.line_spacing = 1.4
    if indent: p.paragraph_format.first_line_indent = Pt(size * 2)
    set_font(p.add_run(text), size=size, bold=bold, ea_font=ea, color=color)
    return p


def h1(text):
    p = doc.add_paragraph(); p.paragraph_format.space_before = Pt(14); p.paragraph_format.space_after = Pt(8)
    set_font(p.add_run(text), ea_font="黑体", size=15, bold=True); return p


def h2(text):
    p = doc.add_paragraph(); p.paragraph_format.space_before = Pt(10); p.paragraph_format.space_after = Pt(6)
    set_font(p.add_run(text), ea_font="黑体", size=12, bold=True); return p


GRAY = RGBColor(0x88, 0x88, 0x88)


def shot(n, desc, fname=None, width_cm=6.8):
    """截图槽位：有图则插图并加图注，无图则留占位框"""
    path = os.path.join(SHOT_DIR, fname) if fname else None
    if path and os.path.exists(path):
        p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(4); p.paragraph_format.space_after = Pt(2)
        p.add_run().add_picture(path, width=Cm(width_cm))
        cap = doc.add_paragraph(); cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
        cap.paragraph_format.space_after = Pt(10)
        set_font(cap.add_run(f"图 {n}　{desc}"), size=9, color=GRAY)
        return True
    if not PLACEHOLDER:
        return False
    t = doc.add_table(rows=1, cols=1); t.alignment = WD_TABLE_ALIGNMENT.CENTER; t.style = "Table Grid"
    t.rows[0].height = Cm(6.5)
    c = t.cell(0, 0); c.vertical_alignment = 1
    p = c.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    set_font(p.add_run(f"【截图 {n}】{desc}\n（尚无此图，请补拍后插入本框；插入后删除本行文字）"), size=10, color=GRAY)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return False


used = []      # 已插入：(n, desc)
missing = []   # 缺图：(n, desc)


def S(n, desc, fname=None, width_cm=6.8):
    (used if shot(n, desc, fname, width_cm) else missing).append((n, desc))


# ================= 封面 =================
for _ in range(4): doc.add_paragraph()
para(NAME, size=30, bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, ea="黑体", space_after=10)
para("软件使用说明书", size=20, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, ea="黑体", space_after=30)
para(f"版本号：{VER}", size=13, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, space_after=6)
para("著作权人：李荣（个人）", size=13, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, space_after=6)
para("编制日期：2026 年 9 月", size=13, align=WD_ALIGN_PARAGRAPH.CENTER, indent=False, space_after=6)
doc.add_page_break()

# ================= 目录 =================
h1("目录")
toc = [
    "一、软件概述", "二、运行环境", "三、启动与首屏", "四、主玩法操作",
    "五、水滴与形态商城", "六、副玩法：潮涌井", "七、排行榜", "八、离线挂机补给",
    "九、设置", "十、适龄提示与合规说明", "附录：截图清单与采集说明",
]
for t in toc:
    para(t, size=11, indent=False, space_after=4)
doc.add_page_break()

# ================= 正文 =================
h1("一、软件概述")
para("《深海助眠》是一款面向移动端的休闲治愈类深海上浮小游戏，采用 Unity 引擎开发，当前以微信小游戏为主要运行平台，并预留 Android 原生版本适配能力。软件以深海上浮探索、水母形态收集与水滴经济循环为核心，画面静谧、操作简单，适合在碎片时间放松解压。")
para("本说明书用于说明软件的功能构成与操作方法，供用户了解并正常使用本软件。")

h1("二、运行环境")
para("1. 运行平台：微信小游戏（及计划中的 Android 原生版本）。")
para("2. 硬件环境：智能手机，运行内存 4GB 及以上；Android 8.0 及以上或 iOS 12 及以上。")
para("3. 支撑软件：微信客户端 V8.0 及以上。")
para("4. 网络环境：首次进入需联网加载；日常游玩对网络依赖较低。")

h1("三、启动与首屏")
para("用户在微信中通过搜索软件名称、好友分享卡片或扫描小程序码进入软件。首次进入将展示启动画面与适龄提示，随后进入主界面。主界面顶部显示当前深度与进度，中下部为游戏场景，底部为潮涌井入口、水滴数量与设置三个按钮。")
S(1, "启动首屏（含游戏名称与适龄提示）", "08-启动首屏.png")

h1("四、主玩法操作")
h2("4.1 上浮操作")
para("主玩法采用单击操作：用户单击屏幕，水母将播放蓄力动作（约 1 秒）后向上浮升（约 2 秒），每次为上浮量增加约 0.25 米；未操作时，水母也会以约每秒 0.005 米的自身浮力缓慢上浮。界面顶部实时显示当前深度数值，右侧进度条显示整体上浮进度。")
S(2, "上浮过程与深度进度界面", "01-主界面与深度进度.png")

h2("4.2 收集海底垃圾")
para("上浮过程中，海水中会漂浮各类海底垃圾。用户单击垃圾即可将其收集，收集后转化为通用货币“水滴”，并计入垃圾图鉴的收集数量。")
S(3, "收集海底垃圾（点击垃圾转化为水滴）", "09-收集垃圾.png")

h1("五、水滴与形态商城")
para("“水滴”是软件内唯一通用货币，通过收集垃圾获取，用于解锁新的水母形态。用户可点击主界面底部中央的水滴按钮打开“角色”面板，在“形态”与“图鉴”两个页签之间切换查看。")
h2("5.1 水母形态")
para("软件内置普通水母、海月水母、炮口水母、皇冠水母四种形态。普通水母为初始形态，无需消耗；海月水母、炮口水母、皇冠水母分别需消耗 30、900、2200 水滴解锁。各形态拥有差异化的外形、体型与动态表现，解锁后可自由切换观赏。")
S(4, "水母形态列表（商城）", "02-形态商城.png")
S(5, "垃圾图鉴与收集进度", "03-垃圾图鉴.png")

h1("六、副玩法：潮涌井")
para("主界面左下角设有“潮涌井”入口。该玩法为轻量级休闲互动玩法，作为白天碎片时间的补充内容：每日 07:00 至 23:00 开放，进入需消耗 1 点体力（体力上限 3 点，每 2 小时恢复 1 点）；单局结算水滴设有产出上限，游戏内不存在失败状态，也不会扣除已有资源。该玩法仅产出水滴，不影响主玩法上浮、垃圾收集与形态解锁。")
S(6, "潮涌井入口与体力状态", "04-潮涌井入口.png")
S("6-2", "潮涌井局内玩法", "05-潮涌井局内.png", 6.2)
S("6-3", "潮涌井技能库（局外养成）", "06-技能库.png", 6.2)

h1("七、排行榜")
para("软件提供“海洋清理总量排行榜”，基于用户历史累计清理量进行排名，支持查看好友之间的成绩对比与邀请好友参与。排行榜数据经微信开放数据域获取，仅展示成绩与排名，不涉及任何付费内容。")
S(7, "排行榜界面", "10-排行榜.png")

h1("八、离线挂机补给")
para("软件会记录用户离开时长，并按小时累计海底垃圾（每小时 +1 件，上限 6 件）；用户重新进入游戏时，界面顶部会出现「离线归来」提示，一次性刷出积攒的漂浮物。离线补给不直接发放货币，需用户正常游玩收集后转化为水滴。")
S(8, "离线归来提示（顶部横幅）", "11-离线归来.png")   # 图8：拍好丢进 软署\游戏截图\离线归来.png 并跑 处理截图.py 即自动入册

h1("九、设置")
para("用户可在设置中调整总音量、环境音与音效的音量，并可开启静音、深夜静默等选项。")
S(9, "设置界面", "07-设置.png")

h1("十、适龄提示与合规说明")
para("本软件适龄提示为 8+。软件内容为深海场景下的生物收集与轻度休闲玩法，不含暴力、色情、赌博及政治敏感元素，不含用户生成内容与社交聊天功能。软件通过激励视频等广告形式（IAA）提供额外奖励，不含任何内购、充值或付费购买随机道具的内容，亦不采集用户个人信息。")

h1("附录：截图清单与采集说明")
para("本说明书共插入软件实际运行画面截图 %d 张（真机实拍），清单如下：" % len(used), indent=False)
for _n, _d in used:
    para("图 %s　%s" % (_n, _d), indent=False, space_after=2)
para("采集口径：", indent=False)
para("1. 采集设备：同一台真机（iPhone 14/15 Pro Max），竖屏，分辨率 1290×2796；", indent=False)
para("2. 全部截图出自同一台设备，未使用模拟器，亦未做拼接或合成；", indent=False)
para("3. 输出前按比例缩放后插入，未做裁剪，未修改画面内容；", indent=False)
para("4. 画面内不含任何开发调试信息。", indent=False)

os.makedirs(os.path.dirname(OUT), exist_ok=True)
doc.save(OUT)
print("[done] ->", OUT)
print("已插入截图 %d 张：%s" % (len(used), "、".join(f"{n} {d}" for n, d in used)))
if missing:
    print("!! 仍缺图 %d 张（交付前需补齐）：%s" % (len(missing), "、".join(f"{n} {d}" for n, d in missing)))
