using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PocketPet
{
    /// The sun with its shadows, how far they reach, and the camera's finish (exposure, contrast,
    /// glow). The colors of each hour come from Sky.
    public static class Lighting
    {
        public static Light Sun { get; private set; }
        public static ColorAdjustments Grade { get; private set; }
        static ChannelMixer Mix;

        /// One brightness for everything, shown in green. Draining the color comes last in the picture's treatment, so a green filter
        /// before it does nothing: the three colors are mixed into one here instead.
        public static void Phosphor(bool on)
        {
            var phosphor = Mix; if (phosphor == null) return;
            void Row(ClampedFloatParameter r, ClampedFloatParameter g, ClampedFloatParameter b, float k, int own) { if (on) { r.Override(30 * k); g.Override(59 * k); b.Override(11 * k); } else { r.Override(own == 0 ? 100 : 0); g.Override(own == 1 ? 100 : 0); b.Override(own == 2 ? 100 : 0); } }
            Row(phosphor.redOutRedIn, phosphor.redOutGreenIn, phosphor.redOutBlueIn, 0.34f, 0); Row(phosphor.greenOutRedIn, phosphor.greenOutGreenIn, phosphor.greenOutBlueIn, 1, 1); Row(phosphor.blueOutRedIn, phosphor.blueOutGreenIn, phosphor.blueOutBlueIn, 0.38f, 2);
        }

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
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.5f;
            sun.layerShadowCullDistances = Reach.Shadows;
            Sun = sun;
            FastShade(true);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = Reach.FogNear;
            RenderSettings.fogEndDistance = Reach.FogFar;
            Sky.Build(parent, cam);

            var data = cam.gameObject.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.stopNaN = true;
            // Edges smoothed four times over need no second pass: tour "heat" shows the same picture without it, and eyes and
            // leaves a little sharper. Where they're smoothed less (a 6 GB iPhone), this tidies what that leaves.
            bool four = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe && pipe.msaaSampleCount >= 4 && !PerfLog.OlderPhone;
            data.antialiasing = four ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.Medium;
            view = data;
            OnePass.Build(cam); FarInTurn = true;

            var volumeGo = new GameObject("PostFX");
            volumeGo.transform.SetParent(parent, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var grade = profile.Add<ColorAdjustments>(true);
            Grade = grade; Mix = profile.Add<ChannelMixer>(false);
            grade.postExposure.Override(0.25f);
            grade.contrast.Override(4f);
            grade.saturation.Override(6f);
            var white = profile.Add<WhiteBalance>(true);
            white.temperature.Override(3f);
            var bloom = glow = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.28f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.6f);
            bloom.clamp.Override(6f);   // a lamp mirrored in glass is a glint, not a flare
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

        /// A camera that only measures (GunProbe): no shadows, no finish, nothing extra.
        public static void Plain(Camera cam)
        {
            var data = cam.gameObject.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderShadows = false; data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None; data.stopNaN = false;
            data.requiresDepthTexture = false; data.requiresColorTexture = false;
        }

        /// Corner shading from four looks around each point instead of eight, and shadow edges softened with four looks at
        /// the shadow map instead of nine: the two dearest parts of the picture on the phone (380's CHIP TEST: 11 and 8 ms
        /// of 25). Half-size corner shading would be cheaper still, but it speckles hair with dark dots and a plainer blur
        /// blotches sleeves and necks (tour "closeshade"). Off is how it was drawn up to 380.
        public static void FastShade(bool on)
        {
            if (!Sun.TryGetComponent<UniversalAdditionalLightData>(out var data)) data = Sun.gameObject.AddComponent<UniversalAdditionalLightData>();
            data.softShadowQuality = on ? SoftShadowQuality.Low : SoftShadowQuality.Medium;
            Corners("Samples", on ? 2 : 1);
        }

        /// Ways of drawing both, for the test tour "closeshade" to lay side by side.
        public static readonly string[] Ways = { "as-in-380", "light-shadows", "half-corners", "both", "four-looks", "four-looks-plain-blur", "half-twelve-looks" };
        public static void ShadeAs(int way)
        {
            FastShade(false);
            if (way == 1 || way >= 3) Sun.GetComponent<UniversalAdditionalLightData>().softShadowQuality = SoftShadowQuality.Low;
            Corners("Downsample", way == 2 || way == 3 || way == 6);
            Corners("Samples", way == 4 || way == 5 ? 2 : way == 6 ? 0 : 1);
            Corners("BlurQuality", way == 5 ? 1 : 0);
        }

        /// The corner shading's own settings aren't open to code, so they're reached by name. Returns what it was.
        static object Corners(string name, object to)
        {
            object was = null;
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)) return null;
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            foreach (var renderer in asset.rendererDataList)
                foreach (var f in renderer.rendererFeatures)
                {
                    if (!(f is ScreenSpaceAmbientOcclusion)) continue;
                    var settings = f.GetType().GetField("m_Settings", Any)?.GetValue(f); var field = settings?.GetType().GetField(name, Any);
                    if (field == null) { Debug.LogWarning("[PocketPet] Corner shading has no " + name); continue; }
                    was = field.GetValue(settings);
                    field.SetValue(settings, field.FieldType.IsEnum ? System.Enum.ToObject(field.FieldType, System.Convert.ToInt32(to)) : to);
                }
            return was;
        }

        static float shadowNow = -1; static int tierNow = -1, shadowDots = -1;

        /// How far shadows reach (short and sharp in a room, down the whole street outside), and
        /// the lighter settings a slower phone gets.
        public static void SetReach(float meters, int tier)
        {
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return;
            if (tier >= 1) meters = Mathf.Min(meters, 60);
            if (Mathf.Abs(meters - shadowNow) > 1) { shadowNow = meters; asset.shadowDistance = meters; }
            // In a room shadows only reach 24 m, so a quarter of the dots is still finer than the street gets (tour "heat").
            // In a war zone the light picture holds the street's shadows and only people and trucks throw live ones, close by.
            int dots = tier == 0 && meters > 30 && !WarLight.On ? (scaleNow > 0 && scaleNow < 0.66f ? SmallDots : 4096) : 2048;
            if (WarLight.On && slicesFor != -2) { asset.shadowCascadeCount = slicesNow = 2; asset.cascade2Split = 0.22f; slicesFor = -2; }   // SliceFor takes over again at home
            if (dots != shadowDots) { shadowDots = dots; asset.mainLightShadowmapResolution = dots; }
            if (tier == tierNow) return;
            tierNow = tier;
            if (PerfLog.OlderPhone && asset.msaaSampleCount > 2) asset.msaaSampleCount = 2;
        }

        /// The shadow map outside once a hot phone draws the picture at 65%: as many shadow dots for each picture dot as at 87%, and nearly
        /// half the work (the map's dots took 4.6 to 6 of 30 ms while driving, TestFlight 486). Tour "smallshadows".
        public static int SmallDots = 3072;

        static readonly int farInTurn = Shader.PropertyToID("_FarShadowsInTurn"), farKept = Shader.PropertyToID("_FarShadowsKept");
        /// The two far slices of the sun's shadows drawn every other picture, by turns (Tools/urp/farshadows.py puts that into the pipeline at the build).
        public static bool FarInTurn { get => Shader.GetGlobalFloat(farInTurn) > 0.5f; set => Shader.SetGlobalFloat(farInTurn, value ? 1 : 0); }
        /// In how many pictures so far one of them was kept: stays at nothing in a build without that change.
        public static float FarKept => Shader.GetGlobalFloat(farKept);

        static int slicesNow = 4; static float slicesFor = -1;

        /// Shadows are drawn in slices, near ones finer. Up in the air there's nothing in the middle ones but empty sky,
        /// and every tall building is still drawn into each of them. room: how far off the nearest thing is, the plane or
        /// the suit itself aside, and own: how far off that reaches. The slice that's near and the one that's far stay exactly as fine as they were.
        public static void SliceFor(float room, float own)
        {
            if (WarLight.On) return; int n = room > 86 ? 2 : room > 36 ? 3 : 4; if (n == slicesNow && (n == 4 || Mathf.Abs(shadowNow - slicesFor) < 1)) return;
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset) || shadowNow < 1) return;
            slicesNow = n; slicesFor = shadowNow; float near = Mathf.Clamp(own / shadowNow, 0.07f, 0.4f);
            if (n == 2) asset.cascade2Split = near; else if (n == 3) asset.cascade3Split = new Vector2(near, 0.48f);
            asset.shadowCascadeCount = n;
        }

        /// How much of the screen's own dots the game is drawn at, look by look. FSR brings it back up to the screen's
        /// dots with the edges kept sharp; words and buttons are always drawn at full size. It starts light: 0.9 had the phone
        /// hot within a minute, and a hot phone ends up at the bottom of this list with half the frames (tours "sharp", "heat").
        public static readonly float[] Scales = { 0.75f, 0.7f, 0.65f };
        static float scaleNow = -1;

        public static void Sharp(int tier) => DrawAt(Scales[Mathf.Clamp(tier, 0, 2)]);

        public static void DrawAt(float scale)
        {
            if (scale == scaleNow || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)) return;
            scaleNow = scale; asset.renderScale = scale;
            // Parts are left out once they're under four tenths of a dot (MeshThin). At 65% the dots themselves are half as big again,
            // and driving on a warm phone nearly half the chip's work was corners (TestFlight 460).
            QualitySettings.meshLodThreshold = 1 / Mathf.Clamp(scale, 0.5f, 1);
            asset.upscalingFilter = scale < 1 ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
        }

        // ---------- What each part costs (ChipTest) ----------

        static UniversalAdditionalCameraData view;
        static Bloom glow;
        static Action undo;

        public static readonly string[] Trials =
        {
            "no corner shading", "no shadows", "picture 100%", "picture 70%", "picture 50%", "nothing past 60 m", "nothing past 300 m",
            "every triangle", "world drawn in pieces", "no glow", "nothing but the sky", "only things over 11 m", "nobody", "nothing past 1200 m",
        };

        /// Switches one thing for a measurement; -1 puts everything back.
        public static void Trial(int which)
        {
            undo?.Invoke(); undo = null;
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (which < 0 || asset == null || view == null) return;
            switch (which)
            {
                case 0: OnePass.Corners = false; undo = () => OnePass.Corners = true; break;
                case 1: { var was = Sun.shadows; Sun.shadows = LightShadows.None; undo = () => Sun.shadows = was; break; }
                case 2: case 3: case 4: { float was = asset.renderScale; asset.renderScale = which == 2 ? 1 : which == 3 ? 0.7f : 0.5f; undo = () => asset.renderScale = was; break; }
                case 5: case 6: case 13: { var cam = view.GetComponent<Camera>(); float was = cam.farClipPlane; cam.farClipPlane = which == 5 ? 60 : which == 6 ? 300 : 1200; undo = () => cam.farClipPlane = was; break; }
                case 7: { float was = QualitySettings.meshLodThreshold; QualitySettings.meshLodThreshold = 0.0001f; undo = () => QualitySettings.meshLodThreshold = was; break; }
                case 8: { var was = OnePass.Now; OnePass.Now = OnePass.Way.Apart; undo = () => OnePass.Now = was; break; }
                case 9: { bool was = glow.active; glow.active = false; undo = () => glow.active = was; break; }
                case 10: case 11: { var cam = view.GetComponent<Camera>(); int was = cam.cullingMask; cam.cullingMask = which == 10 ? 0 : was & ~Reach.SmallLayers; undo = () => cam.cullingMask = was; break; }
                case 12: { var off = new System.Collections.Generic.List<Renderer>(); foreach (var a in Avatar.Live) if (a != null) foreach (var r in a.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; off.Add(r); } undo = () => { foreach (var r in off) if (r != null) r.enabled = true; }; break; }
            }
        }

        static Vignette Vig;
        static ChromaticAberration Chroma;
        static LensDistortion Lens;
        static DepthOfField Dof;
        static float woozyShown = -1;

        static float highShown, highSat; static bool highOn;
        /// High, 0..1, on top of whatever SetWoozy did: colors turn rich and drift, lights bloom, the edges go soft and close in.
        public static void SetHigh(float h)
        {
            if (Vig == null || h < 0.001f && !highOn) return;
            if (!highOn) { highOn = true; highSat = Grade != null ? Grade.saturation.value : 6; }
            float w = Mathf.Max(0, woozyShown), t = Time.time; highOn = h >= 0.001f; highShown = highOn ? h : 0; h = highShown;
            if (Grade != null) { Grade.saturation.value = highSat + 34 * h; Grade.hueShift.value = Mathf.Sin(t * 0.45f) * 9f * w + Mathf.Sin(t * 0.24f) * 6f * h; }
            glow.intensity.value = 0.28f + 0.75f * h; glow.threshold.value = 1.15f - 0.30f * h; glow.scatter.value = 0.6f + 0.15f * h;
            Vig.intensity.value = Mathf.Max(Vig.intensity.value, 0.18f + 0.17f * h + Mathf.Sin(t * 0.5f) * 0.03f * h); Chroma.intensity.value = Mathf.Max(w * 0.95f, 0.38f * h);
            if (w < 0.02f)
            {
                Lens.active = h > 0.001f; Lens.intensity.value = Mathf.Sin(t * 0.42f) * 0.13f * h - 0.04f * h; Lens.scale.value = 1f - 0.02f * h;
                Dof.active = h > 0.2f; Dof.gaussianStart.value = Mathf.Lerp(20f, 4.5f, h); Dof.gaussianEnd.value = Mathf.Lerp(90f, 26f, h); Dof.gaussianMaxRadius.value = Mathf.Lerp(0.5f, 1.1f, h);
            }
        }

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
