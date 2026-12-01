# -*- coding: utf-8 -*-
"""Move unused Resources assets into Art/_ShelvedThisBuild for this ship."""
import os
import shutil
import zipfile
import xml.etree.ElementTree as ET

ROOT = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets"
RES = os.path.join(ROOT, "Resources")
ART_SHELF = os.path.join(ROOT, "Art", "_ShelvedThisBuild")
XLSX = r"I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\奇观素材核对表.xlsx"


def ensure_dir(p):
    os.makedirs(p, exist_ok=True)


def move_path(src, dst_dir):
    if not os.path.exists(src):
        print("SKIP missing", src)
        return 0
    ensure_dir(dst_dir)
    name = os.path.basename(src)
    dst = os.path.join(dst_dir, name)
    if os.path.exists(dst):
        # merge into existing shelf folder
        if os.path.isdir(src):
            for root, dirs, files in os.walk(src):
                rel = os.path.relpath(root, src)
                target_root = dst if rel == "." else os.path.join(dst, rel)
                ensure_dir(target_root)
                for f in files:
                    s = os.path.join(root, f)
                    d = os.path.join(target_root, f)
                    if os.path.exists(d):
                        os.remove(d)
                    shutil.move(s, d)
            shutil.rmtree(src, ignore_errors=True)
            meta = src + ".meta"
            if os.path.exists(meta):
                os.remove(meta)
        else:
            os.remove(dst)
            shutil.move(src, dst)
            meta = src + ".meta"
            dst_meta = dst + ".meta"
            if os.path.exists(meta):
                if os.path.exists(dst_meta):
                    os.remove(dst_meta)
                shutil.move(meta, dst_meta)
    else:
        shutil.move(src, dst)
        meta = src + ".meta"
        if os.path.exists(meta):
            shutil.move(meta, dst + ".meta")
    print("MOVE", src, "->", dst)
    return 1


def shipped_wonder_ids():
    z = zipfile.ZipFile(XLSX)
    ns = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
    ss = []
    root = ET.fromstring(z.read("xl/sharedStrings.xml"))
    for si in root.findall("m:si", ns):
        texts = [t.text or "" for t in si.iter("{http://schemas.openxmlformats.org/spreadsheetml/2006/main}t")]
        ss.append("".join(texts))
    sheet = ET.fromstring(z.read("xl/worksheets/sheet1.xml"))
    shipped = set()
    for row in sheet.findall("m:sheetData/m:row", ns):
        vals = {}
        for c in row.findall("m:c", ns):
            ref = c.get("r")
            col = "".join(ch for ch in ref if ch.isalpha())
            t = c.get("t")
            v = c.find("m:v", ns)
            if v is None:
                continue
            vals[col] = ss[int(v.text)] if t == "s" else v.text
        if not vals or vals.get("A") == "文件名":
            continue
        if vals.get("I") == "实装":
            shipped.add(vals["A"])
    return shipped


def main():
    ensure_dir(ART_SHELF)
    moved = 0

    # 1) unused morph runtime packs
    char_dst = os.path.join(ART_SHELF, "Characters")
    for name in ("MoonJellyfish_01", "Chrysaora", "PacificSeaNettle"):
        moved += move_path(os.path.join(RES, "Characters", name), char_dst)

    # 2) old water-drop frame packs (runtime now uses S_DropDot)
    moved += move_path(os.path.join(RES, "Characters", "WaterDrop"), char_dst)
    moved += move_path(os.path.join(RES, "UI", "DropIcon"), os.path.join(ART_SHELF, "UI"))

    # 3) junk UI files
    ui_dst = os.path.join(ART_SHELF, "UI")
    moved += move_path(os.path.join(RES, "UI", "01.png"), ui_dst)
    moved += move_path(os.path.join(RES, "UI", "S_OrnTitle_02.png"), ui_dst)
    moved += move_path(os.path.join(RES, "UI'.png"), ui_dst)

    # 4) deferred wonders (not 实装)
    shipped = shipped_wonder_ids()
    wonder_src = os.path.join(RES, "UI", "Wonders")
    wonder_dst = os.path.join(ART_SHELF, "Wonders")
    ensure_dir(wonder_dst)
    deferred = 0
    for f in sorted(os.listdir(wonder_src)):
        if not f.endswith(".png"):
            continue
        wid = os.path.splitext(f)[0]
        if wid in shipped:
            continue
        moved += move_path(os.path.join(wonder_src, f), wonder_dst)
        deferred += 1
    print("--- deferred wonders moved:", deferred, "shipped kept:", len(shipped))
    print("done moves≈", moved)
    print("shelf:", ART_SHELF)


if __name__ == "__main__":
    main()
