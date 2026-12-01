using UnityEngine;

public class JellyViewController : MonoBehaviour
{
    public const string HoldParam = "Holding"; // 控制器仍保留参数；主玩法已取消长按
    public const string GoParam = "Go";
    public const float RiseMeters = 2f;
    /// <summary>上移位移与 Up 动画对齐的时长（秒）。开局最快匀速，0.8s 起减速，2s 停住。</summary>
    public const float RiseDuration = 2f;
    /// <summary>Charge 目标时长（秒）；动画机按 clip 播完切 Up，此值主要用于音效对齐。</summary>
    public const float ChargeDuration = 1f;
    /// <summary>一次点击总节奏：Charge + Up。</summary>
    public const float ClickCycleDuration = ChargeDuration + RiseDuration; // 3s
    /// <summary>全形态统一视觉缩放（相对 Prefab 根）。不改上浮米数。</summary>
    public const float VisualScale = 0.5f;

    public GameObject jellyPrefab;
    public AnimationClip swimClip;
    /// <summary>水母在视口中的纵向位置（0=底，1=顶）。略大于 0.5 则偏上。</summary>
    public float screenY = 0.52f;
    /// <summary>根节点额外起伏；Idle 动画本身已有起伏，保持很小以免叠成「跳动」。</summary>
    public float breathAmp = 0.06f;
    public float camDistance = 6f;
    public float camFov = 55f;
    /// <summary>相机俯仰角（度）。负值略低头。</summary>
    public float camPitch = -1f;
    /// <summary>相对相机的偏航（度）。模型正脸为 90（侧轴朝向相机）。</summary>
    public float yawDegrees = 90f;

    enum Phase { Idle, Charge, Up }

    const float IdleToChargeBlend = 0.28f; // 仅 CancelPress 急停时用；正常切换走动画机
    /// <summary>Charge 开始后这段时间内忽略再点，避免连点永远重开、上不去。</summary>
    const float ChargeRestartLock = 0.25f;
    const float RestartBlend = 0.2f;
    /// <summary>长按蓄力：Charge 停住后再按住这么久，松手才走 3 倍距离。</summary>
    const float HoldGrace = 0.2f;
    public const float LongRiseMul = 3f;
    /// <summary>正脸朝向玩家的偏航（度）。全形态共用；上浮随机转角可偏离，Idle 一圈内收回。</summary>
    const float FaceYaw = 90f;

    GameObject _instance;
    /// <summary>当前实例形态（启动展示可为 ShuiMu，不必等于 MorphShop.Active）。</summary>
    MorphShop.Form _form;
    Animator _anim;
    Renderer[] _renderers;
    Material _gel;
    Material[] _gels;
    Vector3 _basePos;
    Phase _phase = Phase.Idle;
    bool _upStarted;
    bool _pendingCharge;
    bool _holding;
    bool _chargeSfxPlayed;
    float _breathMix = 1f;
    float _chargeStartedAt = -10f;
    /// <summary>Up→Charge 融合期间为 true，避免仍判在 Up 而重新起跳或瞬移到终点。</summary>
    bool _interruptBlend;
    bool _fingerDown;
    bool _holdCharged;
    bool _holdEmitting;
    float _pressAt = -1f;
    float _chargeFreezeAt = -1f;
    float _riseMul = 1f;
    bool _longRise;
    float _riseYawFrom;
    float _riseYawTo;
    float _bubbleTrailAcc;
    BubbleSystem _bubbles;
    float _riseT;
    float _riseDur;
    MarineSnow _snow;
    Vector3 _riseFrom;
    Vector3 _riseTo;

    public Transform Jelly => _instance != null ? _instance.transform : null;

