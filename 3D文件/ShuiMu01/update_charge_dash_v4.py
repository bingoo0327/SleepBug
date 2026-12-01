# -*- coding: utf-8 -*-
"""
ShuiMu01 Charge & Dash v4 — per-chain symmetric rotations
Charge: all tentacles curl UP toward body, symmetric left/right (rotateY balances Z)
Dash:   all tentacles slam DOWN, stretch, symmetric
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
base_trans = {}
for i in range(1, 17):
    ctrl = NS + "nurbsCircle%d" % i
    r = cmds.getAttr(ctrl + ".rotate")[0]
    t = cmds.getAttr(ctrl + ".translate")[0]
    base_rot[i] = (r[0], r[1], r[2])
    base_trans[i] = (t[0], t[1], t[2])

# ============================================================
# IDLE START POSE
# ============================================================
def idle_pose(f):
    P = 2.0 * math.pi * f / IDLE_END
    pose = {}
    pose[1] = {'t':(0, 1.5*math.sin(P), 0),
        'r':(2*math.sin(P+math.pi/3), base_rot[1][1]+8*math.sin(P+math.pi/4), 2*math.sin(P+math.pi/2)),
        's':(1-0.03*math.sin(P), 1+0.05*math.sin(P), 1-0.03*math.sin(P))}
    for ctrls,bp,am in [([11,12,13],0,1.0),([8,9,10],math.pi*0.5,0.9),([5,6,7],math.pi,1.1),([14,15,16],math.pi*1.5,0.85)]:
        for idx,ci in enumerate(ctrls):
            d=idx*0.4; a=4.5*am*(1-idx*0.12); br=base_rot[ci]
            pose[ci]={'t':(0,0,0),'r':(br[0]+a*math.sin(P+bp+d),br[1]+1.5*math.sin(P+bp+d+math.pi/2),br[2]+a*0.7*math.sin(P+bp+d+math.pi/3)),'s':(1,1,1)}
    pose[3]={'t':(0,0,0),'r':(base_rot[3][0]+5*math.sin(P+math.pi*0.25),base_rot[3][1]+2*math.sin(P+math.pi*0.25+math.pi/2),base_rot[3][2]+3.5*math.sin(P+math.pi*0.25+math.pi/3)),'s':(1,1,1)}
    pose[4]={'t':(0,0,0),'r':(base_rot[4][0]+5*math.sin(P+math.pi*1.25),base_rot[4][1]+2*math.sin(P+math.pi*1.25+math.pi/2),base_rot[4][2]+3.5*math.sin(P+math.pi*1.25+math.pi/3)),'s':(1,1,1)}
    pose[2]={'t':(0,0,0),'r':base_rot[2],'s':(1,1,1)}
    return pose

IDLE_START_POSE = idle_pose(0)

# ============================================================
# PER-CHAIN CONFIG (rx, ry, rz deltas)
# ============================================================
CURL_MULT = [1.0, 1.35, 1.75]
# chain: (controllers, charge_deltas, dash_deltas)
CHAIN_CONFIGS = [
    {"ctrls": [11,12,13], "charge": {"rx":-22, "ry":-28, "rz":0},  "dash": {"rx":+30, "ry":-25, "rz":0}},
    {"ctrls": [8,9,10],    "charge": {"rx":-38, "ry":+26, "rz":0},  "dash": {"rx":+30, "ry":+25, "rz":0}},
    {"ctrls": [5,6,7],     "charge": {"rx":-18, "ry":+30, "rz":0},  "dash": {"rx":+30, "ry":+25, "rz":0}},
    {"ctrls": [14,15,16],  "charge": {"rx":0,   "ry":-10, "rz":+40},"dash": {"rx":+30, "ry":-40, "rz":0}},
]

def chain_pose(kind):
    """Build tentacle chain poses for charge end or dash burst."""
    pose = {}
    for ch in CHAIN_CONFIGS:
        d = ch[kind]
        for idx, ci in enumerate(ch["ctrls"]):
            m = CURL_MULT[idx]
            br = base_rot[ci]
            pose[ci] = {
                't': (0,0,0),
                'r': (br[0] + d["rx"]*m, br[1] + d["ry"]*m, br[2] + d["rz"]*m),
                's': (0.91, 1.16, 0.91) if kind=="dash" else (1,1,1),
            }
    # single tentacles
    if kind == "charge":
        pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]-25, base_rot[3][1]+5, base_rot[3][2]+10), 's':(1,1,1)}
        pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]-25, base_rot[4][1]+5, base_rot[4][2]-10), 's':(1,1,1)}
    else:
        pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]+35, base_rot[3][1]-3, base_rot[3][2]-8), 's':(0.91,1.16,0.91)}
        pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]+35, base_rot[4][1]-3, base_rot[4][2]+8), 's':(0.91,1.16,0.91)}
    pose[2] = {'t':(0,0,0), 'r':base_rot[2], 's':(1,1,1)}
    return pose

CHARGE_TENTACLE_POSE = chain_pose("charge")
DASH_TENTACLE_POSE = chain_pose("dash")

# ============================================================
# FULL POSES (root + tentacles)
# ============================================================
def charge_end_pose():
    pose = dict(CHARGE_TENTACLE_POSE)
    pose[1] = {
        't': (0, -3.0, 0),
        'r': (base_rot[1][0]+3, IDLE_START_POSE[1]['r'][1]+6, base_rot[1][2]-2),
        's': (1.08, 0.87, 1.08),
    }
    return pose

def dash_burst_pose():
    pose = dict(DASH_TENTACLE_POSE)
    pose[1] = {
        't': (0, 12.0, 0),
        'r': (base_rot[1][0]-2, IDLE_START_POSE[1]['r'][1]-8, base_rot[1][2]+1.5),
        's': (0.86, 1.22, 0.86),
    }
    return pose

CHARGE_END_POSE = charge_end_pose()
DASH_BURST_POSE = dash_burst_pose()

# ============================================================
# HELPERS
# ============================================================
def apply_pose(pose, frame, tin="spline", tout="spline"):
    for ci in range(1, 17):
        ctrl = NS + "nurbsCircle%d" % ci
        p = pose[ci]
        for a,v in [("translateX",p['t'][0]),("translateY",p['t'][1]),("translateZ",p['t'][2]),
                     ("rotateX",p['r'][0]),("rotateY",p['r'][1]),("rotateZ",p['r'][2]),
                     ("scaleX",p['s'][0]),("scaleY",p['s'][1]),("scaleZ",p['s'][2])]:
            cmds.setKeyframe(ctrl, at=a, v=v, t=frame, itt=tin, ott=tout)

def lerp_pose(a,b,t):
    r={}
    for ci in range(1,17):
        r[ci]={k:tuple(a[ci][k][j]+(b[ci][k][j]-a[ci][k][j])*t for j in range(3)) for k in ['t','r','s']}
    return r

def ease_in(t): return t*t
def ease_out(t): return 1-(1-t)*(1-t)
def ease_in_out(t): return t*t*(3-2*t)
def clear_anim():
    old=cmds.ls(type="animCurve")
    if old: cmds.delete(old)
def smooth_tangents():
    for ac in cmds.ls(type="animCurve"):
        cmds.keyTangent(ac, itt="spline", ott="spline")

# ============================================================
# 1. CHARGE (0-29)
# ============================================================
print("=== Charge ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=CHARGE_END, ast=0, aet=CHARGE_END)
cmds.currentTime(0)
apply_pose(IDLE_START_POSE, 0, tin="flat", tout="spline")
antic = lerp_pose(IDLE_START_POSE, CHARGE_END_POSE, -0.05)
apply_pose(antic, 3)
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
# 2. DASH (0-59)
# ============================================================
print("=== Dash ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=DASH_END, ast=0, aet=DASH_END)
cmds.currentTime(0)
BURST_FRAME = 14
GLIDE_END = 38
apply_pose(CHARGE_END_POSE, 0, tin="flat", tout="spline")
for f in range(3, BURST_FRAME+1, 3):
    t = ease_out(float(f)/BURST_FRAME)
    apply_pose(lerp_pose(CHARGE_END_POSE, DASH_BURST_POSE, t), f)
apply_pose(DASH_BURST_POSE, BURST_FRAME)
for f in range(BURST_FRAME+4, GLIDE_END+1, 4):
    t = float(f-BURST_FRAME)/(GLIDE_END-BURST_FRAME)
    gp = lerp_pose(DASH_BURST_POSE, IDLE_START_POSE, t*0.3)
    gp[1]['t'] = (0, 12.0-4.0*t, 0)
    wobble = math.sin(t*math.pi*1.5)*4.0
    gp[1]['r'] = (gp[1]['r'][0], gp[1]['r'][1]+wobble, gp[1]['r'][2])
    sy = 1.16-0.11*t; sxz = 0.91+0.03*t
    for ch in CHAIN_CONFIGS:
        for ci in ch["ctrls"]:
            gp[ci]['s'] = (sxz, sy, sxz)
    gp[3]['s'] = (sxz, sy, sxz); gp[4]['s'] = (sxz, sy, sxz)
    apply_pose(gp, f)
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
def get_pose(mb, frame):
    cmds.file(mb, o=True, f=True); cmds.currentTime(frame)
    p={}
    for ci in range(1,17):
        ctrl=NS+"nurbsCircle%d"%ci
        p[ci]={'t':tuple(cmds.getAttr(ctrl+".translate")[0]),'r':tuple(cmds.getAttr(ctrl+".rotate")[0]),'s':tuple(cmds.getAttr(ctrl+".scale")[0])}
    return p
def max_diff(a,b):
    md=0
    for ci in range(1,17):
        for k in ['t','r','s']:
            for j in range(3): md=max(md,abs(a[ci][k][j]-b[ci][k][j]))
    return md

p_idle0=get_pose(idle_mb,0)
p_c0=get_pose(charge_mb,0); p_ce=get_pose(charge_mb,CHARGE_END)
p_d0=get_pose(dash_mb,0); p_de=get_pose(dash_mb,DASH_END)
print("Charge f0==Idle f0:  %.4f %s" % (max_diff(p_c0,p_idle0),"PASS" if max_diff(p_c0,p_idle0)<0.05 else "FAIL"))
print("Dash f0==Charge f29: %.4f %s" % (max_diff(p_d0,p_ce),"PASS" if max_diff(p_d0,p_ce)<0.05 else "FAIL"))
print("Dash f59==Idle f0:   %.4f %s" % (max_diff(p_de,p_idle0),"PASS" if max_diff(p_de,p_idle0)<0.05 else "FAIL"))

# Check tip Z symmetry at charge end
root=cmds.xform(NS+"joint19",q=True,ws=True,t=True)
print("\nCharge end tip positions (dY, dZ):")
for tip,name in [(NS+"joint4","chain1"),(NS+"joint7","chain2"),(NS+"joint11","chain3"),(NS+"joint15","chain4")]:
    pos=cmds.xform(tip,q=True,ws=True,t=True)
    print("  %s: dY=%+.1f dZ=%+.1f" % (name, pos[1]-root[1], pos[2]-root[2]))
print("\n=== DONE ===")
