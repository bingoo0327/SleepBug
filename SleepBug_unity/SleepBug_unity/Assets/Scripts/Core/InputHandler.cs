using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 主玩法输入：按下开始 Charge；按住可蓄力。松手播 Up。
/// 未蓄满 = 短按 1 倍；Charge 停住后再按住 0.2s = 3 倍距离与深度。
/// </summary>
[DefaultExecutionOrder(-80)]
public class InputHandler : MonoBehaviour
{
    DriftSystem _drift;
    JellyViewController _jelly;
    TrashSpawner _trash;
    TrialBubbleSpawner _trialBubble;
    RewardBoxSpawner _rewardBox;
    bool _pressing;
    bool _onTrash;
    bool _jellyStarted;
    Vector3 _pressScreen;
    int _lostFrames;
    static readonly List<RaycastResult> Raycasts = new List<RaycastResult>();

    public void Bind(DriftSystem drift, JellyViewController jelly, TrashSpawner trash)
    {
        _drift = drift;
        _jelly = jelly;
        _trash = trash;
    }

    void Update()
    {
        if (_drift == null) return;
        if (_trialBubble == null) _trialBubble = FindObjectOfType<TrialBubbleSpawner>();
        if (_rewardBox == null) _rewardBox = FindObjectOfType<RewardBoxSpawner>();
        if (SettingsPanel.IsOpen || MorphShopPanel.IsOpen
            || SignInPanel.IsOpen || RankPanel.IsOpen
            || SurfaceWonder.IsBlocking || TideSession.BlocksMain
            || BootstrapCover.IsVisible || BootstrapLoading.IsVisible)
        {
            // 面板打开等输入屏蔽场景：丢弃挂起长按意图，不接续、不推进挂起
            _jelly?.ClearSuspendedPress();
            return;
        }

        // 微信小游戏：触摸常映射成鼠标；同时兼容纯 touch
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

        if (down)
        {
            if (OverBlockingUi()) return;
            _pressing = true;
            _jellyStarted = false;
            _lostFrames = 0;
            _pressScreen = PointerScreen();
            // 按下就落在垃圾或小虾上：整段手势只收集，不驱动水母
            _onTrash = HitsCollectable(_pressScreen);
            if (!_onTrash)
            {
                // 点戳本体：Idle 播反应待机，Up 上浮中打断并播反应待机；本次手势不走 ReleaseHold、不改深度
                bool reacted = _jelly != null && HitsJellyBody(_pressScreen) && _jelly.TryPlayReactionInterrupt();
                // Charge/Up/Reaction 期间按下：BeginHold 返回 true 并挂起长按意图，
                // 置 _jellyStarted 保证松手/丢帧/滑收集物时能走到 Jelly 清挂起态
                if (!reacted && _jelly != null && _jelly.BeginHold(_pressScreen))
                    _jellyStarted = true;
            }
        }

        // 按住过程中滑到垃圾或小虾上：改收集，取消已启动的水母
        if (_pressing && !_onTrash && HitsCollectable(PointerScreen()))
        {
            _onTrash = true;
            if (_jellyStarted)
            {
                _jelly?.CancelPress();
                _jellyStarted = false;
            }
        }

        if (_pressing && up)
        {
            _pressing = false;
            _lostFrames = 0;
            var screen = PointerScreen();
            bool hitTrash = _onTrash
                || HitsCollectable(_pressScreen)
                || HitsCollectable(screen);

            if (hitTrash)
            {
                // 仅当已经点到/启动过水母时才取消，避免空闲态重切 Idle 动画导致抖动
                if (_jellyStarted)
                    _jelly?.CancelPress();
                if (!TryCollect(_pressScreen))
                    TryCollect(screen);
                _onTrash = false;
                _jellyStarted = false;
                return;
            }

            if (_jelly != null && _jellyStarted)
            {
                float meters = _jelly.ReleaseHold();
                if (meters > 0f)
                    _drift.AddDepth(meters);
            }
            _jellyStarted = false;
            return;
        }

        // 微信模拟器偶发一帧丢指针，连续丢 3 帧才当松手
        if (_pressing && !held && !up)
        {
            _lostFrames++;
            if (_lostFrames >= 3)
            {
                _pressing = false;
                _lostFrames = 0;
                if (!_onTrash && _jellyStarted && _jelly != null)
                {
                    float meters = _jelly.ReleaseHold();
                    if (meters > 0f)
                        _drift.AddDepth(meters);
                }
                _onTrash = false;
                _jellyStarted = false;
            }
        }
        else if (_pressing)
            _lostFrames = 0;
    }

    static Vector3 PointerScreen()
    {
        if (Input.touchCount > 0) return Input.GetTouch(0).position;
        return Input.mousePosition;
    }

    /// <summary>
    /// 屏幕点是否落在水母本体：Renderer 合并世界包围盒 + 相机射线。
    /// 角色 Prefab 没有 Collider，所以不走物理射线，也不改 Prefab。
    /// </summary>
    bool HitsJellyBody(Vector3 screenPos)
    {
        if (_jelly == null) return false;
        var body = _jelly.Jelly;
        if (body == null) return false;
        var cam = Camera.main;
        if (cam == null) return false;

        var renderers = body.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return false;

        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return bounds.IntersectRay(cam.ScreenPointToRay(screenPos));
    }

    bool HitsCollectable(Vector3 screenPos)
    {
        if (_trialBubble != null && _trialBubble.HitsAt(screenPos))
            return true;
        if (_rewardBox != null && _rewardBox.HitsAt(screenPos))
            return true;
        if (_trash != null && _trash.HitsAt(screenPos))
            return true;
        var xia = FindObjectOfType<XiaSwimmerField>();
        return xia != null && xia.HitsAt(screenPos);
    }

    bool TryCollect(Vector3 screenPos)
    {
        if (_trialBubble != null && _trialBubble.TryTapAt(screenPos))
            return true;
        if (_rewardBox != null && _rewardBox.TryTapAt(screenPos))
            return true;
        if (_trash != null && _trash.TryCollectAt(screenPos))
            return true;
        var xia = FindObjectOfType<XiaSwimmerField>();
        return xia != null && xia.TryCollectAt(screenPos);
    }

    static bool OverBlockingUi()
    {
        var es = EventSystem.current;
        if (es == null) return false;
        var ped = new PointerEventData(es) { position = PointerScreen() };
        Raycasts.Clear();
        es.RaycastAll(ped, Raycasts);
        for (int i = 0; i < Raycasts.Count; i++)
        {
            var go = Raycasts[i].gameObject;
            if (go == null) continue;
            if (go.GetComponent<Button>() != null) return true;
            if (go.GetComponentInParent<Slider>() != null) return true;
            if (go.transform.root != null)
            {
                var root = go.transform.root.name;
                if (root == "SleepBugDebugHud" || root == "SettingsPanel" || root == "MorphShopPanel"
                    || root == "MorphShopPanelHost" || root == "TideCurtainPanel"
                    || root == "TideSkillPanel" || root == "UiModalShell" || root == "TidePegPlay"
                    || root == "BootstrapCover" || root == "BootstrapLoading")
                    return true;
            }
        }
        return false;
    }
}
