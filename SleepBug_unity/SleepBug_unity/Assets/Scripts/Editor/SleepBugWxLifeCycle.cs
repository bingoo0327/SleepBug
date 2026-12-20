using System;
using System.IO;
using System.Text;
using UnityEngine;
using WeChatWASM;

/// <summary>
/// 微信小游戏导出生命周期钩子：在模板复制/占位符替换完成后，往导出的 game.js
/// 注入 DataNexus 包装层 import。只改 game.js 的 import 行，不覆盖基础模板文件。
/// </summary>
public class SleepBugWxLifeCycle : LifeCycleBase
{
    const string ImportLine = "import './dn-sdk-minigame/dn-sdk';";
    const string AnchorLine = "import './weapp-adapter';";
    const string ImportMarker = "dn-sdk-minigame/dn-sdk";
    const string MetaIgnoreRule = @"\.meta$";
    const string DnTemplateRelDir = "Assets/WX-WASM-SDK-V2/Editor/template/minigame/dn-sdk-minigame";

    /// <summary>自定义模板复制时排除 Unity .meta，避免把编辑器元文件带进小游戏包。</summary>
    public override void beforeCoverTemplate()
    {
        try
        {
            if (BuildTemplate.IgnoreRules != null && !BuildTemplate.IgnoreRules.Contains(MetaIgnoreRule))
            {
                BuildTemplate.IgnoreRules.Add(MetaIgnoreRule);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugDN] beforeCoverTemplate 异常：" + e);
        }
    }

    public override void afterBuildTemplate()
    {
        try
        {
            string dst = WXRuntimeExtEnvDef.IsPreviewing
                ? WXRuntimeExtEnvDef.PreviewDst
                : BuildTemplateHelper.DstMinigameDir;

            if (!EnsureDnSdkImport(dst))
            {
                Debug.LogWarning("[SleepBugDN] game.js import 未注入，目标目录：" + dst);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugDN] afterBuildTemplate 异常：" + e);
        }
    }

    /// <summary>
    /// 每次导出都从模板同步 dn-sdk.js（覆盖）与缺失的 index.js 到产物 dn-sdk-minigame，
    /// 保证产物 bridge 与模板逐字节一致（含 trackEvent 导出）；随后幂等检查/注入 game.js import。
    /// 供 afterBuildTemplate 与 SleepBugBuild 兜底共用。
    /// 返回 false 表示缺少模板文件或 game.js，调用方可据此报构建错误。
    /// </summary>
    public static bool EnsureDnSdkImport(string miniDir)
    {
        if (string.IsNullOrEmpty(miniDir)) return false;

        try
        {
            var sdkDir = Path.Combine(miniDir, "dn-sdk-minigame");
            var sdkEntry = Path.Combine(sdkDir, "index.js");
            var wrapper = Path.Combine(sdkDir, "dn-sdk.js");
            var gameJs = Path.Combine(miniDir, "game.js");

            var tplDir = Path.GetFullPath(DnTemplateRelDir);
            var tplWrapper = Path.Combine(tplDir, "dn-sdk.js");
            var tplEntry = Path.Combine(tplDir, "index.js");
            if (!File.Exists(tplWrapper))
            {
                Debug.LogError("[SleepBugDN] 缺少模板 dn-sdk.js：" + tplWrapper);
                return false;
            }
            Directory.CreateDirectory(sdkDir);
            File.Copy(tplWrapper, wrapper, true);
            if (!File.Exists(sdkEntry))
            {
                if (!File.Exists(tplEntry))
                {
                    Debug.LogError("[SleepBugDN] 缺少模板 index.js：" + tplEntry);
                    return false;
                }
                File.Copy(tplEntry, sdkEntry, false);
            }
            if (!File.Exists(sdkEntry) || !File.Exists(wrapper))
            {
                Debug.LogError("[SleepBugDN] 缺少模板文件：" + sdkEntry + " / " + wrapper);
                return false;
            }
            if (!File.Exists(gameJs))
            {
                Debug.LogError("[SleepBugDN] 缺少 game.js：" + gameJs);
                return false;
            }

            var js = File.ReadAllText(gameJs, Encoding.UTF8);
            if (js.IndexOf(ImportMarker, StringComparison.Ordinal) >= 0)
            {
                return true;
            }

            js = InsertAfterAnchor(js, AnchorLine, ImportLine);
            File.WriteAllText(gameJs, js, new UTF8Encoding(false));
            Debug.Log("[SleepBugDN] 已注入 game.js：" + ImportLine);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[SleepBugDN] EnsureDnSdkImport 异常：" + e);
            return false;
        }
    }

    static string InsertAfterAnchor(string js, string anchor, string importLine)
    {
        var newline = js.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";

        var anchorIndex = js.IndexOf(anchor, StringComparison.Ordinal);
        if (anchorIndex >= 0)
        {
            var lineEnd = js.IndexOf('\n', anchorIndex);
            if (lineEnd < 0) return js + newline + importLine;
            return js.Insert(lineEnd + 1, importLine + newline);
        }

        // 基础模板若调整了 weapp-adapter 行，退化到首个 import 之后。
        var firstImport = js.IndexOf("import ", StringComparison.Ordinal);
        if (firstImport >= 0)
        {
            var lineEnd = js.IndexOf('\n', firstImport);
            if (lineEnd < 0) return js + newline + importLine;
            return js.Insert(lineEnd + 1, importLine + newline);
        }

        return importLine + newline + js;
    }
}
