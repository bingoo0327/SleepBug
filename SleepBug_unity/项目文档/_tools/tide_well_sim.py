# -*- coding: utf-8 -*-
"""
潮涌井(3D) 水滴收益蒙特卡洛模拟 —— 长线成长版（满级 20）
对应工程：Assets/Scripts/View/TideWellPreview.cs、TideSkillPanel.cs
用法：python tide_well_sim.py
所有模型参数集中在 CFG / 成长函数，改完直接重跑。
"""
import math
import random
import statistics

# ============ 场地几何（与 SpawnCylinders() 一致）============
BOARD_W = 7.2
CYL_R = 0.065
ROW_Y0 = 2.4    # 与 TideWellPreview.SpawnCylinders 同步：原 1.85 → 2.4（整场上移 0.55）
ROW_STEP = 1.0
COLS = [6, 5, 6, 5, 6]          # ColsPerRow：5 排 28 柱

PEGS = []
for _r, _c in enumerate(COLS):
    _y = ROW_Y0 + _r * ROW_STEP
    for _i in range(_c):
        _t = (_i + 1.0) / (_c + 1.0)
        PEGS.append(((_t - 0.5) * BOARD_W, _y))
N_PEG = len(PEGS)

_cy = sum(p[1] for p in PEGS) / N_PEG
R_MAX = max(math.dist(p, (0.0, _cy)) for p in PEGS) + CYL_R   # 全屏爆炸半径
R_MIN = 1.3                                                    # ExplosionRMin (Lv1)


def peg_index(row, col):
    """与 TideWellPreview.PegIndex() 一致：排+列 → 全局索引。"""
    if row < 0 or row >= len(COLS) or col < 0 or col >= COLS[row]:
        return -1
    return sum(COLS[:row]) + col


# 开局预置三根教学技能柱（与 InitDropRow/Col、InitSplitRow/Col、InitExploRow/Col 一致）
INIT_SKILLS = (
    (peg_index(0, 2), 1),   # 琥珀 Drop  → 最下排偏左内
    (peg_index(1, 3), 0),   # 分裂 Split → 第 2 排偏右
    (peg_index(2, 1), 2),   # 爆炸 Explo → 第 3 排偏左外
)

SPLIT, DROP, EXPLO = 0, 1, 2
SKILL_NAME = {SPLIT: "分裂", DROP: "琥珀", EXPLO: "爆炸"}


# ============ 长线成长曲线（与工程一致）============
MAX_LEVEL = 20                  # TideSkillPanel.MaxLevel


def split_chance(lv):
    return min(1.0, 0.30 + 0.025 * (lv - 1))         # Lv1 30% → Lv20 77.5%


def split_child_count(lv):
    """分裂一次产出几颗子球：Lv1-9=1 / Lv10-18=2 / Lv19+=3。"""
    return 1 + (lv - 1) // 9


def drop_per_hit(lv):
    return 2 + (lv - 1) // 2                          # Lv1 +2 → Lv20 +11（每 2 级 +1）


