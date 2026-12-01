# -*- coding: utf-8 -*-
"""
ShuiMu01 - Regenerate Charge & Dash with adjusted effects
Charge: four tentacles flick OUTWARD (each in its own direction) + up
Dash:   quick downward slam + stretch deformation + gentle rotation
Idle is unchanged; boundaries must still match:
  Charge f0 = Idle f0,  Dash f0 = Charge f29,  Dash f59 = Idle f0
"""
import maya.standalone
maya.standalone.initialize()
import maya.cmds as cmds
import math

INPUT_FILE = r"I:\NewWork2026\SleepBug\3D文件\ShuiMu01\ShuiMu01_Test.mb"
OUT_DIR = r"I:\NewWork2026\SleepBug\3D文件\ShuiMu01"
NS = "ShuiMu01:"
IDLE_END = 90
CHARGE_END = 29
DASH_END = 59

# ---- Open base & get base rotations ----
cmds.file(INPUT_FILE, o=True, f=True)
base_rot = {}
for i in range(1, 17):
    ctrl = NS + "nurbsCircle%d" % i
    r = cmds.getAttr(ctrl + ".rotate")[0]
    base_rot[i] = (r[0], r[1], r[2])

# ============================================================
# IDLE START POSE (same as before — used for boundary matching)
# ============================================================
def idle_pose(f):
    P = 2.0 * math.pi * f / IDLE_END
    pose = {}
    pose[1] = {
        't': (0.0, 1.5 * math.sin(P), 0.0),
        'r': (2.0 * math.sin(P + math.pi/3),
              base_rot[1][1] + 8.0 * math.sin(P + math.pi/4),
              2.0 * math.sin(P + math.pi/2)),
        's': (1.0 - 0.03*math.sin(P), 1.0 + 0.05*math.sin(P), 1.0 - 0.03*math.sin(P)),
    }
    chains = [
        ([11,12,13], 0.0, 1.0),
        ([8,9,10],   math.pi*0.5, 0.9),
        ([5,6,7],    math.pi*1.0, 1.1),
        ([14,15,16], math.pi*1.5, 0.85),
    ]
    for ctrls, bp, am in chains:
        for idx, ci in enumerate(ctrls):
            delay = idx*0.4; amp = 4.5*am*(1.0-idx*0.12); br = base_rot[ci]
            pose[ci] = {'t':(0,0,0),
                'r':(br[0]+amp*math.sin(P+bp+delay),
                     br[1]+1.5*math.sin(P+bp+delay+math.pi/2),
                     br[2]+amp*0.7*math.sin(P+bp+delay+math.pi/3)),
                's':(1,1,1)}
    pose[3] = {'t':(0,0,0),'r':(base_rot[3][0]+5*math.sin(P+math.pi*0.25),base_rot[3][1]+2*math.sin(P+math.pi*0.25+math.pi/2),base_rot[3][2]+3.5*math.sin(P+math.pi*0.25+math.pi/3)),'s':(1,1,1)}
    pose[4] = {'t':(0,0,0),'r':(base_rot[4][0]+5*math.sin(P+math.pi*1.25),base_rot[4][1]+2*math.sin(P+math.pi*1.25+math.pi/2),base_rot[4][2]+3.5*math.sin(P+math.pi*1.25+math.pi/3)),'s':(1,1,1)}
    pose[2] = {'t':(0,0,0),'r':base_rot[2],'s':(1,1,1)}
    return pose

IDLE_START_POSE = idle_pose(0)

# ============================================================
# PER-CHAIN OUTWARD FLICK DIRECTIONS (deltaX, deltaZ)
# Each chain flicks away from center + upward
# ============================================================
# chain_idx: (controllers, outward_deltaX, outward_deltaZ, amp_mult)
CHAIN_DEFS = [
    {"ctrls": [11, 12, 13], "outX": +22, "outZ": -28, "mult": 1.0},   # chain1: -X/+Z side
    {"ctrls": [8, 9, 10],   "outX": +22, "outZ": +24, "mult": 0.9},   # chain2: -X/-Z side
    {"ctrls": [5, 6, 7],    "outX": +26, "outZ": -20, "mult": 1.1},   # chain3: +X/-Z side
    {"ctrls": [14, 15, 16], "outX": +26, "outZ": +26, "mult": 0.85},  # chain4: +X/+Z side
]
# Follow-through: tips curl more
CURL_MULT = [1.0, 1.35, 1.75]

