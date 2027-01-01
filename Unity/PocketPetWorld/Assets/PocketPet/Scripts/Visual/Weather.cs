using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Rain that comes over some days: when it falls, how hard, and what you see of it.
    /// The same day always brings the same weather, so the forecast, two phones and the sky all agree.
    public static class Weather
    {
        /// Test pictures set this; below zero the calendar decides.
        public static float Force = -1;
        /// How hard it rains where you are right now, 0 to 1. A storm is above 0.75.
        public static float Rain { get; private set; }
        /// 0 to 1 while lightning lights up the sky.
        public static float Flash { get; private set; }
        /// Thunder, with how far off it was (0 right here, 1 miles away).
        public static System.Action<float> Thunder;

        static float Roll(int day, float salt) => Mathf.Repeat(Mathf.Sin(day * 78.233f + salt) * 43758.5453f, 1);

        /// What a day can bring besides a plain shower. Each belongs to its time of year.
        public enum Kind { Clear, Shower, Snowfall, Fog, Heat, Hail, Wind, Blizzard }
        /// Tests set this to have it now, all day.
        public static Kind? Want;

        /// The day's weather. Before the third day of a life it's always fine.
        public static Kind Of(int day)
        {
            if (Want.HasValue) return Want.Value;
            if (Season.Plain) return day >= 3 && Roll(day, 1.7f) <= 0.27f ? Kind.Shower : Kind.Clear;
            if (day < 3) return Kind.Clear;
            float r = Roll(day, 1.7f), t = Season.Temperature(day); var part = Season.Of;
            if (Season.Freezing(day)) return r < 0.07f ? Kind.Blizzard : r < 0.44f ? Kind.Snowfall : r > 0.93f ? Kind.Wind : r > 0.85f ? Kind.Fog : Kind.Clear;
            if (part == Season.Part.Summer) return r < 0.06f ? Kind.Hail : r < 0.22f ? Kind.Shower : t > 88 && r > 0.45f ? Kind.Heat : r > 0.94f ? Kind.Fog : Kind.Clear;
            return r < 0.05f ? Kind.Hail : r < 0.31f ? Kind.Shower : r > 0.90f ? Kind.Wind : r > 0.76f ? Kind.Fog : Kind.Clear;
        }

        /// How hard it rains, snows or hails at this hour of this day. About one day in four has a shower.
        public static float At(int day, float hour)
        {
            var kind = Of(day);
            if (kind == Kind.Clear || kind == Kind.Fog || kind == Kind.Heat || kind == Kind.Wind) return 0;
            if (Want.HasValue) return kind == Kind.Shower ? 0.7f : 1;
            float peak = Mathf.Lerp(8, 21, Roll(day, 5.1f)), half = Mathf.Lerp(1.2f, 2.6f, Roll(day, 9.4f)), hard = Mathf.Lerp(0.35f, 1, Roll(day, 3.3f));
            if (kind == Kind.Snowfall) half *= 1.7f; else if (kind == Kind.Blizzard) { half = 6; hard = 1; } else if (kind == Kind.Hail) { half = 0.9f; hard = 1; peak = Mathf.Lerp(13, 19, Roll(day, 5.1f)); }
            return hard * Mathf.SmoothStep(0, 1, (half - Mathf.Abs(hour - peak)) / 0.7f);
        }

        /// How much snow has come down on this day by this hour, on the 0 to 1 scale of how deep it lies.
        public static float Fallen(int day, float hour)
        {
            var kind = Of(day); if (kind != Kind.Snowfall && kind != Kind.Blizzard) return 0;
            float sum = 0; for (float h = 0.5f; h < hour; h++) sum += At(day, h);
            return sum * 0.075f;
        }

        /// How thick the fog off the bay is: rolls in before dawn and burns off by late morning.
        public static float MistAt(int day, float hour) => Of(day) != Kind.Fog ? 0 : Want.HasValue ? 1 : Mathf.Clamp01(Mathf.InverseLerp(3.5f, 5.5f, hour) * Mathf.InverseLerp(11.5f, 9, hour) + Mathf.InverseLerp(21.5f, 23.5f, hour) * 0.7f);
        public static float HeatAt(int day, float hour) => Of(day) != Kind.Heat ? 0 : Mathf.Clamp01(Mathf.InverseLerp(10.5f, 13, hour) * Mathf.InverseLerp(18.5f, 16.5f, hour));
        /// How hard the wind blows: a breeze most days, a storm on a few.
        public static float WindAt(int day, float hour)
        {
            var kind = Of(day); float calm = 0.12f + 0.16f * Roll(day, 7.7f);
            if (kind == Kind.Blizzard) return Mathf.Max(calm, At(day, hour));
            if (kind == Kind.Wind) return Mathf.Max(calm, Want.HasValue ? 1 : Mathf.Clamp01(Mathf.InverseLerp(7, 10, hour) * Mathf.InverseLerp(23, 20, hour)));
            return Mathf.Max(calm, At(day, hour) * 0.4f);
        }
        /// The power goes out in the evening of some storms, for a couple of hours.
        public static bool DarkAt(int day, float hour)
        {
            if (Season.Plain) return false;
            var kind = Of(day); bool storm = kind == Kind.Wind || kind == Kind.Blizzard || kind == Kind.Hail || kind == Kind.Heat;
            if (Want.HasValue) return false;
            return storm && Roll(day, 21.3f) < 0.4f && hour >= 19.6f && hour < 21.8f;
        }

        /// How hard it snows and hails where you are, 0 to 1, how thick the fog is and how hard the wind blows.
        public static float Snow { get; private set; }
        public static float Hail { get; private set; }
        public static float Mist { get; private set; }
        public static float Gust { get; private set; }
        /// The storm of the day, 0 to 1: snow and wind together so thick you can't see across the street.
        public static float Whiteout { get; private set; }

        /// The clouds roll in before the first drop and leave after the last.
        public static float Front(int day, float hour)
        {
            if (Force >= 0) return Force;
            if (calm) return 0;
            float f = 0;
            for (int i = -2; i <= 2; i++) f = Mathf.Max(f, At(day, hour + i * 0.45f));
            return f;
        }

        static bool calm;
        static GameObject go;
        static Material mat;
        static Vector3 fallen, was;
        static Vector3 self;
        static float soak, bolt = 6, flashLeft, rumble = -1, rumbleFar;
        static readonly int Fall = Shader.PropertyToID("_RainFall"), Wind = Shader.PropertyToID("_RainWind"), Self = Shader.PropertyToID("_RainSelf"), KindId = Shader.PropertyToID("_RainKind");

        /// falls: can it rain here at all (not in the snow). open: you're out in it, not in a room.
        /// still: test pictures, dry unless they ask.
        public static void Tick(Camera cam, float ground, int day, float hour, bool falls, bool open, bool still)
        {
            bool plain = still && Season.Plain; var kind = plain ? Kind.Clear : Of(day); bool snows = kind == Kind.Snowfall || kind == Kind.Blizzard, hails = kind == Kind.Hail; calm = plain;
            float dt = Time.deltaTime, want = !falls ? 0 : Force >= 0 ? Force : plain || snows || hails && Mathf.Abs(At(day, hour)) > 0.75f ? 0 : At(day, hour);
            float ease = Want.HasValue ? 9 : dt * 0.25f, now = plain || !falls ? 0 : At(day, hour);
            Rain = Force >= 0 ? want : Mathf.MoveTowards(Rain, want, ease);
            Snow = Mathf.MoveTowards(Snow, snows ? now : 0, ease); Hail = Mathf.MoveTowards(Hail, hails && now > 0.75f ? now : 0, ease);
            Mist = Mathf.MoveTowards(Mist, plain || !falls ? 0 : MistAt(day, hour), Want.HasValue ? 9 : dt * 0.06f);
            Gust = Mathf.MoveTowards(Gust, plain ? 0.2f : WindAt(day, hour), Want.HasValue ? 9 : dt * 0.1f);
            Whiteout = kind == Kind.Blizzard ? Snow : 0;
            // Streets are wet within half a minute and take a couple of minutes to dry.
            soak = Force >= 0 ? (want > 0 ? 1 : 0) : Mathf.MoveTowards(soak, Rain + Hail > 0.05f ? 1 : 0, dt * (Rain + Hail > 0.05f ? 0.04f + 0.06f * Rain : 0.008f));
            // Snow that's been driven over leaves the road wet too.
            if (Force >= 0 || !plain) Surf.Wet = Mathf.Round(Mathf.Max(soak, Mathf.Clamp01(Season.Deep * 1.6f) * 0.55f) * 25) / 25;

            // Lightning, then thunder as long after as it is far away.
            Flash = 0;
            if ((Rain > 0.75f || Hail > 0.5f) && Force < 0)
            {
                bolt -= dt;
                if (bolt <= 0) { bolt = Random.Range(9f, 28f); flashLeft = 0.45f; rumbleFar = Random.value; rumble = 0.25f + rumbleFar * 3.5f; }
            }
            if (flashLeft > 0)
            {
                flashLeft -= dt; float k = 1 - flashLeft / 0.45f;
                Flash = (1 - 0.6f * rumbleFar) * Mathf.Clamp01(k < 0.18f ? 1 - k * 3 : k < 0.3f ? 0.15f : 1.25f - k * 1.25f);
            }
            if (rumble > 0) { rumble -= dt; if (rumble <= 0) Thunder?.Invoke(rumbleFar); }

            float most = PocketPet.Num.Max(Rain, Snow, Hail); int form = Snow > Rain && Snow >= Hail ? 1 : Hail > Rain ? 2 : 0;
            bool show = most > 0.01f && open;
            if (go == null) { if (!show) return; Make(); if (go == null) return; go.SetActive(true); }
            if (go.activeSelf != show) go.SetActive(show);
            var at = cam.transform.position;
            if (dt > 0) { var v = (at - was) / dt; if (v.magnitude > 90) v = Vector3.zero; self = Vector3.Lerp(self, v, 1 - Mathf.Exp(-dt * 8)); }
            was = at;
            if (!show) return;
            float blow = 1.1f + 0.7f * Mathf.Sin(Time.time * 0.31f), aside = 0.5f * Mathf.Sin(Time.time * 0.17f + 2);
            var wind = form == 1 ? new Vector3(blow * (0.35f + 7 * Whiteout), -1.35f - 1.6f * Whiteout, aside * (0.5f + 4 * Whiteout)) : form == 2 ? new Vector3(blow, -14, aside) : new Vector3(blow * (1 + 4 * Mathf.Max(0, Gust - 0.45f)), -8.6f, aside);
            fallen += wind * dt;
            // Kept small so the drops never jitter after hours of play (both boxes fit this many meters evenly).
            for (int i = 0; i < 3; i++) if (Mathf.Abs(fallen[i]) > 7800) fallen[i] = i == 1 ? 0 : fallen[i] % 26;
            go.transform.position = at;
            Shader.SetGlobalVector(Fall, new Vector4(fallen.x, fallen.y, fallen.z, Mathf.Clamp01(0.15f + 0.85f * most)));
            Shader.SetGlobalVector(KindId, new Vector4(form, 1 + 0.5f * Snow, 0, 0));
            Shader.SetGlobalVector(Wind, new Vector4(wind.x, wind.y, wind.z, Time.time % 3600));
            Shader.SetGlobalVector(Self, new Vector4(self.x, self.y, self.z, ground));
        }

        static Mesh drops;
        /// The sheet of loose drops, for whatever else floats around you (Breeze.cs).
        public static Mesh Drops { get { if (drops == null) Make(); return drops; } }

        static void Make()
        {
            if (go != null) return;
            var template = Resources.Load<Material>("PocketPet/Rain"); if (template == null) return;
            mat = new Material(template);
            var rng = new System.Random(77); float N() => (float)rng.NextDouble();
            var v = new List<Vector3>(); var c = new List<Vector4>(); var u = new List<Vector3>(); var t = new List<int>();
            void Drop(int kind)
            {
                int k = v.Count; var seed = new Vector4(N(), N(), N(), N()); float low = kind == 1 ? -1 : 0;
                for (int i = 0; i < 4; i++) { v.Add(Vector3.zero); c.Add(seed); u.Add(new Vector3((i & 1) == 0 ? -1 : 1, i < 2 ? low : 1, kind)); }
                t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
            for (int i = 0; i < 5200; i++) Drop(0);
            for (int i = 0; i < 900; i++) { Drop(1); Drop(2); }
            var mesh = new Mesh { name = "Rain" }; mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetUVs(1, c); mesh.SetTriangles(t, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60); mesh.UploadMeshData(true); drops = mesh;
            go = new GameObject("Rain"); go.SetActive(false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }
}
