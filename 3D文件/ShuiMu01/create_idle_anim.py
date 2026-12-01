# -*- coding: utf-8 -*-
"""
ShuiMu01 Jellyfish Idle Animation Generator
Creates a smooth 120-frame looping idle animation.
"""
import maya.standalone
maya.standalone.initialize()
import maya.cmds as cmds
import math

# ---- Configuration ----
INPUT_FILE = r"I:\NewWork2026\SleepBug\3D文件\ShuiMu01\ShuiMu01_Test.mb"
OUTPUT_MB = r"I:\NewWork2026\SleepBug\3D文件\ShuiMu01\ShuiMu01_Idle_New.mb"
OUTPUT_FBX = r"I:\NewWork2026\SleepBug\3D文件\ShuiMu01\ShuiMu01_Idle_New.fbx"
NS = "ShuiMu01:"
START_FRAME = 0
END_FRAME = 120
KEY_STEP = 5  # key every N frames

# ---- Open file ----
cmds.file(INPUT_FILE, o=True, f=True)

# ---- Delete existing animation ----
old_anims = cmds.ls(type="animCurve")
if old_anims:
    cmds.delete(old_anims)
print("Deleted %d old anim curves" % len(old_anims))

# ---- Set time range ----
cmds.playbackOptions(min=START_FRAME, max=END_FRAME, ast=START_FRAME, aet=END_FRAME)
cmds.currentTime(START_FRAME)

# ---- Base rotations from rest pose (frame 0) ----
base_rot = {}
for i in range(1, 17):
    ctrl = NS + "nurbsCircle%d" % i
    r = cmds.getAttr(ctrl + ".rotate")[0]
    base_rot[i] = (r[0], r[1], r[2])

# ---- Helper: set keyframe with sine offset ----
def key_sine(ctrl, attr, base_val, amplitude, freq, phase, frame):
    """Set a key at `frame` with value = base_val + amplitude * sin(2*pi*freq*frame/END_FRAME + phase)"""
    t = 2.0 * math.pi * freq * frame / END_FRAME + phase
    val = base_val + amplitude * math.sin(t)
    cmds.setKeyframe(ctrl, at=attr, v=val, t=frame)

def key_sine_2d(ctrl, attr_x, attr_y, base_x, base_y, amp_x, amp_y, freq, phase, frame):
    key_sine(ctrl, attr_x, base_x, amp_x, freq, phase, frame)
    key_sine(ctrl, attr_y, base_y, amp_y, freq, phase, frame)

# ---- Animate Root (nurbsCircle1 -> joint19, the bell) ----
root = NS + "nurbsCircle1"
for f in range(START_FRAME, END_FRAME + 1, KEY_STEP):
    # Vertical bobbing
    key_sine(root, "translateY", 0.0, 1.8, 1.0, 0.0, f)
    # Slow rotation sway (on top of base 15.28)
    key_sine(root, "rotateY", base_rot[1][1], 8.0, 1.0, math.pi/4, f)
    # Subtle rotateX/Z for organic feel
    key_sine(root, "rotateX", base_rot[1][0], 2.0, 1.0, math.pi/3, f)
    key_sine(root, "rotateZ", base_rot[1][2], 2.0, 1.0, math.pi/2, f)
    # Bell pulsing: Y compresses while X/Z expands (breathing)
    t_pulse = 2.0 * math.pi * 1.0 * f / END_FRAME
    sy = 1.0 + 0.04 * math.sin(t_pulse)
    sxz = 1.0 - 0.025 * math.sin(t_pulse)
    cmds.setKeyframe(root, at="scaleX", v=sxz, t=f)
    cmds.setKeyframe(root, at="scaleY", v=sy, t=f)
    cmds.setKeyframe(root, at="scaleZ", v=sxz, t=f)

print("Root animation done")

# ---- Tentacle chain definitions ----
# Each chain: (controller_indices, base_phase, direction_vector)
# direction is the dominant sway axis in local space
chains = [
    # Chain 1: joint1(11) -> joint2(12) -> joint3(13)
    {"ctrls": [11, 12, 13], "phase": 0.0,          "amp_mult": 1.0},
    # Chain 2: joint5(8) -> joint6(9) -> joint8(10)
    {"ctrls": [8, 9, 10],   "phase": math.pi*0.5,  "amp_mult": 0.9},
    # Chain 3: joint9(5) -> joint10(6) -> joint12(7)
    {"ctrls": [5, 6, 7],    "phase": math.pi*1.0,  "amp_mult": 1.1},
    # Chain 4: joint13(14) -> joint14(15) -> joint16(16)
    {"ctrls": [14, 15, 16], "phase": math.pi*1.5,  "amp_mult": 0.85},
]

