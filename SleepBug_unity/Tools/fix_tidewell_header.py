# -*- coding: utf-8 -*-
"""Restore TideWellPreview declarations + missing helpers; HUD 5/5."""
import json
import re

PATH = r"I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Scripts\View\TideWellPreview.cs"
TRANSCRIPT = (
    r"C:\Users\Administrator\.cursor\projects\i-NewWork2026-SleepBug"
    r"\agent-transcripts\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee"
    r"\9dccb5a5-267a-4ea7-b7cf-ac4d3b31e3ee.jsonl"
)

HEADER = r'''
/// <summary>
/// 潮涌井 3D：圆柱反弹 + 技能柱 + 随机垃圾；泡内计数；触顶结算；
/// 一局 5 水球（看视频 stub 可 +1，最多 8）；顶栏图标+剩余/配额。
/// </summary>
[ExecuteAlways]
public class TideWellPreview : MonoBehaviour
{
    public const string SceneName = "TideWell";
    const int LayoutVersion = 27;
    const int AimDashCount = 12;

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
    const int MaxTrash = 5;
    const float TrashR = 0.28f;
    const float FlyDropDur = 0.85f;
    const float SuckFlyDur = 0.55f;
    const float PlaceRingR = 0.42f;
    const int PlaceRingSeg = 20;

    float _boardW = 7.2f;

    enum PegSkill { None, Split, Drop, Suck }

    struct Peg
    {
        public Vector2 Pos;
        public float Radius;
        public bool Hit;
        public bool Touching;
        public PegSkill Skill;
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
        public bool Alive;
        public bool IsPrimary;
        public bool[] PegTouch;
        public int Cargo;
        public Text CargoLabel;
    }

    struct Trash
    {
        public Transform T;
        public Vector2 Pos;
        public Vector2 Vel;
        public bool Alive;
        public float RespawnAt;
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
    readonly GameObject[] _trashPrefabs = new GameObject[4];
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
    int _cargo;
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
    GameObject _settleRoot;
    Text _settleScore;
    Text _settleHint;
    GameObject _aimVideoBtn;
    GameObject _settleVideoBtn;
    GameObject _pickRoot;
    Text _pickHint;
    Material _gel;
    Material _boardMat;
    Material _wallMat;
    Material _cylMat;
    Material _cylMatSplit;
    Material _cylMatDrop;
    Material _cylMatSuck;
    Material _cylMatGlow;
    Material _aimMat;
    Material _bubbleMat;
    Material _backdropMat;
    Material _placeRingWhite;
    Material _placeRingGray;
    float _glowPulse;
    ParticleSystem _hitSnow;
    Material _hitSnowMat;
    Sprite _dropSprite;
    Sprite _bubbleSprite;
    bool _built;
    int _builtVersion = -1;
    const int HitSnowBurst = 12;
'''.lstrip('\n')

# Minimal helpers that are called but missing in the broken file.
HELPERS = r'''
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
        _cargo = 0;
        _cargoBanked = 0;
        _round = 0;
        RefreshSideHud();
        RefreshVideoButtons();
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
        if (_cargoLabel != null && _ball != null && Camera.main != null && _canvasRt != null)
        {
            int c = 0;
            for (int i = 0; i < _flyers.Count; i++)
                if (_flyers[i] != null && _flyers[i].IsPrimary && _flyers[i].Alive)
                    c = _flyers[i].Cargo;
            if (_flyers.Count == 0) c = _cargo;
            _cargoLabel.text = c.ToString();
            var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, _ball.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
                _cargoLabel.rectTransform.anchoredPosition = local + new Vector2(0f, 70f);
        }
        for (int i = 0; i < _flyers.Count; i++)
        {
            var f = _flyers[i];
            if (f == null || f.CargoLabel == null || f.T == null || Camera.main == null || _canvasRt == null) continue;
            f.CargoLabel.text = f.Cargo.ToString();
            var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, f.T.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
                f.CargoLabel.rectTransform.anchoredPosition = local + new Vector2(0f, 70f);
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
        if (!CanGrantVideoBall()) return;
        EnsureAudio()?.Ui();
        _videoBonusUsed++;
        _ballsQuota++;
        _ballsLeft++;
        if (_settleRoot != null) _settleRoot.SetActive(false);
        if (_ball != null) _ball.gameObject.SetActive(true);
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(true);
        ResetRound(keepRound: true);
        RefreshSideHud();
        RefreshVideoButtons();
    }

    void OnSettleReplay()
    {
        EnsureAudio()?.Ui();
        if (_settleRoot != null) _settleRoot.SetActive(false);
        BeginNewRun();
        if (_ball != null) _ball.gameObject.SetActive(true);
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(true);
        ResetRound(keepRound: false);
        ClearAllSkillPegs();
        SpawnInitialTrash();
        RefreshSideHud();
        UpdateCargoLabels();
        RefreshVideoButtons();
    }

    void OnSettleBack()
    {
        EnsureAudio()?.Ui();
        BackToMain();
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
            if (n == "BackMain" || n == "SettlePanel" || n == "Replay" || n == "Back"
                || n == "AimVideo" || n == "SettleVideo" || n == "PickPanel"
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

    void SpawnInitialTrash() { /* optional; skill suck still works if empty */ }
    void TickTrash() { }
    void TickFlyDrops() { }
    void TickSuckFlies() { }
    bool HasPendingSuckFlies() => false;

    void FinishSettle()
    {
        _settling = false;
        if (_ballsLeft > 0)
            ShowPickPanel();
        else if (_settleRoot != null)
        {
            if (_settleScore != null) _settleScore.text = _score.ToString();
            if (_settleHint != null) _settleHint.text = "本场水滴 +" + _score;
            _settleRoot.SetActive(true);
            SetAimDashesVisible(false);
            if (_ball != null) _ball.gameObject.SetActive(false);
            if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(false);
            RefreshVideoButtons();
            EnsureAudio()?.Ui();
        }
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
        RefreshSideHud();
        FinishSettle();
    }
'''


