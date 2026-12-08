#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Deep-sea Sleep (《深海助眠》) -- original pure-DSP sound-effect renderer.

Every effect is synthesized from sines and filtered white noise.  No samples,
no external audio, no third-party content.  All sounds share one acoustic
language: deep water, glass, bubbles; warm, soft, quiet, healing.

Only ./out/ (next to this script) is written.

Usage:
    py -3 gen_sfx.py
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt


# ---------------------------------------------------------------------------
# Named constants (all tuning knobs live here or in SOUND_SPECS below)
# ---------------------------------------------------------------------------

SR = 44100                     # sample rate, Hz, mono
TWO_PI = 2.0 * math.pi

MASTER_PEAK_DBFS = -6.0        # universal peak normalization
COMPLETE_PEAK_DBFS = -8.0      # task-complete cue sits a little quieter
FADE_MS = 8.0                  # fade-in and fade-out, milliseconds
DECAY_DB = 90.0                # exp envelope reaches this level at `decay_ms`
DC_BLOCK_HZ = 30.0             # DC-blocking high-pass (keeps all body content)
TAIL_GUARD_MS = 80.0           # extra smooth taper into true silence
COMPLETE_TAIL_GUARD_MS = 300.0 # long, gentle dissolve for the completion cue

TAIL_SILENCE_DBFS = -80.0      # final 50 ms must be below this
MAX_FILE_DBFS = 0.0            # never clip
AIR_EDGE_HZ = 6000.0           # "air" band boundary for the report
HISS_LIMIT = 0.005             # < 0.5 % of energy above 6 kHz

# Body band of the whole set (kept as documentation / sanity reference).
BODY_LO_HZ = 80.0
BODY_HI_HZ = 1500.0

SEED = 20261129                # base seed; per-effect seeds are in the table

OUT_DIR = Path(__file__).resolve().parent / "out"


# ---------------------------------------------------------------------------
# Parameter table -- one entry per rendered file
# ---------------------------------------------------------------------------
#
# dur           : file length in seconds
# attack_ms     : onset time (5-20 ms, raised-cosine)
# decay_ms      : exponential decay time to -DECAY_DB
# tail_ms       : smooth taper into silence across the final N ms
# peak_dbfs     : final peak normalization target
# seed          : added to SEED for this effect's RNG
#
# The remaining keys are read by that effect's synth function.

