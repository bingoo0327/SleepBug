# -*- coding: utf-8 -*-
"""
生成软著「软件使用说明书」PDF 版
与 02-软件使用说明书_深海助眠V1.0.docx 同源同规格：
- 页眉：《深海助眠》V1.0  软件使用说明书
- 页脚：第 X 页  共 Y 页（总页数自动计算）
- 已插入真实运行截图（软著材料/截图/），未提供槽位保留占位框
用法：直接运行；改了正文或补了截图后重跑即可。
"""
import os
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import cm
from reportlab.lib import colors
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.enums import TA_CENTER, TA_JUSTIFY
from reportlab.platypus import (SimpleDocTemplate, Paragraph, Spacer, Image,
                                Table, TableStyle, PageBreak, KeepTogether)
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas as rl_canvas
from PIL import Image as PILImage

BASE = r"I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\软著材料"
OUT = os.path.join(BASE, "02-软件使用说明书_深海助眠V1.0.pdf")
SHOT_DIR = os.path.join(BASE, "截图")

NAME, VER = "深海助眠", "V1.0"
HEADER = f"《{NAME}》{VER}  软件使用说明书"

# 缺图时正文是否留「占位框」：True=开发期用；False=交付期用（不留任何内部说明）
PLACEHOLDER = False

pdfmetrics.registerFont(TTFont("SimSun", r"C:\Windows\Fonts\simsun.ttc", subfontIndex=0))
pdfmetrics.registerFont(TTFont("SimHei", r"C:\Windows\Fonts\simhei.ttf"))

GRAY = colors.HexColor("#888888")

ST_H1 = ParagraphStyle("h1", fontName="SimHei", fontSize=15, leading=22,
                       spaceBefore=14, spaceAfter=8)
ST_H2 = ParagraphStyle("h2", fontName="SimHei", fontSize=12, leading=18,
                       spaceBefore=10, spaceAfter=6)
ST_P = ParagraphStyle("p", fontName="SimSun", fontSize=10.5, leading=15,
                      firstLineIndent=21, spaceAfter=6, wordWrap="CJK",
                      alignment=TA_JUSTIFY)
ST_P0 = ParagraphStyle("p0", parent=ST_P, firstLineIndent=0)
ST_CAP = ParagraphStyle("cap", fontName="SimSun", fontSize=9, leading=13,
                        textColor=GRAY, alignment=TA_CENTER, spaceAfter=10, wordWrap="CJK")
ST_COVER_T = ParagraphStyle("ct", fontName="SimHei", fontSize=30, leading=42,
                            alignment=TA_CENTER, spaceAfter=10, wordWrap="CJK")
ST_COVER_S = ParagraphStyle("cs", fontName="SimHei", fontSize=20, leading=30,
                            alignment=TA_CENTER, spaceAfter=30, wordWrap="CJK")
ST_COVER_M = ParagraphStyle("cm", fontName="SimSun", fontSize=13, leading=22,
                            alignment=TA_CENTER, spaceAfter=6, wordWrap="CJK")
ST_PH = ParagraphStyle("ph", fontName="SimSun", fontSize=10, leading=15,
                       textColor=GRAY, alignment=TA_CENTER, wordWrap="CJK")


def esc(t):
    return t.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


used, missing = [], []   # 元素为 (n, desc)


def shot(story, n, desc, fname=None, width_cm=6.8):
    """截图槽位：有图则插图 + 图注；无图则画占位框"""
    path = os.path.join(SHOT_DIR, fname) if fname else None
    if path and os.path.exists(path):
        iw, ih = PILImage.open(path).size
        w = width_cm * cm
        h = w * ih / iw
        img = Image(path, width=w, height=h)
        img.hAlign = "CENTER"
        story.append(KeepTogether([Spacer(1, 4), img,
                                   Paragraph(f"图 {n}　{esc(desc)}", ST_CAP)]))
        used.append((n, desc))
        return True
    missing.append((n, desc))
    if not PLACEHOLDER:
        return False
    tbl = Table([[Paragraph(f"【截图 {n}】{esc(desc)}<br/>（尚无此图，请补拍后插入本框；插入后删除本行文字）", ST_PH)]],
                colWidths=[12 * cm], rowHeights=[6.5 * cm])
    tbl.setStyle(TableStyle([("GRID", (0, 0), (-1, -1), 0.75, colors.HexColor("#999999")),
                             ("VALIGN", (0, 0), (-1, -1), "MIDDLE")]))
    tbl.hAlign = "CENTER"
    story.append(KeepTogether([Spacer(1, 4), tbl, Spacer(1, 8)]))
    return False


