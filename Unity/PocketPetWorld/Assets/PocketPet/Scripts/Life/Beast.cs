using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Horses, longhorns and a rodeo bull that move like themselves: four legs that plant and swing (walk, trot, gallop), a back
    /// that rises and falls, a neck that nods, and a rider with a hat who sits the way you do in a saddle. It only shows; whoever
    /// moves it (you, a race, a herd) says how fast it goes. Every hoofbeat is a recording of a real horse (Resources/PocketPet/Ranch).
    [DefaultExecutionOrder(72)]
    public class Beast : MonoBehaviour
    {
        public enum Kind { Horse, Longhorn, Bull }
        public Kind What { get; private set; }
        /// How fast it goes over the ground, in metres a second. A horse you ride takes it from the car it drives as.
        public float Speed;
        /// Head down in the grass.
        public bool Graze;
        /// How loud its hooves are, 0 to 1.
        public float Loud = 0;
        /// Up on its hind legs, in degrees.
        public float Rear;
        /// The bull's own dance: how hard it kicks, 0 to 1, and how far round one kick it is.
        public float Buck, BuckAt;
        /// The rider's own lean off the middle, in degrees (the bull ride).
        public float Slide;
        public Transform Rig { get; private set; }
        public Avatar Rider { get; private set; }
        public Transform Perch { get; private set; }

        class Leg { public Transform Hip, Knee; public float Upper, Lower, X, Z, Phase; public bool Hind; }
        readonly List<Leg> legs = new List<Leg>(); Transform neck, tail, hat; Car car; float phase, pace, lean, yawWas, nod, dip; Vector3 seat, stirrup, rein; readonly RiderRig bones = new RiderRig();

        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        public static AudioClip Sound(string name) { if (!clips.TryGetValue(name, out var c) || c == null) clips[name] = c = Resources.Load<AudioClip>("PocketPet/Ranch/" + name); return c; }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material M(string hex, float shine = 0.3f) => Shapes.Mat(Shapes.Hex(hex), shine);

        public static Beast Spawn(Transform parent, Kind kind, Vector3 at, float yaw, int seed, bool saddle = false)
        {
            var g = new GameObject(kind == Kind.Horse ? "Horse" : kind == Kind.Bull ? "Bull" : "Longhorn"); g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var b = g.AddComponent<Beast>(); b.Make(g.transform, kind, seed, saddle); return b;
        }

        /// The horse you ride drives as a car: narrow, off any road, no engine.
        public static readonly Car.Model Mount = new Car.Model { Brand = "Lazy T", Name = "Horse", Kit = "built", Bike = true, OffRoad = true, Width = 0.8f, TopSpeed = 15.5f, Accel = 6.5f, Grip = 1.35f, Drag = 1, Balance = 46, Paint = "#8A4B24", Build = c => { var b = c.gameObject.AddComponent<Beast>(); b.car = c; b.Make(c.Body, Kind.Horse, 1, true); c.Length = 2.3f; c.Width = 0.8f; } };

        // ---------- Its shape ----------

        void Make(Transform on, Kind kind, int seed, bool saddle)
        {
            What = kind; Rig = Node(on, "Beast", Vector3.zero); phase = seed * 0.37f % 1; yawWas = transform.eulerAngles.y; if (kind == Kind.Horse) Horse(seed, saddle); else Cattle(seed, kind == Kind.Bull);
        }

        static Transform Node(Transform on, string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(on, false); t.localPosition = at; return t; }
        static void Done(Kit k, Transform on, string name) => k.Build(on, name, true, true);

        void AddLeg(float x, float y, float z, float upper, float lower, bool hind, float phase, Material coat, Material sock, Material hoof, float thick)
        {
            var hip = Node(Rig, hind ? "Hind leg" : "Front leg", V(x, y, z)); var knee = Node(hip, "Shin", V(0, -upper, 0)); legs.Add(new Leg { Hip = hip, Knee = knee, Upper = upper, Lower = lower, X = x, Z = z, Hind = hind, Phase = phase });
            var k = new Kit { Chart = true }; float t = thick * (hind ? 1.28f : 1.08f); k.Tube(coat, V(0, 0.12f, 0), V(0, -upper * 0.45f, 0), t, 12, true, t * 0.72f); k.Tube(coat, V(0, -upper * 0.45f, 0), V(0, -upper, 0), t * 0.72f, 12, true, thick * 0.52f); k.Dome(coat, V(0, 0.1f, 0), t * 0.98f, t * 0.5f, 12, 4); Done(k, hip, "Upper leg");
            k = new Kit { Chart = true }; k.Tube(coat, V(0, 0.05f, 0), V(0, -0.07f, 0), thick * 0.56f, 10, true, thick * 0.46f); k.Tube(coat, V(0, -0.06f, 0), V(0, -lower * 0.62f, 0), thick * 0.42f, 10, false, thick * 0.36f); k.Tube(sock, V(0, -lower * 0.5f, 0), V(0, -lower + 0.12f, 0), thick * 0.385f, 10, false, thick * 0.46f); k.Tube(hoof, V(0, -lower + 0.13f, 0.005f), V(0, -lower, 0.03f), thick * 0.47f, 12, true, thick * 0.66f); Done(k, knee, "Lower leg");
        }

        void Horse(int seed, bool saddle)
        {
            string[] coats = { "#7A4526", "#8A4B24", "#2A211C", "#B9B2A8", "#A5673A", "#5A3A26" }; string hex = coats[seed % coats.Length]; var coat = M(hex, 0.42f); var dark = M(seed % 6 == 4 ? "#E9DFC8" : "#17120F", 0.35f); var white = M("#EFEAE0", 0.3f); var hoof = M("#2B2521", 0.45f); var sock = seed % 3 == 1 ? white : seed % 3 == 0 ? dark : coat; var eye = M("#120C09", 0.9f);
            var k = new Kit { Chart = true };
            // The barrel, deep at the girth and tucked up behind, the rump, the withers and the chest.
            k.Tube(coat, V(0, 1.25f, -0.78f), V(0, 1.22f, -0.34f), 0.3f, 18, true, 0.33f); k.Tube(coat, V(0, 1.22f, -0.34f), V(0, 1.21f, 0.2f), 0.33f, 18, true, 0.34f); k.Tube(coat, V(0, 1.21f, 0.2f), V(0, 1.27f, 0.68f), 0.34f, 18, true, 0.27f); k.Dome(coat, V(0, 1.24f, -0.66f), 0.32f, 0.35f, 16, 5);
            k.Tube(coat, V(0, 1.27f, -0.6f), V(0, 1.2f, -0.98f), 0.31f, 16, true, 0.17f); k.Tube(coat, V(0, 1.42f, 0.34f), V(0, 1.4f, 0.6f), 0.15f, 12, true, 0.18f); foreach (int e in new[] { -1, 1 }) { k.Tube(coat, V(e * 0.11f, 1.15f, 0.66f), V(e * 0.1f, 1.3f, 0.78f), 0.17f, 12, true, 0.12f); k.Tube(coat, V(e * 0.16f, 1.3f, -0.62f), V(e * 0.19f, 1.02f, -0.7f), 0.2f, 12, true, 0.16f); k.Tube(coat, V(e * 0.17f, 1.32f, 0.45f), V(e * 0.18f, 1.05f, 0.5f), 0.16f, 12, true, 0.13f); }
            Done(k, Rig, "Body");
            foreach (int e in new[] { -1, 1 }) { AddLeg(e * 0.18f, 1.05f, -0.7f, 0.5f, 0.55f, true, e < 0 ? 0 : 0.5f, coat, sock, hoof, 0.125f); AddLeg(e * 0.17f, 1.05f, 0.5f, 0.52f, 0.53f, false, e < 0 ? 0.25f : 0.75f, coat, seed % 3 == 1 && e < 0 ? coat : sock, hoof, 0.112f); }

            neck = Node(Rig, "Neck", V(0, 1.36f, 0.58f)); k = new Kit { Chart = true }; Vector3 poll = V(0, 0.66f, 0.5f), nose = V(0, 0.33f, 0.9f), throat = V(0, 0.55f, 0.46f); k.Tube(coat, V(0, -0.1f, -0.04f), V(0, 0.3f, 0.25f), 0.25f, 16, true, 0.18f); k.Tube(coat, V(0, 0.3f, 0.25f), throat, 0.18f, 16, true, 0.13f); k.Tube(coat, V(0, 0.02f, 0.13f), V(0, 0.36f, 0.35f), 0.17f, 12, true, 0.12f);
            k.Tube(coat, poll, Vector3.Lerp(poll, nose, 0.5f), 0.125f, 14, true, 0.105f); k.Tube(coat, Vector3.Lerp(poll, nose, 0.42f), nose, 0.106f, 14, true, 0.078f); k.Tube(seed % 6 == 2 ? coat : M("#3A2C26", 0.3f), Vector3.Lerp(poll, nose, 0.86f), nose + V(0, -0.035f, 0.03f), 0.088f, 14, true, 0.066f); k.Tube(coat, V(0, 0.5f, 0.5f), Vector3.Lerp(poll, nose, 0.8f) + V(0, -0.07f, -0.03f), 0.1f, 12, true, 0.05f);
            if (seed % 2 == 1) k.Tube(white, Vector3.Lerp(poll, nose, 0.22f) + V(0, 0.095f, 0.055f), Vector3.Lerp(poll, nose, 0.82f) + V(0, 0.062f, 0.045f), 0.028f, 8, true, 0.02f);
            foreach (int e in new[] { -1, 1 }) { k.Tube(coat, poll + V(e * 0.06f, 0.05f, -0.03f), poll + V(e * 0.085f, 0.24f, 0.01f), 0.042f, 8, true, 0.008f); k.Tube(dark, poll + V(e * 0.062f, 0.08f, -0.005f), poll + V(e * 0.083f, 0.2f, 0.022f), 0.024f, 6, true, 0.005f); k.Dome(eye, Vector3.Lerp(poll, nose, 0.3f) + V(e * 0.108f, 0.005f, 0.01f), 0.024f, 0.022f, 8, 3); k.Tube(eye, nose + V(e * 0.045f, 0.018f, 0.018f), nose + V(e * 0.062f, 0.025f, 0.035f), 0.014f, 6); }
            for (int i = 0; i < 13; i++) { float u = i / 12f; var a = Vector3.Lerp(V(0, 0.12f, -0.17f), poll + V(0, 0.07f, -0.06f), u) + V(0, 0.03f * Mathf.Sin(u * Mathf.PI), -0.03f * Mathf.Sin(u * Mathf.PI)); float side = i % 4 == 3 ? -1 : 1; k.Tube(dark, a, a + V(side * (0.13f - u * 0.03f), -0.12f - 0.05f * (i % 3), 0.02f), 0.045f, 6, true, 0.012f); } k.Tube(dark, poll + V(0, 0.09f, 0), poll + V(0.01f, 0.0f, 0.15f), 0.042f, 6, true, 0.012f);
            if (saddle)
            {
                var strap = M("#3B2416", 0.5f); var steel = M("#C9CDD2", 0.8f); foreach (int e in new[] { -1, 1 }) { k.Tube(strap, poll + V(e * 0.1f, 0.05f, -0.01f), nose + V(e * 0.085f, 0.06f, -0.08f), 0.011f, 5); k.Dome(steel, nose + V(e * 0.09f, 0.05f, -0.09f), 0.026f, 0.02f, 8, 2); k.Tube(strap, nose + V(e * 0.09f, 0.055f, -0.09f), V(e * 0.16f, 0.3f, 0.2f), 0.009f, 5); k.Tube(strap, V(e * 0.16f, 0.3f, 0.2f), V(e * 0.05f, 0.4f, -0.22f), 0.009f, 5); }
                k.Tube(strap, poll + V(-0.12f, 0.02f, 0.04f), poll + V(0.12f, 0.02f, 0.04f), 0.013f, 5); k.Tube(strap, nose + V(-0.09f, 0.085f, -0.07f), nose + V(0.09f, 0.085f, -0.07f), 0.012f, 5);
            }
            Done(k, neck, "Head");
            tail = Node(Rig, "Tail", V(0, 1.38f, -0.95f)); k = new Kit { Chart = true }; k.Tube(dark, V(0, 0, 0), V(0, -0.12f, -0.14f), 0.055f, 8, true, 0.075f); k.Tube(dark, V(0, -0.12f, -0.14f), V(0, -0.55f, -0.2f), 0.078f, 9, true, 0.07f); k.Tube(dark, V(0, -0.55f, -0.2f), V(0, -0.88f, -0.14f), 0.07f, 9, true, 0.015f); Done(k, tail, "Tail hair");
            seat = V(0, 1.7f, -0.06f); stirrup = V(0.37f, 0.86f, 0.1f); rein = V(0.045f, 1.79f, 0.38f); Perch = Node(Rig, "Perch", V(0, 1.6f, -0.58f)); if (saddle) Saddle();
        }

        /// A western saddle on a striped blanket: seat, cantle, horn, fenders, stirrups, a coiled rope and a cinch.
        void Saddle()
        {
            var k = new Kit { Chart = true }; var hide = Surf.Get("weave", "#7A4A2A", 3); var dark = M("#4A2A18", 0.5f); var steel = M("#C9CDD2", 0.8f); string[] stripe = { "#A8352B", "#E6D3A6", "#2F5F7A", "#E6D3A6", "#A8352B" };
            for (int i = 0; i < 5; i++) for (int j = 0; j < 8; j++) { float a = (-78 + j * 19.5f) * Mathf.Deg2Rad, b = a + 19.5f * Mathf.Deg2Rad, z0 = -0.42f + i * 0.15f, z1 = z0 + 0.15f; Vector3 O(float t, float z) => V(Mathf.Sin(t) * 0.362f, 1.21f + Mathf.Cos(t) * 0.365f, z); k.Quad(Surf.Get("weave", stripe[i], 2), O(a, z0), O(a, z1), O(b, z1), O(b, z0), V2(0, 0), V2(0, 1), V2(1, 1), V2(1, 0)); }
            for (int j = 0; j < 6; j++) { float a = (-60 + j * 20) * Mathf.Deg2Rad, b = a + 20 * Mathf.Deg2Rad; Vector3 O(float t, float z, float r) => V(Mathf.Sin(t) * r, 1.21f + Mathf.Cos(t) * r, z); k.Quad(hide, O(a, -0.34f, 0.385f), O(a, 0.24f, 0.385f), O(b, 0.24f, 0.385f), O(b, -0.34f, 0.385f), V2(0, 0), V2(0, 1), V2(1, 1), V2(1, 0)); }
            k.Tube(hide, V(0, 1.57f, -0.22f), V(0, 1.57f, 0.1f), 0.12f, 12, true, 0.1f); for (int i = 0; i < 6; i++) { float a = (-75 + i * 25) * Mathf.Deg2Rad, b = a + 25 * Mathf.Deg2Rad; Vector3 C(float t) => V(Mathf.Sin(t) * 0.2f, 1.6f + Mathf.Cos(t) * 0.13f, -0.31f - Mathf.Cos(t) * 0.04f); k.Tube(dark, C(a), C(b), 0.032f, 8); } k.Tube(dark, V(-0.13f, 1.58f, 0.18f), V(0.13f, 1.58f, 0.18f), 0.05f, 10); k.Tube(hide, V(0, 1.6f, 0.18f), V(0, 1.75f, 0.24f), 0.032f, 10, true, 0.026f); k.Tube(dark, V(0, 1.75f, 0.24f), V(0, 1.775f, 0.245f), 0.05f, 12);
            foreach (int e in new[] { -1, 1 }) { k.Tube(hide, V(e * 0.33f, 1.42f, 0.02f), V(e * 0.385f, 1.02f, 0.07f), 0.06f, 8, true, 0.07f); foreach (int f in new[] { -1, 1 }) k.Tube(dark, V(e * 0.385f, 1.02f, 0.07f), V(e * 0.38f + f * 0.05f, 0.81f, 0.08f), 0.011f, 5); k.Tube(steel, V(e * 0.38f - 0.06f, 0.8f, 0.08f), V(e * 0.38f + 0.06f, 0.8f, 0.08f), 0.02f, 8); }
            for (int j = 0; j < 10; j++) { float a = (80 + j * 20) * Mathf.Deg2Rad, b = a + 20 * Mathf.Deg2Rad; Vector3 O(float t) => V(Mathf.Sin(t) * 0.36f, 1.21f + Mathf.Cos(t) * 0.36f, 0.08f); k.Tube(dark, O(a), O(b), 0.028f, 6); } for (int r = 0; r < 3; r++) for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, b = a + Mathf.PI / 7; Vector3 O(float t) => V(0.3f + r * 0.018f, 1.5f + Mathf.Cos(t) * 0.12f, 0.26f + Mathf.Sin(t) * 0.12f); k.Tube(M("#D8BE8A", 0.1f), O(a), O(b), 0.011f, 5, false); }
            Done(k, Rig, "Saddle");
        }

        static Vector2 V2(float x, float y) => new Vector2(x, y);

        void Cattle(int seed, bool bull)
        {
            string[] coats = { "#8A4B2C", "#B9764A", "#E3D6C2", "#5A3526", "#2A2422", "#C99A6C" }; var coat = M(bull ? "#2B2320" : coats[seed % 6], 0.22f); var patch = M(bull ? "#4A352A" : coats[(seed + 2) % 6], 0.22f); var hoof = M("#2B2420", 0.4f); var pink = M(bull ? "#3E302B" : "#C79C8E", 0.3f); var horn = M("#E7DDC6", 0.5f); var tip = M("#4A3B2C", 0.5f); var eye = M("#120C09", 0.9f); float s = bull ? 1.16f : 1;
            Vector3 P(float x, float y, float z) => V(x, y, z) * s; var k = new Kit { Chart = true };
            k.Tube(coat, P(0, 1.03f, -0.9f), P(0, 1.03f, -0.2f), 0.35f * s, 16, true, 0.42f * s); k.Tube(coat, P(0, 1.03f, -0.2f), P(0, 1.06f, 0.6f), 0.42f * s, 16, true, 0.37f * s); k.Tube(coat, P(0, 1.26f, 0.12f), P(0, bull ? 1.42f : 1.32f, 0.52f), 0.26f * s, 14, true, (bull ? 0.29f : 0.22f) * s); k.Tube(coat, P(0, 1.18f, -0.62f), P(0, 1.1f, -1.0f), 0.29f * s, 14, true, 0.17f * s); k.Dome(patch, P(0, 1.16f, -0.32f), 0.405f * s, 0.29f * s, 14, 4);
            foreach (int e in new[] { -1, 1 }) { k.Tube(coat, P(e * 0.18f, 1.12f, -0.72f), P(e * 0.2f, 0.86f, -0.74f), 0.2f * s, 12, true, 0.16f * s); k.Tube(coat, P(e * 0.2f, 1.15f, 0.46f), P(e * 0.2f, 0.86f, 0.5f), 0.2f * s, 12, true, 0.15f * s); } if (bull) k.Tube(M("#D9B24A", 0.2f), P(0, 1.05f, -0.52f) + V(0, -0.47f, 0), P(0, 1.05f, -0.52f) + V(0, -0.45f, 0.02f), 0.04f, 6); Done(k, Rig, "Body");
            foreach (int e in new[] { -1, 1 }) { AddLeg(e * 0.2f * s, 0.88f * s, -0.74f * s, 0.42f * s, 0.46f * s, true, e < 0 ? 0 : 0.5f, coat, seed % 2 == 0 ? patch : coat, hoof, 0.125f * s); AddLeg(e * 0.19f * s, 0.88f * s, 0.5f * s, 0.43f * s, 0.45f * s, false, e < 0 ? 0.25f : 0.75f, coat, seed % 2 == 0 ? patch : coat, hoof, 0.12f * s); }
            neck = Node(Rig, "Neck", P(0, 1.16f, 0.56f)); k = new Kit { Chart = true }; Vector3 poll = P(0, 0.26f, 0.46f), nose = P(0, 0.02f, 0.88f); k.Tube(coat, P(0, -0.04f, -0.06f), poll, 0.29f * s, 14, true, 0.18f * s); k.Tube(coat, P(0, -0.12f, 0.08f), P(0, 0.08f, 0.44f), 0.18f * s, 12, true, 0.1f * s); k.Tube(coat, poll, Vector3.Lerp(poll, nose, 0.7f), 0.17f * s, 14, true, 0.12f * s); k.Tube(pink, Vector3.Lerp(poll, nose, 0.66f), nose, 0.122f * s, 14, true, 0.095f * s); if (seed % 3 == 0) k.Tube(M("#EFE6D6", 0.2f), Vector3.Lerp(poll, nose, 0.08f) + P(0, 0.13f, 0.06f), Vector3.Lerp(poll, nose, 0.6f) + P(0, 0.09f, 0.05f), 0.05f * s, 8, true, 0.03f);
            float reach = bull ? 0.52f : 0.86f + seed % 5 * 0.06f; foreach (int e in new[] { -1, 1 }) { Vector3 a = poll + P(e * 0.13f, 0.06f, 0), b = poll + P(e * reach * 0.62f, 0.09f, 0.03f), c = poll + P(e * reach, 0.28f + seed % 3 * 0.05f, 0.08f); k.Tube(horn, a, b, 0.055f * s, 10, true, 0.042f * s); k.Tube(horn, b, Vector3.Lerp(b, c, 0.7f), 0.042f * s, 10, true, 0.026f * s); k.Tube(tip, Vector3.Lerp(b, c, 0.7f), c, 0.026f * s, 8, true, 0.006f); k.Tube(coat, poll + P(e * 0.13f, -0.02f, -0.03f), poll + P(e * 0.33f, -0.07f, -0.02f), 0.05f * s, 8, true, 0.018f); k.Dome(eye, Vector3.Lerp(poll, nose, 0.32f) + P(e * 0.14f, 0.02f, 0.02f), 0.026f, 0.022f, 8, 3); k.Tube(eye, nose + P(e * 0.045f, 0.03f, 0), nose + P(e * 0.06f, 0.035f, 0.02f), 0.017f, 6); } Done(k, neck, "Head");
            tail = Node(Rig, "Tail", P(0, 1.26f, -1.02f)); k = new Kit { Chart = true }; k.Tube(coat, V(0, 0, 0), V(0, -0.66f, -0.09f) * s, 0.032f * s, 7, true, 0.022f); k.Dome(patch, V(0, -0.86f, -0.09f) * s, 0.05f * s, 0.22f * s, 8, 4); Done(k, tail, "Tail hair");
            seat = V(0, 1.56f, 0.1f) * s; stirrup = V(0.4f, 0.86f, 0.24f) * s; rein = V(-0.03f, 1.6f, 0.42f) * s; if (!bull) return;
            // The rope he hangs on by, and its bell.
            k = new Kit { Chart = true }; var rope = M("#D8BE8A", 0.1f); for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9, b = a + Mathf.PI / 9; Vector3 O(float t) => V(Mathf.Sin(t) * 0.47f, 1.24f + Mathf.Cos(t) * 0.45f, 0.42f); k.Tube(rope, O(a), O(b), 0.024f, 6, false); } k.Tube(M("#6B3A22", 0.4f), V(-0.08f, 1.7f, 0.46f), V(0.04f, 1.7f, 0.46f), 0.024f, 8); k.Tube(M("#B8924A", 0.8f), V(0, 0.76f, 0.42f), V(0, 0.62f, 0.42f), 0.045f, 10, true, 0.07f); Done(k, Rig, "Bull rope");
        }

        /// A cowboy hat, its brim turned up at the sides. The middle of the head is at nought.
        public static Transform Hat(Transform on, string hex)
        {
            var t = Node(on, "Hat", Vector3.zero); var k = new Kit { Chart = true }; var felt = Shapes.Mat(Shapes.Hex(hex), 0.14f); var band = M("#2A1C14", 0.4f); const int N = 28; Vector3 B(int i, float q) { float a = i * Mathf.PI * 2 / N, x = Mathf.Sin(a), z = Mathf.Cos(a); return V(x * Mathf.Lerp(0.098f, 0.2f, q), 0.085f + q * q * Mathf.Abs(x) * 0.075f - q * Mathf.Abs(z) * 0.018f, z * Mathf.Lerp(0.118f, 0.225f, q)); }
            for (int i = 0; i < N; i++) for (int j = 0; j < 4; j++) { float q0 = j / 4f, q1 = (j + 1) / 4f; Vector3 a = B(i, q0), b = B(i + 1, q0), c = B(i + 1, q1), d = B(i, q1), up = V(0, 0.008f, 0); k.Quad(felt, a + up, d + up, c + up, b + up, V2(0, 0), V2(0, 1), V2(1, 1), V2(1, 0)); k.Quad(felt, a, b, c, d, V2(0, 0), V2(1, 0), V2(1, 1), V2(0, 1)); }
            for (int i = 0; i < N; i++) { Vector3 C(int n, float h) { float a = n * Mathf.PI * 2 / N, x = Mathf.Sin(a), z = Mathf.Cos(a), w = Mathf.Lerp(1, 0.8f, h); return V(x * 0.1f * w, 0.085f + h * (0.135f + Mathf.Max(0, z) * -0.012f), z * 0.12f * w); } for (int j = 0; j < 3; j++) { float lo = j == 0 ? 0 : j == 1 ? 0.2f : 0.6f, hi = j == 0 ? 0.2f : j == 1 ? 0.6f : 1; k.Quad(j == 0 ? band : felt, C(i, lo), C(i + 1, lo), C(i + 1, hi), C(i, hi), V2(0, 0), V2(1, 0), V2(1, 1), V2(0, 1)); } k.Tri(felt, C(i, 1), C(i + 1, 1), V(0, 0.19f, 0), V2(0, 0), V2(1, 0), V2(0, 1)); }
            k.Build(t, "Felt", true, true); return t;
        }

        // ---------- The rider ----------

        /// Somebody swings up into the saddle, dressed as they are, with a hat on.
        public void Seat(string model, int skin, int hair, int top, int bottom, int under, int socks, int shoes, string felt)
        {
            Empty(); Rider = Avatar.Spawn(Rig, model, skin, hair, top, bottom, "Rider", under, socks, shoes); Rider.AutoLook = false; Rider.Fade = 1000; Rider.Play("sitdown"); Rider.Freeze("sitdown"); bones.Find(Rider); hat = Hat(Rig, felt); Pose(0);
        }

        public void Empty() { if (Rider != null) Destroy(Rider.gameObject); if (hat != null) Destroy(hat.gameObject); Rider = null; hat = null; }

        void Pose(float dt)
        {
            if (Rider.Current != "sitdown") Rider.Freeze("sitdown"); if (!bones.Ready) bones.Find(Rider); var b = Rider.Body; if (b == null) return; bool bull = What == Kind.Bull; float post = !bull && Speed > 2.4f ? Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2)) * (Speed < 6.5f ? 0.05f : 0.035f) : 0;
            b.localPosition = seat + V(Slide * 0.004f, post - 0.02f, 0); b.localRotation = Quaternion.Euler(0, 0, -Slide * 0.8f); Vector3 Reins(int e) => Rig.TransformPoint(bull ? rein : V(e * rein.x, rein.y, rein.z)); var free = Rig.TransformPoint(V(0.62f, 2.5f, -0.05f)) + transform.right * (-Slide * 0.012f) + Vector3.up * (Mathf.Sin(BuckAt * Mathf.PI * 2) * 0.12f);
            bones.Crouch(Rig, bull ? 14 - Buck * 26 * Mathf.Sin(BuckAt * Mathf.PI * 2) : Mathf.Clamp(Speed - 5, 0, 10) * 2.2f + Rear * 0.7f, bull ? 4 : Mathf.Clamp(Speed - 5, 0, 10) * 1.4f);
            foreach (int e in new[] { -1, 1 }) { bones.Leg(e, Rig, Rig.TransformPoint(V(e * stirrup.x, stirrup.y + 0.06f, stirrup.z - 0.05f)), 1.7f); if (bull && e > 0) bones.Hand(e, Rig, free, 0.5f, -0.1f); else bones.Hand(e, Rig, Reins(e), 0.3f, 0.6f); }
            if (hat != null && bones.Head != null) { var fwd = Quaternion.LookRotation(Vector3.Slerp(Rig.forward, transform.forward, 0.5f), Vector3.Slerp(Rig.up, Vector3.up, 0.5f)); hat.SetPositionAndRotation(bones.Head.position + fwd * V(0, 0.03f, 0.012f), fwd); }
        }

        // ---------- How it moves ----------

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Rig == null) return; if (car != null) { Speed = car.Speed; Rear = car.Wheelie; } float v = Mathf.Abs(Speed), yaw = transform.eulerAngles.y, turn = Mathf.DeltaAngle(yawWas, yaw) / dt; yawWas = yaw; if (Mathf.Abs(turn) > 400) turn = 0;
            pace = Mathf.Lerp(pace, v, 1 - Mathf.Exp(-dt * 7)); lean = Mathf.Lerp(lean, Mathf.Clamp(turn * v * 0.011f, -12, 12), 1 - Mathf.Exp(-dt * 6)); bool horse = What == Kind.Horse; float s = horse ? 1 : 0.86f;
            // Walk, trot, gallop: which leg falls when, how long it stands, how far one stride goes.
            float trot = Mathf.InverseLerp(1.9f, 2.9f, pace), run = Mathf.InverseLerp(5.4f, 7.2f, pace), stride = Mathf.Lerp(Mathf.Lerp(1.55f, 2.35f, trot), 3.4f + pace * 0.13f, run) * s, stand = Mathf.Lerp(Mathf.Lerp(0.62f, 0.46f, trot), 0.3f, run); float was = phase; phase = Mathf.Repeat(phase + v * Mathf.Sign(Speed) * dt / stride, 1);
            float ring = phase * Mathf.PI * 2, bob = pace < 0.15f ? 0 : Mathf.Lerp(Mathf.Lerp(0.012f * Mathf.Sin(ring * 2), 0.04f * Mathf.Abs(Mathf.Sin(ring)), trot), 0.075f * Mathf.Sin(ring + 0.8f), run), pitch = Mathf.Lerp(0, 4.2f * Mathf.Sin(ring + 2.4f), run);
            Quaternion tilt = Quaternion.Euler(pitch - Rear, 0, -lean); var pivot = V(0, 0.1f, legs.Count > 0 ? legs[0].Z : -0.7f); Vector3 at = V(0, bob, 0);
            if (Buck > 0.01f) { float a = BuckAt * Mathf.PI * 2; tilt = Quaternion.Euler(Mathf.Sin(a) * 27 * Buck, 0, Mathf.Sin(a * 0.5f + 1) * 13 * Buck); at = V(0, (0.34f + 0.34f * Mathf.Sin(a + 1.9f)) * Buck, 0); }
            Rig.localRotation = tilt; Rig.localPosition = at + (Rear > 0.5f ? pivot - tilt * pivot : Vector3.zero);
            for (int i = 0; i < legs.Count; i++) Step(legs[i], i, trot, run, stride, stand, was, dt);
            // Head and tail.
            float want = Graze && v < 0.3f ? horse ? 74 : 58 : Mathf.Lerp(0, horse ? 15 : 10, run) + (Rear > 1 ? Rear * 0.5f : 0); dip = Mathf.Lerp(dip, want, 1 - Mathf.Exp(-dt * 2.2f)); nod = pace < 0.15f ? Mathf.Sin(Time.time * 0.8f + legs.Count + transform.position.x) * 1.6f : Mathf.Sin(ring * (run > 0.5f ? 1 : 2)) * Mathf.Lerp(4.5f, 7, run); if (neck != null) neck.localRotation = Quaternion.Euler(dip + nod + (Buck > 0.01f ? 26 * Buck : 0), Mathf.Clamp(turn * 0.12f, -16, 16), 0);
            if (tail != null) tail.localRotation = Quaternion.Euler(run * 46 + (Buck > 0.01f ? 40 : 0) + Mathf.Sin(ring) * 5, 0, Mathf.Sin(Time.time * (1.1f + run * 6) + transform.position.z) * (9 + run * 6)); if (Rider != null) Pose(dt);
        }

        static readonly float[] Trot = { 0, 0.5f, 0.5f, 0 }, Run = { 0, 0.38f, 0.13f, 0.52f };      // hind left, front left, hind right, front right

        void Step(Leg l, int i, float trot, float run, float stride, float stand, float before, float dt)
        {
            float Blend(float a, float b, float t) => a + Mathf.DeltaAngle(a * 360, b * 360) / 360 * t; float off = Blend(Blend(l.Phase, Trot[i], trot), Run[i], run), p = Mathf.Repeat(phase + off, 1), len = l.Upper + l.Lower, reach = Mathf.Min(stride * stand / 2, len * 0.62f), z, up; bool still = pace < 0.12f;
            if (still) { z = 0; up = 0; }
            else if (p < stand) { z = Mathf.Lerp(reach, -reach, p / stand); up = 0; }
            else { float q = (p - stand) / (1 - stand), e = q * q * (3 - 2 * q); z = Mathf.Lerp(-reach, reach, e); up = Mathf.Sin(q * Mathf.PI) * Mathf.Lerp(0.09f, 0.3f, Mathf.Max(trot * 0.6f, run)) * len; }
            // A hoof comes down: that's the sound.
            float at = Mathf.Repeat(before + off, 1); if (!still && Loud > 0.01f && at > 0.7f && p < 0.3f) Life.PlayClip(Sound("hoof_" + Random.Range(0, 8)), Loud * Mathf.Lerp(0.35f, 0.8f, Mathf.InverseLerp(1, 11, pace)));
            float drop = len - 0.015f - up; if (Buck > 0.01f) { float a = BuckAt * Mathf.PI * 2, k = Mathf.Sin(a) * Buck; if (l.Hind) { z = k > 0 ? -k * len * 0.85f : k * -0.2f; drop = len * (1 - Mathf.Max(0, k) * 0.35f); } else { z = k < 0 ? -k * len * 0.4f : -k * 0.25f; drop = len * (1 - Mathf.Max(0, -k) * 0.35f); } }
            if (Rear > 4 && !l.Hind) { float k = Mathf.InverseLerp(4, 34, Rear); z = Mathf.Lerp(z, 0.34f + Mathf.Sin(Time.time * 9 + i) * 0.09f, k); drop = Mathf.Lerp(drop, len * 0.58f, k); }
            // Two bones to that spot. A front knee points forward, a hock back.
            float d = Mathf.Clamp(Mathf.Sqrt(z * z + drop * drop), Mathf.Abs(l.Upper - l.Lower) + 0.02f, len - 0.002f), toward = Mathf.Atan2(z, drop), A = Mathf.Acos(Mathf.Clamp((l.Upper * l.Upper + d * d - l.Lower * l.Lower) / (2 * l.Upper * d), -1, 1)), B = Mathf.Acos(Mathf.Clamp((l.Lower * l.Lower + d * d - l.Upper * l.Upper) / (2 * l.Lower * d), -1, 1)); float side = l.Hind ? -1 : 1, first = toward + side * A, second = toward - side * B;
            l.Hip.localRotation = Quaternion.Euler(-first * Mathf.Rad2Deg + (l.Hind ? Rear : 0), 0, 0); l.Knee.localRotation = Quaternion.Euler(-(second - first) * Mathf.Rad2Deg, 0, 0);
        }
    }
}
