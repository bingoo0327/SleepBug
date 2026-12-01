using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 潮涌井 3D 预览：左右墙 + 白圆柱(下→上 4/3/4/5) + 底部水母吐 JellyGel 球。
/// 物理：仅发射瞬间冲量；之后水平减速；Y 轴持续浮力（气泡感）；撞圆柱加反弹；到顶一回合。
/// </summary>
[ExecuteAlways]
public class TideWellPreview : MonoBehaviour
{
    public const string SceneName = "TideWell";
    const int LayoutVersion = 3;

    const float BallR = 0.2f;
    const float CylR = 0.22f;
    const float CylLen = 0.55f;
    const float BoardW = 3.6f;
    const float BoardH = 6.4f;
    const float LaunchSpeed = 5.8f;
    const float Buoyancy = 2.8f;      // Y 轴持续上升力（不衰减）
    const float DragX = 1.35f;        // 水平减速
    const float DragYExtra = 0.55f;   // 发射多余的 Y 速度慢慢掉，浮力仍在
    const float BounceBoost = 2.4f;   // 撞圆柱额外反弹力
    const float WallRestitution = 0.85f;
    const float AimMaxDeg = 36f;

    struct Peg
    {
        public Vector2 Pos;
        public float Radius;
        public bool Hit;
        public Transform T;
        public MeshRenderer Mr;
        public Material Mat;
    }

    Transform _root;
    Transform _ball;
    Transform _aimLine;
    Transform _jelly;
    Peg[] _pegs;
    Vector2 _vel;
    bool _flying;
    float _aimDeg;
    int _round;
    Text _hud;
    Material _gel;
    Material _boardMat;
    Material _wallMat;
    Material _cylMat;
    Material _aimMat;
    bool _built;
    int _builtVersion = -1;

    void OnEnable()
    {
        if (!_built || _root == null || _builtVersion != LayoutVersion)
            EnsureBuilt(true);
    }

    void Awake()
    {
        if (Application.isPlaying)
            Application.targetFrameRate = 30;
        EnsureBuilt(true);
        if (Application.isPlaying)
            ResetRound(keepRound: false);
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
        var fill = GameObject.Find("TideFillLight");
        if (fill != null)
        {
            if (Application.isPlaying) Destroy(fill);
            else DestroyImmediate(fill);
        }

        BuildWorld();
        if (Application.isPlaying)
            BuildHud();
        _built = true;
        _builtVersion = LayoutVersion;
        PlaceBallReady();
        UpdateAimLine();
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        if (!_flying)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
                Launch();
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                _aimDeg = Mathf.Clamp(_aimDeg - 70f * Time.deltaTime, -AimMaxDeg, AimMaxDeg);
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                _aimDeg = Mathf.Clamp(_aimDeg + 70f * Time.deltaTime, -AimMaxDeg, AimMaxDeg);
            UpdateAimLine();
        }

