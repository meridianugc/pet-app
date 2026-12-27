using System;
using UnityEngine;

namespace PocketPet
{
    /// The time of year, by the real calendar: how long the day is, what the trees and the grass look like, how cold it
    /// is and how deep the snow lies. The game's own days run on underneath: they decide which days bring weather.
    /// The shaders read all of it from Season.hlsl, so it costs no shapes and no pictures.
    public static class Season
    {
        /// Tests set the day they want. Test pictures that don't get a plain day in June, as before there were seasons.
        public static DateTime? Force;
        public static bool Still;
        public static DateTime Now => Force ?? (Still ? new DateTime(2026, 6, 10, 12, 0, 0) : DateTime.Now);
        /// No seasons at all: what older tests expect.
        public static bool Plain => Still && Force == null;

        public enum Part { Winter, Spring, Summer, Fall }
        public static Part Of { get { int d = Now.DayOfYear; return d < 79 || d >= 335 ? Part.Winter : d < 152 ? Part.Spring : d < 244 ? Part.Summer : Part.Fall; } }

        /// A value through the year from a few days of it: day, value, day, value...
        static float Curve(params float[] k)
        {
            float d = Now.DayOfYear;
            if (d <= k[0]) return k[1];
            for (int i = 2; i < k.Length; i += 2) if (d <= k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], (d - k[i - 2]) / (k[i] - k[i - 2]));
            return k[k.Length - 1];
        }

        /// -1 on the shortest day, 1 on the longest.
        static float High => Plain ? 1 : Mathf.Sin((Now.DayOfYear - 80) / 365f * Mathf.PI * 2);
        public static float Sunrise => 6.4f - 0.9f * High;
        public static float Sunset => 18.7f + 1.9f * High;
        /// How high the sun gets at noon, in degrees.
        public static float Noon => 47 + 13 * High;

        /// The hour the sky, the lamps and the birds go by: the same light comes earlier or later with the time of year.
        public static float Sun(float hour)
        {
            if (Plain) return hour;
            const float rise = 6.35f, set = 19.6f;
            float a = Sunrise, b = Sunset;
            return hour < a ? hour * rise / a : hour < b ? rise + (hour - a) * (set - rise) / (b - a) : set + (hour - b) * (24 - set) / (24 - b);
        }

        static float Roll(int day, float salt) => Mathf.Repeat(Mathf.Sin(day * 78.233f + salt) * 43758.5453f, 1);

        /// The warmest it gets this game day, in degrees Fahrenheit. Around Christmas it's always cold enough for snow.
        public static float Temperature(int day)
        {
            if (Plain) return 74;
            float t = 62 - 29 * Mathf.Cos((Now.DayOfYear - 22) / 365f * Mathf.PI * 2) + (Roll(day, 12.7f) - 0.5f) * 20;
            return ChristmasTime ? Mathf.Min(t, 30) : t;
        }
        public static bool Freezing(int day) => Temperature(day) < 37;

        // ---------- The holidays ----------

        public enum Day { None, NewYear, Valentine, July4, Halloween, Christmas }
        static bool Between(int m0, int d0, int m1, int d1)
        {
            int n = Now.Month * 100 + Now.Day, a = m0 * 100 + d0, b = m1 * 100 + d1;
            return a <= b ? n >= a && n <= b : n >= a || n <= b;
        }
        /// What the town is dressed up for. Trees and lights go up after Thanksgiving and stay until New Year's.
        public static Day Dressed => Plain ? Day.None : Between(10, 10, 11, 1) ? Day.Halloween : Between(11, 27, 1, 2) ? Day.Christmas : Between(6, 28, 7, 5) ? Day.July4 : Between(2, 8, 2, 14) ? Day.Valentine : Day.None;
        public static bool ChristmasTime => !Plain && Between(12, 18, 1, 2);
        /// The night itself: fireworks, the countdown, trick or treat.
        public static bool HalloweenNight => !Plain && Between(10, 28, 10, 31);
        public static bool July4 => !Plain && Between(7, 3, 7, 5);
        public static bool NewYearsEve => !Plain && Between(12, 31, 1, 1);

        // ---------- Snow ----------

