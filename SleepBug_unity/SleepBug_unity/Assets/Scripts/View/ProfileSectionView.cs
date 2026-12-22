using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 设置页顶部「个人资料」区块：昵称 + UID + 每周改名规则 + 轻提示 + 编辑条。
/// 不展示头像；Prefab 未烘焙时由 SettingsPanel 运行时调用 <see cref="Create"/> 补建。
/// </summary>
public class ProfileSectionView : MonoBehaviour
{
    /// <summary>资料区设计稿高度（含反馈行与编辑条），旧 Prefab 滑杆整体下移量。</summary>
    public const float SectionHeightDesign = 208f;

    static readonly Color CaptionColor = new Color(0.54f, 0.66f, 0.72f, 0.9f);
    static readonly Color NicknameColor = new Color(0.91f, 0.957f, 1f, 1f);
    static readonly Color UidColor = new Color(0.54f, 0.66f, 0.72f, 0.95f);
    static readonly Color RuleColor = new Color(0.62f, 0.72f, 0.82f, 0.8f);
    static readonly Color FeedbackColor = new Color(0.68f, 0.88f, 0.86f, 0.95f);
    static readonly Color FeedbackErrorColor = new Color(0.96f, 0.64f, 0.58f, 0.95f);
    static readonly Color ButtonPlateColor = new Color(0.62f, 0.72f, 0.82f, 0.22f);
    static readonly Color ButtonLabelColor = new Color(0.91f, 0.957f, 1f, 0.95f);
    static readonly Color SectionPlateColor = new Color(0.62f, 0.72f, 0.82f, 0.08f);
    static readonly Color EditPlateColor = new Color(0.62f, 0.72f, 0.82f, 0.16f);

    public Text nicknameText;
    public Text uidText;
    public Text ruleText;
    public Text feedbackText;
    public Button modifyButton;
    public Button copyButton;
    public RectTransform editRoot;
    public Text editText;
    public Button cancelButton;

    string _editValue = "";

    public bool IsEditing => editRoot != null && editRoot.gameObject.activeSelf;
    public string EditValue => _editValue ?? "";

