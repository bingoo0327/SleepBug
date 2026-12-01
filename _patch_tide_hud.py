# -*- coding: utf-8 -*-
"""Patch TideWellPreview: restore missing decls + 5/5 HUD + no plate."""
import re
from pathlib import Path

CUR = Path(r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts\View\TideWellPreview.cs")
REP = Path(r"I:\NewWork2026\SleepBug\_twp_replayed.cs")

rep = REP.read_text(encoding="utf-8")
cur = CUR.read_text(encoding="utf-8")

print("=== recovery BallsPerRun block ===")
i = rep.find("const int BallsPerRun")
print(rep[i : i + 1500])
print("=== recovery RefreshSideHud ===")
j = rep.find("void RefreshSideHud")
print(rep[j : j + 600])
print("=== recovery OnAimVideoPlus ===")
k = rep.find("void OnAimVideoPlus")
print(rep[k : k + 900] if k >= 0 else "none")
print("=== recovery BeginNewRun ===")
m = rep.find("void BeginNewRun")
print(rep[m : m + 700] if m >= 0 else "none")
print("=== recovery ClearFlyers ===")
n = rep.find("void ClearFlyers")
print(rep[n : n + 800] if n >= 0 else "none")
print("=== recovery UpdateCargoLabels ===")
o = rep.find("void UpdateCargoLabels")
print(rep[o : o + 600] if o >= 0 else "none")
print("=== recovery RefreshVideoButtons ===")
p = rep.find("void RefreshVideoButtons")
print(rep[p : p + 700] if p >= 0 else "none")
print("=== recovery Peg struct (full) ===")
# find Peg with Skill
idx = rep.find("public PegSkill Skill")
print("Skill at", idx, "line", rep[:idx].count("\n") + 1 if idx >= 0 else None)
# find enum PegSkill in recovery
print("enum PegSkill", rep.find("enum PegSkill"))
print("struct Flyer", rep.find("struct Flyer"))
