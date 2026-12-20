/// <summary>
/// 运行时 Resources 路径。美术源文件（FBX）在 Assets/Art，不进 Resources。
/// 命名见 .cursor/rules/naming-assets.mdc
/// </summary>
public static class SleepBugAssets
{
    public const string JellyPrefab = "Characters/ShuiMu/ShuiMu";
    public const string JellyController = "Characters/ShuiMu/ShuiMu";
    public const string JellyUpClip = "ShuiMu_Up";
    public const string JellyChargeClip = "ShuiMu_Charge";
    public const string BubbleSprite = "UI/T_Bubble";
    public const string SnowSprite = "UI/T_SnowDot";
    public const string JellyGlow = "UI/T_JellyGlow";
    /// <summary>主玩法体积光柱（Default 贴图，勿改成 Sprite）。</summary>
    public const string GlowBeam = "VFX/T_GlowBeam";
    /// <summary>背景巡游鱼 Prefab（带游泳循环）。回退可加载同目录 FBX。</summary>
    public const string BigFish = "Characters/BigFish/BigFishSilhouette";
    public const string BigFishFbxFallback = "Characters/BigFish/BigFish";
    /// <summary>深海荧光小虾。</summary>
    public const string Xia = "Characters/Xia/Xia";
    public const string XiaFbxFallback = "Characters/Xia/Xia";
    public const string AmbWhispers = "Audio/Amb/amb_bgm";
    /// <summary>主 BGM 回退（旧资源名）。</summary>
    public const string AmbWhispersFallback = "Audio/Amb/amb_whispers_of_the_night";
    /// <summary>音乐收藏曲目：古筝流水（首周签到 D3）。</summary>
    public const string AmbBgmGuzheng = "Audio/Amb/bgm_g_guzheng";
    /// <summary>音乐收藏曲目：流水鸟鸣（第二周签到 D3）。</summary>
    public const string AmbBgmStreambird = "Audio/Amb/bgm_h_streambird";
    /// <summary>潮涌井小玩法 BGM。</summary>
    public const string AmbTide = "Audio/Amb/amb_tide";
    public const string AmbWater = "Audio/Amb/amb_water";
    /// <summary>待机呼吸循环氛围（主角色 Idle 时轻叠）。</summary>
    public const string AmbIdleBreath = "Audio/Amb/amb_idle";

    // ── 音效（Resources/Audio/Sfx/）───────────────────────────────────────
    // 说明：sb_* 开头的这批素材是本工程原创 DSP 合成的（_tools/sfx_gen），
    //       无第三方版权；旧的 sfx_* 第三方素材一律保留作缺失回退，不删不改名。
    /// <summary>UI 按钮点击。</summary>
    public const string SfxUi = "Audio/Sfx/sb_ui_tap";
    /// <summary>水滴落下 / 点击光圈（原 sfx_drop）。</summary>
    public const string SfxDrop = "Audio/Sfx/sb_water_drop";
    /// <summary>拾取软物（垃圾 / 水滴收集）。</summary>
    public const string SfxPick = "Audio/Sfx/sb_pick_soft";
    /// <summary>垃圾点中瞬间反馈（水晶叮）；缺失回退水滴音。</summary>
    public const string SfxTrashChime = "Audio/Sfx/sb_trash_chime";
    /// <summary>潮涌弹球撞柱 / 分裂球生成的撞击音。</summary>
    public const string SfxPeg = "Audio/Sfx/sb_peg_btn";
    /// <summary>技能生成 / 贴柱。</summary>
    public const string SfxSkill = "Audio/Sfx/sb_skill_bloom";
    /// <summary>技能命中（分裂 / 琥珀落点）。</summary>
    public const string SfxHit = "Audio/Sfx/sb_hit_soft";
    /// <summary>技能爆炸。</summary>
    public const string SfxBurst = "Audio/Sfx/sb_burst_soft";
    /// <summary>垃圾×3 合成技能。</summary>
    public const string SfxMerge = "Audio/Sfx/sb_merge_soft";
    /// <summary>得分 / 金球拾取。</summary>
    public const string SfxScore = "Audio/Sfx/sb_score_soft";
    /// <summary>结算完成。</summary>
    public const string SfxComplete = "Audio/Sfx/sb_complete_soft";
    /// <summary>三选一技能弹窗出场音（独立于通用 UI 音）。</summary>
    public const string SfxPickOpen = "Audio/Sfx/sb_pick_open";
    /// <summary>宝箱水滴入账滴答音（2.064s，20 次等距滴答，约 0.10s 一次）。</summary>
    public const string SfxDropTick = "Audio/Sfx/sfx_wheel_tick";

