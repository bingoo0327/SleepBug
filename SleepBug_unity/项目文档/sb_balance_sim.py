import random, math

# ---- 复刻 TidePegPlay 当前物理常量 ----
Rounds = 5
DropCap = 40
BallR = 0.028
PegR = 0.032
LaunchSpeed = 1.55
Gravity = -0.42
RoundLimit = 15.0
minD = BallR + PegR  # 0.06

def build_pegs():
    pegs = []
    n = 0
    for row in range(6):
        cols = 4 + (row % 2)
        for c in range(cols):
            x = (c + 1.0) / (cols + 1.0)
            y = 0.30 + row * 0.105
            k = "white"
            if row == 3 and c == cols // 2:
                k = "gold"
            elif (row + c + n) % 4 == 0:
                k = "red"
            pegs.append({"p": (x, y), "k": k, "scored": False})
            n += 1
    return pegs

def step_ball(ball, vel, pegs, buoy=0.0, magnet=0.0):
    g = Gravity + buoy
    vel = (vel[0], vel[1] + g * 0.01)
    if magnet > 0.001:
        best = 9.0; pull = (0.0, 0.0)
        for pg in pegs:
            if pg["k"] != "red" or pg["scored"]:
                continue
            dx = pg["p"][0] - ball[0]; dy = pg["p"][1] - ball[1]
            d = dx*dx + dy*dy
            if d < best:
                best = d; pull = (dx, dy)
        if best < 9.0:
            mag = math.sqrt(best) or 1.0
            vel = (vel[0] + pull[0]/mag*magnet*0.01, vel[1] + pull[1]/mag*magnet*0.01)
    ball = (ball[0] + vel[0] * 0.01, ball[1] + vel[1] * 0.01)
    if ball[0] < BallR:
        ball = (BallR, ball[1]); vel = (abs(vel[0]), vel[1])
    if ball[0] > 1 - BallR:
        ball = (1 - BallR, ball[1]); vel = (-abs(vel[0]), vel[1])
    if ball[1] < 0.08:
        ball = (ball[0], 0.08); vel = (vel[0], abs(vel[1]) * 0.85 + 0.15)
    for pg in pegs:
        if pg["scored"]:
            continue
        dx = ball[0] - pg["p"][0]; dy = ball[1] - pg["p"][1]
        mag = math.sqrt(dx*dx + dy*dy)
        if mag < 0.0001:
            dx = 0.0; dy = 1.0; mag = 0.0001
        if mag >= minD:
            continue
        ball = (pg["p"][0] + dx/mag*minD, pg["p"][1] + dy/mag*minD)
        nx = dx/mag; ny = dy/mag
        vn = vel[0]*nx + vel[1]*ny
        if vn < 0:
            vel = (vel[0] - 2*vn*nx, vel[1] - 2*vn*ny)
        vel = (vel[0] + nx*0.18, vel[1] + ny*0.18)
        pg["scored"] = True
        if pg["k"] == "white":
            earned = 1; vel = (vel[0]*1.08, vel[1]*1.08)
        elif pg["k"] == "red":
            earned = 3
        else:
            earned = 0  # gold handled outside
        return ball, vel, pg["k"]
    if vel[0]*vel[0] + vel[1]*vel[1] > 10.0:
        m = 3.1 / math.sqrt(vel[0]*vel[0] + vel[1]*vel[1])
        vel = (vel[0]*m, vel[1]*m)
    return ball, vel, None

def play_round(pegs, aim_sigma=18.0):
    # 瞄准：朝向 pegs 质心，带噪声
    xs = [p["p"][0] for p in pegs if not p["scored"]]
    ys = [p["p"][1] for p in pegs if not p["scored"]]
    if not xs:
        tx, ty = 0.5, 0.6
    else:
        tx, ty = sum(xs)/len(xs), sum(ys)/len(ys)
    launch = (0.0, (0.12 - 0.5))  # local y delta
    dirx = tx - 0.5; diry = ty - 0.12
    deg = math.degrees(math.atan2(dirx, diry))
    deg += random.gauss(0, aim_sigma)
    deg = max(-58, min(58, deg))
    rad = math.radians(deg)
    vel = (math.sin(rad) * LaunchSpeed, math.cos(rad) * LaunchSpeed)
    ball = (0.5, 0.12)
    earned = 0
    gold_hit = False
    t = 0.0
    while t < RoundLimit:
        for _ in range(3):
            ball, vel, hit = step_ball(ball, vel, pegs)
            if hit == "gold":
                gold_hit = True
                # 金点后本回合继续飞（phase Fly），重置计时避免立刻结束
                t = 0.0
                break
            elif hit == "white":
                earned += 1
            elif hit == "red":
                earned += 3
        t += 0.03  # 3 substeps * 0.01
        if ball[1] >= 0.97:
            break
    return earned, gold_hit

def play_run(aim_sigma=18.0):
    pegs = build_pegs()
    for p in pegs:
        p["scored"] = False
    total = 0
    for r in range(Rounds):
        e, gold = play_round(pegs, aim_sigma)
        total += e
    return min(total, DropCap)

random.seed(20260923)
N = 6000
res = [play_run() for _ in range(N)]
res.sort()
print("=== 潮涌井单局产出（当前常量，5回合，Rounds=5, DropCap=40）===")
print(f"样本 {N}")
print(f"均值   : {sum(res)/N:.1f} 滴")
print(f"中位   : {res[N//2]} 滴")
print(f"最小   : {res[0]}  最大: {res[-1]} 滴")
print(f"P10/P90: {res[N//10]} / {res[9*N//10]} 滴")
print(f">=40(封顶): {sum(1 for x in res if x>=40)} 次 ({100*sum(1 for x in res if x>=40)/N:.1f}%)")
print(f">=30    : {sum(1 for x in res if x>=30)} 次 ({100*sum(1 for x in res if x>=30)/N:.1f}%)")

# ---- 主玩法节奏 ----
print("\n=== 主玩法上浮节奏（Depth 90000m 单程）===")
auto = 0.005  # m/s
tap = 2.0      # RiseMeters 单击
longm = 6.0    # 蓄满3倍
print(f"纯自动(0.005m/s)单程 : {90000/auto/3600:.1f} 小时")
print(f"连续单击(2m/3s周期)  : {90000/tap/3600:.2f} 小时 = {90000/tap/60:.0f} 分钟")
print(f"连续蓄满(6m/3s周期)  : {90000/longm/3600:.2f} 小时")
print(f"手动+自动混合(估1m/s均速): {90000/1/3600:.1f} 小时")

# ---- 垃圾/水滴经济 ----
print("\n=== 水滴经济 ===")
drops = [3,5,8,15]; w=[50,30,15,5]; sw=sum(w)
ev = sum(d*wi for d,wi in zip(drops,w))/sw
print(f"单件垃圾期望水滴 EV = {ev:.2f}")
print(f"纯离线(1/小时,封顶6): 6小时=6件≈{6*ev:.0f}滴, 此后每天+6件≈{6*ev:.0f}滴/天")
print(f"形态价/小时收益(单击节奏~0.66滴/s若全收集): 小章鱼30≈{(30/(0.66))/60:.0f}min, 炮口900≈{900/0.66/60:.1f}h, 皇冠2200≈{2200/0.66/60:.1f}h")
