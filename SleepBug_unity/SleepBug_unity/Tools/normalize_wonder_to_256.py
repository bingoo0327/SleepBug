# -*- coding: utf-8 -*-
"""把 Resources/UI/Wonders/*.png 统一为正方 256×256。

规则（避免贴到方片上再被拉扁）：
  - 按「contain」等比缩放，完整放进 256×256
  - 透明底居中（letterbox / pillarbox）
  - 不拉伸、不裁切主体

用法：
  python Tools/normalize_wonder_to_256.py
"""
from __future__ import print_function
import os
import sys

try:
    from PIL import Image
except ImportError:
    print("需要 Pillow：pip install Pillow")
    sys.exit(1)

SIZE = 256
OUT = os.path.normpath(
    os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "UI", "Wonders")
)


def to_square_256(src_path):
    im = Image.open(src_path).convert("RGBA")
    w, h = im.size
    if w == SIZE and h == SIZE:
        return False, (w, h)

    # 等比缩放到最长边 = 256
    scale = float(SIZE) / float(max(w, h))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    # 防止四舍五入溢出
    if nw > SIZE:
        nw = SIZE
    if nh > SIZE:
        nh = SIZE

    resample = Image.Resampling.LANCZOS if hasattr(Image, "Resampling") else Image.LANCZOS
    resized = im.resize((nw, nh), resample)

    canvas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    ox = (SIZE - nw) // 2
    oy = (SIZE - nh) // 2
    canvas.paste(resized, (ox, oy), resized)
    canvas.save(src_path, "PNG", optimize=True)
    return True, (w, h)


def main():
    if not os.path.isdir(OUT):
        print("目录不存在:", OUT)
        sys.exit(1)

    changed = 0
    skipped = 0
    for name in sorted(os.listdir(OUT)):
        if not name.lower().endswith(".png"):
            continue
        path = os.path.join(OUT, name)
        did, old = to_square_256(path)
        if did:
            changed += 1
            print("OK  {}  {}x{} -> 256x256".format(name, old[0], old[1]))
        else:
            skipped += 1

    print("---")
    print("已规范化: {}  已是 256: {}  目录: {}".format(changed, skipped, OUT))


if __name__ == "__main__":
    main()
