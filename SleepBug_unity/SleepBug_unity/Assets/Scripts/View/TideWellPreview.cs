using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif


/// <summary>
/// 潮涌井 3D：圆柱反弹 + 技能柱 + 随机垃圾；泡内计数；触顶结算；
/// 一局 5 水球（看视频 stub 可 +1，最多 8）；顶栏图标+剩余/配额。
/// </summary>
[ExecuteAlways]
public class TideWellPreview : MonoBehaviour
{
    public const string SceneName = "TideWell";
    const int LayoutVersion = 34;
    const int AimDashCount = 12;

    // 结算页双按钮下划线统一尺寸（设计 px）：不随文字字数缩放，保证左右等宽对称。
    // 与 TideSettleHudView 的同名常量必须一致。
    const float SettleUnderlineW = 105f;
    const float SettleUnderlineH = 14f;
    const float SettleUnderlineOffY = 2f;

    const float BallR = 0.229f; // 0.176×1.3，球放大 30%
    const float CylR = 0.065f;
    const float CylLen = 0.28f;
    const float WallHeightMul = 1.2f;   // 侧墙高度在基高基础上上下对称延长 20%
    const float BoardH = 7.6f;
    const float ScoreWallY = 9.2f;
    const float ScoreWallHalfH = 0.1f;
    const float LaunchSpeed = 3.45f;       // 原 2.9：初速略增，节奏更快
    /// <summary>发射瞬间上浮加速度。</summary>
    const float BuoyancyStart = 0.2f;
    /// <summary>上浮加速度每秒递增（秒 × 1.2）。</summary>
    const float BuoyancyPerSec = 1.2f;
    /// <summary>前段力沿瞄准方向，再渐变到纯上浮，避免一出手就被竖向浮力拉偏。</summary>
    const float BuoyancyAimBlendSec = 1.35f;
    const float DragX = 0.95f;            // 原 1.35：水平阻尼减弱
    const float DragYExtra = 0.18f;       // 原 0.4：竖直软顶减弱，少「棉花缓冲」
    const float BounceBoost = 1.76f;
    const float BounceBoostJitter = 0.68f;
    const float BounceAngleJitterDeg = 28f;
    const float BounceTangentKick = 0.88f;
    const float BounceRestitution = 0.55f; // 原 0.4：撞柱回弹更干脆
    const float WallRestitution = 0.85f;
    const float SoftCapMul = 0.78f;       // 原公式 0.55：竖直速度上限放宽
    const float SoftCapAdd = 0.65f;       // 原 0.4
    /// <summary>待命/发射起点 Y（球心）。须与飞行地板钳制同一值，否则出手瞬间会被抬高。</summary>
    const float BallReadyY = 0.6f;
    const float AimMinDegFromX = 5f;
    const float AimMaxDegFromX = 175f;

    const float SquashMax = 0.48f;
    const float SquashFromSpeed = 0.14f;
    const float SquashFromBoost = 0.08f;
    const float SquashStiff = 42f;
    const float SquashDamp = 7.5f;

    const int BallsPerRun = 3;
    const int BallsMax = 8;
    const int VideoBonusMax = 3;
    const int MaxFlyers = 16; // 场上气泡软顶，防微信掉帧
    const float RunLimitSeconds = 60f;   // 对局限时 1 分钟 / 60 秒
    const float ClockWarnAt = 30f;
    const float ClockDangerAt = 10f;

    // ===== 长线成长：满级 20 级 =====
    // 技能满级统一用 TideSkillPanel.MaxLevel（10）
    // 爆炸：一碰即爆、无蓄力；周边柱 +N 飘字（N=等级，封顶 10）；1 秒轻度震屏
    const float ExplosionRMin = 1.3f;          // Lv1 爆炸半径；满级趋近全屏
    const float ExplosionShakeDur = 1f;
    const float ExplosionShakeAmp = 0.055f;   // 轻度震屏振幅（世界单位）

    // ===== 开局预置技能柱（教学：让玩家一进来就看到三种技能）=====
    // 按「排, 列」索引定位，随机型 _boardW 变化自适应。排布见 ColsPerRow：6/5/6/5/6
    static readonly int[] ColsPerRow = { 6, 5, 6, 5, 6 };   // 5 排 = 28 个柱点（Point 4）
    const int InitSkillCount = 3;
    // 琥珀放最下排偏左内：最先撞到 → 早变金球，后续全程翻倍，金色变色是最强教学反馈
    const int InitDropRow = 0, InitDropCol = 2;
    // 分裂放第 2 排偏右：中下部 → 子球剩余路程长（还有 3 排可撞），收益最大化
    const int InitSplitRow = 1, InitSplitCol = 3;
    // 爆炸放第 3 排偏左外：周围柱最密，Lv1 小半径即可覆盖约 7 柱
    const int InitExploRow = 2, InitExploCol = 1;

    const int MaxTrash = 5;
    const int TrashPerSkill = 3;   // 每种垃圾集满几个触发对应技能（Point3·A）
    const float TrashR = 0.28f;
    const float FlyDropDur = 0.567f; // 原 0.85s，提速 50%
    const float SuckFlyDur = 0.55f;
    const float FlyDropFlashAt = 0.45f;
    const float PlaceRingR = 0.42f;
    const int PlaceRingSeg = 20;

    float _boardW = 5.84f;             // 运行时板宽（固定为设计常量，放弃屏幕自适应）
    const float DesignBoardW = 5.84f;  // 玩法板 Prefab 固定布局宽度（真机 1080x1920、0.88 系数下的值）
    bool _boardFromPrefab = false;      // true=玩法板来自 TideWellBoard.prefab（位置/材质可编辑器调）

    // Point3：三种垃圾分别映射到分裂 / 琥珀 / 爆炸技能
    enum TrashKind { Split, Drop, Explosion }

    struct Peg
    {
        public Vector2 Pos;
        public float Radius;
        public bool Hit;
        public bool Touching;
        public PegSkill Skill;
        public PegSkill BaseSkill;   // 开局技能（来自 Prefab 上的 TidePegMarker），每局重置时恢复到此值
        public float ExplosionCdUntil; // 爆炸技能 CD 结束时刻（Time.time）；触发爆炸后置 Time.time + ExplosionCdSeconds
        public bool ExplosionCdGray;   // 当前是否处于爆炸 CD 灰色态
        public int SuckLeft;
        public bool SuckDone;
        public Transform T;
        public MeshRenderer Mr;
        public Material Mat;
        public Text Label;
        public Transform Extra;
        public Transform PlaceRing;
    }

    class Flyer
    {
        public Transform T;
        public Vector2 Vel;
        public float RiseAccel;
        /// <summary>出生时刻（Time.time），用于上浮力随时间加强。</summary>
        public float BornAt;
        /// <summary>发射瞄准方向（单位向量），前段加速沿此方向走直线。</summary>
        public Vector2 LaunchDir;
        public bool Alive;
        public bool IsPrimary;
        public bool[] PegTouch;
        public int Cargo;
        public Text CargoLabel;
        public bool Golden;
        public int DropPerHit;
    }

    struct Trash
    {
        public Transform T;
        public Vector2 Pos;
        public Vector2 Vel;
        public bool Alive;
        public float RespawnAt;
        public TrashKind Kind;
    }

    struct SuckFly
    {
        public Transform T;
        public Vector3 FromLocal;
        public Flyer Target;
        public float T0;
        public bool Arrived;
    }

    struct FlyDrop
    {
        public RectTransform Rt;
        public float T0;
        public Vector2 From;
        public Vector2 To;
        public bool Credited;
        public bool Flashed;
    }

    struct AmbBubble
    {
        public Transform T;
        public Material Mat;
        public Vector3 Vel;
        public float Life;
        public float MaxLife;
        public float Size;
        public float Phase;
        public int Layer;
    }

    Transform _root;
    Transform _ball;
    float _ballBaseScale;
    float _squash;
    float _squashVel;
    Vector2 _squashDir = Vector2.up;
    Transform _aimLine;
    Transform[] _aimDashes;
    Transform _jelly;
    Animator _jellyAnim;
    enum JellyAimPhase { Idle, Charge, Up }
    JellyAimPhase _jellyAimPhase = JellyAimPhase.Idle;
    bool _jellyAimHolding;
    float _jellyChargeSpeed = 1f;
    Transform _backdrop;
    Peg[] _pegs;
    readonly List<Flyer> _flyers = new List<Flyer>(MaxFlyers);
    readonly List<Trash> _trash = new List<Trash>(8);
    readonly List<FlyDrop> _flyDrops = new List<FlyDrop>(24);
    readonly List<SuckFly> _suckFlies = new List<SuckFly>(16);
    readonly List<AmbBubble> _ambBubbles = new List<AmbBubble>(24);
    readonly int[] _trashKindCount = new int[System.Enum.GetValues(typeof(TrashKind)).Length];
    bool _pendingSplitGolden;
    readonly GameObject[] _trashPrefabs = new GameObject[3];
    Vector2 _vel;
    bool _flying;
    bool _aiming;
    bool _settling;
    bool _waitingAllTop;
    bool _picking;
    bool _placing;
    PegSkill _pendingSkill;
    int _aimLostFrames;
    float _aimDeg;
    float _riseAccel;
    int _round;
    int _cargoBanked;
    int _score;
    int _ballsLeft;
    int _ballsQuota; // 本局球数配额，开局=5；看视频+1 时递增
    int _shotsUsed;
    int _videoBonusUsed;
    Text _scoreLabel;
    Text _ballsLabel;
    Text _cargoLabel;
    RectTransform _dropIconRt;
    RectTransform _canvasRt;
    TidePlayHudView _playHud;
    GameObject _settleRoot;
    TideSettleHudView _settleHud;
    Text _settleScore;
    GameObject _aimVideoBtn;
    GameObject _settleVideoBtn;
    Button _settleDoubleBtn;
    bool _settleDoubled;
    int _settleBaseScore;
    Coroutine _flipCo;
    Coroutine _settleHintCo;
    bool _adPlaying;

    // 退出确认弹窗（中途退出收获不保全）与离场状态
    GameObject _exitRoot;
    bool _exitPaused;     // 退出确认打开：整局冻结（球/垃圾/补间全部停）
    bool _leaving;        // 结算/退出流程已启动，防重复触发
    bool _openingLobby;   // 回主场景+开开始界面的一次性守卫

    // —— 单局时限 ——
    float _runTimeLeft;
    bool _runClockStarted;
    bool _timeUp;
    Text _clockLabel;
    Image _clockFill;
    RectTransform _clockRoot;
    int _clockShownSec = -1;
    float _clockFillAt;

    GameObject _pickRoot;
    TidePickHudView _pickHud;
    Coroutine _pickFlipCo;
    Coroutine _pickExitCo;
    Text _pickHint;
    Text _pickDescSplit;
    Text _pickDescExplosion;
    Text _pickDescDrop;
    // 旧「琥珀柱每击 +1」说明常量已废弃：金球每击加成现由 DropLevel() 按技能库等级计算
    /// <summary>三选一文案里数值高亮色（与设计稿青绿一致）。</summary>
    const string PickValColor = "#5EEAD4";
    Material _gel;
    Material _boardMat;
    Material _wallMat;
    Material _cylMat;
    Material _cylMatSplit;
    Material _cylMatDrop;
    Material _cylMatExplosion;
    Material _cylMatGlow;
    /// <summary>爆炸技能 CD 时长（秒）。</summary>
    const float ExplosionCdSeconds = 3f;
    /// <summary>爆炸技能 CD 期间柱子用的灰色材质（懒创建）。</summary>
    Material _explCdGray;
    /// <summary>技能圆柱正面半透明圆形图标片（Split / Drop / Explosion）。</summary>
    Material _iconMatSplit;
    Material _iconMatDrop;
    Material _iconMatExplosion;
    Material _aimMat;
    Material _bubbleMat;
    Material _backdropMat;
    Material _placeRingWhite;
    Material _placeRingGray;
    Material _placeSkillGray; // 三选一摆放：已有技能临时变灰
    float _glowPulse;
    float _explosionRMax;   // 全屏半径：SpawnCylinders 时按柱点最大距离计算（Lv10 爆炸覆盖全场）
    float _shakeUntil;      // >0 时震屏，到点恢复
    Vector3 _camRestLocal;  // 震屏还原位
    ParticleSystem _hitSnow;
    Material _hitSnowMat;
    Sprite _dropSprite;
    Sprite _bubbleSprite;
    bool _built;
    int _builtVersion = -1;
    const int HitSnowBurst = 12;

    void OnEnable()
    {
        if (!_built || _root == null || _builtVersion != LayoutVersion)
            EnsureBuilt(true);
    }

    void Awake()
    {
        if (Application.isPlaying)
            Application.targetFrameRate = 30;
        var audio = EnsureAudio();
        EnsureBuilt(true);
        if (Application.isPlaying)
        {
            // 切场景后重绑 Listener + 进潮涌井 BGM；再延后一帧巩固（防第二局 Listener 未就绪）
            audio?.EnterTideBgm();
            StartCoroutine(CoEnsureTideAudio());
            // 进入潮涌井延后一帧预热结算双倍广告位（不阻塞首帧/场景构建）。
            StartCoroutine(CoPreloadSettleAd());
            BeginNewRun();
            ResetRound(keepRound: false);
            SpawnInitialTrash();
        }
    }

    System.Collections.IEnumerator CoEnsureTideAudio()
    {
        yield return null;
        yield return null;
        var audio = EnsureAudio();
        // 相机/Listener 已就绪后再强制进潮涌井音频态
        audio?.EnterTideBgm();
    }

    System.Collections.IEnumerator CoPreloadSettleAd()
    {
        yield return null;
        SleepBugAd.Preload(SleepBugAd.ReasonTideDouble);
    }

    static SleepBugAudio EnsureAudio()
    {
        if (SleepBugAudio.I != null) return SleepBugAudio.I;
        // 销毁阶段只读已有实例，避免 CreateAndInit 再刷 DDOL
        if (!Application.isPlaying) return null;
        return SleepBugAudio.CreateAndInit();
    }

    void EnsureBuilt(bool force)
    {
        if (!force && _built && _root != null && _builtVersion == LayoutVersion) return;

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
        _hitSnow = null;
        _root = null;
        _aimDashes = null;
        _aimLine = null;
        _settleRoot = null;
        _settleHud = null;
        _settleScore = null;
        _aimVideoBtn = null;
        _settleVideoBtn = null;
        _settleDoubleBtn = null;
        _settleDoubled = false;
        _settleBaseScore = 0;
        _flipCo = null;
        _settleHintCo = null;
        _adPlaying = false;
        _playHud = null;
        _scoreLabel = null;
        _ballsLabel = null;
        _cargoLabel = null;
        _dropIconRt = null;
        _canvasRt = null;
        ClearFlyers(keepPrimary: false);
        _ambBubbles.Clear();
        var fill = GameObject.Find("TideFillLight");
        if (fill != null)
        {
            if (Application.isPlaying) Destroy(fill);
            else DestroyImmediate(fill);
        }

        BuildWorld();
        if (Application.isPlaying)
        {
            BuildHud();
            ClearAllSkillPegs();
        }
        _built = true;
        _builtVersion = LayoutVersion;
        _trash.Clear();
        _flyDrops.Clear();
        PlaceBallReady();
        UpdateAimLine();
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        // 退出确认：画面完全静止，只留确认层可点
        if (_exitPaused) return;

        TickCameraShake();
        TickFlyDrops();
        TickTrash();
        TickSuckFlies();
        TickTweens();
        TickExplosionCooldown();
        TickAmbientBubbles();
        TickBallSquash(Time.deltaTime);
        TickJellyAimAnim();
        UpdatePegLabels();
        TickHitFloats();
        UpdateCargoLabels();
        TickPlaceGlow();
        RefreshVideoButtons();
        TickRunClock();

        bool settleOpen = _settleRoot != null && _settleRoot.activeSelf;
        bool uiBlocked = settleOpen || _picking || _placing;

        if (_placing)
            HandlePlaceInput();
        else if (!_flying && !_settling && !uiBlocked)
        {
            HandleAimInput();
            UpdateAimLine();
        }

        RefreshSideHud();
    }

    void HandleAimInput()
    {
        // 键盘微调（相对竖直的偏角 ↔ 相对 +X 的 5~175）
        float aimFromX = AimDegToFromX(_aimDeg);
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            aimFromX = Mathf.Clamp(aimFromX + 120f * Time.deltaTime, AimMinDegFromX, AimMaxDegFromX);
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            aimFromX = Mathf.Clamp(aimFromX - 120f * Time.deltaTime, AimMinDegFromX, AimMaxDegFromX);
        _aimDeg = AimFromXToDeg(aimFromX);
        if (Input.GetKeyDown(KeyCode.Space))
        {
            ReleaseJellyAim();
            Launch();
            return;
        }

        // 微信小游戏：触摸常映射成鼠标，但拖动时 mousePosition 可能不更新；优先用 Touch
        bool down = Input.GetMouseButtonDown(0);
        bool held = Input.GetMouseButton(0);
        bool up = Input.GetMouseButtonUp(0);
        if (Input.touchCount > 0)
        {
            var phase = Input.GetTouch(0).phase;
            if (phase == TouchPhase.Began) down = true;
            if (phase == TouchPhase.Moved || phase == TouchPhase.Stationary) held = true;
            if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled) up = true;
        }

        Vector3 screen = PointerScreen();

