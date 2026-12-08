using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 七彩稀有小虾：每帧给身体 Gel 实例材质写入循环色相。
/// 只改本实例的 Renderer.materials（Unity 会自动实例化），不回写 M_XiaGel.mat；
/// 眼部 M_XiaEye（SleepBug/ColorUnlit）不参与变色，保持深色。
/// </summary>
public class RainbowXiaColorizer : MonoBehaviour
{
    /// <summary>色相循环速度（圈/秒），可调。</summary>
    const float CycleSpeed = 0.18f;
    const float Saturation = 0.85f;
    const float Value = 1f;
    /// <summary>自发光用稍低饱和，避免色相循环时发白。</summary>
    const float EmissionSaturation = 0.7f;
    const string GelShader = "SleepBug/JellyGel";

    readonly List<Material> _gels = new List<Material>(4);
    float _phase;

    void Awake()
    {
        _phase = Random.value; // 避免多只七彩虾同相
    }

    /// <summary>绑定模型下所有 Gel 实例材质；null / shader 丢失的槽位跳过。</summary>
    public void Bind(GameObject modelRoot)
    {
        _gels.Clear();
        if (modelRoot == null) return;

        var rends = modelRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            var r = rends[i];
            if (r == null) continue;

            var mats = r.materials;
            if (mats == null) continue;
            for (int m = 0; m < mats.Length; m++)
            {
                var mat = mats[m];
                if (mat == null || mat.shader == null) continue;
                if (mat.shader.name != GelShader) continue;
                _gels.Add(mat);
            }
        }

        if (_gels.Count == 0)
            Debug.LogWarning("七彩小虾：未找到 JellyGel 材质，无法变色（" + name + "）");
        else
            Apply(Time.time);
    }

    void Update()
    {
        if (_gels.Count == 0) return;
        Apply(Time.time);
    }

    void Apply(float time)
    {
        float h = Mathf.Repeat(time * CycleSpeed + _phase, 1f);
        Color main = Color.HSVToRGB(h, Saturation, Value);
        Color emission = Color.HSVToRGB(h, EmissionSaturation, Value);

        for (int i = 0; i < _gels.Count; i++)
        {
            var mat = _gels[i];
            if (mat == null) continue;

            SetColor(mat, "_BaseColor", main);
            SetColor(mat, "_MidColor", main);
            SetColor(mat, "_TopColor", main);
            SetColor(mat, "_RimTint", main);
            SetColor(mat, "_EmissionColor", emission);
            SetColor(mat, "_FresnelColor", main);
            SetColor(mat, "_SweepColor", main);
        }
    }

    static void SetColor(Material mat, string prop, Color c)
    {
        if (mat.HasProperty(prop)) mat.SetColor(prop, c);
    }
}