    /// <param name="formOverride">启动展示等场景强制形态（如普通水母 ShuiMu）；null 用当前装备。</param>
    /// <param name="randomIdlePhase">Idle 循环随机起点，避免每次开局同一帧。</param>
    public void Spawn(string formOverride = null, bool randomIdlePhase = true)
    {
        MorphShop.EnsureLoaded();
        var form = string.IsNullOrEmpty(formOverride) ? MorphShop.Active : MorphShop.Find(formOverride);
        if (string.IsNullOrEmpty(form.Id))
            form = MorphShop.Active;
        _form = form;

        _instance = FindExistingJelly();
        if (_instance == null || (!string.IsNullOrEmpty(formOverride) && _instance.name != form.Id))
        {
            if (_instance != null)
            {
                Object.Destroy(_instance);
                _instance = null;
            }
            var prefab = Resources.Load<GameObject>(form.Prefab);
            if (prefab == null) prefab = jellyPrefab;
            if (prefab == null)
                prefab = Resources.Load<GameObject>(SleepBugAssets.JellyPrefab);
            if (prefab == null)
            {
                Debug.LogError("找不到水母 Prefab：" + form.Prefab +
                               "。菜单：SleepBug → 创建水母 Prefab");
                return;
            }
            jellyPrefab = prefab;
            _instance = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        }

        _instance.name = form.Id;
        _instance.transform.rotation = Quaternion.Euler(0f, FaceYaw, 0f);
        yawDegrees = FaceYaw;
        float scaleMul = form.ScaleMul > 0.01f ? form.ScaleMul : 1f;
        float scale = VisualScale * scaleMul;
        _instance.transform.localScale = Vector3.one * scale;
        Debug.Log("运行时水母：" + PrefabPath(_instance) + "  form=" + form.Id + "  scale=" + scale +
                  (scaleMul < 0.999f || scaleMul > 1.001f ? " (mul=" + scaleMul + ")" : "") +
                  "  UseGel=" + form.UseGel +
                  "  Animator=" +
                  (_instance.GetComponentInChildren<Animator>()?.runtimeAnimatorController != null
                      ? _instance.GetComponentInChildren<Animator>().runtimeAnimatorController.name
                      : "无"));

        _basePos = _instance.transform.position;
        ApplySkinMaterial();
        BindAnimator(randomIdlePhase);
        // 非凝胶不挂 SoftGlow 片；辉光靠材质 HDR → Global Volume Bloom
        if (_instance != null)
            JellyGlowHalo.StripFrom(_instance.transform);
        FollowCamera();
    }

    /// <summary>启动展示期：强制 Idle 循环（随机相位），不进入 Charge/Up。</summary>
    public void PlayAmbientIdle(bool randomPhase = true)
    {
        if (_anim == null || _anim.runtimeAnimatorController == null) return;
        _anim.ResetTrigger(GoParam);
        _anim.SetBool(HoldParam, false);
        float n = randomPhase ? Random.value : 0f;
        _anim.Play("Idle", 0, n);
        _phase = Phase.Idle;
        _upStarted = false;
        _pendingCharge = false;
        _holding = false;
        _chargeSfxPlayed = false;
        _breathMix = 1f;
    }

    /// <summary>商城装备后：保持当前位置，换成当前形态 Prefab。</summary>
    public void RespawnEquipped()
    {
        var keep = _basePos;
        CleanupGels();
        if (_instance != null)
        {
            Object.Destroy(_instance);
            _instance = null;
        }
        _anim = null;
        SleepBugAudio.I?.StopAnimSfx();
        Spawn();
        if (_instance != null)
        {
            _basePos = keep;
            _instance.transform.position = keep;
        }
    }

    void CleanupGels()
    {
        if (_gels != null)
        {
            for (int i = 0; i < _gels.Length; i++)
            {
                if (_gels[i] != null) Object.Destroy(_gels[i]);
            }
            _gels = null;
        }
        _gel = null;
    }

    static GameObject FindExistingJelly()
    {
        // 清掉旧角色，保证每次都按 SleepBugAssets 当前 Prefab 生成
        DestroyIfExists("MoonJelly_An01");
        DestroyIfExists("MoonJelly");
        DestroyIfExists("ShuiMu");
        DestroyIfExists("MoonJellyfish_01");
        DestroyIfExists("Zhangyu");
        DestroyIfExists("Pangxie");
        DestroyIfExists("PacificSeaNettle");
        DestroyIfExists("Chrysaora");
        DestroyIfExists("SpotJelly");
        DestroyIfExists("FriedEggJelly");
        DestroyIfExists("CannonJelly");
        DestroyIfExists("CrownJelly");
        DestroyIfExists("GoldenJelly");
        return null;
    }

