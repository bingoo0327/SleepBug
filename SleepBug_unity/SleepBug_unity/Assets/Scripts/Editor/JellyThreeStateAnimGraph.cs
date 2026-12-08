using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// 可玩形态（水母/章鱼等）三态 Animator 的唯一建图入口。
/// 规范见 项目文档/33-水母三态动画规范.md：Idle→Charge→Up→Idle，禁止各 Tool 自写残缺图。
/// </summary>
public static class JellyThreeStateAnimGraph
{
    public const string GoParam = "Go";
    public const string HoldParam = "Holding";
    public const string Idle = "Idle";
    public const string Charge = "Charge";
    public const string Up = "Up";
    /// <summary>可选反应待机态：点戳本体时单次播放，播完回 Idle。</summary>
    public const string Idle2 = "Idle2";
    public const string Idle3 = "Idle3";

    /// <summary>
    /// 在 controllerPath 写入完整三态图。clips 缺一则拒绝写入并返回 null。
    /// idle2/idle3 为可选反应待机：传入才建 Idle2/Idle3 态及回 Idle 的边，缺失不报错。
    /// </summary>
    public static AnimatorController Build(
        string controllerPath,
        AnimationClip idle,
        AnimationClip charge,
        AnimationClip up,
        AnimationClip idle2 = null,
        AnimationClip idle3 = null)
    {
        if (string.IsNullOrEmpty(controllerPath))
        {
            Debug.LogError("[JellyThreeStateAnimGraph] controllerPath 为空");
            return null;
        }
        if (idle == null || charge == null || up == null)
        {
            Debug.LogError(
                "[JellyThreeStateAnimGraph] 拒绝写入残缺 Controller（需 Idle+Charge+Up）→ " + controllerPath +
                "\n idle=" + (idle != null) + " charge=" + (charge != null) + " up=" + (up != null));
            return null;
        }

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        EnsureParam(controller, GoParam, AnimatorControllerParameterType.Trigger);
        EnsureParam(controller, HoldParam, AnimatorControllerParameterType.Bool);

        var sm = controller.layers[0].stateMachine;
        foreach (var child in sm.states.ToArray())
            sm.RemoveState(child.state);

        var idleState = sm.AddState(Idle, new Vector3(260, 80, 0));
        idleState.motion = idle;
        var chargeState = sm.AddState(Charge, new Vector3(260, 220, 0));
        chargeState.motion = charge;
        var upState = sm.AddState(Up, new Vector3(520, 150, 0));
        upState.motion = up;
        sm.defaultState = idleState;

        if (charge.length > 0.05f)
            chargeState.speed = charge.length / JellyViewController.ChargeDuration;
        if (up.length > 0.05f)
            upState.speed = up.length / JellyViewController.RiseDuration;

        // Idle --Go--> Charge
        var idleToCharge = idleState.AddTransition(chargeState);
        idleToCharge.hasExitTime = false;
        idleToCharge.hasFixedDuration = true;
        idleToCharge.duration = 0.28f;
        idleToCharge.interruptionSource = TransitionInterruptionSource.None;
        idleToCharge.AddCondition(AnimatorConditionMode.If, 0, GoParam);

        // Charge --Go--> Charge（播放中再点）
        var chargeRestart = chargeState.AddTransition(chargeState);
        chargeRestart.hasExitTime = false;
        chargeRestart.hasFixedDuration = true;
        chargeRestart.duration = 0.2f;
        chargeRestart.interruptionSource = TransitionInterruptionSource.None;
        chargeRestart.AddCondition(AnimatorConditionMode.If, 0, GoParam);

        // Charge --ExitTime + !Holding--> Up（缺这条会卡在蓄力）
        var chargeToUp = chargeState.AddTransition(upState);
        chargeToUp.hasExitTime = true;
        chargeToUp.exitTime = 1f;
        chargeToUp.hasFixedDuration = true;
        chargeToUp.duration = 0.18f;
        chargeToUp.interruptionSource = TransitionInterruptionSource.Source;
        chargeToUp.AddCondition(AnimatorConditionMode.IfNot, 0, HoldParam);

        // Up --Go--> Charge（上升中再点）
        var upRestart = upState.AddTransition(chargeState);
        upRestart.hasExitTime = false;
        upRestart.hasFixedDuration = true;
        upRestart.duration = 0.2f;
        upRestart.interruptionSource = TransitionInterruptionSource.None;
        upRestart.AddCondition(AnimatorConditionMode.If, 0, GoParam);

        // Up --ExitTime--> Idle
        var upToIdle = upState.AddTransition(idleState);
        upToIdle.hasExitTime = true;
        upToIdle.exitTime = 1f;
        upToIdle.hasFixedDuration = true;
        upToIdle.duration = 0.15f;
        upToIdle.interruptionSource = TransitionInterruptionSource.Source;

        // 可选反应待机：播完自动回 Idle；Go 可打断进入 Charge（与 Idle→Charge 同规则）
        AddReactionState(sm, idle2, Idle2, new Vector3(80, 80, 0), idleState, chargeState);
        AddReactionState(sm, idle3, Idle3, new Vector3(80, 220, 0), idleState, chargeState);

        if (!TryValidate(controller, out var err))
        {
            Debug.LogError("[JellyThreeStateAnimGraph] 建图后自检失败 " + controllerPath + "：\n" + err);
            return null;
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    /// <summary>
    /// 追加一个可选反应待机态：clip 为空则整态跳过。
    /// ExitTime→Idle；Go→Charge（与 Idle→Charge 的打断规则保持一致）。
    /// </summary>
    static void AddReactionState(
        AnimatorStateMachine sm,
        AnimationClip clip,
        string stateName,
        Vector3 position,
        AnimatorState idleState,
        AnimatorState chargeState)
    {
        if (clip == null) return;

        var state = sm.AddState(stateName, position);
        state.motion = clip;

        // Idle2/Idle3 --ExitTime--> Idle
        var toIdle = state.AddTransition(idleState);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 1f;
        toIdle.hasFixedDuration = true;
        toIdle.duration = 0.15f;
        toIdle.interruptionSource = TransitionInterruptionSource.Source;

        // Idle2/Idle3 --Go--> Charge
        var toCharge = state.AddTransition(chargeState);
        toCharge.hasExitTime = false;
        toCharge.hasFixedDuration = true;
        toCharge.duration = 0.28f;
        toCharge.interruptionSource = TransitionInterruptionSource.None;
        toCharge.AddCondition(AnimatorConditionMode.If, 0, GoParam);
    }

    public static bool TryValidate(RuntimeAnimatorController runtime, out string error)
    {
        error = null;
        var controller = runtime as AnimatorController;
        if (controller == null)
        {
            // 可能是运行时 override；尽量从 asset 路径再载
            var path = AssetDatabase.GetAssetPath(runtime);
            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        }
        if (controller == null || controller.layers == null || controller.layers.Length == 0)
        {
            error = "不是 AnimatorController 或无层";
            return false;
        }

        var sm = controller.layers[0].stateMachine;
        AnimatorState idle = null, charge = null, up = null;
        foreach (var child in sm.states)
        {
            if (child.state.name == Idle) idle = child.state;
            else if (child.state.name == Charge) charge = child.state;
            else if (child.state.name == Up) up = child.state;
        }
        if (idle == null || charge == null || up == null)
        {
            error = "缺少状态 Idle/Charge/Up（现有：" +
                    string.Join(",", sm.states.Select(s => s.state.name)) + "）";
            return false;
        }
        if (sm.defaultState != idle)
        {
            error = "defaultState 不是 Idle";
            return false;
        }
        if (!HasTransition(idle, charge, needGo: true, needExitTime: false))
        {
            error = "缺少 Idle→Charge（Trigger Go）";
            return false;
        }
        if (!HasTransition(charge, up, needGo: false, needExitTime: true, needNotHolding: true))
        {
            error = "缺少 Charge→Up（ExitTime + !Holding）——会导致卡在蓄力";
            return false;
        }
        if (!HasTransition(up, idle, needGo: false, needExitTime: true))
        {
            error = "缺少 Up→Idle（ExitTime）";
            return false;
        }
        if (!controller.parameters.Any(p => p.name == GoParam && p.type == AnimatorControllerParameterType.Trigger))
        {
            error = "缺少参数 Trigger Go";
            return false;
        }
        if (!controller.parameters.Any(p => p.name == HoldParam && p.type == AnimatorControllerParameterType.Bool))
        {
            error = "缺少参数 Bool Holding";
            return false;
        }
        return true;
    }

    static bool HasTransition(
        AnimatorState from,
        AnimatorState to,
        bool needGo,
        bool needExitTime,
        bool needNotHolding = false)
    {
        foreach (var t in from.transitions)
        {
            if (t.destinationState != to) continue;
            if (needExitTime && !t.hasExitTime) continue;
            if (!needExitTime && t.hasExitTime) continue;
            if (needGo)
            {
                if (t.conditions == null || t.conditions.Length == 0) continue;
                bool hasGo = false;
                foreach (var c in t.conditions)
                {
                    if (c.parameter == GoParam && c.mode == AnimatorConditionMode.If)
                    {
                        hasGo = true;
                        break;
                    }
                }
                if (!hasGo) continue;
            }
            if (needNotHolding)
            {
                bool hasNotHold = false;
                if (t.conditions != null)
                {
                    foreach (var c in t.conditions)
                    {
                        if (c.parameter == HoldParam && c.mode == AnimatorConditionMode.IfNot)
                        {
                            hasNotHold = true;
                            break;
                        }
                    }
                }
                if (!hasNotHold) continue;
            }
            return true;
        }
        return false;
    }

    static void EnsureParam(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (controller.parameters.Any(p => p.name == name)) return;
        controller.AddParameter(name, type);
    }
}
