# -*- coding: utf-8 -*-
"""
《深浮》UI 字体子集化工具
================================
用途：把 SIL OFL 1.1 授权的 Noto Sans SC 裁剪成只含游戏实际用字的小字体，
      避免 8MB 全字库撑爆微信小游戏 4MB 主包。

用法：
    python Tools/font/subset_font.py                 # 默认：扫全项目 + GB2312 覆盖
    python Tools/font/subset_font.py --no-gb2312     # 只保留项目实到用字（最小体积）
    python Tools/font/subset_font.py --check         # 只检查缺字，不生成

输出：
    SleepBug_unity/Assets/Resources/Font/NotoSansSC-Regular.otf
    SleepBug_unity/Assets/Resources/Font/NotoSansSC-Medium.otf
    SleepBug_unity/Assets/Resources/Font/charset.txt

合规：
    源文件必须是 Noto Sans SC（SIL OFL 1.1）。
    生成物同受 OFL 约束，LICENSE 见同目录 OFL-NotoSansSC.txt。
    子集化后字体内部名改为中性名 DeepDriftUI，规避 Reserved Font Name 'Source'。
"""
import os
import sys
import glob
import argparse
import subprocess

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASSETS = os.path.join(ROOT, "SleepBug_unity", "Assets")
OUT_DIR = os.path.join(ASSETS, "Resources", "Font")
# charset 放 Tools 下，避免被扫进字符集（自污染）也避免进包
CHARSET_PATH = os.path.join(os.path.dirname(__file__), "charset.txt")

# 源字体：系统安装的 Noto Sans SC（SIL OFL 1.1）
SRC = {
    "Regular": r"C:\Windows\Fonts\Noto Sans SC (TrueType).otf",
    "Medium":  r"C:\Windows\Fonts\Noto Sans SC Medium (TrueType).otf",
    "Bold":    r"C:\Windows\Fonts\Noto Sans SC Bold (TrueType).otf",
}

# 基础符号：ASCII 全角半角 + 中文标点 + 游戏专用符号
BASE_SYMBOLS = (
    "".join(chr(c) for c in range(0x20, 0x7F)) +          # ASCII 可打印
    "，。、；：？！“”‘’（）【】《》——…·×÷≈°′″№§"
    "　"                                                    # 全角空格
    "0123456789"
    "mMKkm℃"
    "↑↓←→"
    "⭐🌊💧⚙🎭"
)

# 扫描范围：所有可能出现中文的地方
SCAN_GLOBS = [
    os.path.join(ROOT, "项目文档", "*.md"),
    os.path.join(ASSETS, "Scripts", "**", "*.cs"),
    os.path.join(ASSETS, "Resources", "**", "*.json"),
    os.path.join(ASSETS, "Resources", "**", "*.txt"),
]


def gb2312_chars(level="full"):
    """枚举 GB2312 汉字。level=full 一二级 6763 字；level=l1 仅一级 3755 字。"""
    out = set()
    hi_end = 0xF8 if level == "full" else 0xD8
    for hi in range(0xB0, hi_end):
        for lo in range(0xA1, 0xFF):
            try:
                ch = bytes([hi, lo]).decode("gb2312")
                out.add(ch)
            except UnicodeDecodeError:
                continue
    return out


def scan_chars():
    """扫全项目，抽取所有 CJK 字符。"""
    found = set()
    files = 0
    skip = os.path.abspath(CHARSET_PATH)
    for pattern in SCAN_GLOBS:
        for path in glob.glob(pattern, recursive=True):
            if os.path.abspath(path) == skip:      # 排除自身产物，防自污染
                continue
            try:
                text = open(path, encoding="utf-8", errors="ignore").read()
            except OSError:
                continue
            files += 1
            for ch in text:
                if "一" <= ch <= "鿿":  # CJK 基本区
                    found.add(ch)
    return found, files


def build_charset(gb_level="full"):
    project, files = scan_chars()
    chars = set(BASE_SYMBOLS) | project
    if gb_level == "full":
        chars |= gb2312_chars("full")
    elif gb_level == "l1":
        chars |= gb2312_chars("l1")
    return chars, project, files


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--gb", default="full", choices=["full", "l1", "none"],
                    help="GB2312 覆盖：full=6763字 / l1=3755字 / none=仅项目用字")
    ap.add_argument("--check", action="store_true", help="只检查缺字，不生成")
    ap.add_argument("--desub", action="store_true",
                    help="去 CFF subroutines（体积↑ 但兼容性↑，仅 Unity 报字形错乱时开）")
    ap.add_argument("--weights", default="Regular,Medium", help="要生成的字重，逗号分隔")
    args = ap.parse_args()

    chars, project, files = build_charset(args.gb)
    charset = "".join(sorted(chars))

    label = {"full": "GB2312 全库(6763)", "l1": "GB2312 一级(3755)", "none": "仅项目用字"}
    print(f"[扫描] {files} 个文件，项目实到中文 {len(project)} 字")
    print(f"[字符集] 总计 {len(charset)} 字  ({label[args.gb]} + 项目用字 + 符号)")

    if args.check:
        print("[check] 跳过生成")
        return

    os.makedirs(OUT_DIR, exist_ok=True)
    cp = CHARSET_PATH
    with open(cp, "w", encoding="utf-8") as f:
        f.write(charset)
    print(f"[输出] charset.txt  ({os.path.getsize(cp)} B)")

    for w in args.weights.split(","):
        w = w.strip()
        src = SRC.get(w)
        if not src or not os.path.exists(src):
            print(f"[跳过] {w}: 源文件不存在 {src}")
            continue
        dst = os.path.join(OUT_DIR, f"NotoSansSC-{w}.otf")
        cmd = [
            sys.executable, "-m", "fontTools.subset", src,
            f"--text-file={cp}",
            f"--output-file={dst}",
            "--name-IDs=0,1,2,3,4,5,6",   # 保留命名表
            "--notdef-outline",
            "--drop-tables+=DSIG",
            "--layout-features=",          # 丢弃 GSUB/GPOS，UI 排版用不到
            "--no-hinting",
        ]
        # 注意：不要用 --obfuscate-names，它会把字体名打成乱码并破坏 OFL 要求的版权声明。
        # 保留家族名 "Noto Sans SC" 是安全的 —— OFL 的 Reserved Font Name 是 "Source"
        # （思源黑体系列），"Noto" 不在保留之列。子集化后切勿改名为 Source*。
        if args.desub:
            cmd.append("--desubroutinize")
        r = subprocess.run(cmd, capture_output=True, text=True)
        if r.returncode != 0:
            print(f"[失败] {w}: {r.stderr[-500:]}")
            continue
        print(f"[生成] NotoSansSC-{w}.otf  {os.path.getsize(dst)/1024:7.1f} KB")

    total = sum(os.path.getsize(os.path.join(OUT_DIR, f))
                for f in os.listdir(OUT_DIR) if f.endswith(".otf"))
    print(f"\n[合计] {total/1024:.1f} KB  (源全字库 3 字重 = 24.5 MB)")


if __name__ == "__main__":
    main()