# Single tentacles
singles = [
    {"ctrl": 3, "phase": math.pi*0.25},  # joint17
    {"ctrl": 4, "phase": math.pi*1.25},  # joint18
]

# ---- Animate tentacle chains with follow-through ----
for chain in chains:
    ctrls = chain["ctrls"]
    base_phase = chain["phase"]
    amp_mult = chain["amp_mult"]
    
    for idx, ci in enumerate(ctrls):
        ctrl = NS + "nurbsCircle%d" % ci
        br = base_rot[ci]
        # Phase delay along chain for follow-through (later joints lag)
        follow_delay = idx * 0.35
        # Amplitude decreases slightly along chain (tips move less in rotation, but follow through)
        chain_amp = 5.0 * amp_mult * (1.0 - idx * 0.1)
        
        for f in range(START_FRAME, END_FRAME + 1, KEY_STEP):
            # Sway in rotateX and rotateZ (perpendicular to the hanging direction)
            key_sine(ctrl, "rotateX", br[0], chain_amp, 1.0, base_phase + follow_delay, f)
            key_sine(ctrl, "rotateZ", br[2], chain_amp * 0.7, 1.0, base_phase + follow_delay + math.pi/3, f)
            # Subtle rotateY variation
            key_sine(ctrl, "rotateY", br[1], 1.5, 1.0, base_phase + follow_delay + math.pi/2, f)

print("Tentacle chains animation done")

# ---- Animate single tentacles ----
for s in singles:
    ci = s["ctrl"]
    ctrl = NS + "nurbsCircle%d" % ci
    br = base_rot[ci]
    phase = s["phase"]
    
    for f in range(START_FRAME, END_FRAME + 1, KEY_STEP):
        key_sine(ctrl, "rotateX", br[0], 6.0, 1.0, phase, f)
        key_sine(ctrl, "rotateZ", br[2], 4.0, 1.0, phase + math.pi/3, f)
        key_sine(ctrl, "rotateY", br[1], 2.0, 1.0, phase + math.pi/2, f)

print("Single tentacles animation done")

# ---- nurbsCircle2 is unused, keep it static but key visibility ----
ctrl2 = NS + "nurbsCircle2"
cmds.setKeyframe(ctrl2, at="visibility", v=1, t=START_FRAME)

# ---- Set all tangents to smooth (spline) for organic motion ----
all_anims = cmds.ls(type="animCurve")
for ac in all_anims:
    cmds.keyTangent(ac, itt="spline", ott="spline")

# ---- Ensure loop: set first and last key tangents for seamless loop ----
for ac in all_anims:
    num_keys = cmds.keyframe(ac, q=True, kc=True)
    if num_keys and num_keys > 1:
        # Set first key out tangent and last key in tangent to "flat" style for smooth loop
        cmds.keyTangent(ac, index=(0,0), itt="flat", ott="spline")
        cmds.keyTangent(ac, index=(num_keys-1, num_keys-1), itt="spline", ott="flat")

print("Total anim curves: %d" % len(all_anims))

# ---- Save as MB ----
cmds.file(rename=OUTPUT_MB)
cmds.file(save=True, type="mayaBinary")
print("Saved MB: %s" % OUTPUT_MB)

# ---- Export FBX ----
# Load FBX plugin
if not cmds.pluginInfo("fbxmaya", q=True, loaded=True):
    cmds.loadPlugin("fbxmaya")

# Select all objects for export
cmds.select(all=True, hierarchy=True)
cmds.FBXExport("-f", OUTPUT_FBX, "-s", True)
print("Saved FBX: %s" % OUTPUT_FBX)

print("\n=== DONE ===")
print("Idle animation: %d frames (%.1f sec at 24fps, %.1f sec at 30fps)" % (
    END_FRAME - START_FRAME, (END_FRAME - START_FRAME)/24.0, (END_FRAME - START_FRAME)/30.0))
