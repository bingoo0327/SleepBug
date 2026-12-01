# -*- coding: utf-8 -*-
"""Dump failed structural patches and check current file compile markers."""
import json, re

fp = r"C:\Users\Administrator\.cursor\projects\i-NewWork2026-SleepBug\agent-transcripts\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee.jsonl"
cur = open(
    r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts\View\TideWellPreview.cs",
    encoding="utf-8",
).read()

ops = []
with open(fp, "r", encoding="utf-8", errors="ignore") as fh:
    for i, line in enumerate(fh):
        if "TideWellPreview.cs" not in line:
            continue
        try:
            o = json.loads(line)
        except Exception:
            continue
        content = o.get("message", {}).get("content")
        if not isinstance(content, list):
            continue
        for c in content:
            if not isinstance(c, dict) or c.get("type") != "tool_use":
                continue
            if c.get("name") != "StrReplace":
                continue
            inp = c.get("input") or {}
            if "TideWellPreview.cs" not in str(inp.get("path", "")):
                continue
            ops.append((i, inp))

# keys that current file lacks
need = [
    "enum PegSkill",
    "BallsPerRun",
    "MaxFlyers",
    "class Flyer",
    "DropCap",
    "UpdateCargoLabels",
    "_shotsUsed",
    "VideoBonusMax",
    "SuckHits",
]
print("CURRENT markers:")
for k in need:
    print(" ", k, k in cur)

# find first op whose new_string introduces enum PegSkill
for i, inp in ops:
    ns = inp.get("new_string") or ""
    if "enum PegSkill" in ns and "BallsPerRun" in ns:
        print("\nFOUND PegSkill intro at line", i, "new_len", len(ns))
        print("--- NEW ---")
        print(ns[:2500])
        print("--- OLD head ---")
        print((inp.get("old_string") or "")[:800])
        outp = r"I:\NewWork2026\SleepBug\SleepBug_unity\Tools\patch_pegsKill.txt"
        open(outp, "w", encoding="utf-8").write(ns)
        print("wrote", outp)
        break