# ================= 构建内容 =================
S = []
# ---- 封面 ----
S += [Spacer(1, 3.2 * cm),
      Paragraph(NAME, ST_COVER_T),
      Paragraph("软件使用说明书", ST_COVER_S),
      Paragraph(f"版本号：{VER}", ST_COVER_M),
      Paragraph("著作权人：李荣（个人）", ST_COVER_M),
      Paragraph("编制日期：2026 年 9 月", ST_COVER_M),
      PageBreak()]

# ---- 目录 ----
S += [Paragraph("目录", ST_H1)]
toc = ["一、软件概述", "二、运行环境", "三、启动与首屏", "四、主玩法操作",
       "五、水滴与形态商城", "六、副玩法：潮涌井", "七、排行榜", "八、离线挂机补给",
       "九、设置", "十、适龄提示与合规说明", "附录：截图清单与采集说明"]
for t in toc:
    S.append(Paragraph(esc(t), ParagraphStyle("toc", parent=ST_P0, fontSize=11, spaceAfter=4)))
S.append(PageBreak())

# ---- 正文 ----
S += [Paragraph("一、软件概述", ST_H1),
      Paragraph("《深海助眠》是一款面向移动端的休闲治愈类深海上浮小游戏，采用 Unity 引擎开发，当前以微信小游戏为主要运行平台，并预留 Android 原生版本适配能力。软件以深海上浮探索、水母形态收集与水滴经济循环为核心，画面静谧、操作简单，适合在碎片时间放松解压。", ST_P),
      Paragraph("本说明书用于说明软件的功能构成与操作方法，供用户了解并正常使用本软件。", ST_P)]

S += [Paragraph("二、运行环境", ST_H1),
      Paragraph("1. 运行平台：微信小游戏（及计划中的 Android 原生版本）。", ST_P),
      Paragraph("2. 硬件环境：智能手机，运行内存 4GB 及以上；Android 8.0 及以上或 iOS 12 及以上。", ST_P),
      Paragraph("3. 支撑软件：微信客户端 V8.0 及以上。", ST_P),
      Paragraph("4. 网络环境：首次进入需联网加载；日常游玩对网络依赖较低。", ST_P)]

S += [Paragraph("三、启动与首屏", ST_H1),
      Paragraph("用户在微信中通过搜索软件名称、好友分享卡片或扫描小程序码进入软件。首次进入将展示启动画面与适龄提示，随后进入主界面。主界面顶部显示当前深度与进度，中下部为游戏场景，底部为潮涌井入口、水滴数量与设置三个按钮。", ST_P)]
shot(S, 1, "启动首屏（含游戏名称与适龄提示）", "08-启动首屏.png")

S += [Paragraph("四、主玩法操作", ST_H1),
      Paragraph("4.1 上浮操作", ST_H2),
      Paragraph("主玩法采用单击操作：用户单击屏幕，水母将播放蓄力动作（约 1 秒）后向上浮升（约 2 秒），每次为上浮量增加约 0.25 米；未操作时，水母也会以约每秒 0.005 米的自身浮力缓慢上浮。界面顶部实时显示当前深度数值，右侧进度条显示整体上浮进度。", ST_P)]
shot(S, 2, "上浮过程与深度进度界面", "01-主界面与深度进度.png")
S += [Paragraph("4.2 收集海底垃圾", ST_H2),
      Paragraph("上浮过程中，海水中会漂浮各类海底垃圾。用户单击垃圾即可将其收集，收集后转化为通用货币“水滴”，并计入垃圾图鉴的收集数量。", ST_P)]
shot(S, 3, "收集海底垃圾（点击垃圾转化为水滴）", "09-收集垃圾.png")

S += [Paragraph("五、水滴与形态商城", ST_H1),
      Paragraph("“水滴”是软件内唯一通用货币，通过收集垃圾获取，用于解锁新的水母形态。用户可点击主界面底部中央的水滴按钮打开“角色”面板，在“形态”与“图鉴”两个页签之间切换查看。", ST_P),
      Paragraph("5.1 水母形态", ST_H2),
      Paragraph("软件内置普通水母、海月水母、炮口水母、皇冠水母四种形态。普通水母为初始形态，无需消耗；海月水母、炮口水母、皇冠水母分别需消耗 30、900、2200 水滴解锁。各形态拥有差异化的外形、体型与动态表现，解锁后可自由切换观赏。", ST_P)]
shot(S, 4, "水母形态列表（商城）", "02-形态商城.png")
shot(S, 5, "垃圾图鉴与收集进度", "03-垃圾图鉴.png")

S += [Paragraph("六、副玩法：潮涌井", ST_H1),
      Paragraph("主界面左下角设有“潮涌井”入口。该玩法为轻量级休闲互动玩法，作为白天碎片时间的补充内容：每日 07:00 至 23:00 开放，进入需消耗 1 点体力（体力上限 3 点，每 2 小时恢复 1 点）；单局结算水滴设有产出上限，游戏内不存在失败状态，也不会扣除已有资源。该玩法仅产出水滴，不影响主玩法上浮、垃圾收集与形态解锁。", ST_P)]
