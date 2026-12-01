# -*- coding: utf-8 -*-
from pathlib import Path
rep = Path(r"I:\NewWork2026\SleepBug\_twp_replayed.cs").read_text(encoding="utf-8")
for needle in ["BallsPerRun", "BallsMax", "DropCap", "VideoBonus", "_videoBonus", "_shotsUsed", "CanGrantVideoBall", "enum Peg", "struct Flyer", "PegSkill", "class Flyer"]:
    idx = 0
    found = []
    while True:
        i = rep.find(needle, idx)
        if i < 0:
            break
        found.append(i)
        idx = i + 1
        if len(found) >= 5:
            break
    print(needle, found[:5])
    if found:
        i = found[0]
        line = rep[:i].count("\n") + 1
        print("  line", line)
        print(repr(rep[max(0, i - 80) : i + 120]))
