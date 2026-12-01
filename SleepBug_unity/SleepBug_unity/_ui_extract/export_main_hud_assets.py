# -*- coding: utf-8 -*-
from pathlib import Path
from psd_tools import PSDImage

UI = Path(r"I:/NewWork2026/SleepBug/UI")
OUT = Path(r"I:/NewWork2026/SleepBug/SleepBug_unity/SleepBug_unity/_ui_extract")
RES = Path(r"I:/NewWork2026/SleepBug/SleepBug_unity/SleepBug_unity/Assets/Resources/UI")
OUT.mkdir(parents=True, exist_ok=True)

TARGETS = {
    "图层 30 拷贝": "S_OrnDepth.png",
    "图层 43": "S_IconTrophy.png",
    "图层 41": "S_IconTide.png",
    "图层 42": "S_IconTideAlt.png",
    "S_IconGear": "S_IconGear.png",
    "水滴_idle_00008": "S_DropHud.png",
}


def main():
    psd = PSDImage.open(UI / "主玩法.psd")
    for layer in psd.descendants():
        name = getattr(layer, "name", "")
        if name not in TARGETS:
            continue
        img = layer.composite()
        if img is None:
            print("empty", name)
            continue
        out_name = TARGETS[name]
        img.save(OUT / ("ref_" + out_name), "PNG")
        if out_name in ("S_OrnDepth.png", "S_IconTrophy.png", "S_IconTide.png", "S_IconGear.png"):
            img.save(RES / out_name, "PNG")
            print("RES", out_name, img.size)
        else:
            print("REF", out_name, img.size)


if __name__ == "__main__":
    main()