SOUND_SPECS: dict[str, dict] = {
    # 1) tiny bubble popping beside the ear
    "sb_ui_tap": {
        "desc": "tiny bubble pop beside the ear",
        "dur": 0.14,
        "attack_ms": 6.0,
        "decay_ms": 90.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 11,
        "tone1_hz": 620.0, "tone1_amp": 1.00,
        "tone2_hz": 930.0, "tone2_amp": 0.50,
        "noise_lo": 500.0, "noise_hi": 2200.0,
        "noise_amp": 0.16, "noise_attack_ms": 5.0, "noise_decay_ms": 14.0,
    },
    # 2) a drop falling into water: 900 -> 380 Hz glide + low wrap + ripples
    "sb_water_drop": {
        "desc": "water droplet, 900->380 Hz glide",
        "dur": 0.32,
        "attack_ms": 8.0,
        "decay_ms": 250.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 22,
        "f_from": 900.0, "f_to": 380.0, "glide_ms": 60.0,
        "low_hz": 120.0, "low_amp": 0.38,
        "low_attack_ms": 14.0, "low_decay_ms": 230.0,
        "splash_lo": 500.0, "splash_hi": 1600.0,
        "splash_amp": 0.09, "splash_attack_ms": 5.0, "splash_decay_ms": 22.0,
        "ripple_lo": 280.0, "ripple_hi": 1400.0, "ripple_amp": 0.07,
        "ripple_delay_ms": 18.0, "ripple_attack_ms": 12.0,
        "ripple_decay_ms": 130.0,
    },
    # 3) picking up something soft: two upward bubble sweeps, 70 ms apart
    "sb_pick_soft": {
        "desc": "soft pickup, two upward bubble sweeps",
        "dur": 0.26,
        "attack_ms": 8.0,
        "decay_ms": 150.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 33,
        "f_from": 300.0, "f_to": 700.0, "sweep_ms": 75.0,
        "note_starts": (0.0, 0.07), "note_amps": (1.00, 0.85),
        "noise_lo": 400.0, "noise_hi": 1600.0, "noise_amp": 0.10,
        "noise_attack_ms": 10.0, "noise_decay_ms": 45.0,
    },
    # 4) glass ball tapping water: two close partials, round not bright
    "sb_peg_bubble": {
        "desc": "glass ball tap under water",
        "dur": 0.16,
        "attack_ms": 7.0,
        "decay_ms": 110.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 44,
        "tone1_hz": 400.0, "tone1_to": 412.0, "tone1_amp": 1.00,
        "tone2_hz": 800.0, "tone2_to": 828.0, "tone2_amp": 0.50,
        "glide_ms": 70.0,
        "body_hz": 200.0, "body_amp": 0.12,
        "body_attack_ms": 10.0, "body_decay_ms": 140.0,
    },
    # 5) skill bloom: three soft glass partials, 40 ms apart, slight upward
    "sb_skill_bloom": {
        "desc": "skill bloom, three glass partials",
        "dur": 0.45,
        "attack_ms": 12.0,
        "decay_ms": 320.0,
        "tail_ms": 90.0,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 55,
        "note_starts": (0.0, 0.04, 0.08),
        "note_hz": (520.0, 660.0, 830.0),
        "note_amps": (1.00, 0.90, 0.80),
        "glide_ratio": 0.028, "glide_ms": 120.0,
    },
    # 6) soft hit: 180 Hz wooden body + 900 Hz contact, nothing sharp
    "sb_hit_soft": {
        "desc": "muted wooden/glass soft hit",
        "dur": 0.22,
        "attack_ms": 5.0,
        "decay_ms": 160.0,
        "tail_ms": 70.0,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 66,
        "thump_from": 200.0, "thump_to": 168.0,
        "thump_glide_ms": 45.0, "thump_amp": 1.00,
        "thump_attack_ms": 5.0, "thump_decay_ms": 170.0,
        "contact_hz": 900.0, "contact_amp": 0.26,
        "contact_attack_ms": 5.0, "contact_decay_ms": 58.0,
        "tex_lo": 150.0, "tex_hi": 1000.0, "tex_amp": 0.12,
        "tex_attack_ms": 6.0, "tex_decay_ms": 42.0,
    },
    # 7) underwater soft burst: low-passed rumble swell + 70 Hz impact
    "sb_burst_soft": {
        "desc": "underwater muffled burst",
        "dur": 0.70,
        "attack_ms": 12.0,
        "decay_ms": 600.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 77,
        "rumble_lo": 90.0, "rumble_hi": 260.0,
        "rumble_amp": 0.80, "rumble_attack_ms": 60.0,
        "rumble_decay_ms": 600.0,
        "sub_hz": 70.0, "sub_amp": 1.00,
        "sub_attack_ms": 12.0, "sub_decay_ms": 220.0,
        "mid_lo": 180.0, "mid_hi": 900.0,
        "mid_amp": 0.35, "mid_attack_ms": 35.0, "mid_decay_ms": 520.0,
    },
    # 8) three-into-one ripple: two glass partials, 60 ms apart + faint surface
    "sb_merge_soft": {
        "desc": "soft merge ripple, two glass tones",
        "dur": 0.50,
        "attack_ms": 10.0,
        "decay_ms": 420.0,
        "tail_ms": 90.0,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 88,
        "note_starts": (0.0, 0.06),
        "note_hz": (600.0, 900.0),
        "note_tos": (612.0, 924.0),
        "note_amps": (1.00, 0.85),
        "glide_ms": 150.0,
        "noise_lo": 250.0, "noise_hi": 1300.0, "noise_amp": 0.09,
        "noise_delay_ms": 10.0, "noise_attack_ms": 20.0,
        "noise_decay_ms": 350.0,
    },
    # 9) score tick: very light crystal grain, 1200 + a whisper of 2400
    "sb_score_soft": {
        "desc": "light crystal score tick",
        "dur": 0.18,
        "attack_ms": 10.0,
        "decay_ms": 130.0,
        "tail_ms": 70.0,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 99,
        "tone1_hz": 1200.0, "tone1_amp": 1.00,
        "tone2_hz": 2400.0, "tone2_amp": 0.09,
    },
    # 10) task complete: three rising water bells, restrained, long dissolve
    "sb_complete_soft": {
        "desc": "task complete, three rising water bells",
        "dur": 1.60,
        "attack_ms": 12.0,
        "decay_ms": 1400.0,
        "tail_ms": COMPLETE_TAIL_GUARD_MS,
        "peak_dbfs": COMPLETE_PEAK_DBFS,
        "seed": 110,
        "note_starts": (0.0, 0.12, 0.24),
        "note_hz": (440.0, 550.0, 660.0),
        "note_amps": (1.00, 0.95, 0.90),
        "partial_mults": (1.0, 2.0, 3.01),
        "partial_amps": (1.00, 0.14, 0.035),
        "partial_decay_ms": (1400.0, 900.0, 600.0),
        "glide_ratio": 0.015, "glide_ms": 200.0,
    },
    # 11) 点戳反应：小章鱼 —— 软糯吸盘「啵」600->220 Hz + 低柔咕哝 + 湿滑尾
    "sb_react_zhangyu": {
        "desc": "octopus reaction, soft suck-cup plop + wet tail",
        "dur": 0.82,
        "attack_ms": 9.0,
        "decay_ms": 280.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 121,
        "f_from": 600.0, "f_to": 220.0, "glide_ms": 90.0,
        "low_hz": 180.0, "low_amp": 0.45,
        "low_attack_ms": 16.0, "low_decay_ms": 260.0,
        "splash_lo": 400.0, "splash_hi": 1200.0,
        "splash_amp": 0.08, "splash_attack_ms": 6.0, "splash_decay_ms": 26.0,
        "ripple_lo": 240.0, "ripple_hi": 900.0, "ripple_amp": 0.06,
        "ripple_delay_ms": 22.0, "ripple_attack_ms": 14.0,
        "ripple_decay_ms": 180.0,
    },
    # 12) 点戳反应：螃蟹 —— 甲壳轻碰 + 螯钳短「咔」+ 沙粒薄层
    "sb_react_pangxie": {
        "desc": "crab reaction, shell tap + claw click + sand",
        "dur": 0.72,
        "attack_ms": 5.0,
        "decay_ms": 150.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 132,
        "thump_from": 260.0, "thump_to": 210.0,
        "thump_glide_ms": 40.0, "thump_amp": 1.00,
        "thump_attack_ms": 5.0, "thump_decay_ms": 150.0,
        "contact_hz": 1600.0, "contact_amp": 0.30,
        "contact_attack_ms": 4.0, "contact_decay_ms": 55.0,
        "tex_lo": 500.0, "tex_hi": 2200.0, "tex_amp": 0.15,
        "tex_attack_ms": 5.0, "tex_decay_ms": 90.0,
    },
    # 13) 点戳反应：炮弹水母 —— 低频弹拨体音 + 回弹「咚嗡」+ 刺球轻颤
    "sb_react_cannon": {
        "desc": "cannon jelly reaction, low bounce + tremor",
        "dur": 0.82,
        "attack_ms": 8.0,
        "decay_ms": 380.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 143,
        "rumble_lo": 90.0, "rumble_hi": 300.0,
        "rumble_amp": 0.70, "rumble_attack_ms": 30.0,
        "rumble_decay_ms": 380.0,
        "sub_hz": 90.0, "sub_amp": 1.00,
        "sub_attack_ms": 10.0, "sub_decay_ms": 260.0,
        "mid_lo": 600.0, "mid_hi": 900.0,
        "mid_amp": 0.22, "mid_attack_ms": 20.0, "mid_decay_ms": 340.0,
    },
    # 14) 点戳反应：皇冠水母 —— 三个上行水铃 800/1000/1250 Hz + 玻璃泛音
    "sb_react_crown": {
        "desc": "crown jelly reaction, three rising water bells",
        "dur": 0.92,
        "attack_ms": 14.0,
        "decay_ms": 520.0,
        "tail_ms": TAIL_GUARD_MS,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 154,
        "note_starts": (0.0, 0.10, 0.20),
        "note_hz": (800.0, 1000.0, 1250.0),
        "note_amps": (1.00, 0.90, 0.80),
        "partial_mults": (1.0, 3.01),
        "partial_amps": (1.00, 0.03),
        "partial_decay_ms": (520.0, 360.0),
        "glide_ratio": 0.012, "glide_ms": 160.0,
    },
    # 15) 感叹号提示音 —— 短脆水晶「叮」，极轻高泛音，不与角色反应音重叠
    "sb_ui_alert": {
        "desc": "UI alert, short crystal ding",
        "dur": 0.16,
        "attack_ms": 6.0,
        "decay_ms": 100.0,
        "tail_ms": 60.0,
        "peak_dbfs": MASTER_PEAK_DBFS,
        "seed": 165,
        "tone1_hz": 1600.0, "tone1_amp": 1.00,
        "tone2_hz": 3000.0, "tone2_amp": 0.04,
    },
}


