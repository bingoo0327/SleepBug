using UnityEngine;

[DefaultExecutionOrder(-40)]
public class DriftSystem : MonoBehaviour
{
    public const float StartDepth = -90000f;
    public const float EndDepth = 0f;
    public const float TotalSpan = 90000f;

    public float ShortTapMeters = 0.25f;
    public float LongTapMeters = 0.5f;
    public float AutoMetersPerSecond = 0.005f;

    public static DriftSystem Instance { get; private set; }

    public float Depth { get; private set; } = StartDepth;
    public float Rose => TotalSpan + Depth;
    /// <summary>生涯累计上浮米数（破水面重置深度后仍累加）。</summary>
    public float TotalRisen { get; private set; }
    /// <summary>到达水面的次数。</summary>
    public int ClearCount { get; private set; }
    public float LastFrameGain { get; private set; }
    public float VisualSpeed { get; private set; }
    public bool ReachedSurface { get; private set; }
    float _gainThisFrame;
    float _scrollBoost;
    const float BoostDecay = 2.4f;
    const float MaxVisualSpeed = 1.1f;

    public event System.Action<float> DepthChanged;
    public event System.Action SurfaceReached;
    /// <summary>每次成功上浮一段距离（含自动/点击）后触发，meters 为本段实际上浮量。深度奇观系统订阅此事件。</summary>
    public event System.Action<float> Ascended;

    void Awake()
    {
        Instance = this;
        Depth = StartDepth;
        TotalRisen = 0f;
        ClearCount = 0;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (TideSession.BlocksMain) return;
        AddDepth(AutoMetersPerSecond * Time.deltaTime);
    }

    void LateUpdate()
    {
        _scrollBoost = Mathf.MoveTowards(_scrollBoost, 0f, Time.deltaTime * BoostDecay);
        VisualSpeed = Mathf.Min(MaxVisualSpeed, AutoMetersPerSecond + _scrollBoost);
        LastFrameGain = _gainThisFrame;
        _gainThisFrame = 0f;
    }

    public void AddTap(bool isLong)
    {
        AddDepth(isLong ? LongTapMeters : ShortTapMeters);
        _scrollBoost = Mathf.Min(MaxVisualSpeed, _scrollBoost + (isLong ? 0.5f : 0.28f));
    }

    public void AddDepth(float metersUp)
    {
        if (metersUp <= 0f) return;
        LastFrameGain = metersUp;
        _gainThisFrame += metersUp;
        var next = Mathf.Min(EndDepth, Depth + metersUp);
        float applied = next - Depth;
        if (applied <= 0f) return;
        TotalRisen += applied;
        Depth = next;
        DepthChanged?.Invoke(Depth);
        Ascended?.Invoke(applied);
        if (!ReachedSurface && Depth >= EndDepth)
        {
            ReachedSurface = true;
            ClearCount++;
            SurfaceReached?.Invoke();
            Depth = StartDepth;
            ReachedSurface = false;
            DepthChanged?.Invoke(Depth);
        }
    }

    /// <summary>从存档恢复进度（不增加 TotalRisen）。</summary>
    public void ApplySavedProgress(float depth, float totalRisen, int clearCount)
    {
        Depth = Mathf.Clamp(depth, StartDepth, EndDepth);
        TotalRisen = Mathf.Max(0f, totalRisen);
        ClearCount = Mathf.Max(0, clearCount);
        LastFrameGain = 0f;
        _gainThisFrame = 0f;
        ReachedSurface = false;
        DepthChanged?.Invoke(Depth);
    }

    /// <summary>调试用：直接设深度（可升可降），不触发到顶循环。</summary>
    public void DebugSetDepth(float depth)
    {
        depth = Mathf.Clamp(depth, StartDepth, EndDepth - 0.01f);
        if (Mathf.Approximately(depth, Depth)) return;
        // 调试上浮：补上生涯累计差，避免存档写回倒退
        float delta = depth - Depth;
        if (delta > 0f) TotalRisen += delta;
        Depth = depth;
        LastFrameGain = 0f;
        DepthChanged?.Invoke(Depth);
        SleepBugSave.I?.MarkDirty();
    }

    /// <summary>调试用：按已上浮米数设深度（0 = 深渊底，90000 ≈ 水面）。</summary>
    public void DebugSetRose(float rose)
    {
        DebugSetDepth(rose - TotalSpan);
    }

    /// <summary>调试：强制触发一次水面通关（不虚增生涯上浮里程）。</summary>
    public void DebugForceSurface()
    {
        ClearCount++;
        ReachedSurface = true;
        Depth = EndDepth;
        DepthChanged?.Invoke(Depth);
        SurfaceReached?.Invoke();
        Depth = StartDepth;
        ReachedSurface = false;
        DepthChanged?.Invoke(Depth);
        SleepBugSave.I?.MarkDirty();
    }
}
