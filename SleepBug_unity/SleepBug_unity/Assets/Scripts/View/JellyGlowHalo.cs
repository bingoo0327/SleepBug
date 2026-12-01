using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 旧版身后 SoftGlow 光晕片（已不用）。保留 StripFrom，避免 Prefab 残留。
/// 角色辉光改走材质 HDR → Global Volume Bloom（见 CharacterGlow / JellyGel）。
/// </summary>
public class JellyGlowHalo : MonoBehaviour
{
    public const string CoreName = "JellyGlowCore";
    public const string SoftName = "JellyGlowSoft";

    public void Bind(Transform jelly)
    {
        StripFrom(jelly);
    }

    public void Bind(Transform jelly, Color tint)
    {
        StripFrom(jelly);
    }

    public void Clear() { }

    /// <summary>去掉光环子物体（含 Prefab 里预挂的）。</summary>
    public static void StripFrom(Transform jelly)
    {
        if (jelly == null) return;
        DestroyNamed(jelly, CoreName);
        DestroyNamed(jelly, SoftName);
    }

    static void DestroyNamed(Transform root, string name)
    {
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i] != root && all[i].name == name)
                Object.Destroy(all[i].gameObject);
        }
    }
}
