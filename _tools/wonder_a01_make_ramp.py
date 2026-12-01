# -*- coding: utf-8 -*-
"""把用户给的 a01.png 转成工程用共享渐变条：取正中一列，横向复制成 8×512 的无损裁片。
纯垂直渐变，横向没有信息，所以裁片与 a01 视觉完全一致，但显存/包体从 512×512 降到 8×512。"""
import os
import shutil
import numpy as np
from PIL import Image

A01 = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Art\Wonders2D\Shape\a01.png"
DST = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Art\Wonders2D\Ramp\wonder_ramp_a01.png"
SRC_COPY = r"I:\NewWork2026\SleepBug\奇观素材\素材v6_a01\a01_源图.png"

a01 = np.asarray(Image.open(A01).convert("L"))
col = a01[:, a01.shape[1] // 2]                 # 正中一列 = 512 行
ramp = np.repeat(col[:, None], 8, axis=1)       # 8×512
Image.fromarray(ramp).save(DST)
os.makedirs(os.path.dirname(SRC_COPY), exist_ok=True)
shutil.copy2(A01, SRC_COPY)
print("ramp:", DST, ramp.shape, "top", int(ramp[0, 0]), "bottom", int(ramp[-1, 0])
      )
print("源图副本:", SRC_COPY)
