/// <summary>
/// 潮涌井 3D：圆柱反弹 + 技能柱 + 随机垃圾；泡内计数；触顶结算；
/// 一局 5 水球（看视频 stub 可 +1，最多 8）/ 得分封顶 40。
/// </summary>
[ExecuteAlways]
public class TideWellPreview : MonoBehaviour
{
    public const string SceneName = "TideWell";
    const int LayoutVersion = 18;

    const float BallR = 0.22f;
    const float CylR = 0.065f;
    const float CylLen = 0.28f;
    const float BoardH = 7.6f;
    const float ScoreWallY = 9.2f;
    const float ScoreWallHalfH = 0.1f;
    const float LaunchSpeed = 2.9f;
    const float Buoyancy = 2.8f;
    const float BuoyancyRamp = 2.2f;
    const float DragX = 1.35f;
    const float DragYExtra = 0.4f;
    const float BounceBoost = 1.76f;
    const float BounceBoostJitter = 0.68f;
    const float BounceAngleJitterDeg = 28f;
    const float BounceTangentKick = 0.88f;
    const float BounceRestitution = 0.4f;
    const float WallRestitution = 0.85f;
    const float AimMinDegFromX = 5f;
    const float AimMaxDegFromX = 175f;

    const float SquashMax = 0.48f;
    const float SquashFromSpeed = 0.14f;
    const float SquashFromBoost = 0.08f;
    const float SquashStiff = 42f;
    const float SquashDamp = 7.5f;

    const int BallsPerRun = 5;
    const int BallsMax = 8;
    const int VideoBonusMax = 3;
    const int MaxFlyers = 4;
    const int SuckHits = 5;
    const int DropCap = 40;
    const int MaxTrash = 5;
    const float TrashR = 0.28f;
    const float FlyDropDur = 0.85f;

    float _boardW = 7.2f;

    enum PegSkill { None, Split, Drop, Suck }

    struct Peg
    {
        public Vector2 Pos;
        public float Radius;
        public bool Hit;
        public PegSkill Skill;
        public int SuckLeft;
        public bool SuckDone;
        public Transform T;
        public MeshRenderer Mr;
        public Material Mat;
        public Text Label;
    }

    class Flyer
    {
        public Transform T;
        public Vector2 Vel;
        public float RiseAccel;
        public bool Alive;
        public bool IsPrimary;
        public bool[] PegTouch;
    }

    struct Trash
    {
        public Transform T;
        public Vector2 Pos;
        public Vector2 Vel;
        public bool Alive;
        public float RespawnAt;
    }

    struct FlyDrop
    {
        public RectTransform Rt;
        public float T0;
        public Vector2 From;
        public Vector2 To;
        public bool Credited;
    }

    Transform _root;
    Transform _ball;
    float _ballBaseScale;
    float _squash;
    float _squashVel;
    Vector2 _squashDir = Vector2.up;
    Transform _aimLine;
    Transform _jelly;
    Peg[] _pegs;
    readonly List<Flyer> _flyers = new List<Flyer>(MaxFlyers);
    readonly List<Trash> _trash = new List<Trash>(8);
    readonly List<FlyDrop> _flyDrops = new List<FlyDrop>(24);
    readonly GameObject[] _trashPrefabs = new GameObject[4];
    bool _flying;
    bool _aiming;
    bool _settling;
    bool _waitingAllTop;
    int _aimLostFrames;
    float _aimDeg;
    int _round;
    int _cargo;
    int _score;
    int _ballsLeft;
    int _shotsUsed;
    int _videoBonusUsed;
    Text _hud;
    Text _scoreLabel;
    Text _ballsLabel;
    Text _cargoLabel;
    RectTransform _dropIconRt;
    RectTransform _canvasRt;
    GameObject _settleRoot;
    Text _settleScore;
    Text _settleHint;
    GameObject _aimVideoBtn;
    GameObject _settleVideoBtn;
    Material _gel;
    Material _boardMat;
    Material _wallMat;
    Material _cylMat;
    Material _cylMatSplit;
    Material _cylMatDrop;
    Material _cylMatSuck;
    Material _aimMat;
    Material _bubbleMat;
    Material _backdropMat;
    Transform[] _aimDashes;
    ParticleSystem _hitSnow;
    Material _hitSnowMat;
    Sprite _dropSprite;
    Sprite _bubbleSprite;

    struct AmbBubble
    {
        public Transform T;
        public Material Mat;
        public Vector3 Vel;
        public float Life;
        public float MaxLife;
        public float Size;
    }

    readonly List<AmbBubble> _ambBubbles = new List<AmbBubble>(24);
    bool _built;
    int _builtVersion = -1;
    const int HitSnowBurst = 12;
    const int AimDashCount = 8;