// 潮涌井柱子技能类型。
// 提取为全局 public enum，供 TidePegMarker（独立文件）与 TideWellPreview 共用，
// 因为 TideWellPreview 内的 private enum 无法被独立脚本引用。
public enum PegSkill
{
    None,       // 普通柱
    Split,      // 分裂
    Drop,       // 琥珀金球
    Explosion,  // 爆炸
}