    /// <summary>旧场景点击库：sfx_click_01 …（点击光圈已改用 sfx_drop）。</summary>
    public const string SfxClickPrefix = "Audio/Sfx/sfx_click_";
    public const int SfxClickCount = 5;
    /// <summary>Charge 态音效；没有专用文件时 SleepBugAudio 回退 sfx_pulse_long。</summary>
    public const string SfxCharge = "Audio/Sfx/sfx_charge";
    /// <summary>Up 态音效；没有专用文件时 SleepBugAudio 回退 sfx_pulse。</summary>
    public const string SfxUp = "Audio/Sfx/sfx_up";
    /// <summary>水母反应态（Idle2/Idle3）一次性音。</summary>
    public const string SfxReactShuimu = "Audio/Sfx/sb_react_shuimu";
    /// <summary>小章鱼反应态一次性音。</summary>
    public const string SfxReactZhangyu = "Audio/Sfx/sb_react_zhangyu";
    /// <summary>螃蟹反应态一次性音。</summary>
    public const string SfxReactPangxie = "Audio/Sfx/sb_react_pangxie";
    /// <summary>炮弹水母反应态一次性音。</summary>
    public const string SfxReactCannon = "Audio/Sfx/sb_react_cannon";
    /// <summary>皇冠水母反应态一次性音。</summary>
    public const string SfxReactCrown = "Audio/Sfx/sb_react_crown";
    /// <summary>反应感叹号提示音（全局统一，不按角色分化）。</summary>
    public const string SfxUiAlert = "Audio/Sfx/sb_ui_alert";
    /// <summary>反应头顶表情随机池（Resources/UI，运行时随机抽一张）。</summary>
    public static readonly string[] AlertSpritePool = {
        "UI/T_AlertMark_00", "UI/T_AlertMark_01", "UI/T_AlertMark_02",
        "UI/T_AlertMark_03", "UI/T_AlertMark_04", "UI/T_AlertMark_05",
        "UI/T_AlertMark_06", "UI/T_AlertMark_07", "UI/T_AlertMark_08",
        "UI/T_AlertMark_09"
    };

    /// <summary>广告漂浮物 Prefab：Resources/Environment/AdFloat/{TV|Box}</summary>
    public static string AdFloatPrefab(string id)
    {
        return "Environment/AdFloat/" + id;
    }

    /// <summary>垃圾 Prefab：Resources/Environment/Trash/{PlasticBottle|Can|Bag|DriftBottle}</summary>
    public static string TrashPrefab(string kindId)
    {
        switch (kindId)
        {
            case "bottle": return "Environment/Trash/PlasticBottle";
            case "can": return "Environment/Trash/Can";
            case "bag": return "Environment/Trash/Bag";
            case "driftBottle": return "Environment/Trash/DriftBottle";
            case "net": return "Environment/Trash/DriftBottle"; // 旧 id 兼容
            default: return "Environment/Trash/" + kindId;
        }
    }

    /// <summary>
    /// 深度奇观剪影 PNG 目录：Resources/UI/Wonders/。
    /// 规范：每张正方 <b>512×512</b>（透明底），贴到单位方片上不变形。
    /// </summary>
    public const string WonderSilhouetteDir = "UI/Wonders/";
    /// <summary>深度奇观剪影资源路径（Resources.Load）。文件名 = wonderId，尺寸 512×512。</summary>
    public static string WonderSilhouette(string wonderId) => WonderSilhouetteDir + wonderId;
}
