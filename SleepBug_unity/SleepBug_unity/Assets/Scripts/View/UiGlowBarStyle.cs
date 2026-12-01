using System.IO;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 挂在进度条 / 划杆根节点上，Inspector 调渐变色。
/// 编辑器会把渐变烘焙成 <c>Resources/UI/Generated/BarGrad_*.png</c>，写入 Prefab，运行与编辑同源。
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class UiGlowBarStyle : MonoBehaviour
{
    [Header("渐变（沿进度方向）")]
    [Tooltip("竖条底部 / 横条左侧")]
    public Color startColor = new Color(0.28f, 0.78f, 1f, 1f);
    [Tooltip("竖条顶部 / 横条右侧（近白高光）")]
    public Color endColor = new Color(0.95f, 0.99f, 1f, 1f);

    [Header("轨道 / 填充 / 圆点")]
    public Color trackColor = new Color(0.42f, 0.48f, 0.58f, 0.45f);
    public Color coreTint = Color.white;
    public Color knobTint = Color.white;
    [Range(0f, 0.35f)]
    [Tooltip("厚度方向中间略提亮，不影响边缘锋利")]
    public float centerBoost = 0.12f;

    [Header("方向")]
    [Tooltip("竖条=自下而上；横条/划杆=自左向右")]
    public bool vertical = true;

    [Header("引用（可空，自动查找）")]
    public Image trackImage;
    public Image fillRoot;
    public Image coreImage;
    public Image knobImage;

    [Header("烘焙贴图（自动生成，可进 Prefab）")]
    [SerializeField] string gradientKey;
    public Sprite bakedSprite;

    Texture2D _runtimeTex;
    Sprite _runtimeSprite;
    bool _applying;

    const string GenDir = "Assets/Resources/UI/Generated";
    const string GenRes = "UI/Generated/";

    void OnEnable()
    {
        Apply();
    }

    void OnDestroy()
    {
        ReleaseRuntimeSprite();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (_applying) return;
        EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            Apply();
        };
    }
#endif

    /// <summary>按当前颜色刷新 Fill / Track / Knob；编辑器会写回 PNG 资源。</summary>
    public void Apply()
    {
        if (_applying) return;
        _applying = true;
        try
        {
            ResolveRefs();
            if (trackImage != null)
                trackImage.color = trackColor;

            if (coreImage != null)
            {
                var sp = ObtainSprite();
                if (sp != null)
                {
                    coreImage.sprite = sp;
                    coreImage.type = Image.Type.Simple;
                    coreImage.color = coreTint;
                    coreImage.preserveAspect = false;
                }
            }

            if (knobImage != null)
            {
                if (UiSlices.Has(UiSlices.Knob))
                    knobImage.sprite = UiSlices.Get(UiSlices.Knob);
                knobImage.color = knobTint;
                knobImage.preserveAspect = true;
            }
        }
        finally
        {
            _applying = false;
        }
    }

    Sprite ObtainSprite()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            return BakeSpriteAsset();
#endif
        if (bakedSprite != null)
            return bakedSprite;

        // 运行时兜底：若 Prefab 未带烘焙图，从 Resources 再试一次
        EnsureGradientKey();
        var fromRes = Resources.Load<Sprite>(GenRes + "BarGrad_" + gradientKey);
        if (fromRes != null)
        {
            bakedSprite = fromRes;
            return fromRes;
        }
        return BuildRuntimeSprite();
    }

    void ResolveRefs()
    {
        if (trackImage == null)
            trackImage = GetComponent<Image>();

        if (fillRoot == null)
        {
            var t = transform.Find("Fill");
            if (t != null) fillRoot = t.GetComponent<Image>();
            if (fillRoot == null)
            {
                var fa = transform.Find("Fill Area");
                if (fa != null)
                {
                    var f = fa.Find("Fill");
                    if (f != null) fillRoot = f.GetComponent<Image>();
                }
            }
            if (fillRoot == null)
            {
                var bf = transform.Find("BarFill");
                if (bf != null) fillRoot = bf.GetComponent<Image>();
            }
        }

        if (coreImage == null && fillRoot != null)
        {
            var c = fillRoot.transform.Find("Core");
            if (c != null) coreImage = c.GetComponent<Image>();
        }

        if (knobImage == null)
        {
            var m = transform.Find("Marker");
            if (m == null) m = transform.Find("BarKnob");
            if (m == null)
            {
                var ha = transform.Find("Handle Slide Area");
                if (ha != null) m = ha.Find("Handle");
            }
            if (m != null) knobImage = m.GetComponent<Image>();
        }
    }

    void EnsureGradientKey()
    {
        if (!string.IsNullOrEmpty(gradientKey)) return;
        gradientKey = System.Guid.NewGuid().ToString("N").Substring(0, 10);
    }

