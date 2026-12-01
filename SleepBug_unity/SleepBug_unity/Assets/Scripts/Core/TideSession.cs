using System;
using UnityEngine;

/// <summary>
/// 潮涌井会话开关：白天入口窗口、是否挡住主玩法。
/// 编辑器内全天可玩，方便并行开发；真机仍限 07:00–23:00。
/// </summary>
public static class TideSession
{
    public const int HourOpen = 7;
    public const int HourClose = 23;

    public static bool BlocksMain =>
        TideCurtainPanel.IsOpen || TideSkillPanel.IsOpen || TidePegPlay.IsPlaying;

    public static bool PlayHoursOpen
    {
        get
        {
#if UNITY_EDITOR
            return true;
#else
            int h = DateTime.Now.Hour;
            return h >= HourOpen && h < HourClose;
#endif
        }
    }

    public static string WindowHint()
    {
        if (PlayHoursOpen) return "白天潮涌已开";
        return "入口 " + HourOpen.ToString("00") + ":00–" + HourClose.ToString("00") + ":00 · 夜间可开技能库";
    }
}
