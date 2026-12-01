using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 新可玩形态脚手架：建目录、从 Crown 模板生成 *Tool.cs、打印 MorphShop 接入片段。
/// Controller 必须经 JellyThreeStateAnimGraph，禁止手写残缺图。
/// </summary>
public class MorphCharacterScaffoldWizard : ScriptableWizard
{
    [Tooltip("英文 PascalCase，用于文件夹与文件名，如 BlueBell")]
    public string CharacterName = "NewJelly";

    [Tooltip("MorphShop.Form.Id，默认与 CharacterName 相同")]
    public string MorphId = "";

    [Tooltip("商店显示名（可中文）")]
    public string DisplayName = "新形态";

    [Tooltip("商店简介")]
    public string Description = "新接入的可玩形态";

    public int Cost = 500;
    public float ScaleMul = 1f;
    public bool UseGel = true;

    const string TemplateGel = "Assets/Scripts/Editor/CrownTool.cs";
    const string TemplateLit = "Assets/Scripts/Editor/ZhangyuTool.cs";
    const string EditorDir = "Assets/Scripts/Editor";

    [MenuItem("SleepBug/角色/脚手架新形态…", false, 20)]
    static void Open()
    {
        DisplayWizard<MorphCharacterScaffoldWizard>(
            "Scaffold Morph Character",
            "Create Folders + Tool",
            "Cancel");
    }

    void OnWizardCreate()
    {
        if (!TryNormalize(out var name, out var err))
        {
            EditorUtility.DisplayDialog("Scaffold failed", err, "OK");
            return;
        }
        if (string.IsNullOrEmpty(MorphId)) MorphId = name;

        EnsureFolder("Assets/Art/Characters/" + name);
        EnsureFolder("Assets/Resources/Characters/" + name);

        var toolPath = EditorDir + "/" + name + "Tool.cs";
        if (AssetDatabase.LoadAssetAtPath<MonoScript>(toolPath) != null)
        {
            if (!EditorUtility.DisplayDialog(
                    "Tool exists",
                    toolPath + " 已存在。仍要覆盖吗？",
                    "Overwrite",
                    "Skip Tool"))
            {
                WriteReadme(name);
                LogMorphShopSnippet(name);
                return;
            }
        }

        if (!WriteToolFromTemplate(name, toolPath))
        {
            EditorUtility.DisplayDialog(
                "Scaffold failed",
                "无法从 " + (UseGel ? "CrownTool" : "ZhangyuTool") + " 生成模板",
                "OK");
            return;
        }

        WriteReadme(name);
        AssetDatabase.Refresh();
        LogMorphShopSnippet(name);

        var tool = AssetDatabase.LoadAssetAtPath<MonoScript>(toolPath);
        if (tool != null)
        {
            Selection.activeObject = tool;
            EditorGUIUtility.PingObject(tool);
        }

        EditorUtility.DisplayDialog(
            "Scaffold ready",
            name + " 目录与 " + name + "Tool.cs 已生成。\n\n" +
            "下一步：\n" +
            "1. 放入三态 FBX + 贴图（见 Art 下 ONBOARD.txt）\n" +
            "2. 把 Console 里的 MorphShop Form 贴进 MorphShop.cs\n" +
            "3. SleepBug → 角色 → 上架 → " + name + "\n" +
            "4. SleepBug → 角色 → 校验 Controller",
            "OK");
    }

    bool TryNormalize(out string name, out string error)
    {
        name = (CharacterName ?? "").Trim();
        error = null;
        if (name.Length < 2)
        {
            error = "CharacterName 太短";
            return false;
        }
        if (!Regex.IsMatch(name, @"^[A-Z][A-Za-z0-9_]*$"))
        {
            error = "CharacterName 须为英文 PascalCase（字母数字下划线，首字母大写）";
            return false;
        }
        if (name == "Crown" || name == "ShuiMu" || name == "Zhangyu" || name == "Cannonball" || name == "Pangxie")
        {
            error = name + " 已是现有角色，请换名";
            return false;
        }
        return true;
    }