        if (down)
        {
            if (IsOverBlockingUi(screen))
                return;
            _aiming = true;
            _aimLostFrames = 0;
            BeginJellyAimHold();
            AimFromScreen(screen);
        }
        else if (_aiming && held)
        {
            _aimLostFrames = 0;
            AimFromScreen(screen);
        }
        else if (_aiming && up)
        {
            _aiming = false;
            _aimLostFrames = 0;
            if (!IsOverBlockingUi(screen))
            {
                ReleaseJellyAim();
                Launch();
            }
            else
                CancelJellyAim();
        }
        else if (_aiming && !held && !up)
        {
            // 微信偶发丢一帧指针，连续丢才取消瞄准
            _aimLostFrames++;
            if (_aimLostFrames >= 3)
            {
                _aiming = false;
                _aimLostFrames = 0;
                CancelJellyAim();
            }
        }
    }

    void UpdatePegLabels()
    {
        if (_pegs == null || Camera.main == null || _canvasRt == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].Label == null || _pegs[i].T == null) continue;
            var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, _pegs[i].T.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
                _pegs[i].Label.rectTransform.anchoredPosition = local + new Vector2(0f, 36f);
        }
    }

    void RefreshPegLabel(int i)
    {
        if (_pegs == null || i < 0 || i >= _pegs.Length) return;
        if (_pegs[i].Label == null) return;
        if (_pegs[i].Skill == PegSkill.Explosion)
            _pegs[i].Label.text = _pegs[i].SuckLeft.ToString();
    }

    void FlashPeg(int i)
    {
        if (_pegs[i].Mr == null) return;
        var m = new Material(_pegs[i].Mat);
        var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
        c = Color.Lerp(c, Color.white, 0.45f);
        c.a = 0.55f;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else m.color = c;
        _pegs[i].Mr.material = m;
    }

    void BuildWorld()
    {
        _root = new GameObject("TideWellWorld").transform;
        _root.SetParent(transform, false);
        _ambBubbles.Clear();
        _aimDashes = null;
        _aimLine = null;

        SetupCameraAndBoardWidth();
        SetupLight();

        // 小玩法球：M_JellyGel；普通蓝 / 加分金（克隆，不改 Resources 原材质）
        _gel = SleepBugShaders.JellyGel();
        if (_gel == null)
        {
            var gelSrc = Resources.Load<Material>("Materials/M_JellyGel");
            if (gelSrc != null) _gel = new Material(gelSrc);
        }
        if (_gel != null)
            TintJellyBallMat(_gel, new Color(0.55f, 0.85f, 1f, 1f), new Color(0.35f, 0.75f, 1f, 1f));

        _goldMat = null; // 下次 GoldMat() 按 Gel 重建金色实例
        _cylMat = MakeColorMat(new Color(0.92f, 0.97f, 1f, 1f));
        _wallMat = _cylMat;   // 侧墙与普通白点同色，后续改白钉色墙自动跟随
        _cylMatSplit = MakeColorMat(new Color(0.35f, 0.92f, 0.78f, 1f));   // 青绿=分裂
        _cylMatDrop = MakeColorMat(new Color(1f, 0.78f, 0.28f, 1f));       // 琥珀=水滴
        _cylMatExplosion = MakeColorMat(new Color(0.72f, 0.45f, 0.95f, 1f));    // 紫=爆炸
        _cylMatGlow = MakeColorMat(new Color(0.55f, 1f, 0.72f, 0.92f));   // 可摆放：偏亮薄荷绿
        EnsureSkillIconMats();
        _aimMat = MakeColorMat(new Color(0.55f, 0.92f, 1f, 0.28f));
        _placeSkillGray = MakeColorMat(new Color(0.45f, 0.48f, 0.52f, 0.9f)); // 摆放态：已占技能变灰
        ClearAllPlaceRings(); // 不再用白/灰虚线圈提示摆放

        BuildDeepBackdrop();
        BuildAmbientBubbles();

        // 玩法板：优先用可编辑 Prefab（TideWellBoard.prefab，含背板+墙+28柱，位置/材质可在编辑器调）；
        // 未生成 Prefab 时回退到程序化旧逻辑，保证游戏不崩。
        _boardFromPrefab = false;
        if (!BuildBoardFromPrefab())
        {
            BuildBackdropAndWalls();
            SpawnCylinders();
        }
        SpawnJellyfish();
        LoadTrashPrefabs();

        var ballGo = SleepBugPrims.Mesh("WaterBubble", SleepBugPrims.SphereMesh(), _gel);
        ballGo.transform.SetParent(_root, false);
        _ballBaseScale = BallR * 2f;
        ballGo.transform.localScale = Vector3.one * _ballBaseScale;
        _ball = ballGo.transform;
        ResetBallSquash();

        BuildAimDashes();

        if (Application.isPlaying)
            BuildHitSnow();
    }

    void BuildDeepBackdrop()
    {
        _backdropMat = SleepBugShaders.DeepBackdrop();
        if (_backdropMat == null)
            _backdropMat = MakeColorMat(new Color(0.05f, 0.16f, 0.28f, 1f));

        // 参考主玩法 DeepBackdrop 色：边缘深、中心略亮
        if (_backdropMat.HasProperty("_EdgeColor"))
            _backdropMat.SetColor("_EdgeColor", new Color(0.02f, 0.08f, 0.14f, 1f));
        if (_backdropMat.HasProperty("_CenterColor"))
            _backdropMat.SetColor("_CenterColor", new Color(0.1f, 0.28f, 0.42f, 1f));
        // 与主玩法同套噪点参数（竖屏等比已在 Shader 内校正）
        if (_backdropMat.HasProperty("_NoiseStrength"))
            _backdropMat.SetFloat("_NoiseStrength", 0.01f);
        if (_backdropMat.HasProperty("_NoiseScale"))
            _backdropMat.SetFloat("_NoiseScale", 500f);
        if (_backdropMat.HasProperty("_NoiseSpeed"))
            _backdropMat.SetFloat("_NoiseSpeed", 0.1f);
        if (_backdropMat.HasProperty("_Falloff"))
            _backdropMat.SetFloat("_Falloff", 5f);
        if (_backdropMat.HasProperty("_StretchY"))
            _backdropMat.SetFloat("_StretchY", 1.5f);
        if (_backdropMat.HasProperty("_Center"))
            _backdropMat.SetVector("_Center", new Vector4(0.5f, 0.55f, 0f, 0f));

        var go = SleepBugPrims.Quad("TideBackdrop", _backdropMat);
        go.transform.SetParent(_root, false);
        // 正交：铺满视野，放在最远
        float halfH = ScoreWallY * 0.55f + 1.2f;
        float halfW = _boardW * 0.7f + 1.5f;
        go.transform.localPosition = new Vector3(0f, ScoreWallY * 0.45f, 4.5f);
        go.transform.localScale = new Vector3(halfW * 2.4f, halfH * 2.4f, 1f);

        var cam = Camera.main;
        if (cam != null)
            cam.backgroundColor = new Color(0.03f, 0.1f, 0.18f, 1f);
    }

    void EnsureBubbleMat()
    {
        if (_bubbleMat != null) return;
        _bubbleMat = SleepBugShaders.BubbleSprite();
        if (_bubbleMat == null) return;
        var tex = Resources.Load<Texture2D>(SleepBugAssets.BubbleSprite);
        if (tex != null)
        {
            if (_bubbleMat.HasProperty("_BaseMap")) _bubbleMat.SetTexture("_BaseMap", tex);
            if (_bubbleMat.HasProperty("_MainTex")) _bubbleMat.SetTexture("_MainTex", tex);
        }
        if (_bubbleMat.HasProperty("_BaseColor")) _bubbleMat.SetColor("_BaseColor", Color.white);
        if (_bubbleMat.HasProperty("_Color")) _bubbleMat.SetColor("_Color", Color.white);
        if (_bubbleMat.HasProperty("_Intensity")) _bubbleMat.SetFloat("_Intensity", 1f);
        if (_bubbleMat.HasProperty("_Fade")) _bubbleMat.SetFloat("_Fade", 0.85f);
        _bubbleMat.renderQueue = 3000;
    }

    void BuildAmbientBubbles()
    {
        EnsureBubbleMat();
        if (_bubbleMat == null) return;

        // 远景（靠后、慢、大一点）+ 近景（靠前、略快）
        for (int i = 0; i < 10; i++)
            SpawnAmbBubble(far: true);
        for (int i = 0; i < 8; i++)
            SpawnAmbBubble(far: false);
    }

    void SpawnAmbBubble(bool far)
    {
        var mat = new Material(_bubbleMat);
        if (mat.HasProperty("_Fade"))
            mat.SetFloat("_Fade", far ? 0.45f : 0.75f);
        var go = SleepBugPrims.Quad("AmbBubble", mat);
        go.transform.SetParent(_root, false);
        float size = far ? Random.Range(0.35f, 0.7f) : Random.Range(0.18f, 0.4f);
        float z = far ? Random.Range(1.8f, 3.6f) : Random.Range(-1.8f, -0.6f);
        float half = _boardW * 0.55f;
        var pos = new Vector3(
            Random.Range(-half, half),
            Random.Range(0.2f, ScoreWallY),
            z);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * size;
        go.transform.localRotation = Quaternion.identity;

        _ambBubbles.Add(new AmbBubble
        {
            T = go.transform,
            Mat = mat,
            Vel = Vector3.up * (far ? Random.Range(0.08f, 0.14f) : Random.Range(0.14f, 0.24f))
                  + new Vector3(Random.Range(-0.04f, 0.04f), 0f, 0f),
            Life = Random.Range(0f, 8f),
            MaxLife = 999f,
            Size = size
        });
    }

    void TickAmbientBubbles()
    {
        if (_ambBubbles.Count == 0) return;
        float dt = Time.deltaTime;
        float t = Time.time;
        float half = _boardW * 0.55f;
        for (int i = 0; i < _ambBubbles.Count; i++)
        {
            var b = _ambBubbles[i];
            if (b.T == null) continue;
            b.Life += dt;
            var p = b.T.localPosition;
            float swirl = Mathf.Sin(t * 0.35f + b.Life) * 0.06f;
            p += b.Vel * dt;
            p.x += swirl * dt;
            if (p.y > ScoreWallY + 0.8f)
            {
                p.y = -0.4f;
                p.x = Random.Range(-half, half);
            }
            if (p.x < -half) p.x = -half;
            if (p.x > half) p.x = half;
            b.T.localPosition = p;
            float pulse = 1f + Mathf.Sin(t * 1.05f + b.Life) * 0.04f;
            b.T.localScale = Vector3.one * (b.Size * pulse);
            _ambBubbles[i] = b;
        }
    }

    void BuildAimDashes()
    {
        _aimDashes = new Transform[AimDashCount];
        for (int i = 0; i < AimDashCount; i++)
        {
            var go = SleepBugPrims.Cube("AimDash" + i, _aimMat);
            go.transform.SetParent(_root, false);
            go.SetActive(false);
            _aimDashes[i] = go.transform;
        }
        // 兼容旧字段：用第一段当开关代理
        _aimLine = _aimDashes[0];
    }

    void BuildHitSnow()
    {
        if (_hitSnow != null)
        {
            if (Application.isPlaying) Destroy(_hitSnow.gameObject);
            else DestroyImmediate(_hitSnow.gameObject);
            _hitSnow = null;
        }

        var go = new GameObject("TideHitSnow");
        go.transform.SetParent(_root, false);
        _hitSnow = go.AddComponent<ParticleSystem>();
        _hitSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = _hitSnow.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.95f, 1f, 1f, 1f),
            new Color(1f, 1f, 1f, 1f));
        main.maxParticles = 64;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.gravityModifier = 0.015f;

        var em = _hitSnow.emission;
        em.rateOverTime = 0f;
        em.enabled = true;

        var sh = _hitSnow.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.12f;

        var vol = _hitSnow.velocityOverLifetime;
        vol.enabled = true;
        vol.space = ParticleSystemSimulationSpace.World;
        vol.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        vol.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.25f);
        vol.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);

        var noise = _hitSnow.noise;
        noise.enabled = true;
        noise.strength = 0.22f;
        noise.frequency = 0.4f;
        noise.scrollSpeed = 0.12f;
        noise.damping = true;
        noise.octaveCount = 2;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        var col = _hitSnow.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 1f, 1f), 0f),
                new GradientColorKey(new Color(0.85f, 0.98f, 1f), 0.4f),
                new GradientColorKey(new Color(0.7f, 0.95f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.06f),
                new GradientAlphaKey(0.9f, 0.4f),
                new GradientAlphaKey(0f, 1f)
            });
        col.color = g;

        var size = _hitSnow.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.35f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.alignment = ParticleSystemRenderSpace.View;
        r.allowRoll = false;
        r.sortingFudge = 1f;
        ApplyHitSnowLook(r);
        _hitSnow.Play();
    }

    void ApplyHitSnowLook(ParticleSystemRenderer r)
    {
        if (_hitSnowMat == null)
        {
            _hitSnowMat = SleepBugShaders.MarineSnow();
            if (_hitSnowMat == null) _hitSnowMat = SleepBugShaders.BubbleSprite();
            if (_hitSnowMat == null) return;
            var tex = Resources.Load<Texture2D>(SleepBugAssets.SnowSprite);
            if (tex != null)
            {
                if (_hitSnowMat.HasProperty("_BaseMap")) _hitSnowMat.SetTexture("_BaseMap", tex);
                if (_hitSnowMat.HasProperty("_MainTex")) _hitSnowMat.SetTexture("_MainTex", tex);
            }
        }
        if (_hitSnowMat.HasProperty("_BaseColor"))
            _hitSnowMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 1f));
        if (_hitSnowMat.HasProperty("_GlowColor"))
            _hitSnowMat.SetColor("_GlowColor", new Color(0.75f, 0.97f, 1f, 1f));
        if (_hitSnowMat.HasProperty("_Intensity"))
            _hitSnowMat.SetFloat("_Intensity", 4.8f);
        r.sharedMaterial = _hitSnowMat;
    }

    void BurstHitSnow(Vector3 localPos)
    {
        if (_hitSnow == null || _root == null) return;
        var world = _root.TransformPoint(localPos);
        _hitSnow.transform.position = world;
        _hitSnow.Emit(HitSnowBurst);
    }

    // 从可编辑 Prefab 实例化玩法板（背板+墙+28柱），并读 TidePegMarker 建碰撞 _pegs。
    // 成功返回 true；Prefab 未生成/无 Marker 时返回 false（交由调用方走回退）。
    bool BuildBoardFromPrefab()
    {
        var prefab = Resources.Load<GameObject>("TideWell/TideWellBoard");
        if (prefab == null) return false;
        var inst = Instantiate(prefab, _root, false);
        inst.name = "TideWellBoard";
        // 灰色底板不要：隐藏 Prefab 内的 Backdrop 节点（结构保留，Prefab 里可随时恢复）
        var backdrop = inst.transform.Find("Backdrop");
        if (backdrop != null) backdrop.gameObject.SetActive(false);
        var markers = inst.GetComponentsInChildren<TidePegMarker>(true);
        if (markers == null || markers.Length == 0) { DestroyImmediate(inst); return false; }

        // 侧墙：对齐普通白点材质，并按新墙高上下对称延长（x/z 保持 Prefab 原值）
        float wallH = (ScoreWallY + 0.5f) * WallHeightMul;
        ApplyPrefabWall(inst.transform.Find("WallL"), wallH);
        ApplyPrefabWall(inst.transform.Find("WallR"), wallH);

        var list = new List<Peg>();
        for (int k = 0; k < markers.Length; k++)
        {
            var m = markers[k];
            var mr = m.GetComponent<MeshRenderer>();
            var mat = (mr != null) ? mr.sharedMaterial : _cylMat;
            list.Add(new Peg
            {
                Pos = new Vector2(m.transform.position.x, m.transform.position.y),
                Radius = CylR,
                Hit = false,
                Touching = false,
                Skill = m.skill,
                BaseSkill = m.skill,
                SuckLeft = 0,
                SuckDone = false,
                T = m.transform,
                Mr = mr,
                Mat = mat,
                Label = null,
                Extra = null,
                PlaceRing = null,
            });
        }
        _pegs = list.ToArray();
        // 普通白点统一回原来的白色圆柱材质（Prefab 里可能被改成白膜/其它材质）
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].Skill != PegSkill.None) continue;
            _pegs[i].Mat = _cylMat;
            if (_pegs[i].Mr != null) _pegs[i].Mr.sharedMaterial = _cylMat;
        }
        RecomputeExplosionRadius();
        // 开局技能视觉（含球形模型/材质）：对每根开局即技能柱应用一次
        for (int i = 0; i < _pegs.Length; i++)
            if (_pegs[i].Skill != PegSkill.None) ApplySkillToPeg(i, _pegs[i].Skill);
        _boardFromPrefab = true;
        return true;
    }

    // Prefab 路径的侧墙：覆盖为白钉同材质，并按新墙高上下对称延长（x/z 保持 Prefab 原值）
    void ApplyPrefabWall(Transform wall, float wallH)
    {
        if (wall == null) return;
        var mr = wall.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = _cylMat;
        var p = wall.localPosition;
        wall.localPosition = new Vector3(p.x, wallH * 0.5f, 0f);
        wall.localScale = new Vector3(0.22f, wallH, 0.55f);
    }

    // 回退：程序化生成半透明背板 + 围墙（与旧 BuildWorld 内联逻辑一致）
    void BuildBackdropAndWalls()
    {
        _boardMat = MakeColorMat(new Color(0.04f, 0.14f, 0.24f, 0.35f));
        var board = SleepBugPrims.Quad("Board", _boardMat);
        board.transform.SetParent(_root, false);
        board.transform.localPosition = new Vector3(0f, BoardH * 0.5f, 0.55f);
        board.transform.localScale = new Vector3(_boardW + 0.6f, ScoreWallY + 0.8f, 1f);

        float wallH = (ScoreWallY + 0.5f) * WallHeightMul;   // 9.7 × 1.2 = 11.64
        float wallX = _boardW * 0.5f + 0.1f;
        MakeWall("WallL", new Vector3(-wallX, wallH * 0.5f, 0f), new Vector3(0.22f, wallH, 0.55f), visible: true);
        MakeWall("WallR", new Vector3(wallX, wallH * 0.5f, 0f), new Vector3(0.22f, wallH, 0.55f), visible: true);
        MakeWall("ScoreWall", new Vector3(0f, ScoreWallY, 0f),
            new Vector3(_boardW + 0.4f, ScoreWallHalfH * 2f, 0.5f), visible: false);
    }

    // 据当前 _pegs 真实坐标重算全屏爆炸半径（场地中心到最远柱点 + 柱半径）
    void RecomputeExplosionRadius()
    {
        if (_pegs == null || _pegs.Length == 0) return;
        float cy = 0f;
        for (int i = 0; i < _pegs.Length; i++) cy += _pegs[i].Pos.y;
        cy /= _pegs.Length;
        float maxD = 0f;
        for (int i = 0; i < _pegs.Length; i++)
        {
            float d = Vector2.Distance(_pegs[i].Pos, new Vector2(0f, cy));
            if (d > maxD) maxD = d;
        }
        _explosionRMax = maxD + CylR;
    }

    void MakeWall(string name, Vector3 pos, Vector3 scale, bool visible)
    {
        var wall = SleepBugPrims.Cube(name, _wallMat);
        wall.transform.SetParent(_root, false);
        wall.transform.localPosition = pos;
        wall.transform.localScale = scale;
        var mr = wall.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = visible;
    }

    void SpawnCylinders()
    {
        int[] colsPerRow = ColsPerRow;
        var list = new List<Peg>();
        float y0 = 2.4f;    // 整场上移：第一行 Y 基准（原 1.85，上移 0.55；最后一排 y=6.4，距得分墙 9.2 仍有余量）
        float yStep = 1f;
        float xSpan = _boardW;   // 列间距 = _boardW/(cols+1)，由 _boardW 控制（见 SetupCameraAndBoardWidth 的 0.88 系数）

        for (int row = 0; row < colsPerRow.Length; row++)
        {
            int cols = colsPerRow[row];
            float y = y0 + row * yStep;
            for (int c = 0; c < cols; c++)
            {
                float t = (c + 1f) / (cols + 1f);
                float x = (t - 0.5f) * xSpan;

                var go = SleepBugPrims.Mesh("Cyl", SleepBugPrims.CylinderMesh(), _cylMat);
                go.transform.SetParent(_root, false);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = new Vector3(CylR * 2f, CylLen, CylR * 2f);
                go.transform.localPosition = new Vector3(x, y, 0f);

                list.Add(new Peg
                {
                    Pos = new Vector2(x, y),
                    Radius = CylR,
                    Hit = false,
                    Skill = PegSkill.None,
                    SuckLeft = 0,
                    SuckDone = false,
                    T = go.transform,
                    Mr = go.GetComponent<MeshRenderer>(),
                    Mat = _cylMat,
                    Label = null,
                    Extra = null,
                    PlaceRing = null
                });
            }
        }
        _pegs = list.ToArray();

        RecomputeExplosionRadius();

        SpawnInitialSkillPegs();
    }

    /// <summary>
    /// 开局预置 3 根技能柱（琥珀 / 分裂 / 爆炸各一）——教学用：
    /// 玩家一进来就能看到三种技能柱，第一球就会撞到并触发效果，才知道技能是干嘛的。
    /// 按「排, 列」索引定位（非硬编码坐标），_boardW 随机型变化自适应；幂等，可重复调用。
    /// </summary>
    void SpawnInitialSkillPegs()
    {
        if (_pegs == null || _pegs.Length == 0) return;
        EnsureSkillIconMats();

        // ① 琥珀（金球）放最下排偏左内：最先撞到 → 早变金球，后续全程翻倍；金色变色是最强教学反馈
        int dropIdx = PegIndex(InitDropRow, InitDropCol);
        if (dropIdx >= 0) ApplySkillToPeg(dropIdx, PegSkill.Drop);

        // ② 分裂放第 2 排偏右：中下部 → 子球剩余路程长（还有 3 排可撞），收益最大化
        int splitIdx = PegIndex(InitSplitRow, InitSplitCol);
        if (splitIdx >= 0) ApplySkillToPeg(splitIdx, PegSkill.Split);

        // ③ 爆炸放第 3 排偏左外：周围柱最密，Lv1 小半径即可覆盖约 7 柱
        int exploIdx = PegIndex(InitExploRow, InitExploCol);
        if (exploIdx >= 0) ApplySkillToPeg(exploIdx, PegSkill.Explosion);
    }

    /// <summary>把「排, 列」换算成 _pegs 全局索引；越界返回 -1。</summary>
    static int PegIndex(int row, int col)
    {
        if (row < 0 || row >= ColsPerRow.Length) return -1;
        if (col < 0 || col >= ColsPerRow[row]) return -1;
        int idx = 0;
        for (int r = 0; r < row; r++) idx += ColsPerRow[r];
        int at = idx + col;
        return at;
    }

    void ClearAllSkillPegs()
    {
        if (_pegs == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].Label != null)
            {
                if (Application.isPlaying) Destroy(_pegs[i].Label.gameObject);
                else DestroyImmediate(_pegs[i].Label.gameObject);
                _pegs[i].Label = null;
            }
            if (_pegs[i].Extra != null)
            {
                if (Application.isPlaying) Destroy(_pegs[i].Extra.gameObject);
                else DestroyImmediate(_pegs[i].Extra.gameObject);
                _pegs[i].Extra = null;
            }
            // 恢复到开局态（来自 Prefab 的 TidePegMarker；普通柱则 None），而非一律清空
            _pegs[i].Skill = _pegs[i].BaseSkill;
            _pegs[i].SuckLeft = 0;
            if (_pegs[i].Skill == PegSkill.Explosion) ClearPegLabel(i);
            _pegs[i].SuckDone = false;
            _pegs[i].Mat = _cylMat;
            if (_pegs[i].T != null)
            {
                _pegs[i].T.name = "Cyl";
                _pegs[i].T.localScale = new Vector3(CylR * 2f, CylLen, CylR * 2f);
                _pegs[i].T.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            if (_pegs[i].Mr != null)
            {
                _pegs[i].Mr.sharedMaterial = _pegs[i].Mat;
                _pegs[i].Mr.enabled = true;            // 技能模型卸下后还原圆柱显示
            }
            _pegs[i].Radius = CylR;                    // 碰撞半径还原为普通柱
            if (_pegs[i].Skill != PegSkill.None)
                ApplySkillToPeg(i, _pegs[i].Skill);   // 重建技能柱视觉（材质/缩放/模型）
        }
    }

    void ApplySkillToPeg(int i, PegSkill skill, bool playSpawnSfx = true)
    {
        // 清旧标签 / 外观
        if (_pegs[i].Label != null)
        {
            if (Application.isPlaying) Destroy(_pegs[i].Label.gameObject);
            else DestroyImmediate(_pegs[i].Label.gameObject);
            _pegs[i].Label = null;
        }
        if (_pegs[i].Extra != null)
        {
            if (Application.isPlaying) Destroy(_pegs[i].Extra.gameObject);
            else DestroyImmediate(_pegs[i].Extra.gameObject);
            _pegs[i].Extra = null;
        }

        _pegs[i].Skill = skill;
        _pegs[i].SuckLeft = 0;
        _pegs[i].SuckDone = false;

        Material mat = _cylMat;
        string name = "Cyl";
        Vector3 scale = new Vector3(CylR * 2f, CylLen, CylR * 2f);

        if (skill == PegSkill.Split)
        {
            mat = _cylMatSplit != null ? _cylMatSplit : _cylMat;
            name = "CylSplit";
            scale = new Vector3(CylR * 2.4f, CylLen * 1.35f, CylR * 2.4f);
        }
        else if (skill == PegSkill.Drop)
        {
            mat = _cylMatDrop != null ? _cylMatDrop : _cylMat;
            name = "CylDrop";
            scale = new Vector3(CylR * 2.2f, CylLen * 1.15f, CylR * 2.2f);
        }
        else if (skill == PegSkill.Explosion)
        {
            mat = _cylMatExplosion != null ? _cylMatExplosion : _cylMat;
            name = "CylExplosion";
            scale = new Vector3(CylR * 2.6f, CylLen * 1.1f, CylR * 2.6f);
            _pegs[i].SuckLeft = 0;   // 一碰即爆，不再显示蓄力数字
            _pegs[i].SuckDone = false;
            ClearPegLabel(i);
        }

        _pegs[i].Mat = mat;
        if (_pegs[i].Mr != null) _pegs[i].Mr.sharedMaterial = mat;
        if (_pegs[i].T != null)
        {
            _pegs[i].T.name = name;
            _pegs[i].T.localScale = scale;
            _pegs[i].T.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        EnsureSkillModels();
        bool modelSpawned = false;
        if (skill == PegSkill.Split)
            modelSpawned = SpawnSkillModelOrIcon(i, _skillModelSplit, _iconMatSplit, playSpawnSfx ? SleepBugAssets.SfxSkill : null);
        else if (skill == PegSkill.Drop)
            modelSpawned = SpawnSkillModelOrIcon(i, _skillModelDrop, _iconMatDrop, playSpawnSfx ? SleepBugAssets.SfxDrop : null);
        else if (skill == PegSkill.Explosion)
            modelSpawned = SpawnSkillModelOrIcon(i, _skillModelExplosion, _iconMatExplosion, playSpawnSfx ? "sfx_pulse_long" : null);

        if (modelSpawned)
        {
            // 技能模型替代白柱：隐藏圆柱本体（不显示、不着色），碰撞半径跟随模型放大
            if (_pegs[i].Mr != null) _pegs[i].Mr.enabled = false;
            _pegs[i].Radius = SkillPegRadius;
        }

        RefreshPegLabel(i);
    }

    // 技能模型：加载 Resources/TideWell/ 下的技能 Prefab（SkillBomb/SkillSplit/SkillDrop，
    // 由菜单 SleepBug/潮涌井/生成技能模型Prefab 从 Assets/Art/Models/TideWell/a1~a3.fbx 烘焙，
    // 材质/动画都烘在 Prefab 里，可在编辑器直接调）。
    // 映射（用户拍板）：A1=炸弹(爆炸) A2=复制(分裂) A3=琥珀水滴(金球)。
    // 挂到 _root 下独立定位，避免被柱子的非等比缩放拉成椭球；Prefab 内置动画自动循环播放。
    GameObject _skillModelSplit, _skillModelDrop, _skillModelExplosion;
    const float SkillModelZOffset = -0.20f;   // 模型相对柱心沿世界 -Z（朝镜头）的浮出距离，回 Unity 可微调
    const float SkillModelDiameter = 0.30f;    // 模型最大维度归一化到的直径（0.60 缩小 50%）
    const float SkillPegRadius = 0.15f;        // 技能柱碰撞半径：跟随模型结构（0.30/2），比普通柱 0.065 略大

    void EnsureSkillModels()
    {
        // 优先技能 Prefab（带材质+动画）；兜底旧 FBX 名（按 A1=炸弹/A2=复制/A3=琥珀 的正确映射）
        if (_skillModelExplosion == null)
            _skillModelExplosion = Resources.Load<GameObject>("TideWell/SkillBomb")
                                ?? Resources.Load<GameObject>("TideWell/a1");
        if (_skillModelSplit == null)
            _skillModelSplit = Resources.Load<GameObject>("TideWell/SkillSplit")
                            ?? Resources.Load<GameObject>("TideWell/a2");
        if (_skillModelDrop == null)
            _skillModelDrop = Resources.Load<GameObject>("TideWell/SkillDrop")
                           ?? Resources.Load<GameObject>("TideWell/a3");
    }

    // 优先挂模型 FBX；加载不到则回退到原圆形图标片，绝不报错。模型出现时播放匹配音效。
    // 返回是否成功挂上模型（true → 调用方隐藏原圆柱并放大碰撞）。
    bool SpawnSkillModelOrIcon(int i, GameObject modelFbx, Material iconMat, string sfxName)
    {
        if (modelFbx != null)
        {
            SpawnSkillModel(i, modelFbx);
            if (!string.IsNullOrEmpty(sfxName)) PlaySkillSfx(sfxName);
            return true;
        }
        SpawnSkillIconPlate(i, iconMat);
        return false;
    }

    void SpawnSkillModel(int i, GameObject fbx)
    {
        if (_pegs[i].T == null || fbx == null || _root == null) return;
        var pegWorld = _pegs[i].T.position;                       // 柱心世界坐标（_root 无平移）

        // Spin 空节点：独立定位 + 预留动画挂载点；Extra 指向它以便 ClearAllSkillPegs 清理
        var spin = new GameObject("SkillSpin");
        spin.transform.SetParent(_root, false);
        spin.transform.position = pegWorld + new Vector3(0f, 0f, SkillModelZOffset);

        var model = Instantiate(fbx, spin.transform, false);
        // 归一化：合并所有 renderer 包围盒，按最大维度缩放到目标直径（保持比例，不压椭）
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int k = 1; k < renderers.Length; k++) b.Encapsulate(renderers[k].bounds);
            var s = b.size;
            float f = SkillModelDiameter / Mathf.Max(s.x, s.y, s.z, 1e-4f);
            model.transform.localScale = Vector3.one * f;
        }

        // 材质用 Prefab 上烘好的 M_Skill*（编辑器里调什么运行时就什么），不要再盖成 M_JellyGel 克隆
        _pegs[i].Extra = spin.transform;                         // 复用清理逻辑（ClearAllSkillPegs 销毁 Extra）
    }

    // —— 技能材质：与 Resources/TideWell/Skill* Prefab 上的 M_Skill* 同源；收集垃圾复用 ——
    Material[] _skillPrefabMatsSplit, _skillPrefabMatsDrop, _skillPrefabMatsExplosion;

    /// <summary>取技能 Prefab 上的材质槽（Bomb 可双槽）；缺 Prefab 时退回染色 M_JellyGel。</summary>
    Material[] GetSkillPrefabMats(PegSkill skill)
    {
        EnsureSkillModels();
        switch (skill)
        {
            case PegSkill.Split:
                if (_skillPrefabMatsSplit == null)
                    _skillPrefabMatsSplit = CaptureSkillPrefabMats(_skillModelSplit, new Color(0.35f, 0.92f, 0.78f, 1f));
                return _skillPrefabMatsSplit;
            case PegSkill.Drop:
                if (_skillPrefabMatsDrop == null)
                    _skillPrefabMatsDrop = CaptureSkillPrefabMats(_skillModelDrop, new Color(1f, 0.78f, 0.28f, 1f));
                return _skillPrefabMatsDrop;
            case PegSkill.Explosion:
                if (_skillPrefabMatsExplosion == null)
                    _skillPrefabMatsExplosion = CaptureSkillPrefabMats(_skillModelExplosion, new Color(0.72f, 0.45f, 0.95f, 1f));
                return _skillPrefabMatsExplosion;
            default: return null;
        }
    }

    static Material[] CaptureSkillPrefabMats(GameObject prefab, Color fallbackTint)
    {
        if (prefab != null)
        {
            var rs = prefab.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rs.Length; i++)
            {
                var sm = rs[i].sharedMaterials;
                if (sm == null || sm.Length == 0) continue;
                bool any = false;
                for (int k = 0; k < sm.Length; k++)
                    if (sm[k] != null) { any = true; break; }
                if (!any) continue;
                return sm;
            }
        }
        var gel = MakeSkillGelMat(fallbackTint);
        return gel != null ? new[] { gel } : null;
    }

    static Material MakeSkillGelMat(Color tint)
    {
        var src = Resources.Load<Material>("Materials/M_JellyGel");
        if (src == null) return null;
        var m = new Material(src);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_TopColor"))  m.SetColor("_TopColor", Color.Lerp(tint, Color.white, 0.5f));
        if (m.HasProperty("_MidColor"))  m.SetColor("_MidColor", Color.Lerp(tint, Color.black, 0.3f));
        return m;
    }

    void PlaySkillSfx(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        SleepBugAudio.I?.PlaySfx(name, 0.38f, 1f);
    }

    /// <summary>
    /// 圆柱朝向镜头的一端贴圆形技能图标片（半透明；与三选一/技能库同一套 S_IconSkill*）。
    /// </summary>
    void SpawnSkillIconPlate(int i, Material iconMat)
    {
        if (_pegs[i].T == null) return;
        if (iconMat == null)
        {
            var fallback = _pegs[i].Mat != null ? _pegs[i].Mat : _cylMat;
            SpawnSkillExtra(i, fallback, pegTop: true, sphere: true);
            return;
        }

        var go = SleepBugPrims.Quad("SkillIcon", iconMat);
        go.transform.SetParent(_pegs[i].T, false);
        // 钉：localRotation Rx(90)，轴沿 local Y。Quad 法线 -Z；
        // 子节点 Rx(-90) 后法线朝镜头（-worldZ），Cull Off 材质双面都能看。
        go.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = _pegs[i].T.localScale;
        // 明显大于钉端面，否则远看只剩色点
        float worldSize = Mathf.Max(0.42f, CylR * 6.5f);
        // 父级非等比 + 子 Rx(-90)：子局部 XY 分别吃父级 lossy 的 X / Z（不是 Y/柱长）。
        // 误除 ps.y 会把圆压成扁椭圆。
        go.transform.localScale = new Vector3(
            worldSize / Mathf.Max(0.001f, Mathf.Abs(ps.x)),
            worldSize / Mathf.Max(0.001f, Mathf.Abs(ps.z)),
            1f);
        _pegs[i].Extra = go.transform;
    }

    void SpawnSkillExtra(int i, Material mat, bool pegTop, bool sphere)
    {
        if (_pegs[i].T == null || mat == null) return;
        var go = SleepBugPrims.Mesh("SkillExtra", SleepBugPrims.SphereMesh(), mat);
        go.transform.SetParent(_pegs[i].T, false);
        go.transform.localPosition = pegTop ? new Vector3(0f, 0.55f, 0f) : Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        float s = sphere ? 0.9f : 0.65f;
        go.transform.localScale = new Vector3(s, s, s);
        _pegs[i].Extra = go.transform;
    }

    void EnsureSkillIconMats()
    {
        if (_iconMatSplit == null)
            _iconMatSplit = MakeSkillIconMat(UiSlices.IconSkillSplit);
        if (_iconMatDrop == null)
            _iconMatDrop = MakeSkillIconMat(UiSlices.IconSkillDrop);
        if (_iconMatExplosion == null)
            _iconMatExplosion = MakeSkillIconMat(UiSlices.IconSkillExplosion);
    }

    /// <summary>圆形技能图标 → 半透明片材质。贴图必须从 Sprite 取，Sprite 导入时 Load&lt;Texture2D&gt; 常为 null。</summary>
    static Material MakeSkillIconMat(string sliceName)
    {
        Texture tex = null;
        if (!string.IsNullOrEmpty(sliceName) && UiSlices.Has(sliceName))
        {
            var sp = UiSlices.Get(sliceName);
            if (sp != null) tex = sp.texture;
        }
        if (tex == null)
            tex = Resources.Load<Texture2D>("UI/" + sliceName);
        if (tex == null)
        {
            Debug.LogWarning("[TideWell] 技能钉图标贴图缺失：UI/" + sliceName);
            return null;
        }

        var m = SleepBugShaders.IconSprite();
        if (m == null) m = SleepBugShaders.SpritesDefault();
        if (m == null) return null;

        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        m.mainTexture = tex;
        var tint = new Color(1f, 1f, 1f, 0.9f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        m.color = tint;
        if (m.HasProperty("_Fade")) m.SetFloat("_Fade", 1f);
        m.renderQueue = 3000;
        return m;
    }

    void EnsurePegLabel(int i)
    {
        // 爆炸已改为一碰即爆，不再挂蓄力数字标签
    }

    void ClearPegLabel(int i)
    {
        if (_pegs == null || i < 0 || i >= _pegs.Length) return;
        if (_pegs[i].Label == null) return;
        if (Application.isPlaying) Destroy(_pegs[i].Label.gameObject);
        else DestroyImmediate(_pegs[i].Label.gameObject);
        _pegs[i].Label = null;
    }

    const string ShuiMuPrefabPath = "Characters/ShuiMu/ShuiMu";
    const string ShuiMuControllerPath = "Characters/ShuiMu/ShuiMu";
    const string ShuiMuGelPath = "Characters/ShuiMu/M_ShuiMuGel";

    void SpawnJellyfish()
    {
        // Point1：底部不再显示水母角色模型；发射与瞄准由 _ball 与输入处理负责。
        _jelly = null;
        _jellyAnim = null;
        _jellyAimPhase = JellyAimPhase.Idle;
    }

    void ApplyShuiMuGel(GameObject inst)
    {
        if (inst == null) return;
        var gel = Resources.Load<Material>(ShuiMuGelPath);
        if (gel == null || gel.shader == null)
            gel = SleepBugShaders.JellyGel();
        if (gel == null) return;

        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            if (r.gameObject.name.StartsWith("JellyGlow")) continue;
            int n = r.sharedMaterials != null && r.sharedMaterials.Length > 0
                ? r.sharedMaterials.Length
                : 1;
            var mats = new Material[n];
            for (int i = 0; i < n; i++)
                mats[i] = gel;
            r.sharedMaterials = mats;
        }
    }

    void BindJellyAnimator()
    {
        _jellyAnim = null;
        _jellyAimPhase = JellyAimPhase.Idle;
        _jellyAimHolding = false;
        _jellyChargeSpeed = 1f;
        if (_jelly == null) return;

        _jellyAnim = _jelly.GetComponentInChildren<Animator>();
        if (_jellyAnim == null) return;

        _jellyAnim.applyRootMotion = false;
        _jellyAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _jellyAnim.speed = 1f;

        var ctrl = Resources.Load<RuntimeAnimatorController>(ShuiMuControllerPath);
        if (ctrl != null) _jellyAnim.runtimeAnimatorController = ctrl;

        if (_jellyAnim.runtimeAnimatorController == null)
        {
            _jellyAnim = null;
            return;
        }

        _jellyAnim.Play("Idle", 0, 0f);
        if (HasJellyAnimParam(JellyViewController.HoldParam))
            _jellyAnim.SetBool(JellyViewController.HoldParam, false);
    }

    bool HasJellyAnim => _jellyAnim != null && _jellyAnim.runtimeAnimatorController != null;

    bool HasJellyAnimParam(string name)
    {
        if (!HasJellyAnim) return false;
        foreach (var p in _jellyAnim.parameters)
            if (p.name == name) return true;
        return false;
    }

    void SetJellyHold(bool v)
    {
        if (HasJellyAnim && HasJellyAnimParam(JellyViewController.HoldParam))
            _jellyAnim.SetBool(JellyViewController.HoldParam, v);
    }

    void BeginJellyAimHold()
    {
        if (_jelly == null) return;
        if (_jellyAimPhase == JellyAimPhase.Up) return;
        _jellyAimHolding = true;
        SetJellyHold(true);
        if (_jellyAimPhase == JellyAimPhase.Charge) return;
        StartJellyCharge();
    }

    void ReleaseJellyAim()
    {
        _jellyAimHolding = false;
        SetJellyHold(false);
        if (_jellyAimPhase == JellyAimPhase.Idle)
            StartJellyUp();
        // Charge 中：Tick 到末尾或已定住时切 Up
    }

    void CancelJellyAim()
    {
        _jellyAimHolding = false;
        SetJellyHold(false);
        if (_jellyAimPhase == JellyAimPhase.Up) return;
        _jellyAimPhase = JellyAimPhase.Idle;
        if (HasJellyAnim)
        {
            _jellyAnim.speed = 1f;
            _jellyAnim.CrossFadeInFixedTime("Idle", 0.12f, 0, 0f);
        }
        EnsureAudio()?.StopAnimSfx();
    }

    void StartJellyCharge()
    {
        _jellyAimPhase = JellyAimPhase.Charge;
        if (!HasJellyAnim)
            return;

        if (HasJellyAnimParam(JellyViewController.GoParam))
            _jellyAnim.ResetTrigger(JellyViewController.GoParam);
        SetJellyHold(true);
        _jellyAnim.CrossFadeInFixedTime("Charge", 0.22f, 0, 0f);

        // 按新导出时长原速播（Charge ≈1.67s），不再压成 1 秒
        _jellyChargeSpeed = 1f;
        _jellyAnim.speed = 1f;
        var chargeClip = System.Array.Find(_jellyAnim.runtimeAnimatorController.animationClips,
            c => c != null && c.name.IndexOf("Charge", System.StringComparison.OrdinalIgnoreCase) >= 0);
        float chargeDur = chargeClip != null && chargeClip.length > 0.05f
            ? chargeClip.length
            : JellyViewController.ChargeDuration;
        EnsureAudio()?.PlayCharge(chargeDur);
    }

    void StartJellyUp()
    {
        if (_jellyAimPhase == JellyAimPhase.Up) return;
        _jellyAimHolding = false;
        SetJellyHold(false);
        _jellyAimPhase = JellyAimPhase.Up;

        if (!HasJellyAnim)
        {
            EnsureAudio()?.PlayUp(SleepBugAudio.UpSfxDuration);
            _jellyAimPhase = JellyAimPhase.Idle;
            return;
        }

        _jellyAnim.speed = 1f;
        if (!_jellyAnim.GetCurrentAnimatorStateInfo(0).IsName("Up"))
            _jellyAnim.CrossFadeInFixedTime("Up", 0.14f, 0, 0f);
        EnsureAudio()?.PlayUp(SleepBugAudio.UpSfxDuration);
    }

    void TickJellyAimAnim()
    {
        if (_jellyAimPhase == JellyAimPhase.Idle) return;

        if (_jellyAimPhase == JellyAimPhase.Charge)
        {
            if (!HasJellyAnim)
            {
                if (!_jellyAimHolding) StartJellyUp();
                return;
            }

            var st = _jellyAnim.GetCurrentAnimatorStateInfo(0);
            if (st.IsName("Up"))
            {
                StartJellyUp();
                return;
            }
            if (!st.IsName("Charge")) return;

            if (_jellyAimHolding)
            {
                if (st.normalizedTime >= 0.99f && _jellyAnim.speed != 0f)
                {
                    _jellyAnim.speed = 0f;
                    EnsureAudio()?.SetAnimSfxSpeed(0f);
                }
            }
            else
            {
                if (_jellyAnim.speed != _jellyChargeSpeed)
                {
                    _jellyAnim.speed = _jellyChargeSpeed;
                    EnsureAudio()?.SetAnimSfxSpeed(1f);
                }
                float cycle = st.normalizedTime - Mathf.Floor(st.normalizedTime);
                if (cycle >= 0.9f || st.normalizedTime >= 0.99f)
                    StartJellyUp();
            }
            return;
        }

        if (_jellyAimPhase == JellyAimPhase.Up)
        {
            if (!HasJellyAnim)
            {
                _jellyAimPhase = JellyAimPhase.Idle;
                return;
            }
            var st = _jellyAnim.GetCurrentAnimatorStateInfo(0);
            // Up 播完回 Idle（controller 有 exit→Idle，或本地强制）
            if (st.IsName("Idle") && !_jellyAnim.IsInTransition(0))
            {
                _jellyAimPhase = JellyAimPhase.Idle;
                _jellyAnim.speed = 1f;
                EnsureAudio()?.StopAnimSfx();
            }
            else if (st.IsName("Up") && st.normalizedTime >= 0.98f && !_jellyAnim.IsInTransition(0))
            {
                _jellyAnim.speed = 1f;
                _jellyAnim.CrossFadeInFixedTime("Idle", 0.12f, 0, 0f);
                _jellyAimPhase = JellyAimPhase.Idle;
                EnsureAudio()?.StopAnimSfx();
            }
        }
    }

    void SetupCameraAndBoardWidth()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            cam = go.AddComponent<Camera>();
            go.tag = "MainCamera";
        }
        if (cam.GetComponent<AudioListener>() == null)
            cam.gameObject.AddComponent<AudioListener>();

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.1f, 0.18f, 1f);
        cam.orthographic = true;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 100f;
        cam.transform.rotation = Quaternion.identity;

        // 竖向：水母底到得分墙全进画面，再略后拉留边
        float yMin = -0.35f;
        float yMax = ScoreWallY + 0.45f;
        float halfH = (yMax - yMin) * 0.5f;
        const float CamPullBack = 1.18f; // 镜头后拉，左右墙进画
        cam.orthographicSize = halfH * CamPullBack;
        cam.transform.position = new Vector3(0f, (yMin + yMax) * 0.5f, -18.5f);
        _camRestLocal = cam.transform.localPosition;
        _shakeUntil = 0f;

        // 横向：外墙再往中间收，贴近右图留白
        float aspect = 1080f / 1920f;
        if (Application.isPlaying && Screen.height > 0)
            aspect = (float)Screen.width / Screen.height;
        float halfVisibleW = cam.orthographicSize * aspect;
        _boardW = DesignBoardW;  // 布局固定为设计常量：墙体/柱位置由 TideWellBoard.prefab 决定，放弃屏幕自适应（用户在编辑器手动调位置）

