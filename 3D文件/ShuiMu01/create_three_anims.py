# -*- coding: utf-8 -*-
"""
ShuiMu01 Jellyfish - Three Animation Clips
1. Idle   : 90 frames (3 sec @ 30fps), seamless loop
2. Charge : 30 frames (1 sec @ 30fps), starts = idle end, tentacles curl up
3. Dash   : 60 frames (2 sec @ 30fps), starts = charge end, ends = idle start

Cycle: Idle -> Charge -> Dash -> Idle
"""
import maya.standalone
maya.standalone.initialize()
import maya.cmds as cmds
import math

# ============================================================
# CONFIG
# ============================================================
INPUT_FILE = r"I:\NewWork2026\SleepBug\3D文件\ShuiMu01\ShuiMu01_Test.mb"
OUT_DIR = r"I:\NewWork2026\SleepBug\3D文件\ShuiMu01"
NS = "ShuiMu01:"
FPS = 30

IDLE_END = 90     # idle: 0..90 (frame 0 == frame 90)
CHARGE_END = 29   # charge: 0..29
DASH_END = 59     # dash: 0..59

# ============================================================
# OPEN BASE FILE & GET BASE ROTATIONS
# ============================================================
cmds.file(INPUT_FILE, o=True, f=True)
cmds.currentUnit(time="film")  # 24fps default, we'll set playback to 30fps display

base_rot = {}
base_trans = {}
for i in range(1, 17):
    ctrl = NS + "nurbsCircle%d" % i
    r = cmds.getAttr(ctrl + ".rotate")[0]
    t = cmds.getAttr(ctrl + ".translate")[0]
    base_rot[i] = (r[0], r[1], r[2])
    base_trans[i] = (t[0], t[1], t[2])

# ============================================================
# IDLE POSE FUNCTION — returns controller values at idle frame f
# All sine waves have freq=1 so frame 0 == frame IDLE_END
# ============================================================
def idle_pose(f):
    """Return dict: ctrl_index -> {'t':(x,y,z), 'r':(rx,ry,rz), 's':(sx,sy,sz)}"""
    P = 2.0 * math.pi * f / IDLE_END
    pose = {}

    # --- Root (nurbsCircle1 -> joint19, bell) ---
    pose[1] = {
        't': (0.0,
              1.5 * math.sin(P + 0.0),
              0.0),
        'r': (2.0 * math.sin(P + math.pi/3),
              base_rot[1][1] + 8.0 * math.sin(P + math.pi/4),
              2.0 * math.sin(P + math.pi/2)),
        's': (1.0 - 0.03 * math.sin(P),
              1.0 + 0.05 * math.sin(P),
              1.0 - 0.03 * math.sin(P)),
    }

    # --- Tentacle chains: each chain has phase offset, follow-through delay ---
    # chain definition: (controller_indices, base_phase, amp_mult)
    chains = [
        ([11, 12, 13], 0.0,           1.0),
        ([8, 9, 10],   math.pi*0.5,   0.9),
        ([5, 6, 7],    math.pi*1.0,   1.1),
        ([14, 15, 16], math.pi*1.5,   0.85),
    ]
    for ctrls, base_phase, amp_mult in chains:
        for idx, ci in enumerate(ctrls):
            delay = idx * 0.4
            amp = 4.5 * amp_mult * (1.0 - idx * 0.12)
            br = base_rot[ci]
            pose[ci] = {
                't': (0.0, 0.0, 0.0),
                'r': (br[0] + amp * math.sin(P + base_phase + delay),
                      br[1] + 1.5 * math.sin(P + base_phase + delay + math.pi/2),
                      br[2] + amp * 0.7 * math.sin(P + base_phase + delay + math.pi/3)),
                's': (1.0, 1.0, 1.0),
            }

    # --- Single tentacles ---
    pose[3] = {
        't': (0,0,0),
        'r': (base_rot[3][0] + 5.0 * math.sin(P + math.pi*0.25),
              base_rot[3][1] + 2.0 * math.sin(P + math.pi*0.25 + math.pi/2),
              base_rot[3][2] + 3.5 * math.sin(P + math.pi*0.25 + math.pi/3)),
        's': (1,1,1),
    }
    pose[4] = {
        't': (0,0,0),
        'r': (base_rot[4][0] + 5.0 * math.sin(P + math.pi*1.25),
              base_rot[4][1] + 2.0 * math.sin(P + math.pi*1.25 + math.pi/2),
              base_rot[4][2] + 3.5 * math.sin(P + math.pi*1.25 + math.pi/3)),
        's': (1,1,1),
    }

    # nurbsCircle2 is unused — keep at base
    pose[2] = {'t': (0,0,0), 'r': base_rot[2], 's': (1,1,1)}

    return pose