# ---------------------------------------------------------------------------
# DSP helpers
# ---------------------------------------------------------------------------

def _nsamp(dur_s: float) -> int:
    return int(round(dur_s * SR))


def _time(n: int) -> np.ndarray:
    return np.arange(n, dtype=np.float64) / SR


def env_exp(t: np.ndarray, start_s: float, attack_ms: float,
            decay_ms: float, decay_db: float = DECAY_DB) -> np.ndarray:
    """Raised-cosine attack followed by an exponential decay.

    Time runs from the note onset, so at ``decay_ms`` the envelope is exactly
    ``decay_db`` below unity.  Before ``start_s`` the envelope is zero.
    """
    out = np.zeros_like(t, dtype=np.float64)
    u = t - start_s
    mask = u >= 0.0
    if not np.any(mask):
        return out

    uu = u[mask]
    attack_s = max(attack_ms / 1000.0, 1e-6)
    tau = (decay_ms / 1000.0) / (decay_db * math.log(10.0) / 20.0)

    rise = 0.5 - 0.5 * np.cos(math.pi * np.clip(uu / attack_s, 0.0, 1.0))
    fall = np.exp(-uu / max(tau, 1e-9))
    out[mask] = rise * fall
    return out


def _sine(n: int, freq_hz: float, phase0: float = 0.0) -> np.ndarray:
    return np.sin(TWO_PI * freq_hz * np.arange(n, dtype=np.float64) / SR + phase0)


