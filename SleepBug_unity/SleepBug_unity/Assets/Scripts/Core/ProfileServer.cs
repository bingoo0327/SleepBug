using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 个人资料（昵称 + UID）客户端封装：云函数 sleepbugIdentity 的 getProfile / updateNickname。
/// 复用 RankServer 的云初始化与既有昵称缓存 sb_rank_nickname（成功后经 RankServer.CacheProfile 回写），
/// 新增 UID / 上次改名时间 / 本周剩余次数 / 下周重置时间 四个本地缓存键。
/// 改名次数限制只在服务端判定，客户端只展示服务端返回的 remaining / weekResetAt。
/// 编辑器 / 非微信平台：不调云函数，返回占位 UID DG00000000，不抛异常。
/// </summary>
public static class ProfileServer
{
    public const string PlaceholderUid = "DG00000000";
    public const string FallbackNickname = "深海旅人";
    public const int MinNicknameCodepoints = 2;
    public const int MaxNicknameCodepoints = 12;
    const float TimeoutSeconds = 10f;

    const string PrefUid = "sb_profile_uid";
    const string PrefLastNicknameAt = "sb_profile_last_nickname_at";
    const string PrefRemaining = "sb_profile_remaining";
    const string PrefWeekResetAt = "sb_profile_week_reset_at";

    [Serializable]
    class ProfileResponseDto
    {
        public bool ok = false;
        public bool changed = false;
        public string code = "";
        public string message = "";
        public string uid = "";
        public string nickname = "";
        public long lastNicknameAt = 0L;
        public int remaining = 0;
        public long weekResetAt = 0L;
    }

    public struct ProfileResult
    {
        public bool ok;
        public string uid;
        public string nickname;
        public long lastNicknameAt;
        public int remaining;
        public long weekResetAt;
    }

    public struct NicknameSubmitResult
    {
        public bool ok;
        public bool changed;
        public string code;
        public string message;
        public string uid;
        public string nickname;
        public long lastNicknameAt;
        public int remaining;
        public long weekResetAt;
    }

    public static string CachedUid => (PlayerPrefs.GetString(PrefUid, "") ?? "").Trim();

