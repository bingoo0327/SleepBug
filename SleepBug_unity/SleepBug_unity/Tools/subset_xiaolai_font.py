#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""小赖简体（Xiaolai）字体子集化脚本 —— SleepBug 全局 UI 主字体。

用途
----
母版 XiaolaiSC-Regular-full.ttf 约 22.2MB，禁止整包放进 Assets/Resources。
本脚本扫描工程里真正会被渲染的文字，动态生成字符集，再用 fontTools 的
pyftsubset 裁出小体积子集：

    输入  Tools/FontSource/XiaolaiSC-Regular-full.ttf
    输出  Assets/Resources/Font/XiaolaiSC-Regular.ttf

字符来源
--------
1. Assets/Scripts/**/*.cs 中的 C# 字符串 / 字符字面量（跳过注释；支持
   普通、逐字 @""、内插 $"..." / $@"..." 以及其中的嵌套字符串）。
2. Assets/Resources/**/*.json、*.prefab、*.unity 以及 Assets/**/*.unity
   里的文本字段（m_Text / m_text / text），并解码 Unity YAML 的
   \\uXXXX 转义。
3. 兜底字符集：ASCII 可打印字符 + 常用中文标点 + 空白控制符。

脚本可重复执行：字符集完全由扫描结果生成，不硬编码全量汉字。

用法
----
    python Tools/subset_xiaolai_font.py            # 生成子集
    python Tools/subset_xiaolai_font.py --report   # 只统计，不写文件
"""

from __future__ import annotations

import argparse
import json
import re
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS_DIR = ROOT / "Assets" / "Scripts"
RESOURCES_DIR = ROOT / "Assets" / "Resources"
ASSETS_DIR = ROOT / "Assets"
FONT_SRC = ROOT / "Tools" / "FontSource" / "XiaolaiSC-Regular-full.ttf"
FONT_OUT = ROOT / "Assets" / "Resources" / "Font" / "XiaolaiSC-Regular.ttf"

# 兜底：ASCII 可打印 + 空白 + 常用中文标点
FALLBACK_CHARS = (
    "".join(chr(c) for c in range(0x20, 0x7F))
    + "\n\r\t "
    + "，。！？：；、“”‘’（）《》〈〉…·—％%、/-_"
)

SIMPLE_ESCAPES = {
    "n": "\n", "r": "\r", "t": "\t", "0": "\0", "a": "\a", "b": "\b",
    "f": "\f", "v": "\v", "\\": "\\", '"': '"', "'": "'", "?": "?",
}

_HEX = set("0123456789abcdefABCDEF")


# --------------------------------------------------------------------------
# C# 字符串字面量扫描
# --------------------------------------------------------------------------
def _read_escape(src: str, i: int):
    """src[i] == '\\'；返回 (解码字符或 None, 下一个位置)。"""
    n = len(src)
    if i + 1 >= n:
        return None, i + 1
    e = src[i + 1]
    if e == "u" and i + 6 <= n:
        h = src[i + 2:i + 6]
        if len(h) == 4 and all(c in _HEX for c in h):
            return chr(int(h, 16)), i + 6
    if e == "U" and i + 10 <= n:
        h = src[i + 2:i + 10]
        if len(h) == 8 and all(c in _HEX for c in h):
            v = int(h, 16)
            if v <= 0x10FFFF:
                return chr(v), i + 10
    if e == "x":
        j = i + 2
        while j < n and j < i + 6 and src[j] in _HEX:
            j += 1
        if j > i + 2:
            return chr(int(src[i + 2:j], 16)), j
    return SIMPLE_ESCAPES.get(e, e), i + 2


def _string_start(src: str, i: int):
    """若 i 处是字符串字面量开头，返回 (内容起点, 是否逐字, 是否内插)。"""
    if src.startswith('$@"', i) or src.startswith('@$"', i):
        return i + 3, True, True
    if src.startswith('$"', i):
        return i + 2, False, True
    if src.startswith('@"', i):
        return i + 2, True, False
    if src[i] == '"':
        return i + 1, False, False
    return None


def _scan_char_literal(src: str, i: int, out: set):
    """src[i] == '\\''；收集字符并返回结束位置。"""
    n = len(src)
    i += 1
    while i < n:
        c = src[i]
        if c == "'":
            return i + 1
        if c == "\\":
            ch, i = _read_escape(src, i)
            if ch is not None:
                out.add(ch)
        else:
            out.add(c)
            i += 1
    return n


def _skip_line_comment(src: str, i: int) -> int:
    j = src.find("\n", i)
    return len(src) if j < 0 else j + 1


def _skip_block_comment(src: str, i: int) -> int:
    j = src.find("*/", i)
    return len(src) if j < 0 else j + 2


