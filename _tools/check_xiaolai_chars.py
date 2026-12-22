# -*- coding: utf-8 -*-
import sys
from pathlib import Path

ROOT = Path(r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity")
sys.path.insert(0, str(ROOT / "Tools"))
import subset_xiaolai_font as s

chars, stats = s.collect_all()
tests = ["乐", "音", "签", "到", "海", "榜", "收", "展"]
print("== 扫描字符集是否包含 ==")
for ch in tests:
    print(f"{ch}  U+{ord(ch):04X}  in_chars={ch in chars}")

from fontTools.ttLib import TTFont
src = TTFont(s.FONT_SRC, lazy=True)
cmap = src.getBestCmap() or {}
print("== 母版字形 ==")
for ch in ["乐", "音"]:
    print(f"{ch}  U+{ord(ch):04X}  in_master={ord(ch) in cmap}")

# 当前包内子集
out = TTFont(s.FONT_OUT, lazy=True)
out_cmap = out.getBestCmap() or {}
print("== 当前子集字形 ==")
for ch in ["乐", "音"]:
    print(f"{ch}  U+{ord(ch):04X}  in_subset={ord(ch) in out_cmap}")
print("当前子集体积:", s.FONT_OUT.stat().st_size, "字节")
