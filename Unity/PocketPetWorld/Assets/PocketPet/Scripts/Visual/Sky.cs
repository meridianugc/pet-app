using UnityEngine;

namespace PocketPet
{
    /// The sky and the light that comes from it: where the sun and moon are, what color everything
    /// is at this hour, how cloudy today is, and the reflection of all that in paint and glass.
    public static class Sky
    {
        struct Mood { public Color Zenith, Horizon, Ground, Sun, CloudLit, CloudShade, Up, Side, Down; public float Bright; }

        static readonly Mood Noon = new Mood
        {
            Zenith = C("#2C66B8"), Horizon = C("#B9CFE2"), Ground = C("#7C766C"), Sun = C("#FFF1DC"), CloudLit = C("#FDFDFB"), CloudShade = C("#A9B8CA"),
            Up = new Color(0.40f, 0.52f, 0.70f), Side = new Color(0.40f, 0.41f, 0.42f), Down = new Color(0.22f, 0.20f, 0.17f), Bright = 2.35f
        };
        static readonly Mood Gold = new Mood
        {
            Zenith = C("#4A6FA8"), Horizon = C("#E9C6A2"), Ground = C("#6E5C4C"), Sun = C("#FFB265"), CloudLit = C("#FFD9B0"), CloudShade = C("#8F8AA0"),
            Up = new Color(0.34f, 0.40f, 0.55f), Side = new Color(0.44f, 0.36f, 0.31f), Down = new Color(0.20f, 0.16f, 0.12f), Bright = 2.2f
        };
        static readonly Mood Dark = new Mood
        {
            Zenith = C("#070B18"), Horizon = C("#1B2338"), Ground = C("#0C0D12"), Sun = C("#9DB2E8"), CloudLit = C("#2C3550"), CloudShade = C("#121728"),
            Up = new Color(0.045f, 0.06f, 0.115f), Side = new Color(0.055f, 0.055f, 0.085f), Down = new Color(0.03f, 0.028f, 0.035f), Bright = 0.22f
        };

        static Color C(string hex) => Shapes.Hex(hex);

        static Material mat;
        static ReflectionProbe probe;
        static float probeClock, drift;

        static readonly int Zenith = Shader.PropertyToID("_Zenith"), Horizon = Shader.PropertyToID("_Horizon"), Ground = Shader.PropertyToID("_Ground"),
            SunColor = Shader.PropertyToID("_SunColor"), Glow = Shader.PropertyToID("_Glow"), Lit = Shader.PropertyToID("_CloudLit"), Shade = Shader.PropertyToID("_CloudShade"),
            City = Shader.PropertyToID("_City"), Cover = Shader.PropertyToID("_Cover"), Night = Shader.PropertyToID("_Night"), SunDir = Shader.PropertyToID("_SunDir"),
            MoonDir = Shader.PropertyToID("_MoonDir"), Drift = Shader.PropertyToID("_Drift");

        /// 0 to 1: how much town light hangs in the haze at night (none out in the wild).
        public static float CityGlow = 1;

        public static void Build(Transform parent, Camera cam)
        {
            var template = Resources.Load<Material>("PocketPet/Sky");
            if (template == null) return;
            mat = new Material(template);
            mat.SetTexture("_Clouds", Surf.Map("sky_l"));
            RenderSettings.skybox = mat;
            cam.clearFlags = CameraClearFlags.Skybox;
            // One big reflection of the sky for everything shiny, redrawn as the light changes.
            probe = new GameObject("Sky reflection").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(parent, false);
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0;
            probe.resolution = 128;
            probe.hdr = true;
            probe.size = Vector3.one * 60000;
            probeClock = 0;
        }

        static Mood Mix(Mood a, Mood b, float t) => new Mood
        {
            Zenith = Color.Lerp(a.Zenith, b.Zenith, t), Horizon = Color.Lerp(a.Horizon, b.Horizon, t), Ground = Color.Lerp(a.Ground, b.Ground, t), Sun = Color.Lerp(a.Sun, b.Sun, t),
            CloudLit = Color.Lerp(a.CloudLit, b.CloudLit, t), CloudShade = Color.Lerp(a.CloudShade, b.CloudShade, t),
            Up = Color.Lerp(a.Up, b.Up, t), Side = Color.Lerp(a.Side, b.Side, t), Down = Color.Lerp(a.Down, b.Down, t), Bright = Mathf.Lerp(a.Bright, b.Bright, t)
        };

