# -*- coding: utf-8 -*-
"""Force-apply critical missed patches using ASCII anchors."""
import json, re

fp = r"C:\Users\Administrator\.cursor\projects\i-NewWork2026-SleepBug\agent-transcripts\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee.jsonl"
path = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts\View\TideWellPreview.cs"
content = open(path, encoding="utf-8").read()

ops = []
with open(fp, "r", encoding="utf-8", errors="ignore") as fh:
    for i, line in enumerate(fh):
        if "TideWellPreview.cs" not in line:
            continue
        try:
            o = json.loads(line)
        except Exception:
            continue
        parts = o.get("message", {}).get("content")
        if not isinstance(parts, list):
            continue
        for c in parts:
            if not isinstance(c, dict) or c.get("type") != "tool_use":
                continue
            if c.get("name") != "StrReplace":
                continue
            inp = c.get("input") or {}
            if "TideWellPreview.cs" not in str(inp.get("path", "")):
                continue
            ops.append((i, inp.get("old_string") or "", inp.get("new_string") or ""))

# 1) Force header from PegSkill intro (line ~229)
for i, old, new in ops:
    if "enum PegSkill" in new and "BallsPerRun" in new and "class Flyer" in new:
        # replace from first summary/class start through end of that new block's field section
        # Find insertion point: start at /// <summary> before class, end at first "void " method after fields
        m = re.search(r"/// <summary>.*?public class TideWellPreview : MonoBehaviour\s*\{", content, re.S)
        if not m:
            print("no class header match")
            break
        # Find where new header should end: last field in new, then locate same marker in content
        # Use: replace everything from summary to just before first method `void OnEnable` or `void Awake` or `void Start` or `void EnsureBuilt`
        m2 = re.search(
            r"(/// <summary>.*?public class TideWellPreview : MonoBehaviour\s*\{)(.*?)(\n    void |\n#if |\n    static )",
            content,
            re.S,
        )
        # Extract new header body: from summary through last fields of `new` (before first method in new if any)
        nm = re.match(
            r"(/// <summary>.*?public class TideWellPreview : MonoBehaviour\s*\{)(.*)$",
            new,
            re.S,
        )
        if not nm:
            print("new header parse fail")
            break
        # If new is only fields (no methods), use entire new as replacement for summary..before first method
        end = re.search(r"\n    void |\n#if |\n    static SleepBugAudio|\n    void Ensure", content)
        start = content.find("/// <summary>")
        if start < 0 or end is None:
            print("bounds fail", start, end)
            break
        # Prefer matching `new` exactly as the field block - new may not include methods
        # Find how much of `new` to use: if new ends mid-fields, use all of new
        replacement = new
        # If new doesn't end with newline before a method, ensure we don't eat the first method
        content = content[:start] + replacement + "\n" + content[end.start() + 1 :]  # keep the leading of end match carefully
        # end.start() points to \n    void - we want to keep from \n    void
        # Actually content[end.start():] already starts with \n    void
        content = content[:start] + replacement.rstrip() + content[end.start() :]
        print("applied PegSkill header from line", i, "newlen", len(new))
        break

open(path, "w", encoding="utf-8", newline="\n").write(content)

for k in [
    "enum PegSkill",
    "BallsPerRun",
    "MaxFlyers",
    "class Flyer",
    "DropCap",
    "LayoutVersion = 26",
    "BubbleDot",
    "ballsBarImg",
    "BeginJellyAimHold",
]:
    print(k, "=>", k in content)
print("lines", content.count("\n") + 1)
