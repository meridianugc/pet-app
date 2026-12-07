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

            // Soft warm lamps inside, so rooms feel lived in.
            Vector3[] lamps = { new Vector3(3, 2.2f, 2.5f), new Vector3(9.5f, 2.2f, 2.5f), new Vector3(2.5f, 2.2f, 7f), new Vector3(6.5f, 2.2f, 7f), new Vector3(10, 2.2f, 7f) };
            foreach (var p in lamps)
            {
                var lamp = new GameObject("RoomLight").AddComponent<Light>();
                lamp.transform.SetParent(parent, false);
                lamp.transform.position = p;
                lamp.type = LightType.Point;
                lamp.color = Shapes.Hex("#FFD7A8");
                lamp.range = 5.5f;
                lamp.intensity = 0.9f;
                lamp.shadows = LightShadows.None;
                Lamps.Add(lamp);
            }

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
            volume.sharedProfile = profile;
        }
    }
}
