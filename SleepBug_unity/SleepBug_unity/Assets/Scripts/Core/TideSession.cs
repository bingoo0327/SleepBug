using UnityEngine;

/// <summary>
/// 潮涌井会话开关：是否挡住主玩法。
/// 潮涌井全天开放，编辑器与真机一致，不再按时段开关。
/// </summary>
public static class TideSession
{
    public static bool BlocksMain =>
        TideCurtainPanel.IsOpen || TideSkillPanel.IsOpen || TidePegPlay.IsPlaying;

    /// <summary>全天开放，恒为 true（保留接口供外部判断）。</summary>
    public static bool PlayHoursOpen => true;

    public static string WindowHint()
    {
        return "潮涌井已开放";
    }
}