    static void DestroyIfExists(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) Object.Destroy(go);
    }

    static string PrefabPath(GameObject go)
    {
        var src = go;
#if UNITY_EDITOR
        src = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(go) ?? go;
        var path = UnityEditor.AssetDatabase.GetAssetPath(src);
        if (!string.IsNullOrEmpty(path)) return path;
#endif
        return go.name;
    }

    void ApplySkinMaterial()
    {
        // 必须用当前实例形态（Loading/Cover 强制 ShuiMu），不能用 MorphShop.Active
        if (_form.UseGel)
            ApplyGelMaterial();
        else
            ApplyOpaqueLitMaterial();
    }

    void ApplyGelMaterial()
    {
        var fallback = SleepBugShaders.JellyGel();
        if (fallback == null) return;
        var formGel = LoadFormMaterial(_form, "Gel");
        _renderers = _instance.GetComponentsInChildren<Renderer>();
        var list = new System.Collections.Generic.List<Material>(_renderers.Length);
        int kept = 0;
        int fromForm = 0;
        foreach (var r in _renderers)
        {
            if (r.CompareTag("Untagged") && r.gameObject.name.StartsWith("JellyGlow"))
                continue;

            var src = r.sharedMaterials;
            var mats = new Material[Mathf.Max(1, src != null ? src.Length : 0)];
            for (int i = 0; i < mats.Length; i++)
            {
                Material gel;
                if (src != null && i < src.Length && SleepBugShaders.IsSleepBugJellyShader(src[i]))
                {
                    gel = new Material(src[i]);
                    kept++;
                }
                else if (formGel != null)
                {
                    gel = new Material(formGel);
                    fromForm++;
                }
                else
                    gel = new Material(fallback);
                SoftenOverlappingGel(gel, r.gameObject.name);
                mats[i] = gel;
                list.Add(gel);
            }
            r.sharedMaterials = mats;
        }
        _gels = list.ToArray();
        if (_gels.Length > 0) _gel = _gels[0];
        Debug.Log("水母凝胶材质就绪 form=" + _form.Id + " meshes=" + list.Count +
                  " 保留Prefab槽=" + kept + " 形态专属=" + fromForm +
                  "（调色改 Resources/Characters/<Name>/M_*Gel；通用兜底 Materials/M_JellyGel）");
        Object.Destroy(fallback);
    }

    /// <summary>普通不透明贴图材质（小章鱼等）：深海无强光，用 Unlit 显色，不走 JellyGel。</summary>
    void ApplyOpaqueLitMaterial()
    {
        var formLit = LoadFormMaterial(_form, "Lit");
        Texture2D formTex = null;
        if (!string.IsNullOrEmpty(_form.Prefab))
        {
            int slash = _form.Prefab.LastIndexOf('/');
            if (slash > 0)
            {
                string folder = _form.Prefab.Substring(0, slash);
                string leaf = _form.Prefab.Substring(slash + 1);
                formTex = Resources.Load<Texture2D>(folder + "/" + leaf + "_Base_color");
            }
        }

        _renderers = _instance.GetComponentsInChildren<Renderer>();
        var list = new System.Collections.Generic.List<Material>(_renderers.Length);
        int fromForm = 0;
        int kept = 0;
        foreach (var r in _renderers)
        {
            if (r.gameObject.name.StartsWith("JellyGlow"))
                continue;

            var src = r.sharedMaterials;
            var mats = new Material[Mathf.Max(1, src != null ? src.Length : 0)];
            for (int i = 0; i < mats.Length; i++)
            {
                Material m;
                if (formLit != null)
                {
                    m = new Material(formLit);
                    fromForm++;
                }
                else if (src != null && i < src.Length && src[i] != null
                         && !SleepBugShaders.IsSleepBugJellyShader(src[i]))
                {
                    m = new Material(src[i]);
                    kept++;
                }
                else
                {
                    var sh = Shader.Find("SleepBug/CharacterGlow")
                             ?? Shader.Find("Universal Render Pipeline/Unlit")
                             ?? Shader.Find("Unlit/Texture");
                    m = new Material(sh);
                }

                EnsureOpaqueAlbedo(m, formTex, src != null && i < src.Length ? src[i] : null);
                mats[i] = m;
                list.Add(m);
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        _gels = list.ToArray();
        if (_gels.Length > 0) _gel = _gels[0];
        Debug.Log("形态普通材质就绪 form=" + _form.Id + " meshes=" + list.Count +
                  " Lit=" + fromForm + " 保留Prefab=" + kept +
                  "（调色改 Resources/Characters/<Name>/M_*Lit；深海用 Unlit）");
    }

    static void EnsureOpaqueAlbedo(Material m, Texture2D formTex, Material prefabSlot)
    {
        if (m == null) return;

        Texture tex = null;
        if (m.HasProperty("_BaseMap")) tex = m.GetTexture("_BaseMap");
        if (tex == null && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
        if (tex == null && prefabSlot != null)
        {
            if (prefabSlot.HasProperty("_BaseMap")) tex = prefabSlot.GetTexture("_BaseMap");
            if (tex == null && prefabSlot.HasProperty("_MainTex")) tex = prefabSlot.GetTexture("_MainTex");
            if (tex == null) tex = prefabSlot.mainTexture;
        }
        if (tex == null) tex = formTex;

        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
    }

    /// <summary>
    /// Prefab 若被 FBX 重导入刷成 URP Lit，运行时仍拉回该形态的 M_*Gel / M_*Lit。
    /// </summary>
    static Material LoadFormMaterial(MorphShop.Form form, string suffix)
    {
        if (string.IsNullOrEmpty(form.Prefab)) return null;
        int slash = form.Prefab.LastIndexOf('/');
        if (slash <= 0) return null;
        string folder = form.Prefab.Substring(0, slash);
        string leaf = form.Prefab.Substring(slash + 1);
        var path = folder + "/M_" + leaf + suffix;
        return Resources.Load<Material>(path);
    }

    /// <summary>
    /// Chrysaora 等：多层半透明会叠出网格。背面剔除 + 圆滑法线，内层更透、触手后画。
    /// 月光单层不受影响（名称不含 pSphere/pCylinder）。
    /// </summary>
    static void SoftenOverlappingGel(Material gel, string objName)
    {
        if (gel == null || objName == null) return;
        var n = objName.ToLowerInvariant();
        bool tentacle = n.Contains("cylinder") || n.Contains("tent");
        bool innerBell = (n.Contains("sphere") && !n.Contains("sphere1")) ||
                         n.Contains("sphere2") || n.Contains("sphere3") || n.Contains("sphere4");
        bool layered = tentacle || n.Contains("sphere") || n.Contains("pcylinder") || n.Contains("psphere");
        if (!layered) return;

        gel.SetFloat("_Cull", 2f);
        gel.SetFloat("_NormalSmooth", tentacle ? 0.55f : 0.72f);
        if (gel.HasProperty("_FresnelIntensity"))
            gel.SetFloat("_FresnelIntensity", Mathf.Min(gel.GetFloat("_FresnelIntensity"), 1.15f));
        if (gel.HasProperty("_FresnelPower"))
            gel.SetFloat("_FresnelPower", Mathf.Max(gel.GetFloat("_FresnelPower"), 2.8f));

        if (tentacle)
        {
            gel.renderQueue = 3002;
            if (gel.HasProperty("_Alpha"))
                gel.SetFloat("_Alpha", Mathf.Min(gel.GetFloat("_Alpha"), 0.42f));
        }
        else if (innerBell)
        {
            gel.renderQueue = 3001;
            if (gel.HasProperty("_Alpha"))
                gel.SetFloat("_Alpha", Mathf.Min(gel.GetFloat("_Alpha") * 0.45f, 0.28f));
            if (gel.HasProperty("_BaseIntensity"))
                gel.SetFloat("_BaseIntensity", gel.GetFloat("_BaseIntensity") * 0.7f);
        }
        else
        {
            gel.renderQueue = 3000;
            if (gel.HasProperty("_Alpha"))
                gel.SetFloat("_Alpha", Mathf.Min(gel.GetFloat("_Alpha"), 0.4f));
        }
    }

    void BindAnimator(bool randomIdlePhase = true)
    {
        _anim = _instance.GetComponentInChildren<Animator>();
        if (_anim == null) _anim = _instance.AddComponent<Animator>();
        _anim.applyRootMotion = false;
        _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _anim.speed = 1f;
        if (_anim.runtimeAnimatorController == null)
        {
            var form = !string.IsNullOrEmpty(_form.Id) ? _form : MorphShop.Find(_instance != null ? _instance.name : null);
            if (string.IsNullOrEmpty(form.Id)) form = MorphShop.Active;
            var ctrl = Resources.Load<RuntimeAnimatorController>(form.Controller);
            if (ctrl == null) ctrl = Resources.Load<RuntimeAnimatorController>(SleepBugAssets.JellyController);
            if (ctrl != null) _anim.runtimeAnimatorController = ctrl;
        }
        if (_anim.runtimeAnimatorController == null)
            Debug.LogWarning("水母没有 Animator Controller。菜单：SleepBug → 挂载水母三态动画");
        else
        {
            float n = randomIdlePhase ? Random.value : 0f;
            _anim.Play("Idle", 0, n);
        }
        _phase = Phase.Idle;
        _upStarted = false;
        _pendingCharge = false;
        _holding = false;
        _chargeSfxPlayed = false;
        if (_anim != null && _anim.runtimeAnimatorController != null)
        {
            _anim.ResetTrigger(GoParam);
            _anim.SetBool(HoldParam, false);
        }
        _breathMix = 1f;
    }

    public bool CanAcceptClick()
    {
        if (_instance == null) return false;
        // Up：全程可打断，停在当前高度后重开
        if (_phase == Phase.Up && _upStarted)
            return true;
        // Charge / 打断融合中：开头 0.25s 忽略，之后重开
        if (_phase == Phase.Charge || _interruptBlend)
            return Time.time >= _chargeStartedAt + ChargeRestartLock;
        if (_pendingCharge || _holding || _phase != Phase.Idle)
            return false;
        // 无 Animator / 无 Controller 时仍允许点击（微信包曾出现 Controller 丢失导致全屏点不动）
        if (_anim == null || _anim.runtimeAnimatorController == null)
            return true;
        var st = _anim.GetCurrentAnimatorStateInfo(0);
        return st.IsName("Idle") && !_anim.IsInTransition(0);
    }

    public bool TryClick()
    {
        return TryClick(Input.mousePosition);
    }

    bool HasAnim => _anim != null && _anim.runtimeAnimatorController != null;

    void SetHold(bool v)
    {
        if (HasAnim) _anim.SetBool(HoldParam, v);
    }

    /// <summary>单击：Idle 发 Go。Charge（0.25s 后）或 Up 中再点则停在当前高度并重开 Charge。</summary>
    public bool TryClick(Vector3 screenPos)
    {
        if (!CanAcceptClick()) return false;
        if (_phase == Phase.Up || _phase == Phase.Charge || _interruptBlend)
            return RestartPulse(screenPos);

        _holding = false;
        SetHold(false);
        _pendingCharge = true;
        _upStarted = false;
        _chargeSfxPlayed = false;
        PulseAt(ScreenToWorld(screenPos));
        return true;
    }

    /// <summary>
    /// 播放中再点：Up 把当前高度记成新起点（不补完、不回退）；
    /// 然后用约 0.2s 从当前姿势融回 Charge 开头，再完整播 Charge→Up。
    /// </summary>
    bool RestartPulse(Vector3 screenPos)
    {
        bool rising = _phase == Phase.Up || (HasAnim && IsAnimInOrEntering("Up") && _upStarted);
        if (rising && _instance != null)
        {
            _basePos = _instance.transform.position;
            _longRise = false;
            _snow?.EndRise();
            EndHoldParticles();
            SleepBugAudio.I?.StopAnimSfx();
            _interruptBlend = true;
        }
        else
            _interruptBlend = HasAnim && IsAnimInOrEntering("Up");

        _phase = Phase.Charge;
        _pendingCharge = false;
        _upStarted = false;
        _holding = false;
        SetHold(false);
        _chargeSfxPlayed = true;
        _chargeStartedAt = Time.time;

        if (HasAnim)
        {
            bool sameCharge = _anim.GetCurrentAnimatorStateInfo(0).IsName("Charge")
                              && !_anim.IsInTransition(0);
            _anim.SetBool(HoldParam, false);
            _anim.ResetTrigger(GoParam);
            if (sameCharge)
            {
                // 同状态 CrossFade 在 2022 上经常不重入，走控制器 Charge→Charge（Go）
                _anim.SetTrigger(GoParam);
            }
            else
                _anim.CrossFadeInFixedTime("Charge", RestartBlend, 0, 0f);
        }

        SleepBugAudio.I?.PlayCharge(ChargeDuration);
        PulseAt(ScreenToWorld(screenPos));
        return true;
    }

    /// <summary>已废弃长按；保留接口以免旧调用报错，行为等同 TryClick。</summary>
    public bool TryBeginHold(Vector3 screenPos) => TryClick(screenPos);

    /// <summary>按下：开始 Charge，并按住不自动进 Up。播放中再按则按短按打断规则重开。</summary>
    public bool BeginHold(Vector3 screenPos)
    {
        if (_instance == null || _fingerDown) return _fingerDown;
        bool busy = _phase == Phase.Up || _phase == Phase.Charge || _interruptBlend;
        if (busy)
        {
            if (!CanAcceptClick()) return false;
            RestartPulse(screenPos);
        }
        else
        {
            if (!CanAcceptClick()) return false;
            _pendingCharge = true;
            _upStarted = false;
            _chargeSfxPlayed = false;
            PulseAt(ScreenToWorld(screenPos));
        }

        _fingerDown = true;
        _holdCharged = false;
        _holdEmitting = false;
        _pressAt = Time.time;
        _chargeFreezeAt = -1f;
        _riseMul = 1f;
        _holding = true;
        SetHold(true);
        return true;
    }

    /// <summary>
    /// 松手：停蓄力粒子并进入 Up。
    /// 返回本次深度（米）。未蓄满 = 短按；Charge 结束后再按住 HoldGrace = 3 倍。
    /// </summary>
    public float ReleaseHold()
    {
        if (!_fingerDown && !_holding) return 0f;
        _fingerDown = false;
        _holding = false;
        SetHold(false);
        EndHoldParticles();

        bool charged = _holdCharged;
        _holdCharged = false;
        _chargeFreezeAt = -1f;
        _riseMul = charged ? LongRiseMul : 1f;

        bool chargeStillPlaying = _phase == Phase.Charge && !ChargeFrozen();
        if (chargeStillPlaying || charged || _phase == Phase.Charge)
            CrossFadeUp();

        float meters = DriftSystem.Instance != null ? DriftSystem.Instance.ShortTapMeters : 0.25f;
        return meters * _riseMul;
    }

    public void BeginHold() { BeginHold(Input.mousePosition); }

    public void EndHold()
    {
        ReleaseHold();
    }

    /// <summary>点到垃圾等：取消本段点击，不进入上浮。
    /// 已在 Idle 且未启动 Charge 时不重切动画，避免点垃圾时水母抖一下。</summary>
    public void CancelPress()
    {
        _holding = false;
        bool wasBusy = _pendingCharge || _phase == Phase.Charge || _phase == Phase.Up;
        _pendingCharge = false;
        _upStarted = false;
        _chargeSfxPlayed = false;
        _interruptBlend = false;
        _fingerDown = false;
        _holdCharged = false;
        _holdEmitting = false;
        _pressAt = -1f;
        _chargeFreezeAt = -1f;
        _riseMul = 1f;
        EndHoldParticles();
        SetHold(false);
        if (!wasBusy)
            return;

        _phase = Phase.Idle;
        if (HasAnim)
        {
            _anim.ResetTrigger(GoParam);
            _anim.speed = 1f;
            _anim.CrossFadeInFixedTime("Idle", IdleToChargeBlend * 0.5f, 0, 0f);
        }
        SleepBugAudio.I?.StopAnimSfx();
        _snow?.EndRise();
    }

    public void TapPulse() { TryClick(); }

    public bool CanPlayPulse()
    {
        return CanAcceptClick();
    }

    public void Pulse()
    {
        PulseAt(Jelly != null ? Jelly.position : Vector3.zero);
    }

    public void PulseAt(Vector3 worldPos)
    {
        SleepBugAudio.I?.Pulse(false);
        FindObjectOfType<BubbleSystem>()?.BurstAt(worldPos);
        if (_snow == null) _snow = FindObjectOfType<MarineSnow>();
        if (_snow != null && _instance != null)
            _snow.BurstAround(_instance.transform.position);
    }

    void EndHoldParticles()
    {
        if (_snow == null) _snow = FindObjectOfType<MarineSnow>();
        _snow?.EndHoldEmit();
    }

    bool ChargeFrozen()
    {
        if (!HasAnim || _anim.IsInTransition(0)) return false;
        var st = _anim.GetCurrentAnimatorStateInfo(0);
        return st.IsName("Charge") && st.normalizedTime >= 0.98f;
    }

    void TickHold()
    {
        if (!_fingerDown) return;
        // 按住超过短按窗口就持续冒海雪；松手在 ReleaseHold 里停
        if (!_holdEmitting && _pressAt > 0f && Time.time >= _pressAt + HoldGrace)
        {
            _holdEmitting = true;
            if (_snow == null) _snow = FindObjectOfType<MarineSnow>();
            _snow?.BeginHoldEmit();
        }
        else if (_holdEmitting)
        {
            if (_snow == null) _snow = FindObjectOfType<MarineSnow>();
            _snow?.BeginHoldEmit();
        }

        if (_phase != Phase.Charge || !ChargeFrozen()) return;
        if (_chargeFreezeAt < 0f)
            _chargeFreezeAt = Time.time;
        if (!_holdCharged && Time.time >= _chargeFreezeAt + HoldGrace)
            _holdCharged = true;
    }

    void CrossFadeUp()
    {
        if (!HasAnim) return;
        if (IsAnimInOrEntering("Up")) return;
        _anim.ResetTrigger(GoParam);
        _anim.CrossFadeInFixedTime("Up", 0.18f, 0, 0f);
    }

    Vector3 ScreenToWorld(Vector3 screenPos)
    {
        var cam = Camera.main;
        if (cam == null) return Jelly != null ? Jelly.position : Vector3.zero;
        var planePoint = Jelly != null ? Jelly.position : cam.transform.position + cam.transform.forward * camDistance;
        var plane = new Plane(-cam.transform.forward, planePoint);
        var ray = cam.ScreenPointToRay(screenPos);
        if (plane.Raycast(ray, out float dist))
            return ray.GetPoint(dist);
        screenPos.z = camDistance;
        return cam.ScreenToWorldPoint(screenPos);
    }

    /// <summary>开始位移与音效；不切动画（动画机已进 Up）。</summary>
    void BeginRise()
    {
        if (_upStarted) return;
        _upStarted = true;
        _holding = false;
        SetHold(false);
        _breathMix = 0f;
        _phase = Phase.Up;
        _riseFrom = _basePos;
        _longRise = _riseMul > 1.5f;
        _riseYawFrom = _instance != null ? _instance.transform.eulerAngles.y : yawDegrees;
        float yawStep = _longRise ? 90f : 30f;
        _riseYawTo = _riseYawFrom + (Random.value < 0.5f ? -yawStep : yawStep);
        _bubbleTrailAcc = 0f;
        _riseTo = _basePos + Vector3.up * RiseMeters * Mathf.Max(1f, _riseMul);
        _riseMul = 1f;
        _riseT = 0f;
        _riseDur = RiseDuration;
        SleepBugAudio.I?.PlayUp(RiseDuration);
        if (_snow == null) _snow = FindObjectOfType<MarineSnow>();
        _snow?.BeginRise();
    }

    void FinishRise()
    {
        _basePos = _riseTo;
        if (_instance != null)
            yawDegrees = Mathf.DeltaAngle(0f, _instance.transform.eulerAngles.y);
        _phase = Phase.Idle;
        _upStarted = false;
        _longRise = false;
        _pendingCharge = false;
        _chargeSfxPlayed = false;
        _breathMix = 0f;
        if (HasAnim)
        {
            _anim.ResetTrigger(GoParam);
            _anim.speed = 1f;
        }
        SleepBugAudio.I?.StopAnimSfx();
        _snow?.EndRise();
    }

    void TickLongRiseBubbles()
    {
        if (_instance == null) return;
        _bubbleTrailAcc += Time.deltaTime;
        if (_bubbleTrailAcc < 0.07f) return;
        _bubbleTrailAcc = 0f;
        if (_bubbles == null) _bubbles = FindObjectOfType<BubbleSystem>();
        _bubbles?.RiseTrail(_instance.transform.position);
    }

    void LateUpdate()
    {
        FollowCamera();
    }

    void FollowCamera()
    {
        var cam = Camera.main;
        if (cam == null || _instance == null) return;
        cam.fieldOfView = camFov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        var look = _phase == Phase.Up ? _instance.transform.position : _basePos;
        var rot = Quaternion.Euler(camPitch, 0f, 0f);
        cam.transform.rotation = rot;
        cam.transform.position = look - rot * Vector3.forward * camDistance;
        var vp = cam.WorldToViewportPoint(look);
        var want = new Vector3(0.5f, screenY, vp.z);
        var worldWant = cam.ViewportToWorldPoint(want);
        cam.transform.position += look - worldWant;
        cam.transform.rotation = rot;
    }

    void Update()
    {
        if (_instance == null) return;

        float auto = DriftSystem.Instance != null ? DriftSystem.Instance.AutoMetersPerSecond : 0.005f;
        var autoDelta = Vector3.up * auto * Time.deltaTime;
        if (_phase != Phase.Up)
            _basePos += autoDelta;

        float breath = Mathf.Sin(Time.time * (Mathf.PI * 2f / 4f)) * breathAmp;
        if (_phase == Phase.Idle)
            _breathMix = Mathf.MoveTowards(_breathMix, 1f, Time.deltaTime / 0.4f);
        else if (_phase == Phase.Up)
            _breathMix = 0f;
        else
            _breathMix = Mathf.MoveTowards(_breathMix, 0.35f, Time.deltaTime / 0.25f);
        var breathe = Vector3.up * (breath * _breathMix);

        if (_phase == Phase.Idle && _pendingCharge)
            FireGoToCharge();

        TickHold();
        SyncPhaseFromAnimator();

        if (_phase == Phase.Up)
        {
            _riseFrom += autoDelta;
            _riseTo += autoDelta;
            _riseT += Time.deltaTime / Mathf.Max(0.05f, _riseDur);
            float u = Mathf.Clamp01(_riseT);
            // 开局最快匀速 → 0.8s 起线性减速 → 2s 速度归零
            const float coastSec = 0.8f;
            const float totalSec = 2f;
            const float area = coastSec + (totalSec - coastSec) * 0.5f; // 1.4
            float tSec = u * totalSec;
            float ease;
            if (tSec <= coastSec)
                ease = tSec / area;
            else
            {
                float tDecel = tSec - coastSec;
                float decelDur = totalSec - coastSec;
                ease = (coastSec + tDecel - tDecel * tDecel / (2f * decelDur)) / area;
            }
            _instance.transform.position = Vector3.LerpUnclamped(_riseFrom, _riseTo, Mathf.Clamp01(ease));
            float yaw = Mathf.LerpAngle(_riseYawFrom, _riseYawTo, Mathf.Clamp01(ease));
            _instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (_longRise)
                TickLongRiseBubbles();

            // 位移走完：等动画机回到 Idle 再收尾；若已 Idle 则立刻收尾
            if (u >= 1f && (!HasAnim || IsAnimIdleSettled()))
                FinishRise();
            return;
        }

        TickIdleYawRecover();
        _instance.transform.position = _basePos + breathe;
        if (_phase == Phase.Idle)
            _instance.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
    }

    /// <summary>
    /// 未点击的 Idle：朝正脸（FaceYaw）平滑收回，在当前这一圈 Idle 内收完。
    /// 不用循环切点瞬间跳转——会和 Idle 循环叠成闪一下。
    /// </summary>
    void TickIdleYawRecover()
    {
        if (_phase != Phase.Idle || _instance == null) return;
        if (_fingerDown || _pendingCharge || _holding) return;

        float need = Mathf.DeltaAngle(yawDegrees, FaceYaw);
        if (Mathf.Abs(need) < 0.05f)
        {
            yawDegrees = FaceYaw;
            return;
        }

        // 按本圈 Idle 剩余时间匀速收完，长上浮 ±90° 也不用等多圈
        float remSec = 2.5f;
        if (HasAnim && IsAnimIdleSettled())
        {
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            float len = st.length;
            if (len > 0.2f)
            {
                float n = st.normalizedTime - Mathf.Floor(st.normalizedTime);
                remSec = Mathf.Max(0.08f, (1f - n) * len);
            }
        }

        float degPerSec = Mathf.Abs(need) / remSec;
        yawDegrees = Mathf.MoveTowardsAngle(yawDegrees, FaceYaw, degPerSec * Time.deltaTime);
    }

    /// <summary>点击后只发 Go，由动画机切 Charge；代码不再 CrossFade。</summary>
    void FireGoToCharge()
    {
        if (!HasAnim)
        {
            _pendingCharge = false;
            _phase = Phase.Charge;
            _chargeSfxPlayed = true;
            _chargeStartedAt = Time.time;
            SleepBugAudio.I?.PlayCharge(ChargeDuration);
            // 无动画机：短蓄力后直接起跳
            BeginRise();
            return;
        }

        var st = _anim.GetCurrentAnimatorStateInfo(0);
        if (!st.IsName("Idle") && !IsAnimEntering("Charge")) return;

        _pendingCharge = false;
        _phase = Phase.Charge;
        _upStarted = false;
        _chargeStartedAt = Time.time;
        _anim.SetBool(HoldParam, _fingerDown);
        _anim.ResetTrigger(GoParam);
        _anim.SetTrigger(GoParam);
        if (!_chargeSfxPlayed)
        {
            _chargeSfxPlayed = true;
            SleepBugAudio.I?.PlayCharge(ChargeDuration);
        }
    }

    /// <summary>跟动画机状态同步 Phase；位移/音效在进出 Up 时触发。</summary>
    void SyncPhaseFromAnimator()
    {
        if (!HasAnim) return;

        if (_interruptBlend)
        {
            bool inTrans = _anim.IsInTransition(0);
            bool curUp = _anim.GetCurrentAnimatorStateInfo(0).IsName("Up");
            if (inTrans || curUp)
            {
                _phase = Phase.Charge;
                // CrossFade 没接上时，硬切回 Charge，避免卡在半截 Up
                if (curUp && !inTrans && Time.time > _chargeStartedAt + 0.05f)
                    _anim.Play("Charge", 0, 0f);
                return;
            }
            _interruptBlend = false;
        }

        bool inCharge = IsAnimInOrEntering("Charge");
        bool inUp = IsAnimInOrEntering("Up");
        bool inIdle = IsAnimIdleSettled();

        if (inUp)
        {
            if (!_upStarted)
                BeginRise();
            else
                _phase = Phase.Up;
            return;
        }

        if (inCharge)
        {
            _phase = Phase.Charge;
            if (!_chargeSfxPlayed)
            {
                _chargeSfxPlayed = true;
                SleepBugAudio.I?.PlayCharge(ChargeDuration);
            }
            return;
        }

        if (inIdle && _phase == Phase.Up && _upStarted)
        {
            // 动画已回 Idle，位移若未满则瞬移到位再收尾
            _riseT = 1f;
            _instance.transform.position = _riseTo;
            FinishRise();
        }
        else if (inIdle && _phase != Phase.Charge)
        {
            // Charge 刚 SetTrigger(Go) 时可能仍停在 Idle 一帧，不要打回 Idle
            _phase = Phase.Idle;
        }
    }

    bool IsAnimIdleSettled()
    {
        if (!HasAnim) return true;
        var st = _anim.GetCurrentAnimatorStateInfo(0);
        return st.IsName("Idle") && !_anim.IsInTransition(0);
    }

    bool IsAnimInOrEntering(string state)
    {
        if (!HasAnim) return false;
        var st = _anim.GetCurrentAnimatorStateInfo(0);
        if (st.IsName(state)) return true;
        if (!_anim.IsInTransition(0)) return false;
        return _anim.GetNextAnimatorStateInfo(0).IsName(state);
    }

    bool IsAnimEntering(string state)
    {
        if (!HasAnim || !_anim.IsInTransition(0)) return false;
        return _anim.GetNextAnimatorStateInfo(0).IsName(state);
    }

    void OnDestroy()
    {
        CleanupGels();
    }
}