def _scan_hole(src: str, i: int, out: set) -> int:
    """跳过一个内插字符串的 {...} 洞；洞内嵌套的字符串字面量仍收集。"""
    n = len(src)
    depth = 0
    while i < n:
        c = src[i]
        if c == "/" and i + 1 < n:
            if src[i + 1] == "/":
                i = _skip_line_comment(src, i + 2)
                continue
            if src[i + 1] == "*":
                i = _skip_block_comment(src, i + 2)
                continue
        if c == "'":
            i = _scan_char_literal(src, i, out)
            continue
        st = _string_start(src, i)
        if st is not None:
            i = _scan_string(src, st, out)
            continue
        if c == "{":
            depth += 1
        elif c == "}":
            if depth == 0:
                return i + 1
            depth -= 1
        i += 1
    return n


def _scan_string(src: str, start, out: set) -> int:
    """扫描字符串字面量；start 为 _string_start 的返回值。"""
    i, verbatim, interp = start
    n = len(src)
    while i < n:
        c = src[i]
        if verbatim:
            if c == '"':
                if i + 1 < n and src[i + 1] == '"':  # 逐字字符串里的 ""
                    out.add('"')
                    i += 2
                    continue
                return i + 1
            if interp and c == "{":
                if i + 1 < n and src[i + 1] == "{":
                    out.add("{")
                    i += 2
                    continue
                i = _scan_hole(src, i + 1, out)
                continue
            if interp and c == "}":
                if i + 1 < n and src[i + 1] == "}":
                    out.add("}")
                    i += 2
                    continue
                out.add("}")
                i += 1
                continue
            out.add(c)
            i += 1
        else:
            if c == '"':
                return i + 1
            if c == "\\":
                ch, i = _read_escape(src, i)
                if ch is not None:
                    out.add(ch)
                continue
            if interp and c == "{":
                if i + 1 < n and src[i + 1] == "{":
                    out.add("{")
                    i += 2
                    continue
                i = _scan_hole(src, i + 1, out)
                continue
            if interp and c == "}":
                if i + 1 < n and src[i + 1] == "}":
                    out.add("}")
                    i += 2
                    continue
                out.add("}")
                i += 1
                continue
            out.add(c)
            i += 1
    return n


def collect_from_cs(text: str, out: set) -> None:
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        if c == "/" and i + 1 < n and text[i + 1] == "/":
            i = _skip_line_comment(text, i + 2)
            continue
        if c == "/" and i + 1 < n and text[i + 1] == "*":
            i = _skip_block_comment(text, i + 2)
            continue
        if c == "'":
            i = _scan_char_literal(text, i, out)
            continue
        st = _string_start(text, i)
        if st is not None:
            i = _scan_string(text, st, out)
            continue
        i += 1


# --------------------------------------------------------------------------
# Unity 资源文本扫描
# --------------------------------------------------------------------------
_UESC_RE = re.compile(r"\\u([0-9a-fA-F]{4})")
_TEXT_FIELD_RE = re.compile(r"^\s*(?:-\s*)?(?:m_Text|m_text|text)\s*:\s*(.*)$")


def _decode_unity_escapes(s: str) -> str:
    def repl(m):
        try:
            return chr(int(m.group(1), 16))
        except ValueError:
            return m.group(0)

    return _UESC_RE.sub(repl, s)


def collect_from_unity_text(path: Path, out: set) -> None:
    for line in path.read_text(encoding="utf-8-sig", errors="ignore").splitlines():
        m = _TEXT_FIELD_RE.match(line)
        if not m:
            continue
        value = m.group(1).strip()
        if value.startswith('"'):
            value = value[1:]
        if value.endswith('"'):
            value = value[:-1]
        out.update(_decode_unity_escapes(value))


def _walk_json_strings(node, out: set) -> None:
    if isinstance(node, str):
        out.update(node)
    elif isinstance(node, dict):
        for k, v in node.items():
            out.update(k)
            _walk_json_strings(v, out)
    elif isinstance(node, list):
        for v in node:
            _walk_json_strings(v, out)


def collect_from_json(path: Path, out: set) -> None:
    try:
        data = json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, json.JSONDecodeError) as exc:
        print(f"[warn] JSON 解析失败，跳过：{path} ({exc})", file=sys.stderr)
        return
    _walk_json_strings(data, out)


