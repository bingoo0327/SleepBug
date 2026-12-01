# -*- coding: utf-8 -*-
from __future__ import annotations
from pathlib import Path
from psd_tools import PSDImage

UI = Path(r"I:/NewWork2026/SleepBug/UI")
OUT = Path(r"I:/NewWork2026/SleepBug/SleepBug_unity/SleepBug_unity/_ui_extract")
OUT.mkdir(parents=True, exist_ok=True)
SX, SY = 390 / 640, 844 / 1280


def main():
    psd = PSDImage.open(UI / "主玩法.psd")
    lines = [f"size={psd.width}x{psd.height}"]
    for layer in psd.descendants():
        name = getattr(layer, "name", "?")
        bbox = getattr(layer, "bbox", None)
        vis = getattr(layer, "visible", True)
        kind = type(layer).__name__
        if not bbox or bbox[2] <= bbox[0]:
            lines.append(f"{kind:18} {name} vis={vis} bbox={bbox}")
            continue
        x0, y0, x1, y1 = bbox
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        w, h = x1 - x0, y1 - y0
        lines.append(
            f"{kind:18} {name:28} vis={vis} "
            f"center=({cx * SX:6.1f},{cy * SY:6.1f}) "
            f"size=({w * SX:6.1f},{h * SY:5.1f}) bbox={bbox}"
        )
    text = "\n".join(lines)
    (OUT / "main_hud_layers.txt").write_text(text, encoding="utf-8")
    print(text)

    # export useful smart objects / pixel layers by name keywords
    want = ("logo", "奖杯", "trophy", "齿轮", "gear", "水滴", "drop", "潮", "三滴", "虾", "花纹", "分割", "orn")
    for layer in psd.descendants():
        name = getattr(layer, "name", "") or ""
        low = name.lower()
        if not any(k in name or k in low for k in want):
            continue
        try:
            img = layer.composite()
        except Exception as e:
            print("composite fail", name, e)
            continue
        if img is None:
            continue
        safe = "".join(c if c.isalnum() or c in "-_" else "_" for c in name)[:40]
        out = OUT / f"main_{safe}.png"
        img.save(out, "PNG")
        print("exported", out.name, img.size)


if __name__ == "__main__":
    main()
