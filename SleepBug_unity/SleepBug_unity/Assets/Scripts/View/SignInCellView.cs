using UnityEngine;
using UnityEngine.UI;

/// <summary>签到七格中的单格视图引用。</summary>
public class SignInCellView : MonoBehaviour
{
    public const string IconDropRes = "S_DropDot";
    public const string IconSkinSlotRes = "S_IconSkinSlot";
    public const string IconMusicRes = "Codex/T_CodexBio_Music";

    public Image plate;
    public Image glow;
    public Image icon;
    public Text dayText;
    public Text rewardText;
    public Text stateText;

    // 七格统一用 S_CardSel Sliced 细框（低 alpha，填充与描边同 alpha 无法分离），按状态分档框亮度。
    static readonly Color PlateIdle = new Color(0.62f, 0.72f, 0.82f, 0.12f);
    static readonly Color PlateToday = new Color(0.82f, 0.96f, 1f, 0.26f);
    static readonly Color PlateClaimed = new Color(0.62f, 0.78f, 0.78f, 0.14f);
    static readonly Color PlateMissed = new Color(0.62f, 0.78f, 0.88f, 0.14f);
    static readonly Color PlateLocked = new Color(0.45f, 0.52f, 0.58f, 0.10f);

    // 仅未到（Locked）图标压暗变灰；Today / Claimed / Missed / Idle 一律亮白原色。
    static readonly Color IconClear = new Color(1f, 1f, 1f, 1f);
    static readonly Color IconLocked = new Color(0.34f, 0.40f, 0.46f, 0.28f);

    static readonly Color GlowTint = new Color(0.60f, 0.90f, 1f, 1f);
    const float GlowIdleAlpha = 0.34f;
    const float GlowTodayAlpha = 0.64f;
    const float GlowMissedAlpha = 0.20f;
    const float GlowClaimedAlpha = 0.10f;
    const float GlowLockedAlpha = 0.08f;

    static readonly Color InkOn = new Color(0.91f, 0.957f, 1f, 0.95f);
    static readonly Color InkQuiet = new Color(0.62f, 0.72f, 0.82f, 0.55f);
    static readonly Color InkDim = new Color(0.44f, 0.52f, 0.58f, 0.50f);
    static readonly Color InkMissedReward = new Color(0.62f, 0.78f, 0.88f, 0.95f);
    static readonly Color AccentToday = new Color(0.64f, 0.96f, 1f, 1f);
    static readonly Color AccentGold = new Color(0.78f, 0.725f, 0.522f, 1f);
    static readonly Color AccentMissed = new Color(0.62f, 0.78f, 0.88f, 0.95f);
    static readonly Color AccentClaimed = new Color(0.62f, 0.78f, 0.78f, 0.75f);

