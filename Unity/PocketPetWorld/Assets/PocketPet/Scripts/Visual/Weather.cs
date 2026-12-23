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

        /// How hard it rains at this hour of this day. About one day in four has a shower.
        public static float At(int day, float hour)
        {
            if (day < 3 || Roll(day, 1.7f) > 0.27f) return 0;
            float peak = Mathf.Lerp(8, 21, Roll(day, 5.1f)), half = Mathf.Lerp(1.2f, 2.6f, Roll(day, 9.4f)), hard = Mathf.Lerp(0.35f, 1, Roll(day, 3.3f));
            return hard * Mathf.SmoothStep(0, 1, (half - Mathf.Abs(hour - peak)) / 0.7f);
        }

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
        static readonly int Fall = Shader.PropertyToID("_RainFall"), Wind = Shader.PropertyToID("_RainWind"), Self = Shader.PropertyToID("_RainSelf");

        /// falls: can it rain here at all (not in the snow). open: you're out in it, not in a room.
        /// still: test pictures, dry unless they ask.
        public static void Tick(Camera cam, float ground, int day, float hour, bool falls, bool open, bool still)
        {
            calm = still;
            float dt = Time.deltaTime, want = !falls ? 0 : Force >= 0 ? Force : still ? 0 : At(day, hour);
            Rain = Force >= 0 ? want : Mathf.MoveTowards(Rain, want, dt * 0.25f);
            // Streets are wet within half a minute and take a couple of minutes to dry.
            soak = Force >= 0 ? (want > 0 ? 1 : 0) : Mathf.MoveTowards(soak, Rain > 0.05f ? 1 : 0, dt * (Rain > 0.05f ? 0.04f + 0.06f * Rain : 0.008f));
            if (Force >= 0 || !still) Surf.Wet = Mathf.Round(soak * 25) / 25;

            // Lightning, then thunder as long after as it is far away.
            Flash = 0;
            if (Rain > 0.75f && Force < 0)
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

            bool show = Rain > 0.01f && open;
            if (go == null) { if (!show) return; Make(); if (go == null) return; }
            if (go.activeSelf != show) go.SetActive(show);
            var at = cam.transform.position;
            if (dt > 0) { var v = (at - was) / dt; if (v.magnitude > 90) v = Vector3.zero; self = Vector3.Lerp(self, v, 1 - Mathf.Exp(-dt * 8)); }
            was = at;
            if (!show) return;
            var wind = new Vector3(1.1f + 0.7f * Mathf.Sin(Time.time * 0.31f), -8.6f, 0.5f * Mathf.Sin(Time.time * 0.17f + 2));
            fallen += wind * dt;
            // Kept small so the drops never jitter after hours of play (both boxes fit this many meters evenly).
            for (int i = 0; i < 3; i++) if (Mathf.Abs(fallen[i]) > 7800) fallen[i] = i == 1 ? 0 : fallen[i] % 26;
            go.transform.position = at;
            Shader.SetGlobalVector(Fall, new Vector4(fallen.x, fallen.y, fallen.z, Mathf.Clamp01(0.15f + 0.85f * Rain)));
            Shader.SetGlobalVector(Wind, new Vector4(wind.x, wind.y, wind.z, Time.time % 3600));
            Shader.SetGlobalVector(Self, new Vector4(self.x, self.y, self.z, ground));
        }

        static void Make()
        {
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
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60); mesh.UploadMeshData(true);
            go = new GameObject("Rain"); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }
}