# Compute reference poses
IDLE_START_POSE = idle_pose(0)
IDLE_END_POSE   = idle_pose(IDLE_END)  # should equal IDLE_START_POSE

# Verify idle loop
for ci in range(1, 17):
    for k in ['t','r','s']:
        for j in range(3):
            d = abs(IDLE_START_POSE[ci][k][j] - IDLE_END_POSE[ci][k][j])
            if d > 0.001:
                print("WARNING: idle loop mismatch ctrl=%d attr=%s idx=%d diff=%.4f" % (ci,k,j,d))
print("Idle loop verification done")

# ============================================================
# CHARGE POSE — tentacles curl upward, body compressed
# ============================================================
def charge_pose():
    """Maximum charge pose: tentacles curled up/inward, bell squashed, body dipped."""
    pose = {}
    # Root: compress down, squash bell
    pose[1] = {
        't': (0.0, -3.0, 0.0),
        'r': (base_rot[1][0] + 3.0,
              IDLE_START_POSE[1]['r'][1],  # keep same rotateY as idle start
              base_rot[1][2] - 2.0),
        's': (1.08, 0.88, 1.08),  # squashed
    }

    # Tentacle chains: curl UP (increase rotateX significantly), tips curl more
    chains = [
        ([11, 12, 13], 1.0),
        ([8, 9, 10],   0.9),
        ([5, 6, 7],    1.1),
        ([14, 15, 16], 0.85),
    ]
    for ctrls, amp_mult in chains:
        for idx, ci in enumerate(ctrls):
            br = base_rot[ci]
            # Curl amount increases toward tips
            curl_x = 25.0 * amp_mult * (1.0 + idx * 0.35)
            curl_z = 10.0 * amp_mult * (1.0 + idx * 0.2)
            pose[ci] = {
                't': (0,0,0),
                'r': (br[0] + curl_x,
                      br[1] + 3.0,
                      br[2] + curl_z),
                's': (1,1,1),
            }

    # Single tentacles
    pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]+28, base_rot[3][1]+3, base_rot[3][2]+12), 's':(1,1,1)}
    pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]+28, base_rot[4][1]+3, base_rot[4][2]+12), 's':(1,1,1)}
    pose[2] = {'t':(0,0,0), 'r':base_rot[2], 's':(1,1,1)}
    return pose

CHARGE_END_POSE = charge_pose()

