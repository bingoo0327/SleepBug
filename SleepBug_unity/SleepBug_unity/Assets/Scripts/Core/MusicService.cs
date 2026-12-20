using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 背景音乐收藏与选用（静态，仿 MorphShop 范式）。
/// 曲目：default（自带，深海摇篮曲）/ guzheng（首周签到 D3，古筝流水）/ streambird（第二周签到 D3，流水鸟鸣）。
/// 持久化：sb_music_owned（逗号分隔 Id，初始含 default）、sb_music_current（当前选用 Id，初始 default）。
/// 未知/已下架 Id 一律回退 default。
/// </summary>
public static class MusicService
{
    public const string DefaultId = "default";
    public const string IdGuzheng = "guzheng";
    public const string IdStreambird = "streambird";

    const string PrefOwned = "sb_music_owned";
    const string PrefCurrent = "sb_music_current";

    public struct Track
    {
        public string Id;
        public string Name;
        /// <summary>Resources 路径；default 走 SleepBugAudio.LoadMainBgm 回退链。</summary>
        public string ResourcePath;
        /// <summary>来源文案（未拥有时展示获取途径；已拥有时为来源标注）。</summary>
        public string SourceLabel;
        public bool IsDefault;
    }

    /// <summary>曲目登记表（顺序即音乐面板列表顺序）。</summary>
    public static readonly Track[] Tracks =
    {
        new Track
        {
            Id = DefaultId,
            Name = "深海摇篮曲",
            ResourcePath = SleepBugAssets.AmbWhispers,
            SourceLabel = "自带",
            IsDefault = true,
        },
        new Track
        {
            Id = IdGuzheng,
            Name = "古筝流水",
            ResourcePath = SleepBugAssets.AmbBgmGuzheng,
            SourceLabel = "首周签到第 3 天",
            IsDefault = false,
        },
        new Track
        {
            Id = IdStreambird,
            Name = "流水鸟鸣",
            ResourcePath = SleepBugAssets.AmbBgmStreambird,
            SourceLabel = "第二周签到第 3 天",
            IsDefault = false,
        },
    };

    static HashSet<string> _owned;
    static string _current;
    static bool _loaded;

    /// <summary>全部曲目（拷贝数组，防止外部改动登记表）。</summary>
    public static Track[] Catalog()
    {
        var copy = new Track[Tracks.Length];
        System.Array.Copy(Tracks, copy, Tracks.Length);
        return copy;
    }

    /// <summary>按 Id 查曲目；未知/已下架 Id 回退 default。</summary>
    public static Track Find(string id)
    {
        int i = FindIndex(id);
        return i >= 0 ? Tracks[i] : Tracks[0];
    }

    /// <summary>曲目显示名；未知 Id 回退 default 显示名。</summary>
    public static string NameOf(string id)
    {
        return Find(id).Name;
    }

    static int FindIndex(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < Tracks.Length; i++)
            if (Tracks[i].Id == id) return i;
        return -1;
    }

    static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        _owned = new HashSet<string>();
        var raw = PlayerPrefs.GetString(PrefOwned, DefaultId);
        var parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            var p = parts[i].Trim();
            if (p.Length > 0 && FindIndex(p) >= 0) _owned.Add(p);
        }
        _owned.Add(DefaultId);

        _current = PlayerPrefs.GetString(PrefCurrent, DefaultId);
        if (FindIndex(_current) < 0 || !_owned.Contains(_current))
            _current = DefaultId;
        PlayerPrefs.SetString(PrefOwned, JoinOwned());
        PlayerPrefs.SetString(PrefCurrent, _current);
        PlayerPrefs.Save();
    }

    static string JoinOwned()
    {
        var ordered = new List<string>(Tracks.Length);
        for (int i = 0; i < Tracks.Length; i++)
        {
            if (_owned != null && _owned.Contains(Tracks[i].Id))
                ordered.Add(Tracks[i].Id);
        }
        return string.Join(",", ordered.ToArray());
    }

    static void SaveOwned()
    {
        PlayerPrefs.SetString(PrefOwned, JoinOwned());
        PlayerPrefs.Save();
    }

    static void SaveCurrent()
    {
        PlayerPrefs.SetString(PrefCurrent, _current);
        PlayerPrefs.Save();
    }

    public static bool IsOwned(string id)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(id) || FindIndex(id) < 0) return false;
        return _owned.Contains(id);
    }

    /// <summary>幂等授予：写入 owned 并落盘；返回 true 表示本次新获得。</summary>
    public static bool Grant(string id)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(id) || FindIndex(id) < 0) return false;
        if (_owned.Contains(id)) return false;
        _owned.Add(id);
        SaveOwned();
        Debug.Log("[MusicService] 获得曲目：" + id + " (" + NameOf(id) + ")");
        SleepBugTrack.TrackEvent("music_unlock", "signin", 0, "music", 1, 0, 0, id);
        return true;
    }

    /// <summary>当前选用曲目 Id；未拥有/未知回退 default。</summary>
    public static string CurrentId()
    {
        EnsureLoaded();
        if (FindIndex(_current) < 0 || !_owned.Contains(_current))
        {
            _current = DefaultId;
            SaveCurrent();
        }
        return _current;
    }

    /// <summary>切换当前选用曲目：校验已拥有后落盘并即时切歌。</summary>
    public static bool SetCurrent(string id)
    {
        EnsureLoaded();
        var track = Find(id);
        if (!_owned.Contains(track.Id)) return false;
        if (_current == track.Id) return true;
        SwitchCurrent(track.Id);
        SleepBugTrack.TrackEvent("music_select", "select", 0, "music", 0, 0, 0, track.Id);
        return true;
    }

    /// <summary>内部切歌：写入当前 Id、落盘并即时切 BGM；不触发埋点。</summary>
    static void SwitchCurrent(string id)
    {
        _current = id;
        SaveCurrent();
        if (SleepBugAudio.I != null)
            SleepBugAudio.I.ApplyBgmTrack(_current);
    }

    /// <summary>调试专用：解锁登记表内全部曲目并落盘；不触发 music_unlock 埋点。</summary>
    public static void DebugUnlockAll()
    {
        EnsureLoaded();
        for (int i = 0; i < Tracks.Length; i++)
            _owned.Add(Tracks[i].Id);
        SaveOwned();
    }

    /// <summary>调试专用：校验已拥有后切歌并即时生效；不触发 music_select 埋点。未知/未拥有返回 false。</summary>
    public static bool DebugSetCurrent(string id)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(id) || FindIndex(id) < 0) return false;
        if (!_owned.Contains(id)) return false;
        if (_current == id) return true;
        SwitchCurrent(id);
        return true;
    }

    /// <summary>调试专用：重置音乐拥有/选用态（复用 ResetProgress，不上报埋点）。</summary>
    public static void DebugResetMusic()
    {
        ResetProgress();
    }

    /// <summary>重置音乐拥有/选用态：仅保留默认曲目。</summary>
    public static void ResetProgress()
    {
        EnsureLoaded();
        _owned.Clear();
        _owned.Add(DefaultId);
        _current = DefaultId;
        PlayerPrefs.SetString(PrefOwned, DefaultId);
        PlayerPrefs.SetString(PrefCurrent, DefaultId);
        PlayerPrefs.Save();
        if (SleepBugAudio.I != null)
            SleepBugAudio.I.ApplyBgmTrack(DefaultId);
    }
}
