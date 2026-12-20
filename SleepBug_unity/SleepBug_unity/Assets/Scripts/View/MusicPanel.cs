using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 音乐面板：与签到/海榜共用 UiModalShell（Id=music，Title=音乐，ShowFooter=false）。
/// 逐首渲染 MusicService.Catalog()：已拥有显示「使用中/使用」，点击切换当前 BGM；未拥有灰锁显示来源文案，不可点选。
/// 排版/字号/配色参照 SignInPanel 与 RankContent。
/// </summary>
public class MusicPanel : MonoBehaviour
{
    static readonly Color PlateIdle = new Color(0.62f, 0.72f, 0.82f, 0.12f);
    static readonly Color PlateSelected = new Color(0.82f, 0.96f, 1f, 0.26f);
    static readonly Color PlateLocked = new Color(0.45f, 0.52f, 0.58f, 0.10f);

    static readonly Color InkOn = new Color(0.91f, 0.957f, 1f, 0.95f);
    static readonly Color InkSub = new Color(0.72f, 0.86f, 0.94f, 0.85f);
    static readonly Color InkDim = new Color(0.44f, 0.52f, 0.58f, 0.50f);
    static readonly Color AccentCyan = new Color(0.64f, 0.96f, 1f, 1f);
    static readonly Color ActionOwned = new Color(0.80f, 0.95f, 1f, 0.92f);
    static readonly Color HintColor = new Color(0.54f, 0.66f, 0.72f, 0.95f);

    const float ListTop = 44f;
    const float ListWidth = 310f;
    const float RowHeight = 84f;
    const float RowGap = 10f;

    static MusicPanel _instance;

    RectTransform _contentRoot;
    RectTransform _listRoot;
    bool _openTracked;

    public static bool IsOpen => UiModalHost.CurrentId == "music" || UiModalHost.IsPageActive("music");

    public static void Open()
    {
        EnsureInstance();
        _instance.Show();
    }

    public static void Close()
    {
        if (!IsOpen) return;
        UiModalHost.Back();
    }

    static void EnsureInstance()
    {
        if (_instance != null) return;
        var host = new GameObject("MusicPanelHost");
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<MusicPanel>();
    }

    void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    void Show()
    {
        UiModalHost.Show(new UiModalHost.Page
        {
            Id = "music",
            Title = "音乐",
            ShowFooter = false,
            Build = parent =>
            {
                _contentRoot = BuildContent(parent);
                return _contentRoot != null ? _contentRoot.gameObject : null;
            },
            OnShown = () =>
            {
                RefreshRows();
                if (!_openTracked)
                {
                    _openTracked = true;
                    SleepBugTrack.TrackEvent("music_panel_open", "open", 0, "none", 0);
                }
            },
            OnHidden = () =>
            {
                _openTracked = false;
                _contentRoot = null;
                _listRoot = null;
            },
        });
    }

    RectTransform BuildContent(RectTransform parent)
    {
        var root = new GameObject("MusicContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        var hint = MakeLabel(rt, "Hint", "点选已拥有的曲目切换背景音乐", 13, FontStyle.Normal,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(16f)),
            UiSlices.Ds(320f, 20f));
        hint.color = HintColor;

        var listGo = new GameObject("MusicList");
        listGo.transform.SetParent(rt, false);
        _listRoot = listGo.AddComponent<RectTransform>();
        UiSlices.Anchor(_listRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -UiSlices.D(ListTop)), UiSlices.Ds(ListWidth, 320f));
        return rt;
    }

    void RefreshRows()
    {
        if (_listRoot == null) return;
        for (int i = _listRoot.childCount - 1; i >= 0; i--)
            Object.Destroy(_listRoot.GetChild(i).gameObject);

        var catalog = MusicService.Catalog();
        string currentId = MusicService.CurrentId();
        for (int i = 0; i < catalog.Length; i++)
        {
            var track = catalog[i];
            bool owned = MusicService.IsOwned(track.Id);
            bool selected = owned && track.Id == currentId;
            MakeRow(track, owned, selected, i);
        }
    }

    void MakeRow(MusicService.Track track, bool owned, bool selected, int index)
    {
        var go = new GameObject("MusicRow_" + track.Id);
        go.transform.SetParent(_listRoot, false);
        var rt = go.AddComponent<RectTransform>();
        float top = index * (RowHeight + RowGap);
        UiSlices.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -UiSlices.D(top)), UiSlices.Ds(ListWidth, RowHeight));

        // 底板：与签到七格同一套 S_CardSel 细框，按状态分档；整行作为点击热区。
        var plate = UiSlices.NewImage(rt, "Plate", UiSlices.CardSel, true);
        plate.type = Image.Type.Sliced;
        plate.color = selected ? PlateSelected : (owned ? PlateIdle : PlateLocked);
        Stretch(plate.rectTransform);
        plate.raycastTarget = true;

        // 曲目行左侧通用音乐徽章（三首曲目共用同一枚；未拥有同样显示灰锁态）。
        var icon = UiSlices.NewImage(rt, "Icon", SignInCellView.IconMusicRes, false);
        UiSlices.Anchor(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(UiSlices.D(12f), 0f), UiSlices.Ds(40f, 40f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.color = owned ? InkOn : InkDim;

        var name = MakeLabel(rt, "Name", track.Name, 16, FontStyle.Bold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(UiSlices.D(64f), -UiSlices.D(14f)),
            UiSlices.Ds(200f, 24f));
        name.color = selected ? AccentCyan : (owned ? InkOn : InkDim);

        var source = MakeLabel(rt, "Source", track.SourceLabel, 12, FontStyle.Normal,
            TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(UiSlices.D(64f), -UiSlices.D(42f)),
            UiSlices.Ds(200f, 24f));
        source.color = owned ? InkSub : InkDim;

        string actionText = selected ? "使用中" : (owned ? "使用" : "未解锁");
        var action = MakeLabel(rt, "Action", actionText, 13, FontStyle.Bold, TextAnchor.MiddleRight,
            new Vector2(1f, 0.5f), new Vector2(-UiSlices.D(16f), 0f), UiSlices.Ds(82f, 30f));
        action.color = selected ? AccentCyan : (owned ? ActionOwned : InkDim);

        if (!owned) return; // 未拥有：灰锁态，不可点选

        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = plate;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        string id = track.Id;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => OnRowClicked(id));
    }

    void OnRowClicked(string id)
    {
        if (UiModalHost.IsBusy) return;
        if (!MusicService.IsOwned(id)) return;
        if (MusicService.CurrentId() == id) return;
        if (!MusicService.SetCurrent(id)) return;
        RefreshRows();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text MakeLabel(Transform parent, string name, string text, int designSize, FontStyle style,
        TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(
            Mathf.Approximately(anchor.x, 0f) ? 0f : (Mathf.Approximately(anchor.x, 1f) ? 1f : 0.5f),
            Mathf.Approximately(anchor.y, 1f) ? 1f : (Mathf.Approximately(anchor.y, 0f) ? 0f : 0.5f));
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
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
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
