using System.Collections;
using System.IO;
using UnityEngine;

public class DeepSeaBootstrap : MonoBehaviour
{
    public GameObject jellyPrefab;
    public AnimationClip swimClip;

    /// <summary>
    /// 从潮涌井等子场景返回主场景时置位：跳过 Loading 后的启动封面，直接进主玩法。
    /// </summary>
    public static bool SkipCoverOnce;

    DriftSystem _drift;
    DepthZoneSystem _zones;
    TrashSpawner _trash;
    TrialBubbleSpawner _trialBubble;
    RewardBoxSpawner _rewardBox;
    DepthHUD _hud;
    JellyViewController _jelly;
    BootstrapLoading _loading;
    int _pendingOfflineTrash;
    long _pendingOfflineSec;
    bool _gameplayLive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SkipCoverOnce = false;
    }

    void Start()
    {
        // ① Loading（透出深海+Idle）→ ② Cover（同场景）→ ③ 点击后才刷垃圾/正式玩法
        _loading = gameObject.AddComponent<BootstrapLoading>();
        _loading.SetProgress(0.05f, "游戏加载中…");
        StartCoroutine(BootSequence());
    }

    IEnumerator BootSequence()
    {
        SleepBugTrack.Init();
        SleepBugTrack.RequestIdentity();

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;
        EnsureMobileBloomQuality();
        yield return null;

        _loading.SetProgress(0.15f, "游戏加载中…");
        SleepBugAudio.CreateAndInit();
        var save = SleepBugSave.Ensure();
        SignInService.ReconcileOnBoot(save);
        RankBridge.Ensure();
        yield return null;

        _loading.SetProgress(0.3f, "游戏加载中…");
        _drift = gameObject.AddComponent<DriftSystem>();
        _zones = gameObject.AddComponent<DepthZoneSystem>();
        _jelly = gameObject.AddComponent<JellyViewController>();
        _jelly.jellyPrefab = jellyPrefab;
        _jelly.swimClip = swimClip;
        var scroll = gameObject.AddComponent<EnvironmentScroller>();
        var bubbles = gameObject.AddComponent<BubbleSystem>();
        _hud = gameObject.AddComponent<DepthHUD>();
        _trash = gameObject.AddComponent<TrashSpawner>();
        _trash.SpawningEnabled = false; // 展示期不刷垃圾
        _trialBubble = gameObject.AddComponent<TrialBubbleSpawner>();
        _trialBubble.SpawningEnabled = false; // 展示期不刷试用气泡（与垃圾同开）
        _rewardBox = gameObject.AddComponent<RewardBoxSpawner>();
        _rewardBox.SpawningEnabled = false; // 展示期不刷奖励箱（与垃圾同开）
        var input = gameObject.AddComponent<InputHandler>();
        var snow = gameObject.AddComponent<MarineSnow>();
        var rays = gameObject.AddComponent<GodRayRig>();
        yield return null;

        _loading.SetProgress(0.55f, "游戏加载中…");
        bool failed = false;
#if SLEEPBUG_DEV
        SleepBugDebugHud debugHud = null;
#endif
        SafeStep(ref failed, () =>
        {
            // 启动两屏强制普通水母 + Idle 随机相位
            _jelly.Spawn("ShuiMu", randomIdlePhase: true);
            Debug.Log("当前主水母 Prefab=" + (_jelly.jellyPrefab != null ? _jelly.jellyPrefab.name : SleepBugAssets.JellyPrefab));
            save.Bind(_drift, _trash);
            _zones.Bind(_drift);
            scroll.Bind(_drift);
            bubbles.Bind(scroll.WorldRoot, _drift, _zones);
            _hud.Build();
            _zones.ZoneChanged += OnZoneChanged;
#if SLEEPBUG_DEV
            // 仅在定义 SLEEPBUG_DEV 开发宏时挂载调试面板；正式导出不注入该宏
            debugHud = gameObject.AddComponent<SleepBugDebugHud>();
            debugHud.Bind(_drift, _zones, _hud, null);
#endif
        });
        yield return null;
        if (failed) { EnterCoverAnyway(); yield break; }

        _loading.SetProgress(0.72f, "游戏加载中…");
        SafeStep(ref failed, () =>
        {
            _trash.Bind(scroll.WorldRoot, _drift, _hud);
            _trialBubble.Bind(scroll.WorldRoot, _drift, _hud);
            _rewardBox.Bind(scroll.WorldRoot, _drift, _hud);
            if (save.Data != null)
                _trash.ApplySavedDrops(save.Data.droplet);
            // 离线补给件数先记下，等点击进入后再刷
            _pendingOfflineTrash = save.PeekOfflineTrashCount();
            _pendingOfflineSec = save.PeekOfflineSeconds();

            save.Flush("boot");
#if SLEEPBUG_DEV
            debugHud?.SetTrash(_trash);
#endif
            input.Bind(_drift, _jelly, _trash);
        });
        yield return null;
        if (failed) { EnterCoverAnyway(); yield break; }

        _loading.SetProgress(0.88f, "游戏加载中…");
        SafeStep(ref failed, () =>
        {
            snow.Bind(_jelly.Jelly, _zones);
            rays.Bind(scroll.WorldRoot, _zones);
            gameObject.AddComponent<DeepBackdrop>().Bind(_zones, _jelly.Jelly);
            JellyGlowHalo.StripFrom(_jelly.Jelly);
            // 鱼/虾等环境生物：等正式进游戏再挂，启动两屏只留背景+气泡+水母
            var backdrop = FindObjectOfType<DeepBackdrop>();
            var wonder = gameObject.AddComponent<SurfaceWonder>();
            wonder.Bind(_drift, _hud, backdrop);
            if (save.Data != null && save.Data.clearCount > 0)
                MorphShop.UnlockGolden();

            _jelly.PlayAmbientIdle(randomPhase: true);
        });

        _loading.SetProgress(1f, "游戏加载中…");
        yield return null;
        yield return null;

        var loading = _loading;
        _loading = null;
        bool skipCover = SkipCoverOnce;
        SkipCoverOnce = false;
        loading.Finish(() =>
        {
            if (skipCover)
                EnterGameplayWithoutCover();
            else
            {
                gameObject.AddComponent<BootstrapCover>();
                StartCoroutine(ActivateGameplayAfterCover());
            }
        });

        Invoke(nameof(WritePlayReport), 1.5f);
    }

    /// <summary>潮涌井等返回：不进启动封面，直接开主玩法 HUD/刷怪。</summary>
    void EnterGameplayWithoutCover()
    {
        BootstrapCover.Suspending = false;
        if (SleepBugAudio.I != null && SleepBugAudio.I.Muted)
            AudioListener.volume = 0f;
        else
            AudioListener.volume = 1f;
        SleepBugAudio.I?.RecoverAudioRuntime("lobby-skip-cover");

        var hud = FindObjectOfType<DepthHUD>();
        if (hud != null) hud.SetHudVisible(true);

        // 副玩法返回：不重播新手引导
        NewbieGuide.SkipAutoOnce = true;
        StartCoroutine(ActivateGameplayAfterCover());
    }

    /// <summary>玩家在启动页点击后：恢复装备形态、开刷垃圾、挂鱼虾。</summary>
    IEnumerator ActivateGameplayAfterCover()
    {
        while (BootstrapLoading.IsVisible || BootstrapCover.IsVisible)
            yield return null;
        if (_gameplayLive) yield break;
        _gameplayLive = true;

        // 主界面/主 HUD 就绪后延后一帧预热常用广告位（不阻塞首屏；编辑器/非微信为空操作）。
        StartCoroutine(CoPreloadCommonAds());

        // 常驻试用到期监测（场景内只挂一个）
        if (GetComponent<MorphTrialWatcher>() == null)
            gameObject.AddComponent<MorphTrialWatcher>();

        // 换回玩家生效形态（临时试用中也按试用形态重生；否则为永久装备）
        MorphShop.EnsureLoaded();
        if (MorphShop.EffectiveId != "ShuiMu")
            _jelly?.RespawnEquipped();
        else
            _jelly?.PlayAmbientIdle(randomPhase: false);

        int offlineSpawned = 0;
        bool hasOffline = false;
        if (_trialBubble != null)
            _trialBubble.SpawningEnabled = true;
        if (_rewardBox != null)
            _rewardBox.SpawningEnabled = true;

        if (_trash != null)
        {
            _trash.SpawningEnabled = true;
            int want = _pendingOfflineTrash > 0 ? _pendingOfflineTrash : 1;
            int spawned = _trash.SpawnBatch(want);
            if (_pendingOfflineTrash > 0)
            {
                offlineSpawned = spawned;
                hasOffline = true;
                Debug.Log("离线补给：离开 " + (_pendingOfflineSec / 3600f).ToString("0.##") +
                          " 小时 → 刷垃圾 " + spawned + "/" + _pendingOfflineTrash);
            }
        }

        if (_jelly != null && _jelly.Jelly != null && _zones != null)
        {
            gameObject.AddComponent<FishSilhouetteField>().Bind(_jelly.Jelly, _zones);
            gameObject.AddComponent<XiaSwimmerField>().Bind(_jelly.Jelly);
            // 深度奇观导演：绑定到最终形态的水母与漂移系统（Ascended 事件）
            var wd = gameObject.AddComponent<WonderDirector>();
            wd.Bind(_drift, _jelly.Jelly);
        }

        // 新手引导优先；离线归来排在引导之后（见 41）
        bool willGuide = !NewbieGuide.SkipAutoOnce
                         && SleepBugSave.I != null
                         && !SleepBugSave.I.IsGuideDone;
        NewbieGuide.Ensure().TryAutoStart();
        if (hasOffline)
        {
            string offlineBody = "海里多了 " + offlineSpawned + " 件漂浮物，点一点收集水滴";
            if (willGuide)
                StartCoroutine(PlayOfflineAfterGuide(offlineBody));
            else if (SurfaceWonder.I != null)
                SurfaceWonder.I.PlayCustom("离线归来", offlineBody);
            else
                _hud?.ShowMilestone("离线归来", offlineBody);
        }

        SleepBugSave.I?.Flush("gameplay-live");
    }

    IEnumerator CoPreloadCommonAds()
    {
        yield return null;
        SleepBugAd.Preload(SleepBugAd.ReasonTideDouble);
        SleepBugAd.Preload(SleepBugAd.ReasonTideStamina);
        SleepBugAd.Preload(SleepBugAd.ReasonMorphTrial);
        SleepBugAd.Preload(SleepBugAd.ReasonRewardBox);
        SleepBugAd.Preload(SleepBugAd.ReasonSignInMakeup);
    }

    IEnumerator PlayOfflineAfterGuide(string body)
    {
        // 等引导入队并播完
        yield return null;
        while (SurfaceWonder.IsBusy)
            yield return null;
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayCustom("离线归来", body);
        else
            _hud?.ShowMilestone("离线归来", body);
    }

    static void SafeStep(ref bool failed, System.Action step)
    {
        if (failed || step == null) return;
        try { step(); }
        catch (System.Exception e)
        {
            failed = true;
            Debug.LogException(e);
        }
    }

    void EnterCoverAnyway()
    {
        if (_loading == null) return;
        _loading.SetProgress(1f, "游戏加载中…");
        var loading = _loading;
        _loading = null;
        loading.Finish(() =>
        {
            if (SkipCoverOnce)
            {
                SkipCoverOnce = false;
                EnterGameplayWithoutCover();
            }
            else
            {
                gameObject.AddComponent<BootstrapCover>();
                StartCoroutine(ActivateGameplayAfterCover());
            }
        });
    }

    void OnZoneChanged(DepthZoneSystem.Zone zone)
    {
        if (!_gameplayLive || BootstrapLoading.IsVisible || BootstrapCover.IsVisible) return;
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayZone(zone);
        else
            _hud?.ShowMilestone(zone.Name, zone.Desc);
    }

    void OnDestroy()
    {
        if (_zones != null) _zones.ZoneChanged -= OnZoneChanged;
        SleepBugSave.I?.Flush("bootstrap-destroy");
    }

    void EnsureMobileBloomQuality()
    {
        // WebGL / 移动端：沿用工程既有 URP Balanced 配置，不做运行时改写。
#if UNITY_WEBGL && !UNITY_EDITOR
        Debug.Log("[SleepBug] WebGL 画质沿用工程 URP 配置");
#elif UNITY_ANDROID || UNITY_IOS
        Debug.Log("[SleepBug] 移动端画质沿用工程 URP 配置");
#endif
    }

    void WritePlayReport()
    {
        try
        {
            var dir = Path.Combine(Application.dataPath, "..", "Temp");
            Directory.CreateDirectory(dir);
            var lines =
                "SleepBug Play Report\n" +
                "time=" + System.DateTime.Now.ToString("s") + "\n" +
                "depth=" + (_drift != null ? _drift.Depth.ToString("0.#") : "?") + "\n" +
                "form=" + MorphShop.Active.Id + "\n";
            File.WriteAllText(Path.Combine(dir, "SleepBugPlayReport.txt"), lines);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("WritePlayReport: " + e.Message);
        }
    }
}
