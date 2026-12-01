# -*- coding: utf-8 -*-
from psd_tools import PSDImage
from pathlib import Path

ui = Path(r"I:\NewWork2026\SleepBug\UI")
out = Path(r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\_ui_extract")
out.mkdir(parents=True, exist_ok=True)

for name in ["加载界面.psd", "启动界面.psd", "设置.psd"]:
    p = ui / name
    print("=" * 60)
    print(name, "exists=", p.exists(), "size=", p.stat().st_size if p.exists() else 0)
    psd = PSDImage.open(p)
    print(f"size={psd.width}x{psd.height} mode={psd.color_mode}")

    def walk(layer, indent=0):
        kind = type(layer).__name__
        visible = getattr(layer, "visible", True)
        bbox = getattr(layer, "bbox", None)
        lname = getattr(layer, "name", "?")
        print("  " * indent + f"[{kind}] {lname} vis={visible} bbox={bbox}")
        if hasattr(layer, "__iter__") and not isinstance(layer, (str, bytes)):
            try:
                for child in layer:
                    walk(child, indent + 1)
            except Exception as e:
                print("  " * indent + f"  (iter err: {e})")

    walk(psd)