def collect_all() -> tuple[set, dict]:
    chars: set = set()
    stats = {"cs": 0, "unity": 0, "json": 0}

    for p in sorted(SCRIPTS_DIR.rglob("*.cs")):
        collect_from_cs(p.read_text(encoding="utf-8-sig", errors="ignore"), chars)
        stats["cs"] += 1

    unity_files = sorted(RESOURCES_DIR.rglob("*.prefab"))
    unity_files += sorted(RESOURCES_DIR.rglob("*.unity"))
    unity_files += sorted(ASSETS_DIR.rglob("*.unity"))
    seen = set()
    for p in unity_files:
        rp = p.resolve()
        if rp in seen:
            continue
        seen.add(rp)
        collect_from_unity_text(p, chars)
        stats["unity"] += 1

    for p in sorted(RESOURCES_DIR.rglob("*.json")):
        collect_from_json(p, chars)
        stats["json"] += 1

    chars.update(FALLBACK_CHARS)
    return chars, stats


# --------------------------------------------------------------------------
# 子集化
# --------------------------------------------------------------------------
def _usable(ch: str) -> bool:
    """保留可打印字符与常用空白；丢弃其他控制字符。"""
    o = ord(ch)
    if ch in "\n\r\t ":
        return True
    return o >= 0x20 and o != 0x7F


def subset(chars: set, report_only: bool) -> int:
    if not FONT_SRC.exists():
        print(f"[error] 母版字体不存在：{FONT_SRC}", file=sys.stderr)
        return 2

    from fontTools.ttLib import TTFont
    from fontTools import subset as ft_subset

    src_font = TTFont(FONT_SRC, lazy=True)
    cmap = src_font.getBestCmap() or {}

    requested = sorted(c for c in chars if _usable(c))
    # 换行/制表符只需字符集里存在，不需要字形，不计入缺字告警。
    missing = [c for c in requested
               if ord(c) not in cmap and c not in "\n\r\t"]
    # 母版缺失的字符不塞给 pyftsubset；打印出来便于人工确认是否需要补字。
    kept = [c for c in requested if ord(c) in cmap]
    cjk = sum(1 for c in kept if 0x3400 <= ord(c) <= 0x9FFF)

    print(f"扫描字符：{len(requested)}（其中汉字 {cjk}，来源 "
          f"{sum(1 for c in kept if ord(c) < 0x80)} 个 ASCII 类）")
    if missing:
        print(f"[warn] 母版缺字 {len(missing)} 个：{''.join(missing)}", file=sys.stderr)
    if not kept:
        print("[error] 字符集为空，终止。", file=sys.stderr)
        return 3

    if report_only:
        src_size = FONT_SRC.stat().st_size
        print(f"[report] 母版 {src_size / 1024 / 1024:.1f} MB，"
              f"待裁字符 {len(kept)}，未写入文件。")
        return 0

    FONT_OUT.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="xiaolai-subset-") as td:
        text_file = Path(td) / "chars.txt"
        text_file.write_text("".join(kept), encoding="utf-8")
        args = [
            str(FONT_SRC),
            f"--text-file={text_file}",
            f"--output-file={FONT_OUT}",
            "--layout-features=*",       # 保留 calt/dlig/vert 等原有特性
            "--glyph-names",             # 保留字形名，便于排查缺字
            "--notdef-glyph",
            "--notdef-outline",
            "--recommended-glyphs",      # 空格、CR 等基础字形
            "--name-IDs=*",
            "--name-languages=*",
            "--name-legacy",
            "--drop-tables+=DSIG",
        ]
        ft_subset.main(args)

    if not FONT_OUT.exists():
        print("[error] pyftsubset 未生成输出文件。", file=sys.stderr)
        return 4

    out_font = TTFont(FONT_OUT, lazy=True)
    out_cmap = out_font.getBestCmap() or {}
    out_missing = [c for c in kept if ord(c) not in out_cmap]
    size = FONT_OUT.stat().st_size
    print(f"输出：{FONT_OUT.relative_to(ROOT)}")
    print(f"体积：{size:,} 字节（{size / 1024:.0f} KB），字形 {len(out_font.getGlyphOrder())}")
    if out_missing:
        print(f"[error] 子集仍缺 {len(out_missing)} 个字符：{''.join(out_missing)}",
              file=sys.stderr)
        return 5
    if size > 1024 * 1024:
        print("[warn] 子集超过 1MB，请复核字符集是否混入未使用字符。", file=sys.stderr)
    print("完成。")
    return 0


def main() -> int:
    # Windows 控制台默认 GBK，中文报告容易乱码；统一按 UTF-8 输出。
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8")

    ap = argparse.ArgumentParser(description="小赖简体中文字体子集化")
    ap.add_argument("--report", action="store_true", help="只统计字符与缺字，不写文件")
    args = ap.parse_args()

    chars, stats = collect_all()
    print(f"扫描文件：C# {stats['cs']}，Unity 资源 {stats['unity']}，JSON {stats['json']}")
    return subset(chars, args.report)


if __name__ == "__main__":
    raise SystemExit(main())
