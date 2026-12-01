# -*- coding: utf-8 -*-
"""Rebuild TideWellPreview.cs header + inject missing methods from transcript."""
import json
import re

FP = r"C:\Users\Administrator\.cursor\projects\i-NewWork2026-SleepBug\agent-transcripts\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee.jsonl"
CUR = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts\View\TideWellPreview.cs"
OUT = CUR

def get_strreplace(line_no):
    with open(FP, "r", encoding="utf-8", errors="ignore") as fh:
        for i, line in enumerate(fh):
            if i != line_no:
                continue
            o = json.loads(line)
            for c in o["message"]["content"]:
                if c.get("type") == "tool_use" and c.get("name") == "StrReplace":
                    inp = c.get("input") or {}
                    if "TideWellPreview" in str(inp.get("path", "")):
                        yield inp.get("old_string") or "", inp.get("new_string") or ""

# Collect key new_strings
snippets = {}
for ln, key in [
    (229, "types"),
    (230, "beginnew"),
    (231, "late"),
    (234, "video"),
    (260, "suckfly"),
    (261, "settle_clear"),
    (265, "cargo"),
    (174, "aim"),
]:
    parts = list(get_strreplace(ln))
    # pick largest new_string
    best = max(parts, key=lambda x: len(x[1])) if parts else ("", "")
    snippets[key] = best[1]
    print(key, "from", ln, "len", len(best[1]), "count parts", len(parts))

# Save for inspection
for k, v in snippets.items():
    open(rf"I:\NewWork2026\SleepBug\_snip_{k}.cs", "w", encoding="utf-8").write(v)

cur = open(CUR, encoding="utf-8").read()
print("cur len", len(cur))
print("types head:\n", snippets["types"][:1500])
