#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Deep-sea Sleep -- 6 款深海生物鸣叫（纯 DSP 合成，非采样）。

语言：低频温暖、气声极少、上行/下行缓慢滑音，像海豚/鲸类的哨音与低吟，
但不刺耳、不嚎叫、不嘶吼。全部为合成信号，无外部素材。

输出到 ../音效样音_20261208_深海生物鸣叫/
"""

from __future__ import annotations

import math
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt, lfilter

SR = 44100
TWO_PI = 2.0 * math.pi
OUT = Path(r"I:\NewWork2026\SleepBug\音效样音_20261208_深海生物鸣叫")
PEAK_DBFS = -6.0
FADE_MS = 12.0
TAIL_MS = 120.0


# ---------------------------------------------------------------- helpers

def n_of(dur: float) -> int:
    return int(round(dur * SR))


def tvec(n: int) -> np.ndarray:
    return np.arange(n, dtype=np.float64) / SR


def smoothstep(x: np.ndarray) -> np.ndarray:
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3.0 - 2.0 * x)


def glide(t: np.ndarray, f0: float, f1: float, start: float, dur: float,
          shape: str = "smooth") -> np.ndarray:
    """瞬时频率：从 f0 到 f1，start 起、dur 内完成。"""
    x = np.clip((t - start) / max(dur, 1e-6), 0.0, 1.0)
    s = smoothstep(x)
    if shape == "arc":               # 先升后落的小拱形
        s = np.sin(math.pi * x)
    elif shape == "log":             # 对数滑音（更接近动物哨音）
        s = np.power(x, 0.55)
    return f0 * np.power(f1 / f0, s)


def harmonic_voice(n: int, freq: np.ndarray, harmonics: int, tilt: float,
                   phase0: float = 0.0) -> np.ndarray:
    """1/f^tilt 谐波叠加；freq 为瞬时基频数组。"""
    phase = TWO_PI * np.cumsum(freq) / SR
    out = np.zeros(n, dtype=np.float64)
    for h in range(1, harmonics + 1):
        out += np.sin(h * phase + phase0 + 0.6 * h) / (h ** tilt)
    return out


def syllable_env(t: np.ndarray, start: float, dur: float,
                 attack: float, release: float,
                 hold: float = 0.35) -> np.ndarray:
    """多段包络：升余弦起音 → 缓降 → 尾部平滑归零。"""
    u = t - start
    e = np.zeros_like(t)
    m = (u >= 0.0) & (u <= dur)
    if not np.any(m):
        return e
    x = u[m]
    a = max(attack, 1e-4)
    r = max(release, 1e-4)
    rise = 0.5 - 0.5 * np.cos(math.pi * np.clip(x / a, 0.0, 1.0))
    # 主体：缓慢指数下落
    body = np.exp(-np.power(np.clip((x - a) / max(dur - a, 1e-4), 0.0, 1.0),
                            1.4) * (1.0 / max(hold, 1e-4)))
    fall = np.clip((dur - x) / r, 0.0, 1.0)
    fall = 0.5 - 0.5 * np.cos(math.pi * fall)
    e[m] = rise * body * fall
    return e


def formant(x: np.ndarray, freqs: list[float], qs: list[float],
            gains: list[float]) -> np.ndarray:
    """并联谐振器做共鸣体（模拟生物的腔体感），干声保留。"""
    out = x.copy()
    for f, q, g in zip(freqs, qs, gains):
        bw = f / max(q, 1e-3)
        sos = butter(2, [(f - bw / 2) / (SR / 2), (f + bw / 2) / (SR / 2)],
                     btype="band", output="sos")
        out += g * sosfilt(sos, x)
    return out


def lowpass(x: np.ndarray, hz: float, order: int = 2) -> np.ndarray:
    sos = butter(order, hz / (SR / 2), btype="low", output="sos")
    return sosfilt(sos, x)


def reverb(x: np.ndarray, wet: float = 0.22, decay: float = 0.35) -> np.ndarray:
    """轻量梳状混响（无噪声音源，靠低通反馈制造水下包裹感）。"""
    y = x.copy()
    for d_ms, g in ((37.0, 0.55), (53.0, 0.48), (71.0, 0.42), (97.0, 0.36)):
        d = int(d_ms / 1000.0 * SR)
        buf = np.zeros(len(x) + d)
        buf[:len(x)] = x
        # 单极点低通反馈
        out = np.zeros_like(buf)
        prev = 0.0
        for i in range(d, len(buf)):
            v = buf[i] + g * decay * prev
            prev = 0.5 * v + 0.5 * prev     # 一阶低通，去掉高频毛刺
            out[i] = v
        y += wet * out[:len(x)] / 4.0
    return y


def allpass1(x: np.ndarray, a: float) -> np.ndarray:
    """一阶全通：只改相位、不改幅度，用来做不产生梳状凹陷的轻微立体声展宽。"""
    return lfilter([a, 1.0], [1.0, a], x)


def stereoize(x: np.ndarray, target_dbfs: float) -> np.ndarray:
    """左右只差一点相位（全通级联），单声道兼容、耳机上有一点包围感。"""
    right = allpass1(x, 0.20)
    st = np.stack([x, right], axis=1)
    peak = float(np.max(np.abs(st)))
    st *= (10.0 ** (target_dbfs / 20.0)) / max(peak, 1e-12)
    return st


def postprocess(sig: np.ndarray, target_dbfs: float,
                tail_ms: float = TAIL_MS) -> np.ndarray:
    x = np.asarray(sig, dtype=np.float64).copy()
    n = len(x)
    sos = butter(2, 28.0 / (SR / 2), btype="high", output="sos")
    x = sosfilt(sos, x)
    x -= float(np.mean(x))

    guard = min(int(round(tail_ms / 1000.0 * SR)), n)
    if guard > 2:
        k = np.arange(guard) / (guard - 1)
        x[n - guard:] *= 0.5 * (1.0 + np.cos(math.pi * k))

    fade = min(int(round(FADE_MS / 1000.0 * SR)), n)
    if fade > 2:
        k = np.arange(fade) / (fade - 1)
        w = 0.5 - 0.5 * np.cos(math.pi * k)
        x[:fade] *= w
        x[-fade:] *= w[::-1]

    peak = float(np.max(np.abs(x)))
    x *= (10.0 ** (target_dbfs / 20.0)) / max(peak, 1e-12)
    return x


# ---------------------------------------------------------------- 6 个设计

def c1_dolphin_whistle(p, rng):
    """海豚式长哨：上行—保持—缓落，第二声短答。"""
    n = n_of(2.90)
    t = tvec(n)
    f = glide(t, 1420.0, 2860.0, 0.0, 0.70, "log")
    f *= np.where(t > 0.70, 1.0, 1.0)
    # 0.70s 之后缓落回 1580
    f = np.where(t > 0.70,
                 glide(t, 2860.0, 1580.0, 0.70, 1.30, "smooth"), f)
    f += 22.0 * np.sin(TWO_PI * 4.2 * t)          # 轻微颤音，不做机器感
    tone = harmonic_voice(n, f, 3, 1.8, phase0=0.4)
    env = syllable_env(t, 0.0, 2.05, 0.16, 0.55, hold=0.9)
    x = tone * env
    # 一点点低频"身体"，让它不是纯哨子
    x += 0.14 * harmonic_voice(n, f / 4.0, 2, 1.2, phase0=1.1) * env

    # 第二声：短促上扬回答
    f2 = glide(t, 1720.0, 2520.0, 1.95, 0.42, "log")
    f2 += 18.0 * np.sin(TWO_PI * 4.6 * t)
    x += 0.55 * harmonic_voice(n, f2, 3, 1.8, phase0=1.7) * \
        syllable_env(t, 1.95, 0.72, 0.10, 0.35, hold=1.2)

    x = formant(x, [2380.0, 3100.0], [1.5, 2.2], [0.08, 0.04])
    x = lowpass(x, 4600.0, 2)
    x = reverb(x, wet=0.14, decay=0.30)
    return x


def c2_whale_moan(p, rng):
    """鲸歌低吟：120Hz 附近长滑音，胸腔共鸣，极缓（手机外放也能听见）。"""
    n = n_of(4.80)
    t = tvec(n)
    # 拱形：124 → 86 Hz；保留鲸类的低频厚度，又不至于小喇叭听不见
    base = glide(t, 124.0, 86.0, 0.0, 4.30, "smooth")
    base += 6.0 * np.sin(TWO_PI * 0.55 * t)        # 极慢的气息起伏
    tone = harmonic_voice(n, base, 7, 1.05, phase0=0.15)
    env = syllable_env(t, 0.0, 4.35, 0.55, 1.10, hold=1.8)
    x = tone * env
    x = formant(x, [250.0, 520.0], [1.2, 2.4], [0.18, 0.08])
    x = lowpass(x, 1500.0, 3)
    x = reverb(x, wet=0.26, decay=0.42)
    return x


def c3_jelly_pulse(p, rng):
    """水母脉动：圆润中频「嗡」，带呼吸式起伏，两次轻脉冲。"""
    n = n_of(3.40)
    t = tvec(n)
    f = glide(t, 216.0, 188.0, 0.0, 2.10, "smooth")
    f += 6.0 * np.sin(TWO_PI * 2.2 * t)
    tone = harmonic_voice(n, f, 5, 1.6, phase0=0.8)
    env = syllable_env(t, 0.0, 1.55, 0.28, 0.55, hold=0.85)
    env += 0.72 * syllable_env(t, 1.62, 1.30, 0.34, 0.55, hold=0.9)
    x = tone * env
    # 呼吸式振幅调制（很浅，避免机械感）
    x *= 1.0 - 0.18 * (0.5 - 0.5 * np.cos(TWO_PI * 1.7 * t))
    x = formant(x, [312.0, 880.0], [2.2, 3.0], [0.14, 0.05])
    x = lowpass(x, 2600.0, 2)
    x = reverb(x, wet=0.22, decay=0.36)
    return x


def c4_bubble_chirps(p, rng):
    """气泡啾鸣：五声短促上行啾，像小鱼/小虾路过打招呼。"""
    n = n_of(2.70)
    t = tvec(n)
    x = np.zeros(n)
    starts = (0.00, 0.42, 0.86, 1.34, 1.86)
    f0s = (520.0, 548.0, 586.0, 520.0, 612.0)
    f1s = (880.0, 930.0, 1010.0, 860.0, 1060.0)
    amps = (1.00, 0.86, 0.92, 0.74, 0.80)
    for s, a, b, amp in zip(starts, f0s, f1s, amps):
        f = glide(t, a, b, s, 0.19, "log")
        # 冲到顶后轻微回落，收成"啾"而不是"激光"
        f = np.where(t > s + 0.19,
                     b * (1.0 - 0.06 * np.clip((t - s - 0.19) / 0.09, 0, 1)), f)
        f += 10.0 * np.sin(TWO_PI * 9.0 * t)
        x += amp * harmonic_voice(n, f, 3, 2.0, phase0=1.2 * s) * \
            syllable_env(t, s, 0.32, 0.03, 0.16, hold=1.2)
    x = formant(x, [880.0, 1450.0], [1.8, 2.6], [0.10, 0.06])
    x = lowpass(x, 3400.0, 2)
    x = reverb(x, wet=0.18, decay=0.28)
    return x


def c5_coral_flute(p, rng):
    """珊瑚长笛：两声悠长哨，先低后高，圆润不尖。"""
    n = n_of(3.30)
    t = tvec(n)
    x = np.zeros(n)
    # 第一声
    f = glide(t, 742.0, 786.0, 0.0, 0.95, "smooth")
    f += 9.0 * np.sin(TWO_PI * 3.1 * t)
    x += harmonic_voice(n, f, 3, 2.2, phase0=0.3) * \
        syllable_env(t, 0.0, 1.12, 0.22, 0.42, hold=1.15)
    # 第二声（稍高、稍长）
    f2 = glide(t, 962.0, 1032.0, 1.34, 1.15, "smooth")
    f2 += 8.0 * np.sin(TWO_PI * 3.4 * t)
    x += 0.82 * harmonic_voice(n, f2, 3, 2.2, phase0=1.9) * \
        syllable_env(t, 1.34, 1.45, 0.26, 0.45, hold=1.1)
    x = formant(x, [1180.0, 1720.0], [2.0, 3.0], [0.09, 0.04])
    x = lowpass(x, 4000.0, 2)
    x = reverb(x, wet=0.20, decay=0.32)
    return x


def c6_abyss_echo(p, rng):
    """深渊回声：一声低沉呼唤 + 两级渐弱海床回声，最远、最静。"""
    n = n_of(4.00)
    t = tvec(n)
    f = glide(t, 392.0, 296.0, 0.0, 1.05, "smooth")
    f += 6.0 * np.sin(TWO_PI * 2.4 * t)
    call = harmonic_voice(n, f, 5, 1.5, phase0=0.6) * \
        syllable_env(t, 0.0, 1.32, 0.20, 0.50, hold=1.2)
    x = call.copy()

    # 回声 1 / 2：更暗、更轻
    f_e1 = glide(t, 392.0, 296.0, 1.18, 1.05, "smooth")
    e1 = harmonic_voice(n, f_e1, 5, 1.5, phase0=2.1) * \
        syllable_env(t, 1.18, 1.20, 0.30, 0.55, hold=1.3)
    f_e2 = glide(t, 392.0, 296.0, 2.10, 1.05, "smooth")
    e2 = harmonic_voice(n, f_e2, 5, 1.5, phase0=3.4) * \
        syllable_env(t, 2.10, 1.05, 0.40, 0.55, hold=1.4)
    x += 0.42 * lowpass(e1, 620.0, 2)
    x += 0.18 * lowpass(e2, 420.0, 2)

    x = formant(x, [330.0, 690.0], [1.4, 2.2], [0.13, 0.06])
    x = lowpass(x, 1600.0, 2)
    x = reverb(x, wet=0.24, decay=0.38)
    return x


SPECS = [
    ("01_海豚长哨.wav", "海豚式长哨：上行到 2.9k 再缓落，末尾一声短答；最明亮的一只，但压了高频",
     c1_dolphin_whistle, -6.0),
    ("02_鲸歌低吟.wav", "鲸歌低吟：124→86 Hz 长滑，胸腔共鸣，4.8 秒极缓，最沉的一只",
     c2_whale_moan, -6.0),
    ("03_水母脉动.wav", "水母脉动：210 Hz 圆润嗡鸣带呼吸起伏，两次轻脉冲，无棱角",
     c3_jelly_pulse, -6.0),
    ("04_气泡啾鸣.wav", "气泡啾鸣：五声 0.5→1.0 kHz 短上行啾，像小鱼打招呼，轻快但不吵",
     c4_bubble_chirps, -6.0),
    ("05_珊瑚长笛.wav", "珊瑚长笛：740 / 980 Hz 两声悠长哨，笛声质感，最有旋律感的一只",
     c5_coral_flute, -6.0),
    ("06_深渊回声.wav", "深渊回声：390→300 Hz 呼唤 + 两级渐弱回声，最远、最安静",
     c6_abyss_echo, -7.0),
]


def analyze(x: np.ndarray) -> dict:
    n = len(x)
    peak = float(np.max(np.abs(x)))
    rms = float(np.sqrt(np.mean(x ** 2)))
    tail = int(0.05 * SR)
    spec = np.abs(np.fft.rfft(x * np.hanning(n))) ** 2
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    tot = float(spec.sum()) + 1e-18
    cen = float((spec * freqs).sum() / tot)
    return {
        "peak": 20 * math.log10(max(peak, 1e-12)),
        "rms": 20 * math.log10(max(rms, 1e-12)),
        "tail": 20 * math.log10(max(float(np.max(np.abs(x[-tail:]))), 1e-12)),
        "centroid": cen,
        "hi6k": 100.0 * float(spec[freqs >= 6000].sum()) / tot,
    }


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for i, (name, desc, fn, peak_db) in enumerate(SPECS):
        rng = np.random.default_rng(20261208 + i * 37)
        x = fn(None, rng)
        x = postprocess(x, peak_db)
        x = stereoize(x, peak_db)
        path = OUT / name
        sf.write(str(path), x, SR, subtype="PCM_16")
        data, sr = sf.read(str(path), dtype="float64")
        m = analyze(data[:, 0])
        rows.append((name, m))
        print(f"{name:<22}{len(data)/SR:6.2f}s  peak {m['peak']:6.2f}  "
              f"rms {m['rms']:6.2f}  tail {m['tail']:7.2f}  "
              f"centroid {m['centroid']:6.0f}Hz  >6k {m['hi6k']:5.2f}%")

    # 波形总览（PIL）
    from PIL import Image, ImageDraw, ImageFont
    W, H, PAD = 1100, 1180, 20
    img = Image.new("RGB", (W, H), (8, 20, 32))
    d = ImageDraw.Draw(img)
    try:
        f_t = ImageFont.truetype(r"C:\Windows\Fonts\msyhbd.ttc", 22)
        f_s = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 16)
    except Exception:
        f_t = f_s = ImageFont.load_default()
    d.text((PAD, 12), "深海生物鸣叫 · 6 款样音（2026-12-08）", font=f_t,
           fill=(178, 222, 245))
    rowh = (H - 70) // 6
    for i, (name, desc, _, _) in enumerate(SPECS):
        data, _ = sf.read(str(OUT / name), dtype="float64")
        if data.ndim > 1:
            data = data[:, 0]
        y0 = 56 + i * rowh
        d.text((PAD, y0), name, font=f_s, fill=(230, 240, 250))
        # 波形
        cw = W - 2 * PAD
        mid = y0 + 52
        hgt = 26
        bins = 2 * cw
        idx = np.linspace(0, len(data) - 1, bins).astype(int)
        amp = np.abs(data[idx]).reshape(cw, 2).max(axis=1)
        amp = amp / (amp.max() + 1e-9)
        for x in range(cw):
            h = int(amp[x] * hgt)
            d.line([(PAD + x, mid - h), (PAD + x, mid + h)], fill=(90, 190, 235))
            d.line([(PAD + x, mid - h), (PAD + x, mid - h)], fill=(150, 235, 255))
        d.line([(PAD, mid), (W - PAD, mid)], fill=(30, 60, 80))
        d.text((PAD, y0 + 88), desc[:78], font=f_s, fill=(150, 172, 190))
    img.save(OUT / "00_波形总览.png")

    print("OK ->", OUT)


if __name__ == "__main__":
    main()
