using UnityEngine;
using UnityEngine.UI;

/// <summary>潮涌技能库 Content 引用（挂在 UiModalShell.contentRoot 下）。</summary>
public class TideSkillContentView : MonoBehaviour
{
    /// <summary>旧说明文案（已弃用，Prefab 里会隐藏）。</summary>
    public Text noteText;
    public RectTransform listRoot;
    [Tooltip("技能库列表行 Prefab（TideSkillListRow）")]
    public TideSkillListRowView rowPrefab;
}
