# -*- coding: utf-8 -*-
"""
ShuiMu01 - Charge & Dash v3 (squid-style, side-view consistent)
Camera persp1: side view looking along +X. Visible plane = Y(up/down) + Z(left/right).
Primary curl axis = rotateX (rotates in Y-Z plane, visible from side).

Charge: ALL 4 tentacles curl UP consistently (rotateX+), wrap around body (small rotateZ+).
Dash:   ALL 4 tentacles slam DOWN consistently (rotateX-), trail behind, stretch deformation.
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

cmds.file(INPUT_FILE, o=True, f=True)
base_rot = {}
for i in range(1, 17):
    ctrl = NS + "nurbsCircle%d" % i
    r = cmds.getAttr(ctrl + ".rotate")[0]
    base_rot[i] = (r[0], r[1], r[2])

# ============================================================
# IDLE START POSE (for boundary matching only)
# ============================================================
def idle_pose(f):
    P = 2.0 * math.pi * f / IDLE_END
    pose = {}
    pose[1] = {
        't': (0.0, 1.5*math.sin(P), 0.0),
        'r': (2.0*math.sin(P+math.pi/3), base_rot[1][1]+8.0*math.sin(P+math.pi/4), 2.0*math.sin(P+math.pi/2)),
        's': (1.0-0.03*math.sin(P), 1.0+0.05*math.sin(P), 1.0-0.03*math.sin(P)),
    }
    chains = [([11,12,13],0,1.0),([8,9,10],math.pi*0.5,0.9),([5,6,7],math.pi,1.1),([14,15,16],math.pi*1.5,0.85)]
    for ctrls,bp,am in chains:
        for idx,ci in enumerate(ctrls):
            delay=idx*0.4; amp=4.5*am*(1-idx*0.12); br=base_rot[ci]
            pose[ci]={'t':(0,0,0),'r':(br[0]+amp*math.sin(P+bp+delay),br[1]+1.5*math.sin(P+bp+delay+math.pi/2),br[2]+amp*0.7*math.sin(P+bp+delay+math.pi/3)),'s':(1,1,1)}
    pose[3]={'t':(0,0,0),'r':(base_rot[3][0]+5*math.sin(P+math.pi*0.25),base_rot[3][1]+2*math.sin(P+math.pi*0.25+math.pi/2),base_rot[3][2]+3.5*math.sin(P+math.pi*0.25+math.pi/3)),'s':(1,1,1)}
    pose[4]={'t':(0,0,0),'r':(base_rot[4][0]+5*math.sin(P+math.pi*1.25),base_rot[4][1]+2*math.sin(P+math.pi*1.25+math.pi/2),base_rot[4][2]+3.5*math.sin(P+math.pi*1.25+math.pi/3)),'s':(1,1,1)}
    pose[2]={'t':(0,0,0),'r':base_rot[2],'s':(1,1,1)}
    return pose

IDLE_START_POSE = idle_pose(0)

# ============================================================
# CHAIN DEFS — all use SAME rotateX direction, slight amplitude variation
# ============================================================
# (controllers, amplitude_multiplier)
CHAIN_DEFS = [
    {"ctrls": [11, 12, 13], "mult": 1.00},  # chain 1
    {"ctrls": [8, 9, 10],   "mult": 0.92},  # chain 2
    {"ctrls": [5, 6, 7],    "mult": 1.08},  # chain 3
    {"ctrls": [14, 15, 16], "mult": 0.95},  # chain 4
]
# Follow-through: tips curl more
CURL_MULT = [1.0, 1.35, 1.75]

# ============================================================
# CHARGE END POSE — squid-style: all tentacles curl UP + wrap
# ============================================================
def charge_end_pose():
    pose = {}
    # Root: compressed down, squashed bell, gentle turn
    pose[1] = {
        't': (0.0, -3.0, 0.0),
        'r': (base_rot[1][0] + 3.0,
              IDLE_START_POSE[1]['r'][1] + 6.0,
              base_rot[1][2] - 2.0),
        's': (1.08, 0.87, 1.08),
    }
    # All 4 chains: curl UP (rotateX+), wrap slightly (rotateZ+ small uniform)
    for ch in CHAIN_DEFS:
        for idx, ci in enumerate(ch["ctrls"]):
            br = base_rot[ci]
            m = CURL_MULT[idx] * ch["mult"]
            pose[ci] = {
                't': (0,0,0),
                'r': (br[0] + 30.0 * m,       # ALL curl up (positive rotateX)
                      br[1] + 3.0 * m,
                      br[2] + 8.0 * m),        # ALL wrap same direction (small uniform rotateZ)
                's': (1, 1, 1),
            }
    # Single tentacles also curl up
    pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]+32, base_rot[3][1]+3, base_rot[3][2]+9), 's':(1,1,1)}
    pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]+32, base_rot[4][1]+3, base_rot[4][2]+9), 's':(1,1,1)}
    pose[2] = {'t':(0,0,0), 'r':base_rot[2], 's':(1,1,1)}
    return pose

CHARGE_END_POSE = charge_end_pose()

# ============================================================
# DASH BURST POSE — squid-style: all tentacles slam DOWN + trail + stretch
# ============================================================
def dash_burst_pose():
    pose = {}
    # Root: shot up, stretched, rotated opposite
    pose[1] = {
        't': (0.0, 12.0, 0.0),
        'r': (base_rot[1][0] - 2.0,
              IDLE_START_POSE[1]['r'][1] - 8.0,
              base_rot[1][2] + 1.5),
        's': (0.86, 1.22, 0.86),
    }
    # All 4 chains: slam DOWN (rotateX-), trail (rotateZ- small uniform), stretch
    for ch in CHAIN_DEFS:
        for idx, ci in enumerate(ch["ctrls"]):
            br = base_rot[ci]
            m = CURL_MULT[idx] * ch["mult"]
            pose[ci] = {
                't': (0,0,0),
                'r': (br[0] - 38.0 * m,       # ALL slam down (negative rotateX)
                      br[1] - 2.0 * m,
                      br[2] - 6.0 * m),        # ALL trail same direction
                's': (0.91, 1.16, 0.91),       # tentacle stretch
            }
    # Single tentacles slam down + stretch
    pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]-40, base_rot[3][1]-2, base_rot[3][2]-7), 's':(0.91,1.16,0.91)}
    pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]-40, base_rot[4][1]-2, base_rot[4][2]-7), 's':(0.91,1.16,0.91)}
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
# 1. CHARGE (30 frames) — squid curl-up
# ============================================================
print("=== Charge: squid-style upward curl ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=CHARGE_END, ast=0, aet=CHARGE_END)
cmds.currentTime(0)

apply_pose(IDLE_START_POSE, 0, tin="flat", tout="spline")
# anticipation: tiny relax
antic = lerp_pose(IDLE_START_POSE, CHARGE_END_POSE, -0.05)
apply_pose(antic, 3)
# build-up ease-in
for f in range(5, CHARGE_END+1, 5):
    t = ease_in(float(f-3)/(CHARGE_END-3))
    apply_pose(lerp_pose(IDLE_START_POSE, CHARGE_END_POSE, t), f)
apply_pose(CHARGE_END_POSE, CHARGE_END, tin="spline", tout="flat")
smooth_tangents()

charge_mb = OUT_DIR + r"\ShuiMu01_Charge.mb"
charge_fbx = OUT_DIR + r"\ShuiMu01_Charge.fbx"
cmds.file(rename=charge_mb); cmds.file(save=True, type="mayaBinary")
print("Saved: " + charge_mb)

# ============================================================
# 2. DASH (60 frames) — squid downward slam + stretch + rotation
# ============================================================
print("=== Dash: squid-style downward slam + stretch ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=DASH_END, ast=0, aet=DASH_END)
cmds.currentTime(0)

BURST_FRAME = 14
GLIDE_END = 38

apply_pose(CHARGE_END_POSE, 0, tin="flat", tout="spline")
# explosive burst (ease-out)
for f in range(3, BURST_FRAME+1, 3):
    t = ease_out(float(f)/BURST_FRAME)
    apply_pose(lerp_pose(CHARGE_END_POSE, DASH_BURST_POSE, t), f)
apply_pose(DASH_BURST_POSE, BURST_FRAME)

# glide: hold height + stretch, gentle rotation wobble, slowly recover tentacles
for f in range(BURST_FRAME+4, GLIDE_END+1, 4):
    t = float(f-BURST_FRAME)/(GLIDE_END-BURST_FRAME)
    gp = lerp_pose(DASH_BURST_POSE, IDLE_START_POSE, t*0.3)
    gp[1]['t'] = (0, 12.0 - 4.0*t, 0)
    # gentle rotation wobble during glide
    wobble = math.sin(t * math.pi * 1.5) * 4.0
    gp[1]['r'] = (gp[1]['r'][0], gp[1]['r'][1] + wobble, gp[1]['r'][2])
    # tentacles recover stretch gradually
    sy = 1.16 - 0.11*t
    sxz = 0.91 + 0.03*t
    for ch in CHAIN_DEFS:
        for ci in ch["ctrls"]:
            gp[ci]['s'] = (sxz, sy, sxz)
    gp[3]['s'] = (sxz, sy, sxz)
    gp[4]['s'] = (sxz, sy, sxz)
    apply_pose(gp, f)

# settle back to idle
settle_start = lerp_pose(DASH_BURST_POSE, IDLE_START_POSE, 0.3)
settle_start[1]['t'] = (0, 8.0, 0)
for f in range(GLIDE_END+3, DASH_END+1, 3):
    t = ease_in_out(float(f-GLIDE_END)/(DASH_END-GLIDE_END))
    apply_pose(lerp_pose(settle_start, IDLE_START_POSE, t), f)
apply_pose(IDLE_START_POSE, DASH_END, tin="spline", tout="flat")
smooth_tangents()

dash_mb = OUT_DIR + r"\ShuiMu01_Dash.mb"
dash_fbx = OUT_DIR + r"\ShuiMu01_Dash.fbx"
cmds.file(rename=dash_mb); cmds.file(save=True, type="mayaBinary")
print("Saved: " + dash_mb)

# ============================================================
# EXPORT FBX
# ============================================================
print("=== Export FBX ===")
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

print("Charge f0 == Idle f0:  diff=%.4f %s" % (max_diff(p_charge0,p_idle0), "PASS" if max_diff(p_charge0,p_idle0)<0.05 else "FAIL"))
print("Dash f0 == Charge f29: diff=%.4f %s" % (max_diff(p_dash0,p_charge_end), "PASS" if max_diff(p_dash0,p_charge_end)<0.05 else "FAIL"))
print("Dash f59 == Idle f0:   diff=%.4f %s" % (max_diff(p_dash_end,p_idle0), "PASS" if max_diff(p_dash_end,p_idle0)<0.05 else "FAIL"))

# Check rotation consistency: all 4 chain tips should have same SIGN of rotateX delta
print("\nCharge end — chain tip rotateX (all should be positive = curl up):")
for ci in [13, 10, 7, 16]:
    br = base_rot[ci][0]
    cur = p_charge_end[ci]['r'][0]
    print("  ctrl%d: base=%.1f current=%.1f delta=%+.1f %s" % (ci, br, cur, cur-br, "UP" if cur>br else "DOWN"))

print("\nDash burst — chain tip rotateX (all should be negative = slam down):")
p_burst = get_pose(dash_mb, BURST_FRAME)
for ci in [13, 10, 7, 16]:
    br = base_rot[ci][0]
    cur = p_burst[ci]['r'][0]
    print("  ctrl%d: base=%.1f current=%.1f delta=%+.1f %s" % (ci, br, cur, cur-br, "DOWN" if cur<br else "UP"))

print("\n=== DONE ===")
