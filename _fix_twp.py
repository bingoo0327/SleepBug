# -*- coding: utf-8 -*-
import re

cur_path = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts\View\TideWellPreview.cs"
rep_path = r"I:\NewWork2026\SleepBug\_twp_replayed.cs"
cur = open(cur_path, encoding="utf-8").read()
rep = open(rep_path, encoding="utf-8").read()

for meth in [
    "LateUpdate", "TickFlyDrops", "BeginSettle", "CreditOneDrop", "FinishSettle",
    "TickTrash", "SpawnFlyDrop", "CollectTrashAt", "RetireFlyer", "ClearFlyers",
    "AliveFlyerCount", "TotalCargo", "HasPendingSuckFlies", "TickSuckFlies",
    "ApplyPegSkill", "TrySpawnSplitFlyer", "SpawnInitialTrash", "MakeColorMat",
    "RefreshSideHud", "BeginNewRun", "MakeIconNumRow", "UpdateCargoLabels",
    "AimFromScreen", "IsOverBlockingUi", "PointerScreen", "AimDegToFromX",
]:
    print(f"{meth}: cur={('void '+meth) in cur} rep={('void '+meth) in rep}")

# Extract method body from source by brace matching
def extract_method(src, name):
    m = re.search(r"\n    (?:static )?void " + re.escape(name) + r"\s*\([^)]*\)\s*\n    \{", src)
    if not m:
        m = re.search(r"\n    (?:static )?void " + re.escape(name) + r"\s*\([^)]*\)\s*\{", src)
    if not m:
        return None
    start = m.start() + 1
    depth = 0
    begun = False
    for j in range(m.start(), len(src)):
        if src[j] == "{":
            depth += 1
            begun = True
        elif src[j] == "}":
            depth -= 1
            if begun and depth == 0:
                return src[start : j + 1]
    return None

late = extract_method(rep, "LateUpdate")
print("LateUpdate extracted", len(late) if late else None)
if late:
    open(r"I:\NewWork2026\SleepBug\_lateupdate.cs", "w", encoding="utf-8").write(late)

# Show current Peg struct and first 120 lines issues
print("--- cur Peg ---")
print(re.search(r"struct Peg\s*\{.*?\}", cur, re.S).group(0)[:400])
print("--- cur Layout ---", [l for l in cur.splitlines() if "LayoutVersion" in l][:2])
