# -*- coding: utf-8 -*-
"""
申请签章.jpg -> PDF（A4 竖版 / 300dpi）
纯 PIL + reportlab 实现：纸张四点自动定位 → 透视校正摆正 → 裁掉木地板背景 → 输出 A4 PDF
"""
import os
from PIL import Image, ImageOps, ImageDraw

SRC = '申请签章.jpg'
OUT = '申请签章.pdf'
TMP = '_rectified.jpg'
PREVIEW = '_rectified_preview.png'
A4W, A4H = 2480, 3508          # A4 @ 300 dpi

# ---------- 1. 读图（按 EXIF 摆正） ----------
im = ImageOps.exif_transpose(Image.open(SRC)).convert('RGB')
W, H = im.size

# ---------- 2. 纸张掩膜（低饱和 + 高亮度） ----------
SC = 6
w, h = W // SC, H // SC
hsv = im.convert('HSV')
sp = hsv.getchannel('S').resize((w, h)).load()
vp = hsv.getchannel('V').resize((w, h)).load()
mask = [[1 if (sp[x, y] < 70 and vp[x, y] > 110) else 0 for x in range(w)] for y in range(h)]


def fit(points, dep_is_x):
    n = len(points)
    X = [p[1] for p in points] if dep_is_x else [p[0] for p in points]
    Y = [p[0] for p in points] if dep_is_x else [p[1] for p in points]
    sx = sum(X); sy = sum(Y); sxx = sum(v * v for v in X); sxy = sum(X[i] * Y[i] for i in range(n))
    den = n * sxx - sx * sx
    a = (n * sxy - sx * sy) / den
    return a, (sy - a * sx) / n


rows = [(y, min(xs), max(xs)) for y in range(h)
        if len(xs := [x for x in range(w) if mask[y][x]]) > 0.2 * w]
cols = [(x, min(ys), max(ys)) for x in range(w)
        if len(ys := [y for y in range(h) if mask[y][x]]) > 0.2 * h]
rows.sort(); cols.sort()
rows_m = rows[int(len(rows) * .15): int(len(rows) * .85)]
cols_m = cols[int(len(cols) * .15): int(len(cols) * .85)]

al, bl = fit([(minx, y) for y, minx, maxx in rows_m], True)     # 左边 x = al*y+bl
ar, br = fit([(maxx, y) for y, minx, maxx in rows_m], True)     # 右边 x = ar*y+br
ct, dt = fit([(x, miny) for x, miny, maxy in cols_m], False)    # 上边 y = ct*x+dt
cb, db = fit([(x, maxy) for x, miny, maxy in cols_m], False)    # 下边 y = cb*x+db


def inter(a1, b1, c1, d1):
    x = (a1 * d1 + b1) / (1 - a1 * c1)
    return x, c1 * x + d1


corners = [inter(al, bl, ct, dt), inter(ar, br, ct, dt), inter(ar, br, cb, db), inter(al, bl, cb, db)]
corners = [(x * SC, y * SC) for x, y in corners]

# 外扩 0.6%，避免边缘被切掉
cx = sum(p[0] for p in corners) / 4; cy = sum(p[1] for p in corners) / 4

# —— 合理性校验：四角必须落在图像范围内、且长宽比接近 A4 ——
def _d(p, q):
    return ((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2) ** 0.5


bad = [p for p in corners if not (-0.05 * W <= p[0] <= 1.05 * W and -0.05 * H <= p[1] <= 1.05 * H)]
rw = (_d(corners[0], corners[1]) + _d(corners[3], corners[2])) / 2
rh = (_d(corners[0], corners[3]) + _d(corners[1], corners[2])) / 2
ratio = rw / rh
if bad:
    raise SystemExit(f'四角越界，定位失败：{[(round(x), round(y)) for x, y in bad]}')
if not (0.62 <= ratio <= 0.80):
    raise SystemExit(f'长宽比异常 {ratio:.3f}（应≈0.707），定位不可信，请检查掩膜阈值')
print(f'纸张: 宽 {rw:.0f}px 高 {rh:.0f}px  长宽比 {ratio:.3f}')

K = 1.006
corners = [(cx + (x - cx) * K, cy + (y - cy) * K) for x, y in corners]

# ---------- 3. 透视校正 ----------
def solve(A, b):
    n = len(A)
    for i in range(n):
        p = max(range(i, n), key=lambda r: abs(A[r][i]))
        A[i], A[p] = A[p], A[i]; b[i], b[p] = b[p], b[i]
        pv = A[i][i]
        for r in range(i + 1, n):
            f = A[r][i] / pv
            if f:
                for c in range(i, n):
                    A[r][c] -= f * A[i][c]
                b[r] -= f * b[i]
    x = [0] * n
    for i in range(n - 1, -1, -1):
        x[i] = (b[i] - sum(A[i][c] * x[c] for c in range(i + 1, n))) / A[i][i]
    return x


dst = [(0, 0), (A4W, 0), (A4W, A4H), (0, A4H)]
A = []; b = []
for (X, Y), (x, y) in zip(dst, corners):
    A.append([X, Y, 1, 0, 0, 0, -X * x, -Y * x]); b.append(x)
    A.append([0, 0, 0, X, Y, 1, -X * y, -Y * y]); b.append(y)

rect = im.transform((A4W, A4H), Image.PERSPECTIVE, solve(A, b), resample=Image.BICUBIC)

# ---------- 4. 轻度提亮对比（手机照片偏灰） ----------
gray = rect.convert('L')
lo, hi = gray.getextrema()
if hi - lo > 10:
    lut = [min(255, max(0, int((i - lo) * 255 / (hi - lo)))) for i in range(256)]
    rect = rect.point(lut * 3 if rect.mode == 'RGB' else lut)

rect.save(TMP, 'JPEG', quality=94, subsampling=0, dpi=(300, 300))
rect.resize((620, 877)).save(PREVIEW)

# ---------- 5. 输出 A4 PDF（直接嵌入 JPEG，不二次压缩） ----------
from reportlab.pdfgen import canvas
from reportlab.lib.pagesizes import A4
c = canvas.Canvas(OUT, pagesize=A4)
c.setTitle('计算机软件著作权登记申请表 签章页')
c.drawImage(TMP, 0, 0, width=A4[0], height=A4[1])
c.showPage(); c.save()

print('四角(原图坐标):', [(round(x), round(y)) for x, y in corners])
print('输出:', OUT, os.path.getsize(OUT) / 1024, 'KB')
print('页面: A4 竖版 210x297mm / 图像 2480x3508 @300dpi')
