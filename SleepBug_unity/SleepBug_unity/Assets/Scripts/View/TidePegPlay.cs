using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 潮涌井一局：5 回合向上弹水泡，无失败，结算水滴（封顶 40）。
/// 运行时搭 UI 场，不另开场景，方便与主玩法水母并行开发。
/// </summary>
public class TidePegPlay : MonoBehaviour
{
    public const int Rounds = 5;
    public const int DropCap = 40;
    const float BallR = 0.028f;
    const float PegR = 0.032f;
    const float LaunchSpeed = 1.55f;
    const float Gravity = -0.42f;
    const float RoundLimit = 15f;

    enum Kind { White, Red, Gold }
    enum Phase { Aim, Fly, Pick, Settle }

    struct Peg
    {
        public Vector2 P;
        public Kind K;
        public bool Scored;
        public RectTransform Rt;
        public Image Img;
    }

    static TidePegPlay _instance;
    GameObject _root;
    RectTransform _board;
    RectTransform _ballRt;
    Image _ballImg;
    RectTransform _aimLine;
    Text _hud;
    Text _tip;
    GameObject _pickRoot;
    Text[] _pickLabels;
    Button[] _pickBtns;

    Peg[] _pegs;
    Vector2 _ball;
    Vector2 _vel;
    float _aimDeg;
    bool _aiming;
    bool _pickEndsRound;
    Phase _phase;
    int _round;
    int _earned;
    float _t0;
    float _speedMul = 1f;
    float _magnet;
    float _buoy;
    readonly List<string> _build = new List<string>();
    readonly List<int> _pickIds = new List<int>();

    public static bool IsPlaying => _instance != null && _instance._root != null && _instance._root.activeSelf;

    public static void StartRun()
    {
        if (_instance == null)
        {
            var host = new GameObject("TidePegPlayHost");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<TidePegPlay>();
            _instance.Build();
        }
        _instance.Begin();
    }

    public static void Abort()
    {
        if (_instance != null) _instance.EndRun(false);
    }

    void Build()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        _root = new GameObject("TidePegPlay");
        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;
        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSlices.RefRes;
        scaler.matchWidthOrHeight = 1f;   // 高度优先：纵向按屏高缩放，iPad 竖屏不裁上下
        _root.AddComponent<GraphicRaycaster>();
        _root.AddComponent<UiSafeArea>();

        // 根归一化为整屏（根 Canvas 无父矩形，走单点锚 + 尺寸/中心写法）。
        var rootRt = _root.GetComponent<RectTransform>() ?? _root.AddComponent<RectTransform>();
        UiSafeArea.StretchFull(rootRt);

