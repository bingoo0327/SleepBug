# -*- coding: utf-8 -*-
"""从 UI/*.psd 导出启动/加载页用到的 Resources/UI 素材。"""
from __future__ import annotations

from pathlib import Path

from psd_tools import PSDImage
from psd_tools.api.layers import Group, Layer

UI = Path(r"I:/NewWork2026/SleepBug/UI")
RES = Path(r"I:/NewWork2026/SleepBug/SleepBug_unity/SleepBug_unity/Assets/Resources/UI")
REF = Path(r"I:/NewWork2026/SleepBug/SleepBug_unity/SleepBug_unity/_ui_extract")

# PSD 640×1280 → 设计稿 390×844
SX = 390 / 640
SY = 844 / 1280


def find_layer(root, name: str):
    for layer in root.descendants():
        if getattr(layer, "name", None) == name:
            return layer
    return None


def export_layer(psd_path: Path, layer_name: str, out_name: str, dest: Path = RES) -> bool:
    psd = PSDImage.open(psd_path)
    layer = find_layer(psd, layer_name)
    if layer is None:
        print(f"[skip] {psd_path.name}: layer '{layer_name}' not found")
        return False
    img = layer.composite()
    if img is None:
        print(f"[skip] {psd_path.name}: '{layer_name}' composite empty")
        return False
    out = dest / out_name
    out.parent.mkdir(parents=True, exist_ok=True)
    img.save(out, "PNG")
    print(f"[ok] {out.name} <= {psd_path.name}/{layer_name} {img.size}")
    return True


def export_group(psd_path: Path, group_name: str, out_name: str, dest: Path = REF) -> bool:
    psd = PSDImage.open(psd_path)
    group = find_layer(psd, group_name)
    if group is None or not isinstance(group, (Group, Layer)):
        print(f"[skip] {psd_path.name}: group '{group_name}' not found")
        return False
    img = group.composite()
    if img is None:
        print(f"[skip] {psd_path.name}: '{group_name}' composite empty")
        return False
    out = dest / out_name
    out.parent.mkdir(parents=True, exist_ok=True)
    img.save(out, "PNG")
    print(f"[ok] {out.name} <= {psd_path.name}/{group_name} {img.size}")
    return True


def print_layout(psd_path: Path):
    psd = PSDImage.open(psd_path)
    print(f"\n--- layout {psd_path.name} ({psd.width}x{psd.height}) ---")
    for layer in psd.descendants():
        bbox = getattr(layer, "bbox", None)
        if not bbox or bbox[2] <= bbox[0]:
            continue
        x0, y0, x1, y1 = bbox
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        w, h = x1 - x0, y1 - y0
        print(
            f"  {layer.name:24} center=({cx * SX:6.1f}, {cy * SY:6.1f}) "
            f"size=({w * SX:6.1f}, {h * SY:5.1f})"
        )


def main():
    cover = UI / "启动界面.psd"
    loading = UI / "加载界面.psd"

    print_layout(cover)
    print_layout(loading)

    export_layer(cover, "logo", "logo.png")
    export_layer(cover, "S_Age8", "S_Age8.png")
    export_group(loading, "组 1", "_ref_load_bar_group.png")

    print("\nDone ->", RES, "(refs ->", REF, ")")


if __name__ == "__main__":
    main()