# ============================================================
# DASH KEY POSES
# ============================================================
def dash_burst_pose():
    """Mid-dash burst: fully extended upward, tentacles trailing down."""
    pose = {}
    pose[1] = {
        't': (0.0, 10.0, 0.0),  # shot up high
        'r': (base_rot[1][0] - 2.0,
              IDLE_START_POSE[1]['r'][1],
              base_rot[1][2] + 1.0),
        's': (0.92, 1.15, 0.92),  # stretched
    }
    chains = [
        ([11, 12, 13], 1.0),
        ([8, 9, 10],   0.9),
        ([5, 6, 7],    1.1),
        ([14, 15, 16], 0.85),
    ]
    for ctrls, amp_mult in chains:
        for idx, ci in enumerate(ctrls):
            br = base_rot[ci]
            # Tentacles thrown back/down (negative curl), tips more extreme
            trail_x = -18.0 * amp_mult * (1.0 + idx * 0.3)
            trail_z = -8.0 * amp_mult * (1.0 + idx * 0.2)
            pose[ci] = {
                't': (0,0,0),
                'r': (br[0] + trail_x,
                      br[1] - 2.0,
                      br[2] + trail_z),
                's': (1,1,1),
            }
    pose[3] = {'t':(0,0,0), 'r':(base_rot[3][0]-20, base_rot[3][1]-2, base_rot[3][2]-10), 's':(1,1,1)}
    pose[4] = {'t':(0,0,0), 'r':(base_rot[4][0]-20, base_rot[4][1]-2, base_rot[4][2]-10), 's':(1,1,1)}
    pose[2] = {'t':(0,0,0), 'r':base_rot[2], 's':(1,1,1)}
    return pose

DASH_BURST_POSE = dash_burst_pose()

# ============================================================
# HELPER: apply a pose dict to controllers at a given frame
# ============================================================
def apply_pose(pose, frame, tangent_in="spline", tangent_out="spline"):
    for ci in range(1, 17):
        ctrl = NS + "nurbsCircle%d" % ci
        p = pose[ci]
        cmds.setKeyframe(ctrl, at="translateX", v=p['t'][0], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="translateY", v=p['t'][1], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="translateZ", v=p['t'][2], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="rotateX", v=p['r'][0], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="rotateY", v=p['r'][1], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="rotateZ", v=p['r'][2], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="scaleX", v=p['s'][0], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="scaleY", v=p['s'][1], t=frame, itt=tangent_in, ott=tangent_out)
        cmds.setKeyframe(ctrl, at="scaleZ", v=p['s'][2], t=frame, itt=tangent_in, ott=tangent_out)

def lerp_pose(pose_a, pose_b, t):
    """Linear interpolate between two poses. t: 0..1"""
    result = {}
    for ci in range(1, 17):
        result[ci] = {
            't': tuple(pose_a[ci]['t'][j] + (pose_b[ci]['t'][j] - pose_a[ci]['t'][j]) * t for j in range(3)),
            'r': tuple(pose_a[ci]['r'][j] + (pose_b[ci]['r'][j] - pose_a[ci]['r'][j]) * t for j in range(3)),
            's': tuple(pose_a[ci]['s'][j] + (pose_b[ci]['s'][j] - pose_a[ci]['s'][j]) * t for j in range(3)),
        }
    return result

def ease_in_out(t):
    """Smooth ease-in-out: 3t^2 - 2t^3"""
    return t * t * (3 - 2 * t)

def ease_in(t):
    """Quadratic ease-in"""
    return t * t

def ease_out(t):
    """Quadratic ease-out"""
    return 1 - (1-t)*(1-t)

# ============================================================
# CLEAR OLD ANIMATION
# ============================================================
def clear_anim():
    old = cmds.ls(type="animCurve")
    if old:
        cmds.delete(old)

# ============================================================
# 1. IDLE ANIMATION
# ============================================================
print("\n=== Generating Idle (90 frames) ===")
clear_anim()
cmds.playbackOptions(min=0, max=IDLE_END, ast=0, aet=IDLE_END)
cmds.currentTime(0)

KEY_STEP = 5
for f in range(0, IDLE_END + 1, KEY_STEP):
    apply_pose(idle_pose(f), f)

# Smooth tangents
for ac in cmds.ls(type="animCurve"):
    cmds.keyTangent(ac, itt="spline", ott="spline")
    nk = cmds.keyframe(ac, q=True, kc=True)
    if nk > 1:
        cmds.keyTangent(ac, index=(0,0), itt="flat", ott="spline")
        cmds.keyTangent(ac, index=(nk-1,nk-1), itt="spline", ott="flat")

idle_mb = OUT_DIR + r"\ShuiMu01_Idle.mb"
idle_fbx = OUT_DIR + r"\ShuiMu01_Idle.fbx"
cmds.file(rename=idle_mb)
cmds.file(save=True, type="mayaBinary")
print("Saved: " + idle_mb)

