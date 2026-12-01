using UnityEngine;

/// <summary>
/// 挂在潮涌井每根柱子 GameObject 上，标记其开局技能。
/// 编辑器生成的 TideWellBoard.prefab 用此组件，让用户在 Scene 视图里可视化指定
/// 哪根是技能柱、并可在 Inspector 改材质；运行时 TideWellPreview 读取 skill
/// 初始化碰撞 Peg.Pos 与外观，且拖拽位置后碰撞自动跟随。
/// </summary>
public class TidePegMarker : MonoBehaviour
{
    [Tooltip("该柱的开局技能。None=普通柱；Split=分裂 / Drop=琥珀金球 / Explosion=爆炸")]
    public PegSkill skill = PegSkill.None;
}
