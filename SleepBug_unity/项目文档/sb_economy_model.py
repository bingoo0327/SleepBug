# 当前数值下《深海助眠》经济自测模型（不改任何代码，纯用现有常量推演）
# 目的：用真实 .cs 常量，模拟"轻/中/重"三种玩家画像，看当前数值偏肝还是偏松。

# ===== 当前硬数值（来自 Assets/Scripts 实测）=====
TRASH_EV       = 4.95     # 单件垃圾期望水滴 (3/5/8/15 × 50/30/15/5 加权)
TIDE_MEAN      = 33.6     # 潮涌井单局均值（sb_balance_sim N=6000）
TIDE_RUNS_DAY  = 5        # 体力上限5、2h回1 → 开放期16h内最多5局
OFFLINE_TRASH  = 6        # 离线每小时+1、上限6 → 回游最多收6件
OFFLINE_DROPS  = OFFLINE_TRASH * TRASH_EV   # ≈30

FORM_COST = {"海月":30, "炮口":900, "皇冠":2200}
SKILL_TOTAL = 7920   # 4技能全满

# 潮涌井日收入（体力门控，与投入时间无关，恒为 5 局）
TIDE_DAY = TIDE_RUNS_DAY * TIDE_MEAN   # 168

# ===== 主玩法收集速率假设（drops / 每活跃分钟）=====
# 同屏上限6、刷新约2.5min填满，乐观=清场流、现实=顺手点、悲观=纯氛围
RATE = {"乐观清场":12.0, "现实顺手":7.0, "悲观氛围":3.5}

# 玩家画像：每天主动玩几分钟
ARCH = {"轻(5min)":5, "中(15min)":15, "重(45min)":45}

def daily_main(rate, active_min):
    return rate * active_min

def report():
    print("="*70)
    print("当前数值经济自测（DROP CAP 保留 40；形态价 30/900/2200；体力5/2h）")
    print("="*70)
    print(f"潮涌井日收入（体力门控，恒 5 局）   : {TIDE_DAY:.0f} 滴/天")
    print(f"离线日收入（收满6件）              : {OFFLINE_DROPS:.0f} 滴/天")
    print(f"→ 潮涌+离线保底                    : {TIDE_DAY+OFFLINE_DROPS:.0f} 滴/天（不主动捞也有）")
    print()
    for rname, rate in RATE.items():
        print(f"--- 主玩法速率：{rname} = {rate} 滴/活跃分钟 ---")
        hdr = f"{'画像':<10}{'主玩法/天':>10}{'总计/天':>10}{'皇冠(2200)':>12}{'全技能(7920)':>14}"
        print(hdr)
        for an, am in ARCH.items():
            main = daily_main(rate, am)
            total = main + TIDE_DAY + OFFLINE_DROPS
            days_crown = FORM_COST["皇冠"] / total
            days_skill = SKILL_TOTAL / total
            print(f"{an:<10}{main:>10.0f}{total:>10.0f}{days_crown:>11.1f}天{days_skill:>12.1f}天")
        print()
    print("对照：若完全不玩潮涌井（只主玩法+离线）")
    for rname, rate in RATE.items():
        print(f"  {rname}: 皇冠需 {FORM_COST['皇冠']/(rate*15+OFFLINE_DROPS):.1f}天(中画像), "
              f"全技能需 {SKILL_TOTAL/(rate*15+OFFLINE_DROPS):.1f}天")

if __name__ == "__main__":
    report()