# ============================================================
# CHARGE END POSE — outward flick + compressed body + gentle turn
# ============================================================
def charge_end_pose():
    pose = {}
    # Root: compressed down, squashed bell, gentle turn
    pose[1] = {
        't': (0.0, -3.5, 0.0),
        'r': (base_rot[1][0] + 4.0,
              IDLE_START_POSE[1]['r'][1] + 8.0,   # gentle turn from idle start
              base_rot[1][2] - 3.0),
        's': (1.10, 0.85, 1.10),  # more squash
    }
    # Four chains: outward flick
    for ch in CHAIN_DEFS:
        for idx, ci in enumerate(ch["ctrls"]):
            br = base_rot[ci]
            m = CURL_MULT[idx] * ch["mult"]
            pose[ci] = {
                't': (0,0,0),
                'r': (br[0] + ch["outX"] * m,
                      br[1] + 4.0 * m,
                      br[2] + ch["outZ"] * m),
                's': (1, 1, 1),
            }
    # Single tentacles also curl up/out
    pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]+30, base_rot[3][1]+4, base_rot[3][2]+15), 's':(1,1,1)}
    pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]+30, base_rot[4][1]+4, base_rot[4][2]-15), 's':(1,1,1)}
    pose[2] = {'t':(0,0,0), 'r':base_rot[2], 's':(1,1,1)}
    return pose

CHARGE_END_POSE = charge_end_pose()

# ============================================================
# DASH BURST POSE — downward slam + stretch + rotation
# ============================================================
def dash_burst_pose():
    pose = {}
    # Root: shot up, stretched, rotated opposite direction
    pose[1] = {
        't': (0.0, 11.0, 0.0),
        'r': (base_rot[1][0] - 3.0,
              IDLE_START_POSE[1]['r'][1] - 10.0,  # turn opposite way
              base_rot[1][2] + 2.0),
        's': (0.85, 1.25, 0.85),  # strong stretch
    }
    # Four chains: slammed downward/backward, stretched
    for ch in CHAIN_DEFS:
        for idx, ci in enumerate(ch["ctrls"]):
            br = base_rot[ci]
            m = CURL_MULT[idx] * ch["mult"]
            # Downward slam: opposite of charge (negative outX, opposite outZ)
            slam_x = -32 * m
            slam_z = -ch["outZ"] * 0.5 * m  # pull inward
            pose[ci] = {
                't': (0,0,0),
                'r': (br[0] + slam_x,
                      br[1] - 3.0 * m,
                      br[2] + slam_z),
                's': (0.90, 1.18, 0.90),  # tentacle stretch
            }
    # Single tentacles slammed down
    pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]-35, base_rot[3][1]-3, base_rot[3][2]-12), 's':(0.90,1.18,0.90)}
    pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]-35, base_rot[4][1]-3, base_rot[4][2]+12), 's':(0.90,1.18,0.90)}
    pose[2] = {'t':(0,0,0), 'r':base_rot[2], 's':(1,1,1)}
    return pose

DASH_BURST_POSE = dash_burst_pose()

# ============================================================
# HELPERS
# ============================================================
def apply_pose(pose, frame, tin="spline", tout="spline"):
    for ci in range(1, 17):
        ctrl = NS + "nurbsCircle%d" % ci
        p = pose[ci]
        for a, v in [("translateX",p['t'][0]),("translateY",p['t'][1]),("translateZ",p['t'][2]),
                      ("rotateX",p['r'][0]),("rotateY",p['r'][1]),("rotateZ",p['r'][2]),
                      ("scaleX",p['s'][0]),("scaleY",p['s'][1]),("scaleZ",p['s'][2])]:
            cmds.setKeyframe(ctrl, at=a, v=v, t=frame, itt=tin, ott=tout)

def lerp_pose(a, b, t):
    r = {}
    for ci in range(1,17):
        r[ci] = {k: tuple(a[ci][k][j]+(b[ci][k][j]-a[ci][k][j])*t for j in range(3)) for k in ['t','r','s']}
    return r

def ease_in(t): return t*t
def ease_out(t): return 1-(1-t)*(1-t)
def ease_in_out(t): return t*t*(3-2*t)

