using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Horses and cattle with real shapes: round muscle under one smooth coat, drawn as a few long soft surfaces instead of pipes.
    /// Nose along +z, hooves on the ground. Town.Horse and the longhorns use these; the ones you ride are in Beast.cs.
    public static class Livestock
    {
        /// Hair hardly shines: with more, a flank mirrors the sidewalk and a black mane the sky.
        public static Func<string, float, Material> Paint = (hex, gloss) => Shapes.Mat(Shapes.Hex(hex), gloss < 0.4f ? 0.04f : gloss < 0.6f ? 0.2f : gloss * 0.7f);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// One ring of a limb: its middle, half its width, half its height, all in the animal's own meters.
        public struct Ring { public Vector3 At; public float W, H; public Ring(float y, float z, float w, float h, float x = 0) { At = new Vector3(x, y, z); W = w; H = h; } }
        static Ring R(float y, float z, float w, float h, float x = 0) => new Ring(y, z, w, h, x);

        /// A soft surface through the rings, more rings put in between on a curve. pick says which cells get drawn (by how far along, and how
        /// far round: 0 is the side, 0.25 the top).
        public static void Limb(Kit k, Material m, Func<Vector3, Vector3> to, IList<Ring> r, int round = 12, int sub = 1, Vector3? across = null, Func<float, float, bool> pick = null, float puff = 1)
        {
            int n = (r.Count - 1) * sub + 1; var side = across ?? Vector3.right; var mid = new Vector3[n]; var w = new float[n]; var h = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Min(i / sub, r.Count - 2); float t = (i - a * sub) / (float)sub; Ring p = r[Mathf.Max(0, a - 1)], q = r[a], s = r[a + 1], u = r[Mathf.Min(r.Count - 1, a + 2)];
                float C(float x0, float x1, float x2, float x3) => 0.5f * (2 * x1 + (x2 - x0) * t + (2 * x0 - 5 * x1 + 4 * x2 - x3) * t * t + (3 * x1 - x0 - 3 * x2 + x3) * t * t * t);
                mid[i] = V(C(p.At.x, q.At.x, s.At.x, u.At.x), C(p.At.y, q.At.y, s.At.y, u.At.y), C(p.At.z, q.At.z, s.At.z, u.At.z)); w[i] = Mathf.Max(0.001f, C(p.W, q.W, s.W, u.W)) * puff; h[i] = Mathf.Max(0.001f, C(p.H, q.H, s.H, u.H)) * puff;
            }
            var g = new Vector3[n, round + 1]; var nn = new Vector3[n, round + 1]; var uv = new Vector2[n, round + 1]; float run = 0;
            for (int i = 0; i < n; i++)
            {
                var along = (mid[Mathf.Min(n - 1, i + 1)] - mid[Mathf.Max(0, i - 1)]).normalized; var up = Vector3.Cross(along, side).normalized; if (i > 0) run += (mid[i] - mid[i - 1]).magnitude;
                for (int j = 0; j <= round; j++) { float a = j * Mathf.PI * 2 / round; g[i, j] = mid[i] + side * (Mathf.Cos(a) * w[i]) + up * (Mathf.Sin(a) * h[i]); uv[i, j] = new Vector2(j / (float)round, run); }
            }
            // The light follows the curve both ways.
            for (int i = 0; i < n; i++) for (int j = 0; j <= round; j++) { int a = Mathf.Max(0, i - 1), b = Mathf.Min(n - 1, i + 1), c = j == 0 ? round - 1 : j - 1, d = j == round ? 1 : j + 1; var v = Vector3.Cross(g[i, d] - g[i, c], g[b, j] - g[a, j]) * 1e4f; var o = g[i, j] - mid[i]; if (v.sqrMagnitude < 1e-8f) v = o; if (Vector3.Dot(v, o) < 0) v = -v; nn[i, j] = v.normalized; }
            int e = n / 2; bool flip = Vector3.Dot(Vector3.Cross(g[e, 1] - g[e, 0], g[e - 1, 0] - g[e, 0]), nn[e, 0]) > 0;
            var origin = to(Vector3.zero); for (int i = 0; i < n; i++) for (int j = 0; j <= round; j++) { nn[i, j] = (to(nn[i, j]) - origin).normalized; g[i, j] = to(g[i, j]); }
            if (!flip) { g = Back(g); nn = Back(nn); uv = Back(uv); }
            k.Skin(m, g, nn, uv, 0, n - 1, 0, round, pick == null ? (Func<int, int, bool>)null : (i, j) => pick((flip ? i + 0.5f : n - 1.5f - i) / (n - 1), (j + 0.5f) / round));
        }
        static T[,] Back<T>(T[,] a) { int w = a.GetLength(0), h = a.GetLength(1); var b = new T[w, h]; for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) b[w - 1 - i, j] = a[i, j]; return b; }

        /// Rings along a straight head: how far from the poll, half width, half height.
        static Ring[] HeadRings(Vector3 poll, Vector3 way, (float d, float w, float h, float drop)[] r) { way.Normalize(); var up = Vector3.Cross(way, Vector3.right); if (up.y < 0) up = -up; var o = new Ring[r.Length]; for (int i = 0; i < r.Length; i++) { var p = poll + way * r[i].d - up * r[i].drop; o[i] = new Ring(p.y, p.z, r[i].w, r[i].h); } return o; }

        /// A mammoth: shaggy, high in the shoulder, with long tusks that curl up. 'sink' is how deep it stands in the tar; about 3.4 m tall at s = 1.
        public static void Mammoth(Kit k, Vector3 at, float yaw, float sink, float s, int seed)
        {
            float si = Mathf.Sin(yaw * Mathf.Deg2Rad), co = Mathf.Cos(yaw * Mathf.Deg2Rad); Vector3 To(Vector3 p) { p = new Vector3(p.x, p.y - sink, p.z) * s; return at + new Vector3(p.x * co + p.z * si, p.y, p.z * co - p.x * si); }
            var coat = Paint("#5E4029", 0.1f); var dark = Paint("#46301F", 0.1f); var hide = Paint("#3A2A20", 0.2f); var ivory = Paint("#EDE2C6", 0.6f); float Rnd(int i) { float v = Mathf.Sin(i * 12.9898f + seed * 7.13f) * 43758.547f; return v - Mathf.Floor(v); }
            Limb(k, coat, To, new[] { R(1.85f, -1.98f, 0.05f, 0.08f), R(1.86f, -1.9f, 0.42f, 0.46f), R(1.9f, -1.5f, 0.8f, 0.82f), R(2.02f, -0.8f, 0.98f, 0.96f), R(2.2f, 0, 1.02f, 1.06f), R(2.45f, 0.65f, 0.94f, 1.12f), R(2.52f, 1.15f, 0.72f, 0.95f), R(2.55f, 1.55f, 0.5f, 0.7f) }, 18, 2);
            Limb(k, coat, To, new[] { R(2.62f, 1.2f, 0.3f, 0.4f), R(2.8f, 1.5f, 0.54f, 0.68f), R(2.95f, 1.85f, 0.56f, 0.74f), R(2.78f, 2.2f, 0.47f, 0.62f), R(2.48f, 2.45f, 0.35f, 0.4f), R(2.2f, 2.6f, 0.27f, 0.3f) }, 16, 2); Limb(k, dark, To, new[] { R(3.52f, 1.55f, 0.1f, 0.05f), R(3.6f, 1.78f, 0.28f, 0.12f), R(3.5f, 2.02f, 0.2f, 0.1f), R(3.3f, 2.24f, 0.05f, 0.04f) }, 9);
            Limb(k, hide, To, new[] { R(2.4f, 2.48f, 0.27f, 0.28f), R(2.05f, 2.72f, 0.23f, 0.24f), R(1.6f, 2.86f, 0.19f, 0.2f), R(1.1f, 2.86f, 0.155f, 0.16f), R(0.68f, 2.8f, 0.125f, 0.13f), R(0.42f, 2.94f, 0.1f, 0.1f), R(0.48f, 3.16f, 0.075f, 0.075f), R(0.6f, 3.24f, 0.05f, 0.05f) }, 10, 3);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (var (z, top) in new[] { (-1.25f, 2.1f), (0.85f, 2.3f) }) { Limb(k, coat, To, new[] { R(top, z, 0.16f, 0.3f, e * 0.45f), R(1.55f, z, 0.36f, 0.46f, e * 0.58f), R(0.95f, z, 0.3f, 0.34f, e * 0.6f), R(0.45f, z + 0.02f, 0.25f, 0.27f, e * 0.6f), R(0.14f, z + 0.03f, 0.3f, 0.33f, e * 0.6f), R(0, z + 0.03f, 0.3f, 0.33f, e * 0.6f) }, 12, 2); for (int i = 0; i < 4; i++) Ball(k, ivory, To, new Vector3(e * 0.6f + (i - 1.5f) * 0.13f, 0.07f, z + 0.35f - Mathf.Abs(i - 1.5f) * 0.05f), 0.055f); }
                // Tusks out of the jaw, down, out and up again until they nearly meet.
                Limb(k, ivory, To, new[] { R(2.28f, 2.3f, 0.12f, 0.12f, e * 0.26f), R(1.85f, 2.75f, 0.125f, 0.125f, e * 0.42f), R(1.42f, 3.15f, 0.115f, 0.115f, e * 0.66f), R(1.2f, 3.6f, 0.1f, 0.1f, e * 0.82f), R(1.35f, 4, 0.08f, 0.08f, e * 0.74f), R(1.72f, 4.22f, 0.055f, 0.055f, e * 0.5f), R(2, 4.22f, 0.012f, 0.012f, e * 0.34f) }, 10, 3);
                Limb(k, dark, To, new[] { R(3, 1.72f, 0.02f, 0.1f, e * 0.52f), R(2.88f, 1.66f, 0.05f, 0.2f, e * 0.66f), R(2.6f, 1.6f, 0.045f, 0.2f, e * 0.72f), R(2.36f, 1.6f, 0.02f, 0.06f, e * 0.7f) }, 8, 2); Ball(k, Paint("#120C09", 0.9f), To, new Vector3(e * 0.43f, 2.78f, 2.3f), 0.05f);
                // Long hair down both sides, off the head and along the legs.
                for (int i = 0; i < 34; i++) { float z = -1.85f + i * 0.095f, w = 0.9f - Mathf.Abs(z + 0.1f) * 0.16f, y = 1.72f + (z > 0 ? z * 0.14f : 0); Lock(k, i % 3 == 0 ? dark : coat, To, new Vector3(e * w, y, z), new Vector3(e * (w - 0.1f), y - 0.72f - Rnd(i) * 0.28f, z - 0.05f + Rnd(i + 50) * 0.1f), 0.09f); } for (int i = 0; i < 8; i++) Lock(k, dark, To, new Vector3(e * 0.42f, 2.5f, 1.5f + i * 0.1f), new Vector3(e * 0.38f, 1.85f - Rnd(i + 90) * 0.2f, 1.5f + i * 0.1f), 0.08f);
            }
            Lock(k, dark, To, new Vector3(0, 2.05f, -1.95f), new Vector3(0.05f, 1.05f, -2.12f), 0.08f);
        }

        // ---------- Horses ----------

        public static readonly Ring[] HorseBody = { R(1.30f, -1.03f, 0.03f, 0.05f), R(1.29f, -1.00f, 0.13f, 0.16f), R(1.265f, -0.87f, 0.235f, 0.27f), R(1.25f, -0.64f, 0.29f, 0.31f), R(1.215f, -0.36f, 0.285f, 0.29f), R(1.165f, -0.02f, 0.30f, 0.315f), R(1.165f, 0.3f, 0.285f, 0.345f), R(1.215f, 0.54f, 0.25f, 0.35f), R(1.22f, 0.74f, 0.205f, 0.27f), R(1.21f, 0.87f, 0.12f, 0.17f), R(1.21f, 0.92f, 0.02f, 0.04f) };
        static readonly (float, float, float, float)[] HorseHead = { (-0.06f, 0.03f, 0.03f, 0.02f), (-0.02f, 0.075f, 0.085f, 0.02f), (0.1f, 0.098f, 0.135f, 0.045f), (0.22f, 0.092f, 0.132f, 0.045f), (0.36f, 0.074f, 0.098f, 0.025f), (0.5f, 0.06f, 0.076f, 0.014f), (0.6f, 0.061f, 0.07f, 0.014f), (0.67f, 0.05f, 0.052f, 0.016f), (0.7f, 0.012f, 0.014f, 0.02f) };
        /// The leg from above the joint down, for the left or the right (x).
        public static Ring[] HorseFront(float x) => new[] { R(1.34f, 0.5f, 0.02f, 0.06f, x * 0.75f), R(1.26f, 0.53f, 0.07f, 0.14f, x * 0.9f), R(1.13f, 0.56f, 0.088f, 0.155f, x), R(0.97f, 0.585f, 0.08f, 0.115f, x), R(0.79f, 0.59f, 0.06f, 0.076f, x), R(0.64f, 0.592f, 0.05f, 0.056f, x), R(0.55f, 0.6f, 0.055f, 0.06f, x), R(0.47f, 0.594f, 0.043f, 0.045f, x), R(0.28f, 0.59f, 0.033f, 0.039f, x), R(0.17f, 0.592f, 0.041f, 0.047f, x), R(0.1f, 0.618f, 0.035f, 0.04f, x), R(0.06f, 0.63f, 0.042f, 0.046f, x) };
        public static Ring[] HorseHind(float x) => new[] { R(1.44f, -0.7f, 0.02f, 0.08f, x * 0.6f), R(1.34f, -0.7f, 0.085f, 0.2f, x * 0.84f), R(1.18f, -0.68f, 0.115f, 0.225f, x * 0.96f), R(0.99f, -0.66f, 0.1f, 0.165f, x), R(0.82f, -0.69f, 0.07f, 0.1f, x), R(0.68f, -0.77f, 0.052f, 0.068f, x), R(0.585f, -0.83f, 0.05f, 0.066f, x), R(0.5f, -0.825f, 0.043f, 0.052f, x), R(0.3f, -0.79f, 0.035f, 0.042f, x), R(0.17f, -0.77f, 0.042f, 0.048f, x), R(0.1f, -0.745f, 0.036f, 0.041f, x), R(0.06f, -0.735f, 0.043f, 0.047f, x) };
        static Ring[] Hoof(float x, float z) => new[] { R(0.085f, z - 0.004f, 0.01f, 0.01f, x), R(0.08f, z - 0.003f, 0.047f, 0.05f, x), R(0.002f, z + 0.016f, 0.06f, 0.07f, x) };

        public static string DarkHair(int seed, string coat) => seed % 4 == 3 || coat == "#C9A25A" ? "#DCD2BE" : "#1B1512";

        /// The head with its eyes, ears, nostrils and whatever white it has on its face.
        static void HeadOfHorse(Kit k, Func<Vector3, Vector3> to, Vector3 poll, Vector3 way, string hex, string hair, int seed)
        {
            var coat = Paint(hex, 0.36f); var dark = Paint(hair, 0.3f); var eye = Paint("#120C09", 0.9f); var skin = Paint("#3A2C28", 0.3f); var rings = HeadRings(poll, way, HorseHead); way.Normalize(); var up = Vector3.Cross(way, Vector3.right); if (up.y < 0) up = -up; bool muzzle = seed % 3 != 2, blaze = seed % 2 == 1;
            bool Nose(float t) => muzzle && t > 0.74f; bool White(float t, float j) => blaze && j > 0.17f && j < 0.33f && t > 0.2f && t < 0.9f; Limb(k, coat, to, rings, 12, 2, null, (t, j) => !Nose(t) && !White(t, j)); if (muzzle) Limb(k, skin, to, rings, 12, 2, null, (t, j) => Nose(t) && !White(t, j)); if (blaze) Limb(k, Paint("#EFEAE0", 0.3f), to, rings, 12, 2, null, White);
            foreach (int e in new[] { -1, 1 })
            {
                var x = V(e, 0, 0); Vector3 b = poll + up * 0.075f + x * 0.055f - way * 0.02f, tip = b + up * 0.15f + x * 0.02f + way * 0.015f; Ring P(Vector3 a, float w, float h) => new Ring(a.y, a.z, w, h, a.x); Limb(k, coat, to, new[] { P(b - up * 0.03f, 0.03f, 0.03f), P(b + up * 0.03f, 0.036f, 0.026f), P(Vector3.Lerp(b, tip, 0.62f), 0.027f, 0.018f), P(tip, 0.004f, 0.004f) }, 7);
                var at = poll + way * 0.19f + x * 0.088f + up * 0.028f; Ball(k, eye, to, at, 0.024f); Ball(k, coat, to, at + up * 0.014f - x * 0.008f, 0.03f); Ball(k, Paint("#17100D", 0.2f), to, poll + way * 0.625f + x * 0.046f + up * 0.006f, 0.016f);
            }
            // The forelock between the ears.
            for (int i = 0; i < 3; i++) Lock(k, dark, to, poll + up * 0.1f + V((i - 1) * 0.02f, 0, 0), poll + up * 0.1f + way * 0.13f + V((i - 1) * 0.035f, 0, 0), 0.03f);
        }
        static void Ball(Kit k, Material m, Func<Vector3, Vector3> to, Vector3 at, float r) => Limb(k, m, to, new[] { R(at.y, at.z - r, r * 0.1f, r * 0.1f, at.x), R(at.y, at.z - r * 0.6f, r * 0.8f, r * 0.8f, at.x), R(at.y, at.z, r, r, at.x), R(at.y, at.z + r * 0.6f, r * 0.8f, r * 0.8f, at.x), R(at.y, at.z + r, r * 0.1f, r * 0.1f, at.x) }, 6);
        /// A lock of hair from a down to b, thin and flat, ending in a point.
        static void Lock(Kit k, Material m, Func<Vector3, Vector3> to, Vector3 a, Vector3 b, float w) { Ring P(float t, float s) { var p = Vector3.Lerp(a, b, t); return new Ring(p.y, p.z, w * s, w * s * 0.45f, p.x); } Limb(k, m, to, new[] { P(-0.05f, 0.5f), P(0.25f, 1), P(0.7f, 0.8f), P(1, 0.06f) }, 5, 1, Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z) * 1.5f ? Vector3.forward : Vector3.right); }

        /// The neck and its mane. from/to are rings, so a grazing neck and a proud one both work.
        static void NeckOfHorse(Kit k, Func<Vector3, Vector3> to, Ring[] neck, string hex, string hair, int seed)
        {
            Limb(k, Paint(hex, 0.36f), to, neck, 12, 2); var dark = Paint(hair, 0.3f); int side = seed % 2 == 0 ? 1 : -1;
            for (int i = 0; i < 12; i++)
            {
                float t = 0.34f + i / 11f * 0.63f, f = t * (neck.Length - 1); int a = Mathf.Min((int)f, neck.Length - 2); f -= a; var p = Vector3.Lerp(neck[a].At, neck[a + 1].At, f); float h = Mathf.Lerp(neck[a].H, neck[a + 1].H, f), w = Mathf.Lerp(neck[a].W, neck[a + 1].W, f); var along = (neck[a + 1].At - neck[a].At).normalized; var up = Vector3.Cross(along, Vector3.right); if (up.y < 0) up = -up;
                var crest = p + up * (h + 0.012f); var mid = p + up * (h * 0.55f) + V(side * (w * 0.95f + 0.012f), 0, 0); var end = mid + V(side * 0.014f, -0.13f - i * 7 % 4 * 0.02f, 0); Ring P(Vector3 q, float s, float d) => new Ring(q.y, q.z, s, d, q.x); Limb(k, dark, to, new[] { P(crest - V(side * 0.03f, 0.02f, 0), 0.05f, 0.012f), P(crest, 0.066f, 0.02f), P(mid, 0.064f, 0.016f), P(end, 0.01f, 0.006f) }, 5, 1, (along - Vector3.right * along.x).normalized);
            }
        }

        static void TailOfHorse(Kit k, Func<Vector3, Vector3> to, Material dark, Vector3 root, float sway) => Limb(k, dark, to, new[] { R(root.y + 0.02f, root.z + 0.06f, 0.03f, 0.03f), R(root.y, root.z - 0.04f, 0.042f, 0.042f), R(root.y - 0.12f, root.z - 0.11f, 0.062f, 0.055f, sway * 0.2f), R(root.y - 0.42f, root.z - 0.14f, 0.082f, 0.062f, sway * 0.6f), R(root.y - 0.72f, root.z - 0.12f, 0.066f, 0.05f, sway), R(root.y - 0.95f, root.z - 0.09f, 0.008f, 0.008f, sway) }, 9, 2);

        /// A whole horse in one place. tack: a saddle on a blanket, and a bridle.
        public static void Horse(Kit k, Vector3 at, float yaw, string hex, bool grazing, int seed, bool tack)
        {
            var q = Quaternion.Euler(0, yaw, 0); float s = 0.97f + seed % 4 * 0.02f; Vector3 To(Vector3 p) => at + q * (p * s); string hair = DarkHair(seed, hex); var coat = Paint(hex, 0.36f); var dark = Paint(hair, 0.3f); var white = Paint("#EFEAE0", 0.3f); var hoof = Paint("#2B2521", 0.45f);
            Limb(k, coat, To, HorseBody, 16, 2); int n = 0;
            foreach (int e in new[] { -1, 1 }) foreach (bool hind in new[] { true, false })
            {
                float x = e * (hind ? 0.155f : 0.14f); var leg = hind ? HorseHind(x) : HorseFront(x); n++; bool sock = (seed * 5 + n * 3) % 7 < 2, black = hair == "#1B1512" && seed % 3 == 0; float shift = !hind ? 0 : e > 0 == (seed % 2 == 0) ? 0.05f : -0.04f; for (int i = 6; i < leg.Length; i++) leg[i].At.z += shift * (i - 5) / 6f;
                Limb(k, coat, To, leg, 9, 1, null, (t, j) => !(sock || black) || t < (black && !sock ? 0.54f : 0.71f)); if (sock || black) Limb(k, sock ? white : dark, To, leg, 9, 1, null, (t, j) => t >= (black && !sock ? 0.54f : 0.71f)); Limb(k, hoof, To, Hoof(x, leg[11].At.z), 9);
            }
            Ring[] neck = grazing ? new[] { R(1.18f, 0.2f, 0.2f, 0.29f), R(1.22f, 0.46f, 0.19f, 0.31f), R(1.16f, 0.74f, 0.14f, 0.24f), R(0.98f, 1.0f, 0.1f, 0.18f), R(0.74f, 1.2f, 0.082f, 0.14f), R(0.6f, 1.28f, 0.07f, 0.11f) } : new[] { R(1.16f, 0.2f, 0.2f, 0.29f), R(1.25f, 0.44f, 0.19f, 0.31f), R(1.42f, 0.66f, 0.14f, 0.255f), R(1.64f, 0.84f, 0.1f, 0.185f), R(1.84f, 0.98f, 0.082f, 0.14f), R(1.95f, 1.06f, 0.068f, 0.1f) };
            Vector3 poll = grazing ? V(0, 0.62f, 1.3f) : V(0, 2.0f, 1.06f), way = grazing ? V(0, -0.9f, 0.3f) : V(0, -0.72f, 0.7f); NeckOfHorse(k, To, neck, hex, hair, seed); HeadOfHorse(k, To, poll, way, hex, hair, seed); TailOfHorse(k, To, dark, V(0, 1.44f, -0.96f), (seed % 3 - 1) * 0.06f); if (tack) Tack(k, To, poll, way.normalized, seed);
        }

        static void Tack(Kit k, Func<Vector3, Vector3> to, Vector3 poll, Vector3 way, int seed)
        {
            var hide = Paint("#7A4A2A", 0.45f); var strap = Paint("#3B2416", 0.45f); var steel = Paint("#C9CDD2", 0.8f); var blanket = Paint(new[] { "#A8352B", "#2F5F7A", "#3F6A48" }[seed % 3], 0.1f); bool Top(float j, float lo) => j > lo && j < 0.5f - lo;
            Limb(k, blanket, to, new[] { R(1.2f, -0.42f, 0.293f, 0.3f), R(1.18f, -0.2f, 0.305f, 0.315f), R(1.17f, 0.1f, 0.306f, 0.335f), R(1.19f, 0.3f, 0.296f, 0.352f) }, 16, 1, null, (t, j) => Top(j, -0.03f) || j > 0.93f, 1.09f);
            Limb(k, hide, to, new[] { R(1.2f, -0.32f, 0.294f, 0.302f), R(1.18f, -0.1f, 0.306f, 0.322f), R(1.18f, 0.2f, 0.302f, 0.345f) }, 16, 1, null, (t, j) => Top(j, 0.03f), 1.13f); Limb(k, hide, to, new[] { R(1.64f, -0.38f, 0.15f, 0.02f), R(1.59f, -0.33f, 0.19f, 0.07f), R(1.53f, -0.2f, 0.17f, 0.06f), R(1.53f, 0.02f, 0.13f, 0.06f), R(1.56f, 0.17f, 0.13f, 0.06f), R(1.6f, 0.23f, 0.05f, 0.02f) }, 10, 2); Limb(k, strap, to, new[] { R(1.57f, 0.17f, 0.024f, 0.024f), R(1.68f, 0.21f, 0.02f, 0.02f), R(1.7f, 0.22f, 0.042f, 0.042f), R(1.725f, 0.23f, 0.03f, 0.03f) }, 8);
            foreach (int e in new[] { -1, 1 }) { Limb(k, hide, to, new[] { R(1.36f, 0, 0.012f, 0.09f, e * 0.3f), R(1.1f, 0.03f, 0.014f, 0.085f, e * 0.34f), R(0.92f, 0.05f, 0.012f, 0.05f, e * 0.34f) }, 7); k.Tube(strap, to(V(e * 0.34f, 0.92f, 0.0f)), to(V(e * 0.34f, 0.74f, -0.02f)), 0.012f, 5); k.Tube(strap, to(V(e * 0.34f, 0.92f, 0.1f)), to(V(e * 0.34f, 0.74f, 0.12f)), 0.012f, 5); k.Tube(steel, to(V(e * 0.34f, 0.74f, -0.03f)), to(V(e * 0.34f, 0.74f, 0.13f)), 0.02f, 7); var x = V(e, 0, 0); var ring = poll + way * 0.56f + x * 0.066f; k.Tube(strap, to(poll + x * 0.088f + way * 0.02f), to(poll + way * 0.3f + x * 0.09f), 0.011f, 5); k.Tube(strap, to(poll + way * 0.3f + x * 0.09f), to(ring), 0.011f, 5); k.Tube(strap, to(ring), to(V(e * 0.18f, 1.46f, 0.66f)), 0.009f, 5); k.Tube(strap, to(V(e * 0.18f, 1.46f, 0.66f)), to(V(e * 0.03f, 1.67f, 0.24f)), 0.009f, 5); }
            var upw = Vector3.Cross(way, Vector3.right); if (upw.y < 0) upw = -upw; foreach (float d in new[] { 0.1f, 0.47f }) { float w = d < 0.3f ? 0.1f : 0.07f, h = d < 0.3f ? 0.1f : 0.078f; for (int i = 0; i < 6; i++) { Vector3 O(float a) => poll + way * d + V(Mathf.Cos(a) * w * 1.05f, 0, 0) + upw * (Mathf.Sin(a) * h); k.Tube(strap, to(O(i * Mathf.PI / 6)), to(O((i + 1) * Mathf.PI / 6)), 0.011f, 5); } }
        }

        // ---------- Cattle ----------

        public static readonly Ring[] CowBody = { R(1.15f, -1.02f, 0.03f, 0.05f), R(1.13f, -0.99f, 0.18f, 0.2f), R(1.1f, -0.84f, 0.285f, 0.3f), R(1.075f, -0.55f, 0.335f, 0.345f), R(1.03f, -0.15f, 0.395f, 0.4f), R(1.03f, 0.22f, 0.375f, 0.4f), R(1.07f, 0.48f, 0.31f, 0.385f), R(1.06f, 0.68f, 0.235f, 0.31f), R(1.03f, 0.8f, 0.12f, 0.18f), R(1.03f, 0.84f, 0.02f, 0.04f) };
        public static Ring[] CowFront(float x) => new[] { R(1.24f, 0.46f, 0.02f, 0.07f, x * 0.8f), R(1.13f, 0.48f, 0.085f, 0.16f, x * 0.94f), R(0.95f, 0.51f, 0.1f, 0.155f, x), R(0.76f, 0.52f, 0.08f, 0.1f, x), R(0.6f, 0.52f, 0.06f, 0.07f, x), R(0.5f, 0.53f, 0.064f, 0.068f, x), R(0.4f, 0.52f, 0.046f, 0.05f, x), R(0.24f, 0.515f, 0.042f, 0.046f, x), R(0.15f, 0.52f, 0.052f, 0.055f, x), R(0.07f, 0.54f, 0.05f, 0.055f, x) };
        public static Ring[] CowHind(float x) => new[] { R(1.32f, -0.74f, 0.02f, 0.08f, x * 0.7f), R(1.21f, -0.74f, 0.1f, 0.2f, x * 0.9f), R(1.03f, -0.74f, 0.13f, 0.22f, x), R(0.85f, -0.74f, 0.1f, 0.15f, x), R(0.69f, -0.79f, 0.066f, 0.09f, x), R(0.57f, -0.85f, 0.058f, 0.072f, x), R(0.46f, -0.835f, 0.048f, 0.055f, x), R(0.26f, -0.81f, 0.043f, 0.048f, x), R(0.15f, -0.795f, 0.053f, 0.056f, x), R(0.07f, -0.775f, 0.05f, 0.055f, x) };
        static readonly (float, float, float, float)[] CowHead = { (-0.05f, 0.03f, 0.03f, 0), (0, 0.125f, 0.11f, 0), (0.13f, 0.13f, 0.13f, 0.015f), (0.27f, 0.1f, 0.108f, 0.01f), (0.4f, 0.086f, 0.088f, 0), (0.48f, 0.092f, 0.082f, 0.004f), (0.54f, 0.07f, 0.06f, 0.012f), (0.565f, 0.015f, 0.015f, 0.015f) };

        /// A point on the skin: how far along, how far round, and how far off it.
        static Vector3 On(IList<Ring> r, float t, float j, float off, out Vector3 mid)
        {
            float f = Mathf.Clamp01(t) * (r.Count - 1); int a = Mathf.Min((int)f, r.Count - 2); f -= a; Ring p = r[Mathf.Max(0, a - 1)], q = r[a], s = r[a + 1], u = r[Mathf.Min(r.Count - 1, a + 2)]; float C(float x0, float x1, float x2, float x3) => 0.5f * (2 * x1 + (x2 - x0) * f + (2 * x0 - 5 * x1 + 4 * x2 - x3) * f * f + (3 * x1 - x0 - 3 * x2 + x3) * f * f * f);
            mid = V(0, C(p.At.y, q.At.y, s.At.y, u.At.y), C(p.At.z, q.At.z, s.At.z, u.At.z)); float w = C(p.W, q.W, s.W, u.W) + off, h = C(p.H, q.H, s.H, u.H) + off, g = j * Mathf.PI * 2; return mid + V(Mathf.Cos(g) * w, Mathf.Sin(g) * h, 0);
        }
        /// A blotch of another color lying on the coat, its edge wandering in and out.
        static void Blotch(Kit k, Material m, Func<Vector3, Vector3> to, IList<Ring> body, float t, float j, float rt, float rj, int seed)
        {
            const int N = 18, M = 4; var g = new Vector3[M, N + 1]; var nn = new Vector3[M, N + 1]; var u = new Vector2[M, N + 1]; var o = to(Vector3.zero);
            for (int i = 0; i < M; i++) for (int n = 0; n <= N; n++) { float a = n % N * Mathf.PI * 2 / N, r = i / (M - 1f) * (1 + 0.2f * Mathf.Sin(a * 2 + seed) + 0.14f * Mathf.Sin(a * 3 + seed * 2.1f) + 0.07f * Mathf.Sin(a * 5 + seed)); var p = On(body, t + Mathf.Cos(a) * r * rt, j + Mathf.Sin(a) * r * rj, 0.012f, out var mid); g[i, n] = to(p); nn[i, n] = (to(p - mid) - o).normalized; u[i, n] = new Vector2(n, i); }
            if (Vector3.Dot(Vector3.Cross(g[1, 1] - g[1, 0], g[2, 0] - g[1, 0]), nn[1, 0]) < 0) { g = Back(g); nn = Back(nn); } k.Skin(m, g, nn, u, 0, M - 1, 0, N);
        }

        public static void Cow(Kit k, Vector3 at, float yaw, int seed, string hex, string spots, bool grazing, float horns)
        {
            var q = Quaternion.Euler(0, yaw, 0); float s = 0.97f + seed % 5 * 0.02f; Vector3 To(Vector3 p) => at + q * (p * s); var coat = Paint(hex, 0.2f); var patch = Paint(spots, 0.2f); Limb(k, coat, To, CowBody, 16, 2); if (seed % 3 != 1) for (int i = 0; i < 6; i++) Blotch(k, patch, To, CowBody, 0.24f + (i * 29 + seed * 17) % 53 / 100f, i / 6f + 0.04f * (seed % 5), 0.07f + (i * 7 + seed) % 4 * 0.022f, 0.07f + (i * 5 + seed) % 3 * 0.025f, seed * 3 + i);
            foreach (int e in new[] { -1, 1 }) foreach (bool hind in new[] { true, false }) { float x = e * 0.19f; var leg = hind ? CowHind(x) : CowFront(x); bool pale = seed % 2 == 0; Limb(k, coat, To, leg, 8, 1, null, (t, j) => !pale || t < 0.6f); if (pale) Limb(k, patch, To, leg, 8, 1, null, (t, j) => t >= 0.6f); Limb(k, Paint("#2B2420", 0.4f), To, new[] { R(0.085f, leg[9].At.z, 0.01f, 0.01f, x), R(0.08f, leg[9].At.z, 0.057f, 0.062f, x), R(0.002f, leg[9].At.z + 0.014f, 0.068f, 0.08f, x) }, 8); }
            var neck = grazing ? new[] { R(1.06f, 0.18f, 0.28f, 0.34f), R(1.09f, 0.42f, 0.25f, 0.34f), R(0.97f, 0.7f, 0.19f, 0.27f), R(0.78f, 0.95f, 0.14f, 0.2f), R(0.66f, 1.07f, 0.11f, 0.13f) } : new[] { R(1.06f, 0.18f, 0.28f, 0.34f), R(1.12f, 0.42f, 0.25f, 0.34f), R(1.2f, 0.7f, 0.19f, 0.27f), R(1.34f, 0.95f, 0.14f, 0.19f), R(1.4f, 1.04f, 0.11f, 0.13f) };
            Limb(k, coat, To, neck, 12, 2); HeadOfCow(k, To, grazing ? V(0, 0.68f, 1.06f) : V(0, 1.44f, 1.0f), grazing ? V(0, -0.92f, 0.4f) : V(0, -0.56f, 0.83f), hex, spots, seed, horns);
            k.Tube(coat, To(V(0, 1.28f, -0.97f)), To(V(0.02f, 0.72f, -1.08f)), 0.024f, 5, false); Limb(k, Paint("#2B2420", 0.2f), To, new[] { R(0.76f, -1.07f, 0.02f, 0.02f, 0.02f), R(0.62f, -1.09f, 0.05f, 0.05f, 0.02f), R(0.44f, -1.08f, 0.006f, 0.006f, 0.02f) }, 6);
        }

        static void HeadOfCow(Kit k, Func<Vector3, Vector3> to, Vector3 poll, Vector3 way, string hex, string spots, int seed, float horns)
        {
            way.Normalize(); var up = Vector3.Cross(way, Vector3.right); if (up.y < 0) up = -up; var coat = Paint(hex, 0.2f); var rings = HeadRings(poll, way, CowHead); bool face = seed % 3 == 0; var nose = Paint(hex == "#2A2422" || hex == "#2B2320" ? "#2E2624" : "#C39A8C", 0.35f); bool Nose(float t) => t > 0.72f; bool White(float t, float j) => face && j > 0.1f && j < 0.4f && !Nose(t); Limb(k, coat, to, rings, 12, 2, null, (t, j) => !Nose(t) && !White(t, j)); Limb(k, nose, to, rings, 12, 2, null, (t, j) => Nose(t)); if (face) Limb(k, Paint("#EFE6D6", 0.2f), to, rings, 12, 2, null, White); var eye = Paint("#120C09", 0.9f);
            foreach (int e in new[] { -1, 1 })
            {
                var x = V(e, 0, 0); Ring P(Vector3 a, float w, float h) => new Ring(a.y, a.z, w, h, a.x); var b = poll + x * 0.12f + up * 0.03f; Limb(k, coat, to, new[] { P(b - x * 0.03f, 0.026f, 0.026f), P(b + x * 0.07f - up * 0.02f, 0.055f, 0.03f), P(b + x * 0.16f - up * 0.05f, 0.05f, 0.022f), P(b + x * 0.23f - up * 0.07f, 0.006f, 0.006f) }, 7, 1, Vector3.forward);
                var at = poll + way * 0.17f + x * 0.122f + up * 0.03f; Ball(k, eye, to, at, 0.026f); Ball(k, coat, to, at + up * 0.016f - x * 0.01f, 0.032f); Ball(k, Paint("#2A1B18", 0.3f), to, poll + way * 0.525f + x * 0.05f + up * 0.02f, 0.018f);
                if (horns <= 0) continue; var a0 = poll + up * 0.08f + x * 0.07f; Limb(k, Paint("#E7DDC6", 0.5f), to, new[] { P(a0, 0.05f, 0.05f), P(a0 + x * horns * 0.3f + up * 0.02f, 0.045f, 0.045f), P(a0 + x * horns * 0.62f + up * 0.05f + way * 0.03f, 0.036f, 0.036f), P(a0 + x * horns * 0.85f + up * 0.16f + way * 0.05f, 0.025f, 0.025f) }, 8, 2, Vector3.forward); Limb(k, Paint("#4A3B2C", 0.5f), to, new[] { P(a0 + x * horns * 0.84f + up * 0.155f + way * 0.05f, 0.0255f, 0.0255f), P(a0 + x * horns * 0.95f + up * 0.26f + way * 0.06f, 0.014f, 0.014f), P(a0 + x * horns + up * 0.34f + way * 0.065f, 0.002f, 0.002f) }, 8, 1, Vector3.forward);
            }
            // Curls on the forehead.
            for (int i = 0; i < 3; i++) Lock(k, Paint(spots, 0.15f), to, poll + up * 0.1f + V((i - 1) * 0.05f, 0, 0), poll + up * 0.1f + way * 0.12f + V((i - 1) * 0.055f, 0, 0), 0.036f);
        }
    }
}