def _sweep(n: int, f0: float, f1: float, sweep_s: float,
           phase0: float = 0.0, start_s: float = 0.0) -> np.ndarray:
    """Sine whose frequency glides smoothly from f0 to f1 over sweep_s."""
    t = np.arange(n, dtype=np.float64) / SR
    x = np.clip((t - start_s) / max(sweep_s, 1e-6), 0.0, 1.0)
    s = x * x * (3.0 - 2.0 * x)                 # smoothstep
    freq = f0 * np.power(f1 / f0, s)
    phase = TWO_PI * np.cumsum(freq) / SR + phase0
    return np.sin(phase)


def _noise(rng: np.random.Generator, n: int,
           lo: float, hi: float | None = None,
           order: int = 2, pad_s: float = 0.03) -> np.ndarray:
    """Peak-normalized white noise, band-passed (or low-passed if hi is None)."""
    pad = max(int(pad_s * SR), 8)
    x = rng.standard_normal(n + 2 * pad)
    if hi is None:
        sos = butter(order, lo / (SR / 2.0), btype="low", output="sos")
    else:
        sos = butter(order, [lo / (SR / 2.0), hi / (SR / 2.0)],
                     btype="band", output="sos")
    y = sosfilt(sos, x)[pad:pad + n]
    y = y - y.mean()
    peak = float(np.max(np.abs(y)))
    return y / peak if peak > 1e-12 else y


def _add_noise_layer(x: np.ndarray, rng: np.random.Generator,
                     start_s: float, lo: float, hi: float | None,
                     amp: float, attack_ms: float, decay_ms: float,
                     order: int = 2) -> None:
    """Add a filtered-noise layer with its own envelope (in place)."""
    n = len(x)
    t = _time(n)
    env = env_exp(t, start_s, attack_ms, decay_ms)
    x += amp * _noise(rng, n, lo, hi, order=order) * env


# ---------------------------------------------------------------------------
# Per-sound synthesis
# ---------------------------------------------------------------------------