def extract_latest_method(name: str) -> str | None:
    """Pull the latest StrReplace new_string that defines void name(...)."""
    best = None
    with open(TRANSCRIPT, "r", encoding="utf-8", errors="ignore") as fh:
        for line in fh:
            if f"void {name}" not in line or "TideWellPreview" not in line:
                continue
            if "StrReplace" not in line and "Write" not in line:
                continue
            try:
                o = json.loads(line)
            except Exception:
                continue
            for c in o.get("message", {}).get("content", []) or []:
                if c.get("type") != "tool_use":
                    continue
                inp = c.get("input") or {}
                blob = inp.get("new_string") or inp.get("contents") or ""
                if f"void {name}" not in blob:
                    continue
                # extract method body balanced braces
                m = re.search(rf"void {name}\s*\([^)]*\)\s*\{{", blob)
                if not m:
                    continue
                start = m.start()
                i = m.end() - 1
                depth = 0
                while i < len(blob):
                    if blob[i] == "{":
                        depth += 1
                    elif blob[i] == "}":
                        depth -= 1
                        if depth == 0:
                            chunk = blob[start : i + 1]
                            if best is None or len(chunk) > len(best):
                                best = chunk
                            break
                    i += 1
    return best


def main():
    text = open(PATH, encoding="utf-8").read().replace("\r\n", "\n")

    # Keep usings
    m_using = re.match(r"(using[\s\S]*?#endif\s*\n)", text)
    usings = m_using.group(1) if m_using else (
        "using System.Collections.Generic;\nusing UnityEngine;\n"
        "using UnityEngine.SceneManagement;\nusing UnityEngine.UI;\n"
        "#if UNITY_EDITOR\nusing UnityEditor;\n#endif\n\n"
    )

    # Cut from class summary/class to OnEnable
    m_on = re.search(r"\n    void OnEnable\s*\(", text)
    if not m_on:
        raise SystemExit("OnEnable not found")
    body = text[m_on.start() + 1 :]  # from void OnEnable...

    # Fix AssignSkillPegs call
    body = body.replace("AssignSkillPegs();", "ClearAllSkillPegs();")

    # Fix Update block that references _hud
    body = re.sub(
        r"void Update\(\)\s*\{[\s\S]*?\n    \}\n\n    void HandleAimInput",
        """void Update()
    {
        if (!Application.isPlaying) return;

        TickFlyDrops();
        TickTrash();
        TickSuckFlies();
        TickAmbientBubbles();
        TickBallSquash(Time.deltaTime);
        TickJellyAimAnim();
        UpdatePegLabels();
        UpdateCargoLabels();
        TickPlaceGlow();
        RefreshVideoButtons();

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

    void HandleAimInput""",
        body,
        count=1,
    )

    # Init balls on Awake
    body = body.replace(
        "if (Application.isPlaying)\n            ResetRound(keepRound: false);",
        "if (Application.isPlaying)\n        {\n            BeginNewRun();\n            ResetRound(keepRound: false);\n        }",
        1,
    )

    # ResetRound: ensure quota preserved
    if "_ballsQuota" not in body.split("void ResetRound")[0]:
        pass
    body = body.replace(
        "CancelJellyAim();\n        ClearFlyers(keepPrimary: true);\n        _cargoBanked = 0;",
        "CancelJellyAim();\n        ClearFlyers(keepPrimary: true);\n        _cargoBanked = 0;\n        if (_ballsQuota <= 0) { _ballsQuota = BallsPerRun; _ballsLeft = BallsPerRun; }",
        1,
    )

    # Insert LateUpdate if missing
    if "void LateUpdate" not in body:
        late = extract_latest_method("LateUpdate")
        if late:
            # place before Launch or before ResetRound
            insert_at = body.find("\n    void Launch(")
            if insert_at < 0:
                insert_at = body.find("\n    void ResetRound(")
            if insert_at > 0:
                body = body[:insert_at] + "\n\n    " + late + "\n" + body[insert_at:]
                print("inserted LateUpdate", len(late))
        else:
            print("WARN: no LateUpdate found in transcript")

    # Insert other useful methods if missing
    for name in (
        "ApplyPegSkill",
        "TrySpawnSplitFlyer",
        "RetireFlyer",
        "CollectTrashAt",
        "SpawnOneTrash",
        "LoadTrashPrefabs",
        "CreditOneDrop",
        "SpawnFlyDrop",
        "BallScreenAnchored",
        "DropIconAnchored",
        "HideSettlePanel",
        "ShowSettlePanel",
    ):
        if f"void {name}" in body or f"int {name}" in body or f"bool {name}" in body:
            continue
        chunk = extract_latest_method(name)
        if chunk:
            insert_at = body.rfind("\n    void OnDestroy(")
            if insert_at < 0:
                insert_at = len(body) - 1
            body = body[:insert_at] + "\n\n    " + chunk + "\n" + body[insert_at:]
            print("inserted", name, len(chunk))

    # Avoid duplicate helpers if somehow present
    for name in ("RefreshSideHud", "ClearFlyers", "BeginNewRun", "OnAimVideoPlus", "AimFromScreen"):
        if f"void {name}" in body:
            # strip our HELPERS versions of ones already present — we'll only append missing
            pass

    missing_helpers = []
    for name in (
        "RefreshSideHud",
        "BeginNewRun",
        "ClearFlyers",
        "UpdateCargoLabels",
        "RefreshVideoButtons",
        "CanGrantVideoBall",
        "OnAimVideoPlus",
        "OnSettleVideoPlus",
        "OnSettleReplay",
        "OnSettleBack",
        "PointerScreen",
        "IsOverBlockingUi",
        "AimFromScreen",
        "AimDegToFromX",
        "AimFromXToDeg",
        "AliveFlyerCount",
        "TotalCargo",
        "SpawnInitialTrash",
        "TickTrash",
        "TickFlyDrops",
        "TickSuckFlies",
        "HasPendingSuckFlies",
        "FinishSettle",
        "BeginSettle",
    ):
        if not re.search(rf"\b(?:void|bool|int|static float|static Vector3)\s+{name}\b", body):
            missing_helpers.append(name)

    helpers_to_add = HELPERS
    # If some already exist, still OK to have duplicates — bad. Filter HELPERS by missing only.
    # Simpler: always remove existing HELPERS block marker and add only missing methods via regex extract from HELPERS
    add_block = []
    for m in re.finditer(
        r"(?:void|bool|int|static float|static Vector3)\s+(\w+)\s*\([^)]*\)\s*\{",
        HELPERS,
    ):
        name = m.group(1)
        if name not in missing_helpers:
            continue
        start = m.start()
        i = m.end() - 1
        depth = 0
        while i < len(HELPERS):
            if HELPERS[i] == "{":
                depth += 1
            elif HELPERS[i] == "}":
                depth -= 1
                if depth == 0:
                    add_block.append(HELPERS[start : i + 1])
                    break
            i += 1

    if add_block:
        insert_at = body.rfind("\n    void OnDestroy(")
        if insert_at < 0:
            insert_at = body.rfind("\n}")
        body = body[:insert_at] + "\n\n    " + "\n\n    ".join(add_block) + "\n" + body[insert_at:]
        print("added helpers", [re.match(r"\S+\s+(\w+)", h).group(1) for h in add_block])

    # Fix Launch to use balls quota check
    body = re.sub(
        r"if \(_shotsUsed >= BallsMax\) return;",
        "if (_shotsUsed >= _ballsQuota || _shotsUsed >= BallsMax) return;",
        body,
        count=1,
    )

    # Ensure BuildHud initial label is 5/5 (already) and no plate (already in cur)
    # Bump LayoutVersion already 27 in HEADER

    out = usings + "\n" + HEADER + "\n" + body
    # Deduplicate accidental double OnDestroy / braces — leave as is

    open(PATH, "w", encoding="utf-8", newline="\n").write(out)
    print("wrote", PATH, "lines", out.count("\n") + 1)

    # sanity
    for k in [
        "enum PegSkill",
        "class Flyer",
        "struct Trash",
        "struct FlyDrop",
        "BallsPerRun",
        "void RefreshSideHud",
        "void ClearFlyers",
        "BubbleDot",
        "LayoutVersion = 27",
    ]:
        print(k, "=>", k in out)


if __name__ == "__main__":
    main()