        if (_hud != null)
        {
            _hud.text = _flying
                ? "回合 " + _round + "/5 · 上升中 · 撞白柱反弹"
                : "回合 " + Mathf.Max(1, _round) + "/5 · 点击发射 · A/D 瞄准";
        }
    }

    void LateUpdate()
    {
        if (!Application.isPlaying || !_flying || _ball == null) return;

        float dt = Time.deltaTime;
        var p = _ball.localPosition;
        var v = new Vector3(_vel.x, _vel.y, 0f);

        // Y：持续浮力（不衰减）；发射冲量带来的多余 Y 慢慢减速
        v.y += Buoyancy * dt;
        if (v.y > Buoyancy * 0.35f)
            v.y -= (v.y - Buoyancy * 0.35f) * DragYExtra * dt;

        // X：减速（发射后水平力衰减）
        v.x *= Mathf.Exp(-DragX * dt);

        p += v * dt;

        // 左右墙
        float halfW = BoardW * 0.5f - BallR;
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
                if (mag >= min) continue;

                var n = mag < 1e-4f ? Vector2.up : d / mag;
                p.x = c.x + n.x * min;
                p.y = c.y + n.y * min;
                float vn = Vector2.Dot(new Vector2(v.x, v.y), n);
                if (vn < 0f)
                {
                    v.x -= 2f * vn * n.x;
                    v.y -= 2f * vn * n.y;
                }
                // 撞柱加一次反弹冲量
                v.x += n.x * BounceBoost;
                v.y += n.y * BounceBoost;

                if (!_pegs[i].Hit)
                {
                    _pegs[i].Hit = true;
                    FlashPeg(i);
                }
            }
        }

        _vel = new Vector2(v.x, v.y);
        _ball.localPosition = new Vector3(p.x, p.y, 0f);

        // 升到顶 = 本回合结束
        if (p.y >= BoardH - BallR - 0.05f)
        {
            _flying = false;
            if (_aimLine != null) _aimLine.gameObject.SetActive(true);
            CancelInvoke(nameof(AutoReset));
            Invoke(nameof(AutoReset), 0.65f);
        }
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

        SetupCamera();
        SetupLight();

        _gel = SleepBugShaders.JellyGel();
        if (_gel == null)
            _gel = Resources.Load<Material>("Materials/M_JellyGel");

        _boardMat = MakeColorMat(new Color(0.03f, 0.12f, 0.22f, 0.95f));
        _wallMat = MakeColorMat(new Color(0.75f, 0.88f, 0.95f, 1f));
        _cylMat = MakeColorMat(new Color(0.92f, 0.97f, 1f, 1f));
        _aimMat = MakeColorMat(new Color(0.45f, 0.9f, 1f, 0.55f));

        // 背板（深海渐变感：略退后）
        var board = SleepBugPrims.Quad("Board", _boardMat);
        board.transform.SetParent(_root, false);
        board.transform.localPosition = new Vector3(0f, BoardH * 0.5f, 0.45f);
        board.transform.localScale = new Vector3(BoardW + 0.8f, BoardH + 0.6f, 1f);

        // 左右墙（示意图白边）
        float wallX = BoardW * 0.5f + 0.08f;
        MakeWall("WallL", new Vector3(-wallX, BoardH * 0.5f, 0f), new Vector3(0.16f, BoardH + 0.2f, 0.7f));
        MakeWall("WallR", new Vector3(wallX, BoardH * 0.5f, 0f), new Vector3(0.16f, BoardH + 0.2f, 0.7f));
        MakeWall("Ceiling", new Vector3(0f, BoardH + 0.1f, 0f), new Vector3(BoardW + 0.4f, 0.12f, 0.5f));

        SpawnCylinders();
        SpawnJellyfish();

        var ballGo = SleepBugPrims.Mesh("WaterBubble", SleepBugPrims.SphereMesh(), _gel);
        ballGo.transform.SetParent(_root, false);
        ballGo.transform.localScale = Vector3.one * (BallR * 2f);
        _ball = ballGo.transform;

        // 瞄准线
        var aim = SleepBugPrims.Cube("AimLine", _aimMat);
        aim.transform.SetParent(_root, false);
        _aimLine = aim.transform;
        _aimLine.localScale = new Vector3(0.04f, 1.6f, 0.04f);
    }

    void MakeWall(string name, Vector3 pos, Vector3 scale)
    {
        var wall = SleepBugPrims.Cube(name, _wallMat);
        wall.transform.SetParent(_root, false);
        wall.transform.localPosition = pos;
        wall.transform.localScale = scale;
    }

    void SpawnCylinders()
    {
        // 下→上：第一排 4、第二排 3、第三排 4、第四排 5
        int[] colsPerRow = { 4, 3, 4, 5 };
        var list = new List<Peg>();
        float y0 = 1.85f;
        float yStep = 1.05f;

        for (int row = 0; row < colsPerRow.Length; row++)
        {
            int cols = colsPerRow[row];
            float y = y0 + row * yStep;
            for (int c = 0; c < cols; c++)
            {
                float t = (c + 1f) / (cols + 1f);
                float x = (t - 0.5f) * (BoardW - 0.55f);

                var go = SleepBugPrims.Mesh("Cyl", SleepBugPrims.CylinderMesh(), _cylMat);
                go.transform.SetParent(_root, false);
                // 圆柱轴朝摄像机（Z），正面看是圆截面
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = new Vector3(CylR * 2f, CylLen, CylR * 2f);
                go.transform.localPosition = new Vector3(x, y, 0f);

                list.Add(new Peg
                {
                    Pos = new Vector2(x, y),
                    Radius = CylR,
                    Hit = false,
                    T = go.transform,
                    Mr = go.GetComponent<MeshRenderer>(),
                    Mat = _cylMat
                });
            }
        }
        _pegs = list.ToArray();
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
            inst.transform.localScale = Vector3.one * 0.55f;
            _jelly = inst.transform;

            // 关掉可能挡操作的碰撞体
            foreach (var col in inst.GetComponentsInChildren<Collider>())
                col.enabled = false;
        }
        else
        {
            // 缺模时凝胶球占位
            var fallback = SleepBugPrims.Mesh("EmitterFallback", SleepBugPrims.SphereMesh(), _gel);
            fallback.transform.SetParent(_root, false);
            fallback.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            fallback.transform.localScale = Vector3.one * 0.7f;
            _jelly = fallback.transform;
        }
    }

    void SetupCamera()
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
        cam.backgroundColor = new Color(0.02f, 0.06f, 0.12f, 1f);
        cam.orthographic = false;
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 80f;
        cam.transform.position = new Vector3(0f, BoardH * 0.42f, -7.6f);
        cam.transform.rotation = Quaternion.Euler(8f, 0f, 0f);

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
        var canvasGo = new GameObject("TidePreviewHud");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        canvasGo.AddComponent<GraphicRaycaster>();

        var textGo = new GameObject("Label");
        textGo.transform.SetParent(canvasGo.transform, false);
        _hud = textGo.AddComponent<Text>();
        _hud.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _hud.fontSize = 22;
        _hud.alignment = TextAnchor.UpperCenter;
        _hud.color = new Color(0.9f, 0.96f, 1f, 0.95f);
        var rt = _hud.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -24f);
        rt.sizeDelta = new Vector2(780f, 64f);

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
        backLabel.font = _hud.font;
        backLabel.fontSize = 18;
        backLabel.alignment = TextAnchor.MiddleCenter;
        backLabel.color = Color.white;
        backLabel.text = "回主场景";
        var lrt = backLabel.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
    }

    void BackToMain()
    {
        if (Application.CanStreamedLevelBeLoaded("SleepBug_Main"))
            SceneManager.LoadScene("SleepBug_Main");
        else
            Debug.LogWarning("Build Settings 里没有 SleepBug_Main。");
    }

    void ResetRound(bool keepRound)
    {
        CancelInvoke(nameof(AutoReset));
        _flying = false;
        _vel = Vector2.zero;
        if (!keepRound) _round = 0;
        PlaceBallReady();
        if (_aimLine != null) _aimLine.gameObject.SetActive(true);
        UpdateAimLine();
        if (_pegs == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            _pegs[i].Hit = false;
            if (_pegs[i].Mr != null)
                _pegs[i].Mr.sharedMaterial = _pegs[i].Mat;
        }
    }

    void PlaceBallReady()
    {
        if (_ball == null) return;
        _ball.localPosition = new Vector3(0f, 1.05f, 0f);
    }

    void UpdateAimLine()
    {
        if (_aimLine == null || _ball == null) return;
        _aimLine.gameObject.SetActive(!_flying);
        float rad = _aimDeg * Mathf.Deg2Rad;
        var dir = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
        float len = 1.7f;
        _aimLine.localPosition = _ball.localPosition + dir * (len * 0.5f);
        _aimLine.localRotation = Quaternion.LookRotation(Vector3.forward, dir);
        _aimLine.localScale = new Vector3(0.045f, len, 0.045f);
    }

    void Launch()
    {
        if (_flying) return;
        if (_round >= 5)
        {
            _round = 0;
            ResetRound(keepRound: false);
        }
        _round++;
        float rad = _aimDeg * Mathf.Deg2Rad;
        // 仅这一下有发射冲量
        _vel = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * LaunchSpeed;
        _flying = true;
        if (_aimLine != null) _aimLine.gameObject.SetActive(false);
    }

    void AutoReset()
    {
        if (_round >= 5)
        {
            if (_hud != null) _hud.text = "5 回合示意结束 · 再点发射重来";
            ResetRound(keepRound: true);
            return;
        }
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
}