# ============================================================
# 2. CHARGE ANIMATION (30 frames)
# Starts = idle start pose, ends = charge end pose
# ============================================================
print("\n=== Generating Charge (30 frames) ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=CHARGE_END, ast=0, aet=CHARGE_END)
cmds.currentTime(0)

# Key poses for charge:
# frame 0: idle start pose
# frame 3: slight anticipation (tiny relax)
# frame 29: full charge pose
apply_pose(IDLE_START_POSE, 0, tangent_in="flat", tangent_out="spline")

# Anticipation: slightly more relaxed than idle start
antic_pose = lerp_pose(IDLE_START_POSE, CHARGE_END_POSE, -0.08)
apply_pose(antic_pose, 3, tangent_in="spline", tangent_out="spline")

# Main charge build-up with ease-in
for f in range(5, CHARGE_END + 1, 5):
    t = ease_in(float(f - 3) / (CHARGE_END - 3))
    p = lerp_pose(IDLE_START_POSE, CHARGE_END_POSE, t)
    apply_pose(p, f)

# Ensure exact end pose
apply_pose(CHARGE_END_POSE, CHARGE_END, tangent_in="spline", tangent_out="flat")

# Smooth tangents
for ac in cmds.ls(type="animCurve"):
    cmds.keyTangent(ac, itt="spline", ott="spline")

charge_mb = OUT_DIR + r"\ShuiMu01_Charge.mb"
charge_fbx = OUT_DIR + r"\ShuiMu01_Charge.fbx"
cmds.file(rename=charge_mb)
cmds.file(save=True, type="mayaBinary")
print("Saved: " + charge_mb)

# ============================================================
# 3. DASH ANIMATION (60 frames)
# frame 0  = charge end pose
# frame ~15 = burst peak (highest point, fully extended)
# frame ~40 = decelerate / start settling
# frame 59  = idle start pose
# ============================================================
print("\n=== Generating Dash (60 frames) ===")
cmds.file(INPUT_FILE, o=True, f=True)
clear_anim()
cmds.playbackOptions(min=0, max=DASH_END, ast=0, aet=DASH_END)
cmds.currentTime(0)

BURST_FRAME = 15
SETTLE_FRAME = 38

# frame 0: charge end pose
apply_pose(CHARGE_END_POSE, 0, tangent_in="flat", tangent_out="spline")

# Explosive burst: charge -> burst with ease-out (fast start)
for f in range(3, BURST_FRAME + 1, 3):
    t = ease_out(float(f) / BURST_FRAME)
    p = lerp_pose(CHARGE_END_POSE, DASH_BURST_POSE, t)
    apply_pose(p, f)

# Exact burst peak
apply_pose(DASH_BURST_POSE, BURST_FRAME, tangent_in="spline", tangent_out="spline")

# Glide / hold near peak with slight decay
for f in range(BURST_FRAME + 4, SETTLE_FRAME + 1, 4):
    t = float(f - BURST_FRAME) / (SETTLE_FRAME - BURST_FRAME)
    # Slowly decay from burst toward a mid-glide pose
    glide_pose = lerp_pose(DASH_BURST_POSE, IDLE_START_POSE, t * 0.4)
    # Keep Y high during glide
    glide_pose[1]['t'] = (0, 10.0 - 2.0 * t, 0)
    apply_pose(glide_pose, f)

# Settle back to idle start pose with ease-in-out
for f in range(SETTLE_FRAME + 3, DASH_END + 1, 3):
    t = ease_in_out(float(f - SETTLE_FRAME) / (DASH_END - SETTLE_FRAME))
    # Interpolate from a settle-start pose to idle start
    settle_start = lerp_pose(DASH_BURST_POSE, IDLE_START_POSE, 0.4)
    settle_start[1]['t'] = (0, 8.0, 0)
    p = lerp_pose(settle_start, IDLE_START_POSE, t)
    apply_pose(p, f)

# Ensure exact end pose = idle start
apply_pose(IDLE_START_POSE, DASH_END, tangent_in="spline", tangent_out="flat")

# Smooth tangents
for ac in cmds.ls(type="animCurve"):
    cmds.keyTangent(ac, itt="spline", ott="spline")

dash_mb = OUT_DIR + r"\ShuiMu01_Dash.mb"
dash_fbx = OUT_DIR + r"\ShuiMu01_Dash.fbx"
cmds.file(rename=dash_mb)
cmds.file(save=True, type="mayaBinary")
print("Saved: " + dash_mb)

# ============================================================
# EXPORT ALL FBX
# ============================================================
print("\n=== Exporting FBX files ===")
if not cmds.pluginInfo("fbxmaya", q=True, loaded=True):
    cmds.loadPlugin("fbxmaya")

for mb_path, fbx_path in [(idle_mb, idle_fbx), (charge_mb, charge_fbx), (dash_mb, dash_fbx)]:
    cmds.file(mb_path, o=True, f=True)
    cmds.select(all=True, hierarchy=True)
    cmds.FBXExport("-f", fbx_path, "-s", True)
    print("Exported: " + fbx_path)

# ============================================================
# VERIFICATION
# ============================================================
print("\n=== VERIFICATION ===")

def get_pose_at_frame(mb_path, frame):
    cmds.file(mb_path, o=True, f=True)
    cmds.currentTime(frame)
    pose = {}
    for ci in range(1, 17):
        ctrl = NS + "nurbsCircle%d" % ci
        t = cmds.getAttr(ctrl + ".translate")[0]
        r = cmds.getAttr(ctrl + ".rotate")[0]
        s = cmds.getAttr(ctrl + ".scale")[0]
        pose[ci] = {'t': tuple(t), 'r': tuple(r), 's': tuple(s)}
    return pose

def poses_equal(p1, p2, tol=0.05):
    max_diff = 0
    for ci in range(1, 17):
        for k in ['t','r','s']:
            for j in range(3):
                d = abs(p1[ci][k][j] - p2[ci][k][j])
                if d > max_diff:
                    max_diff = d
    return max_diff < tol, max_diff

# Idle loop: frame 0 == frame 90
p_idle_0 = get_pose_at_frame(idle_mb, 0)
p_idle_90 = get_pose_at_frame(idle_mb, IDLE_END)
ok, d = poses_equal(p_idle_0, p_idle_90)
print("Idle loop (f0 vs f90): %s (max diff=%.4f)" % ("PASS" if ok else "FAIL", d))

# Charge start == idle start
p_charge_0 = get_pose_at_frame(charge_mb, 0)
ok, d = poses_equal(p_charge_0, p_idle_0)
print("Charge start == Idle start: %s (max diff=%.4f)" % ("PASS" if ok else "FAIL", d))

# Dash start == charge end
p_charge_end = get_pose_at_frame(charge_mb, CHARGE_END)
p_dash_0 = get_pose_at_frame(dash_mb, 0)
ok, d = poses_equal(p_dash_0, p_charge_end)
print("Dash start == Charge end: %s (max diff=%.4f)" % ("PASS" if ok else "FAIL", d))

# Dash end == idle start
p_dash_end = get_pose_at_frame(dash_mb, DASH_END)
ok, d = poses_equal(p_dash_end, p_idle_0)
print("Dash end == Idle start: %s (max diff=%.4f)" % ("PASS" if ok else "FAIL", d))

print("\n=== ALL DONE ===")
print("Files:")
print("  Idle  : %s (0-%d frames, 3 sec @ %dfps)" % (idle_mb, IDLE_END, FPS))
print("  Charge: %s (0-%d frames, 1 sec @ %dfps)" % (charge_mb, CHARGE_END, FPS))
print("  Dash  : %s (0-%d frames, 2 sec @ %dfps)" % (dash_mb, DASH_END, FPS))
