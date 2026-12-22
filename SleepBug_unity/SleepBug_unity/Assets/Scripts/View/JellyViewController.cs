using System.Collections.Generic;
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
    public float screenY = 0.55f;
    /// <summary>根节点额外起伏；Idle 动画本身已有起伏，保持很小以免叠成「跳动」。</summary>
    public float breathAmp = 0.06f;
    public float camDistance = 6f;
    public float camFov = 55f;
    /// <summary>相机俯仰角（度）。负值略低头。</summary>
    public float camPitch = -1f;
    /// <summary>相对相机的偏航（度）。模型正脸为 90（侧轴朝向相机）。</summary>
    public float yawDegrees = 90f;
    /// <summary>竖直跟随平滑时间（秒）。</summary>
    public float camFollowSmooth = 0.30f;
    /// <summary>追赶最大速度（米/秒）。</summary>
    public float camFollowMaxSpeed = 40f;
    /// <summary>目标突变超过这个距离直接吸附（传送/换深度/重生）。</summary>
    public float camSnapDistance = 20f;
    /// <summary>短按跟随平滑（秒）。</summary>
    public float camSmoothNormal = 0.30f;
    /// <summary>长按跟随平滑（秒），更软。</summary>
    public float camSmoothLong = 0.50f;
    /// <summary>长按预判提前量（秒），用于抵消滞后。</summary>
    public float camLeadLong = 0.30f;
    /// <summary>预判位移上限（米）。</summary>
    public float camLeadMax = 2.5f;
    /// <summary>长按结束后预判量衰减时长（秒）。</summary>
    public float camLeadFade = 0.80f;

    // 长按蓄力程序化形变
    const float HoldSquashMax = 0.1f;   // 压缩量上限（scaleY 最低 0.9）
    const float HoldSquashTau = 1.6f;   // 压缩趋近时间常数
    const float HoldSinkStart = 0.05f;  // 压缩量到 0.05 才开始下沉（上限的一半）
    const float HoldSinkMax = 0.5f;     // 下沉上限（世界单位）
    const float HoldSinkTau = 1.2f;
    const float HoldRecoverTau = 0.15f; // 松手回正
    const float HoldRollDeg = 2.2f;     // 歪头最大角度
    const float HoldRollHz = 0.85f;     // 歪头频率

    enum Phase { Idle, Charge, Up, Reaction }

    /// <summary>点戳本体的随机反应待机；Controller 里没有该态时静默跳过。</summary>
    const string ReactionIdle2 = "Idle2";
    const string ReactionIdle3 = "Idle3";
    const float ReactionBlend = 0.15f;
    static readonly string[] ReactionStates = { ReactionIdle2, ReactionIdle3 };

    const float IdleToChargeBlend = 0.28f; // 仅 CancelPress 急停时用；正常切换走动画机
    /// <summary>Charge 开始后这段时间内忽略再点，避免连点永远重开、上不去。</summary>
    const float ChargeRestartLock = 0.25f;
    const float RestartBlend = 0.2f;
    /// <summary>CancelPress 回 Idle 过渡兜底超时（秒）：超时仍卡在源状态则硬切 Idle。</summary>
    const float CancelToIdleTimeout = 0.3f;
    /// <summary>进入 Charge 后 Animator 稳定停在 Idle 的宽限（秒），超时复位 Idle 防止永久失配。</summary>
    const float ChargeIdleGraceSec = 0.2f;
    /// <summary>待蓄力挂起超时（秒），避免动画机未响应时永久残留 _pendingCharge。</summary>
    const float PendingChargeTimeout = 0.4f;
    /// <summary>关键状态诊断日志开关；仅拒绝/异常/状态切换事件触发，不逐帧打印。</summary>
    public static bool DiagLog = true;
    /// <summary>长按蓄力：Charge 停住后再按住这么久，松手才走 3 倍距离。</summary>
    const float HoldGrace = 0.2f;
    /// <summary>Up 态按下重播后，超过这段仍按住则按长按转挂起（对齐 HoldGrace）。</summary>
    const float UpReplayTapWindow = HoldGrace;
    /// <summary>连点/挂起过程中再按下并按住满这段，判定为长按：立即打断当前动画进 Charge。</summary>
    public const float HoldInterruptSec = 0.7f;
    /// <summary>旧二档长按倍率（保留公开常量兼容旧引用）；三档蓄力改用下方 ChargeTier* 常量表。</summary>
    public const float LongRiseMul = 3f;

    // 三档蓄力常量表（从按下起算；改这里即可调档位时长/倍率/嘟音音高，判定与播放统一读取）
    /// <summary>升到第 1 档所需按住时长（秒）。</summary>
    public const float ChargeTier1Sec = 1f;
    /// <summary>升到第 2 档所需按住时长（秒）。</summary>
    public const float ChargeTier2Sec = 2f;
    /// <summary>升到第 3 档所需按住时长（秒）；超过后封顶第 3 档。</summary>
    public const float ChargeTier3Sec = 3f;
    public const float ChargeTier0Mul = 1f; // 短按 < 1s
    public const float ChargeTier1Mul = 2f;
    public const float ChargeTier2Mul = 3f;
    public const float ChargeTier3Mul = 4f;
    /// <summary>档3首次达档时弹出头顶表情的概率（0~1）。</summary>
    public const float ChargeAlertChance = 0.5f;
    public const float ChargeTier1Hz = 523.25f; // C5
    public const float ChargeTier2Hz = 659.25f; // E5
    public const float ChargeTier3Hz = 783.99f; // G5
    /// <summary>正脸朝向玩家的偏航（度）。全形态共用；上浮随机转角可偏离，Idle 一圈内收回。</summary>
    const float FaceYaw = 90f;
    /// <summary>当前形态的正脸基准偏航：全局 FaceYaw + 形态专属 YawOffset（默认 0）。</summary>
    float BaseYaw => FaceYaw + (_form.Id != null ? _form.YawOffset : 0f);

    GameObject _instance;
    /// <summary>当前实例形态（启动展示可为 ShuiMu，不必等于 MorphShop.Active）。</summary>
    MorphShop.Form _form;
    Animator _anim;
    /// <summary>当前 Controller 的状态名；无 Controller 时保持空集合。</summary>
    readonly HashSet<string> _stateNames = new HashSet<string>();
    Renderer[] _renderers;
    Material _gel;
    Material[] _gels;
    Vector3 _basePos;
    float _camLookY;
    float _camYVel;
    float _camVy;          // 平滑后的目标竖直速度
    float _camPrevRawY;    // 上一帧的原始目标 y
    float _camLeadScale = 1f; // 预判强度 0–1
    bool _camInit;
    Phase _phase = Phase.Idle;
    bool _upStarted;
    bool _idleHandoff;
    Vector3 _baseScale = Vector3.one; // Spawn 时记下 VisualScale*ScaleMul
    float _holdDeformT;   // 蓄力计时
    float _holdSquash;    // 当前压缩量 0–0.2
    float _holdSink;      // 当前下沉 0–0.5
    float _holdSinkT;     // 下沉计时
    bool _pendingCharge;
    bool _holding;
    bool _chargeSfxPlayed;
    float _breathMix = 1f;
    float _chargeStartedAt = -10f;
    /// <summary>CancelPress 已启动回 Idle 融合：期间禁止 Sync 把 animator 源状态回写成 Charge/Up。</summary>
    bool _cancellingToIdle;
    float _cancellingToIdleAt = -10f;
    /// <summary>进入 Charge 的时刻；用于 Charge 保护期限判断。</summary>
    float _chargeArmedAt = -10f;
    /// <summary>Animator 连续稳定在 Idle（同时 _phase==Charge）的起始时刻；-1 表示未开始计时。</summary>
    float _chargeIdleSince = -1f;
    float _pendingChargeAt = -10f;
    /// <summary>本次按压已用过一次 Charge 重试，避免动画机异常时无限重试。</summary>
    bool _chargeRetryUsed;
    /// <summary>Up→Charge 融合期间为 true，避免仍判在 Up 而重新起跳或瞬移到终点。</summary>
    bool _interruptBlend;
    bool _fingerDown;
    /// <summary>当前蓄力档位 0–3（0=短按/未满 1s）。</summary>
    int _chargeTier;
    /// <summary>已播过嘟音的最高档位，避免同档重复响。</summary>
    int _chargeTierBeeped;
    bool _holdEmitting;
    /// <summary>Up 态按下已触发重播：短按窗口内松手走短按，超窗转挂起。</summary>
    bool _upReplayPress;
    Vector3 _upReplayScreenPos;
    float _pressAt = -1f;
    /// <summary>Charge/Up/Reaction 播放期间按下：挂起长按意图，播完回 Idle 再接续蓄力。</summary>
    bool _holdSuspended;
    Vector3 _suspendScreenPos;
    /// <summary>挂起接续后待 FireGoToCharge 进入 Charge 时重置蓄力计时。</summary>
    bool _holdResumePending;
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

    // 反应表情飘标：世界空间单节点懒创建，挂在 _instance 下复用
    const float AlertWorldSize = 0.8f;    // 各形态一致的世界尺寸（较原 0.4f 整体翻倍）
    const float AlertHeadMargin = 0.16f;  // 图标中心距头顶包围盒上沿
    const float AlertSpriteUnits = 1.28f; // 128 px / 100 PPU
    const float AlertLifetime = 1.8f;     // 飘标显示时长（秒），不跟随反应动画；由 1.0f 拉长，便于看清颜文字
    GameObject _alertRoot;
    SpriteRenderer _alertSr;
    Material _alertMat;
    bool _alertLoadFailed;
    /// <summary>本次运行内加载失败过的表情路径，随机时跳过（不反复尝试）。</summary>
    readonly HashSet<string> _alertFailedPaths = new HashSet<string>();
    /// <summary>飘标显示时刻；配合 AlertLifetime 独立定时隐藏。</summary>
    float _alertShowAt = -10f;

    public Transform Jelly => _instance != null ? _instance.transform : null;

    /// <param name="formOverride">启动展示等场景强制形态（如普通水母 ShuiMu）；null 用当前装备。</param>
    /// <param name="randomIdlePhase">Idle 循环随机起点，避免每次开局同一帧。</param>
    public void Spawn(string formOverride = null, bool randomIdlePhase = true)
    {
        ClearAlertMark();
        ClearSuspendedState();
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
        _instance.transform.rotation = Quaternion.Euler(0f, BaseYaw, 0f);
        yawDegrees = BaseYaw;
        float scaleMul = form.ScaleMul > 0.01f ? form.ScaleMul : 1f;
        float scale = VisualScale * scaleMul;
        _instance.transform.localScale = Vector3.one * scale;
        _baseScale = _instance.transform.localScale;
        _holdDeformT = 0f;
        _holdSquash = 0f;
        _holdSink = 0f;
        _holdSinkT = 0f;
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
        ResetChargeGuards();
        ClearSuspendedState();
    }

    /// <summary>商城装备后：保持当前位置，换成当前形态 Prefab。</summary>
    public void RespawnEquipped()
    {
        var keep = _basePos;
        ClearSuspendedState();
        CleanupGels();
        SleepBugAudio.I?.SetIdleAmb(false);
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
        CollectStateNames();
        _phase = Phase.Idle;
        _upStarted = false;
        _pendingCharge = false;
        _holding = false;
        _chargeSfxPlayed = false;
        ResetChargeGuards();
        ClearSuspendedState();
        if (_anim != null && _anim.runtimeAnimatorController != null)
        {
            _anim.ResetTrigger(GoParam);
            _anim.SetBool(HoldParam, false);
        }
        _breathMix = 1f;
    }

    /// <summary>
    /// 收集 Controller 全部状态名，供 TryPlayReaction 判断形态是否带 Idle2/Idle3。
    /// layers/stateMachine 只有 Editor API 可读；打包后集合为空，由 HasState 运行时查询兜底。
    /// </summary>
    void CollectStateNames()
    {
        _stateNames.Clear();
        if (_anim == null || _anim.runtimeAnimatorController == null) return;
#if UNITY_EDITOR
        var controller = _anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
        if (controller == null) return;
        foreach (var layer in controller.layers)
        {
            var sm = layer.stateMachine;
            if (sm == null) continue;
            foreach (var child in sm.states)
            {
                if (child.state != null)
                    _stateNames.Add(child.state.name);
            }
        }
#endif
    }

    /// <summary>
    /// 点戳本体：Idle 时随机播一段 Idle2/Idle3 单次反应，播完由动画机自动回 Idle。
    /// 两条随机态都播专属反应音；仅 Idle3 额外显示头顶表情飘标并播提示叮。
    /// 形态没有该态时静默返回 false，交回原有 Charge 流程。
    /// </summary>
    public bool TryPlayReaction()
    {
        if (_phase != Phase.Idle || !HasAnim) return false;
        string state = ReactionStates[Random.Range(0, ReactionStates.Length)];
        if (!HasState(state)) return false;
        _anim.ResetTrigger(GoParam);
        _anim.CrossFadeInFixedTime(state, ReactionBlend, 0, 0f);
        SleepBugAudio.I?.PlayReaction(_form.Id);
        if (state == ReactionIdle3)
        {
            ShowAlertMark();
            SleepBugAudio.I?.PlayUiAlert();
        }
        return true;
    }

    /// <summary>
    /// 点戳本体（Up 上浮中）：随机选 Idle2/Idle3，立即打断上浮并停在当前位置播反应待机。
    /// Idle 复用 TryPlayReaction；Charge 蓄力中维持现状不打断，返回 false。
    /// 两条反应态都缺失时返回 false，不打断、维持原有流程。
    /// </summary>
    public bool TryPlayReactionInterrupt()
    {
        if (_instance == null || !HasAnim) return false;
        if (_phase == Phase.Idle)
            return TryPlayReaction();
        if (_phase != Phase.Up)
            return false;

        string state = ReactionStates[Random.Range(0, ReactionStates.Length)];
        if (!HasState(state)) return false;

        // 当前位置作为新基准：不瞬移、不补完未走位移、不回退
        _basePos = _instance.transform.position;
        yawDegrees = Mathf.DeltaAngle(0f, _instance.transform.eulerAngles.y);
        _upStarted = false;
        _pendingCharge = false;
        _holding = false;
        _fingerDown = false;
        _upReplayPress = false;
        _upReplayScreenPos = Vector3.zero;
        _holdSuspended = false;
        _suspendScreenPos = Vector3.zero;
        _holdResumePending = false;
        _interruptBlend = false;
        _idleHandoff = false;
        ResetChargeGuards();
        _longRise = false;
        _pressAt = -1f;
        _holdEmitting = false;
        _chargeSfxPlayed = false;
        ResetChargeTier();
        _riseMul = 1f;
        _holdDeformT = 0f;
        _holdSquash = 0f;
        _holdSink = 0f;
        _holdSinkT = 0f;
        _bubbleTrailAcc = 0f;
        _snow?.EndRise();
        EndHoldParticles();
        SleepBugAudio.I?.StopAnimSfx();
        SetHold(false);

        _phase = Phase.Reaction;
        _anim.ResetTrigger(GoParam);
        _anim.CrossFadeInFixedTime(state, ReactionBlend, 0, 0f);
        SleepBugAudio.I?.PlayReaction(_form.Id);
        if (state == ReactionIdle3)
        {
            ShowAlertMark();
            SleepBugAudio.I?.PlayUiAlert();
        }
        return true;
    }

    /// <summary>反应启动成功：显示头顶表情（五形态通用，加载失败静默跳过）。</summary>
    void ShowAlertMark()
    {
        if (_instance == null) return;
        if (_alertRoot == null && !CreateAlertMark()) return;
        if (_alertRoot == null || _alertSr == null) return;
        var sprite = PickAlertSprite();
        if (sprite == null) return;
        _alertSr.sprite = sprite;
        PlaceAlertMark();
        _alertShowAt = Time.time;
        _alertRoot.SetActive(true);
    }

    /// <summary>懒创建飘标节点：SpriteRenderer + IconSprite 材质，失败只记一次。</summary>
    bool CreateAlertMark()
    {
        if (_alertLoadFailed) return false;
        var mat = SleepBugShaders.IconSprite();
        if (mat == null)
        {
            _alertLoadFailed = true;
            return false;
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Fade")) mat.SetFloat("_Fade", 1f);
        mat.renderQueue = 3000;

        _alertRoot = new GameObject("ReactionAlertMark");
        _alertRoot.transform.SetParent(_instance.transform, false);
        _alertSr = _alertRoot.AddComponent<SpriteRenderer>();
        _alertSr.material = mat;
        _alertSr.sortingOrder = 20;
        _alertMat = mat;
        _alertRoot.SetActive(false);
        return true;
    }

    /// <summary>从表情池随机抽一张未失败过的贴图；失败路径记入集合后继续试其余，全失败返回 null。</summary>
    Sprite PickAlertSprite()
    {
        while (true)
        {
            string path = PickUnfailedAlertPath();
            if (path == null) return null;
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null && sprite.texture != null)
            {
                BindAlertTexture(sprite.texture);
                return sprite;
            }
            _alertFailedPaths.Add(path);
            Debug.LogWarning("反应表情加载失败，已移出随机池：" + path);
        }
    }

    /// <summary>等概率选一条不在失败集合内的池路径；无可选返回 null。</summary>
    string PickUnfailedAlertPath()
    {
        var pool = SleepBugAssets.AlertSpritePool;
        int count = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            if (!_alertFailedPaths.Contains(pool[i])) count++;
        }
        if (count == 0) return null;
        int pick = Random.Range(0, count);
        for (int i = 0; i < pool.Length; i++)
        {
            if (_alertFailedPaths.Contains(pool[i])) continue;
            if (pick-- == 0) return pool[i];
        }
        return null;
    }

    /// <summary>该 Shader 走 _BaseMap；WebGL 下不显式绑贴图会退化成白块。</summary>
    void BindAlertTexture(Texture tex)
    {
        if (_alertMat == null) return;
        if (_alertMat.HasProperty("_BaseMap")) _alertMat.SetTexture("_BaseMap", tex);
        if (_alertMat.HasProperty("_MainTex")) _alertMat.SetTexture("_MainTex", tex);
        _alertMat.mainTexture = tex;
    }

    /// <summary>按父级 lossyScale 反补 localScale，使各形态图标世界尺寸一致。</summary>
    void PlaceAlertMark()
    {
        var root = _instance.transform;
        float lossy = Mathf.Abs(root.lossyScale.x);
        if (lossy < 1e-4f) lossy = 1e-4f;
        float local = AlertWorldSize / (lossy * AlertSpriteUnits);
        _alertRoot.transform.localScale = Vector3.one * local;

        float headY = WorldHeadY(root.position.y);
        var world = new Vector3(root.position.x, headY + AlertHeadMargin, root.position.z);
        _alertRoot.transform.localPosition = root.InverseTransformPoint(world);
    }

    /// <summary>合并角色 Renderer 包围盒 max.y（排除飘标自身与旧辉光片）。</summary>
    float WorldHeadY(float fallbackY)
    {
        var renderers = _instance.GetComponentsInChildren<Renderer>();
        float maxY = fallbackY;
        bool any = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null || !r.enabled) continue;
            if (_alertRoot != null && r.transform.IsChildOf(_alertRoot.transform)) continue;
            if (r.gameObject.name.StartsWith("JellyGlow")) continue;
            maxY = any ? Mathf.Max(maxY, r.bounds.max.y) : r.bounds.max.y;
            any = true;
        }
        return maxY;
    }

    void ClearAlertMark()
    {
        if (_alertRoot != null) Destroy(_alertRoot);
        _alertRoot = null;
        _alertSr = null;
        if (_alertMat != null) Destroy(_alertMat);
        _alertMat = null;
    }

    /// <summary>世界旋转对齐相机，抵消父节点 FaceYaw 造成的侧对。</summary>
    void FaceAlertToCamera()
    {
        if (_alertRoot == null || !_alertRoot.activeSelf) return;
        var cam = Camera.main;
        if (cam == null) return;
        _alertRoot.transform.rotation = cam.transform.rotation;
    }

    bool HasState(string state)
    {
        if (_stateNames.Contains(state)) return true;
        return _anim.HasState(0, Animator.StringToHash(state));
    }

    public bool CanAcceptClick()
    {
        if (_instance == null) return RejectClick("instance-null");
        // 反应中不响应上游点击，播完回 Idle 再恢复
        if (_phase == Phase.Reaction) return RejectClick("reaction");
        // Up：全程可打断，以当前实时位置为起点重播一段 Up
        if (_phase == Phase.Up && _upStarted)
            return true;
        // Charge / 打断融合中：不再重开蓄力，本次点击忽略，等回到 Idle 再响应
        if (_phase == Phase.Charge || _interruptBlend)
            return RejectClick("charge-or-interruptBlend");
        if (_pendingCharge || _holding || _phase != Phase.Idle)
            return RejectClick("busy");
        // 无 Animator / 无 Controller 时仍允许点击（微信包曾出现 Controller 丢失导致全屏点不动）
        if (_anim == null || _anim.runtimeAnimatorController == null)
            return true;
        var st = _anim.GetCurrentAnimatorStateInfo(0);
        if (!(st.IsName("Idle") && !_anim.IsInTransition(0)))
            return RejectClick("anim-not-settled-idle");
        return true;
    }

    bool RejectClick(string why)
    {
        Diag("[JellyReject]", "CanAcceptClick " + why);
        return false;
    }

    /// <summary>清掉 Charge 保护/回 Idle 过渡/待蓄力相关临时标志（重建 Animator、切 Idle 等路径用）。</summary>
    void ResetChargeGuards()
    {
        _cancellingToIdle = false;
        _cancellingToIdleAt = -10f;
        _chargeArmedAt = -10f;
        _chargeIdleSince = -1f;
        _pendingChargeAt = -10f;
        _chargeRetryUsed = false;
    }

    /// <summary>进入 Charge 时调用：记录保护起始时刻，清回 Idle 过渡与稳定 Idle 计时。</summary>
    void ArmChargeEnter()
    {
        _chargeArmedAt = Time.time;
        _chargeIdleSince = -1f;
        _cancellingToIdle = false;
        _cancellingToIdleAt = -10f;
    }

    void ArmPendingCharge()
    {
        _pendingCharge = true;
        _pendingChargeAt = Time.time;
    }

    bool ChargeReallyEntered()
    {
        if (_phase == Phase.Charge) return true;
        return HasAnim && IsAnimInOrEntering("Charge");
    }

    /// <summary>松手等路径：若 Charge 实际未进入，清掉残留 _pendingCharge 避免后续幽灵蓄力。</summary>
    void ClearPendingChargeIfNotEntered(string where)
    {
        if (!_pendingCharge) return;
        if (ChargeReallyEntered()) return;
        _pendingCharge = false;
        _pendingChargeAt = -10f;
        Diag("[JellyReject]", where + " clear pendingCharge (charge not entered)");
    }

    string AnimStateLabel(bool next)
    {
        if (!HasAnim) return "none";
        var st = next ? _anim.GetNextAnimatorStateInfo(0) : _anim.GetCurrentAnimatorStateInfo(0);
        if (st.IsName("Idle")) return "Idle";
        if (st.IsName("Charge")) return "Charge";
        if (st.IsName("Up")) return "Up";
        if (st.IsName(ReactionIdle2)) return ReactionIdle2;
        if (st.IsName(ReactionIdle3)) return ReactionIdle3;
        return "other";
    }

    string StateSnapshot()
    {
        bool hasAnim = HasAnim;
        bool inTrans = hasAnim && _anim.IsInTransition(0);
        return "phase=" + _phase
               + " pendingCharge=" + _pendingCharge
               + " holding=" + _holding
               + " fingerDown=" + _fingerDown
               + " holdSuspended=" + _holdSuspended
               + " upReplayPress=" + _upReplayPress
               + " interruptBlend=" + _interruptBlend
               + " upStarted=" + _upStarted
               + " cancellingToIdle=" + _cancellingToIdle
               + " anim=" + (hasAnim ? AnimStateLabel(false) : "none")
               + " next=" + (inTrans ? AnimStateLabel(true) : "-")
               + " inTrans=" + inTrans;
    }

    void Diag(string keyword, string detail)
    {
        if (!DiagLog) return;
        Debug.Log(keyword + " " + detail + " | " + StateSnapshot());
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

    /// <summary>单击：Idle 发 Go。Charge/融合中忽略本次点击（不再重开蓄力）；Up 中再点重播一段上浮（不叠加累计）。</summary>
    public bool TryClick(Vector3 screenPos)
    {
        if (!CanAcceptClick()) return false;
        if (_phase == Phase.Up && _upStarted)
            return ChainRise(screenPos);
        if (_phase == Phase.Charge || _interruptBlend)
            return false;

        _holding = false;
        SetHold(false);
        ArmPendingCharge();
        _chargeRetryUsed = false;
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
        _pendingChargeAt = -10f;
        _upStarted = false;
        _holding = false;
        SetHold(false);
        _chargeSfxPlayed = true;
        _chargeStartedAt = Time.time;
        ArmChargeEnter();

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

    /// <summary>
    /// Up 中再点：不回 Charge、不重新蓄力，以当前实时高度为起点重播一段完整 Up。
    /// 位移口径：起点=当前实例位置，目标=当前实例位置 + RiseMeters（短按 1 倍），
    /// 不复用/补算上一段 _riseFrom/_riseTo 的未走完位移、不累加多段距离。
    /// 曲线从头重播；位移仍由 Update 的 Up 段余弦曲线推进，收尾仍走 FinishRise。
    /// </summary>
    bool ChainRise(Vector3 screenPos)
    {
        if (_instance == null || !_upStarted) return false;

        var tr = _instance.transform;
        // 当前位置即新起点；同步 _basePos 作为续接后的待机基准，避免结束时瞬移回旧基准
        _basePos = tr.position;
        _phase = Phase.Up;
        _upStarted = true;
        _idleHandoff = false;
        _longRise = false;
        _riseMul = 1f;
        _riseFrom = _basePos;
        _riseTo = _basePos + Vector3.up * RiseMeters; // 短按 1 倍，不走长按 3 倍
        _riseT = 0f;
        _riseDur = RiseDuration;
        _bubbleTrailAcc = 0f;
        _riseYawFrom = tr.eulerAngles.y;
        _riseYawTo = _riseYawFrom + (Random.value < 0.5f ? -30f : 30f);

        // 续接上浮同样入账一段短按深度（_riseMul 已置 1，与 BeginRise 同口径）
        float mul = Mathf.Max(1f, _riseMul);
        float meters = (DriftSystem.Instance != null ? DriftSystem.Instance.ShortTapMeters : 0.25f) * mul;
        if (DriftSystem.Instance != null && meters > 0f)
            DriftSystem.Instance.AddDepth(meters);

        ReplayUpAnim();

        // PlayUp 内部先 StopAnimSfx，不会与上一段 Up 音叠成爆音
        SleepBugAudio.I?.PlayUp(RiseDuration);
        if (_snow == null) _snow = FindObjectOfType<MarineSnow>();
        _snow?.BeginRise();
        PulseAt(ScreenToWorld(screenPos));
        return true;
    }

    /// <summary>续接时让 Up 从第 0 帧重播；同状态 CrossFade 在 2022 上不重入，用 Play 强制。</summary>
    void ReplayUpAnim()
    {
        if (!HasAnim) return;
        _anim.ResetTrigger(GoParam);
        _anim.Play("Up", 0, 0f);
    }

    /// <summary>已废弃长按；保留接口以免旧调用报错，行为等同 TryClick。</summary>
    public bool TryBeginHold(Vector3 screenPos) => TryClick(screenPos);

    /// <summary>
    /// 按下：Idle 开始 Charge；Up 且已起跳时先重播一段 Up（短按语义）：
    /// 短按窗口内松手按短按 1 倍收尾，超过窗口仍按住则转挂起，回 Idle 后接续蓄力。
    /// Charge/Reaction 等其余非 Idle 态维持挂起长按意图，不计时、不形变、不冒海雪、
    /// 不置 Holding，等当前动画播完回 Idle 后由 TryResumeSuspendedPress 接续正常蓄力流程。
    /// </summary>
    public bool BeginHold(Vector3 screenPos)
    {
        if (_instance == null || _fingerDown)
        {
            if (_instance == null) Diag("[JellyReject]", "BeginHold instance-null");
            return _fingerDown;
        }

        if (_phase == Phase.Up && _upStarted)
        {
            if (!ChainRise(screenPos)) return false;
            _fingerDown = true;
            _holding = false;
            ResetChargeTier();
            _holdEmitting = false;
            _holdSuspended = false;
            _holdResumePending = false;
            _upReplayPress = true;
            _upReplayScreenPos = screenPos;
            _pressAt = Time.time;
            _riseMul = 1f;
            EndHoldParticles();
            SetHold(false);
            return true;
        }

        if (_phase != Phase.Idle)
        {
            _holdSuspended = true;
            _suspendScreenPos = screenPos;
            _fingerDown = true;
            _holding = false;
            ResetChargeTier();
            _holdEmitting = false;
            _holdResumePending = false;
            _pressAt = Time.time;
            _riseMul = 1f;
            EndHoldParticles();
            SetHold(false);
            return true;
        }

        if (!CanAcceptClick())
        {
            Diag("[JellyReject]", "BeginHold rejected");
            return false;
        }
        ArmIdlePress(screenPos);
        return true;
    }

    /// <summary>Idle 正常按压开工：进入 Charge 前的挂起计时与海雪均从这一刻起算。</summary>
    void ArmIdlePress(Vector3 screenPos)
    {
        ArmPendingCharge();
        _chargeRetryUsed = false;
        _upStarted = false;
        _chargeSfxPlayed = false;
        PulseAt(ScreenToWorld(screenPos));
        _fingerDown = true;
        _holding = true;
        ResetChargeTier();
        _holdEmitting = false;
        _pressAt = Time.time;
        _riseMul = 1f;
        SetHold(true);
    }

    /// <summary>动画自然播完回 Idle 时，若挂起意图仍有效（手指未松），接续正常蓄力按压。</summary>
    void TryResumeSuspendedPress()
    {
        if (!_holdSuspended || !_fingerDown || _phase != Phase.Idle) return;
        Vector3 screenPos = _suspendScreenPos;
        _holdSuspended = false;
        _suspendScreenPos = Vector3.zero;
        _holdResumePending = true;
        ArmIdlePress(screenPos);
    }

    /// <summary>Up 重播按住超过短按窗口：转入挂起意图，保留 _pressAt 继续计满 0.7s 打断。</summary>
    void SuspendUpReplayPress()
    {
        _upReplayPress = false;
        _holdSuspended = true;
        _suspendScreenPos = _upReplayScreenPos;
        _upReplayScreenPos = Vector3.zero;
        _holding = false;
        ResetChargeTier();
        _holdEmitting = false;
        _holdResumePending = false;
        _riseMul = 1f;
        EndHoldParticles();
        SetHold(false);
    }

    /// <summary>
    /// 长按满 HoldInterruptSec：打断当前 Up/反应/挂起态动画，立即进入 Charge 蓄力。
    /// 当前位置记为新基准（Up 中不补完/不瞬移），蓄力计时/档位/形变/海雪全部从这一刻重新起算。
    /// 当前动画已是 Charge 时不重开蓄力，只恢复按住蓄力状态（保留 Charge 中再按不打断自己的语义）。
    /// </summary>
    void InterruptToCharge()
    {
        if (_instance == null || !_fingerDown) return;

        bool rising = _phase == Phase.Up
                      || (HasAnim && IsAnimInOrEntering("Up") && _upStarted);
        // 从 Reaction/Up 打断进 Charge 时直接 Play 硬切，避免 CrossFade 没接上又退回源态
        bool hardPlayCharge = rising || _phase == Phase.Reaction;
        if (rising)
            _basePos = _instance.transform.position;
        _longRise = false;
        _snow?.EndRise();
        EndHoldParticles();
        SleepBugAudio.I?.StopAnimSfx();

        bool sameCharge = HasAnim && _anim.GetCurrentAnimatorStateInfo(0).IsName("Charge")
                          && !_anim.IsInTransition(0);

        _phase = Phase.Charge;
        _pendingCharge = false;
        _pendingChargeAt = -10f;
        _upStarted = false;
        _idleHandoff = false;
        _upReplayPress = false;
        _upReplayScreenPos = Vector3.zero;
        _holdSuspended = false;
        _suspendScreenPos = Vector3.zero;
        _holdResumePending = false;
        _holding = true;
        _riseMul = 1f;
        _interruptBlend = !sameCharge && !hardPlayCharge;
        _chargeSfxPlayed = true;
        _chargeStartedAt = Time.time;
        ArmChargeEnter();

        // 蓄力三档从打断进 Charge 这一刻重新起算，不计入打断前时间
        _pressAt = Time.time;
        ResetChargeTier();
        _holdEmitting = false;
        _holdDeformT = 0f;
        _holdSquash = 0f;
        _holdSink = 0f;
        _holdSinkT = 0f;

        if (HasAnim)
        {
            _anim.ResetTrigger(GoParam);
            _anim.SetBool(HoldParam, _fingerDown);
            if (!sameCharge)
            {
                if (hardPlayCharge)
                    _anim.Play("Charge", 0, 0f);
                else
                    _anim.CrossFadeInFixedTime("Charge", RestartBlend, 0, 0f);
            }
        }
        if (!sameCharge)
            SleepBugAudio.I?.PlayCharge(ChargeDuration);
    }

    /// <summary>清掉挂起意图、Up 重播按压标记及相关临时量（重置/取消路径用）。</summary>
    void ClearSuspendedState()
    {
        _holdSuspended = false;
        _suspendScreenPos = Vector3.zero;
        _holdResumePending = false;
        _upReplayPress = false;
        _upReplayScreenPos = Vector3.zero;
        _fingerDown = false;
        _holding = false;
        ResetChargeTier();
        _holdEmitting = false;
        _pressAt = -1f;
        _riseMul = 1f;
    }

    /// <summary>
    /// 输入被面板等屏蔽时由 InputHandler 调用：仅丢弃挂起意图/Up 重播按压态，不打断当前动画，不接续蓄力。
    /// 非挂起且非重播按压时调用为无操作。
    /// </summary>
    public void ClearSuspendedPress()
    {
        if (!_holdSuspended && !_upReplayPress) return;
        ClearSuspendedState();
        EndHoldParticles();
        SetHold(false);
    }

    /// <summary>
    /// 松手：停蓄力粒子；Charge 播完由动画机自动进 Up（已升档时直接交棒）。
    /// 返回本次深度（米），仅保留签名兼容，不再用于外部入账；深度改由 BeginRise 起跳时入账。
    /// 短按（不足 1s）= 1 倍；按住满 1/2/3s 分别按档位倍率 2/3/4 倍。
    /// </summary>
    public float ReleaseHold()
    {
        if (!_fingerDown && !_holding) return 0f;
        if (_holdSuspended)
        {
            ClearSuspendedState();
            _fingerDown = false;
            _holding = false;
            ResetChargeTier();
            _holdEmitting = false;
            _pressAt = -1f;
            _riseMul = 1f;
            EndHoldParticles();
            SetHold(false);
            ClearPendingChargeIfNotEntered("ReleaseHold(suspended)");
            return 0f;
        }
        _fingerDown = false;
        _holdResumePending = false;
        _upReplayPress = false;
        _upReplayScreenPos = Vector3.zero;
        _pressAt = -1f;
        _holding = false;
        SetHold(false);
        EndHoldParticles();
        ClearPendingChargeIfNotEntered("ReleaseHold");

        int tier = _chargeTier;
        ResetChargeTier();
        _riseMul = ChargeTierMul(tier);

        // 蓄力还没播完就松手不抢跑：等 clip 播完，由动画机 Charge→Up 自动进 Up。
        // 只有已升档（按住已满 1s）时才立即交棒，避免 Holding=false 后多等一帧。
        bool chargeDone = tier > 0 || (_phase == Phase.Charge && ChargeFrozen());
        if (chargeDone)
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
        bool wasBusy = _pendingCharge || _phase == Phase.Charge || _phase == Phase.Up;
        bool wasUp = _phase == Phase.Up;
        if (wasUp && _instance != null)
        {
            // 取消上浮：当前位置作为新基准，避免回 Idle 后瞬移回旧 _basePos
            _basePos = _instance.transform.position;
            yawDegrees = Mathf.DeltaAngle(0f, _instance.transform.eulerAngles.y);
        }
        _holding = false;
        _pendingCharge = false;
        _pendingChargeAt = -10f;
        _upStarted = false;
        _idleHandoff = false;
        _chargeSfxPlayed = false;
        _interruptBlend = false;
        _chargeIdleSince = -1f;
        _fingerDown = false;
        ResetChargeTier();
        _holdEmitting = false;
        _pressAt = -1f;
        _riseMul = 1f;
        ClearSuspendedState();
        EndHoldParticles();
        SetHold(false);
        if (!wasBusy)
        {
            _cancellingToIdle = false;
            _cancellingToIdleAt = -10f;
            Diag("[JellyCancel]", "CancelPress noop wasBusy=false wasUp=false");
            return;
        }

        _phase = Phase.Idle;
        if (HasAnim)
        {
            _anim.ResetTrigger(GoParam);
            _anim.speed = 1f;
            _anim.CrossFadeInFixedTime("Idle", IdleToChargeBlend * 0.5f, 0, 0f);
            // 回 Idle 过渡期间标记，Sync 不得把源状态 Charge/Up 回写；稳定 Idle 或 0.3s 兜底后清除
            _cancellingToIdle = true;
            _cancellingToIdleAt = Time.time;
        }
        else
        {
            _cancellingToIdle = false;
            _cancellingToIdleAt = -10f;
        }
        SleepBugAudio.I?.StopAnimSfx();
        _snow?.EndRise();
        Diag("[JellyCancel]", "CancelPress wasBusy=true wasUp=" + wasUp);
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

    static float ChargeTierMul(int tier)
    {
        switch (tier)
        {
            case 3: return ChargeTier3Mul;
            case 2: return ChargeTier2Mul;
            case 1: return ChargeTier1Mul;
            default: return ChargeTier0Mul;
        }
    }

    /// <summary>清当前档位与已响档记录（重置/取消/松手路径统一调用）。</summary>
    void ResetChargeTier()
    {
        _chargeTier = 0;
        _chargeTierBeeped = 0;
    }

    void TickHold()
    {
        if (!_fingerDown) return;
        // 挂起态：按住满 0.7s 直接打断当前动画进 Charge，不等自然播完
        if (_holdSuspended)
        {
            if (_pressAt > 0f && Time.time >= _pressAt + HoldInterruptSec)
                InterruptToCharge();
            return;
        }
        // Up 重播按压：短按窗口内不蓄力/不形变/不冒海雪；超窗仍未松则转挂起等 0.7s 打断
        if (_upReplayPress)
        {
            if (_pressAt > 0f && Time.time >= _pressAt + HoldInterruptSec)
            {
                InterruptToCharge();
                return;
            }
            if (Time.time >= _pressAt + UpReplayTapWindow)
                SuspendUpReplayPress();
            return;
        }
        // 长按海雪只服务蓄力；续接上浮的那次按下只用于计深度，不冒海雪
        if (_phase != Phase.Charge) return;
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

        // 三档进阶：从按下起算，满 1/2/3s 各升一档；达档即播该档嘟音（每档只响一次）
        if (_pressAt <= 0f) return;
        float held = Time.time - _pressAt;
        int tier = 0;
        if (held >= ChargeTier3Sec) tier = 3;
        else if (held >= ChargeTier2Sec) tier = 2;
        else if (held >= ChargeTier1Sec) tier = 1;
        if (tier <= _chargeTier) return;
        _chargeTier = tier;
        while (_chargeTierBeeped < _chargeTier)
        {
            _chargeTierBeeped++;
            SleepBugAudio.I?.PlayChargeTierBeep(_chargeTierBeeped);
        }
        if (_chargeTier == 3 && Random.value < ChargeAlertChance)
            ShowAlertMark();
    }

    void TickHoldDeform()
    {
        float dt = Time.deltaTime;
        bool charging = _phase == Phase.Charge && _fingerDown && !_holdSuspended;
        if (charging)
        {
            _holdDeformT += dt;
            float s = 1f - Mathf.Exp(-_holdDeformT / HoldSquashTau); // 0→1，永不到 1
            _holdSquash = HoldSquashMax * s;                          // →0.2，永不超
            if (_holdSquash >= HoldSinkStart) _holdSinkT += dt;       // 压缩过 0.1 才开始下沉
            _holdSink = HoldSinkMax * (1f - Mathf.Exp(-_holdSinkT / HoldSinkTau)); // →0.5，永不到
        }
        else
        {
            float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.02f, HoldRecoverTau));
            _holdSquash = Mathf.Lerp(_holdSquash, 0f, k);
            _holdSink = Mathf.Lerp(_holdSink, 0f, k);
            if (_holdSquash < 0.002f) _holdSquash = 0f;
            if (_holdSink < 0.005f) _holdSink = 0f;
            if (_holdSquash <= 0f) { _holdDeformT = 0f; _holdSinkT = 0f; }
        }
    }

    void ApplyHoldDeform()
    {
        if (_instance == null) return;
        var tr = _instance.transform;
        tr.localScale = new Vector3(_baseScale.x, _baseScale.y * (1f - _holdSquash), _baseScale.z);
        tr.position += Vector3.down * _holdSink;
        float amp = HoldRollDeg * Mathf.Clamp01(_holdSquash / HoldSquashMax);
        if (amp > 0.01f)
        {
            float roll = Mathf.Sin(_holdDeformT * Mathf.PI * 2f * HoldRollHz) * amp;
            tr.rotation = tr.rotation * Quaternion.Euler(0f, 0f, roll);
        }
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
        _idleHandoff = false;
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
        // 深度只在本次按压真正起跳时入账（方案 A）；废按/挂起/取消/点本体不入账
        float mul = Mathf.Max(1f, _riseMul);
        float meters = (DriftSystem.Instance != null ? DriftSystem.Instance.ShortTapMeters : 0.25f) * mul;
        if (DriftSystem.Instance != null && meters > 0f)
            DriftSystem.Instance.AddDepth(meters);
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
        _idleHandoff = false;
        _longRise = false;
        _pendingCharge = false;
        _chargeSfxPlayed = false;
        ResetChargeGuards();
        _breathMix = 0f;
        if (HasAnim)
        {
            _anim.ResetTrigger(GoParam);
            _anim.speed = 1f;
        }
        SleepBugAudio.I?.StopAnimSfx();
        _snow?.EndRise();
        TryResumeSuspendedPress();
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
        FaceAlertToCamera();
    }

    void FollowCamera()
    {
        var cam = Camera.main;
        if (cam == null || _instance == null) return;
        cam.fieldOfView = camFov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        // 竖直跟随缓冲：短按/长按两套手感；仅 Y 滞后，X/Z 仍取角色当前值
        float rawY = _phase == Phase.Up ? _instance.transform.position.y : _basePos.y;
        bool snapped = false;
        if (!_camInit || Mathf.Abs(rawY - _camLookY) > camSnapDistance)
        {
            // 首帧 / 传送·换深度·重生导致的目标突变：直接吸附，跳过预判
            _camLookY = rawY;
            _camYVel = 0f;
            _camVy = 0f;
            _camPrevRawY = rawY;
            _camLeadScale = 1f;
            _camInit = true;
            snapped = true;
        }

        if (!snapped)
        {
            float vy = (rawY - _camPrevRawY) / Mathf.Max(1e-4f, Time.deltaTime);
            _camVy = Mathf.Lerp(_camVy, vy, 0.2f);

            // 长按结束后预判量在 camLeadFade 内平滑衰减到 0 → 减速滑停
            _camLeadScale = _longRise
                ? 1f
                : Mathf.MoveTowards(_camLeadScale, 0f, Time.deltaTime / Mathf.Max(0.05f, camLeadFade));

            // 长按带预判：镜头提前起步；短按/结束后随 _camLeadScale 平滑衰减
            float lead = Mathf.Clamp(_camVy * camLeadLong, -camLeadMax, camLeadMax) * _camLeadScale;
            float targetY = rawY + lead;
            // 衰减期 _camLeadScale 仍 >0.01，继续用长按的软平滑，避免收尾瞬间收紧
            bool soft = _longRise || _camLeadScale > 0.01f;
            float smooth = soft ? camSmoothLong : camSmoothNormal;
            float maxSpeed = soft ? camFollowMaxSpeed * 1.5f : camFollowMaxSpeed;

            _camLookY = Mathf.SmoothDamp(_camLookY, targetY, ref _camYVel,
                smooth, maxSpeed, Time.deltaTime);
            _camPrevRawY = rawY;
        }
        var look = new Vector3(_instance.transform.position.x, _camLookY, _instance.transform.position.z);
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
        bool idleActive = _instance != null && _phase == Phase.Idle
                          && !_pendingCharge && !_holding && !_fingerDown;
        SleepBugAudio.I?.SetIdleAmb(idleActive);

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
        if (_pendingCharge && Time.time - _pendingChargeAt >= PendingChargeTimeout)
        {
            _pendingCharge = false;
            _pendingChargeAt = -10f;
            Diag("[JellyChargeGuard]", "pendingCharge timeout clear");
        }

        TickHold();
        SyncPhaseFromAnimator();
        // 飘标独立定时隐藏，不跟随反应动画时长；避免激活的 Renderer 长时间扩大 HitsJellyBody 的点击 Bounds
        if (_alertRoot != null && _alertRoot.activeSelf
            && Time.time - _alertShowAt >= AlertLifetime)
            _alertRoot.SetActive(false);
        TickHoldDeform();

        if (_phase == Phase.Up)
        {
            _riseFrom += autoDelta;
            _riseTo += autoDelta;
            _riseT += Time.deltaTime / Mathf.Max(0.05f, _riseDur);
            float u = Mathf.Clamp01(_riseT);
            // 上升 85% 主动交棒给 Idle：过渡落在 Up 仍在运动的段落，消除片尾定格
            if (!_idleHandoff && HasAnim && u >= 0.85f)
            {
                _idleHandoff = true;
                _anim.CrossFadeInFixedTime("Idle", 0.30f, 0, 0f);
            }
            // 0–0.25s 余弦起步 → 0.25–0.8s 匀速 → 0.8–2.0s 余弦减速（面积 1.275）
            const float startSec = 0.25f;
            const float coastSec = 0.8f;
            const float totalSec = 2f;
            const float decelDur = totalSec - coastSec; // 1.2
            const float area = 1.275f; // 0.125 + 0.55 + 0.6
            float tSec = u * totalSec;
            float ease;
            if (tSec <= startSec)
            {
                // 余弦加速：起止加速度为 0，0→0.25s 位移 0.125
                ease = 0.5f * (tSec
                    - (startSec / Mathf.PI) * Mathf.Sin(Mathf.PI * tSec / startSec)) / area;
            }
            else if (tSec <= coastSec)
            {
                ease = (0.125f + (tSec - startSec)) / area;
            }
            else
            {
                float tDecel = tSec - coastSec;
                float dist = 0.125f + 0.55f + 0.5f * (tDecel
                    + (decelDur / Mathf.PI) * Mathf.Sin(Mathf.PI * tDecel / decelDur));
                ease = dist / area;
            }
            _instance.transform.position = Vector3.LerpUnclamped(_riseFrom, _riseTo, Mathf.Clamp01(ease));
            float yaw = Mathf.LerpAngle(_riseYawFrom, _riseYawTo, Mathf.Clamp01(ease));
            _instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (_longRise)
                TickLongRiseBubbles();

            // 位移走完：等动画机回到 Idle 再收尾；若已 Idle 则立刻收尾
            if (u >= 1f && (!HasAnim || IsAnimIdleSettled()))
                FinishRise();
            ApplyHoldDeform();
            return;
        }
        else if (_phase == Phase.Charge)
        {
            // 蓄力时每帧写一次位置/朝向，避免 Charge 播完冻住
            _instance.transform.position = _basePos + breathe;
            _instance.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        }

        TickIdleYawRecover();
        _instance.transform.position = _basePos + breathe;
        if (_phase == Phase.Idle)
            _instance.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        ApplyHoldDeform();
    }

    /// <summary>
    /// 未点击的 Idle：朝正脸（FaceYaw）平滑收回，在当前这一圈 Idle 内收完。
    /// 不用循环切点瞬间跳转——会和 Idle 循环叠成闪一下。
    /// </summary>
    void TickIdleYawRecover()
    {
        if (_phase != Phase.Idle || _instance == null) return;
        if (_fingerDown || _pendingCharge || _holding) return;

        float need = Mathf.DeltaAngle(yawDegrees, BaseYaw);
        if (Mathf.Abs(need) < 0.05f)
        {
            yawDegrees = BaseYaw;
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
        yawDegrees = Mathf.MoveTowardsAngle(yawDegrees, BaseYaw, degPerSec * Time.deltaTime);
    }

    /// <summary>点击后只发 Go，由动画机切 Charge；代码不再 CrossFade。</summary>
    void FireGoToCharge()
    {
        if (!HasAnim)
        {
            _pendingCharge = false;
            _pendingChargeAt = -10f;
            _phase = Phase.Charge;
            _chargeSfxPlayed = true;
            _chargeStartedAt = Time.time;
            ArmChargeEnter();
            ResetHoldTimingOnChargeEntry();
            SleepBugAudio.I?.PlayCharge(ChargeDuration);
            // 无动画机：短蓄力后直接起跳
            BeginRise();
            return;
        }

        var st = _anim.GetCurrentAnimatorStateInfo(0);
        if (!st.IsName("Idle") && !IsAnimEntering("Charge"))
        {
            // 动画机既不在 Idle 也未进入 Charge：清掉残留待蓄力，避免后续幽灵触发
            _pendingCharge = false;
            _pendingChargeAt = -10f;
            Diag("[JellyReject]", "FireGoToCharge silent-return");
            return;
        }

        _pendingCharge = false;
        _pendingChargeAt = -10f;
        _phase = Phase.Charge;
        _upStarted = false;
        _chargeStartedAt = Time.time;
        ArmChargeEnter();
        ResetHoldTimingOnChargeEntry();
        _anim.SetBool(HoldParam, _fingerDown);
        _anim.ResetTrigger(GoParam);
        _anim.SetTrigger(GoParam);
        if (!_chargeSfxPlayed)
        {
            _chargeSfxPlayed = true;
            SleepBugAudio.I?.PlayCharge(ChargeDuration);
        }
    }

    /// <summary>挂起接续真正进入 Charge 时才重置蓄力计时/形变/海雪/蓄满判定。</summary>
    void ResetHoldTimingOnChargeEntry()
    {
        if (!_holdResumePending) return;
        _holdResumePending = false;
        _pressAt = Time.time;
        ResetChargeTier();
        _holdEmitting = false;
        _holdDeformT = 0f;
        _holdSquash = 0f;
        _holdSink = 0f;
        _holdSinkT = 0f;
    }

    /// <summary>跟动画机状态同步 Phase；位移/音效在进出 Up 时触发。</summary>
    void SyncPhaseFromAnimator()
    {
        if (!HasAnim) return;

        if (_cancellingToIdle)
        {
            // CancelPress 回 Idle 过渡中：禁止把源状态 Charge/Up 回写成 _phase，否则会永久卡 Idle 动画 + Charge 逻辑
            if (IsAnimIdleSettled())
            {
                _cancellingToIdle = false;
                _cancellingToIdleAt = -10f;
                _phase = Phase.Idle;
                _chargeIdleSince = -1f;
                return;
            }
            if (Time.time - _cancellingToIdleAt >= CancelToIdleTimeout)
            {
                Diag("[JellyChargeGuard]", "cancel-to-idle timeout -> Play Idle");
                _cancellingToIdle = false;
                _cancellingToIdleAt = -10f;
                _interruptBlend = false;
                _pendingCharge = false;
                _pendingChargeAt = -10f;
                _upStarted = false;
                _idleHandoff = false;
                _holdSuspended = false;
                _suspendScreenPos = Vector3.zero;
                _holdResumePending = false;
                _upReplayPress = false;
                _upReplayScreenPos = Vector3.zero;
                _phase = Phase.Idle;
                _chargeIdleSince = -1f;
                _anim.ResetTrigger(GoParam);
                _anim.SetBool(HoldParam, false);
                _anim.speed = 1f;
                _anim.Play("Idle", 0, 0f);
            }
            return;
        }

        if (_interruptBlend)
        {
            bool inTrans = _anim.IsInTransition(0);
            bool curUp = _anim.GetCurrentAnimatorStateInfo(0).IsName("Up");
            if (inTrans || curUp)
            {
                _phase = Phase.Charge;
                _chargeIdleSince = -1f;
                // CrossFade 没接上时，硬切回 Charge，避免卡在半截 Up
                if (curUp && !inTrans && Time.time > _chargeStartedAt + 0.05f)
                    _anim.Play("Charge", 0, 0f);
                return;
            }
            Diag("[JellyInterrupt]", "Sync clear interruptBlend");
            _interruptBlend = false;
            _chargeIdleSince = -1f;
        }

        // 点戳本体的 Idle2/Idle3 反应：播放及回 Idle 的融合期间都算 Reaction
        if (IsAnimInOrEntering(ReactionIdle2) || IsAnimInOrEntering(ReactionIdle3))
        {
            _phase = Phase.Reaction;
            _chargeIdleSince = -1f;
            return;
        }

        bool inCharge = IsAnimInOrEntering("Charge");
        bool inUp = IsAnimInOrEntering("Up");
        bool inIdle = IsAnimIdleSettled();

        if (inUp)
        {
            _chargeIdleSince = -1f;
            if (!_upStarted)
                BeginRise();
            else
                _phase = Phase.Up;
            return;
        }

        if (inCharge)
        {
            if (_phase != Phase.Charge)
                _chargeArmedAt = Time.time;
            _chargeIdleSince = -1f;
            _phase = Phase.Charge;
            if (!_chargeSfxPlayed)
            {
                _chargeSfxPlayed = true;
                SleepBugAudio.I?.PlayCharge(ChargeDuration);
            }
            return;
        }

        if (inIdle && _phase == Phase.Charge)
        {
            // Charge 保护期限：仅过渡中/正在进入 Charge/宽限期内保留；Animator 稳定 Idle 超过 0.2s 即复位
            if (_chargeIdleSince < 0f) _chargeIdleSince = Time.time;
            if (Time.time - _chargeArmedAt < ChargeIdleGraceSec ||
                Time.time - _chargeIdleSince < ChargeIdleGraceSec)
                return;
            Diag("[JellyChargeGuard]", "charge-idle grace timeout -> reset Idle");
            _interruptBlend = false;
            _pendingCharge = false;
            _pendingChargeAt = -10f;
            _upStarted = false;
            _idleHandoff = false;
            _chargeIdleSince = -1f;
            _holding = false;
            ResetChargeTier();
            _pressAt = -1f;
            SetHold(false);
            EndHoldParticles();
            _phase = Phase.Idle;
            _anim.ResetTrigger(GoParam);
            _anim.speed = 1f;
            // 手指仍按住且本次按压未重试过：允许再排一次 Charge，不永久拒绝
            if (_fingerDown && !_holdSuspended && !_upReplayPress && !_chargeRetryUsed)
            {
                _chargeRetryUsed = true;
                ArmPendingCharge();
                _holding = true;
                _pressAt = Time.time;
                SetHold(true);
                Diag("[JellyChargeGuard]", "re-arm pendingCharge retry=1");
            }
            return;
        }

        if (!inIdle)
            _chargeIdleSince = -1f;

        if (inIdle && _phase == Phase.Up && _upStarted)
        {
            // 交棒后动画会先到 Idle：位移未到 95% 时继续留在 Up，让位移自己走完
            if (_riseT < 0.95f)
                return;
            // 位移已接近完成，瞬移到位再收尾
            _riseT = 1f;
            _instance.transform.position = _riseTo;
            FinishRise();
        }
        else if (inIdle && _phase != Phase.Charge)
        {
            // Charge 刚 SetTrigger(Go) 时可能仍停在 Idle 一帧，不要打回 Idle
            _phase = Phase.Idle;
        }
        if (_phase == Phase.Idle && _holdSuspended)
            TryResumeSuspendedPress();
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
        SleepBugAudio.I?.SetIdleAmb(false);
        CleanupGels();
        ClearAlertMark();
        ClearSuspendedState();
    }
}
