using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The same rule as at home (TownLimits.cs), abroad: nothing invisible stops you. Walls that stood further out than
    /// what you see are cut to its outline, and every edge of a country you can walk up to has something standing on it:
    /// a dry stone wall in Italia, a pole fence in Sverige and Norrland, chain-link round a railway yard.
    public static partial class Abroad
    {
        public partial class Land
        {
            public readonly HashSet<Rect> Limits = new HashSet<Rect>();
            public int Fitted; public float LimitMetres;
            /// Ground you can't go on although nothing stands there: it gets a fence.
            public void Limit(Rect r) { Solid(r); Limits.Add(r); }
            /// The edge of the country, 6 m deep all round.
            public void Edges()
            {
                var a = Area; Limit(Rect.MinMaxRect(a.xMin, a.yMin, a.xMax, a.yMin + 6)); Limit(Rect.MinMaxRect(a.xMin, a.yMax - 6, a.xMax, a.yMax));
                Limit(Rect.MinMaxRect(a.xMin, a.yMin, a.xMin + 6, a.yMax)); Limit(Rect.MinMaxRect(a.xMax - 6, a.yMin, a.xMax, a.yMax));
            }

            /// Puts other walls in the place of some (by their number in Solids).
            public void Swap(Dictionary<int, List<Rect>> other)
            {
                if (other.Count == 0) return;
                var all = Solids.ToArray(); var tall = Tall.ToArray(); Solids.Clear(); Tall.Clear(); hash.Clear();
                for (int i = 0; i < all.Length; i++)
                {
                    if (!other.TryGetValue(i, out var l)) l = null;
                    for (int k = 0; k < (l == null ? 1 : l.Count); k++) { var r = l == null ? all[i] : l[k]; if (i < tall.Length) Solid(r, tall[i].x, tall[i].y); else Solid(r); }
                }
            }
        }
    }

    public partial class Town
    {
        /// Once a country stands, before its last shapes are built: walls cut to their outline, then its fences.
        /// look: 0 stone wall, 1 pole fence, 2 pole fence with snow on it.
        public static void FenceLand(Abroad.Land l, Func<float, float, Kit> K, int look)
        {
            var other = new Dictionary<int, List<Rect>>();
            for (int i = 0; i < l.Solids.Count; i++) { var parts = new List<Rect>(); if (Cut(l.Solids[i], parts)) other[i] = parts; }
            l.Swap(other); l.Fitted = other.Count;

            var stone = EuroTex.Stone("#B8A98C"); var cope = EuroTex.Stone("#CDBFA2"); var pole = Sf("timber", "#8C8376"); var snow = Shapes.Mat(Shapes.Hex("#F4F8FC"), 0.2f); var steel = Pt("#8E9396", 0.6f); var red = Pt("#C8322E", 0.4f); var white = Pt("#F2F0EA", 0.4f);
            foreach (var r in l.Limits)
            {
                bool edge = Mathf.Max(r.width, r.height) > 1000;
                Side(r, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), Vector2.down, edge); Side(r, new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), Vector2.up, edge);
                Side(r, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), Vector2.left, edge); Side(r, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), Vector2.right, edge);
            }

            void Side(Rect of, Vector2 a, Vector2 b, Vector2 into, bool edge)
            {
                float len = (b - a).magnitude; if (len < 0.5f || !l.Area.Contains((a + b) / 2 + into * 0.5f)) return; var d = (b - a) / len; float from = -1; int n = Mathf.CeilToInt(len);
                for (int i = 0; i <= n; i++)
                {
                    var q = a + d * (len * (i + 0.5f) / n) + into * 0.45f; bool open = i < n && l.Area.Contains(q) && (edge || !l.Hit(q)) && !l.OnWater(q);
                    if (open && from < 0) from = len * i / n;
                    if (!open && from >= 0) { float to = len * i / n; if (to - from > 1.2f) Run(a + d * from, a + d * to, into, edge); from = -1; }
                }
            }

            void Run(Vector2 a, Vector2 b, Vector2 into, bool edge)
            {
                a -= into * 0.3f; b -= into * 0.3f; float len = (b - a).magnitude; l.LimitMetres += len; int n = Mathf.Max(1, Mathf.CeilToInt(len / (edge ? 5 : 3))); var up = Vector3.up; var o = new Vector3(into.x, 0, into.y);
                Vector3 G(float i) { var q = Vector2.Lerp(a, b, i / n); return new Vector3(q.x, l.Height == null ? 0 : l.Height(q.x - l.Origin.x, q.y - l.Origin.y), q.y); }      // not Abroad.H: that says 0 until the country is up
                // Where the ground bulges or dips between two posts the piece is halved (and halved again), so the fence never hangs over it or sinks into it.
                var stops = new List<float> { 0 }; for (int i = 0; i < n; i++) Split(i, i + 1, 0);
                void Split(float x, float y, int deep) { if (edge && deep < 5 && (Rough(x, y, 0.5f, deep) || Rough(x, y, 0.25f, deep) || Rough(x, y, 0.75f, deep))) { Split(x, (x + y) / 2, deep + 1); Split((x + y) / 2, y, deep + 1); } else stops.Add(y); }
                bool Rough(float x, float y, float t, int deep) => Mathf.Abs(G(Mathf.Lerp(x, y, t)).y - Mathf.Lerp(G(x).y, G(y).y, t)) > (deep < 2 ? 0.22f : 0.5f);      // at the foot of a cliff the pieces get very short
                for (int i = 0; i + 1 < stops.Count; i++)
                {
                    Vector3 p = G(stops[i]), q = G(stops[i + 1]), m = (p + q) / 2; float w = (q - p).magnitude, u = stops[i] * 5 / 3f, v = u + w / 3; var k = K(m.x - l.Origin.x, m.z - l.Origin.y);
                    if (!edge)
                    {
                        const float T = 2.4f; k.Tube(steel, p - up * 0.3f, p + up * (T + 0.05f), 0.035f, 6); k.Tube(steel, p + up * T, q + up * T, 0.02f, 5, false); k.Tube(steel, p + up * 0.1f, q + up * 0.1f, 0.008f, 4, false); if (i == stops.Count - 2) k.Tube(steel, q - up * 0.3f, q + up * (T + 0.05f), 0.035f, 6);
                        var lo = up * -0.25f; var hi = up * T; Vector2 t0 = Vector2.zero, t1 = new Vector2(0, 2.65f / 0.62f), t2 = new Vector2(w / 0.62f, 2.65f / 0.62f), t3 = new Vector2(w / 0.62f, 0);
                        k.Quad(WireMesh, p + lo, p + hi, q + hi, q + lo, t0, t1, t2, t3); k.Quad(WireMesh, q + lo, q + hi, p + hi, p + lo, t3, t2, t1, t0); continue;
                    }
                    // Where a road runs up to the edge: a red and white barrier, the road is closed.
                    if (l.OnRoad(new Vector2(m.x, m.z) + into * 0.5f))
                    {
                        var turn = Quaternion.LookRotation(o); foreach (float y in new[] { 0.55f, 1.05f }) for (int s = 0; s < 6; s++) k.Box(s % 2 == 0 ? red : white, Vector3.Lerp(p, q, (s + 0.5f) / 6) + up * y, new Vector3(w / 6, 0.3f, 0.06f), turn, Vector2.one * 0.5f);
                        foreach (var e in new[] { p, q }) k.Box(steel, e + up * 0.65f - o * 0.06f, new Vector3(0.1f, 1.3f, 0.1f), turn, Vector2.one * 0.5f); continue;
                    }
                    if (look == 0)
                    {
                        // A dry stone wall, wider at its foot, with a row of flat stones on top.
                        float T(int j) => 1.35f + 0.09f * Mathf.Sin(j * 2.3f); float ta = T(i), tb = T(i + 1); Vector3 f = o * 0.32f, g = o * 0.22f, c = o * 0.27f; var foot = up * -0.4f;
                        k.Quad(stone, p + f + foot, p + g + up * ta, q + g + up * tb, q + f + foot, new Vector2(u, 0), new Vector2(u, 0.6f), new Vector2(v, 0.6f), new Vector2(v, 0));
                        k.Quad(stone, q - f + foot, q - g + up * tb, p - g + up * ta, p - f + foot, new Vector2(v, 0), new Vector2(v, 0.6f), new Vector2(u, 0.6f), new Vector2(u, 0));
                        k.Quad(cope, p + c + up * ta, p + c + up * (ta + 0.14f), q + c + up * (tb + 0.14f), q + c + up * tb, new Vector2(u, 0), new Vector2(u, 0.1f), new Vector2(v, 0.1f), new Vector2(v, 0));
                        k.Quad(cope, q - c + up * tb, q - c + up * (tb + 0.14f), p - c + up * (ta + 0.14f), p - c + up * ta, new Vector2(v, 0), new Vector2(v, 0.1f), new Vector2(u, 0.1f), new Vector2(u, 0));
                        k.Quad(cope, p + c + up * (ta + 0.14f), p - c + up * (ta + 0.14f), q - c + up * (tb + 0.14f), q + c + up * (tb + 0.14f), new Vector2(u, 0), new Vector2(u, 0.2f), new Vector2(v, 0.2f), new Vector2(v, 0));
                    }
                    else
                    {
                        // A pole fence the old way: pairs of posts with long poles laid aslant between them.
                        foreach (int e in new[] { -1, 1 }) k.Tube(pole, p + o * e * 0.09f - up * 0.4f, p + o * e * 0.09f + up * (1.5f + e * 0.05f), 0.045f, 5);
                        for (int s = 0; s < 4; s++) k.Tube(pole, p + up * (0.1f + s * 0.27f), q + up * (0.5f + s * 0.27f), 0.05f, 5, false);
                        if (look == 2) k.Tube(snow, p + up * 0.97f, q + up * 1.37f, 0.055f, 5, false);
                    }
                }
            }
        }
    }
}
