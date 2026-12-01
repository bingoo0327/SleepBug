using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Play 内自动验收：奇观（弹窗后再下方剪影）+ 小虾图鉴计数 + 图鉴页签。
/// 放 Temp/SleepBugAccept.flag 后，会进 Play（若未在播）并写 Temp/SleepBugAcceptReport.txt。
/// </summary>
[InitializeOnLoad]
public static class SleepBugAcceptCheck
{
    const string Flag = "Temp/SleepBugAccept.flag";
    const string Report = "Temp/SleepBugAcceptReport.txt";

    enum Phase
    {
        Off,
        WaitBoot,
        EnterCover,
        WaitGameplay,
        WonderKick,
        WonderToast,
        WonderWaitToast,
        WonderCheckSil,
        XiaCollect,
        XiaWaitFly,
        OpenCodex,
        TabBio,
        TabEvent,
        Done
    }

    static Phase _phase;
    static double _t;
    static bool _armed;
    static StringBuilder _log;
    static bool _passWonder;
    static bool _passXia;
    static bool _passTab;
    static bool _toastBusyOk;
    static bool _noSilDuringToast;
    static int _xiaBefore;
    static int _xiaExpect;
    static Transform _jelly;

    static SleepBugAcceptCheck()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlay;
    }

    static void OnPlay(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.ExitingPlayMode || s == PlayModeStateChange.EnteredEditMode)
            ResetRun();
    }

    static void ResetRun()
    {
        _phase = Phase.Off;
        _armed = false;
        _log = null;
    }

    static string Root(string rel)
    {
        return Path.Combine(Directory.GetCurrentDirectory(), rel);
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling) return;

        var flag = Root(Flag);
        if (!_armed)
        {
            if (!File.Exists(flag)) return;
            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Debug.Log("[Accept] 进入 Play 验收奇观 / 小虾 / 页签");
                EditorApplication.EnterPlaymode();
                return;
            }

            File.Delete(flag);
            _armed = true;
            _log = new StringBuilder();
            _passWonder = _passXia = _passTab = false;
            _toastBusyOk = _noSilDuringToast = false;
            _phase = Phase.WaitBoot;
            _t = EditorApplication.timeSinceStartup + 25.0;
            Line("begin");
        }

        if (!EditorApplication.isPlaying)
        {
            ResetRun();
            return;
        }

        double now = EditorApplication.timeSinceStartup;
        switch (_phase)
        {
            case Phase.WaitBoot:
                if (now < _t) return;
                _phase = Phase.EnterCover;
                break;

            case Phase.EnterCover:
            {
                var cover = Object.FindObjectOfType<BootstrapCover>();
                if (cover != null)
                    cover.SendMessage("ForceEnter", SendMessageOptions.DontRequireReceiver);
                Line("cover-force");
                _phase = Phase.WaitGameplay;
                _t = now + 8.0;
                break;
            }

            case Phase.WaitGameplay:
            {
                if (WonderDirector.I != null && XiaSwimmerFieldExists())
                {
                    _jelly = Follow();
                    Line("gameplay-live jelly=" + (_jelly != null));
                    _phase = Phase.WonderKick;
                    break;
                }
                if (now > _t)
                {
                    Line("FAIL wait gameplay director=" + (WonderDirector.I != null) +
                         " xia=" + XiaSwimmerFieldExists());
                    Finish(false);
                }
                break;
            }

            case Phase.WonderKick:
            {
                var saltsnow = Resources.Load<Texture2D>("UI/Wonders/wonder_mn_saltsnow");
                Line("saltsnow-tex=" + (saltsnow != null));
                var e = WonderCodex.Find("wonder_sl_reefflat");
                if (e.Id == null && WonderCodex.Entries.Length > 0)
                    e = WonderCodex.Entries[0];
                WonderDirector.I.DebugForceEncounter(e);
                Line("wonder-kick " + e.Id);
                _phase = Phase.WonderToast;
                _t = now + 0.35;
                break;
            }

            case Phase.WonderToast:
            {
                bool busy = SurfaceWonder.IsBusy;
                int sil = CountSil();
                _toastBusyOk = busy;
                _noSilDuringToast = sil == 0;
                Line("toast busy=" + busy + " sil=" + sil);
                _phase = Phase.WonderWaitToast;
                _t = now + 14.0;
                break;
            }

            case Phase.WonderWaitToast:
            {
                if (SurfaceWonder.IsBusy)
                {
                    if (now > _t)
                    {
                        Line("FAIL toast timeout");
                        Finish(false);
                    }
                    return;
                }
                Line("toast-done");
                _phase = Phase.WonderCheckSil;
                _t = now + 0.85;
                break;
            }

            case Phase.WonderCheckSil:
            {
                if (now < _t) return;
                var sil = Object.FindObjectOfType<WonderSilhouetteField>();
                _jelly = Follow();
                bool below = false;
                if (sil != null && _jelly != null)
                    below = sil.transform.position.y < _jelly.position.y - 0.4f;
                _passWonder = _toastBusyOk && _noSilDuringToast && sil != null && below &&
                              Resources.Load<Texture2D>("UI/Wonders/wonder_mn_saltsnow") != null;
                Line("sil=" + (sil != null) + " below=" + below +
                     (sil != null && _jelly != null
                         ? " dy=" + (_jelly.position.y - sil.transform.position.y).ToString("0.00")
                         : ""));
                Capture("accept_wonder.png");
                _phase = Phase.XiaCollect;
                break;
            }

            case Phase.XiaCollect:
            {
                var save = SleepBugSave.Ensure();
                _xiaBefore = save != null ? save.GetXiaMeetCount() : 0;
                var xia = Object.FindObjectOfType<XiaSwimmerField>();
                bool hit = false;
                if (xia != null)
                {
                    var cam = Camera.main;
                    var cruises = Object.FindObjectsOfType<Transform>();
                    for (int i = 0; i < cruises.Length; i++)
                    {
                        var tr = cruises[i];
                        if (tr == null || !tr.name.StartsWith("XiaCruise_")) continue;
                        if (cam == null) break;
                        var sp = cam.WorldToScreenPoint(tr.position);
                        hit = xia.TryCollectAt(sp);
                        Line("xia-hit " + hit + " " + tr.name);
                        break;
                    }
                }
                if (!hit)
                {
                    save?.NotifyXiaCollected(1);
                    Line("xia-fallback-notify");
                    _xiaExpect = _xiaBefore + 1;
                    _phase = Phase.OpenCodex;
                }
                else
                {
                    _xiaExpect = _xiaBefore + 1;
                    _phase = Phase.XiaWaitFly;
                    _t = now + 1.0;
                }
                break;
            }

            case Phase.XiaWaitFly:
                if (now < _t) return;
                _phase = Phase.OpenCodex;
                break;

            case Phase.OpenCodex:
            {
                MorphShopPanel.Open();
                _phase = Phase.TabBio;
                _t = now + 0.7;
                break;
            }

            case Phase.TabBio:
            {
                if (now < _t) return;
                var shell = UiModalHost.Shell;
                bool bioOn = shell != null && shell.tab0Underline != null &&
                             shell.tab0Underline.gameObject.activeSelf;
                bool evOff = shell != null && (shell.tab1Underline == null ||
                                               !shell.tab1Underline.gameObject.activeSelf);
                bool bioBright = shell != null && shell.tab0Label != null &&
                                 shell.tab0Label.color.a > 0.7f;
                bool evDim = shell != null && shell.tab1Label != null &&
                             shell.tab1Label.color.a < 0.55f;
                Line("tab-bio underline0=" + bioOn + " underline1off=" + evOff +
                     " a0=" + (shell != null && shell.tab0Label != null ? shell.tab0Label.color.a : -1) +
                     " a1=" + (shell != null && shell.tab1Label != null ? shell.tab1Label.color.a : -1));
                Capture("accept_tab_bio.png");
                bool bioOk = bioOn && evOff && bioBright && evDim;
                if (shell != null && shell.tab1Button != null)
                    shell.tab1Button.onClick.Invoke();
                _phase = Phase.TabEvent;
                _t = now + 0.55;
                // stash bioOk in _passTab temporarily as AND later
                if (!bioOk) _passTab = false;
                else _passTab = true;
                break;
            }

            case Phase.TabEvent:
            {
                if (now < _t) return;
                var shell = UiModalHost.Shell;
                bool evOn = shell != null && shell.tab1Underline != null &&
                            shell.tab1Underline.gameObject.activeSelf;
                bool bioOff = shell != null && (shell.tab0Underline == null ||
                                                !shell.tab0Underline.gameObject.activeSelf);
                bool evBright = shell != null && shell.tab1Label != null &&
                                shell.tab1Label.color.a > 0.7f;
                bool bioDim = shell != null && shell.tab0Label != null &&
                              shell.tab0Label.color.a < 0.55f;
                var xiaRow = GameObject.Find("Codex_xia");
                string xiaTitle = "";
                string xiaStatus = "";
                bool noIcon = true;
                if (xiaRow != null)
                {
                    var row = xiaRow.GetComponent<MorphShopListRowView>();
                    if (row != null)
                    {
                        xiaTitle = row.nameText != null ? row.nameText.text : "";
                        xiaStatus = row.statusText != null ? row.statusText.text : "";
                        noIcon = row.iconFace == null || !row.iconFace.gameObject.activeInHierarchy;
                    }
                }
                int meet = SleepBugSave.I != null ? SleepBugSave.I.GetXiaMeetCount() : -1;
                _passXia = meet >= _xiaExpect && xiaTitle.Contains("荧光小虾") &&
                           xiaStatus.Contains("遇见") && noIcon;
                _passTab = _passTab && evOn && bioOff && evBright && bioDim;
                Line("tab-event underline1=" + evOn + " underline0off=" + bioOff +
                     " xiaTitle=" + xiaTitle + " status=" + xiaStatus +
                     " meet=" + meet + " noIcon=" + noIcon);
                Capture("accept_tab_event.png");
                Finish(_passWonder && _passXia && _passTab);
                break;
            }
        }
    }

    static bool XiaSwimmerFieldExists()
    {
        return Object.FindObjectOfType<XiaSwimmerField>() != null;
    }

    static Transform Follow()
    {
        var j = Object.FindObjectOfType<JellyViewController>();
        if (j != null && j.Jelly != null) return j.Jelly;
        return null;
    }

    static int CountSil()
    {
        return Object.FindObjectsOfType<WonderSilhouetteField>().Length;
    }

    static void Capture(string file)
    {
        try
        {
            ScreenCapture.CaptureScreenshot(Path.Combine("Temp", file));
            Line("shot " + file);
        }
        catch (System.Exception e)
        {
            Line("shot-fail " + e.Message);
        }
    }

    static void Line(string s)
    {
        if (_log == null) _log = new StringBuilder();
        _log.AppendLine(s);
        Debug.Log("[Accept] " + s);
    }

    static void Finish(bool allOk)
    {
        Line("wonder=" + _passWonder + " xia=" + _passXia + " tab=" + _passTab);
        Line(allOk ? "PASS" : "FAIL");
        try
        {
            var path = Root(Report);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, _log.ToString());
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Accept] write report: " + e.Message);
        }
        ResetRun();
    }
}
