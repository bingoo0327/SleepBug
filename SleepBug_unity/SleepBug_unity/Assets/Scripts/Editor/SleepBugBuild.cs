using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WeChatWASM;

[InitializeOnLoad]
public static class SleepBugBuild
{
    const string ScenePath = "Assets/Scenes/SleepBug_Main.unity";
    const string WxOutRel = "Builds/SleepBug_WX";
    const string AutoExportFlag = "Temp/SleepBugExportWx.flag";

    static SleepBugBuild()
    {
        EditorApplication.delayCall += TryAutoExportWeChat;
    }

    static void TryAutoExportWeChat()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var flag = Path.Combine(Directory.GetCurrentDirectory(), AutoExportFlag);
        if (!File.Exists(flag)) return;
        File.Delete(flag);
        Debug.Log("[SleepBug] 检测到自动导出标记，开始转微信小游戏（实机预览）…");
        BuildWeChatMinigame();
    }

    [MenuItem("SleepBug/打包/Windows 测试包")]
    public static void BuildWindows()
    {
        BuildTo(BuildTarget.StandaloneWindows64, "Builds/SleepBug_Win/SleepBug.exe");
    }

    [MenuItem("SleepBug/打包/微信小游戏")]
    public static void BuildWeChatMinigame()
    {
        if (!EnsureMorphPipelineReady()) return;
        AssignPreviewRefs();
        EditorSceneManager.SaveOpenScenes();

        var cfg = UnityUtil.GetEditorConf();
        if (cfg == null)
        {
            Debug.LogError("找不到微信 MiniGameConfig，请先打开菜单：微信小游戏 → 转换小游戏");
            return;
        }

        cfg.ProjectConf.projectName = "深海助眠";
        cfg.ProjectConf.Appid = "wx3072a5b0e7562da9";
        cfg.ProjectConf.relativeDST = WxOutRel;
        cfg.ProjectConf.DST = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), WxOutRel));
        cfg.ProjectConf.assetLoadType = 1;
        cfg.ProjectConf.compressDataPackage = true;
        // 防启动花屏：callmain 后先盖住封面，等 Unity 首帧再藏（官方推荐）
        cfg.ProjectConf.HideAfterCallMain = false;
        // 好友榜必须开：否则 SDK 会删 game.json 的 openDataContext / Layout / open-data
        cfg.SDKOptions.UseFriendRelation = true;
        cfg.CompileOptions.DevelopBuild = false;
        cfg.CompileOptions.Il2CppOptimizeSize = true;
        cfg.CompileOptions.profilingFuncs = false;
        cfg.CompileOptions.fbslim = true;
        cfg.CompileOptions.Webgl2 = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.High);
        PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.WebGL, Il2CppCompilerConfiguration.Master);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        // 真机预览保留左上角「调试」高度面板（里程滑条 / 跳深度带）
        EnsureScriptingDefine(BuildTargetGroup.WebGL, "SLEEPBUG_DEV");
        EnsureBloomSurvivesWeChatBuild();
        EnsureWxWebGLTemplate();
        Directory.CreateDirectory(cfg.ProjectConf.DST);
        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();

        var err = WXConvertCore.DoExport(true);
        var mini = Path.Combine(cfg.ProjectConf.DST, "minigame");
        var webgl = Path.Combine(cfg.ProjectConf.DST, "webgl");
        if (err == WXConvertCore.WXExportError.SUCCEED && Directory.Exists(mini))
        {
            StripWxDebugSymbols(mini);
            OverlayOpenData(mini);
            EnsureOpenDataInGameJson(mini);
            EnsureLoadingPageConfig(mini);
        }
        var reportPath = Path.Combine(cfg.ProjectConf.DST, "size-report.txt");
        var report = "WXConvertCore.DoExport = " + err + "\n" + FormatDirReport(mini, webgl);
        File.WriteAllText(reportPath, report);
        Debug.Log("[SleepBug] 微信包体统计已写入 " + reportPath + "\n" + report);

        if (err != WXConvertCore.WXExportError.SUCCEED)
            Debug.LogError("微信小游戏导出失败：" + err);
    }

    static bool EnsureMorphPipelineReady()
    {
        MoonJellyPrefabTool.EnsureAssets(true);
        ShuiMuTool.SetupAll(true);
        ZhangyuTool.SetupAll(true);
        PangxieTool.SetupAll(true);
        CannonballTool.SetupAll(true);
        CrownTool.SetupAll(true);
        // 本版不上架：MoonJellyfish_01 / PacificSeaNettle / Chrysaora 已挪到 Art/_ShelvedThisBuild
        BigFishSilhouetteTool.Setup(false);

        var morphReport = JellyMorphValidateTool.ValidateAll(logEach: true);
        if (morphReport.FailCount > 0)
        {
            Debug.LogError(
                "[SleepBugBuild] Morph Controller 校验失败，中止打包：\n" + morphReport.Summary);
            return false;
        }
        return true;
    }

    static void EnsureScriptingDefine(BuildTargetGroup group, string symbol)
    {
        if (string.IsNullOrEmpty(symbol)) return;
        var raw = PlayerSettings.GetScriptingDefineSymbolsForGroup(group) ?? "";
        var parts = raw.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == symbol)
            {
                Debug.Log("[SleepBug] 已含脚本宏 " + symbol + "（" + group + "）");
                return;
            }
        }
        var next = string.IsNullOrEmpty(raw) ? symbol : raw + ";" + symbol;
        PlayerSettings.SetScriptingDefineSymbolsForGroup(group, next);
        Debug.Log("[SleepBug] 已加入脚本宏 " + symbol + "（" + group + "）→ 真机保留调试高度面板");
    }

    static void StripWxDebugSymbols(string mini)
    {
        foreach (var name in new[] { "webgl.wasm.symbols.unityweb", "webgl.wasm.symbols.unityweb.br" })
        {
            var p = Path.Combine(mini, name);
            if (File.Exists(p))
            {
                File.Delete(p);
                Debug.Log("[SleepBug] 已从上传包移除调试符号：" + name);
            }
        }
    }

    /// <summary>
    /// 导出后覆盖开放数据域：key=cleanup_total，文案「清理总量」。
    /// 源：Assets/WX-OpenData/open-data（每次构建保留，避免被 wechat-default 冲掉）。
    /// </summary>
    static void OverlayOpenData(string mini)
    {
        var src = Path.GetFullPath("Assets/WX-OpenData/open-data");
        if (!Directory.Exists(src))
        {
            Debug.LogWarning("[SleepBug] 缺少 Assets/WX-OpenData/open-data，跳过开放域覆盖");
            return;
        }
        var dst = Path.Combine(mini, "open-data");
        CopyDirSkipMeta(src, dst);
        Debug.Log("[SleepBug] 已覆盖开放数据域 → " + dst + " (RANK_KEY=cleanup_total)");
    }

    /// <summary>
    /// 兜底：若 UseFriendRelation 未生效导致 SDK 删了配置，写回 openDataContext + Layout。
    /// 结构对齐 Packages/.../wechat-default/game.json。
    /// </summary>
    static void EnsureOpenDataInGameJson(string mini)
    {
        var path = Path.Combine(mini, "game.json");
        if (!File.Exists(path)) return;
        var json = File.ReadAllText(path, Encoding.UTF8);
        bool changed = false;

        if (!json.Contains("\"openDataContext\""))
        {
            // 插在首个配置块内：优先跟在 deviceOrientation 后
            if (json.Contains("\"deviceOrientation\""))
            {
                var idx = json.IndexOf("\"deviceOrientation\"");
                var colon = json.IndexOf(':', idx);
                var comma = json.IndexOf(',', colon);
                if (comma > 0)
                {
                    json = json.Insert(comma + 1, "\n  \"openDataContext\": \"open-data\",");
                    changed = true;
                }
            }
            else if (json.Contains("\"workers\""))
            {
                json = json.Replace("\"workers\"", "\"openDataContext\": \"open-data\",\n  \"workers\"");
                changed = true;
            }
            else
            {
                Debug.LogWarning("[SleepBug] game.json 无法插入 openDataContext，请人工检查");
            }
        }

        if (!json.Contains("\"Layout\""))
        {
            const string layoutBlock =
                "\"Layout\": {\n" +
                "      \"version\": \"1.0.16\",\n" +
                "      \"provider\": \"wx7a727ff7d940bb3f\",\n" +
                "      \"contexts\": [\n" +
                "        {\n" +
                "          \"type\": \"openDataContext\"\n" +
                "        }\n" +
                "      ]\n" +
                "    }";
            if (json.Contains("\"UnityPlugin\""))
            {
                // UnityPlugin 块后补 Layout（在 plugins 对象内）
                var up = json.IndexOf("\"UnityPlugin\"");
                var brace = json.IndexOf('{', up);
                if (brace > 0)
                {
                    int depth = 0;
                    int end = -1;
                    for (int i = brace; i < json.Length; i++)
                    {
                        if (json[i] == '{') depth++;
                        else if (json[i] == '}')
                        {
                            depth--;
                            if (depth == 0) { end = i; break; }
                        }
                    }
                    if (end > 0)
                    {
                        json = json.Insert(end + 1, ",\n    " + layoutBlock);
                        changed = true;
                    }
                }
            }
            else if (json.Contains("\"plugins\""))
            {
                json = json.Replace("\"plugins\": {", "\"plugins\": {\n    " + layoutBlock + ",");
                changed = true;
            }
        }

        if (!changed)
        {
            Debug.Log("[SleepBug] game.json 已含 openDataContext / Layout，无需写回");
            return;
        }

        File.WriteAllText(path, json, new UTF8Encoding(false));
        Debug.Log("[SleepBug] 已写回 game.json openDataContext + Layout 插件");
    }

    /// <summary>
    /// 修启动花屏：微信加载页切到 Unity Splash 时，内置 unity_logo 贴图常花屏。
    /// - hideAfterCallmain=false：等首帧就绪再藏封面，避开花屏过渡
    /// - iconConfig.visible=false：不显示底部 Unity logo
    /// </summary>
    static void EnsureLoadingPageConfig(string mini)
    {
        var path = Path.Combine(mini, "game.js");
        if (!File.Exists(path)) return;
        var js = File.ReadAllText(path, Encoding.UTF8);
        var orig = js;

        // hideAfterCallmain: true → false
        js = System.Text.RegularExpressions.Regex.Replace(
            js,
            @"hideAfterCallmain\s*:\s*true",
            "hideAfterCallmain: false");

        // iconConfig.visible: true → false（只改 iconConfig 块内的 visible）
        js = System.Text.RegularExpressions.Regex.Replace(
            js,
            @"(iconConfig\s*:\s*\{[\s\S]*?visible\s*:\s*)true",
            "$1false");

        if (js == orig)
        {
            Debug.Log("[SleepBug] game.js 加载页已是目标配置（无 Unity logo / 不立刻藏封面）");
            return;
        }

        File.WriteAllText(path, js, new UTF8Encoding(false));
        Debug.Log("[SleepBug] 已修补 game.js：隐藏 Unity logo + hideAfterCallmain=false（防启动花屏）");
    }

    static void EnsureWxWebGLTemplate()
    {
        const string destRel = "Assets/WebGLTemplates/WXTemplate2022";
        var dest = Path.GetFullPath(destRel);
        var index = Path.Combine(dest, "index.html");
        if (!File.Exists(index))
        {
            var src = Path.GetFullPath("Packages/com.qq.weixin.minigame/WebGLTemplates");
            var destRoot = Path.GetFullPath("Assets/WebGLTemplates");
            Directory.CreateDirectory(destRoot);
            CopyDirSkipMeta(src, destRoot);
        }

        AssetDatabase.Refresh();
        PlayerSettings.WebGL.template = "PROJECT:WXTemplate2022";
    }

    /// <summary>
    /// 打包前钉死 Bloom 存活条件：WebGL→Balanced、HDR、不裁后处理 Variant。
    /// Always Included 里已挂 Bloom/UberPost/LutBuilderHdr（见 GraphicsSettings）。
    /// </summary>
    static void EnsureBloomSurvivesWeChatBuild()
    {
        // 0 Performant / 1 Balanced / 2 High Fidelity — 文档 15：微信用 Balanced
        QualitySettings.SetQualityLevel(1, true);

        // UniversalRenderPipelineGlobalSettings 类型对用户程序集不可见，用 SerializedObject 改 YAML 字段
        var urpGlobal = AssetDatabase.LoadMainAssetAtPath("Assets/UniversalRenderPipelineGlobalSettings.asset");
        if (urpGlobal != null)
        {
            var so = new SerializedObject(urpGlobal);
            var stripPp = so.FindProperty("m_StripUnusedPostProcessingVariants");
            if (stripPp != null && stripPp.boolValue)
            {
                stripPp.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urpGlobal);
            }
        }

        var performant = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
            "Assets/Settings/URP-Performant.asset");
        if (performant != null && !performant.supportsHDR)
        {
            var so = new SerializedObject(performant);
            var hdr = so.FindProperty("m_SupportsHDR");
            if (hdr != null)
            {
                hdr.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(performant);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[SleepBug] 微信构建 Bloom 保活：Quality=Balanced, StripUnusedPP=off, Performant.HDR 已检查");
    }

    static void CopyDirSkipMeta(string src, string dest)
    {
        Directory.CreateDirectory(dest);
        foreach (var file in Directory.GetFiles(src))
        {
            if (file.EndsWith(".meta", System.StringComparison.OrdinalIgnoreCase)) continue;
            File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), true);
        }
        foreach (var dir in Directory.GetDirectories(src))
            CopyDirSkipMeta(dir, Path.Combine(dest, Path.GetFileName(dir)));
    }

    static string FormatDirReport(string mini, string webgl)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("minigame 目录: " + (Directory.Exists(mini) ? Mb(DirSize(mini)).ToString("0.00") + " MB" : "不存在"));
        sb.AppendLine("webgl 目录: " + (Directory.Exists(webgl) ? Mb(DirSize(webgl)).ToString("0.00") + " MB" : "不存在"));
        if (Directory.Exists(mini))
        {
            foreach (var sub in new[] { "wasmcode", "data-package", "Assets", "framework" })
            {
                var p = Path.Combine(mini, sub);
                if (Directory.Exists(p))
                    sb.AppendLine("  " + sub + ": " + Mb(DirSize(p)).ToString("0.00") + " MB");
            }

            foreach (var f in Directory.GetFiles(mini, "*", SearchOption.AllDirectories))
            {
                var len = new FileInfo(f).Length;
                if (len >= 256 * 1024)
                    sb.AppendLine("  file " + f.Substring(mini.Length).TrimStart('\\', '/') + ": " + Mb(len).ToString("0.00") + " MB");
            }

            var wasm = Path.Combine(mini, "wasmcode");
            var data = Path.Combine(mini, "data-package");
            var main = DirSize(mini) - (Directory.Exists(wasm) ? DirSize(wasm) : 0) - (Directory.Exists(data) ? DirSize(data) : 0);
            sb.AppendLine("对照（不含 webgl 中间产物）:");
            sb.AppendLine("  主包: " + Mb(main).ToString("0.00") + " MB  （限制 4MB）" + (main <= 4 * 1024 * 1024 ? " 合格" : " 超限"));
            sb.AppendLine("  minigame 合计: " + Mb(DirSize(mini)).ToString("0.00") + " MB  （限制 20MB）" + (DirSize(mini) <= 20 * 1024 * 1024 ? " 合格" : " 超限"));
        }

        return sb.ToString();
    }

    static float Mb(long bytes) => bytes / (1024f * 1024f);

    [MenuItem("SleepBug/打包/Android APK")]
    public static void BuildAndroid()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Debug.LogError(
                "当前 Unity 没有 Android 打包模块。\n" +
                "打开 Unity Hub → 安装 → 找到 2022.3.62f3 → 齿轮「添加模块」→ 勾选：\n" +
                "Android Build Support（含 OpenJDK、Android SDK & NDK）\n" +
                "装完重启 Unity，再点这个菜单。\n" +
                "若只想先看包体，可用菜单：SleepBug → 打包 → Windows 测试包");
            return;
        }

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.sleepbug.preview");
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.development = false;
        BuildTo(BuildTarget.Android, "Builds/SleepBug.apk");
    }

    static void BuildTo(BuildTarget target, string relativePath)
    {
        if (!EnsureMorphPipelineReady()) return;
        AssignPreviewRefs();
        EditorSceneManager.SaveOpenScenes();

        var apk = Path.Combine(Directory.GetCurrentDirectory(), relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(apk));

        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.productName = "深海助眠";

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = apk,
            target = target,
            options = BuildOptions.CompressWithLz4HC,
        };

        var report = BuildPipeline.BuildPlayer(opts);
        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            var bytes = Directory.Exists(apk)
                ? DirSize(apk)
                : new FileInfo(apk).Length;
            Debug.Log("打包成功：" + apk + "  约 " + (bytes / (1024f * 1024f)).ToString("0.00") + " MB");
        }
        else
        {
            Debug.LogError("打包失败：" + summary.result + "  errors=" + summary.totalErrors);
        }
    }

    static long DirSize(string path)
    {
        long size = 0;
        foreach (var f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            size += new FileInfo(f).Length;
        return size;
    }

    static void AssignPreviewRefs()
    {
        // 本版默认形态 = 普通水母（ShuiMu）；遗留 MoonJelly 资源已挪出 Resources
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SleepBugAssetLayout.JellyPrefab);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SleepBugAssetLayout.IdleAnim);

        var preview = Object.FindObjectOfType<MoonJellyPreview>();
        if (preview != null)
        {
            var so = new SerializedObject(preview);
            if (prefab != null) so.FindProperty("jellyPrefab").objectReferenceValue = prefab;
            if (clip != null) so.FindProperty("swimClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var boot = Object.FindObjectOfType<DeepSeaBootstrap>();
        if (boot != null)
        {
            var so = new SerializedObject(boot);
            if (prefab != null) so.FindProperty("jellyPrefab").objectReferenceValue = prefab;
            if (clip != null) so.FindProperty("swimClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