        static int depthDay = -1, depthStamp; static float depthHour = -1, depth;
        /// Tests: how deep the snow lies, no matter the weather. Below zero the weather decides.
        public static float ForceSnow = -1;
        /// How deep the snow lies in town, 0 to 1: what the last days brought, less what has melted.
        public static float Snow(int day, float hour)
        {
            if (ForceSnow >= 0) return ForceSnow;
            if (Plain) return 0;
            if (day == depthDay && Now.DayOfYear == depthStamp && Mathf.Abs(hour - depthHour) < 0.1f) return depth;
            depthDay = day; depthHour = hour; depthStamp = Now.DayOfYear;
            float d = 0;
            for (int i = 9; i >= 0; i--)
            {
                bool cold = Freezing(day - i); d = Mathf.Max(0, d - (cold ? 0.07f : 0.38f) * (i == 0 ? hour / 24 : 1));
                if (cold) d = Mathf.Min(1, d + Weather.Fallen(day - i, i == 0 ? hour : 24));
            }
            // A white Christmas, every year.
            depth = ChristmasTime ? Mathf.Max(d, 0.62f) : d;
            return depth;
        }
        /// How deep it lies right now, and here: none by the beach, in rooms or abroad.
        public static float Deep { get; private set; }
        public static float DeepAt(Vector3 p) => p.z > Workplace.From ? 0 : Deep * Mathf.Clamp01((p.z - Edge) / Fade);
        const float Edge = -462, Fade = 70;     // Palm Shores stays green

        // ---------- What the shaders get ----------

        /// How far the leaves have turned, and how many have come down.
        public static float Turned => Plain ? 0 : Curve(1, 1, 78, 1, 80, 0, 262, 0, 300, 1, 366, 1);
        public static float Down => Plain ? 0 : Curve(1, 1, 84, 1, 112, 0, 284, 0, 308, 0.5f, 336, 1, 366, 1);
        public static float Blossom => Plain ? 0 : Curve(86, 0, 100, 1, 118, 1, 132, 0);
        public static float Flowers => Plain ? 0 : Curve(74, 0, 95, 1, 150, 1, 185, 0.35f, 235, 0.15f, 262, 0);
        /// Leaves (or petals, in spring) coming down around you, 0 to 1.
        public static float Falling => Plain ? 0 : Mathf.Max(Curve(268, 0, 285, 0.7f, 312, 1, 330, 0.5f, 340, 0.12f, 366, 0.03f), Curve(98, 0, 112, 0.6f, 126, 0.5f, 134, 0));
        public static bool Petals => Of == Part.Spring;

        static readonly int SnowId = Shader.PropertyToID("_SeasonSnow"), LeafId = Shader.PropertyToID("_SeasonLeaf"), GrassId = Shader.PropertyToID("_SeasonGrass"), HeatId = Shader.PropertyToID("_SeasonHeat");

        public static void Tick(int day, float hour, float heat, Color haze)
        {
            float want = Snow(day, hour);
            Deep = ForceSnow >= 0 || Mathf.Abs(want - Deep) > 0.4f ? want : Mathf.MoveTowards(Deep, want, Time.deltaTime * 0.02f);
            Shader.SetGlobalVector(SnowId, new Vector4(Deep, Edge, Fade, 0));
            Shader.SetGlobalVector(LeafId, new Vector4(Turned, Down, Blossom, Flowers));
            Shader.SetGlobalVector(GrassId, Plain ? new Vector4(1, 1, 1, 0) : new Vector4(Curve(1, 1.30f, 70, 1.25f, 105, 0.86f, 160, 1, 235, 1.22f, 300, 1.25f, 366, 1.30f), Curve(1, 0.86f, 70, 0.9f, 105, 1.08f, 160, 1, 235, 0.98f, 300, 0.9f, 366, 0.86f),
                Curve(1, 1.05f, 70, 0.95f, 105, 0.75f, 160, 1, 235, 0.8f, 300, 0.9f, 366, 1.05f), Curve(1, 1, 80, 0.8f, 110, 0, 190, 0.1f, 250, 0.6f, 366, 1)));
            var h = haze.linear; Shader.SetGlobalVector(HeatId, new Vector4(h.r, h.g, h.b, heat));
        }
    }
}