def explode_hits(lv):
    return max(1, 3 - (lv - 1) // 8)                  # Lv1-8=3下 / Lv9-16=2下 / Lv17+=1下


def explo_per_peg(lv):
    """爆炸命中的每根柱给几滴：Lv1-7=+1 / Lv8-14=+2 / Lv15+=+3。"""
    return 1 + (lv - 1) // 7


def explosion_radius(lv):
    t = (min(max(lv, 1), MAX_LEVEL) - 1) / (MAX_LEVEL - 1)
    return R_MIN + (R_MAX - R_MIN) * t


def upgrade_cost(lv):
    """与 TideSkillPanel.UpgradeCost 一致：80 起 ×1.38，取整到 10。"""
    if lv < 1 or lv >= MAX_LEVEL:
        return 0
    return round(80.0 * (1.38 ** (lv - 1)) / 10.0) * 10


def upgrade_cost_sum(lv_from, lv_to):
    return sum(upgrade_cost(i) for i in range(max(1, lv_from), min(lv_to, MAX_LEVEL)))


def explosion_coverage(radius):
    out = []
    for pi in PEGS:
        out.append(sum(1 for pj in PEGS if math.dist(pi, pj) <= radius + CYL_R))
    return out


# ============ 模拟参数（假设值，需真机校准）============
CFG = dict(
    balls_per_run=3,
    trash_per_skill=3,
    hits_mean=12.0,      # 每球撞到的【不同】柱点数
    hits_sd=3.0,
    hits_min=4, hits_max=22,
    child_ratio=0.6,     # 分裂子球撞击数 = 母球 × 该比例
    child_min=3,
    trash_mean=1.5,      # 每球吃到的垃圾数
    trash_max=5,
    max_flyers=16,
    pre_place=True,      # 三选一在下一球发射前摆放（当前工程行为）
)


def run_once(rng, lv_s, lv_d, lv_e, cfg):
    p_split = split_chance(lv_s)
    n_child = split_child_count(lv_s)
    dph = drop_per_hit(lv_d)
    need = explode_hits(lv_e)
    per_peg = explo_per_peg(lv_e)
    cov = explosion_coverage(explosion_radius(lv_e))

    skills = [None] * N_PEG
    charge = [0] * N_PEG

    def place(skill):
        empties = [i for i in range(N_PEG) if skills[i] is None]
        idx = rng.choice(empties) if empties else rng.randrange(N_PEG)
        skills[idx] = skill
        charge[idx] = need

    for idx, sk in INIT_SKILLS:
        if 0 <= idx < N_PEG:
            skills[idx] = sk
            charge[idx] = need

    score = 0
    counts = [0, 0, 0]
    st = {"splits": 0, "explosions": 0, "explo_pegs": 0, "synth": 0, "trash": 0}

    def hits_sample():
        h = int(round(rng.gauss(cfg["hits_mean"], cfg["hits_sd"])))
        return max(cfg["hits_min"], min(cfg["hits_max"], h))

    for ball_i in range(cfg["balls_per_run"]):
        if cfg["pre_place"] and ball_i > 0:
            place(rng.randrange(3))      # 玩家三选一

        pending = [dict(golden=False, hits=hits_sample())]
        live = 1
        while pending:
            b = pending.pop(0)
            for pi in rng.sample(range(N_PEG), min(b["hits"], N_PEG)):
                score += dph if b["golden"] else 1
                s = skills[pi]
                if s is None:
                    continue
                if s == SPLIT:
                    if rng.random() < p_split:
                        born = 0
                        for _ in range(n_child):
                            if live >= cfg["max_flyers"]:
                                break
                            pending.append(dict(golden=b["golden"],
                                                hits=max(cfg["child_min"],
                                                         int(b["hits"] * cfg["child_ratio"]))))
                            live += 1
                            born += 1
                        st["splits"] += born
                elif s == DROP:
                    b["golden"] = True
                elif s == EXPLO:
                    charge[pi] -= 1
                    if charge[pi] <= 0:
                        charge[pi] = need
                        score += cov[pi] * per_peg
                        st["explosions"] += 1
                        st["explo_pegs"] += cov[pi]

        # 垃圾
        lam = cfg["trash_mean"]
        L, k, p = math.exp(-lam), 0, 1.0
        while True:
            k += 1
            p *= rng.random()
            if p <= L:
                break
        for _ in range(min(cfg["trash_max"], k - 1)):
            score += 1
            kind = rng.randrange(3)
            counts[kind] += 1
            st["trash"] += 1
            if counts[kind] >= cfg["trash_per_skill"]:
                counts[kind] = 0
                place(kind)
                st["synth"] += 1

        if not cfg["pre_place"] and ball_i < cfg["balls_per_run"] - 1:
            place(rng.randrange(3))

    return score, st


def simulate(lv, runs=20000, seed=20260928, cfg=None, lvs=None):
    """lvs=(分裂,琥珀,爆炸) 可单独指定；不传则三系同为 lv。"""
    cfg = cfg or CFG
    s_, d_, e_ = lvs if lvs else (lv, lv, lv)
    rng = random.Random(seed)
    scores = []
    agg = {"splits": 0, "explosions": 0, "explo_pegs": 0, "synth": 0, "trash": 0}
    for _ in range(runs):
        s, st = run_once(rng, s_, d_, e_, cfg)
        scores.append(s)
        for k in agg:
            agg[k] += st[k]
    scores.sort()
    return dict(
        mean=statistics.mean(scores), sd=statistics.pstdev(scores),
        p10=scores[int(runs * .10)], p50=scores[int(runs * .50)],
        p90=scores[int(runs * .90)], per={k: v / runs for k, v in agg.items()},
    )


LEVELS = [1, 2, 3, 5, 8, 10, 13, 15, 18, 20]

if __name__ == "__main__":
    print("=" * 78)
    print("场地：28 柱 | 全屏爆炸半径 R_MAX = %.3f | Lv1 半径 = %.2f" % (R_MAX, R_MIN))
    print("开局预置技能柱索引：", [i for i, _ in INIT_SKILLS],
          "→", [SKILL_NAME[s] for _, s in INIT_SKILLS])
    print("=" * 78)

    print("\n【1】爆炸成长（半径 / 所需击数 / 覆盖柱数）")
    print("| 等级 | 半径 | 触发需撞 | 平均覆盖柱 |")
    print("|---|---|---|---|")
    for lv in LEVELS:
        c = explosion_coverage(explosion_radius(lv))
        print("| Lv%-2d | %.2f | %d 下 | %.1f |" %
              (lv, explosion_radius(lv), explode_hits(lv), sum(c) / len(c)))

    print("\n【2】三系成长系数")
    print("| 等级 | 分裂概率 | 分裂子球数 | 金球每击 | 爆炸需撞 | 爆炸半径 | 爆炸每柱 |")
    print("|---|---|---|---|---|---|---|")
    for lv in LEVELS:
        print("| Lv%-2d | %.0f%% | %d 颗 | +%d | %d 下 | %.2f | +%d |" %
              (lv, split_chance(lv) * 100, split_child_count(lv), drop_per_hit(lv),
               explode_hits(lv), explosion_radius(lv), explo_per_peg(lv)))

    print("\n【3】每局收益模拟（三系同等级，20,000 局/档）")
    print("| 等级 | 每局均值 | 标准差 | P10 | P50 | P90 | 11 局 | 满级倍数 |")
    print("|---|---|---|---|---|---|---|---|")
    res = {}
    for lv in LEVELS:
        res[lv] = simulate(lv)
        r = res[lv]
        print("| Lv%-2d | %.1f | %.1f | %.0f | %.0f | %.0f | %.0f | %.2fx |" %
              (lv, r["mean"], r["sd"], r["p10"], r["p50"], r["p90"],
               r["mean"] * 11, r["mean"] / res[1]["mean"]))

    print("\n【4】单系边际收益 / 消耗 / 回本（另两系固定 Lv1，8,000 局/档）")
    base1 = simulate(1, runs=8000, lvs=(1, 1, 1))["mean"]
    print("  基准（三系全 Lv1）每局 = %.1f 滴" % base1)
    print("| 等级 | 本级花费 | 分裂+ | 琥珀+ | 爆炸+ | 分裂/琥珀/爆炸 回本局数 |")
    print("|---|---|---|---|---|---|")
    for lv in LEVELS[1:]:
        g = []
        for lvs in ((lv, 1, 1), (1, lv, 1), (1, 1, lv)):
            g.append(simulate(lv, runs=8000, lvs=lvs)["mean"] - base1)
        cost = upgrade_cost(lv - 1)
        backs = [("%.0f" % (cost / x)) if x > 0.05 else "-" for x in g]
        print("| Lv%-2d | %s | +%.1f | +%.1f | +%.1f | %s |" %
              (lv, f"{cost:,}", g[0], g[1], g[2], " / ".join(backs)))

    print("\n【5】触发频次（每局平均）")
    print("| 等级 | 分裂次数 | 爆炸次数 | 爆炸柱数 | 合成技能 | 吃垃圾 |")
    print("|---|---|---|---|---|---|")
    for lv in (1, 10, 20):
        p = res[lv]["per"]
        print("| Lv%-2d | %.2f | %.2f | %.2f | %.2f | %.2f |" %
              (lv, p["splits"], p["explosions"], p["explo_pegs"],
               p["synth"], p["trash"]))

    print("\n【6】长线节奏估算（假设：日均 6 局、全部水滴投入升级）")
    print("| 阶段 | 单系累计投入 | 该阶段每局均值 | 日均产出 | 需天数 |")
    print("|---|---|---|---|---|")
    segs = [(1, 5), (5, 10), (10, 15), (15, 20)]
    total_days = 0.0
    for a, b in segs:
        cost = upgrade_cost_sum(a, b)
        avg_yield = (res[a]["mean"] + res[b]["mean"]) / 2
        daily = avg_yield * 6
        days = cost / daily if daily else float("inf")
        total_days += days
        print("| Lv%d->Lv%d | %s | %.0f | %.0f | %.1f 天 |" %
              (a, b, f"{cost:,}", avg_yield, daily, days))
    print("| **单系满级** | **%s** | - | - | **%.0f 天** |"
          % (f"{upgrade_cost_sum(1, 20):,}", total_days))
    print("| **三系全满** | **%s** | - | - | **%.0f 天（产出分摊）** |"
          % (f"{upgrade_cost_sum(1, 20) * 3:,}", total_days * 3))

    print("\n【7】撞击数敏感性（每球撞到不同柱点数）")
    print("| 撞击均值 | Lv1 | Lv10 | Lv20 |")
    print("|---|---|---|---|")
    for hm in (8, 12, 16):
        a = simulate(1, cfg=dict(CFG, hits_mean=hm))["mean"]
        b = simulate(10, cfg=dict(CFG, hits_mean=hm))["mean"]
        c = simulate(20, cfg=dict(CFG, hits_mean=hm))["mean"]
        print("| %d | %.1f | %.1f | %.1f |" % (hm, a, b, c))
