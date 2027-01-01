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
            Up = new Color(0.58f, 0.70f, 0.88f), Side = new Color(0.60f, 0.61f, 0.63f), Down = new Color(0.36f, 0.33f, 0.29f), Bright = 2.35f
        };
        static readonly Mood Gold = new Mood
        {
            Zenith = C("#4A6FA8"), Horizon = C("#E9C6A2"), Ground = C("#6E5C4C"), Sun = C("#FFB265"), CloudLit = C("#FFD9B0"), CloudShade = C("#8F8AA0"),
            Up = new Color(0.48f, 0.53f, 0.68f), Side = new Color(0.60f, 0.50f, 0.44f), Down = new Color(0.31f, 0.25f, 0.20f), Bright = 2.2f
        };
        static readonly Mood Dark = new Mood
        {
            Zenith = C("#070B18"), Horizon = C("#1B2338"), Ground = C("#0C0D12"), Sun = C("#9DB2E8"), CloudLit = C("#2C3550"), CloudShade = C("#121728"),
            Up = new Color(0.10f, 0.125f, 0.20f), Side = new Color(0.125f, 0.12f, 0.155f), Down = new Color(0.075f, 0.068f, 0.075f), Bright = 0.42f
        };

        static Color C(string hex) => Shapes.Hex(hex);

        static Material mat;
        static float drift;

        static readonly int Zenith = Shader.PropertyToID("_Zenith"), Horizon = Shader.PropertyToID("_Horizon"), Ground = Shader.PropertyToID("_Ground"),
            SunColor = Shader.PropertyToID("_SunColor"), Glow = Shader.PropertyToID("_Glow"), Lit = Shader.PropertyToID("_CloudLit"), Shade = Shader.PropertyToID("_CloudShade"),
            City = Shader.PropertyToID("_City"), Cover = Shader.PropertyToID("_Cover"), Night = Shader.PropertyToID("_Night"), SunDir = Shader.PropertyToID("_SunDir"),
            MoonDir = Shader.PropertyToID("_MoonDir"), Drift = Shader.PropertyToID("_Drift"), DipId = Shader.PropertyToID("_Dip");
        /// The color of the air low down, and how light the day is (0 night, 1 day).
        public static Color Haze { get; private set; }
        public static float Day { get; private set; }
        /// Up in a plane: how far under the horizon the land disappears in the haze (0 on the ground).
        public static float Dip;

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
            // The sky as everything shiny sees it, painted here again as the light changes.
            mirror = new Cubemap(MirrorSize, TextureFormat.RGBAHalf, true) { name = "Sky mirror", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = mirror;
            Shader.SetGlobalTexture("_SkyMirror", mirror);
            mirrorFace = -1; mirrorHour = -100;
        }

        // ---------- What shiny things mirror ----------

        const int MirrorSize = 64;
        static Cubemap mirror;
        static readonly Color[][] faces = new Color[6][];
        static int mirrorFace = -1;
        static float mirrorHour = -100, mirrorCover;
        static Color mZenith, mHorizon, mGround, mSun, mGlow, mLit, mShade, mCity;
        static Vector3 mSunDir;
        static float mCover, mNight;

        static Vector3 MirrorDir(int face, float u, float v)
        {
            switch (face)
            {
                case 0: return new Vector3(1, -v, -u);
                case 1: return new Vector3(-1, -v, u);
                case 2: return new Vector3(u, 1, v);
                case 3: return new Vector3(u, -1, -v);
                case 4: return new Vector3(u, -v, 1);
                default: return new Vector3(-u, -v, -1);
            }
        }

        static float Puff(float x, float y) => Mathf.PerlinNoise(x, y) * 0.62f + Mathf.PerlinNoise(x * 2.7f + 9, y * 2.7f + 5) * 0.38f;

        static Color MirrorColor(Vector3 d)
        {
            d.Normalize();
            float up = Mathf.Max(0, d.y), toSun = Mathf.Max(0, Vector3.Dot(d, mSunDir));
            var col = Color.Lerp(mHorizon, mZenith, 1 - Mathf.Pow(1 - up, 2.6f));
            float side = Vector3.Dot(d, mSunDir) * 0.5f + 0.5f; side *= side * side;
            float low = Mathf.Pow(2, -up * 7);
            col += mGlow * (mGlow.a * side * low);
            float s2 = toSun * toSun, s8 = s2 * s2 * s2 * s2, s64 = s8 * s8; s64 *= s64; s64 *= s64;
            col += mSun * ((s8 * 0.2f + s64 * 1.5f) * (1 - mNight));
            col += mCity * (low * mNight);
            if (d.y > 0.02f)
            {
                float k = 1 / (d.y + 0.16f), n = Puff(d.x * k * 1.4f + 40, d.z * k * 1.4f + 40), edge = 0.66f - mCover * 0.4f;
                float thick = Mathf.SmoothStep(0, 1, (n - edge) / 0.2f) * Mathf.Clamp01(d.y / 0.16f);
                col = Color.Lerp(col, Color.Lerp(mShade, mLit, 0.65f), thick * 0.9f);
            }
            else if (d.y < 0) col = Color.Lerp(mHorizon, mGround, Mathf.Clamp01(-d.y * 7));
            col.a = 1;
            return col;
        }

        /// One side of the mirror a frame, then the blurred sizes rough surfaces use.
        static void TickMirror(float hour)
        {
            if (mirror == null) return;
            bool first = mirrorHour < -50;
            if (mirrorFace < 0)
            {
                if (!first && Mathf.Abs(hour - mirrorHour) < 0.12f && Mathf.Abs(mCover - mirrorCover) < 0.06f) return;
                mirrorHour = hour; mirrorCover = mCover; mirrorFace = 0;
            }
            do
            {
                var c = faces[mirrorFace] ?? (faces[mirrorFace] = new Color[MirrorSize * MirrorSize]);
                for (int y = 0; y < MirrorSize; y++)
                    for (int x = 0; x < MirrorSize; x++)
                        c[y * MirrorSize + x] = MirrorColor(MirrorDir(mirrorFace, (x + 0.5f) * 2 / MirrorSize - 1, (y + 0.5f) * 2 / MirrorSize - 1));
                mirrorFace++;
            }
            while (first && mirrorFace < 6);
            if (mirrorFace < 6) return;
            mirrorFace = -1;
            for (int f = 0; f < 6; f++)
            {
                var c = faces[f]; int size = MirrorSize;
                mirror.SetPixels(c, (CubemapFace)f, 0);
                for (int mip = 1; mip < mirror.mipmapCount; mip++)
                {
                    int half = size / 2; var small = new Color[half * half];
                    for (int y = 0; y < half; y++)
                        for (int x = 0; x < half; x++)
                            small[y * half + x] = (c[y * 2 * size + x * 2] + c[y * 2 * size + x * 2 + 1] + c[(y * 2 + 1) * size + x * 2] + c[(y * 2 + 1) * size + x * 2 + 1]) * 0.25f;
                    mirror.SetPixels(small, (CubemapFace)f, mip);
                    c = small; size = half;
                }
            }
            mirror.Apply(false);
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
            float clock = hour; hour = Season.Sun(hour);    // the sun goes by the time of year, the weather by the clock
            float day = Mathf.Clamp01(Mathf.InverseLerp(5.5f, 7.2f, hour)) * Mathf.Clamp01(Mathf.InverseLerp(20.4f, 18.8f, hour));
            float along = Mathf.Clamp01((hour - 6) / 14f);
            float height = Mathf.Lerp(-5, Season.Noon, Mathf.Sin(along * Mathf.PI));
            float golden = Mathf.Clamp01(1 - Mathf.InverseLerp(6, 30, height));
            var m = Mix(Dark, Mix(Noon, Gold, golden), day);
            float cover = Mathf.Lerp(CloudsOn(dayNumber), CloudsOn(dayNumber + 1), clock / 24f);
            // A shower brings its own low, dark clouds.
            float front = Weather.Front(dayNumber, clock);
            cover = Mathf.Lerp(cover, 0.98f, Mathf.Clamp01(front * 2.5f));
            float grey = Mathf.Max(Mathf.InverseLerp(0.55f, 0.85f, cover), Mathf.Clamp01(front * 2.5f));
            float gloom = Mathf.Clamp01(front * 1.4f);

            var toSun = Quaternion.Euler(height, Mathf.Lerp(110, 260, along), 0) * Vector3.back;
            var toMoon = Quaternion.Euler(38, Mathf.Lerp(150, 230, Mathf.Repeat(hour + 5, 24) / 11f), 0) * Vector3.back;
            bool night = day < 0.02f;
            if (sun != null)
            {
                var from = night ? toMoon : toSun;
                if (!night && from.y < 0.06f) { from.y = 0.06f; from.Normalize(); }
                sun.transform.rotation = Quaternion.LookRotation(-from);
                sun.color = m.Sun;
                sun.intensity = m.Bright * (night ? 1 : Mathf.Lerp(0.12f, 1, day)) * (1 - 0.35f * grey) * (1 - 0.62f * gloom);
                sun.shadowStrength = Mathf.Lerp(Mathf.Lerp(night ? 0.75f : 0.92f, 0.6f, grey), 0.3f, gloom) - (inside ? 0.12f : 0);
            }
            // Under thick clouds the light comes evenly from all over, a little blue.
            var flat = new Color(0.50f, 0.55f, 0.61f) * Mathf.Lerp(0.16f, 0.74f, day);
            RenderSettings.ambientSkyColor = Lin(Color.Lerp(m.Up, flat, gloom * 0.8f));
            RenderSettings.ambientEquatorColor = Lin(Color.Lerp(m.Side, flat * 0.92f, gloom * 0.8f));
            RenderSettings.ambientGroundColor = Lin(m.Down);
            m.CloudLit = Color.Lerp(m.CloudLit, m.CloudShade * 0.92f, gloom * 0.75f); m.CloudShade = Color.Lerp(m.CloudShade, m.CloudShade * 0.72f, gloom);
            var haze = Color.Lerp(m.Horizon, m.CloudShade, Mathf.Max(grey * 0.4f, gloom * 0.85f));
            // Fog and thick snow are as bright as the day behind them, and take the whole sky with them.
            float veil = PocketPet.Num.Max(Weather.Mist, Weather.Whiteout, Weather.Snow * 0.45f);
            haze = Color.Lerp(haze, Color.Lerp(C("#20252F"), C("#C4CBD3"), day), veil * 0.85f);
            RenderSettings.fogColor = haze; Haze = haze; Day = day;
            if (mat == null) return;
            drift += Time.deltaTime * 0.0016f;
            mat.SetColor(Zenith, Color.Lerp(Color.Lerp(m.Zenith, m.CloudShade, Mathf.Max(grey * 0.45f, gloom * 0.9f)), haze, veil * 0.9f));
            mat.SetColor(Horizon, haze);
            mat.SetColor(Ground, m.Ground);
            mat.SetColor(SunColor, m.Sun * (1 - grey * 0.5f));
            var glow = C("#FF7A33"); glow.a = golden * day * (1 - grey * 0.6f);
            mat.SetColor(Glow, glow);
            mat.SetColor(Lit, m.CloudLit); mat.SetColor(Shade, m.CloudShade);
            mat.SetColor(City, C("#8A5A34") * (0.55f * CityGlow * (1 - day)));
            mat.SetFloat(Cover, cover * (1 - veil * 0.7f));
            mat.SetFloat(Night, 1 - day); mat.SetFloat(DipId, Dip);
            mat.SetVector(SunDir, toSun); mat.SetVector(MoonDir, toMoon);
            mat.SetVector(Drift, new Vector4(drift + dayNumber * 0.37f, drift * 0.35f, 0, 0));
            // A war zone fills the mirror itself, and home gets its own back afterwards.
            if (WarLight.On) return;
            if (warMirror) { warMirror = false; mirrorFace = -1; mirrorHour = -40; }
            RenderSettings.reflectionIntensity = inside ? 0.45f : 1;
            if (mirrorFace < 0)
            {
                mZenith = Color.Lerp(m.Zenith, m.CloudShade, Mathf.Max(grey * 0.45f, gloom * 0.9f)).linear; mHorizon = haze.linear; mGround = m.Ground.linear;
                mSun = m.Sun.linear; mGlow = C("#FF7A33").linear; mGlow.a = glow.a; mLit = m.CloudLit.linear; mShade = m.CloudShade.linear;
                mCity = (C("#8A5A34") * (0.55f * CityGlow * (1 - day))).linear; mSunDir = toSun; mCover = cover; mNight = 1 - day;
            }
            TickMirror(hour);
        }

        /// A war zone keeps its own hour (WarLight): a low sun in a sky full of dust.
        public static void War(Vector3 toSun, Color haze, Color sun, bool night = false, bool snow = false, float day = 0)
        {
            if (mat == null) return;
            Color zenith = C(night ? "#0A0F1C" : snow ? "#9BA8B8" : "#8FA0AE"), glow = C(night ? "#2A3A5C" : snow ? "#E8D8C4" : "#FFB070"), lit = C(night ? "#222A3A" : snow ? "#E2E6EC" : "#EADFCB"), shade = C(night ? "#10141E" : snow ? "#AEB6C2" : "#B5A48C"); glow.a = night ? 0.25f : snow ? 0.35f : 0.6f;
            // Out of the night and into a morning, over the clouds.
            if (day > 0) { zenith = Color.Lerp(zenith, C("#4A6A9C"), day); glow = Color.Lerp(glow, C("#FF9A5C"), day); glow.a = Mathf.Lerp(0.25f, 0.85f, day); lit = Color.Lerp(lit, C("#FFC9A0"), day); shade = Color.Lerp(shade, C("#8A7F9E"), day); }
            mat.SetColor(Zenith, zenith); mat.SetColor(Horizon, haze * (night ? Mathf.Lerp(1.5f, 1.15f, day) : 1.12f)); mat.SetColor(Ground, haze * 0.8f); mat.SetColor(SunColor, night ? sun * Mathf.Lerp(0.5f, 1, day) : sun);
            mat.SetColor(Glow, glow); mat.SetColor(Lit, lit); mat.SetColor(Shade, shade);
            mat.SetFloat(Cover, snow ? 0.85f : night ? 0.3f : 0.5f); mat.SetFloat(Night, night ? 1 - day : 0); mat.SetVector(SunDir, toSun); mat.SetVector(MoonDir, toSun);
            // Metal and glass mirror this sky, not the one at home, which may be in the middle of its night.
            RenderSettings.reflectionIntensity = 1;
            if (!warMirror || night != warNight || snow != warSnow) { warMirror = true; warNight = night; warSnow = snow; mirrorFace = -1; mirrorHour = -40; }
            if (mirrorFace < 0)
            {
                mZenith = zenith.linear; mHorizon = haze.linear * 1.2f; mGround = haze.linear * 0.45f; mSun = sun.linear; mGlow = glow.linear; mGlow.a = glow.a;
                mLit = lit.linear; mShade = shade.linear; mCity = Color.black; mSunDir = toSun; mCover = 0.5f; mNight = night ? 1 : 0;
            }
            TickMirror(17);
        }
        static bool warMirror, warNight, warSnow;

        /// The fill colors above are written as light amounts; RenderSettings wants screen colors.
        static Color Lin(Color c) => c.gamma;
    }
}