        /// How cloudy a day is, 0 to 1. Every day is its own, the same each time you ask.
        public static float CloudsOn(int day)
        {
            float r = Mathf.Repeat(Mathf.Sin(day * 12.9898f + 4.1f) * 43758.5453f, 1);
            return 0.22f + r * r * 0.62f;
        }

        /// Sets the sun, sky, fog and fill light for this hour. inside softens what the sky does to a room.
        public static void Tick(float hour, int dayNumber, Light sun, bool inside)
        {
            float day = Mathf.Clamp01(Mathf.InverseLerp(5.5f, 7.2f, hour)) * Mathf.Clamp01(Mathf.InverseLerp(20.4f, 18.8f, hour));
            float along = Mathf.Clamp01((hour - 6) / 14f);
            float height = Mathf.Lerp(-5, 60, Mathf.Sin(along * Mathf.PI));
            float golden = Mathf.Clamp01(1 - Mathf.InverseLerp(6, 30, height));
            var m = Mix(Dark, Mix(Noon, Gold, golden), day);
            float cover = Mathf.Lerp(CloudsOn(dayNumber), CloudsOn(dayNumber + 1), hour / 24f);
            float grey = Mathf.InverseLerp(0.55f, 0.85f, cover);

            var toSun = Quaternion.Euler(height, Mathf.Lerp(110, 260, along), 0) * Vector3.back;
            var toMoon = Quaternion.Euler(38, Mathf.Lerp(150, 230, Mathf.Repeat(hour + 5, 24) / 11f), 0) * Vector3.back;
            bool night = day < 0.02f;
            if (sun != null)
            {
                var from = night ? toMoon : toSun;
                if (!night && from.y < 0.06f) { from.y = 0.06f; from.Normalize(); }
                sun.transform.rotation = Quaternion.LookRotation(-from);
                sun.color = m.Sun;
                sun.intensity = m.Bright * (night ? 1 : Mathf.Lerp(0.12f, 1, day)) * (1 - 0.35f * grey);
                sun.shadowStrength = Mathf.Lerp(night ? 0.75f : 0.92f, 0.6f, grey) - (inside ? 0.12f : 0);
            }
            RenderSettings.ambientSkyColor = Lin(m.Up);
            RenderSettings.ambientEquatorColor = Lin(m.Side);
            RenderSettings.ambientGroundColor = Lin(m.Down);
            var haze = Color.Lerp(m.Horizon, m.CloudShade, grey * 0.4f);
            RenderSettings.fogColor = haze;
            if (mat == null) return;
            drift += Time.deltaTime * 0.0016f;
            mat.SetColor(Zenith, Color.Lerp(m.Zenith, m.CloudShade, grey * 0.45f));
            mat.SetColor(Horizon, haze);
            mat.SetColor(Ground, m.Ground);
            mat.SetColor(SunColor, m.Sun * (1 - grey * 0.5f));
            var glow = C("#FF7A33"); glow.a = golden * day * (1 - grey * 0.6f);
            mat.SetColor(Glow, glow);
            mat.SetColor(Lit, m.CloudLit); mat.SetColor(Shade, m.CloudShade);
            mat.SetColor(City, C("#8A5A34") * (0.55f * CityGlow * (1 - day)));
            mat.SetFloat(Cover, cover);
            mat.SetFloat(Night, 1 - day);
            mat.SetVector(SunDir, toSun); mat.SetVector(MoonDir, toMoon);
            mat.SetVector(Drift, new Vector4(drift + dayNumber * 0.37f, drift * 0.35f, 0, 0));
            if (probe != null)
            {
                probe.intensity = inside ? 0.45f : 1;
                if ((probeClock -= Time.unscaledDeltaTime) <= 0) { probeClock = 5; probe.RenderProbe(); }
            }
        }

        /// The fill colors above are written as light amounts; RenderSettings wants screen colors.
        static Color Lin(Color c) => c.gamma;
    }
}