    public void Bind(int day, string rewardLabel, string stateLabel, CellState state,
        SignInRewardType rewardType, string formId)
    {
        if (dayText != null) dayText.text = "第" + day + "天";
        if (rewardText != null) rewardText.text = rewardLabel ?? "";
        if (stateText != null) stateText.text = stateLabel ?? "";

        bool specialReward = rewardType != SignInRewardType.Drops;
        ApplyIcon(rewardType, formId);

        Color plateColor;
        Color iconColor;
        float glowAlpha;
        Color dayColor;
        Color rewardColor;
        Color stateColor;
        switch (state)
        {
            case CellState.Today:
                plateColor = PlateToday;
                iconColor = IconClear;
                glowAlpha = GlowTodayAlpha;
                dayColor = AccentToday;
                rewardColor = InkOn;
                stateColor = AccentToday;
                break;
            case CellState.Claimed:
                plateColor = PlateClaimed;
                iconColor = IconClear;
                glowAlpha = GlowClaimedAlpha;
                dayColor = InkQuiet;
                rewardColor = AccentClaimed;
                stateColor = AccentClaimed;
                break;
            case CellState.Missed:
                plateColor = PlateMissed;
                iconColor = IconClear;
                glowAlpha = GlowMissedAlpha;
                dayColor = AccentMissed;
                rewardColor = InkMissedReward;
                stateColor = AccentMissed;
                break;
            case CellState.Locked:
                plateColor = PlateLocked;
                iconColor = IconLocked;
                glowAlpha = GlowLockedAlpha;
                dayColor = InkDim;
                rewardColor = InkDim;
                stateColor = InkDim;
                break;
            default:
                plateColor = PlateIdle;
                iconColor = IconClear;
                glowAlpha = GlowIdleAlpha;
                dayColor = AccentGold;
                rewardColor = InkOn;
                stateColor = InkQuiet;
                break;
        }

        // 皮肤格（Turtle / Mofang）Holo 幻彩线框卡所有状态均保持亮白原色，
        // 不随 Locked 压灰蓝低透明；底板/文字/glow 仍按状态分档。水滴格维持 Locked 压灰规则。
        if (specialReward) iconColor = IconClear;

        // 特殊奖励格（D7 魔方/皮肤占位）同其他格一致，按自身状态套对应细框。
        if (plate != null) plate.color = plateColor;
        if (icon != null) icon.color = iconColor;
        if (glow != null)
        {
            bool showGlow = state == CellState.Today || specialReward;
            glow.color = new Color(GlowTint.r, GlowTint.g, GlowTint.b, glowAlpha);
            if (glow.gameObject.activeSelf != showGlow)
                glow.gameObject.SetActive(showGlow);
        }
        if (dayText != null) dayText.color = dayColor;
        if (rewardText != null) rewardText.color = rewardColor;
        if (stateText != null) stateText.color = stateColor;
    }

    void ApplyIcon(SignInRewardType rewardType, string formId)
    {
        if (icon == null) return;

        // 皮肤格复刻图鉴 Holo 幻彩线框卡：白图 quad + 缓存材质（_MaskTex 提供线框），铺满图标框。
        if (rewardType != SignInRewardType.Drops && IsHoloSkinForm(formId))
        {
            var holo = SleepBugShaders.CodexHolo(formId);
            if (holo != null)
            {
                icon.material = holo;
                icon.sprite = UiSlices.White();
                icon.preserveAspect = false;
                if (!icon.gameObject.activeSelf) icon.gameObject.SetActive(true);
                return;
            }
        }

        // 音乐奖励格：通用音乐徽章，清掉可能残留的 Holo 材质；缺图时隐藏避免空图占位。
        if (rewardType == SignInRewardType.Music)
        {
            icon.material = null;
            icon.preserveAspect = true;
            if (!UiSlices.Has(IconMusicRes))
            {
                icon.sprite = null;
                if (icon.gameObject.activeSelf) icon.gameObject.SetActive(false);
            }
            else
            {
                icon.sprite = UiSlices.Get(IconMusicRes);
                if (!icon.gameObject.activeSelf) icon.gameObject.SetActive(true);
            }
            return;
        }

        // 水滴格 / 占位格：默认 Sprite 材质，清掉可能残留的 Holo 材质。
        string res = rewardType == SignInRewardType.Drops ? IconDropRes : IconSkinSlotRes;
        icon.material = null;
        icon.preserveAspect = true;
        if (!UiSlices.Has(res))
        {
            icon.sprite = null;
            if (icon.gameObject.activeSelf) icon.gameObject.SetActive(false);
        }
        else
        {
            icon.sprite = UiSlices.Get(res);
            if (!icon.gameObject.activeSelf) icon.gameObject.SetActive(true);
        }
    }

    static bool IsHoloSkinForm(string formId)
    {
        return formId == "Turtle" || formId == SignInRewardConfig.MofangFormId;
    }

    public enum CellState
    {
        Idle = 0,
        Today = 1,
        Claimed = 2,
        Missed = 3,
        Locked = 4,
    }
}
