using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PocketPet
{
    /// Golden-afternoon lighting: a warm sun with soft shadows, a cool sky fill,
    /// warm lamps in each room, and gentle color grading so the house glows.
    public static class Lighting
    {
        public static Light Sun { get; private set; }
        public static ColorAdjustments Grade { get; private set; }
        public static readonly System.Collections.Generic.List<Light> Lamps = new System.Collections.Generic.List<Light>();

        public static void Build(Transform parent, Camera cam)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48, 205, 0);
            sun.color = Shapes.Hex("#FFE2BD");
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.3f;
            Sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Shapes.Hex("#C9DDF2");
            RenderSettings.ambientEquatorColor = Shapes.Hex("#E9D9CC");
            RenderSettings.ambientGroundColor = Shapes.Hex("#8A7A66");
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Shapes.Hex("#CFE6F2");
            RenderSettings.fogStartDistance = 28;
            RenderSettings.fogEndDistance = 70;

            var data = cam.gameObject.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            var volumeGo = new GameObject("PostFX");
            volumeGo.transform.SetParent(parent, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var grade = profile.Add<ColorAdjustments>(true);
            Grade = grade;
            grade.postExposure.Override(0.25f);
            grade.contrast.Override(12f);
            grade.saturation.Override(14f);
            var white = profile.Add<WhiteBalance>(true);
            white.temperature.Override(8f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.6f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.45f);
            Vig = vignette;
            Chroma = profile.Add<ChromaticAberration>(true);
            Chroma.intensity.Override(0f);
            Lens = profile.Add<LensDistortion>(true);
            Lens.intensity.Override(0f);
            Lens.active = false;
            Dof = profile.Add<DepthOfField>(true);
            Dof.mode.Override(DepthOfFieldMode.Gaussian);
            Dof.gaussianStart.Override(4f);
            Dof.gaussianEnd.Override(60f);
            Dof.gaussianMaxRadius.Override(1f);
            Dof.active = false;
            grade.hueShift.Override(0f);
            volume.sharedProfile = profile;
        }

        static Vignette Vig;
        static ChromaticAberration Chroma;
        static LensDistortion Lens;
        static DepthOfField Dof;
        static float woozyShown = -1;

        /// Tipsy look, 0..1: colors smear at the edges, the lens breathes, far things blur, the edges darken.
        public static void SetWoozy(float w)
        {
            if (Vig == null) return;
            if (w < 0.001f && woozyShown == 0) return;
            woozyShown = w < 0.001f ? 0 : w;
            float t = Time.time;
            Chroma.intensity.value = Mathf.Clamp01(w * 0.95f);
            Lens.active = w > 0.001f;
            Lens.intensity.value = (Mathf.Sin(t * 0.9f) * 0.6f + 0.25f) * 0.32f * w;
            Lens.scale.value = 1f - 0.04f * w;
            Dof.active = w > 0.15f;
            Dof.gaussianStart.value = Mathf.Lerp(12f, 1.5f, w);
            Dof.gaussianEnd.value = Mathf.Lerp(60f, 9f, w);
            Dof.gaussianMaxRadius.value = Mathf.Lerp(0.6f, 1.5f, w);
            Vig.intensity.value = 0.18f + 0.28f * w + Mathf.Sin(t * 1.2f) * 0.05f * w;
            if (Grade != null) Grade.hueShift.value = Mathf.Sin(t * 0.45f) * 9f * w;
        }
    }
}