#if UNITY_EDITOR
    Sprite BakeSpriteAsset()
    {
        EnsureGradientKey();
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
        if (!AssetDatabase.IsValidFolder(GenDir))
            AssetDatabase.CreateFolder("Assets/Resources/UI", "Generated");

        string assetPath = GenDir + "/BarGrad_" + gradientKey + ".png";
        int w = vertical ? 4 : 128;
        int h = vertical ? 128 : 4;
        var tex = MakeGradientTexture(w, h);
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (ti != null)
        {
            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
            if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }

        bakedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        EditorUtility.SetDirty(this);
        return bakedSprite;
    }
#endif

    Sprite BuildRuntimeSprite()
    {
        ReleaseRuntimeSprite();
        int w = vertical ? 4 : 128;
        int h = vertical ? 128 : 4;
        _runtimeTex = MakeGradientTexture(w, h);
        _runtimeSprite = Sprite.Create(_runtimeTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        _runtimeSprite.name = "UiGlowBarRuntime";
        return _runtimeSprite;
    }

    Texture2D MakeGradientTexture(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.name = "UiGlowBarGradient";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[w * h];
        int alongMax = vertical ? (h - 1) : (w - 1);
        float boostAmt = Mathf.Clamp01(centerBoost);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float along = alongMax <= 0 ? 0f
                : (vertical ? y / (float)alongMax : x / (float)alongMax);
            Color c = Color.Lerp(startColor, endColor, along);
            float across = vertical
                ? Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f
                : Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;
            float boost = 1f + (1f - across) * boostAmt;
            c.r = Mathf.Clamp01(c.r * boost);
            c.g = Mathf.Clamp01(c.g * boost);
            c.b = Mathf.Clamp01(c.b * boost);
            pixels[y * w + x] = new Color32(
                (byte)Mathf.RoundToInt(c.r * 255f),
                (byte)Mathf.RoundToInt(c.g * 255f),
                (byte)Mathf.RoundToInt(c.b * 255f),
                255);
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }

    void ReleaseRuntimeSprite()
    {
        if (_runtimeSprite != null)
        {
            if (Application.isPlaying) Destroy(_runtimeSprite);
            else DestroyImmediate(_runtimeSprite);
            _runtimeSprite = null;
        }
        if (_runtimeTex != null)
        {
            if (Application.isPlaying) Destroy(_runtimeTex);
            else DestroyImmediate(_runtimeTex);
            _runtimeTex = null;
        }
    }

    public static UiGlowBarStyle Ensure(GameObject host, bool verticalBar,
        Image track = null, Image fill = null, Image core = null, Image knob = null)
    {
        if (host == null) return null;
        var style = host.GetComponent<UiGlowBarStyle>();
        if (style == null) style = host.AddComponent<UiGlowBarStyle>();
        style.vertical = verticalBar;
        if (track != null) style.trackImage = track;
        if (fill != null) style.fillRoot = fill;
        if (core != null) style.coreImage = core;
        if (knob != null) style.knobImage = knob;
        style.Apply();
        return style;
    }
}