shot(S, 6, "潮涌井入口与体力状态", "04-潮涌井入口.png")
shot(S, "6-2", "潮涌井局内玩法", "05-潮涌井局内.png", 6.2)
shot(S, "6-3", "潮涌井技能库（局外养成）", "06-技能库.png", 6.2)

S += [Paragraph("七、排行榜", ST_H1),
      Paragraph("软件提供“海洋清理总量排行榜”，基于用户历史累计清理量进行排名，支持查看好友之间的成绩对比与邀请好友参与。排行榜数据经微信开放数据域获取，仅展示成绩与排名，不涉及任何付费内容。", ST_P)]
shot(S, 7, "排行榜界面", "10-排行榜.png")

S += [Paragraph("八、离线挂机补给", ST_H1),
      Paragraph("软件会记录用户离开时长，并按小时累计海底垃圾（每小时 +1 件，上限 6 件）；用户重新进入游戏时，界面顶部会出现「离线归来」提示，一次性刷出积攒的漂浮物。离线补给不直接发放货币，需用户正常游玩收集后转化为水滴。", ST_P)]
shot(S, 8, "离线归来提示（顶部横幅）", "11-离线归来.png")

S += [Paragraph("九、设置", ST_H1),
      Paragraph("用户可在设置中调整总音量、环境音与音效的音量，并可开启静音、深夜静默等选项。", ST_P)]
shot(S, 9, "设置界面", "07-设置.png")

S += [Paragraph("十、适龄提示与合规说明", ST_H1),
      Paragraph("本软件适龄提示为 8+。软件内容为深海场景下的生物收集与轻度休闲玩法，不含暴力、色情、赌博及政治敏感元素，不含用户生成内容与社交聊天功能。软件通过激励视频等广告形式（IAA）提供额外奖励，不含任何内购、充值或付费购买随机道具的内容，亦不采集用户个人信息。", ST_P)]

S += [Paragraph("附录：截图清单与采集说明", ST_H1),
      Paragraph(f"本说明书共插入软件实际运行画面截图 {len(used)} 张（真机实拍），清单如下：", ST_P0)]
for _n, _d in used:
    S.append(Paragraph(f"图 {esc(str(_n))}　{esc(_d)}", ParagraphStyle("sl", parent=ST_P0, spaceAfter=2)))
S += [Paragraph("采集口径：", ST_P0),
      Paragraph("1. 采集设备：同一台真机（iPhone 14/15 Pro Max），竖屏，分辨率 1290×2796；", ST_P0),
      Paragraph("2. 全部截图出自同一台设备，未使用模拟器，亦未做拼接或合成；", ST_P0),
      Paragraph("3. 输出前按比例缩放后插入，未做裁剪，未修改画面内容；", ST_P0),
      Paragraph("4. 画面内不含任何开发调试信息。", ST_P0)]


# ================= 页眉页脚 =================
def on_page(c, doc):
    c.saveState()
    c.setFont("SimSun", 9)
    c.drawCentredString(A4[0] / 2, A4[1] - 1.3 * cm, HEADER)
    c.setStrokeColor(colors.HexColor("#BBBBBB"))
    c.setLineWidth(0.4)
    c.line(2.4 * cm, A4[1] - 1.6 * cm, A4[0] - 2.4 * cm, A4[1] - 1.6 * cm)
    c.restoreState()


class NumberedCanvas(rl_canvas.Canvas):
    """两遍编译：先收集页数，再统一绘制页脚总页数"""
    def __init__(self, *a, **kw):
        super().__init__(*a, **kw)
        self._saved = []

    def showPage(self):
        self._saved.append(dict(self.__dict__))
        self._startPage()

    def save(self):
        total = len(self._saved)
        for st in self._saved:
            self.__dict__.update(st)
            self.setFont("SimSun", 9)
            self.drawCentredString(A4[0] / 2, 1.2 * cm, f"第 {self._pageNumber} 页  共 {total} 页")
            super().showPage()
        super().save()


os.makedirs(os.path.dirname(OUT), exist_ok=True)
doc = SimpleDocTemplate(OUT, pagesize=A4,
                        topMargin=2.2 * cm, bottomMargin=2.2 * cm,
                        leftMargin=2.4 * cm, rightMargin=2.4 * cm,
                        title=f"《{NAME}》{VER} 软件使用说明书", author="李荣")
doc.build(S, onFirstPage=on_page, onLaterPages=on_page, canvasmaker=NumberedCanvas)

print("[done] ->", OUT)
print("已插入截图 %d 张：%s" % (len(used), "、".join(f"{n} {d}" for n, d in used)))
if missing:
    print("!! 仍缺图 %d 张（交付前需补齐）：%s" % (len(missing), "、".join(f"{n} {d}" for n, d in missing)))
