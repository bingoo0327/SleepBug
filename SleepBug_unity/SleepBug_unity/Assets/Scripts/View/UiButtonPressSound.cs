using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>按钮按下音色：底栏主按钮用 Tap，弹窗 / 面板按钮用 Ui。</summary>
public enum PressSoundKind
{
    Tap,
    Ui,
}

/// <summary>
/// UI 按钮「按下即响」：挂在与 Button 同一 GameObject 上，在 PointerDown 瞬间播音，
/// 不再等 onClick（抬手）派发。同一对象只会保留一个实例，重复 Attach 不会叠加。
/// </summary>
public class UiButtonPressSound : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] PressSoundKind kind = PressSoundKind.Ui;

    /// <summary>给 Button 所在对象补挂；重复调用不会叠加组件。</summary>
    public static UiButtonPressSound Attach(Button button, PressSoundKind kind)
    {
        return button != null ? Attach(button.gameObject, kind) : null;
    }

    /// <summary>给按钮热区 GameObject 补挂；重复调用不会叠加组件。</summary>
    public static UiButtonPressSound Attach(GameObject go, PressSoundKind kind)
    {
        if (go == null) return null;
        var comp = go.GetComponent<UiButtonPressSound>();
        if (comp == null) comp = go.AddComponent<UiButtonPressSound>();
        comp.kind = kind;
        return comp;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // 不可交互的按钮（满体力广告入口、未解锁/已装备行、锁定的结算按钮等）不发声
        var button = GetComponent<Button>();
        if (button != null && !button.IsInteractable()) return;

        if (kind == PressSoundKind.Tap)
            SleepBugAudio.I?.Tap();
        else
            SleepBugAudio.I?.Ui();
    }
}