#if UNITY_EDITOR
        var urpType = System.Type.GetType(
            "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
        if (urpType != null && cam.GetComponent(urpType) == null)
            cam.gameObject.AddComponent(urpType);
#endif
    }

    void SetupLight()
    {
        var light = Object.FindObjectOfType<Light>();
        if (light == null || light.type != LightType.Directional)
        {
            var go = new GameObject("Directional Light");
            light = go.AddComponent<Light>();
            light.type = LightType.Directional;
        }
        light.color = new Color(0.55f, 0.8f, 0.95f, 1f);
        light.intensity = 1.1f;
        light.transform.rotation = Quaternion.Euler(40f, -25f, 0f);

        if (GameObject.Find("TideFillLight") == null)
        {
            var fillGo = new GameObject("TideFillLight");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.35f, 0.85f, 1f, 1f);
            fill.intensity = 1.8f;
            fill.range = 14f;
            fillGo.transform.position = new Vector3(0.4f, 3.4f, -2.4f);
        }
    }

    void BuildHud()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        var canvasGo = new GameObject("TidePreviewHud");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSlices.RefRes;
        scaler.matchWidthOrHeight = 1f;   // 高度优先：纵向按屏高缩放，iPad 竖屏不裁上下
        canvasGo.AddComponent<GraphicRaycaster>();
        canvasGo.AddComponent<UiSafeArea>();
        _canvasRt = canvasGo.GetComponent<RectTransform>();
        // 根归一化为整屏（根 Canvas 无父矩形，走单点锚 + 尺寸/中心写法）。
        UiSafeArea.StretchFull(_canvasRt);

        _dropSprite = UiSlices.Get(UiSlices.DropDot);
        _bubbleSprite = UiSlices.Get(UiSlices.BubbleDot);

        _playHud = null;
        var prefab = Resources.Load<GameObject>(TidePlayHudView.PrefabResource);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, canvasGo.transform, false);
            go.name = "TidePlayHud";
            var prt = go.transform as RectTransform;
            if (prt != null)
            {
                prt.anchorMin = Vector2.zero;
                prt.anchorMax = Vector2.one;
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
            }
            _playHud = go.GetComponent<TidePlayHudView>();
        }
        if (_playHud == null)
            _playHud = TidePlayHudView.BuildCode(canvasGo.transform);

        WirePlayHud(_playHud);

        BuildSettlePanel(canvasGo.transform);
        BuildPickPanel(canvasGo.transform);
        BuildExitConfirm(canvasGo.transform);

        RefreshSideHud();
        UpdateCargoLabels();
        RefreshVideoButtons();
    }

    void WirePlayHud(TidePlayHudView hud)
    {
        if (hud == null) return;
        _ballsLabel = hud.ballsLabel;
        _scoreLabel = hud.scoreLabel;
        _cargoLabel = hud.cargoLabel;
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(false);
        _dropIconRt = hud.dropIconRt;
        _aimVideoBtn = null;   // 看视频加球已下线（2026-11-28），不再显示入口

        if (hud.ballIcon != null)
        {
            var sp = _bubbleSprite != null ? _bubbleSprite : _dropSprite;
            if (sp != null) hud.ballIcon.sprite = sp;
        }
        if (hud.dropAnim != null) hud.dropAnim.Init();

        if (hud.backButton != null)
        {
            UiButtonPressSound.Attach(hud.backButton, PressSoundKind.Ui);
            hud.backButton.onClick.RemoveAllListeners();
            hud.backButton.onClick.AddListener(OnBackClicked);   // 弹「退出确认」，不再直接退出
            var backText = hud.backButton.GetComponentInChildren<Text>(true);
            if (backText != null) backText.text = "退出游戏";
        }
        if (hud.aimVideoButton != null)
        {
            UiButtonPressSound.Attach(hud.aimVideoButton, PressSoundKind.Ui);
            hud.aimVideoButton.onClick.RemoveAllListeners();
            hud.aimVideoButton.onClick.AddListener(OnAimVideoPlus);
        }

        ApplyPlayHudLayout(hud);
    }

    // 局内 HUD 布局（2026-09-29 调整，Prefab 与 BuildCode 两条路径统一运行时重排）：
    //  - 本局水滴（图标+数字）→ 画面中上
    //  - 剩余球数 → 中间靠下、发射气泡下方（气泡已下移：ready y 1.05→0.6 ≈ 屏幕底部上方 277px）
    void ApplyPlayHudLayout(TidePlayHudView hud)
    {
        if (hud == null) return;
        var rt = hud.transform as RectTransform;
        if (rt == null) return;

        // —— 退出游戏：右下角纯文字（2026-11-28 移到右下并放大，接管原看视频加球位）——
        var back = rt.Find("BackMain") as RectTransform;
        if (back != null)
        {
            back.anchorMin = back.anchorMax = new Vector2(1f, 0f);
            back.pivot = new Vector2(1f, 0f);
            back.anchoredPosition = new Vector2(-14f, 36f);   // 2026-12-07 更贴右下角安全区
            back.sizeDelta = new Vector2(280f, 120f);

            // 去掉箭头图标（旧 Prefab 里可能残留 Icon 子节点，运行时隐藏）
            var backIcon = back.Find("Icon");
            if (backIcon != null) backIcon.gameObject.SetActive(false);

            // 文字放大 + 居中 + 提亮
            var backLabelRt = back.Find("T") as RectTransform;
            var backText = backLabelRt != null
                ? backLabelRt.GetComponent<Text>()
                : back.GetComponentInChildren<Text>(true);
            if (backLabelRt == null && backText != null) backLabelRt = backText.rectTransform;
            if (backLabelRt != null)
            {
                backLabelRt.anchorMin = Vector2.zero;
                backLabelRt.anchorMax = Vector2.one;
                backLabelRt.offsetMin = Vector2.zero;
                backLabelRt.offsetMax = Vector2.zero;
            }
            if (backText != null)
            {
                backText.alignment = TextAnchor.MiddleCenter;
                backText.fontSize = 54;
                if (DepthHUD.UiFontBold != null)
                {
                    backText.font = DepthHUD.UiFontBold;
                    backText.fontStyle = FontStyle.Normal;
                }
                else backText.fontStyle = FontStyle.Bold;
                // 文字再重一点：用 Shadow（项目约定：Outline 在部分动态字体上会造空 mesh）
                var sh = backText.GetComponent<Shadow>();
                if (sh == null) sh = backText.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
                sh.effectDistance = new Vector2(2f, -2f);
                backText.color = new Color(0.96f, 0.98f, 1f, 1f);
                backText.text = "退出游戏";
            }
        }

        // —— 本局水滴：画面中上、整体居中；图标在上、数字在其下方 ——
        var scoreRow = rt.Find("SideStats") as RectTransform;
        if (scoreRow != null)
        {
            scoreRow.anchorMin = scoreRow.anchorMax = scoreRow.pivot = new Vector2(0.5f, 1f);
            scoreRow.anchoredPosition = new Vector2(0f, -20f);   // 中上（2026-12-07 再上移 60，贴近顶边；Canvas 已裁在安全区内）
            scoreRow.sizeDelta = new Vector2(420f, 210f);

            var dropRow = scoreRow.Find("DropRow") as RectTransform;
            if (dropRow != null)
            {
                dropRow.anchorMin = Vector2.zero;
                dropRow.anchorMax = Vector2.one;
                dropRow.offsetMin = Vector2.zero;
                dropRow.offsetMax = Vector2.zero;

                var icon = dropRow.Find("Icon") as RectTransform;
                if (icon != null)
                {
                    // pivot 必须居中：收集缩放绕中心，否则顶边 pivot 会往下“甩”
                    icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1f);
                    icon.pivot = new Vector2(0.5f, 0.5f);
                    icon.sizeDelta = new Vector2(96f, 96f);
                    icon.anchoredPosition = new Vector2(0f, -6f - 48f); // 顶边仍约在 -6
                }
                var num = dropRow.Find("Num");
                var numRt = num as RectTransform;
                if (numRt != null)
                {
                    numRt.anchorMin = new Vector2(0f, 0f);
                    numRt.anchorMax = new Vector2(1f, 0f);
                    numRt.pivot = new Vector2(0.5f, 0f);
                    numRt.anchoredPosition = new Vector2(0f, 4f);
                    numRt.sizeDelta = new Vector2(0f, 88f);
                    var numText = num.GetComponent<Text>();
                    if (numText != null) numText.alignment = TextAnchor.MiddleCenter;
                }
            }
        }

        // —— 球数：气泡下方居中，去掉图标只留数字 ——
        var ballsBar = rt.Find("BallsBar") as RectTransform;
        if (ballsBar != null)
        {
            ballsBar.anchorMin = ballsBar.anchorMax = ballsBar.pivot = new Vector2(0.5f, 0f);
            ballsBar.anchoredPosition = new Vector2(0f, 72f);     // 中间靠下（2026-12-07 与倒计时一起再下移 60）
            var bIcon = ballsBar.Find("Icon");
            if (bIcon != null) bIcon.gameObject.SetActive(false);
            var bn = ballsBar.Find("BallsNum") as RectTransform;
            if (bn != null)
            {
                bn.anchorMin = bn.anchorMax = bn.pivot = new Vector2(0.5f, 0.5f);
                bn.anchoredPosition = Vector2.zero;
                bn.sizeDelta = new Vector2(280f, 80f);
                var bnText = bn.GetComponent<Text>();
                if (bnText != null) bnText.alignment = TextAnchor.MiddleCenter;
            }
        }

        // —— 看视频加一球：2026-11-28 下线；旧 Prefab 残留节点运行时隐藏 ——
        var aim = rt.Find("AimVideo") as RectTransform;
        if (aim != null) aim.gameObject.SetActive(false);

        hud.AttachClock();
        _clockRoot = hud.clockRoot;
        _clockLabel = hud.clockLabel;
        _clockFill = hud.clockFill;
        _clockShownSec = -1;
        RefreshClockHud(false);
    }

    void BuildPickPanel(Transform canvas)
    {
        _pickHud = null;
        _pickRoot = null;

        var prefab = Resources.Load<GameObject>(TidePickHudView.PrefabResource);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, canvas, false);
            go.name = "TidePickHud";
            var rt = go.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            // 烘焙期 StretchToScreen 取不到运行时屏幕，遮罩比例可能不准；运行时按真实安全区再刷一遍。
            var dimRt = go.transform.Find("Dim") as RectTransform;
            if (dimRt != null) UiSafeArea.StretchToScreen(dimRt);
            _pickHud = go.GetComponent<TidePickHudView>();
            _pickRoot = go;
        }

        if (_pickHud == null)
        {
            _pickHud = TidePickHudView.BuildCode(canvas);
            _pickRoot = _pickHud.gameObject;
        }

        _pickDescSplit = _pickHud.splitDesc;
        _pickDescExplosion = _pickHud.explosionDesc;
        _pickDescDrop = _pickHud.dropDesc;
        _pickHint = _pickHud.hintText;

        WirePickButtons(_pickHud);
        RefreshPickDescs();
        _pickRoot.SetActive(false);
    }

    void WirePickButtons(TidePickHudView hud)
    {
        if (hud == null) return;
        BindPick(hud.splitButton, PegSkill.Split);
        BindPick(hud.explosionButton, PegSkill.Explosion);
        BindPick(hud.dropButton, PegSkill.Drop);
    }

    void BindPick(Button btn, PegSkill skill)
    {
        if (btn == null) return;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.RemoveAllListeners();
        var sk = skill;
        btn.onClick.AddListener(() => OnPickSkill(sk));
    }

    void RefreshPickDescs()
    {
        int splitPct = Mathf.RoundToInt(SplitChance() * 100f);
        if (_pickDescSplit != null)
            _pickDescSplit.text = "撞到后 <color=" + PickValColor + ">" + splitPct + "%</color>\n复制 "
                                  + SplitChildCount() + " 颗气泡";
        if (_pickDescExplosion != null)
            _pickDescExplosion.text = "一碰即爆\n周边每柱 <color=" + PickValColor + ">+"
                                      + ExplosionPerPeg() + "</color>";
        if (_pickDescDrop != null)
            _pickDescDrop.text = "撞到后变 <color=" + PickValColor + ">金球</color>\n每击 +"
                                 + DropLevel() + " 滴";
    }

    void ShowPickPanel()
    {
        if (_pickRoot == null) return;
        _picking = true;
        _placing = false;
        _pendingSkill = PegSkill.None;
        SetAimDashesVisible(false);
        SetPlayHudVisible(false);   // 三选一期间整棵局内 HUD 让位（退出/球数/倒计时/水滴）
        if (_aimVideoBtn != null) _aimVideoBtn.SetActive(false);
        RefreshPickDescs();
        if (_pickFlipCo != null)
        {
            StopCoroutine(_pickFlipCo);
            _pickFlipCo = null;
        }
        if (_pickExitCo != null)
        {
            StopCoroutine(_pickExitCo);
            _pickExitCo = null;
        }
        ResetPickCards(true);   // 上一局可能停在翻牌中途：先归到侧面对镜头的初始态
        _pickRoot.SetActive(true);
        // 出场音改由 CoPickCardsFlipIn() 随三张卡的翻牌起始点各播一次。
        _pickFlipCo = StartCoroutine(CoPickCardsFlipIn());
    }

    /// <summary>按钮挂在卡片 Plate 上，卡片根节点是它的父级（Pick_Split / Pick_Explosion / Pick_Drop）。</summary>
    static Transform PickCardRoot(Button btn)
    {
        return btn != null ? btn.transform.parent : null;
    }

    /// <summary>三张卡片归位：true=翻牌初始态（Y 90° / 0.85），false=完全展开（无残留）。</summary>
    void ResetPickCards(bool flipStart)
    {
        if (_pickHud == null) return;
        SetPickCardState(PickCardRoot(_pickHud.splitButton), flipStart);
        SetPickCardState(PickCardRoot(_pickHud.explosionButton), flipStart);
        SetPickCardState(PickCardRoot(_pickHud.dropButton), flipStart);
    }

    static void SetPickCardState(Transform card, bool flipStart)
    {
        if (card == null) return;
        card.localRotation = flipStart ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        card.localScale = flipStart ? Vector3.one * 0.85f : Vector3.one;
    }

    /// <summary>三选一卡片依次翻牌入场：左→中→右，每张错开 0.12s，单张 0.28s ease-out。</summary>
    System.Collections.IEnumerator CoPickCardsFlipIn()
    {
        const float stagger = 0.12f;
        const float dur = 0.28f;
        const float sfxVol = 0.85f;
        // 三张卡共用一条时间轴，保证起始点严格相差 0.12s（不是「前一张播完再等」）。
        var cards = new Transform[3];
        if (_pickHud != null)
        {
            cards[0] = PickCardRoot(_pickHud.splitButton);
            cards[1] = PickCardRoot(_pickHud.explosionButton);
            cards[2] = PickCardRoot(_pickHud.dropButton);
        }

        // 每张卡各自的「已播出场音」标记：随协程启动重新分配，
        // StopCoroutine 后再 StartCoroutine 不会漏播/重播，停协程后也不残留状态。
        var sounded = new bool[cards.Length];

        float total = stagger * (cards.Length - 1) + dur;
        float elapsed = 0f;
        while (elapsed < total)
        {
            elapsed += Time.unscaledDeltaTime;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                // 出场音与翻牌起始严格对齐：elapsed 越过 i*stagger 的那一帧播一次（0 / 0.12s / 0.24s）。
                if (!sounded[i] && elapsed >= i * stagger)
                {
                    sounded[i] = true;
                    EnsureAudio()?.PlaySfx(SleepBugAssets.SfxPickOpen, sfxVol);
                }
                float u = Mathf.Clamp01((elapsed - i * stagger) / dur);
                float k = 1f - (1f - u) * (1f - u);   // ease-out quad
                card.localRotation = Quaternion.Euler(0f, Mathf.Lerp(90f, 0f, k), 0f);
                card.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
            }
            yield return null;
        }

        for (int i = 0; i < cards.Length; i++)
            SetPickCardState(cards[i], false);
        _pickFlipCo = null;
    }

    /// <summary>
    /// 选中后卡片依次翻回入场初始侧面态（左→中→右，错峰与入场一致），
    /// 整场退场只播一次 SfxPickOpen；动画播完才收面板并进入摆放。
    /// </summary>
    System.Collections.IEnumerator CoPickCardsFlipOut()
    {
        const float stagger = 0.12f;
        const float dur = 0.28f;
        const float sfxVol = 0.85f;
        var cards = new Transform[3];
        if (_pickHud != null)
        {
            cards[0] = PickCardRoot(_pickHud.splitButton);
            cards[1] = PickCardRoot(_pickHud.explosionButton);
            cards[2] = PickCardRoot(_pickHud.dropButton);
        }

        // 从当前展开态起翻；若入场还没播完就点选，也能从当前姿势平滑接续，不跳变。
        var fromRot = new Quaternion[cards.Length];
        var fromScale = new Vector3[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null) continue;
            fromRot[i] = cards[i].localRotation;
            fromScale[i] = cards[i].localScale;
        }

        // 退场起始与第一张卡同帧只播一声，不按卡重复。
        // 打断入场时（距上一声 < 0.05s 合并窗 / 0.18s 并发窗）也必须真正发出这一声，
        // 走重要音通道绕过合并与衰减；音量仍为 sfxVol，不改并发抑制逻辑本身。
        EnsureAudio()?.PlaySfx(SleepBugAssets.SfxPickOpen, sfxVol, 1f, priority: 1);

        float total = stagger * (cards.Length - 1) + dur;
        float elapsed = 0f;
        while (elapsed < total)
        {
            elapsed += Time.unscaledDeltaTime;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                float u = Mathf.Clamp01((elapsed - i * stagger) / dur);
                float k = 1f - (1f - u) * (1f - u);   // ease-out quad（与入场一致）
                card.localRotation = Quaternion.Lerp(fromRot[i], Quaternion.Euler(0f, 90f, 0f), k);
                card.localScale = Vector3.Lerp(fromScale[i], Vector3.one * 0.85f, k);
            }
            yield return null;
        }

        for (int i = 0; i < cards.Length; i++)
            SetPickCardState(cards[i], true);

        _pickExitCo = null;
        // 仅当仍处于选择态时收面板进摆放：被外部打断时 HidePickPanel 已停协程，
        // 这里不会重复触发 BeginPlaceMode。
        if (_picking && _pendingSkill != PegSkill.None)
        {
            HidePickPanel();
            BeginPlaceMode();
        }
    }

    void HidePickPanel()
    {
        if (_pickFlipCo != null)
        {
            StopCoroutine(_pickFlipCo);
            _pickFlipCo = null;
        }
        if (_pickExitCo != null)
        {
            StopCoroutine(_pickExitCo);
            _pickExitCo = null;
        }
        ResetPickCards(false);
        if (_pickRoot != null) _pickRoot.SetActive(false);
        _picking = false;
        // 恢复局内 HUD：退出确认/结算仍打开时保持隐藏，避免把它们的显隐逻辑顶掉。
        bool settleOpen = _settleRoot != null && _settleRoot.activeSelf;
        if (!_exitPaused && !settleOpen)
            SetPlayHudVisible(true);
    }

    void OnPickSkill(PegSkill skill)
    {
        if (!_picking || skill == PegSkill.None || _pickExitCo != null) return;
        EnsureAudio()?.Ui();
        _pendingSkill = skill;
        // 退场期间保持 _picking 与面板显示；翻回结束后由协程收面板并进入摆放。
        if (_pickFlipCo != null)
        {
            StopCoroutine(_pickFlipCo);
            _pickFlipCo = null;
        }
        _pickExitCo = StartCoroutine(CoPickCardsFlipOut());
    }

    void BeginPlaceMode()
    {
        _placing = true;
        _glowPulse = 0f;
        SetAimDashesVisible(false);
        if (_ball != null) _ball.gameObject.SetActive(false);
        ClearAllPlaceRings(); // 不用白/灰虚线圈
        ApplyPlaceGlow(true);
        EnsureAudio()?.Ui();
    }

    void EndPlaceMode()
    {
        _placing = false;
        _pendingSkill = PegSkill.None;
        ApplyPlaceGlow(false);
        if (_ball != null) _ball.gameObject.SetActive(true);
        PlaceBallReady();
        UpdateAimLine();
        RefreshVideoButtons();
    }

    /// <summary>清掉旧版摆放虚线圈（白/灰），摆放态只靠柱色+技能变灰提示。</summary>
    void ClearAllPlaceRings()
    {
        if (_pegs == null) return;
        bool playing = Application.isPlaying;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].PlaceRing == null) continue;
            if (playing) Destroy(_pegs[i].PlaceRing.gameObject);
            else DestroyImmediate(_pegs[i].PlaceRing.gameObject);
            _pegs[i].PlaceRing = null;
        }
    }

    void ApplyPlaceGlow(bool on)
    {
        if (_pegs == null) return;
        if (on && _placeSkillGray == null)
            _placeSkillGray = MakeColorMat(new Color(0.45f, 0.48f, 0.52f, 0.9f));
        if (on && _cylMatGlow == null)
            _cylMatGlow = MakeColorMat(new Color(0.55f, 1f, 0.72f, 0.95f));

        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].Mr != null)
            {
                if (on && _pegs[i].Skill == PegSkill.None && _cylMatGlow != null)
                    _pegs[i].Mr.sharedMaterial = _cylMatGlow; // 可摆放：亮绿
                else
                {
                    var mat = _pegs[i].Mat != null ? _pegs[i].Mat : _cylMat;
                    // 爆炸柱处于 CD 灰色态时保持灰色，不随摆放结束还原
                    if (_pegs[i].ExplosionCdGray && _explCdGray != null) mat = _explCdGray;
                    _pegs[i].Mr.sharedMaterial = mat;
                }
            }
            // 已有技能：模型临时变灰；结束摆放还原（爆炸柱处于 CD 灰色态时保持灰）
            SetSkillExtraGray(i, (on && _pegs[i].Skill != PegSkill.None) || _pegs[i].ExplosionCdGray);
        }
    }

    void SetSkillExtraGray(int i, bool gray)
    {
        if (_pegs == null || i < 0 || i >= _pegs.Length) return;
        if (_pegs[i].Extra == null) return;
        var mrs = _pegs[i].Extra.GetComponentsInChildren<Renderer>();
        if (mrs == null || mrs.Length == 0) return;

        if (gray)
        {
            if (_placeSkillGray == null) return;
            for (int k = 0; k < mrs.Length; k++)
            {
                var mats = mrs[k].sharedMaterials;
                int n = (mats != null && mats.Length > 0) ? mats.Length : 1;
                var filled = new Material[n];
                for (int s = 0; s < n; s++) filled[s] = _placeSkillGray;
                mrs[k].sharedMaterials = filled;
            }
            return;
        }

        var src = GetSkillPrefabMats(_pegs[i].Skill);
        if (src == null || src.Length == 0) return;
        for (int k = 0; k < mrs.Length; k++)
        {
            var mats = mrs[k].sharedMaterials;
            int n = (mats != null && mats.Length > 0) ? mats.Length : 1;
            var filled = new Material[n];
            for (int s = 0; s < n; s++) filled[s] = src[s % src.Length];
            mrs[k].sharedMaterials = filled;
        }
    }

    void TickPlaceGlow()
    {
        if (!_placing || _pegs == null || _cylMatGlow == null) return;
        // 呼吸：亮薄荷绿 ↔ 稍浅黄绿，避免偏深绿
        _glowPulse += Time.deltaTime * 2.4f;
        float u = 0.5f + 0.5f * Mathf.Sin(_glowPulse);
        var lo = new Color(0.62f, 1f, 0.78f, 0.82f);
        var hi = new Color(0.78f, 1f, 0.88f, 1f);
        var c = Color.Lerp(lo, hi, u);
        if (_cylMatGlow.HasProperty("_BaseColor")) _cylMatGlow.SetColor("_BaseColor", c);
        if (_cylMatGlow.HasProperty("_Color")) _cylMatGlow.SetColor("_Color", c);
        _cylMatGlow.color = c;
    }

    void HandlePlaceInput()
    {
        if (!_placing || _pendingSkill == PegSkill.None) return;

        bool down = Input.GetMouseButtonDown(0);
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            down = true;
        if (!down) return;

        Vector3 screen = PointerScreen();
        if (IsOverBlockingUi(screen)) return;

        int hit = RaycastPegIndex(screen);
        if (hit < 0) return;

        // 已有技能的柱不可再摆放
        if (_pegs[hit].Skill != PegSkill.None)
        {
            EnsureAudio()?.Ui();
            return;
        }

        ApplySkillToPeg(hit, _pendingSkill);
        EnsureAudio()?.PlayDrop(0.40f);
        EndPlaceMode();
    }

    int RaycastPegIndex(Vector3 screenPos)
    {
        var cam = Camera.main;
        if (cam == null || _pegs == null || _root == null) return -1;
        var ray = cam.ScreenPointToRay(screenPos);
        var plane = new Plane(Vector3.forward, _root.position);
        if (!plane.Raycast(ray, out float enter)) return -1;
        var world = ray.GetPoint(enter);
        var local = _root.InverseTransformPoint(world);
        int best = -1;
        float bestDist = _placing ? PlaceRingR + 0.15f : 0.55f;
        for (int i = 0; i < _pegs.Length; i++)
        {
            float d = Vector2.Distance(new Vector2(local.x, local.y), _pegs[i].Pos);
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }

    void BuildSettlePanel(Transform canvas)
    {
        _settleHud = null;
        _settleRoot = null;
        _settleVideoBtn = null;
        _settleDoubleBtn = null;

        var prefab = Resources.Load<GameObject>(TideSettleHudView.PrefabResource);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, canvas, false);
            go.name = "TideSettleHud";
            var rt = go.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            _settleHud = go.GetComponent<TideSettleHudView>();
            _settleRoot = go;
        }

        if (_settleHud == null)
        {
            _settleHud = TideSettleHudView.BuildCode(canvas);
            _settleRoot = _settleHud.gameObject;
        }

        _settleScore = _settleHud.scoreText;
        _settleDoubleBtn = _settleHud.doubleButton;

        WireSettleButtons(_settleHud);
        ApplySettleHudLayout(_settleHud);
        _settleRoot.SetActive(false);
    }

    /// <summary>
    /// 结算布局：无返回；标题+花边放大下移；水滴/分数/按钮居中偏下。
    /// </summary>
    void ApplySettleHudLayout(TideSettleHudView hud)
    {
        if (hud == null) return;
        EnsureSettleAdIcon(hud);
        var root = hud.transform as RectTransform;
        if (root == null) return;

        // 遮罩就是根对象自身的 Image：外扩到物理屏幕，去掉刘海 / Home 条一侧的镂空。
        if (hud.GetComponent<Image>() != null)
            UiSafeArea.StretchToScreen(root);

        // 结算页不需要返回
        var back = root.Find("Back");
        if (back != null) back.gameObject.SetActive(false);
        if (hud.backButton != null)
            hud.backButton.gameObject.SetActive(false);

        var drop = root.Find("Drop") as RectTransform;
        if (drop != null)
        {
            drop.anchorMin = drop.anchorMax = drop.pivot = new Vector2(0.5f, 0.5f);
            drop.anchoredPosition = new Vector2(0f, 120f);
            drop.sizeDelta = new Vector2(124f, 124f);
        }
        var glow = root.Find("DropGlow") as RectTransform;
        if (glow != null)
        {
            glow.anchorMin = glow.anchorMax = glow.pivot = new Vector2(0.5f, 0.5f);
            glow.anchoredPosition = new Vector2(0f, 120f);
            glow.sizeDelta = new Vector2(216f, 216f);
        }
        var score = root.Find("Score") as RectTransform;
        if (score != null)
        {
            score.anchorMin = score.anchorMax = score.pivot = new Vector2(0.5f, 0.5f);
            score.anchoredPosition = new Vector2(0f, -40f);
            score.sizeDelta = new Vector2(400f, 110f);
        }
        // 红框位：分数下方双按钮镜像并排（均 300×120，同一水平线）。
        // 「确定」左位 X=-170，「看广告双倍」右位 X=+170（右位坐标由 EnsureSettleAdIcon 设定）。
        PlaceSettleActionBtn(root.Find("Confirm") as RectTransform, new Vector2(-170f, -280f), new Vector2(300f, 120f));
        var doubleRt = root.Find("Double") as RectTransform;
        if (doubleRt != null) doubleRt.gameObject.SetActive(true);
        if (hud.doubleButton != null) hud.doubleButton.gameObject.SetActive(true);
        if (hud.confirmLabel != null) hud.confirmLabel.fontSize = 52;
        if (hud.doubleLabel != null) hud.doubleLabel.fontSize = 52;
        // Prefab 路径可能未绑 label 引用
        var cT = root.Find("Confirm/T")?.GetComponent<Text>();
        if (cT != null) cT.fontSize = 52;
        var confirmText = hud.confirmLabel != null ? hud.confirmLabel : cT;
        var doubleText = hud.doubleLabel;
        if (doubleText == null)
            doubleText = root.Find("Double/T")?.GetComponent<Text>();

        // 标签 Rect 收窄到文字行高（=字号）并在按钮内垂直居中：
        // 文字 MiddleCenter 的中心即矩形中心，矩形底边自然贴近文字下沿，下划线随底边贴字。
        SettleLabelRect(confirmText, 52f);
        SettleLabelRect(doubleText, 52f);

        // 下划线统一固定宽高/偏移，不随各按钮文字字数缩放；左右按钮 X 对称，线等宽即整体居中对称。
        // 取不到 Underline 节点时保持 Prefab 原值，勿压成 0。
        Canvas.ForceUpdateCanvases();
        PlaceSettleUnderline(confirmText);
        PlaceSettleUnderline(doubleText);

        // 标题 + 左右装饰：放大并下移（勿贴顶）
        var title = root.Find("Title") as RectTransform;
        if (title != null)
        {
            title.anchorMin = title.anchorMax = new Vector2(0.5f, 1f);
            title.pivot = new Vector2(0.5f, 1f);
            title.anchoredPosition = new Vector2(0f, -140f);
            title.sizeDelta = new Vector2(320f, 96f);
            var titleTx = title.GetComponent<Text>();
            if (titleTx != null) titleTx.fontSize = 72;
            if (hud.titleText != null) hud.titleText.fontSize = 72;
        }
        PlaceSettleTitleOrn(root.Find("OrnL") as RectTransform, -170f, false);
        PlaceSettleTitleOrn(root.Find("OrnR") as RectTransform, 170f, true);
    }

    /// <summary>运行时补结算 Double 按钮的文字对齐与下划线（旧 Prefab 也能用）。</summary>
    void EnsureSettleAdIcon(TideSettleHudView hud)
    {
        if (hud == null) return;
        // 结算页不再显示广告小电视图标；字段恒为 null
        hud.adIcon = null;
        if (hud.doubleButton == null) return;
        var btnRt = hud.doubleButton.transform as RectTransform;
        if (btnRt == null) return;

        btnRt.anchoredPosition = new Vector2(170f, -280f);
        btnRt.sizeDelta = new Vector2(300f, 120f);

        var label = hud.doubleLabel;
        if (label == null)
        {
            var labelRt = btnRt.Find("T") as RectTransform;
            if (labelRt != null) label = labelRt.GetComponent<Text>();
        }
        if (label != null)
        {
            label.text = "看广告双倍";
            label.fontSize = 52;
            // 纵向 Rect 对齐「确定」文字块：复制其锚点/枢轴/上下偏移，保证 world y 一致
            var confirmRt = hud.confirmLabel != null ? hud.confirmLabel.rectTransform : null;
            if (confirmRt == null)
            {
                var cT = btnRt.parent != null ? btnRt.parent.Find("Confirm/T") : null;
                if (cT != null) confirmRt = cT as RectTransform;
            }
            float bottom = 14f, top = 0f;
            if (confirmRt != null)
            {
                label.rectTransform.anchorMin = confirmRt.anchorMin;
                label.rectTransform.anchorMax = confirmRt.anchorMax;
                label.rectTransform.pivot = confirmRt.pivot;
                bottom = confirmRt.offsetMin.y;
                top = confirmRt.offsetMax.y;
            }
            label.rectTransform.offsetMin = new Vector2(0f, bottom);
            label.rectTransform.offsetMax = new Vector2(0f, top);
            Canvas.ForceUpdateCanvases();
            // 与「确定」下划线完全相同的统一固定宽高/偏移，不随文字字数缩放。
            var underline = label.rectTransform.Find("Underline") as RectTransform;
            if (underline != null)
            {
                underline.sizeDelta = UiSlices.Ds(SettleUnderlineW, SettleUnderlineH);
                underline.anchoredPosition = new Vector2(0f, -UiSlices.D(SettleUnderlineOffY));
            }
        }
    }

    /// <summary>
    /// 标题两侧花边：统一用「中心枢轴 + 镜像」，保证左右与标题等距。
    /// 旧写法把枢轴放在矩形边缘（OrnL=(1,.5)/OrnR=(0,.5)）再镜像，
    /// 绕边缘镜像会把右侧花边整体朝标题挪约一个花边宽度 → 左右不等距，视觉上"歪"。
    /// innerEdgeX：花边「内缘」距屏幕中线的距离（负=左、正=右）。
    /// </summary>
    static void PlaceSettleTitleOrn(RectTransform rt, float innerEdgeX, bool flipX)
    {
        if (rt == null) return;
        const float OrnW = 200f, OrnH = 100f;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(OrnW, OrnH);
        // 以「内缘」定位：中心 = 内缘 ∓ 半宽
        float cx = innerEdgeX + (flipX ? OrnW * 0.5f : -OrnW * 0.5f);
        rt.anchoredPosition = new Vector2(cx, -188f);
        rt.localScale = flipX ? new Vector3(-1f, 1f, 1f) : Vector3.one;
    }

    static void PlaceSettleActionBtn(RectTransform rt, Vector2 centerPos, Vector2 size)
    {
        if (rt == null) return;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = centerPos;
        rt.sizeDelta = size;
    }

    /// <summary>结算按钮标签：横向铺满按钮，纵向收窄到一行文字高度并在按钮内垂直居中。</summary>
    static void SettleLabelRect(Text label, float fontSize)
    {
        if (label == null) return;
        var rt = label.rectTransform;
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(0f, -fontSize * 0.5f);
        rt.offsetMax = new Vector2(0f, fontSize * 0.5f);
        label.alignment = TextAnchor.MiddleCenter;
    }

    /// <summary>结算按钮下划线：固定宽高、水平居中，紧随标签矩形底边（贴字）。</summary>
    static void PlaceSettleUnderline(Text label)
    {
        if (label == null) return;
        var line = label.transform.Find("Underline") as RectTransform;
        if (line == null) return;
        line.sizeDelta = UiSlices.Ds(SettleUnderlineW, SettleUnderlineH);
        line.anchoredPosition = new Vector2(0f, -UiSlices.D(SettleUnderlineOffY));
    }

    void WireSettleButtons(TideSettleHudView hud)
    {
        if (hud == null) return;
        BindSettle(hud.backButton, OnSettleBack);
        BindSettle(hud.confirmButton, OnSettleConfirm);
        BindSettle(hud.doubleButton, OnSettleDouble);
    }

    void BindSettle(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    void EnsureBubbleSprite()
    {
        if (_bubbleSprite != null) return;
        var tex = Resources.Load<Texture2D>(SleepBugAssets.BubbleSprite);
        if (tex != null)
            _bubbleSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }

    Text MakeHudText(Transform parent, string name, string text, int size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        // 字体规范：优先 Noto Sans SC（DepthHUD），仅兜底系统字体
        if (DepthHUD.UiFontBold != null)
        {
            t.font = DepthHUD.UiFontBold;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont != null
                ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = FontStyle.Bold;
        }
        t.fontSize = size;
        t.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        t.text = text;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>回主场景并自动打开「潮涌井」开始界面（结算离开/中途退出统一走这里）。</summary>
    void BackToLobby()
    {
        if (_openingLobby) return;
        _openingLobby = true;
        EnsureAudio()?.ExitTideBgm();
        EnsureAudio()?.RecoverAudioRuntime("back-lobby");
        // 回主场景时跳过「任意点击开上浮」启动页，并直接拉起潮涌井开始界面
        DeepSeaBootstrap.SkipCoverOnce = true;
        if (!Application.CanStreamedLevelBeLoaded("SleepBug_Main"))
        {
            Debug.LogWarning("Build Settings 里没有 SleepBug_Main。");
            _openingLobby = false;
            return;
        }
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLobbySceneLoaded;
        UnityEngine.SceneManagement.SceneManager.LoadScene("SleepBug_Main");
    }

    void OnLobbySceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLobbySceneLoaded;
        _openingLobby = false;
        TideCurtainPanel.Open();   // 直接回到小玩法开始界面
    }

    // ===== 退出确认（开放式：无卡片无框——结算界面同风格：隐藏局内 HUD + 全屏压暗 + 纯文字/下划线） =====
    void BuildExitConfirm(Transform canvas)
    {
        _exitRoot = new GameObject("ExitConfirm");
        _exitRoot.transform.SetParent(canvas, false);
        var rt = _exitRoot.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // 全屏暗化遮罩：raycastTarget 吞指针（模态只变暗不冻结）；无卡片，文案直接落在遮罩上
        var dim = new GameObject("Dim");
        dim.transform.SetParent(rt, false);
        var drt = dim.AddComponent<RectTransform>();
        drt.anchorMin = Vector2.zero;
        drt.anchorMax = Vector2.one;
        drt.offsetMin = Vector2.zero;
        drt.offsetMax = Vector2.zero;
        var dimImg = dim.AddComponent<Image>();
        dimImg.sprite = UiSlices.White();
        dimImg.color = UiSlices.ModalDim;
        dimImg.raycastTarget = true;
        UiSafeArea.StretchToScreen(drt);
        var dimBtn = dim.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.targetGraphic = dimImg;
        UiButtonPressSound.Attach(dimBtn, PressSoundKind.Ui);
        dimBtn.onClick.AddListener(OnExitCancel);

        // 标题：居中偏上（主信息 α0.92）
        var msg = MakeHudText(rt, "Msg", "现在退出？", 44);
        msg.alignment = TextAnchor.MiddleCenter;
        msg.color = new Color(0.91f, 0.957f, 1f, 0.92f);
        msg.rectTransform.anchorMin = msg.rectTransform.anchorMax = msg.rectTransform.pivot
            = new Vector2(0.5f, 0.5f);
        msg.rectTransform.anchoredPosition = new Vector2(0f, 96f);
        msg.rectTransform.sizeDelta = new Vector2(520f, 64f);

        // 副文案：次级信息 α0.6
        var sub = MakeHudText(rt, "Sub", "当前收获不会保全", 28);
        sub.color = new Color(0.72f, 0.86f, 0.94f, 0.6f);
        sub.alignment = TextAnchor.MiddleCenter;
        sub.rectTransform.anchorMin = sub.rectTransform.anchorMax = sub.rectTransform.pivot
            = new Vector2(0.5f, 0.5f);
        sub.rectTransform.anchoredPosition = new Vector2(0f, 36f);
        sub.rectTransform.sizeDelta = new Vector2(520f, 44f);

        // 确认/取消：纯文字 + 下方细线（非按钮样式），透明热区保证可点
        MakeExitTextBtn(rt, "Cancel", "取消", new Vector2(0.5f, 0.5f), new Vector2(-160f, -140f), OnExitCancel, false);
        MakeExitTextBtn(rt, "Confirm", "确定", new Vector2(0.5f, 0.5f), new Vector2(160f, -140f), OnExitConfirm, true);

        _exitRoot.SetActive(false);
    }

    /// <summary>开关局内 HUD（退出确认打开时隐藏、关闭时恢复，与结算界面的处理一致）。</summary>
    void SetPlayHudVisible(bool on)
    {
        if (_playHud != null && _playHud.gameObject != null)
            _playHud.gameObject.SetActive(on);
    }

    void MakeExitTextBtn(Transform parent, string name, string label, Vector2 anchor, Vector2 pos,
        UnityEngine.Events.UnityAction action, bool primary)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(200f, 72f);
        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.AddListener(action);

        var t = MakeHudText(go.transform, "T", label, 32);
        t.alignment = TextAnchor.MiddleCenter;
        t.color = primary
            ? new Color(0.91f, 0.957f, 1f, 0.95f)
            : new Color(0.72f, 0.86f, 0.94f, 0.88f);
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = new Vector2(0f, 10f);
        t.rectTransform.offsetMax = Vector2.zero;
        UiOpenStyle.AddOrnDepthUnderline(t.transform, 120f, 18f, 3f);
    }

    void OnBackClicked()
    {
        if (_leaving || _exitPaused) return;
        // 结算/三选一期间用各自按钮离场，不弹「中途退出」
        if (_settleRoot != null && _settleRoot.activeSelf) return;
        if (_picking) return;   // 摆放模式允许点退出，选中技能后入口仍可用
        EnsureAudio()?.Ui();
        SetExitPaused(true);
    }

    void OnExitCancel()
    {
        if (!_exitPaused) return;
        EnsureAudio()?.Ui();
        SetExitPaused(false);
    }

    void OnExitConfirm()
    {
        if (_leaving) return;
        _leaving = true;
        EnsureAudio()?.Ui();
        SetExitPaused(false);   // 关层；随后立即离场，不必恢复玩法
        // 中途退出：本局收获不保全 → 按入账路径原路扣回
        int gained = _score;
        if (gained > 0)
        {
            var ts = TrashSpawnerRef();
            if (ts != null) ts.TrySpend(gained);
            else
            {
                var save = SleepBugSave.Ensure();
                if (save != null && save.Data != null)
                    save.NotifyDroplets(Mathf.Max(0, save.Data.droplet - gained), true, 0);
            }
            _score = 0;
            RefreshSideHud();
        }
        BackToLobby();
    }

    /// <summary>打开/关闭退出确认：冻结整局画面（球停在半空、垃圾/合成补间停），仅确认层可交互。</summary>
    void SetExitPaused(bool on)
    {
        _exitPaused = on;
        if (_exitRoot != null) _exitRoot.SetActive(on);
        if (on)
        {
            SetPlayHudVisible(false);
            SetAimDashesVisible(false);
            // 确保确认层盖在最前（避免与结算等叠层时被挡住/看穿）
            if (_exitRoot != null) _exitRoot.transform.SetAsLastSibling();
        }
        else
        {
            bool settleOpen = _settleRoot != null && _settleRoot.activeSelf;
            if (!settleOpen)
            {
                SetPlayHudVisible(true);
                // 瞄准线由 Update 里下帧按状态恢复
            }
        }
    }

    void ResetRound(bool keepRound)
    {
        CancelInvoke(nameof(AutoReset));
        _flying = false;
        _aiming = false;
        _settling = false;
        _waitingAllTop = false;
        CancelJellyAim();
        ClearFlyers(keepPrimary: true);
        _cargoBanked = 0;
        if (_ballsQuota <= 0) { _ballsQuota = BallsPerRun; _ballsLeft = BallsPerRun; }
        if (!keepRound) _round = 0;
        if (_ball != null) _ball.gameObject.SetActive(true);
        PlaceBallReady();
        if (_aimLine != null) _aimLine.gameObject.SetActive(_ballsLeft > 0);
        UpdateAimLine();
        UpdateCargoLabels();
        if (_pegs == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            _pegs[i].Hit = false;
            _pegs[i].ExplosionCdGray = false;
            _pegs[i].ExplosionCdUntil = 0f;
            if (_pegs[i].Skill != PegSkill.Explosion)
            {
                if (_pegs[i].Mr != null)
                    _pegs[i].Mr.sharedMaterial = _pegs[i].Mat;
            }
            else
            {
                // 爆炸柱：清除 CD 灰色态并还原本体材质与技能模型彩色
                if (_pegs[i].Mr != null)
                    _pegs[i].Mr.sharedMaterial = _pegs[i].Mat != null ? _pegs[i].Mat : _cylMat;
                SetSkillExtraGray(i, false);
            }
        }
    }

    void PlaceBallReady()
    {
        if (_ball == null) return;
        _ball.localPosition = new Vector3(0f, BallReadyY, 0f);   // 下移给球数 HUD 让位；与地板钳制同高
        ResetBallMaterial();                               // 金球只属于当次飞行：新球就位还原普通蓝色
        ResetBallSquash();
        if (_cargoLabel != null)
        {
            _cargoLabel.gameObject.SetActive(false);
        }
    }

    /// <summary>把主球材质还原为普通蓝色 M_JellyGel（琥珀变金只作用于当次飞行）。</summary>
    void ResetBallMaterial()
    {
        if (_ball == null || _gel == null) return;
        var mr = _ball.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = _gel;
    }

    static void TintJellyBallMat(Material m, Color baseCol, Color midCol)
    {
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
        if (m.HasProperty("_MidColor")) m.SetColor("_MidColor", midCol);
        if (m.HasProperty("_TopColor")) m.SetColor("_TopColor", Color.Lerp(baseCol, Color.white, 0.45f));
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", midCol);
        if (m.HasProperty("_FresnelColor")) m.SetColor("_FresnelColor", Color.Lerp(baseCol, Color.white, 0.25f));
    }

    void PulseBallSquash(Vector2 impactNormal, float impactSpeed, float boost)
    {
        if (impactNormal.sqrMagnitude < 1e-6f) return;
        _squashDir = impactNormal.normalized;
        float amt = impactSpeed * SquashFromSpeed + Mathf.Abs(boost) * SquashFromBoost;
        amt = Mathf.Clamp(amt, 0.12f, SquashMax);
        // 叠一次更强的压扁，并给回弹初速（随后会短暂拉长）
        if (amt > _squash)
            _squash = amt;
        else
            _squash = Mathf.Min(SquashMax, _squash + amt * 0.45f);
        _squashVel = -amt * 6.5f;
    }

    void TickBallSquash(float dt)
    {
        if (_ball == null) return;
        if (_ballBaseScale < 1e-4f) _ballBaseScale = BallR * 2f;

        if (Mathf.Abs(_squash) > 0.0005f || Mathf.Abs(_squashVel) > 0.0005f)
        {
            _squashVel += (-SquashStiff * _squash - SquashDamp * _squashVel) * dt;
            _squash += _squashVel * dt;
            if (Mathf.Abs(_squash) < 0.002f && Mathf.Abs(_squashVel) < 0.05f)
            {
                _squash = 0f;
                _squashVel = 0f;
            }
            _squash = Mathf.Clamp(_squash, -SquashMax, SquashMax);
        }

        ApplyBallSquashScale();
    }

    void ApplyBallSquashScale()
    {
        if (_ball == null) return;
        float s = _squash;
        // s>0：沿撞击法线压扁；s<0：沿法线拉长（回弹）
        float along = Mathf.Clamp(1f - s, 0.52f, 1.55f);
        float perp = Mathf.Clamp(1f + s * 0.55f, 0.55f, 1.45f);

        if (Mathf.Abs(s) < 0.001f)
        {
            _ball.localRotation = Quaternion.identity;
            _ball.localScale = Vector3.one * _ballBaseScale;
            return;
        }

        // local Y = 撞击法线 → scale.y 沿力的方向变形
        var up = new Vector3(_squashDir.x, _squashDir.y, 0f);
        if (up.sqrMagnitude < 1e-6f) up = Vector3.up;
        _ball.localRotation = Quaternion.LookRotation(Vector3.forward, up);
        _ball.localScale = new Vector3(perp, along, perp) * _ballBaseScale;
    }

    void ResetBallSquash()
    {
        _squash = 0f;
        _squashVel = 0f;
        _squashDir = Vector2.up;
        if (_ball != null)
        {
            if (_ballBaseScale < 1e-4f) _ballBaseScale = BallR * 2f;
            _ball.localRotation = Quaternion.identity;
            _ball.localScale = Vector3.one * _ballBaseScale;
        }
    }

    void UpdateAimLine()
    {
        if (_ball == null || _aimDashes == null) return;
        bool show = !_flying && !_settling && _ballsLeft > 0
            && (_settleRoot == null || !_settleRoot.activeSelf);
        float rad = _aimDeg * Mathf.Deg2Rad;
        var dir = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
        var origin = _ball.localPosition + dir * 0.35f;
        var rot = Quaternion.LookRotation(Vector3.forward, dir);

        for (int i = 0; i < _aimDashes.Length; i++)
        {
            var d = _aimDashes[i];
            if (d == null) continue;
            d.gameObject.SetActive(show);
            if (!show) continue;
            // 虚线段：空一格画一格
            float dist = 0.28f + i * 0.38f;
            d.localPosition = origin + dir * dist;
            d.localRotation = rot;
            d.localScale = new Vector3(0.035f, 0.14f, 0.035f);
        }
        if (_aimLine != null)
            _aimLine.gameObject.SetActive(show);
    }


    void LateUpdate()
    {
        if (!Application.isPlaying || _exitPaused || !_flying || _settling || _timeUp) return;
        if (_flyers.Count == 0) return;

        float dt = Time.deltaTime;
        // 收集本帧要分裂的请求，避免遍历中改列表
        var pendingSplits = new List<Vector2>(2);
        var pendingSplitVels = new List<Vector2>(2);

        for (int fi = 0; fi < _flyers.Count; fi++)
        {
            var f = _flyers[fi];
            if (f == null || !f.Alive || f.T == null) continue;

            var p = f.T.localPosition;
            var v = new Vector3(f.Vel.x, f.Vel.y, 0f);

            // 浮力幅值：0.2 起、每秒 +1.2；方向：前段沿瞄准，再渐变到竖直向上（不拉偏出手方向）
            float age = Time.time - f.BornAt;
            float accel = BuoyancyAtAge(age);
            f.RiseAccel = accel;
            Vector2 launch = f.LaunchDir.sqrMagnitude > 1e-6f ? f.LaunchDir.normalized : Vector2.up;
            float blend = Mathf.Clamp01(age / Mathf.Max(0.05f, BuoyancyAimBlendSec));
            blend = blend * blend; // 前期更贴瞄准线
            Vector2 forceDir = Vector2.Lerp(launch, Vector2.up, blend).normalized;
            v.x += forceDir.x * accel * dt;
            v.y += forceDir.y * accel * dt;
            float softCap = f.RiseAccel * SoftCapMul + SoftCapAdd;
            if (v.y > softCap)
                v.y -= (v.y - softCap) * DragYExtra * dt;
            v.x *= Mathf.Exp(-DragX * dt);
            p += v * dt;

            float halfW = _boardW * 0.5f - BallR;
            if (p.x < -halfW)
            {
                p.x = -halfW;
                v.x = Mathf.Abs(v.x) * WallRestitution;
            }
            else if (p.x > halfW)
            {
                p.x = halfW;
                v.x = -Mathf.Abs(v.x) * WallRestitution;
            }

            float floorY = BallReadyY;
            if (p.y < floorY)
            {
                p.y = floorY;
                if (v.y < 0f) v.y = -v.y * 0.3f;
            }

            if (_pegs != null)
            {
                if (f.PegTouch == null || f.PegTouch.Length != _pegs.Length)
                    f.PegTouch = new bool[_pegs.Length];

                for (int i = 0; i < _pegs.Length; i++)
                {
                    var c = _pegs[i].Pos;
                    float min = BallR + _pegs[i].Radius;
                    var d = new Vector2(p.x - c.x, p.y - c.y);
                    float mag = d.magnitude;
                    if (mag >= min)
                    {
                        f.PegTouch[i] = false;
                        continue;
                    }

                    var n = mag < 1e-4f ? Vector2.up : d / mag;
                    p.x = c.x + n.x * min;
                    p.y = c.y + n.y * min;
                    float vn = Vector2.Dot(new Vector2(v.x, v.y), n);
                    if (vn < 0f)
                    {
                        float jitterDeg = Random.Range(-BounceAngleJitterDeg, BounceAngleJitterDeg);
                        float rad = jitterDeg * Mathf.Deg2Rad;
                        float cs = Mathf.Cos(rad);
                        float sn = Mathf.Sin(rad);
                        var nJ = new Vector2(n.x * cs - n.y * sn, n.x * sn + n.y * cs).normalized;

                        float vnJ = Vector2.Dot(new Vector2(v.x, v.y), nJ);
                        v.x -= (1f + BounceRestitution) * vnJ * nJ.x;
                        v.y -= (1f + BounceRestitution) * vnJ * nJ.y;

                        if (!f.PegTouch[i])
                        {
                            float boost = BounceBoost + Random.Range(-BounceBoostJitter, BounceBoostJitter);
                            var tangent = new Vector2(-nJ.y, nJ.x);
                            float side = Random.value < 0.5f ? -1f : 1f;
                            float kick = Random.Range(0.35f, 1f) * BounceTangentKick * side;
                            v.x += nJ.x * boost + tangent.x * kick;
                            v.y += nJ.y * boost + tangent.y * kick;
                            f.PegTouch[i] = true;
                            // 炸弹专属音在 ExplodePegsInRadius；分裂/琥珀撞点走 TidePegHit（sfx_bubble 随机音高）；
                            // 爆炸柱 CD 中不爆炸，也给普通撞击音反馈（技能未触发的"闷撞"）
                            if (_pegs[i].Skill != PegSkill.Explosion || Time.time < _pegs[i].ExplosionCdUntil)
                                EnsureAudio()?.TidePegHit(0.15f);
                            BurstHitSnow(new Vector3(p.x, p.y, 0f));
                            if (f.IsPrimary)
                                PulseBallSquash(nJ, Mathf.Abs(vnJ), boost);

                            // Point2：任意柱点首触即实时 +1（金球翻倍）
                            int gain = f.Golden ? f.DropPerHit : 1;
                            CreditDrops(gain);
                            SpawnHitFloat(p, gain, f.Golden);
                            DropIconAnim.NotifyCollect(flash: true);

                            ApplyPegSkill(f, i, new Vector2(p.x, p.y), new Vector2(v.x, v.y),
                                pendingSplits, pendingSplitVels);
                        }

                        if (!_pegs[i].Hit)
                        {
                            _pegs[i].Hit = true;
                            FlashPeg(i);
                        }
                    }
                }
            }

            CollectTrashAt(f, new Vector3(p.x, p.y, 0f));

            f.Vel = new Vector2(v.x, v.y);
            f.T.localPosition = new Vector3(p.x, p.y, 0f);

            if (p.y + BallR >= ScoreWallY - ScoreWallHalfH)
                RetireFlyer(f);
        }

        for (int s = 0; s < pendingSplits.Count; s++)
            TrySpawnSplitFlyer(pendingSplits[s], pendingSplitVels[s]);

        if (_waitingAllTop && AliveFlyerCount() == 0 && !HasPendingSuckFlies())
        {
            _waitingAllTop = false;
            _flying = false;
            _aiming = false;
            if (_aimLine != null) _aimLine.gameObject.SetActive(false);
            BeginSettle();
        }
    }

    void Launch()
    {
        if (_flying || _settling) return;
        if (_ballsLeft <= 0) return;
        if (_shotsUsed >= _ballsQuota || _shotsUsed >= BallsMax) return;
        _ballsLeft--;
        _shotsUsed++;
        _round = _shotsUsed;
        _cargoBanked = 0;
        _waitingAllTop = false;
        RefreshSideHud();
        RefreshVideoButtons();

        ClearFlyers(keepPrimary: true);
        if (_ball == null) return;
        _ball.gameObject.SetActive(true);
        PlaceBallReady();
        ResetBallSquash();

        float rad = _aimDeg * Mathf.Deg2Rad;
        var launchDir = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
        var flyer = new Flyer
        {
            T = _ball,
            Vel = launchDir * LaunchSpeed,
            RiseAccel = BuoyancyStart,
            BornAt = Time.time,
            LaunchDir = launchDir.normalized,
            Alive = true,
            IsPrimary = true,
            PegTouch = _pegs != null ? new bool[_pegs.Length] : null,
            Cargo = 0,
            CargoLabel = null
        };
        _flyers.Clear();
        _flyers.Add(flyer);
        _flying = true;
        if (!_runClockStarted)
        {
            _runClockStarted = true;
            _runTimeLeft = RunLimitSeconds;
            _clockShownSec = -1;
        }
        SetAimDashesVisible(false);
        UpdateCargoLabels();
        RefreshClockHud(false);
    }

    /// <summary>飞行年龄 → 浮力幅值：初值 0.2，每秒 +1.2。</summary>
    static float BuoyancyAtAge(float ageSec)
    {
        return BuoyancyStart + Mathf.Max(0f, ageSec) * BuoyancyPerSec;
    }

    void SetAimDashesVisible(bool show)
    {
        if (_aimDashes == null) return;
        for (int i = 0; i < _aimDashes.Length; i++)
            if (_aimDashes[i] != null) _aimDashes[i].gameObject.SetActive(show);
    }

    void AutoReset()
    {
        // 保留空实现，避免旧 Invoke 报错；结算走 FinishSettle
        ResetRound(keepRound: true);
    }

    static Material MakeColorMat(Color c)
    {
        var src = Resources.Load<Material>("Materials/M_ColorUnlit");
        Material m;
        if (src != null) m = new Material(src);
        else
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit")
                     ?? Shader.Find("Unlit/Color")
                     ?? Shader.Find("Sprites/Default");
            m = new Material(sh);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        m.color = c;
        return m;
    }

