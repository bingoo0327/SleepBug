# -*- coding: utf-8 -*-
import json, re

fp = r"C:\Users\Administrator\.cursor\projects\i-NewWork2026-SleepBug\agent-transcripts\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee.jsonl"
out = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts\View\TideWellPreview.cs"

ops = []
with open(fp, "r", encoding="utf-8", errors="ignore") as fh:
    for i, line in enumerate(fh):
        if "TideWellPreview.cs" not in line:
            continue
        try:
            o = json.loads(line)
        except Exception:
            continue
        msg = o.get("message") or {}
        content = msg.get("content")
        if not isinstance(content, list):
            continue
        for j, c in enumerate(content):
            if not isinstance(c, dict) or c.get("type") != "tool_use":
                continue
            name = c.get("name", "")
            inp = c.get("input") or {}
            path = str(inp.get("path", ""))
            if "TideWellPreview.cs" not in path:
                continue
            if name not in ("Write", "StrReplace", "Delete"):
                continue
            ops.append((i, j, name, inp))


def norm(s: str) -> str:
    s = s.replace("\r\n", "\n")
    s = re.sub(r"[ \t]+\n", "\n", s)
    return s


def apply_one(content, old, new, replace_all=False):
    if old is None or new is None:
        return content, "skip"
    if replace_all and old in content:
        return content.replace(old, new), "ok-all"
    if old in content:
        return content.replace(old, new, 1), "ok"

    m = re.match(r"^(\s*const int LayoutVersion = )\d+(;.*)$", old, re.S)
    m2 = re.match(r"^(\s*const int LayoutVersion = )\d+(;.*)$", new, re.S)
    if m and m2:
        ver = re.search(r"= (\d+)", new).group(1)
        if re.search(r"const int LayoutVersion = \d+;", content):
            return (
                re.sub(
                    r"const int LayoutVersion = \d+;",
                    f"const int LayoutVersion = {ver};",
                    content,
                    count=1,
                ),
                "ok-layout",
            )

    parts = re.split(r"\s+", old.strip())
    if len(parts) >= 4:
        pat = r"\s+".join(re.escape(p) for p in parts)
        try:
            nc, nsub = re.subn(pat, new.strip(), content, count=1)
            if nsub == 1:
                return nc, "ok-flex"
        except Exception as e:
            return content, "flex-err " + str(e)

    olines = old.splitlines()
    if len(olines) >= 6:
        head = "\n".join(olines[:3])
        tail = "\n".join(olines[-3:])
        if head in content and tail in content:
            i0 = content.find(head)
            i1 = content.find(tail, i0)
            if i0 >= 0 and i1 > i0:
                i1 = i1 + len(tail)
                return content[:i0] + new + content[i1:], "ok-anchor"
    return content, "miss"


content = None
start = None
for idx, (i, j, name, inp) in enumerate(ops):
    if name == "Write" and inp.get("contents") and len(inp["contents"]) > 1000:
        content = inp["contents"]
        start = idx

stats = {}
failed = []
for idx in range(start + 1, len(ops)):
    i, j, name, inp = ops[idx]
    if name == "Delete":
        print("hit Delete at", i, "stopping before it")
        break
    if name != "StrReplace":
        continue
    content, st = apply_one(
        content,
        inp.get("old_string"),
        inp.get("new_string"),
        bool(inp.get("replace_all")),
    )
    stats[st] = stats.get(st, 0) + 1
    if st.startswith("miss") or st.startswith("flex-err") or st == "skip":
        failed.append((i, st, (inp.get("old_string") or "")[:100].replace("\n", "|")))

with open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write(content)

print("stats", stats)
print("failed", len(failed), "lines", content.count("\n") + 1, "chars", len(content))
for k in [
    "LayoutVersion = 25",
    "LayoutVersion = 26",
    "BallsBar",
    "BeginJellyAimHold",
    "enum PegSkill",
    "DropCap",
    "BallsPerRun",
    "BallsMax",
    '_score.ToString()',
    'left + "/" + total',
    "BubbleDot",
    "ballsBarImg",
    "MaxFlyers",
]:
    print(k, "=>", k in content)
print("sample fails:")
for f in failed[:30]:
    print(f)
