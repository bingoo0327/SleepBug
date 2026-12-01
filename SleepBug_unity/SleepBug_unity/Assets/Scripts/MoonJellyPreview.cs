using UnityEngine;

/// <summary>
/// 场景入口：把当前主角色（SleepBugAssets.JellyPrefab）交给 DeepSeaBootstrap。
/// </summary>
public class MoonJellyPreview : MonoBehaviour
{
    [SerializeField] GameObject jellyPrefab;
    [SerializeField] AnimationClip swimClip;
    public float framingPad = 2.1f;

    void Awake()
    {
        var boot = GetComponent<DeepSeaBootstrap>();
        if (boot == null) boot = gameObject.AddComponent<DeepSeaBootstrap>();

        // 以 SleepBugAssets 为准，方便切换 MoonJelly / PacificSeaNettle
        var active = Resources.Load<GameObject>(SleepBugAssets.JellyPrefab);
        boot.jellyPrefab = active != null ? active : jellyPrefab;
        if (swimClip != null) boot.swimClip = swimClip;
        enabled = false;
    }
}