        var bg = new GameObject("Bg");
        bg.transform.SetParent(_root.transform, false);
        var bgRt = bg.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.02f, 0.07f, 0.12f, 0.96f);
        bgImg.raycastTarget = true;
        // 背景铺到物理屏幕，避免安全区根缩进后上下露出主玩法背景条。
        UiSafeArea.StretchToScreen(bgRt);

        var et = bg.AddComponent<EventTrigger>();
        AddTrig(et, EventTriggerType.PointerDown, OnPtrDown);
        AddTrig(et, EventTriggerType.Drag, OnPtrDrag);
        AddTrig(et, EventTriggerType.PointerUp, OnPtrUp);

        _hud = MakeText(_root.transform, "Hud", 16, FontStyle.Bold, TextAnchor.MiddleCenter);
        UiSlices.Anchor(_hud.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(18f)), UiSlices.Ds(340f, 48f));
        _hud.color = new Color(0.91f, 0.957f, 1f, 1f);

        var back = UiSlices.NewImage(_root.transform, "Back", UiSlices.Chip);
        back.raycastTarget = true;
        UiSlices.Anchor(back.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(UiSlices.D(12f), -UiSlices.D(16f)), UiSlices.Ds(44f, 44f));
        var bi = UiSlices.NewImage(back.rectTransform, "I", UiSlices.IconBack, false);
        UiSlices.Anchor(bi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(22f, 22f));
        var backBtn = back.gameObject.AddComponent<Button>();
        UiButtonPressSound.Attach(backBtn, PressSoundKind.Ui);
        backBtn.onClick.AddListener(() =>
        {
            EndRun(false);
        });

        _board = new GameObject("Board").AddComponent<RectTransform>();
        _board.SetParent(_root.transform, false);
        UiSlices.Anchor(_board, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, -UiSlices.D(20f)), UiSlices.Ds(340f, 620f));

        var boardBg = _board.gameObject.AddComponent<Image>();
        boardBg.sprite = UiSlices.Get(UiSlices.PanelGlass);
        boardBg.type = Image.Type.Sliced;
        // 白色 + 半透明：保留九宫格描边，同时透出底板后的玩法
        boardBg.color = new Color(1f, 1f, 1f, 0.72f);
        boardBg.raycastTarget = false;

        _aimLine = new GameObject("Aim").AddComponent<RectTransform>();
        _aimLine.SetParent(_board, false);
        _aimLine.anchorMin = _aimLine.anchorMax = new Vector2(0f, 0f);
        _aimLine.pivot = new Vector2(0.5f, 0f);
        _aimLine.sizeDelta = new Vector2(4f, 180f);
        var aimImg = _aimLine.gameObject.AddComponent<Image>();
        aimImg.sprite = UiSlices.White();
        aimImg.color = new Color(0.6f, 0.95f, 1f, 0.45f);
        aimImg.raycastTarget = false;

        _ballRt = new GameObject("Ball").AddComponent<RectTransform>();
        _ballRt.SetParent(_board, false);
        _ballImg = _ballRt.gameObject.AddComponent<Image>();
        _ballImg.sprite = UiSlices.Get(UiSlices.DropDot);
        _ballImg.raycastTarget = false;
        _ballImg.color = new Color(0.55f, 0.95f, 1f, 1f);

        _tip = MakeText(_root.transform, "Tip", 14, FontStyle.Normal, TextAnchor.MiddleCenter);
        UiSlices.Anchor(_tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, UiSlices.D(28f)), UiSlices.Ds(340f, 40f));
        _tip.color = new Color(0.72f, 0.83f, 0.89f, 1f);

        BuildPick();
        SpawnPegs();
    }

    void BuildPick()
    {
        _pickRoot = new GameObject("Pick");
        _pickRoot.transform.SetParent(_root.transform, false);
        var rt = _pickRoot.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var dim = _pickRoot.AddComponent<Image>();
        dim.color = new Color(0f, 0.02f, 0.05f, 0.55f);
        dim.raycastTarget = true;

        var title = MakeText(_pickRoot.transform, "PT", 18, FontStyle.Bold, TextAnchor.MiddleCenter);
        UiSlices.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, UiSlices.D(150f)), UiSlices.Ds(300f, 40f));
        title.text = "选一个贴到白点上";
        title.color = Color.white;

        _pickLabels = new Text[3];
        _pickBtns = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var card = UiSlices.NewImage(_pickRoot.transform, "C" + i, UiSlices.CardSel);
            card.raycastTarget = true;
            card.color = new Color(0.08f, 0.2f, 0.28f, 1f);
            UiSlices.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, UiSlices.D(60f - i * 90f)), UiSlices.Ds(280f, 76f));
            _pickLabels[i] = MakeText(card.rectTransform, "L", 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            UiSlices.Anchor(_pickLabels[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _pickBtns[i] = card.gameObject.AddComponent<Button>();
            UiButtonPressSound.Attach(_pickBtns[i], PressSoundKind.Ui);
            _pickBtns[i].onClick.AddListener(() => ChoosePick(idx));
        }
        _pickRoot.SetActive(false);
    }

    void SpawnPegs()
    {
        if (_pegs != null)
        {
            for (int i = 0; i < _pegs.Length; i++)
                if (_pegs[i].Rt != null) Destroy(_pegs[i].Rt.gameObject);
        }

        var list = new List<Peg>();
        int n = 0;
        for (int row = 0; row < 6; row++)
        {
            int cols = 4 + (row % 2);
            for (int c = 0; c < cols; c++)
            {
                float x = (c + 1f) / (cols + 1f);
                float y = 0.30f + row * 0.105f;
                Kind k = Kind.White;
                if (row == 3 && c == cols / 2) k = Kind.Gold;
                else if ((row + c + n) % 4 == 0) k = Kind.Red;
                var p = new Peg { P = new Vector2(x, y), K = k };
                p.Rt = new GameObject("Peg").AddComponent<RectTransform>();
                p.Rt.SetParent(_board, false);
                p.Img = p.Rt.gameObject.AddComponent<Image>();
                p.Img.sprite = UiSlices.Get(k == Kind.Red ? UiSlices.Chip : UiSlices.DropDot);
                p.Img.raycastTarget = false;
                TintPeg(ref p);
                list.Add(p);
                n++;
            }
        }
        _pegs = list.ToArray();
        LayoutPegs();
        _ballRt.SetAsLastSibling();
        _aimLine.SetAsLastSibling();
    }

    static void TintPeg(ref Peg p)
    {
        if (p.K == Kind.Gold) p.Img.color = new Color(1f, 0.82f, 0.28f, 1f);
        else if (p.K == Kind.Red) p.Img.color = new Color(0.95f, 0.38f, 0.32f, 0.95f);
        else p.Img.color = new Color(0.75f, 0.95f, 1f, 0.9f);
    }

    void LayoutPegs()
    {
        if (_board == null) return;
        Vector2 sz = _board.rect.size;
        float pr = PegR * Mathf.Min(sz.x, sz.y) * 2f;
        for (int i = 0; i < _pegs.Length; i++)
        {
            _pegs[i].Rt.anchorMin = _pegs[i].Rt.anchorMax = new Vector2(0f, 0f);
            _pegs[i].Rt.pivot = new Vector2(0.5f, 0.5f);
            _pegs[i].Rt.sizeDelta = new Vector2(pr, pr);
            _pegs[i].Rt.anchoredPosition = new Vector2(_pegs[i].P.x * sz.x, _pegs[i].P.y * sz.y);
        }
        float br = BallR * Mathf.Min(sz.x, sz.y) * 2.2f;
        _ballRt.anchorMin = _ballRt.anchorMax = new Vector2(0f, 0f);
        _ballRt.pivot = new Vector2(0.5f, 0.5f);
        _ballRt.sizeDelta = new Vector2(br, br);
    }

    void Begin()
    {
        _root.SetActive(true);
        SleepBugAudio.I?.EnterTideBgm();
        _round = 0;
        _earned = 0;
        _speedMul = 1f + 0.08f * (TideSkillPanel.GetLevel("boost") - 1);
        _magnet = 0.08f * (TideSkillPanel.GetLevel("magnet") - 1);
        _buoy = 0.06f * (TideSkillPanel.GetLevel("buoy") - 1);
        _build.Clear();
        SpawnPegs();
        ReadyAim();
        RefreshHud();
        _tip.text = "按住瞄准，松手吐出一颗水泡";
    }

    void ReadyAim()
    {
        _phase = Phase.Aim;
        _aiming = false;
        _aimDeg = 0f;
        _ball = new Vector2(0.5f, 0.12f);
        _vel = Vector2.zero;
        _t0 = 0f;
        for (int i = 0; i < _pegs.Length; i++)
        {
            _pegs[i].Scored = false;
            TintPeg(ref _pegs[i]);
        }
        _aimLine.gameObject.SetActive(true);
        PlaceBall();
        PlaceAim();
        _pickRoot.SetActive(false);
        RefreshHud();
    }

    void RefreshHud()
    {
        _hud.text = "潮涌  " + (_round + 1) + "/" + Rounds + "   本局 " + _earned + " 滴";
    }

    void PlaceBall()
    {
        Vector2 sz = _board.rect.size;
        _ballRt.anchoredPosition = new Vector2(_ball.x * sz.x, _ball.y * sz.y);
    }

    void PlaceAim()
    {
        Vector2 sz = _board.rect.size;
        _aimLine.anchoredPosition = new Vector2(0.5f * sz.x, 0.12f * sz.y);
        _aimLine.localEulerAngles = new Vector3(0f, 0f, -_aimDeg);
        _aimLine.sizeDelta = new Vector2(4f, sz.y * 0.28f);
    }

    void OnPtrDown(BaseEventData d)
    {
        if (_phase != Phase.Aim) return;
        var ped = (PointerEventData)d;
        if (OverBack(ped)) return;
        _aiming = true;
        AimFrom(ped);
    }

    void OnPtrDrag(BaseEventData d)
    {
        if (!_aiming || _phase != Phase.Aim) return;
        AimFrom((PointerEventData)d);
    }

    void OnPtrUp(BaseEventData d)
    {
        if (!_aiming || _phase != Phase.Aim) return;
        _aiming = false;
        Launch();
    }

    static bool OverBack(PointerEventData ped)
    {
        if (ped.pointerEnter == null) return false;
        var t = ped.pointerEnter.transform;
        while (t != null)
        {
            if (t.name == "Back") return true;
            t = t.parent;
        }
        return false;
    }

    void AimFrom(PointerEventData ped)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_board, ped.position, null, out local);
        Vector2 sz = _board.rect.size;
        Vector2 launch = new Vector2(0f, (0.12f - 0.5f) * sz.y);
        Vector2 dir = local - launch;
        if (dir.sqrMagnitude < 4f) dir = Vector2.up;
        float deg = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        _aimDeg = Mathf.Clamp(deg, -58f, 58f);
        PlaceAim();
    }

    void Launch()
    {
        SleepBugAudio.I?.Ui();
        float rad = _aimDeg * Mathf.Deg2Rad;
        _vel = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * LaunchSpeed * _speedMul;
        _phase = Phase.Fly;
        _t0 = Time.unscaledTime;
        _aimLine.gameObject.SetActive(false);
        _tip.text = "";
    }

    void Update()
    {
        if (!IsPlaying) return;
        LayoutPegs();
        PlaceBall();
        if (_phase == Phase.Aim)
        {
            PlaceAim();
            return;
        }
        if (_phase != Phase.Fly) return;

        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        int steps = 3;
        float step = dt / steps;
        for (int s = 0; s < steps; s++)
            StepPhysics(step);

        if (Time.unscaledTime - _t0 >= RoundLimit || _ball.y >= 0.97f)
            FinishRound();
    }

    void StepPhysics(float dt)
    {
        float g = Gravity + _buoy;
        _vel.y += g * dt;
        if (_magnet > 0.001f)
        {
            Vector2 pull = Vector2.zero;
            float best = 9f;
            for (int i = 0; i < _pegs.Length; i++)
            {
                if (_pegs[i].K != Kind.Red || _pegs[i].Scored) continue;
                float d = (_pegs[i].P - _ball).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    pull = _pegs[i].P - _ball;
                }
            }
            if (best < 9f) _vel += pull.normalized * _magnet * dt;
        }

        _ball += _vel * dt;

        if (_ball.x < BallR)
        {
            _ball.x = BallR;
            _vel.x = Mathf.Abs(_vel.x);
        }
        if (_ball.x > 1f - BallR)
        {
            _ball.x = 1f - BallR;
            _vel.x = -Mathf.Abs(_vel.x);
        }
        if (_ball.y < 0.08f)
        {
            _ball.y = 0.08f;
            _vel.y = Mathf.Abs(_vel.y) * 0.85f + 0.15f;
        }

        for (int i = 0; i < _pegs.Length; i++)
        {
            Vector2 d = _ball - _pegs[i].P;
            float min = BallR + PegR;
            float mag = d.magnitude;
            if (mag < 0.0001f)
            {
                d = Vector2.up;
                mag = 0.0001f;
            }
            if (mag >= min) continue;
            _ball = _pegs[i].P + d / mag * min;
            Vector2 n = d / mag;
            float vn = Vector2.Dot(_vel, n);
            if (vn < 0f) _vel -= 2f * vn * n;
            _vel += n * 0.18f;
            HitPeg(i);
        }
        if (_vel.sqrMagnitude > 10f)
            _vel = _vel.normalized * 3.1f;
    }

    void HitPeg(int i)
    {
        if (_pegs[i].Scored) return;
        _pegs[i].Scored = true;
        SleepBugAudio.I?.PlayDrop(0.5f);
        if (_pegs[i].K == Kind.White)
        {
            _earned += 1;
            _vel *= 1.08f;
            _pegs[i].Img.color = new Color(0.75f, 0.95f, 1f, 0.25f);
        }
        else if (_pegs[i].K == Kind.Red)
        {
            _earned += 3;
            _pegs[i].Img.color = new Color(0.95f, 0.38f, 0.32f, 0.2f);
        }
        else
        {
            _pegs[i].Img.color = new Color(1f, 0.82f, 0.28f, 0.25f);
            OpenPick(true);
        }
        RefreshHud();
    }

    void FinishRound()
    {
        if (_phase != Phase.Fly) return;
        _phase = Phase.Pick;
        OpenPick(false);
    }

    void OpenPick(bool fromGold)
    {
        _phase = Phase.Pick;
        _pickEndsRound = !fromGold;
        _pickIds.Clear();
        var pool = new List<int> { 0, 1, 2, 3 };
        for (int n = 0; n < 3 && pool.Count > 0; n++)
        {
            int k = Random.Range(0, pool.Count);
            _pickIds.Add(pool[k]);
            pool.RemoveAt(k);
        }
        for (int i = 0; i < 3; i++)
        {
            int id = _pickIds[i];
            int lv = TideSkillPanel.GetLevel(TideSkillPanel.Ids[id]);
            _pickLabels[i].text = TideSkillPanel.Names[id] + "  Lv" + lv + "\n" + TideSkillPanel.Descs[id];
        }
        _pickRoot.SetActive(true);
        _tip.text = fromGold ? "金点：强制三选一" : "本回合结束，选一个带着走";
    }

    void ChoosePick(int slot)
    {
        if (_phase != Phase.Pick) return;
        if (slot < 0 || slot >= _pickIds.Count) return;
        int id = _pickIds[slot];
        string sid = TideSkillPanel.Ids[id];
        _build.Add(sid);
        ApplySkill(sid);
        _pickRoot.SetActive(false);

        if (!_pickEndsRound)
        {
            _phase = Phase.Fly;
            _tip.text = "金点技能已贴上，水泡继续升";
            return;
        }

        _round++;
        if (_round >= Rounds)
            EndRun(true);
        else
        {
            ReadyAim();
            _tip.text = "技能已贴上白点 · 再吐一颗";
        }
    }

    void ApplySkill(string id)
    {
        if (id == "boost") _speedMul += 0.1f;
        else if (id == "magnet") _magnet += 0.12f;
        else if (id == "buoy") _buoy += 0.08f;
        else if (id == "split") _speedMul += 0.06f; // 分裂随后做，本版先给一点加速
    }

    void EndRun(bool payout)
    {
        int pay = 0;
        if (payout)
        {
            pay = Mathf.Clamp(_earned, 0, DropCap);
            var trash = FindObjectOfType<TrashSpawner>();
            if (trash != null && pay > 0)
                trash.AddDrops(pay);
        }
        SleepBugAudio.I?.ExitTideBgm();
        _root.SetActive(false);
        _phase = Phase.Settle;
        TideCurtainPanel.Open();
        if (payout)
            Debug.Log("潮涌结算 +" + pay + " 滴（本局撞点 " + _earned + "，封顶 " + DropCap + "）");
    }

    void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    static void AddTrig(EventTrigger et, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> cb)
    {
        var e = new EventTrigger.Entry { eventID = type };
        e.callback.AddListener(cb);
        et.triggers.Add(e);
    }

    static Text MakeText(Transform parent, string name, int designSize, FontStyle style, TextAnchor align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var t = go.AddComponent<Text>();
        if (style == FontStyle.Bold && DepthHUD.UiFontBold != null)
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
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
