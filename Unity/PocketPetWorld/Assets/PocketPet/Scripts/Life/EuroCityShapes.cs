using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Parts for buildings that aren't boxes: walls round any outline, spheres, stepped gables, painted walls, and lifts
    /// you ride to a roof or a viewing floor.
    public abstract partial class EuroCity
    {
        /// The wall round an outline (local x, z, counterclockwise from above), from y0 to y1.
        protected void Outline(Kit k, Material m, IList<Vector2> p, float y0, float y1, float uv = 0.3f)
        { for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; k.Face(m, P(a.x, y0, a.y), P(a.x, y1, a.y), P(b.x, y1, b.y), P(b.x, y0, b.y), Vector2.one * uv); } }

        /// A flat roof over an outline every corner of which can be seen from its middle.
        protected void Lid(Kit k, Material m, IList<Vector2> p, float y, bool under = false)
        {
            Vector2 c = Vector2.zero; foreach (var q in p) c += q / p.Count; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; k.Tri(m, P(c.x, y, c.y), P(b.x, y, b.y), P(a.x, y, a.y), c * 0.3f, b * 0.3f, a * 0.3f); if (under) k.Tri(m, P(c.x, y, c.y), P(a.x, y, a.y), P(b.x, y, b.y), c * 0.3f, a * 0.3f, b * 0.3f); }
        }

        /// The outline made bigger (or smaller) from its middle by so many meters.
        protected static List<Vector2> Grown(IList<Vector2> p, float by) { Vector2 c = Vector2.zero; foreach (var q in p) c += q / p.Count; var l = new List<Vector2>(); foreach (var q in p) { var d = q - c; l.Add(c + d.normalized * (d.magnitude + by)); } return l; }

        /// Stops you where an outline's walls are, in strips.
        protected void SolidShape(IList<Vector2> p, float step = 1, float top = 1e6f)
        {
            float lo = float.MaxValue, hi = float.MinValue; foreach (var q in p) { lo = Mathf.Min(lo, q.y); hi = Mathf.Max(hi, q.y); } int n = Mathf.CeilToInt((hi - lo) / step); var cut = new List<float>();
            for (int i = 0; i < n; i++) { float z0 = Mathf.Lerp(lo, hi, i / (float)n), z1 = Mathf.Lerp(lo, hi, (i + 1f) / n), z = (z0 + z1) / 2; cut.Clear(); for (int j = 0; j < p.Count; j++) { var a = p[j]; var b = p[(j + 1) % p.Count]; if (a.y > z != b.y > z) cut.Add(Mathf.Lerp(a.x, b.x, (z - a.y) / (b.y - a.y))); } cut.Sort(); for (int j = 0; j + 1 < cut.Count; j += 2) if (top < 1e5f) L.Solid(L.R(cut[j], z0, cut[j + 1], z1), -1e6f, top); else Solid(cut[j], z0, cut[j + 1], z1); }
        }

        /// A ball, whole.
        protected static void Ball(Kit k, Material m, Vector3 at, float r, int sides = 28, int rings = 8) 
        {
            k.Dome(m, at, r, r, sides, rings); Vector3 V(int i, int j) { float a = i * Mathf.PI * 2 / sides, p = j * Mathf.PI / 2 / rings; return at + new Vector3(Mathf.Cos(a) * Mathf.Cos(p), -Mathf.Sin(p), Mathf.Sin(a) * Mathf.Cos(p)) * r; }
            for (int j = 0; j < rings; j++) for (int i = 0; i < sides; i++) k.Quad(m, V(i, j + 1), V(i, j), V(i + 1, j), V(i + 1, j + 1), new Vector2(i, j + 1) * 0.5f, new Vector2(i, j) * 0.5f, new Vector2(i + 1, j) * 0.5f, new Vector2(i + 1, j + 1) * 0.5f);
        }

        /// A gable like a flight of stairs over a front, from its eaves at y up, with a little arch on every step's edge.
        protected void StepGable(Kit k, Site s, Material wall, Material trim, float u, float half, float y, int steps, float rise = 1.3f, float deep = 0.6f)
        { for (int i = 0; i < steps; i++) { float w = half * (1 - i / (float)steps); s.Box(k, wall, u - w, u + w, y + i * rise, y + (i + 1) * rise, 0, deep); foreach (int e in new[] { -1, 1 }) { float a = u + e * w, b = u + e * (w - half / steps); s.Box(k, trim, Mathf.Min(a, b) - 0.08f, Mathf.Max(a, b) + 0.08f, y + (i + 1) * rise, y + (i + 1) * rise + 0.14f, -0.12f, deep + 0.12f); } } s.Box(k, trim, u - 0.25f, u + 0.25f, y + steps * rise, y + steps * rise + 1.1f, 0.05f, deep - 0.05f); }

        /// A whole house end wall painted like a page from a comic: skyline, a hero, a car, a word in a balloon. All drawn here.
        protected void Mural(Kit k, Site s, float u0, float u1, float y0, float y1, int seed, string word)
        {
            var r = new System.Random(seed); string[] sky = { "#8EC3D6", "#F4C95A", "#F2A08A", "#9FD0B0", "#C9B2E0" }, roofs = { "#C2473A", "#2F5D8A", "#E0702A", "#3E7A56", "#7A3F6E" }; float w = u1 - u0, h = y1 - y0; void At2(string hex, float a, float b, float c, float d, float o) => s.Box(k, M(hex, 0.1f), u0 + a * w, u0 + b * w, y0 + c * h, y0 + d * h, -0.05f - o, 0);
            At2("#F6F1E2", 0, 1, 0, 1, 0); At2(sky[r.Next(5)], 0.03f, 0.97f, 0.03f, 0.97f, 0.012f); for (int i = 0; i < 7; i++) { float a = 0.03f + i * 0.134f, t = 0.3f + (float)r.NextDouble() * 0.3f; At2(roofs[r.Next(5)], a, a + 0.134f, 0.03f, t, 0.024f); for (int j = 0; j < 3; j++) At2("#FFF1B8", a + 0.03f, a + 0.06f, t - 0.07f - j * 0.08f, t - 0.03f - j * 0.08f, 0.036f); } At2("#4A4E54", 0.03f, 0.97f, 0.03f, 0.13f, 0.036f);
            // Our hero, coat flying, and a small round car.
            float x = 0.3f + (float)r.NextDouble() * 0.12f; At2("#17191C", x - 0.03f, x - 0.005f, 0.1f, 0.26f, 0.06f); At2("#17191C", x + 0.015f, x + 0.04f, 0.1f, 0.26f, 0.06f); At2(roofs[(seed + 2) % 5], x - 0.055f, x + 0.065f, 0.24f, 0.47f, 0.072f); At2("#F0C8A0", x - 0.03f, x + 0.04f, 0.47f, 0.59f, 0.084f); At2("#E8902E", x - 0.04f, x + 0.045f, 0.57f, 0.63f, 0.096f); At2(roofs[(seed + 2) % 5], x - 0.12f, x - 0.05f, 0.4f, 0.45f, 0.084f);
            At2(roofs[(seed + 1) % 5], 0.58f, 0.86f, 0.12f, 0.24f, 0.06f); At2(roofs[(seed + 1) % 5], 0.65f, 0.79f, 0.24f, 0.33f, 0.06f); At2("#DDF0F4", 0.67f, 0.77f, 0.25f, 0.31f, 0.072f); foreach (float c in new[] { 0.64f, 0.8f }) { var o = s.W(u0 + c * w, y0 + 0.12f * h, 0); k.Tube(M("#17191C"), o, s.W(u0 + c * w, y0 + 0.12f * h, -0.15f), 0.06f * h, 16); }
            { var o = s.W(u0 + 0.68f * w, y0 + 0.78f * h, 0); foreach (var (rr, d, hex) in new[] { (0.135f, 0.09f, "#17191C"), (0.125f, 0.1f, "#FFFFFF") }) foreach (float c in new[] { -0.12f, 0, 0.12f }) k.Tube(M(hex, 0.1f), o + (s.W(c * w, 0, 0) - s.W(0, 0, 0)), o + (s.W(c * w, 0, -d) - s.W(0, 0, 0)), rr * h, 20); } Letters(s.W(u0 + 0.68f * w, y0 + 0.78f * h, -0.12f), 180 - s.Yaw, word, "#17191C", w * 0.3f, h * 0.09f);
        }

        /// A swan, floating.
        /// A peacock, white unless told otherwise, its tail up or trailing.
        protected void Peacock(float x, float z, float yaw, bool open, Material body = null, Material fan = null) { body ??= white; fan ??= body; Town.EuroThing(L, P(x, 0, z), 1.4f, 1.6f, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); k.Dome(body, p + Vector3.up * 0.34f, 0.2f, 0.32f, 8, 4); k.Tube(body, p + q * new Vector3(0, 0.55f, 0.12f), p + q * new Vector3(0, 0.92f, 0.22f), 0.07f, 6, true, 0.04f); k.Dome(body, p + q * new Vector3(0, 0.88f, 0.23f), 0.06f, 0.12f, 6, 3); foreach (int e in new[] { -1, 1 }) k.Tube(gold, p + q * new Vector3(e * 0.07f, 0, 0), p + q * new Vector3(e * 0.06f, 0.36f, 0), 0.015f, 4); if (open) for (int i = 0; i < 13; i++) { float a = (i - 6) * 0.22f; k.Tube(fan, p + q * new Vector3(0, 0.5f, -0.12f), p + q * new Vector3(Mathf.Sin(a) * 1.15f, 0.5f + Mathf.Cos(a) * 1.1f, -0.24f), 0.03f, 4, true, 0.1f); } else k.Tube(fan, p + q * new Vector3(0, 0.5f, -0.15f), p + q * new Vector3(0, 0.06f, -1.5f), 0.13f, 7, true, 0.2f); }); }
        protected void Swan(Vector3 at, float yaw) => Town.EuroThing(L, at, 1.2f, 1.2f, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); k.Dome(white, p, 0.36f, 0.34f, 8, 3); k.Box(white, p + q * new Vector3(0, 0.2f, -0.4f), new Vector3(0.3f, 0.16f, 0.5f), q * Quaternion.Euler(14, 0, 0), Vector2.one, true, true); Vector3 a = p + q * new Vector3(0, 0.2f, 0.26f), b = p + q * new Vector3(0, 0.62f, 0.44f), c = p + q * new Vector3(0, 0.84f, 0.36f), d = p + q * new Vector3(0, 0.8f, 0.6f); k.Tube(white, a, b, 0.08f, 6, true, 0.06f); k.Tube(white, b, c, 0.06f, 6); k.Tube(white, c, d, 0.07f, 6, true, 0.05f); k.Tube(M("#E8802A"), d, d + q * new Vector3(0, -0.05f, 0.12f), 0.035f, 5, true, 0.015f); });

        /// A horse and an open carriage for hire, the coachman's rug on the box.
        protected void Carriage(float x, float z, float yaw, string body, string coat)
        {
            Town.EuroThing(L, G(x, z), 4, 3, (k, p) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b, float c) => p + q * new Vector3(a, b, c); void Bx(Material m, float a, float b, float c, float sx, float sy, float sz, float tilt = 0) => k.Box(m, A(a, b, c), new Vector3(sx, sy, sz), q * Quaternion.Euler(tilt, 0, 0), Vector2.one, true, true); var h = M(coat, 0.3f); var mane = M("#1E1813", 0.1f); var c1 = M(body, 0.55f); var seat = M("#7A2A2A", 0.2f);
                k.Tube(h, A(0, 1.25f, 1.5f), A(0, 1.3f, 2.9f), 0.36f, 12, true, 0.4f); k.Dome(h, A(0, 1.27f, 1.5f), 0.37f, 0.36f, 12, 3); k.Tube(h, A(0, 1.4f, 2.85f), A(0, 2.05f, 3.4f), 0.24f, 10, true, 0.15f); k.Tube(h, A(0, 2.08f, 3.3f), A(0, 1.8f, 3.85f), 0.15f, 9, true, 0.09f); k.Tube(mane, A(0, 1.7f, 2.9f), A(0, 2.24f, 3.3f), 0.07f, 5); k.Tube(mane, A(0, 1.45f, 1.42f), A(0, 0.75f, 1.2f), 0.08f, 6, true, 0.03f); foreach (int e in new[] { -1, 1 }) { k.Cyl(h, A(e * 0.07f, 2.16f, 3.3f), 0.04f, 0.16f, 5, false, 0.5f, 0.01f); foreach (float v in new[] { 1.65f, 2.75f }) { k.Tube(h, A(e * 0.2f, 1.2f, v), A(e * 0.2f, 0.55f, v + 0.05f), 0.12f, 7, true, 0.07f); k.Tube(h, A(e * 0.2f, 0.55f, v + 0.05f), A(e * 0.2f, 0.06f, v), 0.06f, 6); k.Cyl(mane, A(e * 0.2f, 0, v), 0.085f, 0.1f, 7); } k.Tube(wood, A(e * 0.46f, 1.05f, 2.8f), A(e * 0.4f, 0.8f, 0.6f), 0.035f, 5); }
                Bx(c1, 0, 0.95f, -0.9f, 1.3f, 0.5f, 2); Bx(c1, 0, 1.35f, -1.85f, 1.3f, 0.7f, 0.12f, -8); Bx(seat, 0, 1.25f, -1.55f, 1.15f, 0.16f, 0.55f); Bx(seat, 0, 1.25f, -0.25f, 1.15f, 0.16f, 0.5f); Bx(c1, 0, 1.5f, 0.3f, 1, 0.5f, 0.4f); Bx(seat, 0, 1.8f, 0.3f, 1, 0.12f, 0.45f); k.Dome(M("#17191C", 0.15f), A(0, 1.55f, -1.95f), 0.72f, 0.75f, 12, 4); foreach (int e in new[] { -1, 1 }) { k.Dome(warm, A(e * 0.72f, 1.6f, 0.2f), 0.09f, 0.2f, 6, 2); foreach (var (v, r) in new[] { (-1.45f, 0.62f), (0.15f, 0.48f) }) { for (int i = 0; i < 14; i++) { Vector3 F(int t) => A(e * 0.78f, r + Mathf.Sin(t * Mathf.PI / 7) * r, v + Mathf.Cos(t * Mathf.PI / 7) * r); k.Tube(iron, F(i), F(i + 1), 0.035f, 5, false); if (i % 2 == 0) k.Tube(gold, A(e * 0.78f, r, v), F(i), 0.02f, 4, false); } } }
            }); var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var o = new Vector2(x + d.x * 0.7f, z + d.z * 0.7f); bool ax = Mathf.Abs(d.x) > 0.7f; Solid(o.x - (ax ? 2.8f : 0.85f), o.y - (ax ? 0.85f : 2.8f), o.x + (ax ? 2.8f : 0.85f), o.y + (ax ? 0.85f : 2.8f));
        }

        /// A stack of containers, or a row of them, painted in the shipping lines' colors.
        protected void Containers(float x, float z, bool alongX, int many, int seed)
        {
            string[] c = { "#A83A2E", "#2F5D8A", "#D98A2E", "#3E7A56", "#8E9499", "#6E2F4A", "#E3DFD2" }; var r = new System.Random(seed); for (int i = 0; i < many; i++) { int high = 1 + r.Next(4); float at = i * 2.7f; for (int j = 0; j < high; j++) { var m = Surf.Get("corrugated", c[r.Next(7)], 1) ?? M(c[r.Next(7)]); if (alongX) B(K(x + at, z), m, x + at, x + at + 2.44f, j * 2.6f, j * 2.6f + 2.55f, z, z + 12); else B(K(x, z + at), m, x, x + 12, j * 2.6f, j * 2.6f + 2.55f, z + at, z + at + 2.44f); } } if (alongX) Solid(x, z, x + many * 2.7f, z + 12); else Solid(x, z, x + 12, z + many * 2.7f);
        }

        /// A harbor crane on four legs, its long arm out over the water toward `side` (-1 west, 1 east).
        protected void Gantry(float x, float z, int side, string hex)
        {
            var k = K(x, z); var m = M(hex, 0.4f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Box(m, P(x + a * 9, 17, z + b * 8), new Vector3(1.3f, 34, 1.3f), 0, 0.5f, true, true); Solid(x + a * 9 - 1, z + b * 8 - 1, x + a * 9 + 1, z + b * 8 + 1); for (int i = 0; i < 2; i++) k.Cyl(iron, P(x + a * 9, 0, z + b * (6.6f + i * 2.8f)), 0.5f, 1, 8); } foreach (int b in new[] { -1, 1 }) { B(k, m, x - 9, x + 9, 12, 13.2f, z + b * 8 - 0.6f, z + b * 8 + 0.6f); k.Tube(m, P(x - 9, 13, z + b * 8), P(x + 9, 32, z + b * 8), 0.4f, 6); B(k, m, side > 0 ? x - 22 : x - 48, side > 0 ? x + 48 : x + 22, 34, 35.6f, z + b * 3.2f - 0.5f, z + b * 3.2f + 0.5f); k.Tube(iron, P(x, 56, z + b * 2), P(x + side * 44, 35.6f, z + b * 3.2f), 0.16f, 5); k.Tube(iron, P(x, 56, z + b * 2), P(x - side * 20, 35.6f, z + b * 3.2f), 0.16f, 5); foreach (int a in new[] { -1, 1 }) k.Tube(m, P(x + a * 4, 34, z + b * 5), P(x, 57, z + b * 2), 0.5f, 6); } foreach (int a in new[] { -1, 1 }) B(k, m, x + a * 9 - 0.6f, x + a * 9 + 0.6f, 32, 34, z - 8, z + 8); for (int i = 0; i < 10; i++) { float u = x + side * (-20 + i * 7); B(k, m, u - 0.3f, u + 0.3f, 34.2f, 35, z - 3.2f, z + 3.2f); } B(k, white, x - side * 16 - 4, x - side * 16 + 4, 35.6f, 39.6f, z - 3, z + 3); float c = x + side * 26; B(k, white, c - 1.4f, c + 1.4f, 31, 33.8f, z + 1, z + 3.4f); foreach (int e in new[] { -1, 1 }) k.Tube(iron, P(c + 3, 34, z + e), P(c + 3, 14, z + e), 0.05f, 4); B(k, M("#E8B93A"), c, c + 6, 13.4f, 14, z - 1.4f, z + 1.4f);
        }

        // ---------- Lifts ----------

        /// A lift straight up: where its shaft stands, how high it goes, which way you walk out below and above, and the floor it comes to.
        public class LiftWay { public Vector3 At; public float High, Pace, Foot; public Vector3 Low, Top; public Rooftops.Deck Deck; public float Yaw; }
        public readonly List<SlopeRail> Slopes = new List<SlopeRail>(); public readonly List<LiftWay> Lifts = new List<LiftWay>(); Abroad.Land liftsOf;

        /// A round arch cut out of a wall: fills between where it springs and the top, on both faces and underneath.
        protected void ArchCut(Kit k, Site s, float u, float spring, float r, float top, float v0, float v1, Material m, float rise = 0.82f)
        {
            const int n = 10; for (int i = 0; i < n; i++) { float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n, ua = u - Mathf.Cos(a) * r, ub = u - Mathf.Cos(b) * r, ya = Mathf.Min(top, spring + Mathf.Sin(a) * r * rise), yb = Mathf.Min(top, spring + Mathf.Sin(b) * r * rise); k.Face(m, s.W(ua, ya, v0), s.W(ua, top, v0), s.W(ub, top, v0), s.W(ub, yb, v0), Vector2.one * 0.4f); k.Face(m, s.W(ub, yb, v1), s.W(ub, top, v1), s.W(ua, top, v1), s.W(ua, ya, v1), Vector2.one * 0.4f); k.Face(m, s.W(ua, ya, v1), s.W(ua, ya, v0), s.W(ub, yb, v0), s.W(ub, yb, v1), Vector2.one * 0.4f); }
        }
        /// Cage: draw the shaft too, four posts and glass between them.
        protected void Lift(float x, float z, float yawLow, float yawTop, float high, Rooftops.Deck deck, float pace = 9, bool cage = true, float foot = 0)
        {
            if (liftsOf != L) { Lifts.Clear(); liftsOf = L; } Vector3 D(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.back; Lifts.Add(new LiftWay { At = P(x, foot, z), High = high, Pace = pace, Foot = foot, Low = P(x, foot, z) + D(yawLow) * 3, Top = P(x, foot + high, z) + D(yawTop) * 2.9f, Deck = deck, Yaw = yawLow });
            Rooftops.Block(deck, P(x, z).x, P(x, z).z, 3, 3); var k = K(x, z); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Solid(x + a * 1.35f - 0.15f, z + b * 1.35f - 0.15f, x + a * 1.35f + 0.15f, z + b * 1.35f + 0.15f); if (cage) k.Tube(steel, P(x + a * 1.35f, foot, z + b * 1.35f), P(x + a * 1.35f, foot + high + 2.6f, z + b * 1.35f), 0.12f, 6); }
            for (int f = 0; f < 4; f++) { var s = At(x, z, f * 90).In(0, 0, -1.35f); bool low = Mathf.Abs(Mathf.DeltaAngle(f * 90, yawLow)) < 1, top = Mathf.Abs(Mathf.DeltaAngle(f * 90, yawTop)) < 1; if (!low) s.Solid(-1.35f, 1.35f, -0.1f, 0.1f); if (!cage) { if (!low) s.Box(k, marble, -1.45f, 1.45f, 0, 2.9f, -0.1f, 0.1f); else { s.Box(k, marble, -1.45f, 1.45f, 2.3f, 2.9f, -0.1f, 0.1f); foreach (int e in new[] { -1, 1 }) s.Box(k, steel, e * 1.4f - 0.1f, e * 1.4f + 0.1f, 0, 2.3f, -0.12f, 0.12f); } continue; } for (float y = 0; y < high + 2.5f; y += 6) { float a = y == 0 && low ? 2.6f : y, b = Mathf.Min(y + 6, high + 2.6f); if (top && b > high) b = high; if (b - a > 0.05f) s.Box(k, glass, -1.25f, 1.25f, a, b, -0.03f, 0.03f); s.Box(k, steel, -1.35f, 1.35f, a - 0.08f, a + 0.08f, -0.07f, 0.07f); } } if (cage) B(k, steel, x - 1.6f, x + 1.6f, foot + high + 2.6f, foot + high + 2.9f, z - 1.6f, z + 1.6f);
        }
    }
}
