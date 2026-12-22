using System;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 微信小游戏原生 UI 封装：系统键盘（ShowKeyboard / HideKeyboard / Input / Confirm / Complete）
/// 与剪贴板（SetClipboardData）。键盘为单实例状态机：一次会话的确认 / 取消 / 关闭只会回调一次；
/// 取消或关闭时先解绑三个监听再收起键盘，避免 Complete 二次回调。
/// 编辑器 / 非微信平台只打日志空实现，不调用 WX.*、不抛异常。
/// </summary>
public static class SleepBugNativeUi
{
    /// <summary>小游戏没有 nickname 组件，键盘 maxLength 先放宽到 24 留余量，超长由确认时校验拒绝。</summary>
    public const int KeyboardMaxLength = 24;

    static bool _keyboardActive;

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    static Action<string> _onInput;
    static Action<string> _onConfirm;
    static Action<string> _onCancel;
    static Action<OnKeyboardInputListenerResult> _inputHandler;
    static Action<OnKeyboardInputListenerResult> _confirmHandler;
    static Action<OnKeyboardInputListenerResult> _completeHandler;
#endif

    public static bool IsKeyboardActive => _keyboardActive;

    /// <summary>
    /// 拉起系统键盘。回调约定：onInput 每次输入变化；onConfirm 点键盘完成；onCancel 键盘收起/取消。
    /// onConfirm / onCancel 至多回调一次。返回 false 表示当前平台未拉起键盘（编辑器/非微信）。
    /// </summary>
    public static bool ShowTextKeyboard(string defaultValue, int maxLength,
        Action<string> onInput, Action<string> onConfirm, Action<string> onCancel)
    {
        if (_keyboardActive) CancelKeyboard();

        int limit = maxLength > 0 ? maxLength : KeyboardMaxLength;
        string initial = defaultValue ?? "";

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        try
        {
            _onInput = onInput;
            _onConfirm = onConfirm;
            _onCancel = onCancel;
            _keyboardActive = true;

            _inputHandler = res =>
            {
                if (!_keyboardActive) return;
                var cb = _onInput;
                if (cb == null) return;
                try
                {
                    cb(res != null ? (res.value ?? "") : "");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[SleepBugNativeUi] keyboard input callback exception: " + e.Message);
                }
            };
            _confirmHandler = res =>
            {
                if (!_keyboardActive) return;
                FinishKeyboardInternal(true, res != null ? (res.value ?? "") : "", hide: true);
            };
            _completeHandler = res =>
            {
                if (!_keyboardActive) return;
                FinishKeyboardInternal(false, res != null ? (res.value ?? "") : "", hide: false);
            };

            WX.OnKeyboardInput(_inputHandler);
            WX.OnKeyboardConfirm(_confirmHandler);
            WX.OnKeyboardComplete(_completeHandler);

            WX.ShowKeyboard(new ShowKeyboardOption
            {
                defaultValue = initial,
                maxLength = limit,
                multiple = false,
                confirmHold = false,
                confirmType = "done",
                keyboardType = "text",
                fail = err =>
                {
                    if (!_keyboardActive) return;
                    Debug.LogWarning("[SleepBugNativeUi] ShowKeyboard fail: " + (err != null ? err.errMsg : "?"));
                    FinishKeyboardInternal(false, initial, hide: true);
                },
            });
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugNativeUi] ShowKeyboard exception: " + e.Message);
            if (_keyboardActive) FinishKeyboardInternal(false, initial, hide: true);
            else ClearCallbacks();
            return false;
        }
#else
        Debug.Log("[SleepBugNativeUi][Editor] ShowKeyboard skipped maxLength=" + limit);
        ClearCallbacks();
        _keyboardActive = false;
        return false;
#endif
    }

    /// <summary>统一取消：解绑监听、收起键盘、清理回调；进行中的会话只回调一次 onCancel。</summary>
    public static void CancelKeyboard()
    {
        if (!_keyboardActive)
        {
            ClearCallbacks();
            return;
        }
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        FinishKeyboardInternal(false, "", hide: true);
#else
        _keyboardActive = false;
        ClearCallbacks();
#endif
    }

    /// <summary>复制文本到剪贴板；成功后微信自带“已复制”提示，不再另调 ShowToast。回调 bool 表示成功与否。</summary>
    public static void SetClipboard(string text, Action<bool> onDone)
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        try
        {
            WX.SetClipboardData(new SetClipboardDataOption
            {
                data = text ?? "",
                success = _ =>
                {
                    try { onDone?.Invoke(true); }
                    catch (Exception e) { Debug.LogWarning("[SleepBugNativeUi] clipboard success callback exception: " + e.Message); }
                },
                fail = err =>
                {
                    Debug.LogWarning("[SleepBugNativeUi] SetClipboardData fail: " + (err != null ? err.errMsg : "?"));
                    try { onDone?.Invoke(false); }
                    catch (Exception e) { Debug.LogWarning("[SleepBugNativeUi] clipboard fail callback exception: " + e.Message); }
                },
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugNativeUi] SetClipboardData exception: " + e.Message);
            onDone?.Invoke(false);
        }
#else
        Debug.Log("[SleepBugNativeUi][Editor] SetClipboard skipped len=" + (text != null ? text.Length : 0));
        onDone?.Invoke(false);
#endif
    }

    static void ClearCallbacks()
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        _onInput = null;
        _onConfirm = null;
        _onCancel = null;
#endif
    }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    static void UnbindKeyboardListeners()
    {
        try
        {
            if (_inputHandler != null) WX.OffKeyboardInput(_inputHandler);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugNativeUi] OffKeyboardInput exception: " + e.Message);
        }
        try
        {
            if (_confirmHandler != null) WX.OffKeyboardConfirm(_confirmHandler);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugNativeUi] OffKeyboardConfirm exception: " + e.Message);
        }
        try
        {
            if (_completeHandler != null) WX.OffKeyboardComplete(_completeHandler);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugNativeUi] OffKeyboardComplete exception: " + e.Message);
        }
        _inputHandler = null;
        _confirmHandler = null;
        _completeHandler = null;
    }

    static void HideNativeKeyboard()
    {
        try
        {
            WX.HideKeyboard(new HideKeyboardOption());
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugNativeUi] HideKeyboard exception: " + e.Message);
        }
    }

    static void FinishKeyboardInternal(bool confirmed, string value, bool hide)
    {
        if (!_keyboardActive) return;
        _keyboardActive = false;

        var confirm = _onConfirm;
        var cancel = _onCancel;
        _onInput = null;
        _onConfirm = null;
        _onCancel = null;

        UnbindKeyboardListeners();
        if (hide) HideNativeKeyboard();

        try
        {
            if (confirmed) confirm?.Invoke(value ?? "");
            else cancel?.Invoke(value ?? "");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugNativeUi] keyboard finish callback exception: " + e.Message);
        }
    }
#endif
}