    bool WriteToolFromTemplate(string name, string toolPath)
    {
        var template = UseGel ? TemplateGel : TemplateLit;
        var from = UseGel ? "Crown" : "Zhangyu";
        var absTemplate = Path.Combine(Directory.GetCurrentDirectory(), template.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(absTemplate))
        {
            Debug.LogError("[MorphScaffold] 缺少模板 " + template);
            return false;
        }

        var src = File.ReadAllText(absTemplate, Encoding.UTF8);
        src = src.Replace(from + "Tool", name + "Tool");
        if (UseGel)
            src = src.Replace("CrownJelly", string.IsNullOrEmpty(MorphId) ? name : MorphId);
        src = src.Replace(from + "Avatar", name + "Avatar");
        src = src.Replace("M_" + from + "Gel", "M_" + name + "Gel");
        src = src.Replace("M_" + from + "Lit", "M_" + name + "Lit");
        src = src.Replace(from + "_Base_color", name + "_Base_color");
        src = src.Replace("SleepBugSetup" + from, "SleepBugSetup" + name);
        src = src.Replace("Setup " + from, "Setup " + name);
        src = src.Replace("Fix " + from, "Fix " + name);
        src = src.Replace("接入 " + from, "接入 " + name);
        src = src.Replace("仅修复 " + from, "仅修复 " + name);
        src = src.Replace("\"" + from + "\"", "\"" + name + "\"");
        src = src.Replace("/" + from + "/", "/" + name + "/");
        src = src.Replace("/" + from + "_", "/" + name + "_");
        src = src.Replace(from + "_Idle", name + "_Idle");
        src = src.Replace(from + "_Charge", name + "_Charge");
        src = src.Replace(from + "_Up", name + "_Up");
        src = src.Replace(from + ".controller", name + ".controller");
        src = src.Replace(from + ".prefab", name + ".prefab");
        src = Regex.Replace(src, @"\b" + from + @"\b", name);

        var header =
            "// AUTO-SCAFFOLD from " + Path.GetFileName(template) +
            " — BuildController 必须保持 JellyThreeStateAnimGraph.Build\n" +
            "// MorphId=" + (string.IsNullOrEmpty(MorphId) ? name : MorphId) +
            " UseGel=" + UseGel + " Display=" + DisplayName + "\n";
        File.WriteAllText(
            Path.Combine(Directory.GetCurrentDirectory(), toolPath.Replace('/', Path.DirectorySeparatorChar)),
            header + src,
            new UTF8Encoding(false));
        return true;
    }

    void WriteReadme(string name)
    {
        var path = Path.Combine(
            Directory.GetCurrentDirectory(),
            ("Assets/Art/Characters/" + name + "/ONBOARD.txt").Replace('/', Path.DirectorySeparatorChar));
        var sb = new StringBuilder();
        sb.AppendLine("SleepBug morph onboard — " + name);
        sb.AppendLine("MorphId=" + (string.IsNullOrEmpty(MorphId) ? name : MorphId));
        sb.AppendLine("UseGel=" + UseGel + "  ScaleMul=" + ScaleMul + "  Cost=" + Cost);
        sb.AppendLine();
        sb.AppendLine("Put FBX here (30fps):");
        sb.AppendLine("  " + name + "_Idle.fbx");
        sb.AppendLine("  " + name + "_Charge.fbx");
        sb.AppendLine("  " + name + "_Up.fbx");
        sb.AppendLine();
        sb.AppendLine("Put runtime texture:");
        sb.AppendLine("  Assets/Resources/Characters/" + name + "/" + name + "_Base_color.png");
        sb.AppendLine();
        sb.AppendLine("Then: SleepBug → 角色 → 上架 → " + name);
        sb.AppendLine("Then: SleepBug → 角色 → 校验 Controller");
        sb.AppendLine("Controller MUST be built by JellyThreeStateAnimGraph only.");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }

    void LogMorphShopSnippet(string name)
    {
        var id = string.IsNullOrEmpty(MorphId) ? name : MorphId;
        var folder = name; // Resources folder = CharacterName
        var snip =
            "new Form\n" +
            "{\n" +
            "    Id = \"" + id + "\",\n" +
            "    Name = \"" + EscapeCs(DisplayName) + "\",\n" +
            "    Desc = \"" + EscapeCs(Description) + "\",\n" +
            "    Cost = " + Cost + ",\n" +
            "    Prefab = \"Characters/" + folder + "/" + name + "\",\n" +
            "    Controller = \"Characters/" + folder + "/" + name + "\",\n" +
            "    UpClip = \"" + name + "_Up\",\n" +
            "    ChargeClip = \"" + name + "_Charge\",\n" +
            "    ScaleMul = " + ScaleMul.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "f,\n" +
            "    UseGel = " + (UseGel ? "true" : "false") + ",\n" +
            "},";
        Debug.Log(
            "[MorphScaffold] 将以下 Form 追加到 MorphShop.Forms：\n" + snip +
            "\n\n跑完 Setup 后执行：SleepBug → 角色 → 校验 Controller");
    }

    static string EscapeCs(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
        var leaf = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
