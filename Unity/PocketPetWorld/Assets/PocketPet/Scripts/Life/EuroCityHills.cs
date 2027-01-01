using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A funicular: from A (at Foot) to B (at Top), land-local.
    public class SlopeRail
    {
        public const float CarF = 1.7f; public Abroad.Land Of; public Vector2 Mid, A, B; public float Foot, Top, Pace; public float Len => (B - A).magnitude; public float Low => 6; public float High => Len - 6;
        public float Rise(float s) => Mathf.Lerp(Foot, Top, Mathf.InverseLerp(Low, High, s));
        public Vector3 At(float s) { var p = Mid + Vector2.LerpUnclamped(A, B, s / Len); return new Vector3(p.x, Rise(s) + CarF, p.y); }
        public Quaternion Turn(float s) { var d = B - A; return Quaternion.LookRotation(new Vector3(d.x, 0, d.y)); }
        public Vector3 Gate(bool up) { float s = up ? High : Low; var p = At(s) + Turn(s) * Vector3.left * 3.9f; p.y = up ? Top : Foot; return p; }
    }

    /// A rail city among mountains: roads that climb, level ground cut into the slopes, slopes with a shape of their own,
    /// lakes with rocky shores, guard rails where the ground falls away, and peaks past the edges.
    public abstract class HillCity : EuroCity
    {
        struct Seg { public Vector2 A, B; public float Ha, Hb; }
        readonly List<Seg> segs = new List<Seg>(); readonly Dictionary<Vector2Int, List<int>> near = new Dictionary<Vector2Int, List<int>>(); const float Far = 38, Cell = 40;
        /// Ground that is level (or shaped) within a rectangle; the hills come down to it over 38 m.
        readonly List<(Rect r, Func<float, float, float> h)> pads = new List<(Rect, Func<float, float, float>)>();
        protected Material rock;
        protected override bool Wild => true; protected override bool Belted => false;

        // ---------- Shared by the hill cities ----------

        protected static float Hump(Rect r, float top, float w, float e, float s, float n, float x, float z)
        {
            float dx = x < r.xMin ? (r.xMin - x) / w : x > r.xMax ? (x - r.xMax) / e : 0, dz = z < r.yMin ? (r.yMin - z) / s : z > r.yMax ? (z - r.yMax) / n : 0; return top * Mathf.SmoothStep(1, 0, Mathf.Sqrt(dx * dx + dz * dz));
        }
        protected static float Knoll(float cx, float cz, float top, float far, float near, float x, float z) => top * Soft(far, near, new Vector2(x - cx, z - cz).magnitude);
        protected static float Ease(float t) => (t < 0.12f ? t * t / 0.24f : t < 0.88f ? t - 0.06f : 0.88f - (1 - t) * (1 - t) / 0.24f) / 0.88f;
        protected static float Up1(float s, float len, float from, float rest, float b) => b * Ease(Mathf.Clamp01((s - from) / (len - rest - from)));
        /// A piece with its own transform, so that Life can move it.
        protected static Transform Loose(Transform root, Vector3 at, float yaw, string name, System.Action<Kit> draw) { var t = new GameObject(name).transform; t.SetParent(root, true); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var k = new Kit(); draw(k); k.Build(t, name, false, true); return t; }
        /// Letters lying flat on a site, read from its front.
        protected void On(Site s, float u, float y, float v, string text, string hex, float wide, float high) => Letters(s.W(u, y, v), s.Yaw + 180, text, hex, wide, high);
        /// What long palaces have on a flat roof, and what holds stained glass: a city's own.
        protected virtual Material Flat => null; protected virtual Material Lead => null;
        /// A long plain palace: walls, windows all round, a tiled roof.
        protected void Wing(float x0, float z0, float x1, float z1, float high, Material wall, int floors, int sides = 15, bool gable = true, float step = 4.8f, Material trim = null)
        {
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, y = Height(cx, cz), w = x1 - x0, d = z1 - z0; bool along = w >= d; for (float a = 0; a < (along ? w : d) - 0.1f; a += 48) { float b = Mathf.Min(along ? w : d, a + 48); float xa = along ? x0 + a : x0, xb = along ? x0 + b : x1, za = along ? z0 : z0 + a, zb = along ? z1 : z0 + b; B(K((xa + xb) / 2, (za + zb) / 2), wall, xa, xb, y, y + high, za, zb); }
            Solid(x0, z0, x1, z1); Rows(x0, z0, x1, z1, high, wall, trim ?? white, floors, sides, step); var k = K(cx, cz); if (gable) k.Gable(roof, wall, P(cx, y + high, cz), Mathf.Max(w, d), Mathf.Min(w, d), Mathf.Min(w, d) * 0.42f, along ? 0 : 90, 0.6f); else { B(k, Flat ?? stone, x0 - 0.3f, x1 + 0.3f, y + high, y + high + 0.5f, z0 - 0.3f, z1 + 0.3f); }
        }

        protected static readonly string[] Panes = { "#C8322E", "#2F5FC0", "#E8B93A", "#3E9E5C", "#7A3E9E", "#E07A2E", "#4AB0D0", "#B5244A" };
        /// A window of colored glass, pointed, that glows on this side of the wall.
        protected void Stained(Kit k, Site s, float u, float y, float wide, float high, int seed)
        {
            var d = new System.Random(seed); int n = Mathf.Max(3, Mathf.RoundToInt(wide / 0.7f)), rows = Mathf.RoundToInt(high / 0.9f); float cw = wide / n, ch = high / rows; for (int j = 0; j < rows; j++) for (int i = 0; i < n; i++) { float mid = Mathf.Abs((i + 0.5f) / n * 2 - 1), t = (j + 0.5f) / rows; if (t > 0.62f && mid > 1 - Mathf.Pow((t - 0.62f) / 0.38f, 1.6f)) continue; float a = u - wide / 2 + i * cw; string c = (i + j) % 5 == 0 ? Panes[2] : Panes[d.Next(8)]; k.Face(Shapes.Glow(Shapes.Hex(c) * 0.72f), s.W(a + 0.04f, y + j * ch + 0.04f, 0), s.W(a + 0.04f, y + (j + 1) * ch - 0.04f, 0), s.W(a + cw - 0.04f, y + (j + 1) * ch - 0.04f, 0), s.W(a + cw - 0.04f, y + j * ch + 0.04f, 0), Vector2.one); }
            for (int i = 1; i < n; i++) if (i % 2 == 0 || n < 5) s.Box(k, Lead ?? stone, u - wide / 2 + i * cw - 0.05f, u - wide / 2 + i * cw + 0.05f, y, y + high * (1 - 0.3f * Mathf.Abs(i / (float)n * 2 - 1)), -0.12f, 0.02f); foreach (int e in new[] { -1, 1 }) s.Box(k, Lead ?? stone, u + e * (wide / 2 + 0.15f) - 0.15f, u + e * (wide / 2 + 0.15f) + 0.15f, y, y + high * 0.64f, -0.25f, 0.02f); s.Box(k, Lead ?? stone, u - wide / 2 - 0.4f, u + wide / 2 + 0.4f, y - 0.4f, y, -0.35f, 0.02f);
        }

        /// What you see of a round roof from underneath: the slope from the wall out to its edge.
        protected static void Eave(Kit k, Material m, Vector3 at, float wall, float edge, int sides, float drop = 0.35f) => k.Cyl(m, at - Vector3.up * drop, wall, drop, sides, false, 0.5f, edge);

        /// The level road of a bridge over a river that runs north and south, its rails, and the ground it stands on for everything that asks. gap: where the north rail is open.
        protected void Deckway(string name, float x0, float x1, float z, float half, Material pave, Material body, Material rail, (float a, float b)? gap = null)
        {
            Crossings().Add(Rect.MinMaxRect(x0, z - half, x1, z + half)); var w = L.R(x0, z - half, x1, z + half); L.Dry.Add(w); L.Roads.Add(w); L.Map.Add((w, Shapes.Hex("#F3E9D6"), 3)); float each = (x1 - x0) / 4;
            for (int i = 0; i < 4; i++)
            {
                float a = x0 + i * each, b = a + each; var k = K((a + b) / 2, z); k.Ground(pave, L.R(a - (i == 0 ? 0.5f : 0), z - half, b + (i == 3 ? 0.5f : 0), z + half), 0.02f, 0.4f); B(k, body, a, b, -1, -0.02f, z - half, z + half);
                foreach (int e in new[] { -1, 1 }) { float q = z + e * (half - 0.15f); foreach (var (p0, p1) in Cut(a - (i == 0 ? 0.4f : 0), b + (i == 3 ? 0.4f : 0), e > 0 && gap is (float, float) g && g.a < b && g.b > a ? new[] { g } : new (float, float)[0])) { foreach (float y in new[] { 0.2f, 1.06f }) k.Tube(rail, P(p0, y, q), P(p1, y, q), 0.05f, 5, false); for (float t = p0; t <= p1; t += 1.1f) k.Tube(rail, P(t, 0.02f, q), P(t, 1.06f, q), 0.028f, 4, false); Solid(p0, q - 0.12f, p1, q + 0.12f); } }
            }
            Road(name, Town.WayStreet, 8, true, x0 - 7, z, x1 + 7, z);
        }

        protected void HillsBegin() { segs.Clear(); near.Clear(); pads.Clear(); rock = Surf.Get("rock", "#77746C") ?? EuroTex.Stone("#77746C", 2); }
        protected void Level(float x0, float z0, float x1, float z1, float h) => pads.Add((Rect.MinMaxRect(x0, z0, x1, z1), (x, z) => h));
        protected void Level(float x0, float z0, float x1, float z1, Func<float, float, float> h) => pads.Add((Rect.MinMaxRect(x0, z0, x1, z1), h));

        /// Lets the ground follow a road; rise gives its height so many meters along it.
        protected Abroad.Way Graded(Abroad.Way w, Func<float, float> rise)
        {
            for (int i = 0; i + 1 < w.P.Count; i++)
            {
                var g = new Seg { A = w.P[i] - Origin, B = w.P[i + 1] - Origin, Ha = rise(w.S[i]), Hb = rise(w.S[i + 1]) }; int n = segs.Count; segs.Add(g); var lo = Vector2.Min(g.A, g.B); var hi = Vector2.Max(g.A, g.B); float far = Far + w.Width / 2;
                for (int x = Mathf.FloorToInt((lo.x - far) / Cell); x <= Mathf.FloorToInt((hi.x + far) / Cell); x++) for (int z = Mathf.FloorToInt((lo.y - far) / Cell); z <= Mathf.FloorToInt((hi.y + far) / Cell); z++) { var c = new Vector2Int(x, z); if (!near.TryGetValue(c, out var l)) near[c] = l = new List<int>(); l.Add(n); }
            }
            return w;
        }
        /// The same for a line that is no road (a railway): the ground follows it except where skip says it's on a bridge.
        protected void Cut(List<Vector2> p, List<float> s, float wide, Func<float, float> rise, Func<float, bool> skip)
        {
            for (int i = 0; i + 1 < p.Count; i++)
            {
                if (skip((s[i] + s[i + 1]) / 2)) continue; var g = new Seg { A = p[i], B = p[i + 1], Ha = rise(s[i]), Hb = rise(s[i + 1]) }; int n = segs.Count; segs.Add(g); var lo = Vector2.Min(g.A, g.B); var hi = Vector2.Max(g.A, g.B); float far = Far + wide / 2;
                for (int x = Mathf.FloorToInt((lo.x - far) / Cell); x <= Mathf.FloorToInt((hi.x + far) / Cell); x++) for (int z = Mathf.FloorToInt((lo.y - far) / Cell); z <= Mathf.FloorToInt((hi.y + far) / Cell); z++) { var c = new Vector2Int(x, z); if (!near.TryGetValue(c, out var l)) near[c] = l = new List<int>(); l.Add(n); }
            }
        }
        /// A red cabin on rails up a slope, with a platform at both ends (Life's CityLiftTick runs it). Call SlopeCut in Plan() and SlopeLine in Sights().
        protected SlopeRail SlopeCut(float ax, float az, float bx, float bz, float foot, float top, float pace = 5)
        {
            if (Slopes.Count > 0 && Slopes[0].Of != L) Slopes.Clear(); var r = new SlopeRail { Of = L, Mid = Origin, A = new Vector2(ax, az), B = new Vector2(bx, bz), Foot = foot, Top = top, Pace = pace }; Slopes.Add(r); var line = new List<Vector2>(); var along = new List<float>(); for (int i = 0; i <= 32; i++) { line.Add(Vector2.Lerp(r.A, r.B, i / 32f)); along.Add(r.Len * i / 32f); } Cut(line, along, 5, r.Rise, s => false);
            for (int i = 0; i < 16; i++) { var a = line[i * 2]; var b = line[i * 2 + 2]; L.Map.Add((L.R(Mathf.Min(a.x, b.x) - 2, Mathf.Min(a.y, b.y) - 2, Mathf.Max(a.x, b.x) + 2, Mathf.Max(a.y, b.y) + 2), Shapes.Hex("#B5242B"), 4)); } return r;
        }
        protected void SlopeLine(SlopeRail r, Material roofs, Material sleepers)
        {
            var d = (r.B - r.A).normalized; var side = new Vector2(d.y, -d.x); float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; const float CarF = SlopeRail.CarF; Vector3 A(float s, float o, float up) { var p = r.A + d * s + side * o; return P(p.x, r.Rise(s) + up, p.y); } var rail = M("#8E9296", 0.7f);
            for (float s = 0; s < r.Len; s += 4) { float e = Mathf.Min(r.Len, s + 4); var m = r.A + d * s; var k = K(m.x, m.y); k.Hill(gravel, A(s, -1.9f, 0.14f), A(e, -1.9f, 0.14f), A(e, 1.9f, 0.14f), A(s, 1.9f, 0.14f), new Vector2(0, s) * 0.3f, new Vector2(0, e) * 0.3f, new Vector2(3.8f, e) * 0.3f, new Vector2(3.8f, s) * 0.3f); foreach (float o in new[] { -0.7f, 0.7f }) k.Tube(rail, A(s, o, 0.3f), A(e, o, 0.3f), 0.07f, 5, false); k.Tube(iron, A(s, 0, 0.36f), A(e, 0, 0.36f), 0.03f, 4, false); foreach (int g in new[] { -1, 1 }) { Vector3 F(float t) { var q = r.A + d * t + side * g * 2.3f; return P(q.x, Mathf.Min(Height(q.x, q.y) - 0.3f, r.Rise(t)), q.y); } var t0 = A(s, g * 1.9f, 0.14f); var t1 = A(e, g * 1.9f, 0.14f); if (t0.y - F(s).y < 0.9f && t1.y - F(e).y < 0.9f) continue; if (g > 0) k.Face(stone, t0, t1, F(e), F(s), Vector2.one * 0.3f); else k.Face(stone, t1, t0, F(s), F(e), Vector2.one * 0.3f); } for (int i = 0; i < 4 && s + i < r.Len; i++) k.Tube(sleepers, A(s + i, -1.2f, 0.18f), A(s + i, 1.2f, 0.18f), 0.09f, 4); }
            for (float s = 13; s < r.Len - 12; s += 1) foreach (int e in new[] { -1, 1 }) { var g = r.A + d * s + side * e * 2.2f; Solid(g.x - 0.5f, g.y - 0.5f, g.x + 0.5f, g.y + 0.5f); if (Mathf.RoundToInt(s) % 2 == 1) { var k = K(g.x, g.y); k.Tube(iron, A(s, e * 2.2f, 0), A(s, e * 2.2f, 1.1f), 0.03f, 5); k.Tube(iron, A(s, e * 2.2f, 1.05f), A(s + 2, e * 2.2f, 1.05f), 0.03f, 5, false); k.Tube(iron, A(s, e * 2.2f, 0.55f), A(s + 2, e * 2.2f, 0.55f), 0.03f, 5, false); } }
            foreach (bool up in new[] { false, true })
            {
                float s = up ? r.High : r.Low; var c = r.A + d * s; var q = At(c.x, c.y, yaw); q = q.In(0, (up ? r.Top : r.Foot) - q.W(0, 0, 0).y, 0); var k = K(c.x, c.y); for (int i = 0; i < 6; i++) q.Box(k, stone, -3.6f + i * 0.36f, -1.35f, i * CarF / 6, (i + 1) * CarF / 6 - 0.02f, -1.1f, 1.1f);
                foreach (int e in new[] { -1, 1 }) { k.Tube(iron, q.W(-3.6f, 1, e * 1.1f), q.W(-1.5f, CarF + 1, e * 1.1f), 0.035f, 5); foreach (float t in new[] { 0f, 0.5f, 1 }) k.Tube(iron, q.W(-3.6f + t * 2.1f, t * CarF, e * 1.1f), q.W(-3.6f + t * 2.1f, 1 + t * CarF, e * 1.1f), 0.03f, 5); var a = q.W(-2.5f, 0, e * 1.25f) - P(0, 0, 0); SolidPoly(a.x, a.z, 0.5f, 6, 0); }
                k.Gable(roofs, sleepers, q.W(-1, 5.4f, 0), 8, 8.4f, 1.8f, yaw + 90, 0.5f); foreach (int e in new[] { -1, 1 }) foreach (float u in new[] { -4.6f, 2.6f }) { k.Cyl(iron, q.W(u, 0, e * 3.4f), 0.12f, 5.4f, 8); var a = q.W(u, 0, e * 3.4f) - P(0, 0, 0); SolidPoly(a.x, a.z, 0.2f, 6, 0); }
            }
        }

        /// The same from one height to another: level where it starts, level where it ends.
        protected Abroad.Way Graded(Abroad.Way w, float from, float to) => Graded(w, s => Mathf.Lerp(from, to, Mathf.Clamp01((s - 30) / (w.Len - 50))));

        protected static float Soft(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        protected static float Off(Rect r, float x, float z) { float dx = Mathf.Max(0, Mathf.Max(r.xMin - x, x - r.xMax)), dz = Mathf.Max(0, Mathf.Max(r.yMin - z, z - r.yMax)); return Mathf.Sqrt(dx * dx + dz * dz); }
        protected bool OnPad(float x, float z, float more = 0) { foreach (var (r, _) in pads) if (Off(r, x, z) <= more) return true; return false; }
        /// The mountains without the roads in them.
        protected abstract float Hills(float x, float z);

        protected override float Land(float x, float z)
        {
            float sum = 0, all = 0, close = 99; void Of(float d, float h) { if (d > Far) return; float w = 1 / (d * d * d * d + 1); sum += w * h; all += w; close = Mathf.Min(close, d); }
            foreach (var (r, h) in pads) { if (x < r.xMin - Far || x > r.xMax + Far || z < r.yMin - Far || z > r.yMax + Far) continue; float d = Off(r, x, z); if (d <= 0) return h(x, z); Of(d, h(Mathf.Clamp(x, r.xMin, r.xMax), Mathf.Clamp(z, r.yMin, r.yMax))); }
            if (near.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)), out var list)) { var q = new Vector2(x, z); foreach (int i in list) { var g = segs[i]; var d = g.B - g.A; float t = Mathf.Clamp01(Vector2.Dot(q - g.A, d) / Mathf.Max(0.001f, d.sqrMagnitude)); Of((g.A + d * t - q).magnitude, Mathf.Lerp(g.Ha, g.Hb, t)); } }
            float land = Hills(x, z); return all <= 0 ? land : Mathf.Lerp(land, sum / all, 1 - Soft(16, Far, close));
        }

        /// A line of points bent into a smooth one: every corner cut, three times over.
        protected static float[] Smooth(int times, params float[] xz)
        {
            var p = new List<Vector2>(); for (int i = 0; i + 1 < xz.Length; i += 2) p.Add(new Vector2(xz[i], xz[i + 1]));
            for (int n = 0; n < times; n++) { var q = new List<Vector2> { p[0] }; for (int i = 0; i + 1 < p.Count; i++) { if (i > 0) q.Add(Vector2.Lerp(p[i], p[i + 1], 0.25f)); if (i + 2 < p.Count) q.Add(Vector2.Lerp(p[i], p[i + 1], 0.75f)); } q.Add(p[p.Count - 1]); p = q; }
            var o = new float[p.Count * 2]; for (int i = 0; i < p.Count; i++) { o[i * 2] = p[i].x; o[i * 2 + 1] = p[i].y; } return o;
        }

        /// Water in several joined rectangles, with rocks and a low stone edge all round it. Bare says where the shore stays free.
        protected IEnumerator Shores(Rect[] lake, float level, Func<float, float, bool> bare, params Rect[] joined)
        {
            foreach (var r in lake) Sea(r, level); yield return null; var d = new System.Random(77); bool Lakes(float x, float z) { foreach (var r in lake) if (r.Contains(new Vector2(x, z))) return true; foreach (var r in joined) if (r.Contains(new Vector2(x, z))) return true; return false; } int made = 0;
            foreach (var r in lake) for (int side = 0; side < 4; side++)
            {
                bool along = side < 2; float at = side == 0 ? r.yMin : side == 1 ? r.yMax : side == 2 ? r.xMin : r.xMax, a = along ? r.xMin : r.yMin, b = along ? r.xMax : r.yMax, o = side % 2 == 0 ? -1 : 1;
                for (float s = a; s < b - 0.1f; s += 8)
                {
                    float m = s + 4, x = along ? m : at, z = along ? at : m; if (Lakes(x + (along ? 0 : o), z + (along ? o : 0))) continue; var k = K(x, z); if (along) B(k, rock, s, s + 8, level - 1, 0.03f, z - 0.6f, z + 0.6f); else B(k, rock, x - 0.6f, x + 0.6f, level - 1, 0.03f, s, s + 8);
                    for (int i = 0; i < 3; i++) { float u = s + (float)d.NextDouble() * 8, off = -(float)d.NextDouble() * 3, rr = 0.6f + (float)d.NextDouble() * 1.3f, bx = along ? u : at + o * off, bz = along ? at + o * off : u; if (bare(bx, bz)) continue; K(bx, bz).Dome(rock, P(bx, level - rr * 0.3f, bz), rr, rr * (0.8f + (float)d.NextDouble() * 0.5f), 7, 3); } if (++made % 60 == 0) yield return null;
                }
            }
        }

        /// Guard rails beside a road wherever the ground falls away or the road bends hard, with red arrows round the outside of the bends.
        protected IEnumerator GuardRails(Abroad.Way w, float off, Material rail, float sharp, bool arrows, float drop = 2.2f)
        {
            int made = 0; var red = M("#C8232C", 0.4f); const float step = 3; float H2(Vector2 q) => Height(q.x - Origin.x, q.y - Origin.y); var last = new Vector3[2]; var had = new bool[2]; off += w.Width / 2;
            for (float s = 24; s < w.Len - 24; s += step)
            {
                var c = w.At(s, out var d); var o = new Vector2(d.y, -d.x); w.At(Mathf.Min(w.Len, s + 12), out var d1); float bend = Vector2.SignedAngle(d, d1); foreach (int e in new[] { -1, 1 })
                {
                    // o points right; e = 1 is the right side.
                    int side = e < 0 ? 0 : 1; bool falls = H2(c + o * e * 22) < H2(c) - drop, outer = Mathf.Abs(bend) > sharp && Mathf.Sign(bend) == e; var q = c + o * e * off; if (!falls && !outer || Crossed(w, q, 3)) { had[side] = false; continue; } var p = new Vector3(q.x, H2(q), q.y); var k = K(q.x - Origin.x, q.y - Origin.y); k.Cyl(rail, p, 0.07f, 0.82f, 6);
                    var was = last[side]; if (had[side]) { var m = (p + was) / 2 + Vector3.up * 0.62f; float len = (p - was).magnitude; k.Box(rail, m, new Vector3(0.07f, 0.34f, len + 0.05f), Quaternion.LookRotation(p - was), Vector2.one, true, true); int n = Mathf.CeilToInt(len / 0.9f); for (int i = 0; i < n; i++) { var g = Vector3.Lerp(was, p, (i + 0.5f) / n); L.Solid(new Rect(g.x - 0.45f, g.z - 0.45f, 0.9f, 0.9f)); } }
                    if (arrows && outer && Mathf.RoundToInt(s / step) % 3 == 0) { var face = Quaternion.LookRotation(new Vector3(-o.x * e, 0, -o.y * e) - new Vector3(d.x, 0, d.y) * 0.5f); var at = p + Vector3.up * 1.35f - face * Vector3.forward * 0.25f; k.Box(red, at, new Vector3(0.9f, 0.9f, 0.05f), face, Vector2.one, true, true); foreach (int u in new[] { -1, 1 }) k.Box(white, at + face * new Vector3(0, u * 0.17f, 0.035f), new Vector3(0.5f, 0.13f, 0.02f), face * Quaternion.Euler(0, 0, u * e * 45), Vector2.one, true, true); k.Cyl(steel, p - face * Vector3.forward * 0.3f, 0.04f, 1.3f, 5); }
                    last[side] = p; had[side] = true;
                }
                if (++made % 60 == 0) yield return null;
            }
        }
        /// Whether another road comes this near a spot beside road w (world).
        protected bool Crossed(Abroad.Way w, Vector2 q, float pad) { foreach (var o in L.Ways) if (o != w && o.Gap(q) < pad) return true; return false; }

        /// The land past the edges, as one big sheet: y gives the height, skin the stuff it's made of (from height and slope).
        protected void Beyond(string name, float wide, float step, Func<float, float, float> y, Func<float, float, float, float, Material> skin)
        {
            var k = new Kit { Chart = true }; var g = Ground; float Y(float x, float z)
            {
                float cx = Mathf.Clamp(x, g.xMin, g.xMax), cz = Mathf.Clamp(z, g.yMin, g.yMax), d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)), edge = Height(cx, cz) - 3; return d < 1 ? edge : Mathf.Lerp(edge, y(x, z), Soft(0, 380, d));
            }
            int nx = Mathf.CeilToInt(wide / step); var xs = new List<float>(); for (int i = nx; i > 0; i--) xs.Add(g.xMin - i * step); int mid = Mathf.RoundToInt(g.width / step); for (int i = 0; i <= mid; i++) xs.Add(Mathf.Lerp(g.xMin, g.xMax, i / (float)mid)); for (int i = 1; i <= nx; i++) xs.Add(g.xMax + i * step);
            var zs = new List<float>(); for (int i = nx; i > 0; i--) zs.Add(g.yMin - i * step); mid = Mathf.RoundToInt(g.height / step); for (int i = 0; i <= mid; i++) zs.Add(Mathf.Lerp(g.yMin, g.yMax, i / (float)mid)); for (int i = 1; i <= nx; i++) zs.Add(g.yMax + i * step);
            var h = new float[xs.Count, zs.Count]; for (int i = 0; i < xs.Count; i++) for (int j = 0; j < zs.Count; j++) h[i, j] = Y(xs[i], zs[j]);
            for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < zs.Count; j++)
            {
                float mx = (xs[i] + xs[i + 1]) / 2, mz = (zs[j] + zs[j + 1]) / 2; if (g.Contains(new Vector2(mx, mz))) continue; float slope = Mathf.Max(Mathf.Abs(h[i, j] - h[i + 1, j + 1]), Mathf.Abs(h[i, j + 1] - h[i + 1, j])) / (step * 1.41f);
                k.Quad(skin(mx, mz, (h[i, j] + h[i + 1, j + 1]) / 2, slope), P(xs[i], h[i, j], zs[j]), P(xs[i], h[i, j + 1], zs[j + 1]), P(xs[i + 1], h[i + 1, j + 1], zs[j + 1]), P(xs[i + 1], h[i + 1, j], zs[j]), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            // The far land is coarse and the near land fine: where the far edge hangs above the near one, close the slit.
            float Far(List<float> at, float v, Func<int, float> y0) { int i = 0; while (i + 2 < at.Count && at[i + 1] <= v) i++; return Mathf.Lerp(y0(i), y0(i + 1), Mathf.InverseLerp(at[i], at[i + 1], v)); }
            int gx0 = nx, gx1 = xs.Count - 1 - nx, gz0 = nx, gz1 = zs.Count - 1 - nx; for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2; float from = alongX ? g.xMin : g.yMin, to = alongX ? g.xMax : g.yMax, fix = side == 0 ? g.yMin : side == 1 ? g.yMax : side == 2 ? g.xMin : g.xMax; int at = side == 0 ? gz0 : side == 1 ? gz1 : side == 2 ? gx0 : gx1;
                for (float v = from; v < to - 0.1f; v += 8)
                {
                    float w = Mathf.Min(to, v + 8), a0 = Height(alongX ? v : fix, alongX ? fix : v) - 0.3f, b0 = Height(alongX ? w : fix, alongX ? fix : w) - 0.3f, a1 = alongX ? Far(xs, v, i => h[i, at]) : Far(zs, v, i => h[at, i]), b1 = alongX ? Far(xs, w, i => h[i, at]) : Far(zs, w, i => h[at, i]); if (a1 <= a0 && b1 <= b0) continue; a1 = Mathf.Max(a0, a1); b1 = Mathf.Max(b0, b1);
                    Vector3 V(float t, float y) => alongX ? P(t, y, fix) : P(fix, y, t); var m = skin(alongX ? (v + w) / 2 : fix, alongX ? fix : (v + w) / 2, a1, 0); k.Quad(m, V(v, a0), V(v, a1), V(w, b1), V(w, b0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, V(w, b0), V(w, b1), V(v, a1), V(v, a0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
            }
            k.Build(L.Root, name, false, true);
        }
    }
}
