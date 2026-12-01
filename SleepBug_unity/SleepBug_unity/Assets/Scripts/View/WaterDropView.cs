using System;
using UnityEngine;

/// <summary>
/// 场景水滴：静态 <c>S_DropDot</c>；收集时缩放淡出，不再播序列帧。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class WaterDropView : MonoBehaviour
{
    public const string IdleState = "Idle";
    public const string CollectState = "Collect";
    public const string CollectTrigger = "Collect";

    SpriteRenderer _sr;
    Action _onCollectDone;
    bool _collecting;
    float _collectT;
    float _collectDur = 0.45f;
    Vector3 _baseScale;

    const float DefaultScale = 0.45f;

    public bool IsCollecting => _collecting;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _baseScale = Vector3.one * DefaultScale;
        ApplyDotSprite();
        var anim = GetComponent<Animator>();
        if (anim != null) anim.enabled = false;
    }

    void ApplyDotSprite()
    {
        if (_sr == null) return;
        var sp = UiSlices.Get(UiSlices.DropDot);
        if (sp != null) _sr.sprite = sp;
    }

    public void ResetIdle()
    {
        _collecting = false;
        _onCollectDone = null;
        _collectT = 0f;
        transform.localScale = _baseScale;
        if (_sr != null)
        {
            var c = _sr.color;
            c.a = 1f;
            _sr.color = c;
            ApplyDotSprite();
        }
    }

    public void PlayCollect(Action onDone)
    {
        if (_collecting) return;
        _collecting = true;
        _onCollectDone = onDone;
        _collectT = 0f;
    }

    void Update()
    {
        if (_collecting) TickCollect();
    }

    void TickCollect()
    {
        _collectT += Time.deltaTime;
        float u = Mathf.Clamp01(_collectT / _collectDur);

        float scale = u < 0.35f
            ? Mathf.Lerp(DefaultScale, DefaultScale * 1.55f, u / 0.35f)
            : Mathf.Lerp(DefaultScale * 1.55f, 0.05f, (u - 0.35f) / 0.65f);
        transform.localScale = new Vector3(scale, scale, 1f);
        if (_sr != null)
        {
            var c = _sr.color;
            c.a = u < 0.5f ? 1f : 1f - (u - 0.5f) / 0.5f;
            _sr.color = c;
        }

        if (u < 1f) return;
        _collecting = false;
        var cb = _onCollectDone;
        _onCollectDone = null;
        cb?.Invoke();
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = cam.transform.rotation;
    }

    /// <summary>运行时拼一个可显示的水滴（无 Prefab 时）。</summary>
    public static GameObject CreateRuntime()
    {
        var go = new GameObject("WaterDrop");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        var view = go.AddComponent<WaterDropView>();
        view.ApplyDotSprite();
        go.transform.localScale = Vector3.one * DefaultScale;
        return go;
    }
}