    public static long CachedLastNicknameAt
    {
        get
        {
            long v;
            return long.TryParse(PlayerPrefs.GetString(PrefLastNicknameAt, "0"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? Math.Max(0, v) : 0;
        }
    }

    public static int CachedRemaining => PlayerPrefs.GetInt(PrefRemaining, 1) >= 1 ? 1 : 0;

    public static long CachedWeekResetAt
    {
        get
        {
            long v;
            return long.TryParse(PlayerPrefs.GetString(PrefWeekResetAt, "0"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? Math.Max(0, v) : 0;
        }
    }

    /// <summary>本地缓存快照（离线展示用；昵称复用 RankServer 的 sb_rank_nickname）。</summary>
    public static ProfileResult LoadCachedProfile()
    {
        return new ProfileResult
        {
            ok = false,
            uid = CachedUid,
            nickname = RankServer.CachedNickname,
            lastNicknameAt = CachedLastNicknameAt,
            remaining = CachedRemaining,
            weekResetAt = CachedWeekResetAt,
        };
    }

    /// <summary>资料展示用 UID：为空时显示占位 UID。</summary>
    public static string DisplayUid(string uid)
    {
        string s = (uid ?? "").Trim();
        return s.Length > 0 ? s : PlaceholderUid;
    }

    // ——————————————————— 昵称规范化与校验（与服务端口径一致） ———————————————————

    static bool IsForbiddenCodepoint(int cp)
    {
        if (cp < 0x20) return true; // C0 控制字符
        if (cp >= 0x7F && cp <= 0x9F) return true; // DEL / C1 控制字符
        if (cp == 0x00AD || cp == 0x061C || cp == 0x180E) return true;
        if (cp >= 0x200B && cp <= 0x200F) return true; // 零宽 / LRM / RLM
        if (cp >= 0x202A && cp <= 0x202E) return true; // 双向嵌入 / 覆盖
        if (cp == 0x2028 || cp == 0x2029) return true; // 行 / 段分隔符
        if (cp >= 0x2060 && cp <= 0x206F) return true; // WJ / 不可见运算符 / 双向隔离
        if (cp == 0xFEFF) return true; // BOM / 零宽不换行空格
        return false;
    }

    /// <summary>过滤控制/零宽/双向控制字符并去首尾空格；不截断长度。</summary>
    public static string NormalizeNickname(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        var sb = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (char.IsHighSurrogate(c) && i + 1 < raw.Length && char.IsLowSurrogate(raw[i + 1]))
            {
                int cp = char.ConvertToUtf32(c, raw[i + 1]);
                if (!IsForbiddenCodepoint(cp))
                {
                    sb.Append(c);
                    sb.Append(raw[i + 1]);
                }
                i++;
                continue;
            }
            if (char.IsSurrogate(c)) continue; // 孤立代理项直接丢弃
            if (IsForbiddenCodepoint(c)) continue;
            sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    /// <summary>按 Unicode 码点计数（emoji 不算 2）。</summary>
    public static int CountCodepoints(string value)
    {
        if (string.IsNullOrEmpty(value)) return 0;
        int count = 0;
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsHighSurrogate(value[i]) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                i++;
            count++;
        }
        return count;
    }

    /// <summary>校验昵称：规范化后长度 2~12 个 Unicode 码点；超长/过短返回 false，不偷偷截断。</summary>
    public static bool ValidateNickname(string raw, out string normalized, out string error)
    {
        normalized = NormalizeNickname(raw);
        int count = CountCodepoints(normalized);
        if (count < MinNicknameCodepoints || count > MaxNicknameCodepoints)
        {
            error = "昵称需为 2~12 个字符";
            return false;
        }
        error = "";
        return true;
    }

    /// <summary>仅用于 UI 展示的超宽省略号裁剪，不改原始值/提交值。</summary>
    public static string TruncateForDisplay(string value, int maxCodepoints)
    {
        if (string.IsNullOrEmpty(value) || maxCodepoints <= 0) return value ?? "";
        if (CountCodepoints(value) <= maxCodepoints) return value;
        if (maxCodepoints == 1) return "…";
        var sb = new StringBuilder();
        int taken = 0;
        int limit = maxCodepoints - 1;
        for (int i = 0; i < value.Length && taken < limit;)
        {
            char c = value[i];
            if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
            {
                sb.Append(c);
                sb.Append(value[i + 1]);
                i += 2;
            }
            else
            {
                sb.Append(c);
                i++;
            }
            taken++;
        }
        sb.Append('…');
        return sb.ToString();
    }

    // ——————————————————— 云函数调用 ———————————————————

    /// <summary>拉取本人资料。失败 / 超时回调本地缓存快照（ok=false），不抛异常。</summary>
    public static void FetchProfile(Action<ProfileResult> onDone)
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        int reqId = ++_fetchSeq;
        _pendingFetchId = reqId;
        _pendingFetchDone = onDone;

        try
        {
            RankServer.EnsureCloudReady();
            var data = new Dictionary<string, object>
            {
                { "action", "getProfile" },
            };
            WX.cloud.CallFunction(new CallFunctionParam
            {
                name = SleepBugTrack.CloudFunctionName,
                data = data,
                success = res =>
                {
                    if (reqId != _pendingFetchId) return;
                    var parsed = ParseProfileResult(res != null ? res.result : null);
                    if (parsed.ok) SaveProfileCache(parsed);
                    else parsed = LoadCachedProfile();
                    CompleteFetch(reqId, parsed);
                },
                fail = res =>
                {
                    if (reqId != _pendingFetchId) return;
                    Debug.LogWarning("[ProfileServer] getProfile fail result=" + (res != null ? res.errMsg : "?"));
                    CompleteFetch(reqId, LoadCachedProfile());
                },
            });

            var host = ProfileServerHost.Ensure();
            if (host != null) host.ArmFetch(reqId, TimeoutSeconds, OnFetchTimeout);
            else CompleteFetch(reqId, LoadCachedProfile());
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ProfileServer] getProfile exception: " + e.Message);
            CompleteFetch(reqId, LoadCachedProfile());
        }
#else
        var cached = LoadCachedProfile();
        cached.ok = true;
        cached.uid = PlaceholderUid;
        Debug.Log("[ProfileServer][Editor] getProfile skipped, placeholder uid=" + cached.uid);
        onDone?.Invoke(cached);
#endif
    }

    /// <summary>提交昵称（客户端先做规范化与 2~12 码点校验，再由服务端判定周限）。</summary>
    public static void SubmitNickname(string rawNickname, Action<NicknameSubmitResult> onDone)
    {
        string normalized;
        string error;
        if (!ValidateNickname(rawNickname, out normalized, out error))
        {
            onDone?.Invoke(FailWithCache("invalid_nickname", error));
            return;
        }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        int reqId = ++_submitSeq;
        _pendingSubmitId = reqId;
        _pendingSubmitDone = onDone;

        try
        {
            RankServer.EnsureCloudReady();
            var data = new Dictionary<string, object>
            {
                { "action", "updateNickname" },
                { "nickname", normalized },
            };
            WX.cloud.CallFunction(new CallFunctionParam
            {
                name = SleepBugTrack.CloudFunctionName,
                data = data,
                success = res =>
                {
                    if (reqId != _pendingSubmitId) return;
                    var parsed = ParseSubmitResult(res != null ? res.result : null);
                    if (parsed.ok)
                    {
                        SaveProfileCache(new ProfileResult
                        {
                            ok = true,
                            uid = parsed.uid,
                            nickname = parsed.nickname,
                            lastNicknameAt = parsed.lastNicknameAt,
                            remaining = parsed.remaining,
                            weekResetAt = parsed.weekResetAt,
                        });
                    }
                    else if (parsed.code == "weekly_limit")
                    {
                        SaveAuthoritativeLimit(parsed.uid, parsed.weekResetAt);
                    }
                    CompleteSubmit(reqId, parsed);
                },
                fail = res =>
                {
                    if (reqId != _pendingSubmitId) return;
                    Debug.LogWarning("[ProfileServer] updateNickname fail result=" + (res != null ? res.errMsg : "?"));
                    CompleteSubmit(reqId, NetworkFail());
                },
            });

            var host = ProfileServerHost.Ensure();
            if (host != null) host.ArmSubmit(reqId, TimeoutSeconds, OnSubmitTimeout);
            else CompleteSubmit(reqId, NetworkFail());
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ProfileServer] updateNickname exception: " + e.Message);
            CompleteSubmit(reqId, NetworkFail());
        }
#else
        Debug.Log("[ProfileServer][Editor] updateNickname skipped nickname=" + normalized);
        onDone?.Invoke(EditorFail());
#endif
    }

    static void SaveProfileCache(ProfileResult r)
    {
        bool dirty = false;
        string uid = (r.uid ?? "").Trim();
        if (uid.Length > 0 && CachedUid != uid)
        {
            PlayerPrefs.SetString(PrefUid, uid);
            dirty = true;
        }
        // 复用既有昵称缓存键 sb_rank_nickname（空串不覆盖已有值）。
        if (!string.IsNullOrEmpty(r.nickname))
        {
            string before = RankServer.CachedNickname;
            RankServer.CacheProfile(r.nickname, "");
            if (RankServer.CachedNickname != before) dirty = true;
        }
        string lastStr = Math.Max(0, r.lastNicknameAt).ToString(CultureInfo.InvariantCulture);
        if (PlayerPrefs.GetString(PrefLastNicknameAt, "0") != lastStr)
        {
            PlayerPrefs.SetString(PrefLastNicknameAt, lastStr);
            dirty = true;
        }
        int rem = r.remaining >= 1 ? 1 : 0;
        if (PlayerPrefs.GetInt(PrefRemaining, 1) != rem)
        {
            PlayerPrefs.SetInt(PrefRemaining, rem);
            dirty = true;
        }
        string resetStr = Math.Max(0, r.weekResetAt).ToString(CultureInfo.InvariantCulture);
        if (PlayerPrefs.GetString(PrefWeekResetAt, "0") != resetStr)
        {
            PlayerPrefs.SetString(PrefWeekResetAt, resetStr);
            dirty = true;
        }
        if (dirty) PlayerPrefs.Save();
    }

    /// <summary>周限拒绝只接受服务端返回的剩余次数/重置时间；不改本地昵称与上次改名时间。</summary>
    static void SaveAuthoritativeLimit(string uid, long weekResetAt)
    {
        bool dirty = false;
        string u = (uid ?? "").Trim();
        if (u.Length > 0 && CachedUid != u)
        {
            PlayerPrefs.SetString(PrefUid, u);
            dirty = true;
        }
        if (PlayerPrefs.GetInt(PrefRemaining, 1) != 0)
        {
            PlayerPrefs.SetInt(PrefRemaining, 0);
            dirty = true;
        }
        if (weekResetAt > 0)
        {
            string resetStr = weekResetAt.ToString(CultureInfo.InvariantCulture);
            if (PlayerPrefs.GetString(PrefWeekResetAt, "0") != resetStr)
            {
                PlayerPrefs.SetString(PrefWeekResetAt, resetStr);
                dirty = true;
            }
        }
        if (dirty) PlayerPrefs.Save();
    }

    static ProfileResult ParseProfileResult(string json)
    {
        if (string.IsNullOrEmpty(json)) return new ProfileResult();
        try
        {
            var dto = JsonUtility.FromJson<ProfileResponseDto>(json);
            if (dto == null) return new ProfileResult();
            return new ProfileResult
            {
                ok = dto.ok,
                uid = dto.uid ?? "",
                nickname = dto.nickname ?? "",
                lastNicknameAt = Math.Max(0, dto.lastNicknameAt),
                remaining = dto.remaining >= 1 ? 1 : 0,
                weekResetAt = Math.Max(0, dto.weekResetAt),
            };
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ProfileServer] getProfile parse exception: " + e.Message);
            return new ProfileResult();
        }
    }

