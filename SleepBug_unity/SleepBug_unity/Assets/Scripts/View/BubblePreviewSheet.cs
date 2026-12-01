using UnityEngine;

/// <summary>
/// 仅编辑器用的气泡预览片标记。运行时 BubbleSystem 不会用到这个物体。
/// </summary>
public class BubblePreviewSheet : MonoBehaviour
{
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.5f, 0.9f, 1f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
    }
#endif
}
