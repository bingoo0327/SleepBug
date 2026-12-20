using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 主 BGM + UI/场景点击水滴音 + 水母动画同步音（Charge / Up）。
/// </summary>
[DefaultExecutionOrder(-120)]
public class SleepBugAudio : MonoBehaviour
{
    /// <summary>Up 音效目标播放时长（秒）。用 pitch 把 clip 对齐到该时长。</summary>
    public const float UpSfxDuration = 2f;
    public static SleepBugAudio I { get; private set; }

    static bool _appQuitting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        I = null;
        _appQuitting = false;
    }

    AudioSource _ambBgm;
    AudioSource _sfx; // 兼容旧字段：指向 voice[0]
    AudioSource[] _sfxVoices;
    int _sfxVoiceIdx;
    AudioSource _animSfx;
    AudioSource _idleAmb;
    AudioClip _idleAmbClip;
    bool _idleAmbOn;
    AudioClip _mainBgmClip;
    AudioClip _tideBgmClip;
    AudioClip _ui;
    AudioClip _drop;
    AudioClip _charge;
    AudioClip _up;
    AudioClip _click;
    AudioClip[] _clicks;
    readonly System.Collections.Generic.Dictionary<string, AudioClip> _sfxCache =
        new System.Collections.Generic.Dictionary<string, AudioClip>(32);
    // 起音对齐后的派生 clip（仅 sb_pick_open）：原素材前 ~0.19s 是低电平预扫，
    // 原样播放听感会比三选一翻牌晚半拍；这里缓存裁掉预扫的版本，尾部与音色不动。
    readonly System.Collections.Generic.Dictionary<string, AudioClip> _sfxAlignedCache =
        new System.Collections.Generic.Dictionary<string, AudioClip>(2);

    float _master = 1f;
    float _sfxVol = 0.7f;
    float _bgm = 0.55f;
    float _ambTarget;
    bool _ready;
    bool _muted;
    bool _nightQuiet;
    bool _tideBgm;
    float _animBasePitch = 1f;
    // SFX 总线：分轨 PlayOneShot（低延迟）+ 同音合并 + 轮询分摊（防微信整轨哑火）
    // 注意：WebGL 上「换 clip 再 Play()」常有 ~1s 解码延迟，禁止走那条路径
    const int SfxVoiceCount = 6;
    const float SfxCoalesceSec = 0.05f;
    const int MaxOneShotsPerFrame = 6;
    // 同 clip 短窗并发抑制：密集撞击时第 2 声起衰减、超限丢弃，避免多轨线性叠加发炸
    const float SfxBurstWindowSec = 0.18f;
    const float SfxBurstDecay = 0.7f;
    const int SfxBurstMaxVoices = 2;
    // 资源路径前缀 / 缓存键统一：预热用裸名，调用点用 SleepBugAssets 全路径，必须映射到同一条缓存。
    const string SfxResPrefix = "Audio/Sfx/";
    // sb_pick_open：主起音在 ~0.19s、能量峰值在 ~0.22s；按峰值比例找起音点，再保留少量预卷。
    const string PickOpenSfxKey = "sb_pick_open";
    const float PickOpenOnsetPeakRatio = 0.18f;
    const float PickOpenPreRollSec = 0.006f;
    const float PickOpenFadeInSec = 0.003f;
    AudioClip _lastSfxClip;
    float _lastSfxAt = -999f;
    struct SfxBurstState { public float Start; public int Count; }
    readonly System.Collections.Generic.Dictionary<AudioClip, SfxBurstState> _sfxBurst =
        new System.Collections.Generic.Dictionary<AudioClip, SfxBurstState>(8);
    int _oneShotFrame = -1;
    int _oneShotsThisFrame;
    float _listenerCheckAt;
    int _sfxPlayedSinceHealth;

    const string PrefMaster = "sb_master";
    const string PrefBgm = "sb_bgm";
    const string PrefSfx = "sb_sfx";
    const string PrefMute = "sb_mute";
    const string PrefNight = "sb_night";

    public float Master => _master;
    public float BgmVolume => _bgm;
    public float SfxVolume => _sfxVol;
    public bool Muted => _muted;
    public bool NightQuiet => _nightQuiet;

    public static SleepBugAudio CreateAndInit()
    {
        if (I != null) return I;
        // 退出 Play / OnDestroy 阶段禁止再 new DDOL，否则会报
        // "Some objects were not cleaned up when closing the scene"
        if (_appQuitting || !Application.isPlaying) return null;

        var host = new GameObject("SleepBugAudioHost");
        Object.DontDestroyOnLoad(host);
        var audio = host.AddComponent<SleepBugAudio>();
        audio.Init();
        return audio;
    }

    public void Init()
    {
        I = this;
        LoadPrefs();
        EnsureListener();
        AudioListener.pause = false;
        ApplyListenerMute();

        _ui = Load(SleepBugAssets.SfxUi) ?? Load("Audio/Sfx/sfx_ui");
        _drop = Load(SleepBugAssets.SfxDrop) ?? Load("Audio/Sfx/sfx_drop");
        // 底栏点击音 / 通用 UI 水滴：启动即解码并登记热缓存，避免首次点击才异步解码
        if (_ui != null)
        {
            EnsureClipDecoded(_ui);
            _sfxCache[NormalizeSfxKey(SleepBugAssets.SfxUi)] = _ui;
        }
        if (_drop != null)
        {
            EnsureClipDecoded(_drop);
            _sfxCache[NormalizeSfxKey(SleepBugAssets.SfxDrop)] = _drop;
        }
        _charge = Load(SleepBugAssets.SfxCharge) ?? Load("Audio/Sfx/sfx_pulse_long");
        _up = Load(SleepBugAssets.SfxUp) ?? Load("Audio/Sfx/sfx_up") ?? Load("Audio/Sfx/sfx_pulse");
        // 点击光圈（原 sfx_click_01）改为 sfx_drop
        _click = _drop ?? Load(SleepBugAssets.SfxClickPrefix + "01") ?? _ui;
        _clicks = new AudioClip[SleepBugAssets.SfxClickCount];
        for (int i = 0; i < _clicks.Length; i++)
            _clicks[i] = Load(SleepBugAssets.SfxClickPrefix + (i + 1).ToString("00"));

        var bgmClip = ResolveBgmClip(MusicService.CurrentId());
        _mainBgmClip = bgmClip;
        _tideBgmClip = LoadTideBgm(bgmClip);
        Debug.Log(
            "音频加载：BGM=" + Name(bgmClip) +
            " tide=" + Name(_tideBgmClip) +
            " charge=" + Name(_charge) +
            " up=" + Name(_up) +
            " ui=" + Name(_ui) +
            " drop=" + Name(_drop) +
            " click=" + Name(_click));

        if (bgmClip == null)
            Debug.LogError("BGM 缺失：" + SleepBugAssets.AmbWhispers);

        _ambBgm = MakeSource(bgmClip, EffectiveAmb() * _master, true, 16);
        EnsureSfxVoices();
        _animSfx = MakeSource(null, 1f, false, 48);
        _animSfx.ignoreListenerPause = true;

        _idleAmbClip = Load(SleepBugAssets.AmbIdleBreath);
        _idleAmb = MakeSource(_idleAmbClip, 0f, true, 32);
        _idleAmb.ignoreListenerPause = true;

        WarmTideSfx();
        // 反应音预热，避免首次触发才异步解码
        LoadSfxCached(SleepBugAssets.SfxReactShuimu);
        LoadSfxCached(SleepBugAssets.SfxReactZhangyu);
        LoadSfxCached(SleepBugAssets.SfxReactPangxie);
        LoadSfxCached(SleepBugAssets.SfxReactCannon);
        LoadSfxCached(SleepBugAssets.SfxReactCrown);
        LoadSfxCached(SleepBugAssets.SfxUiAlert);
        // 宝箱水滴入账滴答音预热，避免首次入账才异步解码
        LoadSfxCached(SleepBugAssets.SfxDropTick);

        _ambTarget = EffectiveAmb();
        if (_ambBgm.clip != null)
        {
            _ambBgm.ignoreListenerPause = true;
            _ambBgm.Play();
        }

        _ready = true;
    }

    /// <summary>预热小玩法常用音效，避免首次命中才异步解码导致「撞了 1 秒后才响」。</summary>
    void WarmTideSfx()
    {
        string[] names =
        {
            "sb_water_drop", "sb_pick_soft", "sb_peg_btn", "sb_skill_bloom",
            "sb_hit_soft", "sb_burst_soft", "sb_merge_soft", "sb_score_soft",
            "sb_complete_soft", "sb_trash_chime", "sb_pick_open"
        };
        for (int i = 0; i < names.Length; i++)
            LoadSfxCached(names[i]);
    }

    void EnsureSfxVoices()
    {
        if (_sfxVoices != null && _sfxVoices.Length == SfxVoiceCount && _sfxVoices[0] != null)
            return;
        _sfxVoices = new AudioSource[SfxVoiceCount];
        for (int i = 0; i < SfxVoiceCount; i++)
        {
            _sfxVoices[i] = MakeSource(null, 1f, false, 64);
            _sfxVoices[i].ignoreListenerPause = true;
            _sfxVoices[i].playOnAwake = false;
            _sfxVoices[i].clip = null; // 永远用 PlayOneShot，不挂 clip
        }
        _sfx = _sfxVoices[0];
        _sfxVoiceIdx = 0;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedRecoverAudio;
        SceneManager.sceneLoaded += OnSceneLoadedRecoverAudio;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedRecoverAudio;
    }

    void OnSceneLoadedRecoverAudio(Scene scene, LoadSceneMode mode)
    {
        // 切潮涌井等场景会卸掉旧 MainCamera 的 AudioListener → 突然全静音
        RecoverAudioRuntime("scene:" + scene.name);
        if (scene.name == TideWellPreview.SceneName || scene.name == "TideWell")
            EnterTideBgm();
    }

    /// <summary>切场景 / 小玩法开局：重绑 Listener、解除 pause、续播 BGM。</summary>
    public void RecoverAudioRuntime(string reason = null)
    {
        if (!_ready) return;
        BootstrapCover.Suspending = false;
        EnsureListener();
        AudioListener.pause = false;
        if (!_muted)
            AudioListener.volume = 1f;
        if (_ambBgm != null)
        {
            _ambBgm.mute = false;
            _ambBgm.ignoreListenerPause = true;
            if (_ambBgm.clip != null && !_ambBgm.isPlaying && !_muted)
                _ambBgm.Play();
        }
        if (_sfxVoices != null)
        {
            for (int i = 0; i < _sfxVoices.Length; i++)
            {
                if (_sfxVoices[i] == null) continue;
                _sfxVoices[i].mute = false;
                _sfxVoices[i].ignoreListenerPause = true;
                _sfxVoices[i].pitch = 1f;
            }
        }
        else
            EnsureSfxVoices();
        if (_sfx != null) { _sfx.mute = false; _sfx.ignoreListenerPause = true; }
        if (_animSfx != null) { _animSfx.mute = false; _animSfx.ignoreListenerPause = true; }
        if (_idleAmb != null)
        {
            _idleAmb.mute = false;
            _idleAmb.ignoreListenerPause = true;
            if (_idleAmb.clip != null && _idleAmbOn && !_muted && !_idleAmb.isPlaying)
                _idleAmb.Play();
        }
        if (!string.IsNullOrEmpty(reason))
            Debug.Log("[SleepBugAudio] recover " + reason);
    }

    /// <summary>
    /// 三档蓄力达档提示音：tier 1/2/3 统一复用拾取软物素材 sb_pick_soft，不再分档区分素材。
    /// 素材经 LoadSfxCached 缓存复用；静音/缺轨/tier 非法/素材缺失时静默返回。
    /// </summary>
    public void PlayChargeTierBeep(int tier)
    {
        if (_sfx == null || _muted) return;
        if (tier != 1 && tier != 2 && tier != 3) return;
        var clip = LoadSfxCached(SleepBugAssets.SfxPick);
        if (clip == null) return;
        OneShot(clip, 1f, 1f);
    }

    public void PlayDiagnosticBeep(float vol = 0.7f)
    {
        if (_sfx == null || _muted) return;
        const int rate = 22050;
        const float secs = 0.35f;
        int n = Mathf.RoundToInt(rate * secs);
        var tone = AudioClip.Create("sb_diag", n, 1, rate, false);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float env = t < 0.02f ? t / 0.02f : (t > secs - 0.08f ? Mathf.Max(0f, (secs - t) / 0.08f) : 1f);
            data[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.45f * env;
        }
        tone.SetData(data, 0);
        OneShot(tone, vol, 1f, priority: 1);
    }

    static void EnsureListener()
    {
        var listeners = Object.FindObjectsOfType<AudioListener>();
        AudioListener keep = null;

        var cam = Camera.main;
        if (cam != null)
        {
            var onCam = cam.GetComponents<AudioListener>();
            if (onCam != null && onCam.Length > 0)
            {
                keep = onCam[0];
                // 同相机重复 Listener（多次 EnsureBuilt）只留一个
                for (int i = 1; i < onCam.Length; i++)
                {
                    if (onCam[i] == null) continue;
                    if (Application.isPlaying) Object.Destroy(onCam[i]);
                    else Object.DestroyImmediate(onCam[i]);
                }
            }
            else
                keep = cam.gameObject.AddComponent<AudioListener>();
        }

        if (keep == null && listeners != null)
        {
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] == null) continue;
                if (listeners[i].gameObject.hideFlags != HideFlags.None) continue;
                if (listeners[i].name.Contains("SceneView")) continue;
                keep = listeners[i];
                break;
            }
        }

        if (keep == null)
        {
            if (cam != null)
                keep = cam.gameObject.AddComponent<AudioListener>();
            else if (I != null)
                keep = I.gameObject.GetComponent<AudioListener>() ??
                       I.gameObject.AddComponent<AudioListener>();
        }

        if (keep == null) return;

        listeners = Object.FindObjectsOfType<AudioListener>();
        if (listeners != null)
        {
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] == null) continue;
                listeners[i].enabled = listeners[i] == keep;
            }
        }
        keep.enabled = true;
    }

    /// <summary>当前是否有启用中的 AudioListener（切场景后常丢）。</summary>
    static bool HasEnabledListener()
    {
        var listeners = Object.FindObjectsOfType<AudioListener>();
        if (listeners == null) return false;
        for (int i = 0; i < listeners.Length; i++)
            if (listeners[i] != null && listeners[i].enabled) return true;
        return false;
    }

    static string Name(AudioClip c) => c != null ? c.name : "null";

    static AudioClip Load(string path)
    {
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null) return null;
        if (clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
        return clip;
    }

    static AudioClip LoadMainBgm()
    {
        return Load(SleepBugAssets.AmbWhispers)
            ?? Load(SleepBugAssets.AmbWhispersFallback)
            ?? Load(SleepBugAssets.AmbWater);
    }

    /// <summary>潮涌井复用主 BGM：直接返回主 BGM clip，不再加载 amb_tide。</summary>
    static AudioClip LoadTideBgm(AudioClip mainFallback)
    {
        return mainFallback;
    }

    /// <summary>按选用曲目 Id 解析主 BGM clip：default 走原回退链；其余按登记路径加载，失败回退 default。</summary>
    static AudioClip ResolveBgmClip(string id)
    {
        var track = MusicService.Find(id);
        if (!track.IsDefault)
        {
            var clip = Load(track.ResourcePath);
            if (clip != null) return clip;
        }
        return LoadMainBgm();
    }

    /// <summary>切换主 BGM 曲目：更换 _ambBgm.clip、从头重播，_tideBgmClip 同步为同一 clip。
    /// 循环、音量渐变、暂停/静音逻辑沿用既有 Update / RecoverAudioRuntime。</summary>
    public void ApplyBgmTrack(string id)
    {
        var clip = ResolveBgmClip(id);
        _mainBgmClip = clip;
        _tideBgmClip = clip;
        if (_ambBgm == null) return;
        _ambBgm.Stop();
        _ambBgm.clip = clip;
        _ambBgm.time = 0f;
        _ambBgm.volume = EffectiveAmb() * _master;
        if (clip != null && !_muted)
        {
            _ambBgm.ignoreListenerPause = true;
            _ambBgm.Play();
        }
    }

    AudioSource MakeSource(AudioClip clip, float vol, bool loop, int priority)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.playOnAwake = false;
        s.mute = false;
        s.volume = vol;
        s.spatialBlend = 0f;
        s.priority = priority;
        s.bypassEffects = true;
        s.bypassListenerEffects = true;
        s.bypassReverbZones = true;
        s.dopplerLevel = 0f;
        return s;
    }

    void Update()
    {
        if (!_ready) return;

        // 首屏（BootstrapCover）期间音量归首屏独占，这里必须让路
        if (!BootstrapCover.Suspending)
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorUtility.audioMasterMute)
                UnityEditor.EditorUtility.audioMasterMute = false;
