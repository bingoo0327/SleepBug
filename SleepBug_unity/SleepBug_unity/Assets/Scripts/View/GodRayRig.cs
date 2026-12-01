using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 体积光柱：挂在相机前。
/// 直接克隆 Resources 里的 M_MarineSnow（与你在 Plane 上拖的是同一份），
/// 不改贴图、不改 Radial；常驻柱带呼吸亮度 + 轻晃 + 轻微缩放。
/// </summary>
public class GodRayRig : MonoBehaviour
{
    struct Ray
    {
        public Transform T;
        public Material Mat;
        public float BaseIntensity;
        public bool AlwaysOn;
        public float BaseX;
        public float BaseY;
        public float BaseZ;
        public float ScaleX0;
        public float ScaleY0;
        public float Phase;
        public float DriftAmp;
        public float SwayAmp;
        public float RotX0;
        public float RotZ0;
        public float Speed;
    }

    Ray[] _rays;
    DepthZoneSystem _zones;

    // 相对 M_MarineSnow 默认 Intensity(2.6)；片加大后略提一点亮度
    const float ResidentMul = 0.75f;
    const float MainMul = 1.0f;
    const float SideMul = 0.4f;

    public void Bind(Transform scrollRoot, DepthZoneSystem zones)
    {
        _zones = zones;

        _rays = new Ray[4];
        var cam = Camera.main;
        Transform parent = cam != null ? cam.transform : scrollRoot;

        // 常驻：呼吸 / 轻晃 / 缩放；左右转角收小
        _rays[0] = SpawnRay(parent, "GodRayResident",
            x: 0f, y: 15f, z: 5.0f,
            scaleX: 3f, scaleY: 60f,
            rotX: 6f, rotZ: 0f,
            intensityMul: ResidentMul,
            alwaysOn: true,
            drift: 0.1f, sway: 1.2f, speed: 0.09f);

        _rays[1] = SpawnRay(parent, "GodRayMain",
            x: 0.3f, y: 6.0f, z: 4.6f,
            scaleX: 8.0f, scaleY: 20f,
            rotX: 5f, rotZ: -2f,
            intensityMul: MainMul,
            alwaysOn: false,
            drift: 0.16f, sway: 2.2f, speed: 0.1f);

        _rays[2] = SpawnRay(parent, "GodRaySideL",
            x: -3.4f, y: 5.0f, z: 5.4f,
            scaleX: 4.8f, scaleY: 15f,
            rotX: 8f, rotZ: 6f,
            intensityMul: SideMul,
            alwaysOn: false,
            drift: 0.2f, sway: 2.6f, speed: 0.09f);

        _rays[3] = SpawnRay(parent, "GodRaySideR",
            x: 3.2f, y: 5.1f, z: 5.2f,
            scaleX: 4.5f, scaleY: 14.5f,
            rotX: 7f, rotZ: -5f,
            intensityMul: SideMul * 0.9f,
            alwaysOn: false,
            drift: 0.18f, sway: 2.4f, speed: 0.12f);
    }

    Ray SpawnRay(Transform parent, string name,
        float x, float y, float z,
        float scaleX, float scaleY,
        float rotX, float rotZ,
        float intensityMul,
        bool alwaysOn,
        float drift, float sway, float speed)
    {
        var mat = SleepBugShaders.MarineSnow();
        if (mat == null) return default;

        mat.enableInstancing = false;
        float matIntensity = mat.HasProperty("_Intensity") ? mat.GetFloat("_Intensity") : 2.6f;
        float baseIntensity = matIntensity * intensityMul;
        if (mat.HasProperty("_Intensity"))
            mat.SetFloat("_Intensity", alwaysOn ? baseIntensity : 0f);

        var go = SleepBugPrims.Quad(name, mat);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localRotation = Quaternion.Euler(rotX, 0f, rotZ);
        go.transform.localScale = new Vector3(scaleX, scaleY, 1f);

        var rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.lightProbeUsage = LightProbeUsage.Off;
            rend.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        go.SetActive(alwaysOn);

        return new Ray
        {
            T = go.transform,
            Mat = mat,
            BaseIntensity = baseIntensity,
            AlwaysOn = alwaysOn,
            BaseX = x,
            BaseY = y,
            BaseZ = z,
            ScaleX0 = scaleX,
            ScaleY0 = scaleY,
            Phase = Random.value * Mathf.PI * 2f,
            DriftAmp = drift,
            SwayAmp = sway,
            RotX0 = rotX,
            RotZ0 = rotZ,
            Speed = speed,
        };
    }

    void Update()
    {
        if (_rays == null || _zones == null) return;

        float strength = Mathf.Clamp01(_zones.GodRayStrength);
        bool zoneOn = strength > 0.02f;

        float t = Time.time;
        for (int i = 0; i < _rays.Length; i++)
        {
            var r = _rays[i];
            if (r.T == null || r.Mat == null) continue;

            bool on = r.AlwaysOn || zoneOn;
            r.T.gameObject.SetActive(on);
            if (!on) continue;

            float p = t * r.Speed + r.Phase;

            // 呼吸：常驻柱更明显；深度带柱仍跟 GodRay
            float breath = r.AlwaysOn
                ? 0.72f + 0.28f * Mathf.Sin(t * 0.55f + r.Phase)
                : 0.88f + 0.12f * Mathf.Sin(t * 0.32f + r.Phase);
            float intensity = r.AlwaysOn
                ? r.BaseIntensity * breath
                : r.BaseIntensity * strength * breath;
            if (r.Mat.HasProperty("_Intensity"))
                r.Mat.SetFloat("_Intensity", intensity);

            // 轻晃 + 轻微位移
            float dx = Mathf.Sin(p) * r.DriftAmp;
            float dy = Mathf.Sin(p * 0.7f + 1.1f) * r.DriftAmp * 0.35f;
            float dz = Mathf.Cos(p * 0.55f) * 0.12f;
            r.T.localPosition = new Vector3(r.BaseX + dx, r.BaseY + dy, r.BaseZ + dz);

            float swayZ = Mathf.Sin(p * 0.85f) * r.SwayAmp;
            float swayY = Mathf.Sin(p * 0.4f + 0.6f) * (r.SwayAmp * 0.25f);
            float swayX = Mathf.Sin(p * 0.5f) * (r.AlwaysOn ? 0.6f : 0.8f);
            r.T.localRotation = Quaternion.Euler(r.RotX0 + swayX, swayY, r.RotZ0 + swayZ);

            // 轻微缩放呼吸（宽/高相位错开，更自然）
            float sx = 1f + 0.045f * Mathf.Sin(t * 0.42f + r.Phase);
            float sy = 1f + 0.035f * Mathf.Sin(t * 0.36f + r.Phase + 1.3f);
            if (r.AlwaysOn)
            {
                sx = 1f + 0.07f * Mathf.Sin(t * 0.48f + r.Phase);
                sy = 1f + 0.055f * Mathf.Sin(t * 0.4f + r.Phase + 1.1f);
            }
            r.T.localScale = new Vector3(r.ScaleX0 * sx, r.ScaleY0 * sy, 1f);
        }
    }

    void OnDestroy()
    {
        if (_rays == null) return;
        for (int i = 0; i < _rays.Length; i++)
        {
            if (_rays[i].Mat != null)
                Destroy(_rays[i].Mat);
        }
    }
}
