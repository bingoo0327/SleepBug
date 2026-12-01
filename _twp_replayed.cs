using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 潮涌井 3D：圆柱反弹 + 随机垃圾；泡内计数；触顶爆水滴飞左下；一局 5 水球 / 得分封顶 40。
/// </summary>
[ExecuteAlways]
public class TideWellPreview : MonoBehaviour
{
    public const string SceneName = "TideWell";
    const int LayoutVersion = 12;

    const float BallR = 0.22f;       // 再缩小 20%（原 0.275）
    const float CylR = 0.065f;       // 直径缩小 50%（原 0.13）
    const float CylLen = 0.28f;
    const float BoardH = 7.6f;
    const float ScoreWallY = 9.2f;   // 再上移，头顶留空
    const float ScoreWallHalfH = 0.1f;
    const float LaunchSpeed = 2.9f;       // 初始力 -50%
    const float Buoyancy = 2.8f;          // 上升加速度上限
    const float BuoyancyRamp = 2.2f;      // 每秒把上升加速度往上限爬（缓冲）
    const float DragX = 1.35f;
    const float DragYExtra = 0.4f;
    const float BounceBoost = 0.88f;      // 反弹额外冲量 -60%
    const float BounceBoostJitter = 0.34f;
    const float BounceAngleJitterDeg = 28f;
    const float BounceTangentKick = 0.44f;
    const float BounceRestitution = 0.4f; // 镜面反弹系数 -60%（原≈1）
    const float WallRestitution = 0.85f;
    /// <summary>瞄准角：相对 +X 轴，5°≈贴右水平，90°竖直向上，175°≈贴左水平。</summary>
    const float AimMinDegFromX = 5f;
    const float AimMaxDegFromX = 175f;

    float _boardW = 7.2f; // 运行时按屏幕宽高比贴边计算

    struct Peg
    {
        public Vector2 Pos;
        public float Radius;
        public bool Hit;
        public bool Touching;
        public Transform T;
        public MeshRenderer Mr;
        public Material Mat;
    }