#endif
            if (AudioListener.pause) AudioListener.pause = false;
            if (!_muted && AudioListener.volume < 0.99f) AudioListener.volume = 1f;

            // 切场景后 Listener 偶发全灭 → BGM/SFX 全无；每 0.5s 巡检一次
            if (Time.unscaledTime >= _listenerCheckAt)
            {
                _listenerCheckAt = Time.unscaledTime + 0.5f;
                if (!HasEnabledListener())
                    RecoverAudioRuntime("no-listener");
                else
                    TickSfxHealth();
            }
        }

        float t = 1f - Mathf.Exp(-Time.deltaTime * 0.7f);
        float amb = EffectiveAmb() * _master;
        if (_muted) amb = 0f;
        if (_ambBgm != null)
        {
            _ambBgm.volume = Mathf.Lerp(_ambBgm.volume, amb, t);
            if (_ambBgm.clip != null && !_ambBgm.isPlaying && !_muted && !BootstrapCover.Suspending)
                _ambBgm.Play();
        }

        // 待机呼吸轨：仅 Idle 轻叠，淡入淡出在这条 Update 里统一推进
        if (_idleAmb != null)
        {
            float idleTarget = (_idleAmbOn && _idleAmbClip != null && !_muted && !BootstrapCover.Suspending)
                ? 0.16f * _master
                : 0f;
            _idleAmb.volume = Mathf.Lerp(_idleAmb.volume, idleTarget, t);
            if (idleTarget > 0f)
            {
                if (!_idleAmb.isPlaying) _idleAmb.Play();
            }
            else if (_idleAmb.isPlaying && _idleAmb.volume <= 0.001f)
            {
                _idleAmb.Stop();
                _idleAmb.time = 0f;
            }
        }
    }

    /// <summary>
    /// SFX 自愈：BGM 该响却停了时重绑。PlayOneShot 轨的 isPlaying 不可靠，不做「全静则重建」。
    /// </summary>
    void TickSfxHealth()
    {
        if (_muted || BootstrapCover.Suspending) return;
        if (_ambBgm != null && _ambBgm.clip != null && !_ambBgm.isPlaying)
            RecoverAudioRuntime("bgm-stopped");
        _sfxPlayedSinceHealth = 0;
    }

    void RebuildSfxVoices(string reason)
    {
        if (_sfxVoices != null)
        {
            for (int i = 0; i < _sfxVoices.Length; i++)
            {
                if (_sfxVoices[i] == null) continue;
                _sfxVoices[i].Stop();
                Destroy(_sfxVoices[i]);
                _sfxVoices[i] = null;
            }
        }
        _sfxVoices = null;
        _sfx = null;
        _sfxBurst.Clear(); // 重建/切场景时清空短窗计数，避免陈旧 clip 条目残留
        EnsureSfxVoices();
        EnsureListener();
        AudioListener.pause = false;
        if (!_muted && !BootstrapCover.Suspending)
            AudioListener.volume = 1f;
        Debug.Log("[SleepBugAudio] rebuild sfx voices: " + reason);
    }

    public void SetMaster(float v)
    {
        _master = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PrefMaster, _master);
        PlayerPrefs.Save();
        _ambTarget = EffectiveAmb();
    }

    public void SetBgmVolume(float v)
    {
        _bgm = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PrefBgm, _bgm);
        PlayerPrefs.Save();
        _ambTarget = EffectiveAmb();
    }

    public void SetSfxVolume(float v)
    {
        _sfxVol = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PrefSfx, _sfxVol);
        PlayerPrefs.Save();
    }

    public void SetMuted(bool muted)
    {
        _muted = muted;
        PlayerPrefs.SetInt(PrefMute, muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyListenerMute();
        _ambTarget = EffectiveAmb();
    }

    public void SetNightQuiet(bool on)
    {
        _nightQuiet = on;
        PlayerPrefs.SetInt(PrefNight, on ? 1 : 0);
        PlayerPrefs.Save();
        _ambTarget = EffectiveAmb();
    }

    float EffectiveAmb()
    {
        float a = _bgm;
        if (_nightQuiet) a *= 0.45f;
        return a;
    }

    void ApplyListenerMute()
    {
        AudioListener.volume = _muted ? 0f : 1f;
    }

    void LoadPrefs()
    {
        _master = PlayerPrefs.GetFloat(PrefMaster, 1f);
        _bgm = PlayerPrefs.GetFloat(PrefBgm, 0.55f);
        _sfxVol = PlayerPrefs.GetFloat(PrefSfx, 0.7f);
        _muted = PlayerPrefs.GetInt(PrefMute, 0) == 1;
        _nightQuiet = PlayerPrefs.GetInt(PrefNight, 0) == 1;
    }

    public void Pulse(bool isLong)
    {
        // 短点 / 长按按下：固定点击音
        Click(isLong ? 0.42f : 0.45f);
    }

    /// <summary>点击光圈 / 撞柱等：固定播 sfx_drop。</summary>
    public void Click(float vol = 0.45f)
    {
        PlayDrop(vol);
    }

    /// <summary>固定播 sfx_drop（不再随机 click_01–05）。</summary>
    public void PlayDrop(float vol = 0.5f)
    {
        if (_drop == null)
            _drop = Load(SleepBugAssets.SfxDrop) ?? Load("Audio/Sfx/sfx_drop");
        OneShot(_drop != null ? _drop : _ui, vol, 1f);
    }

    /// <summary>已废弃随机库：一律改播 sfx_drop，避免旧调用仍出随机音。</summary>
    public void PlayRandomClick(float vol = 0.5f)
    {
        PlayDrop(vol);
    }

    public void Collect()
    {
        // 拾取软物音（原创合成）；素材缺失时回退落水音
        if (LoadSfxCached(SleepBugAssets.SfxPick) != null)
            PlaySfx(SleepBugAssets.SfxPick, 0.40f);
        else
            PlayDrop(0.40f);
    }

    /// <summary>垃圾点中瞬间反馈（水晶叮）；素材缺失回退水滴音。</summary>
    public void TrashChime(float vol = 0.35f)
    {
        if (LoadSfxCached(SleepBugAssets.SfxTrashChime) != null)
            PlaySfx(SleepBugAssets.SfxTrashChime, vol);
        else
            PlayDrop(vol);
    }

    /// <summary>界面进入/关闭及面板按钮：统一用 sb_ui_tap；素材缺失回退水滴音。</summary>
    public void Ui()
    {
        // 界面进入/关闭及面板按钮统一用 sb_ui_tap；素材缺失回退水滴音
        OneShot(_ui != null ? _ui : _drop, 0.45f, 1f);
    }

    /// <summary>按钮点击：专门 UI tap 音（sb_ui_tap）；素材缺失回退水滴音。</summary>
    public void Tap(float vol = 0.50f)
    {
        OneShot(_ui != null ? _ui : _drop, vol, 1f);
    }

    /// <summary>潮涌弹球撞柱：柔和水泡音，随机音高避免连击时同一亮音重复。</summary>
    public void TidePegHit(float vol = 0.15f)
    {
        float pitch = UnityEngine.Random.Range(0.94f, 1.12f);
        PlaySfx(SleepBugAssets.SfxPeg, vol, pitch);
    }

    /// <summary>播放一次性音效。name 可为 Audio/Sfx/ 下的裸文件名，或 SleepBugAssets.Sfx* 的完整 Resources 路径。priority：0 普通，1 重要（爆炸/结算，可抢轨）。</summary>
    public void PlaySfx(string name, float vol = 0.6f, float pitch = 1f)
    {
        PlaySfx(name, vol, pitch, priority: 0);
    }

    public void PlaySfx(string name, float vol, float pitch, int priority)
    {
        if (string.IsNullOrEmpty(name)) return;
        var clip = LoadSfxCached(name);
        if (clip == null) { Debug.LogWarning("[SleepBugAudio] 音效缺失：" + name); return; }
        OneShot(clip, vol, pitch, priority);
    }

    /// <summary>角色反应态（Idle2/Idle3）专属音。按形态 Id 映射；无映射静默返回，不报错。</summary>
    public void PlayReaction(string formId)
    {
        if (string.IsNullOrEmpty(formId)) return;
        string clip;
        switch (formId)
        {
            case "ShuiMu": clip = SleepBugAssets.SfxReactShuimu; break;
            case "Zhangyu": clip = SleepBugAssets.SfxReactZhangyu; break;
            case "Pangxie": clip = SleepBugAssets.SfxReactPangxie; break;
            case "CannonJelly": clip = SleepBugAssets.SfxReactCannon; break;
            case "CrownJelly": clip = SleepBugAssets.SfxReactCrown; break;
            default: return;
        }
        PlaySfx(clip, 0.42f, 1f);
    }

    /// <summary>
    /// 反应感叹号提示音：优先 sb_ui_alert，缺失回退 sb_ui_tap；两者都缺静默返回。
    /// 不走 PlaySfx，避免素材缺失时每点戳刷一条 warning。
    /// </summary>
    public void PlayUiAlert()
    {
        var clip = LoadSfxCached(SleepBugAssets.SfxUiAlert)
                   ?? LoadSfxCached(SleepBugAssets.SfxUi);
        if (clip == null) return;
        OneShot(clip, 0.36f, 1f);
    }

    /// <summary>待机呼吸氛围轨开关。实际淡入淡出在 Update 推进，避免爆音。</summary>
    public void SetIdleAmb(bool active)
    {
        _idleAmbOn = active;
    }

    AudioClip LoadSfxCached(string name)
    {
        // 预热用裸名、调用点用完整 Resources 路径：统一成裸名键，保证真正命中同一条已解码缓存。
        string key = NormalizeSfxKey(name);
        if (_sfxCache.TryGetValue(key, out var hit) && hit != null)
            return AlignPickOpenClip(key, hit);
        // 兼容两种写法：SleepBugAssets 的完整 Resources 路径，或 Audio/Sfx/ 下的裸文件名
        string path = name.StartsWith(SfxResPrefix, System.StringComparison.Ordinal)
            ? name
            : SfxResPrefix + name;
        var clip = Load(path);
        if (clip != null)
        {
            EnsureClipDecoded(clip);
            _sfxCache[key] = clip;
        }
        return clip != null ? AlignPickOpenClip(key, clip) : null;
    }

    static string NormalizeSfxKey(string name)
    {
        return name.StartsWith(SfxResPrefix, System.StringComparison.Ordinal)
            ? name.Substring(SfxResPrefix.Length)
            : name;
    }

    /// <summary>
    /// sb_pick_open 专用：命中已解码源 clip 后返回起音对齐版本（首次构建后常驻）。
    /// 若音频数据还没就绪，本次先返回源 clip，下次再试，不阻塞播放。
    /// </summary>
    AudioClip AlignPickOpenClip(string key, AudioClip src)
    {
        if (key != PickOpenSfxKey || src == null) return src;
        if (_sfxAlignedCache.TryGetValue(key, out var aligned) && aligned != null)
            return aligned;
        var made = BuildOnsetAlignedClip(src);
        if (made != null && made != src)
        {
            _sfxAlignedCache[key] = made;
            Debug.Log("[SleepBugAudio] sb_pick_open 起音对齐：" + src.length.ToString("F3")
                      + "s -> " + made.length.ToString("F3") + "s");
        }
        return made ?? src;
    }

    /// <summary>
    /// 裁掉起音前的低电平预扫：相对峰值取阈值找到主起音，保留少量预卷并落到零交叉，
    /// 避免裁切爆音；正片与尾部样本原样保留。
    /// </summary>
    static AudioClip BuildOnsetAlignedClip(AudioClip src)
    {
        if (src == null) return null;
        if (src.loadState == AudioDataLoadState.Unloaded)
            src.LoadAudioData();
        if (src.loadState != AudioDataLoadState.Loaded)
            return src; // 数据未就绪（WebGL 异步解码中）：本次照常播放，下次重试

        int ch = Mathf.Max(1, src.channels);
        int freq = Mathf.Max(1, src.frequency);
        int frames = src.samples;
        if (frames <= 1) return src;

        var data = new float[frames * ch];
        if (!src.GetData(data, 0)) return src;

        float peak = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float a = data[i] < 0f ? -data[i] : data[i];
            if (a > peak) peak = a;
        }
        if (peak < 0.001f) return src;

        float threshold = peak * PickOpenOnsetPeakRatio;
        int onset = -1;
        for (int f = 0; f < frames && onset < 0; f++)
        {
            int b = f * ch;
            for (int c = 0; c < ch; c++)
            {
                float a = data[b + c] < 0f ? -data[b + c] : data[b + c];
                if (a >= threshold) { onset = f; break; }
            }
        }
        if (onset <= 0) return src;

        int preRoll = Mathf.RoundToInt(freq * PickOpenPreRollSec);
        int start = Mathf.Max(0, onset - preRoll);
        // 起音前就近找零交叉，从过零点开始不产生咔哒声
        for (int f = onset; f > start && f > 0; f--)
        {
            bool prevNeg = data[(f - 1) * ch] < 0f;
            bool curNeg = data[f * ch] < 0f;
            if (prevNeg != curNeg) { start = f; break; }
        }
        if (start <= 0) return src;

        int newFrames = frames - start;
        if (newFrames <= 1) return src;
        var trimmed = new float[newFrames * ch];
        System.Array.Copy(data, start * ch, trimmed, 0, trimmed.Length);
        // 素材在起音点仍有少量直流/低频摆幅：补 3ms 线性淡入，避免裁口爆音；不触碰正片与尾部
        int fade = Mathf.Min(Mathf.RoundToInt(freq * PickOpenFadeInSec), newFrames);
        for (int f = 0; f < fade; f++)
        {
            float g = f / (float)fade;
            int b = f * ch;
            for (int c = 0; c < ch; c++) trimmed[b + c] *= g;
        }

        var clip = AudioClip.Create(src.name + "_onset", newFrames, ch, freq, false);
        if (clip == null || !clip.SetData(trimmed, 0)) return src;
        return clip;
    }

    static void EnsureClipDecoded(AudioClip clip)
    {
        if (clip == null) return;
        if (clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
    }

    /// <summary>潮涌井小玩法：复用主 BGM（与主玩法同一首，不切歌、不重置进度）；每次进场重建 SFX 分轨（防上一局微信轨哑火带到第二局）。</summary>
    public void EnterTideBgm()
    {
        BootstrapCover.Suspending = false;
        if (!_muted) AudioListener.volume = 1f;
        // 第二局/重进：上一场叠播可能把 WebAudio 轨打哑，整组 voice 重建最稳
        RebuildSfxVoices("enter-tide");
        RecoverAudioRuntime("enter-tide");
        WarmTideSfx();
        if (_ambBgm == null) return;
        if (_tideBgmClip == null)
            _tideBgmClip = LoadTideBgm(_mainBgmClip);
        if (_tideBgmClip == null) return;
        if (_mainBgmClip == null)
            _mainBgmClip = LoadMainBgm();
        _tideBgm = true;
        if (_ambBgm.clip == _tideBgmClip)
        {
            if (!_ambBgm.isPlaying && !_muted) _ambBgm.Play();
            return;
        }
        _ambBgm.Stop();
        _ambBgm.clip = _tideBgmClip;
        _ambBgm.time = 0f;
        _ambBgm.volume = EffectiveAmb() * _master;
        if (!_muted) _ambBgm.Play();
    }

    public void ExitTideBgm()
    {
        if (_ambBgm == null) return;
        bool wasTide = _tideBgm;
        _tideBgm = false;
        var clip = _mainBgmClip ?? LoadMainBgm();
        if (clip == null) return;
        if (_ambBgm.clip == clip)
        {
            if (!_ambBgm.isPlaying && !_muted) _ambBgm.Play();
        }
        else
        {
            _ambBgm.Stop();
            _ambBgm.clip = clip;
            _ambBgm.time = 0f;
            _ambBgm.volume = EffectiveAmb() * _master;
            if (!_muted) _ambBgm.Play();
        }
        // 离场也清一次 Suspending/音量，避免回门帘后仍被当成加载静音
        if (wasTide)
            RecoverAudioRuntime("exit-tide");
    }

    public void PlayCharge(float animDuration)
    {
        PlaySynced(_charge, animDuration);
    }

    public void PlayUp(float animDuration)
    {
        PlaySynced(_up, animDuration);
    }

    public void StopAnimSfx()
    {
        if (_animSfx == null) return;
        _animSfx.Stop();
        _animSfx.clip = null;
        _animSfx.pitch = 1f;
        _animBasePitch = 1f;
    }

    public void SetAnimSfxSpeed(float animSpeed)
    {
        if (_animSfx == null || _animSfx.clip == null) return;
        _animSfx.pitch = _animBasePitch * Mathf.Max(0f, animSpeed);
        if (animSpeed <= 0.001f)
        {
            if (_animSfx.isPlaying) _animSfx.Pause();
        }
        else if (!_muted)
        {
            if (!_animSfx.isPlaying) _animSfx.UnPause();
        }
    }

    void PlaySynced(AudioClip clip, float animDuration)
    {
        if (_animSfx == null || _muted) return;
        StopAnimSfx();
        if (clip == null) return;

        float dur = Mathf.Max(0.05f, animDuration);
        _animBasePitch = clip.length / dur;
        _animSfx.clip = clip;
        _animSfx.loop = false;
        _animSfx.pitch = _animBasePitch;
        _animSfx.volume = Mathf.Clamp01(0.55f * _sfxVol * _master);
        _animSfx.time = 0f;
        _animSfx.Play();
    }

    void OneShot(AudioClip clip, float vol, float pitch)
    {
        OneShot(clip, vol, pitch, priority: 0);
    }

    void OneShot(AudioClip clip, float vol, float pitch, int priority)
    {
        if (clip == null || _muted) return;
        EnsureSfxVoices();
        if (_sfxVoices == null || _sfxVoices.Length == 0) return;

        float now = Time.unscaledTime;
        if (clip == _lastSfxClip && now - _lastSfxAt < SfxCoalesceSec && priority <= 0)
            return;

        if (Time.frameCount != _oneShotFrame)
        {
            _oneShotFrame = Time.frameCount;
            _oneShotsThisFrame = 0;
        }
        if (_oneShotsThisFrame >= MaxOneShotsPerFrame && priority <= 0)
        {
            return;
        }
        // 重要音即使触顶也尽量挤进去
        if (_oneShotsThisFrame >= MaxOneShotsPerFrame + 2)
            return;

        // 普通音同 clip 短窗并发抑制：首声原音量，次声衰减，超限丢弃
        float burstScale = 1f;
        if (priority <= 0 && !AcceptSameClipBurst(clip, now, out burstScale))
            return;

        _oneShotsThisFrame++;

        EnsureClipDecoded(clip);

        int slot = _sfxVoiceIdx % _sfxVoices.Length;
        _sfxVoiceIdx = slot + 1;
        var src = _sfxVoices[slot];
        if (src == null) return;

        // PlayOneShot：不改 clip、不 Stop，延迟最低；pitch 会影响 OneShot，播前复位
        src.mute = false;
        src.ignoreListenerPause = true;
        src.pitch = pitch <= 0.01f ? 1f : pitch;
        src.PlayOneShot(clip, Mathf.Clamp01(vol * burstScale * _sfxVol * _master));
        src.pitch = 1f; // 立刻复位，避免影响同轨后续 OneShot

        _lastSfxClip = clip;
        _lastSfxAt = now;
        _sfxPlayedSinceHealth++;
    }

    /// <summary>
    /// 普通音同 clip 短窗并发配额：窗口内首声原音量；次声按 SfxBurstDecay 衰减；
    /// 达到 SfxBurstMaxVoices 后返回 false（丢弃），避免同刻多撞击线性叠加。
    /// 仅作用于普通音，重要音（爆炸/结算等）不参与。
    /// </summary>
    bool AcceptSameClipBurst(AudioClip clip, float now, out float volScale)
    {
        volScale = 1f;
        _sfxBurst.TryGetValue(clip, out var st);
        if (st.Count == 0 || now - st.Start >= SfxBurstWindowSec)
        {
            _sfxBurst[clip] = new SfxBurstState { Start = now, Count = 1 };
            return true;
        }
        if (st.Count >= SfxBurstMaxVoices)
            return false;
        st.Count++;
        _sfxBurst[clip] = st;
        volScale = SfxBurstDecay;
        return true;
    }

    void OnApplicationPause(bool pause)
    {
        _ambTarget = pause ? 0f : EffectiveAmb();
        AudioListener.pause = pause;
        if (!pause)
            RecoverAudioRuntime("app-unpause");
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus) return;
        RecoverAudioRuntime("app-focus");
    }

    void OnApplicationQuit()
    {
        _appQuitting = true;
    }

    void OnDestroy()
    {
        _sfxBurst.Clear();
        _sfxAlignedCache.Clear();
        if (I == this) I = null;
    }
}
