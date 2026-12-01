# -*- coding: utf-8 -*-
"""统计软著使用说明书 PDF 每页正文行数 / 图片占高，检查是否满足"每页>=30行"。"""
import sys
import pdfplumber

PDF = r"I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\软著材料\02-软件使用说明书_深海助眠V1.0.pdf"

TOL = 5.0  # 同一行的 top 容差(pt)


def cluster_lines(page):
    words = page.extract_words(use_text_flow=False, keep_blank_chars=False)
    if not words:
        return []
    words.sort(key=lambda w: (round(w["top"], 1), w["x0"]))
    rows = []
    for w in words:
        placed = False
        for r in rows:
            if abs(r["top"] - w["top"]) <= TOL:
                r["words"].append(w)
                placed = True
                break
        if not placed:
            rows.append({"top": w["top"], "words": [w]})
    rows.sort(key=lambda r: r["top"])
    return rows


def main():
    print("PDF:", PDF)
    with pdfplumber.open(PDF) as pdf:
        print("总页数:", len(pdf.pages))
        print()
        print("页码 | 文本行数 | 图片数 | 图占高(cm) | 正文行数(估) | 判定")
        print("-" * 74)
        bad = []
        for i, page in enumerate(pdf.pages, 1):
            h = page.height
            rows = cluster_lines(page)
            # 图片
            imgs = page.images
            img_h = 0.0
            for im in imgs:
                img_h += (im["bottom"] - im["top"])
            # 估算正文行数：排除页眉(top<70)与页脚(top>h-60)
            body_rows = [r for r in rows if 70 <= r["top"] <= h - 60]
            n_body = len(body_rows)
            flag = "OK" if n_body >= 30 else ("偏少" if n_body >= 20 else "不足")
            if n_body < 30:
                bad.append((i, n_body))
            print("%2d   |   %2d     |   %d    |  %5.1f     |     %2d       | %s"
                  % (i, len(rows), len(imgs), img_h / 72 * 2.54, n_body, flag))
        print()
        if bad:
            print("低于 30 行的页：", "、".join("第%d页(%d行)" % (p, n) for p, n in bad))
        else:
            print("全部页面正文行数 >= 30，无补正风险。")


if __name__ == "__main__":
    main()
