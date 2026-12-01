using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 深度奇观导演：订阅 DriftSystem.Ascended，掷骰选奇观后：
/// ① 先播描述弹窗（写图鉴 / 水滴 / L5 解锁）；② 弹窗结束后在角色下方渐现单片剪影。
/// </summary>
public class WonderDirector : MonoBehaviour
{
    public static WonderDirector I { get; private set; }

    [Header("节奏（doc27 §3.2/§3.3）")]
    public float PClick = 0.025f; // 原 5%，缩小 50% → 2.5%
    public int MinClicksBetween = 3;
    public float MinSecondsBetween = 8f;
    [Tooltip("弹窗播完到剪影渐现的间隔（秒）")]
    public float AfterToastGap = 0.4f;

    DriftSystem _drift;
    Transform _follow;
    GameObject _activeWonder;
    bool _busy;
    int _clicksSinceSpawn;
    float _lastSpawnAt = -999f;
    readonly List<string> _recent = new List<string>();
    Coroutine _run;

    public void Bind(DriftSystem drift, Transform follow)
    {
        _drift = drift;
        _follow = follow;
        if (_drift != null) _drift.Ascended += OnAscended;
    }

    void Awake() { I = this; }

    void OnDestroy()
    {
        if (_drift != null) _drift.Ascended -= OnAscended;
        if (_run != null) StopCoroutine(_run);
        if (I == this) I = null;
    }

    void LateUpdate()
    {
        // 剪影被销毁后清引用，允许下次刷新
        if (_activeWonder == null) return;
    }

    void OnAscended(float meters)
    {
        if (_follow == null || meters <= 0f) return;
        _clicksSinceSpawn++;

        if (_busy || _activeWonder != null) return;
        if (SurfaceWonder.IsBusy || SurfaceWonder.IsBlocking) return;
        if (_clicksSinceSpawn < MinClicksBetween) return;
        if (Time.time - _lastSpawnAt < MinSecondsBetween) return;
        if (Random.value > PClick) return;

        int zone = CurrentZoneIndex();
        var pool = WonderCodex.PoolForZone(zone);
        if (pool.Length == 0) return;

        var pick = WeightedPick(pool);
        if (pick.Id == null) return;
        if (_recent.Contains(pick.Id)) return;

        BeginEncounter(pick);
    }

    /// <summary>调试：强制走「弹窗 → 下方渐现」完整流程。</summary>
    public void DebugForceEncounter(WonderCodex.Entry entry)
    {
        if (entry.Id == null) return;
        if (_run != null) StopCoroutine(_run);
        BeginEncounter(entry);
    }

    void BeginEncounter(WonderCodex.Entry pick)
    {
        _clicksSinceSpawn = 0;
        _lastSpawnAt = Time.time;
        _recent.Add(pick.Id);
        if (_recent.Count > 2) _recent.RemoveAt(0);
        if (_activeWonder != null)
        {
            Destroy(_activeWonder);
            _activeWonder = null;
        }
        Debug.Log("[Wonder] 触发 " + pick.Id + "  L" + pick.Level + " → 先弹窗再下方渐现");
        _run = StartCoroutine(EncounterRoutine(pick));
    }

    IEnumerator EncounterRoutine(WonderCodex.Entry e)
    {
        _busy = true;

        // ① 图鉴 + 水滴 + 弹窗（含 L5 解锁提示入队）
        GrantAndToast(e);

        // 等弹窗与队列播完
        yield return null;
        while (SurfaceWonder.IsBusy)
            yield return null;

        if (AfterToastGap > 0f)
            yield return new WaitForSecondsRealtime(AfterToastGap);

        // ② 角色下方渐现剪影
        if (_follow != null)
        {
            var wf = WonderSilhouetteField.CreateBelow(_follow, e);
            _activeWonder = wf != null ? wf.gameObject : null;
        }

        _busy = false;
        _run = null;
    }

    void GrantAndToast(WonderCodex.Entry e)
    {
        WonderCodexProgress.MarkSeen(e.Id, _drift != null ? _drift.Depth : 0f);

        int drops = WonderCodex.DropRewardOf(e.Level);
        var trash = Object.FindObjectOfType<TrashSpawner>();
        if (trash != null && drops > 0)
            trash.AddDrops(drops);

        if (SurfaceWonder.I == null) return;

        string body = e.Desc;
        if (drops > 0)
            body = (body ?? "") + "\n+" + drops + " 水滴";
        var narrative = SurfaceWonderCatalog.ForWonder(e.Title, body);
        if (!string.IsNullOrEmpty(e.UnlocksForm) && !MorphShop.IsUnlocked(e.UnlocksForm))
        {
            narrative.UnlockFormId = e.UnlocksForm;
            var form = MorphShop.Find(e.UnlocksForm);
            var hint = SurfaceWonderCatalog.ForWonderUnlock(e.Title, form.Name);
            SurfaceWonder.I.PlayEntry(narrative);
            SurfaceWonder.I.PlayEntry(hint);
        }
        else
        {
            if (!string.IsNullOrEmpty(e.UnlocksForm))
                MorphShop.Unlock(e.UnlocksForm);
            SurfaceWonder.I.PlayEntry(narrative);
        }
    }

    int CurrentZoneIndex()
    {
        float d = _drift != null ? _drift.Depth : -90000f;
        DepthZoneSystem.Locate(d, out int a, out _, out _);
        return a;
    }

    static WonderCodex.Entry WeightedPick(WonderCodex.Entry[] pool)
    {
        int total = 0;
        for (int i = 0; i < pool.Length; i++) total += WonderCodex.WeightOf(pool[i].Level);
        if (total <= 0) return pool.Length > 0 ? pool[0] : default;
        int r = Random.Range(0, total);
        int acc = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            acc += WonderCodex.WeightOf(pool[i].Level);
            if (r < acc) return pool[i];
        }
        return pool[pool.Length - 1];
    }
}