def synth_ui_tap(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    env = env_exp(t, 0.0, p["attack_ms"], p["decay_ms"])
    x = p["tone1_amp"] * _sine(n, p["tone1_hz"]) * env
    x += p["tone2_amp"] * _sine(n, p["tone2_hz"], phase0=0.9) * env
    _add_noise_layer(x, rng, 0.0, p["noise_lo"], p["noise_hi"],
                     p["noise_amp"], p["noise_attack_ms"],
                     p["noise_decay_ms"], order=2)
    return x


def synth_water_drop(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)

    env = env_exp(t, 0.0, p["attack_ms"], p["decay_ms"])
    x = _sweep(n, p["f_from"], p["f_to"],
               p["glide_ms"] / 1000.0) * env

    low_env = env_exp(t, 0.0, p["low_attack_ms"], p["low_decay_ms"])
    x += p["low_amp"] * _sine(n, p["low_hz"], phase0=0.5) * low_env

    _add_noise_layer(x, rng, 0.0, p["splash_lo"], p["splash_hi"],
                     p["splash_amp"], p["splash_attack_ms"],
                     p["splash_decay_ms"], order=2)

    _add_noise_layer(x, rng, p["ripple_delay_ms"] / 1000.0,
                     p["ripple_lo"], p["ripple_hi"], p["ripple_amp"],
                     p["ripple_attack_ms"], p["ripple_decay_ms"], order=2)
    return x


def synth_pick_soft(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    x = np.zeros(n)

    for i, (start, amp) in enumerate(zip(p["note_starts"], p["note_amps"])):
        env = env_exp(t, start, p["attack_ms"], p["decay_ms"])
        x += amp * _sweep(n, p["f_from"], p["f_to"],
                          p["sweep_ms"] / 1000.0,
                          phase0=0.6 * i, start_s=start) * env

    for start in p["note_starts"]:
        env = env_exp(t, start, p["noise_attack_ms"], p["noise_decay_ms"])
        x += p["noise_amp"] * _noise(rng, n, p["noise_lo"],
                                     p["noise_hi"], order=2) * env
    return x


def synth_peg_bubble(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    env = env_exp(t, 0.0, p["attack_ms"], p["decay_ms"])
    x = p["tone1_amp"] * _sweep(n, p["tone1_hz"], p["tone1_to"],
                                p["glide_ms"] / 1000.0) * env
    x += p["tone2_amp"] * _sweep(n, p["tone2_hz"], p["tone2_to"],
                                 p["glide_ms"] / 1000.0, phase0=0.9) * env
    body_env = env_exp(t, 0.0, p["body_attack_ms"], p["body_decay_ms"])
    x += p["body_amp"] * _sine(n, p["body_hz"], phase0=0.3) * body_env
    return x


def synth_skill_bloom(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    x = np.zeros(n)
    for i, (start, f0, amp) in enumerate(zip(p["note_starts"],
                                             p["note_hz"],
                                             p["note_amps"])):
        env = env_exp(t, start, p["attack_ms"], p["decay_ms"])
        x += amp * _sweep(n, f0, f0 * (1.0 + p["glide_ratio"]),
                          p["glide_ms"] / 1000.0,
                          phase0=0.35 * i, start_s=start) * env
    return x


def synth_hit_soft(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)

    thump_env = env_exp(t, 0.0, p["thump_attack_ms"], p["thump_decay_ms"])
    x = p["thump_amp"] * _sweep(n, p["thump_from"], p["thump_to"],
                                p["thump_glide_ms"] / 1000.0) * thump_env

    contact_env = env_exp(t, 0.0, p["contact_attack_ms"],
                          p["contact_decay_ms"])
    x += p["contact_amp"] * _sine(n, p["contact_hz"], phase0=0.7) * contact_env

    _add_noise_layer(x, rng, 0.0, p["tex_lo"], p["tex_hi"],
                     p["tex_amp"], p["tex_attack_ms"], p["tex_decay_ms"],
                     order=2)
    return x


def synth_burst_soft(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    x = np.zeros(n)

    # Low-passed water-wrapped rumble, 60 ms swell.
    env_rumble = env_exp(t, 0.0, p["rumble_attack_ms"], p["rumble_decay_ms"])
    x += p["rumble_amp"] * _noise(rng, n, p["rumble_lo"], p["rumble_hi"],
                                  order=3) * env_rumble

    # 70 Hz impact gives the immediate (fast) onset.
    env_sub = env_exp(t, 0.0, p["sub_attack_ms"], p["sub_decay_ms"])
    x += p["sub_amp"] * _sine(n, p["sub_hz"], phase0=1.1) * env_sub

    # Soft mid "body" of the burst.
    _add_noise_layer(x, rng, 0.0, p["mid_lo"], p["mid_hi"],
                     p["mid_amp"], p["mid_attack_ms"], p["mid_decay_ms"],
                     order=2)
    return x


def synth_merge_soft(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    x = np.zeros(n)

    for i, (start, f0, f1, amp) in enumerate(zip(p["note_starts"],
                                                 p["note_hz"],
                                                 p["note_tos"],
                                                 p["note_amps"])):
        env = env_exp(t, start, p["attack_ms"], p["decay_ms"])
        x += amp * _sweep(n, f0, f1, p["glide_ms"] / 1000.0,
                          phase0=0.4 + 0.7 * i, start_s=start) * env

    _add_noise_layer(x, rng, p["noise_delay_ms"] / 1000.0,
                     p["noise_lo"], p["noise_hi"], p["noise_amp"],
                     p["noise_attack_ms"], p["noise_decay_ms"], order=2)
    return x


def synth_score_soft(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    env = env_exp(t, 0.0, p["attack_ms"], p["decay_ms"])
    x = p["tone1_amp"] * _sine(n, p["tone1_hz"], phase0=0.2) * env
    x += p["tone2_amp"] * _sine(n, p["tone2_hz"], phase0=1.3) * env
    return x


def synth_complete_soft(p: dict, rng: np.random.Generator) -> np.ndarray:
    n = _nsamp(p["dur"])
    t = _time(n)
    x = np.zeros(n)
    for i, (start, base, note_amp) in enumerate(zip(p["note_starts"],
                                                    p["note_hz"],
                                                    p["note_amps"])):
        for j, (mult, pamp, pdecay) in enumerate(zip(p["partial_mults"],
                                                     p["partial_amps"],
                                                     p["partial_decay_ms"])):
            env = env_exp(t, start, p["attack_ms"], pdecay)
            f0 = base * mult
            x += (note_amp * pamp *
                  _sweep(n, f0, f0 * (1.0 + p["glide_ratio"]),
                          p["glide_ms"] / 1000.0,
                          phase0=0.3 * (i + j) + 0.15,
                          start_s=start) * env)
    return x


SYNTHS = {
    "sb_ui_tap": synth_ui_tap,
    "sb_water_drop": synth_water_drop,
    "sb_pick_soft": synth_pick_soft,
    "sb_peg_bubble": synth_peg_bubble,
    "sb_skill_bloom": synth_skill_bloom,
    "sb_hit_soft": synth_hit_soft,
    "sb_burst_soft": synth_burst_soft,
    "sb_merge_soft": synth_merge_soft,
    "sb_score_soft": synth_score_soft,
    "sb_complete_soft": synth_complete_soft,
    "sb_react_zhangyu": synth_water_drop,
    "sb_react_pangxie": synth_hit_soft,
    "sb_react_cannon": synth_burst_soft,
    "sb_react_crown": synth_complete_soft,
    "sb_ui_alert": synth_score_soft,
}


# ---------------------------------------------------------------------------
# Common post-processing
# ---------------------------------------------------------------------------

def postprocess(sig: np.ndarray, target_dbfs: float,
                tail_ms: float = TAIL_GUARD_MS) -> np.ndarray:
    """DC blocker -> DC removal -> tail taper -> 8 ms fades -> normalize.

    The high-pass is applied first: short noise bursts carry near-DC energy,
    and simply subtracting the mean would turn that into a constant offset
    inside the tapered tail (making the "silence" audible).
    """
    x = np.asarray(sig, dtype=np.float64).copy()
    n = len(x)
    if n == 0:
        raise ValueError("empty signal")

    sos = butter(2, DC_BLOCK_HZ / (SR / 2.0), btype="high", output="sos")
    x = sosfilt(sos, x)

    # DC offset removal (now tiny, but exact).
    x -= float(np.mean(x))

    # Smooth tail guard: raised cosine from unity to zero over the final N ms.
    guard = min(int(round(tail_ms / 1000.0 * SR)), n)
    if guard > 2:
        k = np.arange(guard, dtype=np.float64) / (guard - 1)
        x[n - guard:] *= 0.5 * (1.0 + np.cos(math.pi * k))

    # 8 ms raised-cosine fade-in / fade-out.
    fade = min(int(round(FADE_MS / 1000.0 * SR)), n)
    if fade > 2:
        k = np.arange(fade, dtype=np.float64) / (fade - 1)
        w = 0.5 - 0.5 * np.cos(math.pi * k)
        x[:fade] *= w
        x[-fade:] *= w[::-1]

    peak = float(np.max(np.abs(x)))
    if not np.isfinite(peak) or peak < 1e-12:
        raise ValueError("signal has no usable amplitude")

    x *= (10.0 ** (target_dbfs / 20.0)) / peak     # peak normalize
    return x


# ---------------------------------------------------------------------------
# Measurement / report
# ---------------------------------------------------------------------------

def _db(value: float) -> float:
    return 20.0 * math.log10(max(float(value), 1e-12))


def analyze(x: np.ndarray) -> dict:
    n = len(x)
    peak = float(np.max(np.abs(x)))
    rms = float(np.sqrt(np.mean(np.square(x))))
    tail = int(round(0.05 * SR))
    tail_peak = float(np.max(np.abs(x[-tail:]))) if n >= tail else float(np.max(np.abs(x)))

    w = np.hanning(n)
    spec = np.abs(np.fft.rfft(x * w)) ** 2
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    total = float(spec.sum())
    high = float(spec[freqs >= AIR_EDGE_HZ].sum())
    air_ratio = high / total if total > 0.0 else 0.0

    return {
        "dur": n / SR,
        "peak_db": _db(peak),
        "rms_db": _db(rms),
        "tail_db": _db(tail_peak),
        "air_pct": 100.0 * air_ratio,
        "raw_peak": peak,
    }


def render_all() -> list[tuple[str, dict]]:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    results: list[tuple[str, dict]] = []

    for name, p in SOUND_SPECS.items():
        rng = np.random.default_rng(SEED + p["seed"])
        raw = SYNTHS[name](p, rng)
        x = postprocess(raw, p["peak_dbfs"], p["tail_ms"])
        path = OUT_DIR / f"{name}.wav"
        sf.write(str(path), x, SR, subtype="PCM_16")

        # Measure the actual 16-bit file, not the float buffer.
        data, sr = sf.read(str(path), dtype="float64")
        if sr != SR:
            raise RuntimeError(f"{path}: unexpected sample rate {sr}")
        if data.ndim > 1:
            data = data[:, 0]
        results.append((name, analyze(data)))

    return results


def print_report(results: list[tuple[str, dict]]) -> None:
    print("=" * 92)
    print("Deep-sea Sleep -- pure DSP SFX")
    print(f"out: {OUT_DIR}")
    print("=" * 92)
    header = (f"{'file':<22}{'dur(s)':>8}{'peak_dBFS':>12}{'rms_dBFS':>11}"
              f"{'last50ms_peak_dBFS':>21}{'>6kHz_%':>10}")
    print(header)
    print("-" * 92)
    for name, m in results:
        print(f"{name + '.wav':<22}{m['dur']:>8.3f}{m['peak_db']:>12.2f}"
              f"{m['rms_db']:>11.2f}{m['tail_db']:>21.2f}"
              f"{m['air_pct']:>10.4f}")
    print("-" * 92)

    hot = [n for n, m in results if m["peak_db"] > MAX_FILE_DBFS]
    loud_tails = [n for n, m in results if m["tail_db"] > TAIL_SILENCE_DBFS]
    hissy = [n for n, m in results if m["air_pct"] > 100.0 * HISS_LIMIT]

    if hot:
        print(f"[FAIL] peak above {MAX_FILE_DBFS:.0f} dBFS: {', '.join(hot)}")
    else:
        print(f"[OK] no file exceeds {MAX_FILE_DBFS:.0f} dBFS "
              f"(max {max(m['peak_db'] for _, m in results):.2f} dBFS)")

    if loud_tails:
        print(f"[FAIL] final 50 ms not silent (>{TAIL_SILENCE_DBFS:.0f} dBFS): "
              f"{', '.join(loud_tails)}")
    else:
        print(f"[OK] every final 50 ms is silent "
              f"(max {max(m['tail_db'] for _, m in results):.2f} dBFS)")

    if hissy:
        print(f"[FAIL] >6 kHz energy above {100.0 * HISS_LIMIT:.1f} %: "
              f"{', '.join(hissy)}")
    else:
        print(f"[OK] >6 kHz energy at most "
              f"{max(m['air_pct'] for _, m in results):.4f} %")

    if hot or loud_tails or hissy:
        sys.exit(1)


def main() -> None:
    results = render_all()
    print_report(results)


if __name__ == "__main__":
    main()
