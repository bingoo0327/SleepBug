using UnityEngine;

/// <summary>
/// 常驻试用到期监测：每秒检查一次 MorphShop 的临时试用时间戳。
/// 到期后清试用、按永久装备形态重生，并通知已打开的生物图鉴刷新横幅 / 列表。
/// 找不到水母或图鉴面板时静默跳过，不报错。
/// </summary>
public class MorphTrialWatcher : MonoBehaviour
{
    float _nextCheckAt;

    void Update()
    {
        if (Time.unscaledTime < _nextCheckAt) return;
        _nextCheckAt = Time.unscaledTime + 1f;

        if (!MorphShop.HasTrial) return;
        if (MorphShop.TrialRemainSeconds() > 0) return;

        MorphShop.ClearTrial();

        var jelly = Object.FindObjectOfType<JellyViewController>();
        if (jelly != null)
        {
            jelly.RespawnEquipped();
            MorphShopPanel.RebindFollowers(jelly);
        }

        MorphShopPanel.NotifyTrialChanged();
        Debug.Log("[MorphShop] 临时试用到期，已恢复永久装备形态");
    }
}