    Transform _root;
    Transform _ball;
    float _ballBaseScale;
    float _squash;
    float _squashVel;
    Vector2 _squashDir = Vector2.up;
    Transform _aimLine;
    Transform _jelly;
    Animator _jellyAnim;
    enum JellyAimPhase { Idle, Charge, Up }
    JellyAimPhase _jellyAimPhase = JellyAimPhase.Idle;
    bool _jellyAimHolding;
    float _jellyChargeSpeed = 1f;
    Peg[] _pegs;
    Vector2 _vel;
    bool _flying;
    bool _aiming;
    float _aimDeg;
    float _riseAccel; // 当前上升加速度（从 0 缓冲爬到 Buoyancy）
    int _round;
    Text _hud;
    Material _gel;
    Material _boardMat;
    Material _wallMat;
    Material _cylMat;
    Material _aimMat;
    ParticleSystem _hitSnow;
    Material _hitSnowMat;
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
        EnsureAudio();
        EnsureBuilt(true);
        if (Application.isPlaying)
            ResetRound(keepRound: false);
    }

    static SleepBugAudio EnsureAudio()
    {
        if (SleepBugAudio.I != null) return SleepBugAudio.I;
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
        _settleScore = null;
        _settleHint = null;
        _aimVideoBtn = null;
        _settleVideoBtn = null;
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
            AssignSkillPegs();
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

        if (!_flying)
        {
            HandleAimInput();
            UpdateAimLine();
        }

        if (_hud != null)
        {
            _hud.text = _flying
                ? "回合 " + _round + "/5 · 上升中 · 触顶得分墙结束"
                : "回合 " + Mathf.Max(1, _round) + "/5 · 拖动瞄准 · 松手发射";
        }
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
            Launch();
            return;
        }

        // 触屏 / 鼠标：按住拖动改瞄准轴，松手发射（与旧 TidePegPlay 一致）
        if (Input.GetMouseButtonDown(0))
        {
            if (IsOverBackButton())
                return;
            _aiming = true;
            AimFromScreen(Input.mousePosition);
        }
        else if (_aiming && Input.GetMouseButton(0))
        {
            AimFromScreen(Input.mousePosition);
        }
        else if (_aiming && Input.GetMouseButtonUp(0))
        {
            _aiming = false;
            if (!IsOverBackButton())
                Launch();
        }
    }

    bool IsOverBackButton()
    {
        if (_hud == null) return false;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return false;
        var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = Input.mousePosition };
        var results = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(ped, results);
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].gameObject != null && results[i].gameObject.name == "BackMain")
                return true;
        }
        return false;
    }

    void AimFromScreen(Vector3 screenPos)
    {
        var cam = Camera.main;
        if (cam == null || _ball == null) return;

        // 正交：屏幕点投到玩法平面 z=0
        var ray = cam.ScreenPointToRay(screenPos);
        var plane = new Plane(Vector3.forward, _root != null ? _root.position : Vector3.zero);
        if (!plane.Raycast(ray, out float enter)) return;
        var world = ray.GetPoint(enter);
        var local = _root != null ? _root.InverseTransformPoint(world) : world;
        var from = _ball.localPosition;
        var dir = new Vector2(local.x - from.x, local.y - from.y);
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        // 相对 +X：0 右、90 上、180 左；限制在 5~175
        float fromX = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (fromX < 0f) fromX = 0f; // 下半区抬到水平
        fromX = Mathf.Clamp(fromX, AimMinDegFromX, AimMaxDegFromX);
        _aimDeg = AimFromXToDeg(fromX);
    }

    /// <summary>相对竖直偏角（0=向上，+右 -左）→ 相对 +X 角。</summary>
    static float AimDegToFromX(float aimDeg) => 90f - aimDeg;

    /// <summary>相对 +X 角 → 相对竖直偏角。</summary>
    static float AimFromXToDeg(float fromX) => 90f - fromX;

    void LateUpdate()
    {
        if (!Application.isPlaying || !_flying || _ball == null) return;

        float dt = Time.deltaTime;
        var p = _ball.localPosition;
        var v = new Vector3(_vel.x, _vel.y, 0f);

        // Y：上升力做成加速度，带缓冲（慢慢爬到 Buoyancy，不是一发射就满）
        _riseAccel = Mathf.MoveTowards(_riseAccel, Buoyancy, BuoyancyRamp * dt);
        v.y += _riseAccel * dt;
        // 发射瞬间多余的向上速度慢慢掉，浮力加速度仍在爬
        float softCap = _riseAccel * 0.55f + 0.4f;
        if (v.y > softCap)
            v.y -= (v.y - softCap) * DragYExtra * dt;

        // X：减速（发射后水平力衰减）
        v.x *= Mathf.Exp(-DragX * dt);

        p += v * dt;

        // 左右墙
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

        // 底边不穿（水母上方）
        float floorY = 0.95f + BallR;
        if (p.y < floorY)
        {
            p.y = floorY;
            if (v.y < 0f) v.y = -v.y * 0.3f;
        }

        // 白圆柱：圆-圆碰撞 + 额外反弹力
        if (_pegs != null)
        {
            for (int i = 0; i < _pegs.Length; i++)
            {
                var c = _pegs[i].Pos;
                float min = BallR + _pegs[i].Radius;
                var d = new Vector2(p.x - c.x, p.y - c.y);
                float mag = d.magnitude;
                if (mag >= min)
                {
                    _pegs[i].Touching = false;
                    continue;
                }

                var n = mag < 1e-4f ? Vector2.up : d / mag;
                p.x = c.x + n.x * min;
                p.y = c.y + n.y * min;
                float vn = Vector2.Dot(new Vector2(v.x, v.y), n);
                if (vn < 0f)
                {
                    // 法线随机偏转，避免反弹方向死板
                    float jitterDeg = Random.Range(-BounceAngleJitterDeg, BounceAngleJitterDeg);
                    float rad = jitterDeg * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(rad);
                    float sn = Mathf.Sin(rad);
                    var nJ = new Vector2(n.x * cs - n.y * sn, n.x * sn + n.y * cs).normalized;

                    float vnJ = Vector2.Dot(new Vector2(v.x, v.y), nJ);
                    // 反弹力度 -60%：用较低恢复系数代替完全弹性
                    v.x -= (1f + BounceRestitution) * vnJ * nJ.x;
                    v.y -= (1f + BounceRestitution) * vnJ * nJ.y;

                    // 每次「新接触」加一次随机冲量 + sfx_drop
                    if (!_pegs[i].Touching)
                    {
                        float boost = BounceBoost + Random.Range(-BounceBoostJitter, BounceBoostJitter);
                        var tangent = new Vector2(-nJ.y, nJ.x);
                        float side = Random.value < 0.5f ? -1f : 1f;
                        float kick = Random.Range(0.35f, 1f) * BounceTangentKick * side;
                        v.x += nJ.x * boost + tangent.x * kick;
                        v.y += nJ.y * boost + tangent.y * kick;
                        _pegs[i].Touching = true;
                        EnsureAudio()?.PlayDrop(0.55f); // 撞柱：固定 sfx_drop
                        BurstHitSnow(new Vector3(p.x, p.y, 0f));
                        // 按撞击法线方向压扁（力越大越扁）
                        PulseBallSquash(nJ, Mathf.Abs(vnJ), boost);
                    }

                    if (!_pegs[i].Hit)
                    {
                        _pegs[i].Hit = true;
                        FlashPeg(i);
                    }
                }
            }
        }

        _vel = new Vector2(v.x, v.y);
        _ball.localPosition = new Vector3(p.x, p.y, 0f);

        // 触碰隐藏得分墙 = 本回合结束
        if (p.y + BallR >= ScoreWallY - ScoreWallHalfH)
            EndRoundHitScoreWall();
    }

    void BeginSettle()
    {
        _settling = true;
        _flying = false;
        ClearFlyers(keepPrimary: true);
        int pay = _cargo;
        int room = Mathf.Max(0, DropCap - _score);
        if (pay > room) pay = room;

        if (_ball != null)
        {
            BurstHitSnow(_ball.localPosition);
            _ball.gameObject.SetActive(false);
        }
        UpdateCargoLabel();

        if (pay <= 0)
        {
            FinishSettle();
            return;
        }

        Vector2 from = BallScreenAnchored();
        Vector2 to = DropIconAnchored();
        for (int i = 0; i < pay; i++)
        {
            float stagger = i * 0.05f;
            SpawnFlyDrop(from + Random.insideUnitCircle * 28f, to, stagger);
        }
    }

    Vector2 BallScreenAnchored()
    {
        if (_ball == null || _canvasRt == null || Camera.main == null)
            return Vector2.zero;
        var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, _ball.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local);
        return local;
    }

    Vector2 DropIconAnchored()
    {
        if (_dropIconRt == null || _canvasRt == null) return new Vector2(-420f, -820f);
        var screen = RectTransformUtility.WorldToScreenPoint(null, _dropIconRt.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, screen, null, out var local);
        return local;
    }

    void SpawnFlyDrop(Vector2 from, Vector2 to, float delay)
    {
        if (_canvasRt == null) return;
        var go = new GameObject("FlyDrop");
        go.transform.SetParent(_canvasRt, false);
        var img = go.AddComponent<Image>();
        img.raycastTarget = false;
        img.sprite = _dropSprite != null ? _dropSprite : UiSlices.Get(UiSlices.DropDot);
        img.color = new Color(0.55f, 0.95f, 1f, 1f);
        var rt = img.rectTransform;
        rt.sizeDelta = new Vector2(72f, 72f); // 收集飞滴放大 100%
        rt.anchoredPosition = from;
        _flyDrops.Add(new FlyDrop
        {
            Rt = rt,
            T0 = Time.unscaledTime + delay,
            From = from,
            To = to,
            Credited = false
        });
    }

    void TickFlyDrops()
    {
        if (_flyDrops.Count == 0)
        {
            if (_settling) FinishSettle();
            return;
        }

        for (int i = _flyDrops.Count - 1; i >= 0; i--)
        {
            var f = _flyDrops[i];
            if (f.Rt == null)
            {
                _flyDrops.RemoveAt(i);
                continue;
            }
            float t = (Time.unscaledTime - f.T0) / FlyDropDur;
            if (t < 0f)
            {
                f.Rt.gameObject.SetActive(false);
                continue;
            }
            f.Rt.gameObject.SetActive(true);
            if (t >= 1f)
            {
                if (!f.Credited)
                {
                    f.Credited = true;
                    CreditOneDrop();
                }
                Destroy(f.Rt.gameObject);
                _flyDrops.RemoveAt(i);
                continue;
            }
            // 缓出抛物线
            float u = 1f - (1f - t) * (1f - t);
            var p = Vector2.Lerp(f.From, f.To, u);
            p.y += Mathf.Sin(t * Mathf.PI) * 80f;
            f.Rt.anchoredPosition = p;
            f.Rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.55f, u);
            _flyDrops[i] = f;
        }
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

    void FinishSettle()
    {
        if (!_settling) return;
        _settling = false;
        _cargoBanked = 0;
        UpdateCargoLabels();
        if (_ball != null) _ball.gameObject.SetActive(true);
        ResetRound(keepRound: true);
        RefreshSideHud();
        RefreshVideoButtons();

        if (_ballsLeft <= 0)
            ShowSettlePanel();
        else
            ShowPickPanel();
    }

    void ShowSettlePanel()
    {
        if (_settleRoot == null) return;
        if (_settleScore != null)
            _settleScore.text = _score.ToString();
        if (_settleHint != null)
            _settleHint.text = "本场水滴 +" + _score;
        _settleRoot.SetActive(true);
        SetAimDashesVisible(false);
        if (_ball != null) _ball.gameObject.SetActive(false);
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(false);
        RefreshVideoButtons();
        EnsureAudio()?.Ui();
    }

    void HideSettlePanel()
    {
        if (_settleRoot != null) _settleRoot.SetActive(false);
    }

    void OnSettleReplay()
    {
        EnsureAudio()?.Ui();
        HideSettlePanel();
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

    void OnSettleVideoPlus()
    {
        if (!CanGrantVideoBall()) return;
        EnsureAudio()?.Ui();
        _videoBonusUsed++;
        _ballsLeft++;
        HideSettlePanel();
        if (_ball != null) _ball.gameObject.SetActive(true);
        if (_cargoLabel != null) _cargoLabel.gameObject.SetActive(true);
        ResetRound(keepRound: true);
        RefreshSideHud();
        RefreshVideoButtons();
    }

    void OnAimVideoPlus()
    {
        if (_flying || _settling) return;
        if (_settleRoot != null && _settleRoot.activeSelf) return;
        if (!CanGrantVideoBall()) return;
        EnsureAudio()?.Ui();
        _videoBonusUsed++;
        _ballsLeft++;
        RefreshSideHud();
        RefreshVideoButtons();
    }

    void RefreshVideoButtons()
    {
        bool can = Application.isPlaying && CanGrantVideoBall();
        bool settleOpen = _settleRoot != null && _settleRoot.activeSelf;
        if (_aimVideoBtn != null)
            _aimVideoBtn.SetActive(can && !settleOpen && !_flying && !_settling && !_picking && !_placing);
        if (_settleVideoBtn != null)
            _settleVideoBtn.SetActive(can && settleOpen && _ballsLeft <= 0);
    }

    void OnSettleBack()
    {
        EnsureAudio()?.Ui();
        BackToMain();
    }

    void LoadTrashPrefabs()
    {
        _trashPrefabs[0] = Resources.Load<GameObject>("Environment/Trash/PlasticBottle");
        _trashPrefabs[1] = Resources.Load<GameObject>("Environment/Trash/Can");
        _trashPrefabs[2] = Resources.Load<GameObject>("Environment/Trash/Bag");
        _trashPrefabs[3] = Resources.Load<GameObject>("Environment/Trash/DriftBottle");
    }

    void SpawnInitialTrash()
    {
        ClearTrashVisuals();
        int n = Random.Range(3, MaxTrash + 1);
        for (int i = 0; i < n; i++)
            SpawnOneTrash(immediate: true);
    }

    void ClearTrashVisuals()
    {
        for (int i = 0; i < _trash.Count; i++)
        {
            if (_trash[i].T != null)
            {
                if (Application.isPlaying) Destroy(_trash[i].T.gameObject);
                else DestroyImmediate(_trash[i].T.gameObject);
            }
        }
        _trash.Clear();
    }

    void SpawnOneTrash(bool immediate)
    {
        if (_root == null) return;
        int kind = Random.Range(0, 4);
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
            var mat = MakeColorMat(new Color(0.85f, 0.35f, 0.28f, 0.95f));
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
            RespawnAt = immediate ? 0f : Time.unscaledTime + Random.Range(1.5f, 3f)
        });
    }

    void TickTrash()
    {
        if (_root == null) return;
        float dt = Time.deltaTime;
        float half = _boardW * 0.5f - TrashR - 0.1f;
        int alive = 0;

        for (int i = 0; i < _trash.Count; i++)
        {
            var tr = _trash[i];
            if (!tr.Alive)
            {
                if (Time.unscaledTime >= tr.RespawnAt)
                {
                    // 原地刷新到新位置
                    float y = Random.Range(2.2f, ScoreWallY - 1.2f);
                    tr.Pos = new Vector2(Random.Range(-half, half), y);
                    tr.Vel = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.12f, 0.12f));
                    tr.Alive = true;
                    if (tr.T != null)
                    {
                        tr.T.gameObject.SetActive(true);
                        tr.T.localPosition = new Vector3(tr.Pos.x, tr.Pos.y, -0.05f);
                        tr.T.localScale = Vector3.one * Random.Range(0.35f, 0.5f);
                    }
                    _trash[i] = tr;
                    alive++;
                }
                continue;
            }

            alive++;
            tr.Pos += tr.Vel * dt;
            if (tr.Pos.x < -half) { tr.Pos.x = -half; tr.Vel.x = Mathf.Abs(tr.Vel.x); }
            if (tr.Pos.x > half) { tr.Pos.x = half; tr.Vel.x = -Mathf.Abs(tr.Vel.x); }
            if (tr.Pos.y < 2.0f) { tr.Pos.y = 2.0f; tr.Vel.y = Mathf.Abs(tr.Vel.y); }
            if (tr.Pos.y > ScoreWallY - 1.0f) { tr.Pos.y = ScoreWallY - 1.0f; tr.Vel.y = -Mathf.Abs(tr.Vel.y); }
            if (tr.T != null)
            {
                tr.T.localPosition = new Vector3(tr.Pos.x, tr.Pos.y, -0.05f);
                tr.T.Rotate(0f, 40f * dt, 0f, Space.Self);
            }
            _trash[i] = tr;
        }

        // 随机补刷，保持场上有垃圾
        if (alive < MaxTrash && Random.value < 0.35f * dt)
            SpawnOneTrash(immediate: true);
    }

    void RefreshSideHud()
    {
        if (_scoreLabel != null)
            _scoreLabel.text = "得分  " + _score + (DropCap > 0 ? " / " + DropCap : "");
        if (_ballsLabel != null)
            _ballsLabel.text = "水球  " + Mathf.Max(0, _ballsLeft) + " / " + BallsPerRun;
    }

    void UpdateCargoLabel()
    {
        if (_cargoLabel == null) return;
        _cargoLabel.text = _cargo.ToString();
        _cargoLabel.gameObject.SetActive(_ball != null && _ball.gameObject.activeSelf);
        if (_ball == null || Camera.main == null || _canvasRt == null) return;
        var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, _ball.position);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
            _cargoLabel.rectTransform.anchoredPosition = local;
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

        _gel = SleepBugShaders.JellyGel();
        if (_gel == null)
            _gel = Resources.Load<Material>("Materials/M_JellyGel");

        _wallMat = MakeColorMat(new Color(0.75f, 0.88f, 0.95f, 1f));
        _cylMat = MakeColorMat(new Color(0.92f, 0.97f, 1f, 1f));
        _cylMatSplit = MakeColorMat(new Color(0.35f, 0.92f, 0.78f, 1f));   // 青绿=分裂
        _cylMatDrop = MakeColorMat(new Color(1f, 0.78f, 0.28f, 1f));       // 琥珀=水滴
        _cylMatSuck = MakeColorMat(new Color(0.72f, 0.45f, 0.95f, 1f));    // 紫=吸垃圾
        _cylMatGlow = MakeColorMat(new Color(0.55f, 0.95f, 1f, 0.85f));   // 可摆放发光
        _placeRingWhite = MakeColorMat(new Color(1f, 1f, 1f, 0.92f));
        _placeRingGray = MakeColorMat(new Color(0.42f, 0.44f, 0.48f, 0.7f));
        _aimMat = MakeColorMat(new Color(0.55f, 0.92f, 1f, 0.28f));

        BuildDeepBackdrop();
        BuildAmbientBubbles();

        // 半透明玩法底板（不再纯黑）
        _boardMat = MakeColorMat(new Color(0.04f, 0.14f, 0.24f, 0.35f));
        var board = SleepBugPrims.Quad("Board", _boardMat);
        board.transform.SetParent(_root, false);
        board.transform.localPosition = new Vector3(0f, BoardH * 0.5f, 0.55f);
        board.transform.localScale = new Vector3(_boardW + 0.6f, ScoreWallY + 0.8f, 1f);

        float wallH = ScoreWallY + 0.5f;
        // 外墙略加粗，更容易看见
        float wallX = _boardW * 0.5f + 0.1f;
        MakeWall("WallL", new Vector3(-wallX, wallH * 0.5f, 0f), new Vector3(0.22f, wallH, 0.55f), visible: true);
        MakeWall("WallR", new Vector3(wallX, wallH * 0.5f, 0f), new Vector3(0.22f, wallH, 0.55f), visible: true);
        MakeWall("ScoreWall", new Vector3(0f, ScoreWallY, 0f),
            new Vector3(_boardW + 0.4f, ScoreWallHalfH * 2f, 0.5f), visible: false);

        SpawnCylinders();
        SpawnJellyfish();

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
        int[] colsPerRow = { 6, 5, 6, 5, 6, 7 };
        var list = new List<Peg>();
        float y0 = 1.85f;
        float yStep = 1f;
        float xSpan = _boardW * 1f;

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
            _pegs[i].Skill = PegSkill.None;
            _pegs[i].SuckLeft = 0;
            _pegs[i].SuckDone = false;
            _pegs[i].Mat = _cylMat;
            if (_pegs[i].T != null)
            {
                _pegs[i].T.name = "Cyl";
                _pegs[i].T.localScale = new Vector3(CylR * 2f, CylLen, CylR * 2f);
                _pegs[i].T.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            if (_pegs[i].Mr != null)
                _pegs[i].Mr.sharedMaterial = _cylMat;
        }
    }

    void ApplySkillToPeg(int i, PegSkill skill)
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
            SpawnSkillExtra(i, mat, pegTop: true, sphere: true);
        }
        else if (skill == PegSkill.Drop)
        {
            mat = _cylMatDrop != null ? _cylMatDrop : _cylMat;
            name = "CylDrop";
            scale = new Vector3(CylR * 2.2f, CylLen * 1.15f, CylR * 2.2f);
            SpawnSkillExtra(i, mat, pegTop: true, sphere: false);
        }
        else if (skill == PegSkill.Suck)
        {
            mat = _cylMatSuck != null ? _cylMatSuck : _cylMat;
            name = "CylSuck";
            scale = new Vector3(CylR * 2.6f, CylLen * 1.1f, CylR * 2.6f);
            _pegs[i].SuckLeft = SuckHits;
            _pegs[i].SuckDone = false;
            EnsurePegLabel(i);
            SpawnSkillExtra(i, mat, pegTop: true, sphere: true);
        }

        _pegs[i].Mat = mat;
        if (_pegs[i].Mr != null) _pegs[i].Mr.sharedMaterial = mat;
        if (_pegs[i].T != null)
        {
            _pegs[i].T.name = name;
            _pegs[i].T.localScale = scale;
            _pegs[i].T.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        RefreshPegLabel(i);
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

    void EnsurePegLabel(int i)
    {
        if (_canvasRt == null) return;
        if (_pegs[i].Label != null) return;
        var t = MakeHudText(_canvasRt, "PegLabel", SuckHits.ToString(), 34);
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.95f, 0.85f, 1f, 1f);
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(64f, 48f);
        _pegs[i].Label = t;
    }

    void SpawnJellyfish()
    {
        MorphShop.EnsureLoaded();
        string path = MorphShop.Active.Prefab;
        if (string.IsNullOrEmpty(path))
            path = SleepBugAssets.JellyPrefab;

        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
            prefab = Resources.Load<GameObject>(SleepBugAssets.JellyPrefab);

        if (prefab != null)
        {
            var inst = Instantiate(prefab);
            inst.name = "TideEmitterJelly";
            inst.transform.SetParent(_root, false);
            inst.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * 0.78f; // 右图：水母更大
            _jelly = inst.transform;

            // 关掉可能挡操作的碰撞体
            foreach (var col in inst.GetComponentsInChildren<Collider>())
                col.enabled = false;

            BindJellyAnimator();
        }
        else
        {
            // 缺模时凝胶球占位
            var fallback = SleepBugPrims.Mesh("EmitterFallback", SleepBugPrims.SphereMesh(), _gel);
            fallback.transform.SetParent(_root, false);
            fallback.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            fallback.transform.localScale = Vector3.one * 0.7f;
            _jelly = fallback.transform;
            _jellyAnim = null;
            _jellyAimPhase = JellyAimPhase.Idle;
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

        if (_jellyAnim.runtimeAnimatorController == null)
        {
            MorphShop.EnsureLoaded();
            var form = MorphShop.Active;
            var ctrl = Resources.Load<RuntimeAnimatorController>(form.Controller);
            if (ctrl == null) ctrl = Resources.Load<RuntimeAnimatorController>(SleepBugAssets.JellyController);
            if (ctrl != null) _jellyAnim.runtimeAnimatorController = ctrl;
        }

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

        float chargeDur = JellyViewController.ChargeDuration;
        _jellyChargeSpeed = 1f;
        MorphShop.EnsureLoaded();
        var chargeName = MorphShop.Active.ChargeClip;
        var chargeClip = System.Array.Find(_jellyAnim.runtimeAnimatorController.animationClips,
            c => c != null && c.name == chargeName);
        if (chargeClip == null)
            chargeClip = System.Array.Find(_jellyAnim.runtimeAnimatorController.animationClips,
                c => c != null && c.name.IndexOf("Charge", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (chargeClip != null && chargeClip.length > 0.05f)
        {
            _jellyChargeSpeed = chargeClip.length / chargeDur;
            _jellyAnim.speed = _jellyChargeSpeed;
        }
        else
            _jellyAnim.speed = 1f;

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

        MorphShop.EnsureLoaded();
        var upName = MorphShop.Active.UpClip;
        var up = System.Array.Find(_jellyAnim.runtimeAnimatorController.animationClips,
            c => c != null && c.name == upName);
        if (up == null)
            up = System.Array.Find(_jellyAnim.runtimeAnimatorController.animationClips,
                c => c != null && c.name.IndexOf("Up", System.StringComparison.OrdinalIgnoreCase) >= 0);
        float clipLen = up != null && up.length > 0.05f ? up.length : 1f;
        _jellyAnim.speed = clipLen / Mathf.Max(0.2f, JellyViewController.RiseDuration);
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
            go.AddComponent<AudioListener>();
            go.tag = "MainCamera";
        }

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

        // 横向：外墙再往中间收，贴近右图留白
        float aspect = 1080f / 1920f;
        if (Application.isPlaying && Screen.height > 0)
            aspect = (float)Screen.width / Screen.height;
        float halfVisibleW = cam.orthographicSize * aspect;
        _boardW = Mathf.Clamp(halfVisibleW * 2f * 0.76f, 5.0f, 8.4f);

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
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        _canvasRt = canvasGo.GetComponent<RectTransform>();

        _dropSprite = UiSlices.Get(UiSlices.DropDot);
        _bubbleSprite = UiSlices.Get(UiSlices.BubbleDot);

        // 顶栏：仅球图标 + n/n（无底板）
        var ballsBar = new GameObject("BallsBar");
        ballsBar.transform.SetParent(canvasGo.transform, false);
        var bbrt = ballsBar.AddComponent<RectTransform>();
        bbrt.anchorMin = new Vector2(0.5f, 1f);
        bbrt.anchorMax = new Vector2(0.5f, 1f);
        bbrt.pivot = new Vector2(0.5f, 1f);
        bbrt.anchoredPosition = new Vector2(0f, -22f);
        bbrt.sizeDelta = new Vector2(280f, 80f);

        var ballIconGo = new GameObject("Icon");
        ballIconGo.transform.SetParent(ballsBar.transform, false);
        var ballIconImg = ballIconGo.AddComponent<Image>();
        ballIconImg.sprite = _bubbleSprite != null ? _bubbleSprite : _dropSprite;
        ballIconImg.color = Color.white;
        ballIconImg.raycastTarget = false;
        ballIconImg.preserveAspect = true;
        var birt = ballIconImg.rectTransform;
        birt.anchorMin = new Vector2(0.5f, 0.5f);
        birt.anchorMax = new Vector2(0.5f, 0.5f);
        birt.pivot = new Vector2(1f, 0.5f);
        birt.anchoredPosition = new Vector2(-8f, 0f);
        birt.sizeDelta = new Vector2(64f, 64f);

        _ballsLabel = MakeHudText(ballsBar.transform, "BallsNum", "5/5", 56);
        _ballsLabel.alignment = TextAnchor.MiddleLeft;
        var blrt = _ballsLabel.rectTransform;
        blrt.anchorMin = new Vector2(0.5f, 0.5f);
        blrt.anchorMax = new Vector2(0.5f, 0.5f);
        blrt.pivot = new Vector2(0f, 0.5f);
        blrt.anchoredPosition = new Vector2(8f, 0f);
        blrt.sizeDelta = new Vector2(160f, 80f);

        var hudFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var backGo = new GameObject("BackMain");
        backGo.transform.SetParent(canvasGo.transform, false);
        var backImg = backGo.AddComponent<Image>();
        backImg.color = new Color(0.08f, 0.18f, 0.26f, 0.85f);
        var backRt = backImg.rectTransform;
        backRt.anchorMin = new Vector2(0f, 1f);
        backRt.anchorMax = new Vector2(0f, 1f);
        backRt.pivot = new Vector2(0f, 1f);
        backRt.anchoredPosition = new Vector2(16f, -16f);
        backRt.sizeDelta = new Vector2(120f, 44f);
        backGo.AddComponent<Button>().onClick.AddListener(BackToMain);

        var backLabel = new GameObject("T").AddComponent<Text>();
        backLabel.transform.SetParent(backGo.transform, false);
        backLabel.font = hudFont;
        backLabel.fontSize = 18;
        backLabel.alignment = TextAnchor.MiddleCenter;
        backLabel.color = Color.white;
        backLabel.text = "回主场景";
        var lrt = backLabel.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        // 左下：仅水滴得分（右图放大约 100%）
        var panel = new GameObject("SideStats");
        panel.transform.SetParent(canvasGo.transform, false);
        var panelRt = panel.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 0f);
        panelRt.anchorMax = new Vector2(0f, 0f);
        panelRt.pivot = new Vector2(0f, 0f);
        panelRt.anchoredPosition = new Vector2(18f, 28f);
        panelRt.sizeDelta = new Vector2(360f, 120f);

        var dropRow = MakeIconNumRow(panel.transform, "DropRow", 8f, iconSize: 96f, fontSize: 72);
        var dropIcon = dropRow.transform.Find("Icon").GetComponent<Image>();
        dropIcon.sprite = _dropSprite;
        dropIcon.color = new Color(0.55f, 0.95f, 1f, 1f);
        _dropIconRt = dropIcon.rectTransform;
        _scoreLabel = dropRow.transform.Find("Num").GetComponent<Text>();

        // 泡内数字（跟随球）— 右图更大
        var cargoGo = new GameObject("Cargo");
        cargoGo.transform.SetParent(canvasGo.transform, false);
        _cargoLabel = cargoGo.AddComponent<Text>();
        _cargoLabel.font = hudFont;
        _cargoLabel.fontSize = 96;
        _cargoLabel.fontStyle = FontStyle.Bold;
        _cargoLabel.alignment = TextAnchor.MiddleCenter;
        _cargoLabel.color = new Color(1f, 1f, 1f, 0.98f);
        _cargoLabel.raycastTarget = false;
        var crt = _cargoLabel.rectTransform;
        crt.sizeDelta = new Vector2(160f, 160f);
        _cargoLabel.text = "0";

        // 瞄准阶段：看视频 +1 球（stub）
        _aimVideoBtn = MakeHudButton(canvasGo.transform, "AimVideo", "看视频 +1球",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-24f, 28f), new Vector2(220f, 56f), OnAimVideoPlus,
            new Color(0.2f, 0.48f, 0.62f, 0.95f));

        BuildSettlePanel(canvasGo.transform);
        BuildPickPanel(canvasGo.transform);

        RefreshSideHud();
        UpdateCargoLabels();
        RefreshVideoButtons();
    }

    GameObject MakeIconNumRow(Transform parent, string name, float y, float iconSize = 52f, int fontSize = 42)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent, false);
        var rt = row.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(340f, Mathf.Max(56f, iconSize + 8f));

        var iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(row.transform, false);
        var icon = iconGo.AddComponent<Image>();
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        var irt = icon.rectTransform;
        irt.anchorMin = new Vector2(0f, 0.5f);
        irt.anchorMax = new Vector2(0f, 0.5f);
        irt.pivot = new Vector2(0f, 0.5f);
        irt.anchoredPosition = new Vector2(0f, 0f);
        irt.sizeDelta = new Vector2(iconSize, iconSize);

        var numGo = new GameObject("Num");
        numGo.transform.SetParent(row.transform, false);
        var num = numGo.AddComponent<Text>();
        num.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        num.fontStyle = FontStyle.Bold;
        num.fontSize = fontSize;
        num.alignment = TextAnchor.MiddleLeft;
        num.color = new Color(0.95f, 0.98f, 1f, 1f);
        num.raycastTarget = false;
        num.text = "0";
        var nrt = num.rectTransform;
        nrt.anchorMin = new Vector2(0f, 0f);
        nrt.anchorMax = new Vector2(1f, 1f);
        nrt.offsetMin = new Vector2(iconSize + 14f, 0f);
        nrt.offsetMax = new Vector2(0f, 0f);
        return row;
    }

    void BuildPickPanel(Transform canvas)
    {
        _pickRoot = new GameObject("PickPanel");
        _pickRoot.transform.SetParent(canvas, false);
        var dim = _pickRoot.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.06f, 0.1f, 0.7f);
        dim.raycastTarget = true;
        var dimRt = dim.rectTransform;
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;

        var card = new GameObject("Card");
        card.transform.SetParent(_pickRoot.transform, false);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.06f, 0.16f, 0.24f, 0.96f);
        cardImg.raycastTarget = true;
        var cardRt = cardImg.rectTransform;
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(620f, 460f);

        var title = MakeHudText(card.transform, "Title", "三选一 · 挂技能", 36);
        title.alignment = TextAnchor.MiddleCenter;
        var tr = title.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = new Vector2(0f, -24f);
        tr.sizeDelta = new Vector2(0f, 48f);

        _pickHint = MakeHudText(card.transform, "Hint", "选技能后：白虚线圈可摆放，灰虚线已占用不可再挂", 20);
        _pickHint.alignment = TextAnchor.MiddleCenter;
        _pickHint.color = new Color(0.7f, 0.86f, 0.94f, 0.95f);
        var hr = _pickHint.rectTransform;
        hr.anchorMin = new Vector2(0f, 1f);
        hr.anchorMax = new Vector2(1f, 1f);
        hr.pivot = new Vector2(0.5f, 1f);
        hr.anchoredPosition = new Vector2(0f, -78f);
        hr.sizeDelta = new Vector2(-40f, 40f);

        MakePickSkillBtn(card.transform, PegSkill.Split, "分裂泡", "碰撞后复制一个气泡", new Vector2(-190f, -40f),
            new Color(0.2f, 0.55f, 0.48f, 1f));
        MakePickSkillBtn(card.transform, PegSkill.Drop, "加水滴", "碰撞后泡内水滴 +1", new Vector2(0f, -40f),
            new Color(0.55f, 0.42f, 0.12f, 1f));
        MakePickSkillBtn(card.transform, PegSkill.Suck, "吸垃圾", "撞 5 次吸光全场垃圾", new Vector2(190f, -40f),
            new Color(0.42f, 0.28f, 0.55f, 1f));

        _pickRoot.SetActive(false);
    }

    void MakePickSkillBtn(Transform parent, PegSkill skill, string title, string desc, Vector2 pos, Color col)
    {
        var go = new GameObject("Pick_" + skill);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = col;
        img.raycastTarget = true;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(170f, 220f);
        var sk = skill;
        go.AddComponent<Button>().onClick.AddListener(() => OnPickSkill(sk));

        var t = MakeHudText(go.transform, "Title", title, 26);
        t.alignment = TextAnchor.UpperCenter;
        var tr = t.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = new Vector2(0f, -16f);
        tr.sizeDelta = new Vector2(-12f, 40f);

        var d = MakeHudText(go.transform, "Desc", desc, 18);
        d.alignment = TextAnchor.UpperCenter;
        d.color = new Color(0.9f, 0.95f, 1f, 0.9f);
        var dr = d.rectTransform;
        dr.anchorMin = new Vector2(0f, 0f);
        dr.anchorMax = new Vector2(1f, 1f);
        dr.offsetMin = new Vector2(10f, 16f);
        dr.offsetMax = new Vector2(-10f, -60f);
    }

    void ShowPickPanel()
    {
        if (_pickRoot == null) return;
        _picking = true;
        _placing = false;
        _pendingSkill = PegSkill.None;
        SetAimDashesVisible(false);
        if (_aimVideoBtn != null) _aimVideoBtn.SetActive(false);
        _pickRoot.SetActive(true);
        EnsureAudio()?.Ui();
    }

    void HidePickPanel()
    {
        if (_pickRoot != null) _pickRoot.SetActive(false);
        _picking = false;
    }

    void OnPickSkill(PegSkill skill)
    {
        if (!_picking || skill == PegSkill.None) return;
        EnsureAudio()?.Ui();
        _pendingSkill = skill;
        HidePickPanel();
        BeginPlaceMode();
    }

    void BeginPlaceMode()
    {
        _placing = true;
        _glowPulse = 0f;
        SetAimDashesVisible(false);
        if (_ball != null) _ball.gameObject.SetActive(false);
        EnsurePlaceRings();
        RefreshPlaceRings(true);
        ApplyPlaceGlow(true);
        EnsureAudio()?.Ui();
    }

    void EndPlaceMode()
    {
        _placing = false;
        _pendingSkill = PegSkill.None;
        RefreshPlaceRings(false);
        ApplyPlaceGlow(false);
        if (_ball != null) _ball.gameObject.SetActive(true);
        PlaceBallReady();
        UpdateAimLine();
        RefreshVideoButtons();
    }

    void EnsurePlaceRings()
    {
        if (_pegs == null || _root == null) return;
        if (_placeRingWhite == null)
            _placeRingWhite = MakeColorMat(new Color(1f, 1f, 1f, 0.92f));
        if (_placeRingGray == null)
            _placeRingGray = MakeColorMat(new Color(0.42f, 0.44f, 0.48f, 0.7f));

        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].PlaceRing != null) continue;
            var root = new GameObject("PlaceRing").transform;
            root.SetParent(_root, false);
            root.localPosition = new Vector3(_pegs[i].Pos.x, _pegs[i].Pos.y, -0.12f);
            for (int s = 0; s < PlaceRingSeg; s++)
            {
                if ((s & 1) != 0) continue; // 虚线：隔一段画一段
                float ang = s * Mathf.PI * 2f / PlaceRingSeg;
                var dash = SleepBugPrims.Cube("RingDash", _placeRingWhite);
                dash.transform.SetParent(root, false);
                dash.transform.localPosition = new Vector3(Mathf.Cos(ang) * PlaceRingR, Mathf.Sin(ang) * PlaceRingR, 0f);
                dash.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                dash.transform.localScale = new Vector3(0.07f, 0.028f, 0.02f);
            }
            root.gameObject.SetActive(false);
            _pegs[i].PlaceRing = root;
        }
    }

    void RefreshPlaceRings(bool show)
    {
        if (_pegs == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].PlaceRing == null) continue;
            _pegs[i].PlaceRing.gameObject.SetActive(show);
            if (!show) continue;
            bool free = _pegs[i].Skill == PegSkill.None;
            var mat = free ? _placeRingWhite : _placeRingGray;
            SetPlaceRingMaterial(_pegs[i].PlaceRing, mat);
            // 白虚线半径减半；灰圈（已占用）保持原大小
            float sc = free ? 0.5f : 0.92f;
            _pegs[i].PlaceRing.localScale = Vector3.one * sc;
        }
    }

    static void SetPlaceRingMaterial(Transform ring, Material mat)
    {
        if (ring == null || mat == null) return;
        for (int i = 0; i < ring.childCount; i++)
        {
            var mr = ring.GetChild(i).GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
        }
    }

    void ApplyPlaceGlow(bool on)
    {
        if (_pegs == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].Mr == null) continue;
            if (on)
            {
                // 仅空柱发光；已有技能保持原色 + 灰圈
                if (_pegs[i].Skill == PegSkill.None && _cylMatGlow != null)
                    _pegs[i].Mr.sharedMaterial = _cylMatGlow;
                else
                {
                    var mat = _pegs[i].Mat != null ? _pegs[i].Mat : _cylMat;
                    _pegs[i].Mr.sharedMaterial = mat;
                }
            }
            else
            {
                var mat = _pegs[i].Mat != null ? _pegs[i].Mat : _cylMat;
                _pegs[i].Mr.sharedMaterial = mat;
            }
        }
    }

    void TickPlaceGlow()
    {
        if (!_placing || _pegs == null || _cylMatGlow == null) return;
        _glowPulse += Time.deltaTime * 3.2f;
        float a = 0.55f + 0.35f * (0.5f + 0.5f * Mathf.Sin(_glowPulse));
        var c = new Color(0.45f, 0.95f, 1f, a);
        if (_cylMatGlow.HasProperty("_BaseColor")) _cylMatGlow.SetColor("_BaseColor", c);
        if (_cylMatGlow.HasProperty("_Color")) _cylMatGlow.SetColor("_Color", c);
        _cylMatGlow.color = c;

        // 白虚线圈轻微脉动
        if (_placeRingWhite != null)
        {
            float wa = 0.75f + 0.2f * (0.5f + 0.5f * Mathf.Sin(_glowPulse * 1.15f));
            var wc = new Color(1f, 1f, 1f, wa);
            if (_placeRingWhite.HasProperty("_BaseColor")) _placeRingWhite.SetColor("_BaseColor", wc);
            if (_placeRingWhite.HasProperty("_Color")) _placeRingWhite.SetColor("_Color", wc);
            _placeRingWhite.color = wc;
        }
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
        EnsureAudio()?.PlayDrop(0.55f);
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
        _settleRoot = new GameObject("SettlePanel");
        _settleRoot.transform.SetParent(canvas, false);
        var dim = _settleRoot.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.06f, 0.1f, 0.72f);
        dim.raycastTarget = true;
        var dimRt = dim.rectTransform;
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;

        var card = new GameObject("Card");
        card.transform.SetParent(_settleRoot.transform, false);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.06f, 0.16f, 0.24f, 0.96f);
        cardImg.raycastTarget = true;
        var cardRt = cardImg.rectTransform;
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = Vector2.zero;
        cardRt.sizeDelta = new Vector2(560f, 480f);

        var title = MakeHudText(card.transform, "Title", "本场结算", 40);
        title.alignment = TextAnchor.MiddleCenter;
        var tr = title.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = new Vector2(0f, -28f);
        tr.sizeDelta = new Vector2(0f, 56f);

        var iconGo = new GameObject("DropIcon");
        iconGo.transform.SetParent(card.transform, false);
        var icon = iconGo.AddComponent<Image>();
        icon.sprite = _dropSprite;
        icon.color = new Color(0.55f, 0.95f, 1f, 1f);
        icon.raycastTarget = false;
        var irt = icon.rectTransform;
        irt.anchorMin = new Vector2(0.5f, 0.5f);
        irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.pivot = new Vector2(1f, 0.5f);
        irt.anchoredPosition = new Vector2(-12f, 70f);
        irt.sizeDelta = new Vector2(64f, 64f);

        _settleScore = MakeHudText(card.transform, "ScoreNum", "0", 72);
        _settleScore.alignment = TextAnchor.MiddleLeft;
        var sr = _settleScore.rectTransform;
        sr.anchorMin = new Vector2(0.5f, 0.5f);
        sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.pivot = new Vector2(0f, 0.5f);
        sr.anchoredPosition = new Vector2(12f, 70f);
        sr.sizeDelta = new Vector2(220f, 80f);

        _settleHint = MakeHudText(card.transform, "Hint", "本场水滴 +0", 24);
        _settleHint.alignment = TextAnchor.MiddleCenter;
        _settleHint.color = new Color(0.7f, 0.86f, 0.94f, 0.95f);
        var hr = _settleHint.rectTransform;
        hr.anchorMin = new Vector2(0f, 0.5f);
        hr.anchorMax = new Vector2(1f, 0.5f);
        hr.pivot = new Vector2(0.5f, 0.5f);
        hr.anchoredPosition = new Vector2(0f, 0f);
        hr.sizeDelta = new Vector2(-40f, 40f);

        _settleVideoBtn = MakeSettleBtn(card.transform, "SettleVideo", "看视频再打1球", new Vector2(0f, 120f), OnSettleVideoPlus, primary: true);
        MakeSettleBtn(card.transform, "Replay", "再来一局", new Vector2(0f, 50f), OnSettleReplay, primary: true);
        MakeSettleBtn(card.transform, "Back", "回主场景", new Vector2(0f, 18f), OnSettleBack, primary: false);

        _settleRoot.SetActive(false);
    }

    GameObject MakeHudButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchored, Vector2 size, UnityEngine.Events.UnityAction onClick, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = true;
        var rt = img.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchored;
        rt.sizeDelta = size;
        go.AddComponent<Button>().onClick.AddListener(onClick);
        var t = MakeHudText(go.transform, "T", label, 22);
        t.alignment = TextAnchor.MiddleCenter;
        var tr = t.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        return go;
    }

    GameObject MakeSettleBtn(Transform parent, string name, string label, Vector2 anchored, UnityEngine.Events.UnityAction onClick, bool primary)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = primary
            ? new Color(0.18f, 0.55f, 0.72f, 1f)
            : new Color(0.12f, 0.28f, 0.36f, 0.95f);
        img.raycastTarget = true;
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = anchored;
        rt.sizeDelta = new Vector2(360f, 64f);
        go.AddComponent<Button>().onClick.AddListener(onClick);

        var t = MakeHudText(go.transform, "T", label, 28);
        t.alignment = TextAnchor.MiddleCenter;
        var tr = t.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        return go;
    }

    Text MakeHudText(Transform parent, string name, string text, int size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        t.text = text;
        t.raycastTarget = false;
        return t;
    }

    void BackToMain()
    {
        EnsureAudio()?.ExitTideBgm();
        if (Application.CanStreamedLevelBeLoaded("SleepBug_Main"))
            SceneManager.LoadScene("SleepBug_Main");
        else
            Debug.LogWarning("Build Settings 里没有 SleepBug_Main。");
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
            if (_pegs[i].Skill != PegSkill.Suck || !_pegs[i].SuckDone)
            {
                if (_pegs[i].Mr != null)
                    _pegs[i].Mr.sharedMaterial = _pegs[i].Mat;
            }
        }
    }

    void PlaceBallReady()
    {
        if (_ball == null) return;
        _ball.localPosition = new Vector3(0f, 1.05f, 0f);
        ResetBallSquash();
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

    void Launch()
    {
        if (_flying || _settling) return;
        if (_ballsLeft <= 0) return;
        if (_shotsUsed >= BallsMax) return;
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
        var flyer = new Flyer
        {
            T = _ball,
            Vel = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * LaunchSpeed,
            RiseAccel = 0f,
            Alive = true,
            IsPrimary = true,
            PegTouch = _pegs != null ? new bool[_pegs.Length] : null,
            Cargo = 0,
            CargoLabel = null
        };
        EnsureFlyerCargoLabel(flyer);
        _flyers.Clear();
        _flyers.Add(flyer);
        _flying = true;
        SetAimDashesVisible(false);
        UpdateCargoLabels();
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

    void OnDestroy()
    {
        if (Application.isPlaying)
            EnsureAudio()?.ExitTideBgm();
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
    }
}