def clear_anim():
    old = cmds.ls(type="animCurve")
    if old: cmds.delete(old)

def smooth_tangents():
    for ac in cmds.ls(type="animCurve"):
        cmds.keyTangent(ac, itt="spline", ott="spline")

# ============================================================
# 1. CHARGE (30 frames) — outward flick build-up
# ============================================================
print("=== Generating Charge (outward flick) ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=CHARGE_END, ast=0, aet=CHARGE_END)
cmds.currentTime(0)

# frame 0: idle start
apply_pose(IDLE_START_POSE, 0, tin="flat", tout="spline")
# frame 3: slight anticipation (tiny relax outward)
antic = lerp_pose(IDLE_START_POSE, CHARGE_END_POSE, -0.06)
apply_pose(antic, 3)
# main build-up ease-in
for f in range(5, CHARGE_END+1, 5):
    t = ease_in(float(f-3)/(CHARGE_END-3))
    apply_pose(lerp_pose(IDLE_START_POSE, CHARGE_END_POSE, t), f)
# exact end
apply_pose(CHARGE_END_POSE, CHARGE_END, tin="spline", tout="flat")
smooth_tangents()

charge_mb = OUT_DIR + r"\ShuiMu01_Charge.mb"
charge_fbx = OUT_DIR + r"\ShuiMu01_Charge.fbx"
cmds.file(rename=charge_mb); cmds.file(save=True, type="mayaBinary")
print("Saved: " + charge_mb)

# ============================================================
# 2. DASH (60 frames) — downward slam + stretch + rotation
# ============================================================
print("=== Generating Dash (downward slam + stretch + rotation) ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=DASH_END, ast=0, aet=DASH_END)
cmds.currentTime(0)

BURST_FRAME = 14
GLIDE_END = 36

# frame 0: charge end
apply_pose(CHARGE_END_POSE, 0, tin="flat", tout="spline")

# Explosive burst (ease-out = fast start)
for f in range(3, BURST_FRAME+1, 3):
    t = ease_out(float(f)/BURST_FRAME)
    apply_pose(lerp_pose(CHARGE_END_POSE, DASH_BURST_POSE, t), f)
apply_pose(DASH_BURST_POSE, BURST_FRAME)

# Glide phase: hold stretch + height, gentle rotation wobble, slowly decay
for f in range(BURST_FRAME+4, GLIDE_END+1, 4):
    t = float(f-BURST_FRAME)/(GLIDE_END-BURST_FRAME)
    gp = lerp_pose(DASH_BURST_POSE, IDLE_START_POSE, t*0.35)
    # keep height up, add gentle rotation wobble
    wobble = math.sin(t * math.pi * 2) * 3.0
    gp[1]['t'] = (0, 11.0 - 3.0*t, 0)
    gp[1]['r'] = (gp[1]['r'][0], gp[1]['r'][1] + wobble, gp[1]['r'][2])
    # tentacles start recovering from stretch
    tent_scale_y = 1.18 - 0.12*t
    for ch in CHAIN_DEFS:
        for ci in ch["ctrls"]:
            gp[ci]['s'] = (0.90+0.04*t, tent_scale_y, 0.90+0.04*t)
    gp[3]['s'] = (0.90+0.04*t, tent_scale_y, 0.90+0.04*t)
    gp[4]['s'] = (0.90+0.04*t, tent_scale_y, 0.90+0.04*t)
    apply_pose(gp, f)

# Settle back to idle start (ease-in-out)
settle_start = lerp_pose(DASH_BURST_POSE, IDLE_START_POSE, 0.35)
settle_start[1]['t'] = (0, 8.0, 0)
for f in range(GLIDE_END+3, DASH_END+1, 3):
    t = ease_in_out(float(f-GLIDE_END)/(DASH_END-GLIDE_END))
    apply_pose(lerp_pose(settle_start, IDLE_START_POSE, t), f)
# exact end = idle start
apply_pose(IDLE_START_POSE, DASH_END, tin="spline", tout="flat")
smooth_tangents()

dash_mb = OUT_DIR + r"\ShuiMu01_Dash.mb"
dash_fbx = OUT_DIR + r"\ShuiMu01_Dash.fbx"
cmds.file(rename=dash_mb); cmds.file(save=True, type="mayaBinary")
print("Saved: " + dash_mb)

# ============================================================
# EXPORT FBX
# ============================================================
print("=== Exporting FBX ===")
if not cmds.pluginInfo("fbxmaya", q=True, loaded=True):
    cmds.loadPlugin("fbxmaya")
for mb, fbx in [(charge_mb, charge_fbx), (dash_mb, dash_fbx)]:
    cmds.file(mb, o=True, f=True)
    cmds.select(all=True, hierarchy=True)
    cmds.FBXExport("-f", fbx, "-s", True)
    print("Exported: " + fbx)

# ============================================================
# VERIFICATION
# ============================================================
print("=== VERIFICATION ===")
idle_mb = OUT_DIR + r"\ShuiMu01_Idle.mb"

def get_pose(mb_path, frame):
    cmds.file(mb_path, o=True, f=True); cmds.currentTime(frame)
    pose = {}
    for ci in range(1,17):
        ctrl = NS+"nurbsCircle%d"%ci
        pose[ci] = {'t':tuple(cmds.getAttr(ctrl+".translate")[0]),
                     'r':tuple(cmds.getAttr(ctrl+".rotate")[0]),
                     's':tuple(cmds.getAttr(ctrl+".scale")[0])}
    return pose

def max_diff(a, b):
    md = 0
    for ci in range(1,17):
        for k in ['t','r','s']:
            for j in range(3):
                md = max(md, abs(a[ci][k][j]-b[ci][k][j]))
    return md

p_idle0 = get_pose(idle_mb, 0)
p_charge0 = get_pose(charge_mb, 0)
p_charge_end = get_pose(charge_mb, CHARGE_END)
p_dash0 = get_pose(dash_mb, 0)
p_dash_end = get_pose(dash_mb, DASH_END)

print("Charge f0 == Idle f0:  diff=%.4f %s" % (max_diff(p_charge0, p_idle0), "PASS" if max_diff(p_charge0,p_idle0)<0.05 else "FAIL"))
print("Dash f0 == Charge f29: diff=%.4f %s" % (max_diff(p_dash0, p_charge_end), "PASS" if max_diff(p_dash0,p_charge_end)<0.05 else "FAIL"))
print("Dash f59 == Idle f0:   diff=%.4f %s" % (max_diff(p_dash_end, p_idle0), "PASS" if max_diff(p_dash_end,p_idle0)<0.05 else "FAIL"))

# Print charge end pose sample for visual reference
print("\nCharge end pose (root + chain tips):")
print("  root: T=(%.1f,%.1f,%.1f) R=(%.1f,%.1f,%.1f) S=(%.2f,%.2f,%.2f)" % (
    p_charge_end[1]['t'][0],p_charge_end[1]['t'][1],p_charge_end[1]['t'][2],
    p_charge_end[1]['r'][0],p_charge_end[1]['r'][1],p_charge_end[1]['r'][2],
    p_charge_end[1]['s'][0],p_charge_end[1]['s'][1],p_charge_end[1]['s'][2]))
for ci in [13, 10, 7, 16]:
    print("  ctrl%d: R=(%.1f,%.1f,%.1f)" % (ci, p_charge_end[ci]['r'][0],p_charge_end[ci]['r'][1],p_charge_end[ci]['r'][2]))

print("\nDash burst pose (root + chain tips):")
p_burst = get_pose(dash_mb, BURST_FRAME)
print("  root: T=(%.1f,%.1f,%.1f) R=(%.1f,%.1f,%.1f) S=(%.2f,%.2f,%.2f)" % (
    p_burst[1]['t'][0],p_burst[1]['t'][1],p_burst[1]['t'][2],
    p_burst[1]['r'][0],p_burst[1]['r'][1],p_burst[1]['r'][2],
    p_burst[1]['s'][0],p_burst[1]['s'][1],p_burst[1]['s'][2]))
for ci in [13, 10, 7, 16]:
    print("  ctrl%d: R=(%.1f,%.1f,%.1f) S=(%.2f,%.2f,%.2f)" % (ci,
        p_burst[ci]['r'][0],p_burst[ci]['r'][1],p_burst[ci]['r'][2],
        p_burst[ci]['s'][0],p_burst[ci]['s'][1],p_burst[ci]['s'][2]))

print("\n=== DONE ===")