    static NicknameSubmitResult ParseSubmitResult(string json)
    {
        if (string.IsNullOrEmpty(json)) return NetworkFail();
        try
        {
            var dto = JsonUtility.FromJson<ProfileResponseDto>(json);
            if (dto == null) return NetworkFail();
            var r = new NicknameSubmitResult
            {
                ok = dto.ok,
                changed = dto.changed,
                code = dto.code ?? "",
                message = dto.message ?? "",
                uid = dto.uid ?? "",
                nickname = dto.nickname ?? "",
                lastNicknameAt = Math.Max(0, dto.lastNicknameAt),
                remaining = dto.remaining >= 1 ? 1 : 0,
                weekResetAt = Math.Max(0, dto.weekResetAt),
            };
            if (!r.ok && string.IsNullOrEmpty(r.code)) r.code = "server_error";
            return r;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ProfileServer] updateNickname parse exception: " + e.Message);
            return NetworkFail();
        }
    }

    static NicknameSubmitResult FailWithCache(string code, string message)
    {
        var c = LoadCachedProfile();
        return new NicknameSubmitResult
        {
            ok = false,
            changed = false,
            code = code,
            message = message,
            uid = c.uid,
            nickname = c.nickname,
            lastNicknameAt = c.lastNicknameAt,
            remaining = c.remaining,
            weekResetAt = c.weekResetAt,
        };
    }

    static NicknameSubmitResult NetworkFail()
    {
        return FailWithCache("network_error", "网络异常，请稍后重试");
    }

    static NicknameSubmitResult EditorFail()
    {
        return FailWithCache("editor_stub", "当前环境不支持修改昵称");
    }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    static int _fetchSeq;
    static int _pendingFetchId;
    static Action<ProfileResult> _pendingFetchDone;

    static int _submitSeq;
    static int _pendingSubmitId;
    static Action<NicknameSubmitResult> _pendingSubmitDone;

    static void CompleteFetch(int reqId, ProfileResult result)
    {
        if (reqId != _pendingFetchId) return;
        _pendingFetchId = 0;
        var done = _pendingFetchDone;
        _pendingFetchDone = null;
        if (done != null) done(result);
    }

    static void OnFetchTimeout(int reqId)
    {
        if (reqId != _pendingFetchId) return;
        Debug.LogWarning("[ProfileServer] getProfile timeout");
        CompleteFetch(reqId, LoadCachedProfile());
    }

    static void CompleteSubmit(int reqId, NicknameSubmitResult result)
    {
        if (reqId != _pendingSubmitId) return;
        _pendingSubmitId = 0;
        var done = _pendingSubmitDone;
        _pendingSubmitDone = null;
        if (done != null) done(result);
    }

    static void OnSubmitTimeout(int reqId)
    {
        if (reqId != _pendingSubmitId) return;
        Debug.LogWarning("[ProfileServer] updateNickname timeout");
        CompleteSubmit(reqId, NetworkFail());
    }

    class ProfileServerHost : MonoBehaviour
    {
        static ProfileServerHost _host;
        Coroutine _fetchTimeout;
        Coroutine _submitTimeout;

        public static ProfileServerHost Ensure()
        {
            if (_host != null) return _host;
            var go = new GameObject("ProfileServerHost");
            _host = go.AddComponent<ProfileServerHost>();
            return _host;
        }

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (_host == this) _host = null;
        }

        public void ArmFetch(int reqId, float seconds, Action<int> onTimeout)
        {
            if (_fetchTimeout != null) StopCoroutine(_fetchTimeout);
            _fetchTimeout = StartCoroutine(TimeoutRoutine(reqId, seconds, onTimeout));
        }

        public void ArmSubmit(int reqId, float seconds, Action<int> onTimeout)
        {
            if (_submitTimeout != null) StopCoroutine(_submitTimeout);
            _submitTimeout = StartCoroutine(TimeoutRoutine(reqId, seconds, onTimeout));
        }

        IEnumerator TimeoutRoutine(int reqId, float seconds, Action<int> onTimeout)
        {
            yield return new WaitForSecondsRealtime(seconds);
            onTimeout?.Invoke(reqId);
        }
    }
#endif
}