#if UNITY_EDITOR
    [ContextMenu("Rebuild Preview")]
    void RebuildInEditor()
    {
        _built = false;
        _builtVersion = -1;
        EnsureBuilt(true);
        EditorUtility.SetDirty(gameObject);
    }
#endif


    void ApplyPegSkill(Flyer f, int pegIndex, Vector2 pos, Vector2 vel,
        List<Vector2> pendingSplits, List<Vector2> pendingSplitVels)
    {
        var skill = _pegs[pegIndex].Skill;
        if (skill == PegSkill.None) return;

        if (skill == PegSkill.Split)
        {
            float chance = SplitChance();
            if (Random.value > chance) return;

            var n = (pos - _pegs[pegIndex].Pos).normalized;
            if (n.sqrMagnitude < 1e-6f) n = Vector2.up;
            var tangent = new Vector2(-n.y, n.x);

            // 长线成长维度之二：一次分裂产出 1→2→3 颗子球（Lv10 起 2 颗、Lv19 起 3 颗）
            int want = SplitChildCount();
            for (int k = 0; k < want; k++)
            {
                if (AliveFlyerCount() + pendingSplits.Count >= MaxFlyers) break;
                // 多颗时左右交替散布，避免重叠成一坨
                float side = (want == 1)
                    ? (Random.value < 0.5f ? -1f : 1f)
                    : (k % 2 == 0 ? -1f : 1f);
                float spread = BallR * (2.2f + 1.1f * (k / 2));
                var spawnPos = pos + tangent * (spread * side);
                var spawnVel = vel + n * 0.6f + tangent * (0.9f * side);
                pendingSplits.Add(spawnPos);
                pendingSplitVels.Add(spawnVel);
            }
            _pendingSplitGolden = (f != null && f.Golden);
            return;
        }

        if (skill == PegSkill.Drop)
        {
            // Point5：琥珀柱→变金球（不可叠加，只 1→金）；金球每击 +DropLevel，非金球每击 +1 已在首触发放。
            if (f != null && !f.Golden)
            {
                f.Golden = true;
                f.DropPerHit = DropLevel();
                RecolorFlyerGold(f);
            }
            // 撞技能音已在首触播 sfx_drop，此处不再叠
            return;
        }

        if (skill == PegSkill.Explosion)
        {
            // 爆炸技能 3s CD：CD 中撞击无效果（不爆炸、不变金、不飘字）
            if (Time.time < _pegs[pegIndex].ExplosionCdUntil) return;
            // 一碰即爆：周边柱 +N 飘字 + 轻度震屏 1s
            ExplodePegsInRadius(pegIndex, ExplosionRadius(TideSkillPanel.GetLevel("explosion")));
            StartExplosionCooldown(pegIndex);
            return;
        }
    }

    /// <summary>爆炸触发后进入 3s CD：柱子与技能模型变灰，期间撞击无效果。</summary>
    void StartExplosionCooldown(int i)
    {
        if (_pegs == null || i < 0 || i >= _pegs.Length) return;
        _pegs[i].ExplosionCdUntil = Time.time + ExplosionCdSeconds;
        _pegs[i].ExplosionCdGray = true;
        if (_explCdGray == null)
            _explCdGray = MakeColorMat(new Color(0.42f, 0.44f, 0.47f, 0.95f));
        if (_pegs[i].Mr != null)
            _pegs[i].Mr.sharedMaterial = _explCdGray;
        SetSkillExtraGray(i, true);
    }

    /// <summary>每帧检查爆炸 CD：时间到则恢复柱子与技能模型彩色。</summary>
    void TickExplosionCooldown()
    {
        if (_pegs == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (!_pegs[i].ExplosionCdGray) continue;
            if (_pegs[i].Skill != PegSkill.Explosion) { _pegs[i].ExplosionCdGray = false; continue; }
            if (Time.time < _pegs[i].ExplosionCdUntil) continue;
            _pegs[i].ExplosionCdGray = false;
            _pegs[i].ExplosionCdUntil = 0f;
            if (_pegs[i].Mr != null)
                _pegs[i].Mr.sharedMaterial = _pegs[i].Mat != null ? _pegs[i].Mat : _cylMat;
            SetSkillExtraGray(i, false);
        }
    }

    /// <summary>分裂触发概率：Lv1=30%，每级 +2.5%，Lv20=77.5%（长线成长维度之一）。</summary>
    static float SplitChance()
    {
        return TideSkillPanel.SplitChance01();
    }

    /// <summary>
    /// 一次分裂产出几颗子球：Lv1-9 = 1 颗，Lv10-18 = 2 颗，Lv19+ = 3 颗（长线成长维度之二）。
    /// 实际数量还受 MaxFlyers 软顶截断。
    /// </summary>
    static int SplitChildCount()
    {
        return TideSkillPanel.SplitChildren();
    }

    /// <summary>
    /// 爆炸命中每根圆柱给几滴：Lv1-7 = +1，Lv8-14 = +2，Lv15+ = +3（长线成长维度之三）。
    /// </summary>
    static int ExplosionPerPeg()
    {
        return TideSkillPanel.ExplodePerPeg();
    }

    /// <summary>
    /// 爆炸球触发所需击数：Lv1-8 = 3 下，Lv9-16 = 2 下，Lv17-20 = 1 下。
    /// 长线成长维度之一：后期「撞 1 下即炸」，配合半径扩大形成后期爽点。
    /// 数值单一来源是 <see cref="TideSkillPanel.ExplodeHits"/>，此处仅转调。
    /// ⚠️ 基线不可 > 3：单局只有 3 球、且同一颗球对同一柱只扣 1 次充能，>3 则新手永远打不出爆炸。
    /// </summary>
    static int ExplodeHitsForLevel()
    {
        return TideSkillPanel.ExplodeHits();
    }

    void BeginSuckTrashToBall(Flyer f)
    {
        if (f == null) return;
        for (int i = 0; i < _trash.Count; i++)
        {
            var tr = _trash[i];
            if (!tr.Alive || tr.T == null) continue;
            tr.Alive = false;
            tr.RespawnAt = Time.unscaledTime + Random.Range(2.2f, 4f);
            _trash[i] = tr;
            _suckFlies.Add(new SuckFly
            {
                T = tr.T,
                FromLocal = tr.T.localPosition,
                Target = f,
                T0 = Time.unscaledTime,
                Arrived = false
            });
        }
    }

    void DimSuckPeg(int pegIndex)
    {
        if (_pegs == null || pegIndex < 0 || pegIndex >= _pegs.Length) return;
        var dim = MakeColorMat(new Color(0.22f, 0.16f, 0.28f, 0.55f));
        _pegs[pegIndex].Mat = dim;
        if (_pegs[pegIndex].Mr != null)
            _pegs[pegIndex].Mr.sharedMaterial = dim;
        RefreshPegLabel(pegIndex);
    }


    void TrySpawnSplitFlyer(Vector2 localPos, Vector2 vel)
    {
        if (AliveFlyerCount() >= MaxFlyers || _root == null || _gel == null) return;
        var go = SleepBugPrims.Mesh("WaterBubbleSplit", SleepBugPrims.SphereMesh(), _gel);
        go.transform.SetParent(_root, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * (_ballBaseScale > 1e-4f ? _ballBaseScale : BallR * 2f);
        var flyer = new Flyer
        {
            T = go.transform,
            Vel = vel,
            RiseAccel = BuoyancyStart,
            BornAt = Time.time,
            LaunchDir = vel.sqrMagnitude > 1e-6f ? vel.normalized : Vector2.up,
            Alive = true,
            IsPrimary = false,
            PegTouch = _pegs != null ? new bool[_pegs.Length] : null,
            Cargo = 0,
            CargoLabel = null,
            Golden = _pendingSplitGolden,
            DropPerHit = _pendingSplitGolden ? DropLevel() : 0
        };
        if (flyer.Golden) RecolorFlyerGold(flyer);
        _flyers.Add(flyer);
        EnsureAudio()?.PlaySfx(SleepBugAssets.SfxPeg, 0.17f, 1.2f);
        UpdateCargoLabels();
    }


    void RetireFlyer(Flyer f)
    {
        if (f == null || !f.Alive) return;
        f.Alive = false;
        _cargoBanked += f.Cargo;
        f.Cargo = 0;
        if (f.CargoLabel != null && !f.IsPrimary)
        {
            if (Application.isPlaying) Destroy(f.CargoLabel.gameObject);
            else DestroyImmediate(f.CargoLabel.gameObject);
            f.CargoLabel = null;
        }
        else if (f.CargoLabel != null)
        {
            // 主球触顶后球体会隐藏；数字一并藏，下一发 PlaceBallReady 再亮
            f.CargoLabel.gameObject.SetActive(false);
        }

        if (f.T != null)
        {
            BurstHitSnow(f.T.localPosition);
            if (f.IsPrimary)
                f.T.gameObject.SetActive(false);
            else
            {
                if (Application.isPlaying) Destroy(f.T.gameObject);
                else DestroyImmediate(f.T.gameObject);
                f.T = null;
            }
        }
        _waitingAllTop = true;
        UpdateCargoLabels();
    }


    void CollectTrashAt(Flyer f, Vector3 ballLocal)
    {
        if (f == null) return;
        for (int i = 0; i < _trash.Count; i++)
        {
            var tr = _trash[i];
            if (!tr.Alive || tr.T == null) continue;
            float min = BallR + TrashR;
            if ((tr.Pos - new Vector2(ballLocal.x, ballLocal.y)).sqrMagnitude > min * min)
                continue;

            tr.Alive = false;
            tr.RespawnAt = Time.unscaledTime + Random.Range(1.2f, 2.8f);
            // 垃圾不再原地消失：本体飞到左上收集角按行横排停留，集齐 TrashPerSkill 合并成技能飞向挂点；
            // 原槽位由 TickTrash 在 RespawnAt 时重新生成新垃圾补充
            var collected = tr.T;
            tr.T = null;
            _trash[i] = tr;
            CollectToCorner(collected, tr.Kind);

            // Point2：吃到垃圾实时 +1（金球翻倍）
            CreditDrops(f.Golden ? f.DropPerHit : 1);
            BurstHitSnow(ballLocal);
            EnsureAudio()?.PlaySfx(SleepBugAssets.SfxScore, 0.42f);
            DropIconAnim.NotifyCollect(flash: true);
        }
    }


    void SpawnOneTrash(bool immediate)
    {
        if (_root == null) return;
        int kind = Random.Range(0, 3);
        Transform t;
        if (_trashPrefabs[kind] != null)
        {
            var go = Instantiate(_trashPrefabs[kind]);
            go.name = "TideTrash_" + kind;
            go.transform.SetParent(_root, false);
            go.transform.localScale = Vector3.one * Random.Range(0.35f, 0.5f);
            t = go.transform;
            foreach (var col in go.GetComponentsInChildren<Collider>())
                col.enabled = false;
        }
        else
        {
            Color c = kind == 0 ? new Color(0.85f, 0.35f, 0.28f, 0.95f)
                      : kind == 1 ? new Color(0.30f, 0.72f, 0.95f, 0.95f)
                      : new Color(0.96f, 0.84f, 0.30f, 0.95f);
            var mat = MakeColorMat(c);
            var go = SleepBugPrims.Mesh("TideTrash", SleepBugPrims.SphereMesh(), mat);
            go.transform.SetParent(_root, false);
            go.transform.localScale = Vector3.one * (TrashR * 2f);
            t = go.transform;
        }

        float half = _boardW * 0.5f - TrashR - 0.15f;
        var pos = new Vector2(Random.Range(-half, half), Random.Range(2.2f, ScoreWallY - 1.2f));
        t.localPosition = new Vector3(pos.x, pos.y, -0.05f);
        t.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-20f, 20f));

        _trash.Add(new Trash
        {
            T = t,
            Pos = pos,
            Vel = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.12f, 0.12f)),
            Alive = true,
            RespawnAt = immediate ? 0f : Time.unscaledTime + Random.Range(1.5f, 3f),
            Kind = (TrashKind)kind
        });
    }


    void LoadTrashPrefabs()
    {
        _trashPrefabs[0] = Resources.Load<GameObject>("Environment/Trash/PlasticBottle");
        _trashPrefabs[1] = Resources.Load<GameObject>("Environment/Trash/Can");
        _trashPrefabs[2] = Resources.Load<GameObject>("Environment/Trash/Bag");
    }


    void CreditOneDrop()
    {
        _score++;
        var trash = Object.FindObjectOfType<TrashSpawner>();
        if (trash != null)
            trash.AddDrops(1);
        else
        {
            var save = SleepBugSave.Ensure();
            if (save != null && save.Data != null)
                save.NotifyDroplets(save.Data.droplet + 1, true, 1);
        }
        EnsureAudio()?.Collect();
        RefreshSideHud();
    }


    void HideSettlePanel()
    {
        if (_flipCo != null)
        {
            StopCoroutine(_flipCo);
            _flipCo = null;
        }
        if (_settleHintCo != null)
        {
            StopCoroutine(_settleHintCo);
            _settleHintCo = null;
        }
        if (_settleScore != null) _settleScore.rectTransform.localScale = Vector3.one;
        _adPlaying = false;
        if (_settleRoot != null) _settleRoot.SetActive(false);
        SetPlayHudVisible(true);   // 结算关闭（继续玩/看广告双倍）恢复局内 HUD；离开场景则随场景销毁
    }

    void ShowSettlePanel()
    {
        if (_settleRoot == null) return;
        if (_flipCo != null)
        {
            StopCoroutine(_flipCo);
            _flipCo = null;
        }
        if (_settleHintCo != null)
        {
            StopCoroutine(_settleHintCo);
            _settleHintCo = null;
        }
        if (_settleHud != null && _settleHud.titleText != null)
            _settleHud.titleText.text = _timeUp ? "时间到" : "结算";
        _settleDoubled = false;
        _adPlaying = false;
        _settleBaseScore = _score;
        if (_settleScore != null)
            _settleScore.text = _settleBaseScore.ToString();
        if (_settleHud != null && _settleHud.doubleLabel != null)
        {
            _settleHud.doubleLabel.text = "看广告双倍";
            _settleHud.doubleLabel.color = new Color(0.91f, 0.957f, 1f, 0.95f);   // 复位正常白
        }
        if (_settleHud != null && _settleHud.adIcon != null)
        {
            _settleHud.adIcon.color = Color.white;
            _settleHud.adIcon.gameObject.SetActive(true);   // 上一局翻转后隐藏，进结算时恢复
        }
        if (_settleDoubleBtn != null)
            _settleDoubleBtn.interactable = _settleBaseScore > 0;
        _settleRoot.SetActive(true);
        SetAimDashesVisible(false);
        if (_ball != null) _ball.gameObject.SetActive(false);
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(false);
        SetPlayHudVisible(false);   // 同屏只留结算：藏局内水滴/球数，避免顶上再叠一个 58
        if (_exitRoot != null) _exitRoot.SetActive(false);
        _exitPaused = false;
        ApplySettleHudLayout(_settleHud);
        _settleRoot.transform.SetAsLastSibling();
        ClearFlyDrops();   // 进结算清掉残留飞滴
        RefreshVideoButtons();
        EnsureAudio()?.PlaySfx(SleepBugAssets.SfxComplete, 0.55f, 1f, 1);
    }

    void RefreshSideHud()
    {
        if (_scoreLabel != null)
            _scoreLabel.text = _score.ToString();
        if (_ballsLabel != null)
        {
            int left = Mathf.Max(0, _ballsLeft);
            int quota = Mathf.Max(BallsPerRun, _ballsQuota > 0 ? _ballsQuota : left);
            _ballsLabel.text = left + "/" + quota;
        }
    }

    void BeginNewRun()
    {
        _ballsQuota = BallsPerRun;
        _ballsLeft = BallsPerRun;
        _shotsUsed = 0;
        _videoBonusUsed = 0;
        _score = 0;
        _cargoBanked = 0;
        _round = 0;
        for (int i = 0; i < _trashKindCount.Length; i++) _trashKindCount[i] = 0;
        _pendingSplitGolden = false;
        _runClockStarted = false;
        _runTimeLeft = RunLimitSeconds;
        _timeUp = false;
        _clockShownSec = -1;
        RefreshSideHud();
        RefreshVideoButtons();
        RefreshClockHud(false);
    }

    void ClearFlyers(bool keepPrimary)
    {
        for (int i = _flyers.Count - 1; i >= 0; i--)
        {
            var f = _flyers[i];
            if (f == null) { _flyers.RemoveAt(i); continue; }
            if (keepPrimary && f.IsPrimary)
            {
                f.Alive = false;
                f.Vel = Vector2.zero;
                f.Cargo = 0;
                if (f.CargoLabel != null && f.CargoLabel != _cargoLabel)
                {
                    if (Application.isPlaying) Destroy(f.CargoLabel.gameObject);
                    else DestroyImmediate(f.CargoLabel.gameObject);
                    f.CargoLabel = null;
                }
                continue;
            }
            if (!f.IsPrimary && f.T != null)
            {
                if (Application.isPlaying) Destroy(f.T.gameObject);
                else DestroyImmediate(f.T.gameObject);
            }
            if (f.CargoLabel != null && f.CargoLabel != _cargoLabel)
            {
                if (Application.isPlaying) Destroy(f.CargoLabel.gameObject);
                else DestroyImmediate(f.CargoLabel.gameObject);
            }
            _flyers.RemoveAt(i);
        }
        if (!keepPrimary) _flyers.Clear();
    }

    void UpdateCargoLabels()
    {
        // Point2：球上不再显示数字；实时水滴直接入账，不依赖泡内计数标签。
        if (_cargoLabel != null)
            _cargoLabel.gameObject.SetActive(false);
        for (int i = 0; i < _flyers.Count; i++)
        {
            var f = _flyers[i];
            if (f != null && f.CargoLabel != null)
                f.CargoLabel.gameObject.SetActive(false);
        }
    }

    void RefreshVideoButtons()
    {
        bool can = _videoBonusUsed < VideoBonusMax && (_ballsQuota < BallsMax) && _ballsLeft > 0;
        bool settleOpen = _settleRoot != null && _settleRoot.activeSelf;
        if (_aimVideoBtn != null)
            _aimVideoBtn.SetActive(can && !settleOpen && !_flying && !_settling && !_picking && !_placing);
        if (_settleVideoBtn != null)
            _settleVideoBtn.SetActive(_videoBonusUsed < VideoBonusMax && settleOpen && _ballsLeft <= 0 && _ballsQuota < BallsMax);
    }

    bool CanGrantVideoBall()
    {
        return _videoBonusUsed < VideoBonusMax && _ballsQuota < BallsMax;
    }

    void OnAimVideoPlus()
    {
        if (!CanGrantVideoBall()) return;
        EnsureAudio()?.Ui();
        _videoBonusUsed++;
        _ballsQuota++;
        _ballsLeft++;
        RefreshSideHud();
        RefreshVideoButtons();
    }

    void OnSettleVideoPlus()
    {
        if (_timeUp) return;
        if (!CanGrantVideoBall()) return;
        EnsureAudio()?.Ui();
        _videoBonusUsed++;
        _ballsQuota++;
        _ballsLeft++;
        _clockShownSec = -1;
        if (_settleRoot != null) _settleRoot.SetActive(false);
        if (_ball != null) _ball.gameObject.SetActive(true);
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(false);
        ResetRound(keepRound: true);
        RefreshSideHud();
        RefreshVideoButtons();
        RefreshClockHud(false);
    }

    /// <summary>确定：关结算，回「潮涌井」开始界面（水滴已在局内入账，无飞入演出）。</summary>
    void OnSettleConfirm()
    {
        SettleLeave();
    }

    /// <summary>看广告双倍：看完才发放并播翻转；未看完恢复按钮、不发放、不翻转。</summary>
    void OnSettleDouble()
    {
        if (_leaving || _settleDoubled || _adPlaying || _settleBaseScore <= 0) return;
        if (SleepBugAd.Busy)
        {
            ShowSettleAdHint("广告加载中，请稍候…");
            return;
        }
        _adPlaying = true;
        EnsureAudio()?.Ui();
        if (_settleHintCo != null)
        {
            StopCoroutine(_settleHintCo);
            _settleHintCo = null;
        }
        if (_settleHud != null && _settleHud.doubleLabel != null)
            _settleHud.doubleLabel.text = "看广告双倍";
        if (_settleDoubleBtn != null) _settleDoubleBtn.interactable = false;
        if (_settleHud != null && _settleHud.confirmButton != null)
            _settleHud.confirmButton.interactable = false;   // 广告 / 翻转期间锁「确定」

        SleepBugAd.ShowRewarded("tide-double", ok =>
        {
            if (!ok)
            {
                _adPlaying = false;
                if (_settleDoubleBtn != null)
                    _settleDoubleBtn.interactable = !_settleDoubled && _settleBaseScore > 0;
                if (_settleHud != null && _settleHud.confirmButton != null)
                    _settleHud.confirmButton.interactable = true;
                Debug.Log("[TideSettle] 广告未看完，取消双倍");
                ShowSettleAdHint("广告未看完，请稍后再试");
                return;
            }

            if (_leaving || _settleDoubled) return;

            GrantSettleBonus(_settleBaseScore);
            _settleDoubled = true;
            _score = _settleBaseScore * 2;
            if (_settleHud != null && _settleHud.doubleLabel != null)
            {
                _settleHud.doubleLabel.text = "已双倍";
                // 这一档已用过：按钮文字转次级灰
                _settleHud.doubleLabel.color = new Color(0.62f, 0.68f, 0.72f, 0.85f);
            }
            RefreshSideHud();
            _flipCo = StartCoroutine(CoFlipSettleScore(_settleBaseScore, _score, 0.55f));
        });
    }

    /// <summary>结算按钮上的短提示：复用双倍按钮文字短暂展示，随后恢复，不新增 UI 节点。</summary>
    void ShowSettleAdHint(string msg)
    {
        if (_settleHud == null || _settleHud.doubleLabel == null) return;
        if (_settleHintCo != null) StopCoroutine(_settleHintCo);
        _settleHintCo = StartCoroutine(CoSettleAdHint(msg));
    }

    System.Collections.IEnumerator CoSettleAdHint(string msg)
    {
        var label = _settleHud != null ? _settleHud.doubleLabel : null;
        if (label == null)
        {
            _settleHintCo = null;
            yield break;
        }
        label.text = msg;
        yield return new WaitForSecondsRealtime(1.8f);
        if (_settleHud != null && _settleHud.doubleLabel == label && !_settleDoubled && _settleBaseScore > 0)
            label.text = "看广告双倍";
        _settleHintCo = null;
    }

    System.Collections.IEnumerator CoFlipSettleScore(int from, int to, float dur)
    {
        if (_settleScore == null)
        {
            if (_settleHud != null && _settleHud.confirmButton != null)
                _settleHud.confirmButton.interactable = true;
            if (_settleHud != null && _settleHud.adIcon != null)
                _settleHud.adIcon.gameObject.SetActive(false);
            _adPlaying = false;
            yield break;
        }
        var rt = _settleScore.rectTransform;
        var baseCol = _settleScore.color;
        float half = Mathf.Max(0.08f, dur * 0.5f);
        _settleScore.text = from.ToString();

        // 前半：数字不动，纵向压扁到 0.04
        float t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / half);
            rt.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.04f, u), 1f);
            yield return null;
        }

        // 中点：换成双倍值 + 亮一下
        _settleScore.text = to.ToString();
        _settleScore.color = Color.white;

        // 后半：弹回 1，末段轻微过冲 1.06 → 1
        t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / half);
            float sy = u < 0.7f ? Mathf.Lerp(0.04f, 1f, u / 0.7f) : Mathf.Lerp(1f, 1.06f, (u - 0.7f) / 0.3f);
            rt.localScale = new Vector3(1f, sy, 1f);
            _settleScore.color = Color.Lerp(Color.white, baseCol, u);
            yield return null;
        }

        rt.localScale = Vector3.one;
        _settleScore.text = to.ToString();
        _settleScore.color = baseCol;
        if (_settleHud != null && _settleHud.confirmButton != null)
            _settleHud.confirmButton.interactable = true;
        // 翻转结束：广告图标直接消失（不是降 alpha），下次 ShowSettlePanel 恢复
        if (_settleHud != null && _settleHud.adIcon != null)
            _settleHud.adIcon.gameObject.SetActive(false);
        _flipCo = null;
        _adPlaying = false;
    }

    void GrantSettleBonus(int n)
    {
        if (n <= 0) return;
        var trash = Object.FindObjectOfType<TrashSpawner>();
        if (trash != null)
        {
            trash.AddDrops(n);
            RankBridge.Ensure().RecordDropGain(n, "tide-settle-bonus");
        }
        else
        {
            var save = SleepBugSave.Ensure();
            if (save != null && save.Data != null)
            {
                save.NotifyDroplets(save.Data.droplet + n, true, n);
                RankBridge.Ensure().RecordDropGain(n, "tide-settle-bonus");
            }
        }
        DropIconAnim.NotifyCollect(flash: true);
    }

    void OnSettleReplay()
    {
        EnsureAudio()?.Ui();
        RecordTideBestOnSettle();
        if (_settleRoot != null) _settleRoot.SetActive(false);
        EnsureAudio()?.EnterTideBgm(); // 同场景再开一局也重建 SFX
        BeginNewRun();
        if (_ball != null) _ball.gameObject.SetActive(true);
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(false);
        ResetRound(keepRound: false);
        ClearAllSkillPegs();
        if (!_boardFromPrefab) SpawnInitialSkillPegs();   // 仅回退路径按行列索引补开局技能柱；Prefab 路径已由 ClearAll 恢复到 BaseSkill
        SpawnInitialTrash();
        RefreshSideHud();
        UpdateCargoLabels();
        RefreshVideoButtons();
    }

    void OnSettleBack()
    {
        SettleLeave();
    }

    /// <summary>
    /// 最终结算完成（确认/返回/再玩一局）时上报本局单局最佳水滴。
    /// 此时 _score 已是本局最终实际入账总分（含广告翻倍）；中途退出、看视频加球继续均不记录。
    /// </summary>
    void RecordTideBestOnSettle()
    {
        int score = Mathf.Max(0, _score);
        if (score > 0) RankBridge.I?.RecordTideBest(score);
    }

    /// <summary>结算离场：直接回门帘开始界面（已去掉水滴飞入演出）。</summary>
    void SettleLeave()
    {
        if (_leaving) return;
        _leaving = true;
        RecordTideBestOnSettle();
        if (_settleDoubleBtn != null) _settleDoubleBtn.interactable = false;
        ClearFlyDrops();
        HideSettlePanel();
        BackToLobby();
    }

    void ClearFlyDrops()
    {
        for (int i = 0; i < _flyDrops.Count; i++)
        {
            if (_flyDrops[i].Rt == null) continue;
            if (Application.isPlaying) Destroy(_flyDrops[i].Rt.gameObject);
            else DestroyImmediate(_flyDrops[i].Rt.gameObject);
        }
        _flyDrops.Clear();
    }

    static Vector3 PointerScreen()
    {
        if (Input.touchCount > 0) return Input.GetTouch(0).position;
        return Input.mousePosition;
    }

    bool IsOverBlockingUi(Vector3 screenPos)
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return false;
        var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = screenPos };
        var results = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(ped, results);
        for (int i = 0; i < results.Count; i++)
        {
            var go = results[i].gameObject;
            if (go == null) continue;
            string n = go.name;
            if (n == "BackMain" || n == "SettlePanel" || n == "TideSettleHud" || n == "TidePlayHud"
                || n == "Replay" || n == "Back" || n == "Confirm" || n == "Double"
                || n == "AimVideo" || n == "SettleVideo" || n == "PickPanel" || n == "TidePickHud"
                || n == "ExitConfirm" || n == "ExitCard" || n == "Dim"
                || n.StartsWith("Pick_") || n == "PlaceCancel")
                return true;
        }
        return false;
    }

    void AimFromScreen(Vector3 screen)
    {
        var cam = Camera.main;
        if (cam == null || _ball == null) return;
        var plane = new Plane(Vector3.forward, _ball.position);
        var ray = cam.ScreenPointToRay(screen);
        if (!plane.Raycast(ray, out float dist)) return;
        var hit = ray.GetPoint(dist);
        var dir = hit - _ball.position;
        if (dir.sqrMagnitude < 0.0001f) return;
        float fromX = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        fromX = Mathf.Clamp(fromX, AimMinDegFromX, AimMaxDegFromX);
        _aimDeg = AimFromXToDeg(fromX);
    }

    static float AimDegToFromX(float aimDeg) => 90f - aimDeg;
    static float AimFromXToDeg(float fromX) => 90f - fromX;

    bool HasPendingSuckFlies()
    {
        for (int i = 0; i < _suckFlies.Count; i++)
            if (!_suckFlies[i].Arrived) return true;
        return false;
    }

    int AliveFlyerCount()
    {
        int n = 0;
        for (int i = 0; i < _flyers.Count; i++)
            if (_flyers[i] != null && _flyers[i].Alive) n++;
        return n;
    }

    int TotalCargo()
    {
        int n = _cargoBanked;
        for (int i = 0; i < _flyers.Count; i++)
            if (_flyers[i] != null && _flyers[i].Alive) n += _flyers[i].Cargo;
        return n;
    }

    void SpawnInitialTrash()
    {
        for (int i = 0; i < _trash.Count; i++)
        {
            if (_trash[i].T == null) continue;
            if (Application.isPlaying) Destroy(_trash[i].T.gameObject);
            else DestroyImmediate(_trash[i].T.gameObject);
        }
        _trash.Clear();
        _suckFlies.Clear();
        ClearCornerTrash();   // 收集角停留件与在飞补间一并清掉（重开局不残留）
        int n = Mathf.Clamp(MaxTrash, 2, 5);
        for (int i = 0; i < n; i++)
            SpawnOneTrash(true);
    }

    void TickTrash()
    {
        float dt = Time.deltaTime;
        float half = _boardW * 0.5f - TrashR - 0.12f;
        for (int i = _trash.Count - 1; i >= 0; i--)
        {
            var tr = _trash[i];
            if (!tr.Alive)
            {
                // 被收进收集角的原件（T 已置空）不复活；到点直接生成新垃圾补位
                if (tr.RespawnAt > 0f && Time.unscaledTime >= tr.RespawnAt)
                {
                    _trash.RemoveAt(i);
                    SpawnOneTrash(false);
                }
                continue;
            }
            if (tr.T == null) { _trash.RemoveAt(i); continue; }
            var p = tr.Pos + tr.Vel * dt;
            if (p.x < -half) { p.x = -half; tr.Vel.x = Mathf.Abs(tr.Vel.x); }
            else if (p.x > half) { p.x = half; tr.Vel.x = -Mathf.Abs(tr.Vel.x); }
            if (p.y < 1.8f) { p.y = 1.8f; tr.Vel.y = Mathf.Abs(tr.Vel.y); }
            else if (p.y > ScoreWallY - 1.0f) { p.y = ScoreWallY - 1.0f; tr.Vel.y = -Mathf.Abs(tr.Vel.y); }
            tr.Pos = p;
            tr.T.localPosition = new Vector3(p.x, p.y, -0.05f);
            _trash[i] = tr;
        }
    }

    void TickSuckFlies()
    {
        if (_suckFlies.Count == 0) return;
        for (int i = _suckFlies.Count - 1; i >= 0; i--)
        {
            var s = _suckFlies[i];
            if (s.Arrived || s.T == null)
            {
                _suckFlies.RemoveAt(i);
                continue;
            }
            Vector3 target = s.FromLocal;
            if (s.Target != null && s.Target.T != null)
                target = s.Target.T.localPosition;
            float t = Mathf.Clamp01((Time.unscaledTime - s.T0) / SuckFlyDur);
            if (t >= 1f)
            {
                if (s.Target != null && s.Target.Alive) s.Target.Cargo++;
                else _cargoBanked++;
                s.T.gameObject.SetActive(false);
                _suckFlies.RemoveAt(i);
                UpdateCargoLabels();
                continue;
            }
            float u = 1f - (1f - t) * (1f - t);
            s.T.localPosition = Vector3.Lerp(s.FromLocal, target, u);
            _suckFlies[i] = s;
        }
    }

    void TickFlyDrops()
    {
        if (_flyDrops.Count == 0) return;
        for (int i = _flyDrops.Count - 1; i >= 0; i--)
        {
            var f = _flyDrops[i];
            if (f.Rt == null)
            {
                _flyDrops.RemoveAt(i);
                continue;
            }
            if (Time.unscaledTime < f.T0) continue;
            float t = (Time.unscaledTime - f.T0) / FlyDropDur;
            if (!f.Flashed && t >= FlyDropFlashAt)
            {
                f.Flashed = true;
                DropIconAnim.NotifyCollect(flash: true);
            }
            if (t >= 1f)
            {
                if (!f.Credited) CreditOneDrop();
                if (Application.isPlaying) Destroy(f.Rt.gameObject);
                else DestroyImmediate(f.Rt.gameObject);
                _flyDrops.RemoveAt(i);
                continue;
            }
            float u = 1f - (1f - t) * (1f - t);
            var p = Vector2.Lerp(f.From, f.To, u);
            p.y += Mathf.Sin(t * Mathf.PI) * 80f;
            f.Rt.anchoredPosition = p;
            f.Rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.55f, u);
            _flyDrops[i] = f;
        }
    }

    void FinishSettle()
    {
        _settling = false;
        if (_timeUp)
        {
            ShowSettlePanel();
            return;
        }
        if (_ballsLeft > 0)
            ShowPickPanel();
        else
            ShowSettlePanel();
    }

    void TickRunClock()
    {
        if (!_runClockStarted || _timeUp) { RefreshClockHud(false); return; }
        bool settleOpen = _settleRoot != null && _settleRoot.activeSelf;
        if (_picking || _placing || _settling || settleOpen || _exitPaused || _leaving)
        {
            RefreshClockHud(false);
            return;
        }

        _runTimeLeft -= Time.deltaTime;
        if (_runTimeLeft <= 0f)
        {
            _runTimeLeft = 0f;
            ForceRunTimeUp();
        }
        RefreshClockHud(true);
    }

    void ForceRunTimeUp()
    {
        if (_timeUp) return;
        _timeUp = true;
        for (int i = 0; i < _flyers.Count; i++)
        {
            var f = _flyers[i];
            if (f != null && f.Alive) RetireFlyer(f);
        }
        ClearFlyers(keepPrimary: true);
        _flying = false;
        _aiming = false;
        _waitingAllTop = false;
        _ballsLeft = 0;
        if (_aimLine != null) _aimLine.gameObject.SetActive(false);
        RefreshSideHud();
        RefreshVideoButtons();
        BeginCameraShake(0.18f, 0.02f);
        BeginSettle();
    }

    void RefreshClockHud(bool ticking)
    {
        if (_clockLabel == null && _clockFill == null && _clockRoot == null) return;
        float left = Mathf.Max(0f, _runTimeLeft);
        int showSec = left <= 0f ? 0 : Mathf.CeilToInt(left);
        if (showSec != _clockShownSec)
        {
            _clockShownSec = showSec;
            if (_clockLabel != null)
            {
                int m = showSec / 60;
                int s = showSec % 60;
                _clockLabel.text = "(" + m + ":" + s.ToString("00") + ")";
                if (left <= ClockDangerAt)
                    _clockLabel.color = new Color(1f, 0.42f, 0.42f, 1f);
                else if (left <= ClockWarnAt)
                    _clockLabel.color = new Color(0.96f, 0.72f, 0.29f, 1f);
                else
                    _clockLabel.color = new Color(0.72f, 0.90f, 0.95f, 1f);
            }
        }

        if (Time.unscaledTime - _clockFillAt >= 0.1f || !ticking || _clockFillAt <= 0f)
        {
            _clockFillAt = Time.unscaledTime;
            if (_clockFill != null)
                _clockFill.fillAmount = Mathf.Clamp01(left / RunLimitSeconds);
        }

        if (_clockRoot != null)
        {
            if (left > 0f && left <= ClockDangerAt)
            {
                float pulse = 1f + 0.04f * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f));
                _clockRoot.localScale = new Vector3(pulse, pulse, 1f);
            }
            else
                _clockRoot.localScale = Vector3.one;
        }
    }

    // ===== Point2/5：实时水滴入账与金球/爆炸辅助 =====
    TrashSpawner _trashSpawner;
    TrashSpawner TrashSpawnerRef()
    {
        if (_trashSpawner == null) _trashSpawner = Object.FindObjectOfType<TrashSpawner>();
        return _trashSpawner;
    }

    /// <summary>实时发放 n 滴水滴：入账到 HUD 分数并写入存档（不弹飞行动画/音效，由调用方按需补）。</summary>
    void CreditDrops(int n)
    {
        if (n <= 0) return;
        _score += n;
        RefreshSideHud();
        var ts = TrashSpawnerRef();
        if (ts != null) ts.AddDrops(n);
        else
        {
            var save = SleepBugSave.Ensure();
            if (save != null && save.Data != null)
                save.NotifyDroplets(save.Data.droplet + n, true, n);
        }
    }

    /// <summary>
    /// 金球每击水滴数：Lv1=+2，每 2 级 +1，Lv20=+11。
    /// （刻意从「每级 +1 / Lv20=+21」收敛为「每 2 级 +1」，避免单系收益碾压另外两系。）
    /// </summary>
    static int DropLevel()
    {
        return TideSkillPanel.DropPerHit();
    }

    // ===== 命中柱子飘字：+1 白字黑描边 / 金球 +N 金字黑描边，上飘渐隐 =====
    class HitFloat { public Text T; public float Age; }
    readonly List<HitFloat> _hitFloats = new List<HitFloat>();

    void SpawnHitFloat(Vector2 worldPos, int gain, bool golden, bool playSfx = true)
    {
        if (gain <= 0) return;
        if (_canvasRt == null) return;
        if (Camera.main == null) return;

        // 与 PegLabel 同一套换算（WorldToScreenPoint + Overlay 下 cam=null）
        var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, new Vector3(worldPos.x, worldPos.y, 0f));

        // 挂到局内 HUD 下（Prefab 可见层），避免直接挂 Canvas 根时偶发不进批
        RectTransform parentRt = _canvasRt;
        if (_playHud != null)
        {
            var pr = _playHud.transform as RectTransform;
            if (pr != null) parentRt = pr;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, sp, null, out var local))
            return;

        var t = MakeHudText(parentRt, "HitFloat", "+" + gain, 72); // 原 48，放大 50%
        t.fontStyle = FontStyle.Bold; // 覆盖 MakeHudText 的 Normal，飘字统一加粗
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.color = golden ? new Color(1f, 0.84f, 0.30f, 1f) : new Color(1f, 1f, 1f, 1f);
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(180f, 96f);
        rt.anchoredPosition = local;
        rt.SetAsLastSibling();

        // 四周黑描边（Outline）+ 黑色投影兜底（Shadow）：深色海底背景上保证可读性
        var ol = t.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.92f);
        ol.effectDistance = UiSlices.Ds(2f, -2f);

        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.92f);
        sh.effectDistance = new Vector2(2f, -2f);

        // 强制重新注册进 Canvas 批（修 absoluteDepth=-1 不渲染）
        t.enabled = false;
        t.enabled = true;
        Canvas.ForceUpdateCanvases();

        _hitFloats.Add(new HitFloat { T = t, Age = 0f });
        // 爆炸批量飘字不要每条都播：否则微信 WebAudio 一帧叠太多会整轨哑火
        if (playSfx)
            EnsureAudio()?.PlaySfx(SleepBugAssets.SfxScore, 0.42f);
    }

    void TickHitFloats()
    {
        if (_hitFloats.Count == 0) return;
        const float Life = 0.7f, RisePx = 70f;
        for (int k = _hitFloats.Count - 1; k >= 0; k--)
        {
            var hf = _hitFloats[k];
            if (hf.T == null) { _hitFloats.RemoveAt(k); continue; }
            hf.Age += Time.deltaTime;
            float u = hf.Age / Life;
            if (u >= 1f)
            {
                Destroy(hf.T.gameObject);
                _hitFloats.RemoveAt(k);
                continue;
            }
            hf.T.rectTransform.anchoredPosition += new Vector2(0f, RisePx * Time.deltaTime / Life);
            var c = hf.T.color;
            c.a = 1f - u * u;
            hf.T.color = c;
        }
    }

    Material _goldMat;
    Material GoldMat()
    {
        if (_goldMat == null)
        {
            var src = _gel != null ? _gel : SleepBugShaders.JellyGel();
            if (src == null)
            {
                var gelSrc = Resources.Load<Material>("Materials/M_JellyGel");
                if (gelSrc != null) src = new Material(gelSrc);
            }
            if (src != null)
            {
                _goldMat = new Material(src);
                TintJellyBallMat(_goldMat,
                    new Color(1f, 0.84f, 0.28f, 1f),
                    new Color(1f, 0.72f, 0.18f, 1f));
            }
            else
                _goldMat = MakeColorMat(new Color(1f, 0.84f, 0.30f, 0.96f));
        }
        return _goldMat;
    }
    void RecolorFlyerGold(Flyer f)
    {
        if (f == null || f.T == null) return;
        var mr = f.T.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = GoldMat();
    }

    // ===== 左上收集角：收集的垃圾飞到角上按行停留，集齐 TrashPerSkill 合并成技能 → 飞向挂点柱 =====
    class CornerItem { public Transform T; public TrashKind Kind; public bool Flying; }
    class PosTween
    {
        public Transform T;
        public Vector3 From, To;
        public Vector3 ScaleFrom = Vector3.one, ScaleTo = Vector3.one;
        public float T0, Dur, Arc;   // Arc：抛物弧高（仅 Y 附加 sin 弧）
        public System.Action Done;
    }
    readonly List<CornerItem> _cornerItems = new List<CornerItem>(9);
    readonly List<PosTween> _tweens = new List<PosTween>(16);
    readonly Material[] _cornerGlowMats = new Material[3];   // 收集角光点：按垃圾种类缓存的发光果冻材质

    // 收集角槽位（板局部坐标）：左上 · 每种垃圾一行 · 同类横向排 TrashPerSkill 格（3×3）
    Vector3 CornerSlotLocal(TrashKind kind, int slot)
    {
        // marginX 略偏右，避免刘海/屏边裁切；同类沿 X 横排，不同类分 Y 行
        // 2026-12-07：topPad 0.25→0，整组光点上移到得分墙线，仍保留球半径余量不裁切
        const float marginX = 0.42f, topPad = 0f, rowGap = 0.45f, colGap = 0.38f;
        float x = -_boardW * 0.5f + marginX + slot * colGap;
        float y = ScoreWallY - topPad - (int)kind * rowGap;
        return new Vector3(x, y, -0.05f);
    }

    /// <summary>收集角光点颜色：与 SkillTint()/技能柱颜色严格对齐。</summary>
    static Color CornerTint(TrashKind kind)
    {
        switch (kind)
        {
            case TrashKind.Split: return new Color(0.35f, 0.92f, 0.78f, 1f);   // 青绿=分裂
            case TrashKind.Drop:  return new Color(1f, 0.78f, 0.28f, 1f);      // 琥珀=水滴
            default:              return new Color(0.72f, 0.45f, 0.95f, 1f);    // 紫=爆炸
        }
    }

    /// <summary>
    /// 收集角光点材质：M_JellyGel 果冻着色器 + 技能色染色，并加强自发光 / 菲涅尔，呈带光效的果冻圆球。
    /// 每种垃圾只克隆一次并缓存，形状随补间缩放自然呼吸；缺材质时回退纯色。
    /// </summary>
    Material CornerGlowMat(TrashKind kind)
    {
        int k = (int)kind;
        if (k < 0 || k >= _cornerGlowMats.Length) return MakeColorMat(CornerTint(kind));
        if (_cornerGlowMats[k] != null) return _cornerGlowMats[k];

        var c = CornerTint(kind);
        var m = SleepBugShaders.JellyGel();
        if (m == null) return MakeColorMat(c);

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(c, Color.white, 0.2f));
        if (m.HasProperty("_MidColor")) m.SetColor("_MidColor", c);
        if (m.HasProperty("_TopColor")) m.SetColor("_TopColor", Color.Lerp(c, Color.white, 0.55f));
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
        if (m.HasProperty("_BaseIntensity")) m.SetFloat("_BaseIntensity", 2.4f);
        if (m.HasProperty("_FresnelColor")) m.SetColor("_FresnelColor", Color.Lerp(c, Color.white, 0.35f));
        if (m.HasProperty("_FresnelIntensity")) m.SetFloat("_FresnelIntensity", 3.2f);
        if (m.HasProperty("_RimTint")) m.SetColor("_RimTint", Color.Lerp(c, Color.white, 0.2f));
        if (m.HasProperty("_Alpha")) m.SetFloat("_Alpha", 0.9f);
        m.renderQueue = 3000;
        _cornerGlowMats[k] = m;
        return m;
    }

    /// <summary>收集的垃圾在起始位置替换为技能色圆球光点，飞到左上收集角对应行槽位停留。</summary>
    void CollectToCorner(Transform t, TrashKind kind)
    {
        if (t == null || _root == null) { if (t != null) Destroy(t.gameObject); return; }
        int k = (int)kind;
        if (k < 0 || k >= _trashKindCount.Length) { Destroy(t.gameObject); return; }
        int slot = Mathf.Clamp(_trashKindCount[k], 0, TrashPerSkill - 1);
        _trashKindCount[k]++;

        // 原垃圾模型不入收集角：起始位置直接换成技能色圆球光点，本体立即销毁
        var from = t.localPosition;
        var glow = SleepBugPrims.Mesh("CornerGlow_" + kind + "_" + slot,
            SleepBugPrims.SphereMesh(), CornerGlowMat(kind));
        glow.transform.SetParent(_root, false);
        var s0 = Vector3.one * 0.22f;   // 光点直径（槽位间距 colGap=0.52，不重叠）
        var s1 = Vector3.one * 0.18f;   // 停靠时略缩小一档，角上更精致
        glow.transform.localPosition = from;
        glow.transform.localScale = s0;
        if (Application.isPlaying) Destroy(t.gameObject);
        else DestroyImmediate(t.gameObject);

        var item = new CornerItem { T = glow.transform, Kind = kind, Flying = true };
        _cornerItems.Add(item);
        var to = CornerSlotLocal(kind, slot);
        Animate(glow.transform, from, to, 0.45f, 0.5f, s0, s1, () =>
        {
            item.Flying = false;
            OnCornerTrashLanded(kind);
        });
    }

    /// <summary>同类第 TrashPerSkill 个落位后（且同类的都在场）触发合并。</summary>
    void OnCornerTrashLanded(TrashKind kind)
    {
        int k = (int)kind;
        if (_trashKindCount[k] < TrashPerSkill) return;
        for (int i = 0; i < _cornerItems.Count; i++)
            if (_cornerItems[i].Kind == kind && _cornerItems[i].Flying) return;   // 还有在途，等最后一件落地
        BeginMerge(kind);
    }

    /// <summary>合并演出：同类 3 件飞向该行中间槽缩小消失 → 冒出技能 → 抛物线飞向空白挂点柱。</summary>
    void BeginMerge(TrashKind kind)
    {
        int k = (int)kind;
        _trashKindCount[k] = 0;
        var skill = TrashKindToSkill(kind);
        int pegIdx = PickSynthPegIndex();
        // 该行中间格（slot=1）作为汇聚点
        var center = CornerSlotLocal(kind, 1);
        EnsureSkillModels();
        var modelSrc = SkillModelFor(skill);

        var parts = new List<Transform>(TrashPerSkill);
        for (int i = _cornerItems.Count - 1; i >= 0; i--)
            if (_cornerItems[i].Kind == kind) { parts.Add(_cornerItems[i].T); _cornerItems.RemoveAt(i); }

        if (parts.Count == 0) { SpawnMergedSkill(center, skill, modelSrc, pegIdx); return; }
        int arrived = 0, total = parts.Count;
        for (int j = 0; j < parts.Count; j++)
        {
            var t = parts[j];
            if (t == null) { arrived++; continue; }
            var s0 = t.localScale;
            Animate(t, t.localPosition, center, 0.30f, 0.18f, s0, s0 * 0.4f, () =>
            {
                if (t != null) Destroy(t.gameObject);
                arrived++;
                if (arrived >= total) SpawnMergedSkill(center, skill, modelSrc, pegIdx);
            });
        }
    }

    /// <summary>合并点冒出技能模型 → 抛物线飞向挂点柱 → 落位（ApplySkillToPeg 重建柱上模型/音效）。</summary>
    void SpawnMergedSkill(Vector3 from, PegSkill skill, GameObject modelSrc, int pegIdx)
    {
        if (_root == null || _pegs == null || pegIdx < 0 || pegIdx >= _pegs.Length) return;
        Transform fly;
        float targetScale = 1f;
        if (modelSrc != null)
        {
            var go = Instantiate(modelSrc, _root);
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                targetScale = SkillModelDiameter / Mathf.Max(b.size.x, b.size.y, b.size.z, 1e-4f);
            }
            go.transform.localPosition = from;
            go.transform.localScale = Vector3.one * targetScale;
            fly = go.transform;
        }
        else
        {
            // 兜底：加载不到模型时用发光小球占位，绝不报错
            var go = SleepBugPrims.Mesh("MergeSkill", SleepBugPrims.SphereMesh(), MakeColorMat(SkillTint(skill)));
            go.transform.SetParent(_root, false);
            go.transform.localPosition = from;
            targetScale = 0.30f;
            go.transform.localScale = Vector3.one * targetScale;
            fly = go.transform;
        }

        var to = new Vector3(_pegs[pegIdx].Pos.x, _pegs[pegIdx].Pos.y, SkillModelZOffset);
        var s0 = Vector3.one * (targetScale * 1.3f);   // 合并瞬间先冒大一点再飞
        fly.localScale = s0;
        EnsureAudio()?.PlaySfx(SleepBugAssets.SfxMerge, 0.50f); // 3 垃圾合成出技能
        Animate(fly, from, to, 0.7f, 0.9f, s0, Vector3.one * targetScale, () =>
        {
            if (fly != null) Destroy(fly.gameObject);
            ApplySkillToPeg(pegIdx, skill, playSpawnSfx: false);
            // 分裂/琥珀落点共用 sb_hit_soft；炸弹用专属爆炸音
            EnsureAudio()?.PlaySfx(
                skill == PegSkill.Explosion ? SleepBugAssets.SfxBurst : SleepBugAssets.SfxHit, 0.45f);
            DropIconAnim.NotifyCollect(flash: true);
            Debug.Log("[TideWell] 垃圾×3 合并成技能 " + skill + " → 飞抵挂点柱 " + pegIdx);
        });
    }

    /// <summary>通用位移动画（未缩放时间轴，与 SuckFly/FlyDrop 一致）。</summary>
    void Animate(Transform t, Vector3 from, Vector3 to, float dur, float arc,
                 Vector3 scaleFrom, Vector3 scaleTo, System.Action done)
    {
        t.localScale = scaleFrom;
        t.localPosition = from;
        _tweens.Add(new PosTween
        {
            T = t, From = from, To = to,
            ScaleFrom = scaleFrom, ScaleTo = scaleTo,
            T0 = Time.unscaledTime, Dur = Mathf.Max(0.05f, dur), Arc = arc, Done = done
        });
    }

    void TickTweens()
    {
        if (_tweens.Count == 0) return;
        for (int i = _tweens.Count - 1; i >= 0; i--)
        {
            var w = _tweens[i];
            if (w.T == null) { _tweens.RemoveAt(i); continue; }
            float t = Mathf.Clamp01((Time.unscaledTime - w.T0) / w.Dur);
            float u = 1f - (1f - t) * (1f - t);
            var p = Vector3.Lerp(w.From, w.To, u);
            if (w.Arc > 0f) p.y += Mathf.Sin(t * Mathf.PI) * w.Arc;
            w.T.localPosition = p;
            w.T.localScale = Vector3.Lerp(w.ScaleFrom, w.ScaleTo, u);
            if (t >= 1f) { _tweens.RemoveAt(i); w.Done?.Invoke(); }
        }
    }

    static PegSkill TrashKindToSkill(TrashKind k)
    {
        switch (k)
        {
            case TrashKind.Split: return PegSkill.Split;       // 瓶 → 分裂
            case TrashKind.Drop:  return PegSkill.Drop;        // 罐 → 琥珀金球
            default:              return PegSkill.Explosion;   // 袋 → 爆炸
        }
    }

    GameObject SkillModelFor(PegSkill skill)
    {
        switch (skill)
        {
            case PegSkill.Split:     return _skillModelSplit;
            case PegSkill.Drop:      return _skillModelDrop;
            case PegSkill.Explosion: return _skillModelExplosion;
            default: return null;
        }
    }

    Color SkillTint(PegSkill skill)
    {
        switch (skill)
        {
            case PegSkill.Split:     return new Color(0.35f, 0.92f, 0.78f, 1f);
            case PegSkill.Drop:      return new Color(1f, 0.78f, 0.28f, 1f);
            default:                 return new Color(0.72f, 0.45f, 0.95f, 1f);
        }
    }

    /// <summary>合成挂点选择：优先随机空柱（满则随机替换）——原 SynthesizeSkill 选点逻辑抽出。</summary>
    int PickSynthPegIndex()
    {
        var empties = new System.Collections.Generic.List<int>();
        for (int i = 0; i < _pegs.Length; i++)
            if (_pegs[i].Skill == PegSkill.None) empties.Add(i);
        return empties.Count > 0 ? empties[Random.Range(0, empties.Count)] : Random.Range(0, _pegs.Length);
    }

    /// <summary>清空收集角与在飞补间（重开局/重建时调用）。</summary>
    void ClearCornerTrash()
    {
        bool playing = Application.isPlaying;
        for (int i = 0; i < _cornerItems.Count; i++)
            if (_cornerItems[i].T != null)
            { if (playing) Destroy(_cornerItems[i].T.gameObject); else DestroyImmediate(_cornerItems[i].T.gameObject); }
        _cornerItems.Clear();
        for (int i = 0; i < _tweens.Count; i++)
            if (_tweens[i].T != null)
            { if (playing) Destroy(_tweens[i].T.gameObject); else DestroyImmediate(_tweens[i].T.gameObject); }
        _tweens.Clear();
    }

    /// <summary>爆炸水球：以 sourcePeg 为中心，周边柱各 +N 并飘字（不含自身），同半径内垃圾炸掉，再轻度震屏 1s。</summary>
    void ExplodePegsInRadius(int sourcePeg, float radius)
    {
        if (_pegs == null || sourcePeg < 0 || sourcePeg >= _pegs.Length) return;
        Vector2 center = _pegs[sourcePeg].Pos;
        int per = ExplosionPerPeg();
        int n = 0;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (i == sourcePeg) continue;   // 周边：不含爆炸柱自身
            if (_pegs[i].T == null) continue;
            if (Vector2.Distance(center, _pegs[i].Pos) > radius + _pegs[i].Radius) continue;
            FlashPeg(i);
            SpawnHitFloat(_pegs[i].Pos, per, false, playSfx: false);
            n++;
        }
        int trashN = ExplodeTrashInRadius(center, radius, per);
        if (n > 0) CreditDrops(n * per);
        FlashPeg(sourcePeg);
        BeginCameraShake(ExplosionShakeDur, ExplosionShakeAmp);
        EnsureAudio()?.PlaySfx(SleepBugAssets.SfxBurst, 0.60f, 1f, 1);
        if (n + trashN > 0)
            EnsureAudio()?.PlaySfx(SleepBugAssets.SfxScore, 0.42f, 1f, 0); // 批量飘字只播一次得分音
        DropIconAnim.NotifyCollect(flash: true);
        Debug.Log("[TideWell] 爆炸触发：周边 " + n + " 柱各 +" + per
                  + "，炸垃圾 " + trashN
                  + "（半径 " + radius.ToString("F2") + "）");
    }

    /// <summary>爆炸半径内的场上垃圾：炸掉并计分、飘字，原位稍后补刷。</summary>
    int ExplodeTrashInRadius(Vector2 center, float radius, int per)
    {
        if (_trash == null || _trash.Count == 0) return 0;
        int hit = 0;
        int gainEach = Mathf.Max(1, per);
        for (int i = 0; i < _trash.Count; i++)
        {
            var tr = _trash[i];
            if (!tr.Alive || tr.T == null) continue;
            if (Vector2.Distance(center, tr.Pos) > radius + TrashR) continue;

            var pos = tr.Pos;
            BurstHitSnow(new Vector3(pos.x, pos.y, 0f));
            SpawnHitFloat(pos, gainEach, false, playSfx: false);

            if (Application.isPlaying) Destroy(tr.T.gameObject);
            else DestroyImmediate(tr.T.gameObject);
            tr.Alive = false;
            tr.T = null;
            tr.RespawnAt = Time.unscaledTime + Random.Range(1.2f, 2.8f);
            _trash[i] = tr;
            hit++;
        }
        if (hit > 0) CreditDrops(hit * gainEach);
        return hit;
    }

    void BeginCameraShake(float dur, float amp)
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (_shakeUntil <= 0f)
            _camRestLocal = cam.transform.localPosition;
        _shakeUntil = Time.unscaledTime + Mathf.Max(0.05f, dur);
        // amp 存在 _camRestLocal.z 旁路不合适；用字段复用：把目标振幅写进局部静态不够干净
        // 简单做法：震屏振幅用常量 ExplosionShakeAmp，Begin 只设时长
    }

    void TickCameraShake()
    {
        if (_shakeUntil <= 0f) return;
        var cam = Camera.main;
        if (cam == null) { _shakeUntil = 0f; return; }
        if (Time.unscaledTime >= _shakeUntil)
        {
            cam.transform.localPosition = _camRestLocal;
            _shakeUntil = 0f;
            return;
        }
        float left = _shakeUntil - Time.unscaledTime;
        float k = Mathf.Clamp01(left / ExplosionShakeDur);
        float a = ExplosionShakeAmp * (0.35f + 0.65f * k);   // 尾段略收
        cam.transform.localPosition = _camRestLocal
            + new Vector3(Random.Range(-a, a), Random.Range(-a, a), 0f);
    }

    /// <summary>爆炸半径随等级由小变大：Lv1=ExplosionRMin（局部），满级趋近全屏。</summary>
    float ExplosionRadius(int lv)
    {
        float t = Mathf.Clamp01((Mathf.Clamp(lv, 1, TideSkillPanel.MaxLevel) - 1)
                                / (float)(TideSkillPanel.MaxLevel - 1));
        return Mathf.Lerp(ExplosionRMin, _explosionRMax, t);
    }

    void BeginSettle()
    {
        _settling = true;
        _flying = false;
        _cargoBanked += TotalCargo();
        for (int i = 0; i < _flyers.Count; i++)
            if (_flyers[i] != null) _flyers[i].Cargo = 0;
        int pay = _cargoBanked;
        _cargoBanked = 0;
        _score += pay;
        var trash = Object.FindObjectOfType<TrashSpawner>();
        if (trash != null && pay > 0) trash.AddDrops(pay);
        else if (pay > 0)
        {
            var save = SleepBugSave.Ensure();
            if (save != null && save.Data != null)
                save.NotifyDroplets(save.Data.droplet + pay, true, pay);
        }
        if (pay > 0) DropIconAnim.NotifyCollect(flash: true);
        RefreshSideHud();
        FinishSettle();
    }

    void OnDestroy()
    {
        // 只用已有实例；切勿 EnsureAudio()，退出 Play 时会误建 SleepBugAudioHost/AudioListener
        SleepBugAudio.I?.ExitTideBgm();
        if (_hitSnowMat != null)
        {
            if (Application.isPlaying) Destroy(_hitSnowMat);
            else DestroyImmediate(_hitSnowMat);
            _hitSnowMat = null;
        }
        if (_bubbleMat != null)
        {
            if (Application.isPlaying) Destroy(_bubbleMat);
            else DestroyImmediate(_bubbleMat);
            _bubbleMat = null;
        }
        if (_backdropMat != null)
        {
            if (Application.isPlaying) Destroy(_backdropMat);
            else DestroyImmediate(_backdropMat);
            _backdropMat = null;
        }
        DestroyIconMat(ref _iconMatSplit);
        DestroyIconMat(ref _iconMatDrop);
        DestroyIconMat(ref _iconMatExplosion);
    }

    static void DestroyIconMat(ref Material m)
    {
        if (m == null) return;
        if (Application.isPlaying) Destroy(m);
        else DestroyImmediate(m);
        m = null;
    }
}
