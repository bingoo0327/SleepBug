#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""SleepBug -- 6 款"点击角色"短鸣啾（0.42–0.75 s）。

要点：起音 20–40 ms、指数短衰减（tau 0.09–0.22 s），滑音在 60–180 ms 内完成，
整体听感是"一声啾"，不是"一段哨子"。复用 gen_creature_calls 的发声与后处理。
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

import numpy as np
import soundfile as sf

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gen_creature_calls import (  # noqa: E402
    SR, TWO_PI, glide, harmonic_voice, formant, lowpass, reverb,
    postprocess, stereoize, n_of, tvec,
)

OUT = Path(r"I:\NewWork2026\SleepBug\音效样音_20261208_角色鸣啾")


def pluck(t: np.ndarray, start: float, attack: float, tau: float,
          dur: float | None = None) -> np.ndarray:
    """短促包络：升余弦起音 + 指数衰减，可选在 dur 处收尾。"""
    u = t - start
    e = np.zeros_like(t)
    m = u >= 0.0
    if dur is not None:
        m &= u <= dur
    x = u[m]
    a = max(attack, 1e-4)
    rise = 0.5 - 0.5 * np.cos(math.pi * np.clip(x / a, 0.0, 1.0))
    body = np.exp(-x / max(tau, 1e-4))
    if dur is not None:
        # 结尾 40 ms 余弦收束，避免硬切出"咔"的宽频毛刺
        rel = max(min(0.04, dur * 0.35), 1e-4)
        tail = np.clip((dur - x) / rel, 0.0, 1.0)
        body *= 0.5 - 0.5 * np.cos(math.pi * tail)
    e[m] = rise * body
    return e


def c1_jelly():
    """普通水母：一声圆润上滑"啵啾"，短、软、带气泡底。"""
    n = n_of(0.55)
    t = tvec(n)
    f = glide(t, 440.0, 1020.0, 0.0, 0.09, "log")
    f = np.where(t > 0.09, 1020.0 * (1 - 0.06 * np.clip((t - 0.09) / 0.07, 0, 1)), f)
    f += 10.0 * np.sin(TWO_PI * 8.0 * t)
    x = harmonic_voice(n, f, 3, 2.0, 0.4) * pluck(t, 0.0, 0.022, 0.135)
    x += 0.16 * harmonic_voice(n, glide(t, 185.0, 148.0, 0.0, 0.20), 2, 1.3, 1.0) * \
        pluck(t, 0.0, 0.030, 0.090)
    x = formant(x, [980.0, 1600.0], [1.8, 2.6], [0.08, 0.04])
    x = lowpass(x, 4000.0, 2)
    return reverb(x, wet=0.10, decay=0.22)


def c2_octopus():
    """小章鱼：低而软的"咕啾"，滑音慢一点、尾音湿一点。"""
    n = n_of(0.68)
    t = tvec(n)
    f = glide(t, 248.0, 392.0, 0.0, 0.15, "smooth")
    f = np.where(t > 0.15, glide(t, 392.0, 318.0, 0.15, 0.12, "smooth"), f)
    f += 7.0 * np.sin(TWO_PI * 6.0 * t)
    x = harmonic_voice(n, f, 4, 1.6, 0.8) * pluck(t, 0.0, 0.035, 0.20)
    x = formant(x, [310.0, 700.0], [1.3, 2.3], [0.14, 0.06])
    x = lowpass(x, 1900.0, 2)
    return reverb(x, wet=0.14, decay=0.26)


def c3_crab():
    """螃蟹：短碰 + 窄腔上啾，最脆最短。"""
    n = n_of(0.44)
    t = tvec(n)
    tap = harmonic_voice(n, glide(t, 330.0, 250.0, 0.0, 0.10), 4, 1.5, 0.2) * \
        pluck(t, 0.0, 0.010, 0.055)
    chirp = harmonic_voice(n, glide(t, 660.0, 980.0, 0.0, 0.07, "log"), 3, 2.0, 1.4) * \
        pluck(t, 0.02, 0.016, 0.075)
    x = 0.50 * tap + 0.72 * chirp
    x = formant(x, [1550.0, 2350.0], [2.4, 3.0], [0.05, 0.02])
    x = lowpass(x, 4400.0, 2)
    return reverb(x, wet=0.08, decay=0.20)


def c4_cannon():
    """炮口水母：一声软弹 + 偏低的上啾，最厚。"""
    n = n_of(0.76)
    t = tvec(n)
    sub = harmonic_voice(n, glide(t, 132.0, 98.0, 0.0, 0.22), 3, 1.4, 0.5) * \
        pluck(t, 0.0, 0.030, 0.11)
    f = glide(t, 340.0, 610.0, 0.0, 0.16, "log")
    f += 8.0 * np.sin(TWO_PI * 7.0 * t)
    up = harmonic_voice(n, f, 4, 1.8, 1.2) * pluck(t, 0.02, 0.026, 0.21)
    x = 0.40 * sub + 0.82 * up
    x = formant(x, [430.0, 920.0], [1.4, 2.4], [0.10, 0.05])
    x = lowpass(x, 2400.0, 2)
    return reverb(x, wet=0.13, decay=0.24)