    /// <summary>代码构建资料区节点并挂到设置内容根下。</summary>
    public static ProfileSectionView Create(RectTransform parent)
    {
        var root = new GameObject("ProfileSection");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -UiSlices.D(8f)), UiSlices.Ds(340f, SectionHeightDesign));

        var view = root.AddComponent<ProfileSectionView>();

        var plate = root.AddComponent<Image>();
        var cardSprite = UiSlices.Get(UiSlices.CardSel);
        plate.sprite = cardSprite != null ? cardSprite : UiSlices.White();
        plate.type = cardSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        plate.color = SectionPlateColor;
        plate.raycastTarget = false;

        var caption = MakeLabel(rt, "Caption", "个人资料", 12, FontStyle.Normal, TextAnchor.MiddleLeft,
            14f, 6f, 120f, 16f);
        caption.color = CaptionColor;

        var nick = MakeLabel(rt, "Nickname", ProfileServer.FallbackNickname, 17, FontStyle.Bold,
            TextAnchor.MiddleLeft, 14f, 30f, 214f, 34f);
        nick.color = NicknameColor;
        view.nicknameText = nick;

        Text modifyLabel;
        view.modifyButton = MakeButton(rt, "ModifyButton", "修改昵称", 236f, 31f, 92f, 32f, 13,
            out modifyLabel);

        var uid = MakeLabel(rt, "Uid", "UID：" + ProfileServer.PlaceholderUid, 12, FontStyle.Normal,
            TextAnchor.MiddleLeft, 14f, 72f, 232f, 22f);
        uid.color = UidColor;
        view.uidText = uid;

        Text copyLabel;
        view.copyButton = MakeButton(rt, "CopyButton", "复制", 264f, 71f, 64f, 24f, 12,
            out copyLabel);

        var rule = MakeLabel(rt, "Rule", RuleText(1), 11, FontStyle.Normal, TextAnchor.MiddleLeft,
            14f, 102f, 312f, 16f);
        rule.color = RuleColor;
        view.ruleText = rule;

        var feedback = MakeLabel(rt, "Feedback", "", 11, FontStyle.Normal, TextAnchor.MiddleLeft,
            14f, 126f, 312f, 16f);
        feedback.color = FeedbackColor;
        view.feedbackText = feedback;

        // 编辑条：Canvas 内展示系统键盘当前输入值，取消按钮收起键盘；确认由键盘完成键触发。
        var editGo = new GameObject("EditStrip");
        editGo.transform.SetParent(rt, false);
        var editRt = editGo.AddComponent<RectTransform>();
        PlaceTopLeft(editRt, 8f, 150f, 324f, 44f);
        var editPlate = editGo.AddComponent<Image>();
        editPlate.sprite = cardSprite != null ? cardSprite : UiSlices.White();
        editPlate.type = cardSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        editPlate.color = EditPlateColor;
        editPlate.raycastTarget = false;

        var edit = MakeLabel(editRt, "EditText", "", 16, FontStyle.Normal, TextAnchor.MiddleLeft,
            12f, 2f, 232f, 40f);
        edit.color = NicknameColor;
        view.editText = edit;

        Text cancelLabel;
        view.cancelButton = MakeButton(editRt, "CancelButton", "取消", 260f, 8f, 56f, 28f, 12,
            out cancelLabel);

        view.editRoot = editRt;
        editGo.SetActive(false);
        return view;
    }

    public static string RuleText(int remaining)
    {
        return remaining > 0
            ? "每周可修改 1 次 · 本周剩余 1 次"
            : "本周昵称已修改，下周一起可再改";
    }

    public void RefreshDisplay(string nickname, string uid, int remaining)
    {
        SetNicknameDisplay(nickname);
        SetUidDisplay(uid);
        SetRule(remaining);
    }

    public void SetNicknameDisplay(string nickname)
    {
        if (nicknameText == null) return;
        string s = string.IsNullOrEmpty(nickname) ? "" : nickname.Trim();
        if (s.Length == 0) s = ProfileServer.FallbackNickname;
        nicknameText.text = ProfileServer.TruncateForDisplay(s, ProfileServer.MaxNicknameCodepoints);
    }

    public void SetUidDisplay(string uid)
    {
        if (uidText == null) return;
        uidText.text = "UID：" + ProfileServer.DisplayUid(uid);
    }

    public void SetRule(int remaining)
    {
        if (ruleText == null) return;
        ruleText.text = RuleText(remaining);
    }

    public void SetFeedback(string text, bool error)
    {
        if (feedbackText == null) return;
        feedbackText.text = text ?? "";
        feedbackText.color = error ? FeedbackErrorColor : FeedbackColor;
    }

    public void ShowEditStrip(string initialValue)
    {
        if (editRoot == null) return;
        editRoot.gameObject.SetActive(true);
        SetEditValue(initialValue);
    }

    public void HideEditStrip()
    {
        if (editRoot == null) return;
        editRoot.gameObject.SetActive(false);
    }

    public void SetEditValue(string value)
    {
        _editValue = value ?? "";
        if (editText != null)
            editText.text = ProfileServer.TruncateForDisplay(_editValue, ProfileServer.MaxNicknameCodepoints);
    }

    static void PlaceTopLeft(RectTransform rt, float x, float top, float w, float h)
    {
        UiSlices.Anchor(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(UiSlices.D(x), -UiSlices.D(top)), UiSlices.Ds(w, h));
    }

    static Text MakeLabel(Transform parent, string name, string text, int designSize, FontStyle style,
        TextAnchor align, float x, float top, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        PlaceTopLeft(rt, x, top, w, h);
        var t = go.AddComponent<Text>();
        bool wantBold = style == FontStyle.Bold;
        if (wantBold && DepthHUD.UiFontBold != null)
        {
            t.font = DepthHUD.UiFontBold;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont != null
                ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = style;
        }
        t.fontSize = Mathf.RoundToInt(UiSlices.D(designSize));
        t.alignment = align;
        t.color = Color.white;
        t.text = text ?? "";
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        return t;
    }

    static Button MakeButton(Transform parent, string name, string label, float x, float top,
        float w, float h, int designFontSize, out Text labelText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        PlaceTopLeft(rt, x, top, w, h);

        var img = go.AddComponent<Image>();
        var sprite = UiSlices.Get(UiSlices.CardSel);
        img.sprite = sprite != null ? sprite : UiSlices.White();
        img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = ButtonPlateColor;
        img.raycastTarget = true;

        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;

        var t = MakeLabel(rt, "Label", label, designFontSize, FontStyle.Normal, TextAnchor.MiddleCenter,
            0f, 0f, w, h);
        t.color = ButtonLabelColor;
        labelText = t;
        return btn;
    }
}
