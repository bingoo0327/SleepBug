#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 进 Play 时强制取消编辑器静音。
///
/// 注意区分两个喇叭：
/// - Scene 视图喇叭：只影响「在 Scene 里听」，Play 时常灰掉点不了，与游戏出声无关。
/// - Game 视图喇叭 / EditorUtility.audioMasterMute：才是 Play 时能不能听见游戏声。
/// Device Simulator 没有 Game 喇叭，所以用本菜单强制打开。
/// </summary>
[InitializeOnLoad]
static class SleepBugUnmuteGameView
{
    static SleepBugUnmuteGameView()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.delayCall += ForceUnmuteEditorAudio;
        EditorApplication.delayCall += () =>
        {
            EditorApplication.delayCall += ForceUnmuteEditorAudio;
        };
    }

    [MenuItem("SleepBug/工具/强制开启编辑器声音", false, 5)]
    public static void ForceUnmuteEditorAudio()
    {
        try
        {
            EditorUtility.audioMasterMute = false;
            UnmuteAllGameViews();
            TryEnableSceneAudioToggle();

            AudioListener.pause = false;
            // 首屏期间音量归首屏独占，这里不抢（见 BootstrapCover.Suspending）
            if (!BootstrapCover.Suspending &&
                (!Application.isPlaying || SleepBugAudio.I == null || !SleepBugAudio.I.Muted))
                AudioListener.volume = 1f;

            Debug.Log("[SleepBug] 已强制开启编辑器声音（audioMasterMute=false）。");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("取消编辑器静音失败：" + e.Message);
        }
    }

    [MenuItem("SleepBug/工具/播放诊断蜂鸣", false, 6)]
    public static void MenuBeep()
    {
        ForceUnmuteEditorAudio();
        if (!Application.isPlaying)
        {
            Debug.LogWarning("请先点 Play，再执行「播放诊断蜂鸣」。");
            return;
        }
        if (SleepBugAudio.I != null) SleepBugAudio.I.PlayDiagnosticBeep(1f);
        else Debug.LogWarning("SleepBugAudio 未初始化。");
    }

    static void UnmuteAllGameViews()
    {
        var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType == null) return;
        var windows = Resources.FindObjectsOfTypeAll(gameViewType);
        for (int i = 0; i < windows.Length; i++)
        {
            var view = windows[i] as EditorWindow;
            if (view == null) continue;

            var muted = gameViewType.GetProperty("muted",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (muted != null && muted.CanWrite)
            {
                muted.SetValue(view, false, null);
                continue;
            }

            var field = gameViewType.GetField("m_AudioMute", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?? gameViewType.GetField("m_MuteAudio", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null) field.SetValue(view, false);
        }
    }

    /// <summary>尽量打开 Scene 音频开关（失败可忽略，不影响 Game 出声）。</summary>
    static void TryEnableSceneAudioToggle()
    {
        var views = SceneView.sceneViews;
        for (int i = 0; i < views.Count; i++)
        {
            var sv = views[i] as SceneView;
            if (sv == null) continue;
            try
            {
                // 新版 API
                var prop = typeof(SceneView).GetProperty("audioPlay",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null && prop.CanWrite)
                {
                    prop.SetValue(sv, true, null);
                    continue;
                }
                var field = typeof(SceneView).GetField("m_AudioPlay", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null) field.SetValue(sv, true);
            }
            catch { /* Play 模式下 Scene 音频可能被锁，忽略 */ }
        }
    }
}
#endif