def c5_crown():
    """皇冠水母：清亮玻璃啾，短促、有一点点泛音光泽。"""
    n = n_of(0.56)
    t = tvec(n)
    base = glide(t, 980.0, 1540.0, 0.0, 0.085, "log")
    base = np.where(t > 0.085, 1540.0 * (1 - 0.05 * np.clip((t - 0.085) / 0.06, 0, 1)), base)
    base += 12.0 * np.sin(TWO_PI * 8.5 * t)
    x = harmonic_voice(n, base, 3, 2.3, 0.7) * pluck(t, 0.0, 0.020, 0.105)
    x += 0.12 * harmonic_voice(n, base * 2.0, 1, 1.0, 1.6) * pluck(t, 0.0, 0.018, 0.055)
    x = formant(x, [2350.0, 3200.0], [2.2, 3.0], [0.04, 0.02])
    x = lowpass(x, 4600.0, 2)
    return reverb(x, wet=0.09, decay=0.20)


def c6_fish():
    """小鱼 / 通用：两声连啾，轻快、克制。"""
    n = n_of(0.62)
    t = tvec(n)
    x = np.zeros(n)
    for s, f0, f1, amp in ((0.0, 700.0, 1120.0, 1.0),
                           (0.20, 780.0, 1220.0, 0.78)):
        f = glide(t, f0, f1, s, 0.065, "log")
        f = np.where(t > s + 0.065,
                     f1 * (1 - 0.05 * np.clip((t - s - 0.065) / 0.055, 0, 1)), f)
        f += 9.0 * np.sin(TWO_PI * 9.5 * t)
        x += amp * harmonic_voice(n, f, 3, 2.0, 1.3 * s) * \
            pluck(t, s, 0.018, 0.085, dur=0.28)
    x = formant(x, [1120.0, 1850.0], [2.0, 2.7], [0.06, 0.03])
    x = lowpass(x, 4200.0, 2)
    return reverb(x, wet=0.10, decay=0.22)


# 峰值按听感配平（RMS 都落在 -16.2 ÷ -16.9 dBFS）
SPECS = [
    ("01_水母_气泡啾.wav", "普通水母：440→1.0k 圆润上滑啵啾，0.55s", c1_jelly, -5.7),
    ("02_章鱼_湿咕啾.wav", "小章鱼：248→392→318 Hz 软咕啾，湿滑带咕哝，0.68s", c2_octopus, -5.9),
    ("03_螃蟹_壳腔啾.wav", "螃蟹：甲壳短碰 + 660→980 Hz 窄腔啾，最脆，0.44s", c3_crab, -2.4),
    ("04_炮口_低弹啾.wav", "炮口水母：132 Hz 软弹 + 340→610 Hz 上啾，最厚，0.76s", c4_cannon, -4.3),
    ("05_皇冠_玻璃啾.wav", "皇冠水母：980→1.54k 玻璃光泽啾，最亮，0.56s", c5_crown, -6.0),
    ("06_小鱼_双连啾.wav", "小鱼 / 通用：两声 0.7→1.2k 连啾，轻快，0.62s", c6_fish, -6.7),
]


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, desc, fn, pk in SPECS:
        x = postprocess(fn(), pk, tail_ms=80.0)
        x = stereoize(x, pk)
        sf.write(str(OUT / name), x, SR, subtype="PCM_16")
        d, sr = sf.read(str(OUT / name), dtype="float64")
        pk_db = 20 * np.log10(np.max(np.abs(d)) + 1e-12)
        rms = 20 * np.log10(np.sqrt(np.mean(d ** 2)) + 1e-12)
        tail = 20 * np.log10(np.max(np.abs(d[-int(0.05 * sr):, :])) + 1e-12)
        spec = np.abs(np.fft.rfft(d[:, 0] * np.hanning(len(d)))) ** 2
        fr = np.fft.rfftfreq(len(d), 1 / sr)
        hi = 100 * spec[fr >= 6000].sum() / spec.sum()
        print(f"{name:<20}{len(d)/sr:5.2f}s peak{pk_db:6.2f} rms{rms:6.2f} "
              f"tail{tail:7.2f} >6k{hi:5.2f}%")

    from PIL import Image, ImageDraw, ImageFont
    W, H = 1100, 60 + 132 * len(SPECS)
    img = Image.new("RGB", (W, H), (8, 20, 32))
    dr = ImageDraw.Draw(img)
    try:
        ft = ImageFont.truetype(r"C:\Windows\Fonts\msyhbd.ttc", 20)
        fs = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 14)
    except Exception:
        ft = fs = ImageFont.load_default()
    dr.text((20, 12), "点击角色 · 短鸣啾 6 款（2026-12-08）", font=ft, fill=(178, 222, 245))
    for i, (name, desc, _, _) in enumerate(SPECS):
        d, _ = sf.read(str(OUT / name), dtype="float64")
        if d.ndim > 1:
            d = d[:, 0]
        y0 = 56 + i * 132
        dr.text((20, y0), f"{name}   {len(d)/SR:.2f}s", font=fs, fill=(232, 242, 250))
        bars = 1000
        # 每段取区间内真实峰值，避免稀疏抽样造成的假"锯齿"
        edges = np.linspace(0, len(d), bars + 1).astype(int)
        amp = np.array([np.max(np.abs(d[edges[k]:max(edges[k + 1], edges[k] + 1)]))
                        for k in range(bars)])
        amp /= amp.max() + 1e-9
        mid, hh = y0 + 66, 30
        for k in range(bars):
            h = int(amp[k] * hh)
            dr.line([(40 + k, mid - h), (40 + k, mid + h)], fill=(88, 188, 233))
        dr.text((20, y0 + 96), desc, font=fs, fill=(148, 170, 190))
    img.save(OUT / "00_波形总览.png")
    print("OK ->", OUT)


if __name__ == "__main__":
    main()
