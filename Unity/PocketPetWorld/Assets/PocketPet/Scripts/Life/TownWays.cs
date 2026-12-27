using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Curved one-way roads that can climb onto decks and cross over each other. The street grid
    /// (Road) only runs straight along x or z; a Way follows any line, with its own height at every
    /// point. Two side by side make a divided road. Drawn with a WayPen: go, turn, shift, then say
    /// how high it is at a few spots, and the ramps between are eased.
    ///
    /// A Way takes care of its own surface, lane lines, parapets, piers, map, GPS route and what
    /// stops a car. A parapet opens by itself wherever another Way runs alongside at the same height
    /// (merges and exits); Way.Open leaves out more.
    public class Way
    {
        public string Name;
        public float Half = 6;                    // half the width
        public int Lanes = 2;
        public bool Lines = true;
        public bool OwnPiers;                     // something else holds it up (I-10's double-deck bents)
        public int Id;
        public readonly List<Vector3> P = new List<Vector3>();   // the middle, about every 3 m (y = height)
        public readonly List<float> S = new List<float>();       // distance along
        public readonly List<(float a, float b, int side)> Open = new List<(float, float, int)>();   // no parapet (side 1 right, -1 left)
        public Town.Road Gps;                     // stands in for a Road in the route graph
        public float Len => S[S.Count - 1];
        public bool Raised { get; private set; }

        public void Finish()
        {
            foreach (var p in P) if (p.y > 0.05f) Raised = true;
            Gps = new Town.Road { Name = Name, Width = Half * 2, Highway = Raised };
        }

        int Seg(float s)
        {
            int lo = 0, hi = S.Count - 2;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (S[m] <= s) lo = m; else hi = m - 1; }
            return lo;
        }

        public Vector3 At(float s)
        {
            int i = Seg(s);
            return Vector3.Lerp(P[i], P[i + 1], (s - S[i]) / Mathf.Max(S[i + 1] - S[i], 1e-4f));
        }

        /// Which way it runs at s (flat).
        public Vector3 Dir(float s) { int i = Seg(s); var d = P[i + 1] - P[i]; d.y = 0; return d.normalized; }

        /// The direction at point i, averaged with its neighbours, so edges join up in curves.
        public Vector3 Along(int i)
        {
            var d = P[Mathf.Min(i + 1, P.Count - 1)] - P[Mathf.Max(i - 1, 0)]; d.y = 0;
            return d.normalized;
        }

        public static Vector3 Right(Vector3 d) => new Vector3(d.z, 0, -d.x);

        /// Where along the way (x, z) is nearest.
        public float Near(float x, float z)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < P.Count; i++) { float dx = P[i].x - x, dz = P[i].z - z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = i; } }
            return S[best];
        }

        public bool IsOpen(float s, int side) { foreach (var (a, b, k) in Open) if (k == side && s >= a && s <= b) return true; return false; }
    }

    /// Draws a Way the way you'd describe it out loud. Yaw 0 is north, 90 east.
    public class WayPen
    {
        readonly Way w; Vector3 at; float yaw;
        readonly List<(float x, float z, float y)> keys = new List<(float, float, float)>();

        public WayPen(string name, float half, int lanes, float x, float z, float yaw)
        {
            w = new Way { Name = name, Half = half, Lanes = lanes };
            at = new Vector3(x, 0, z); this.yaw = yaw;
            w.P.Add(at);
        }

        Vector3 F => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));

        public WayPen Go(float len)
        {
            var from = at; int n = Mathf.Max(1, Mathf.CeilToInt(len / 3));
            for (int i = 1; i <= n; i++) w.P.Add(from + F * (len * i / n));
            at = w.P[w.P.Count - 1];
            return this;
        }

        /// A curve of radius r, 'deg' to the right (negative = left).
        public WayPen Turn(float r, float deg)
        {
            float g = Mathf.Sign(deg);
            var c = at + Way.Right(F) * r * g;
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(deg) * Mathf.Deg2Rad * r / 3));
            float y0 = yaw;
            for (int i = 1; i <= n; i++) { yaw = y0 + deg * i / n; w.P.Add(c - Way.Right(F) * r * g); }
            at = w.P[w.P.Count - 1];
            return this;
        }

        /// Slides over sideways ('right' metres, negative = left) while going 'len' forward.
        public WayPen Shift(float right, float len)
        {
            var from = at; int n = Mathf.Max(2, Mathf.CeilToInt(len / 3));
            for (int i = 1; i <= n; i++) { float t = i / (float)n; w.P.Add(from + F * (len * t) + Way.Right(F) * (right * t * t * (3 - 2 * t))); }
            at = w.P[w.P.Count - 1];
            return this;
        }

        /// The road is y high near (x, z). Give these in order along the way.
        public WayPen High(float x, float z, float y) { keys.Add((x, z, y)); return this; }

        public Way Done()
        {
            w.S.Add(0);
            for (int i = 1; i < w.P.Count; i++) w.S.Add(w.S[i - 1] + (w.P[i] - w.P[i - 1]).magnitude);
            if (keys.Count > 0)
            {
                var k = new List<(float s, float y)>();
                foreach (var (x, z, y) in keys) k.Add((w.Near(x, z), y));
                for (int i = 0; i < w.P.Count; i++)
                {
                    float s = w.S[i], y = k[k.Count - 1].y;
                    if (s <= k[0].s) y = k[0].y;
                    else for (int j = 0; j + 1 < k.Count; j++)
                        if (s <= k[j + 1].s) { y = Mathf.Lerp(k[j].y, k[j + 1].y, Town.WayEase((s - k[j].s) / Mathf.Max(k[j + 1].s - k[j].s, 0.01f))); break; }
                    var p = w.P[i]; p.y = y; w.P[i] = p;
                }
            }
            w.Finish();
            return w;
        }
    }

    public partial class Town
    {
        public readonly List<Way> Ways = new List<Way>();
        /// Spots no highway pier may stand on (pools, fountains, places people meet), besides Solids and roads.
        public readonly List<Rect> PierKeepOut = new List<Rect>();
        /// A Way under or over a spot: its height there, how far right of its middle, how far along.
        public struct WayHit { public Way W; public float H, Lat, S; }

        const float WayCell = 12;
        readonly Dictionary<long, List<(int way, int seg)>> wayGrid = new Dictionary<long, List<(int, int)>>();
        static readonly Material WayPaint = Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.3f), WayYellow = Shapes.Mat(Shapes.Hex("#F2C230"), 0.3f);

        /// Names to put on the map along curved highways (a shield at each spot).
        public readonly List<(string name, Vector2 at)> WayShields = new List<(string, Vector2)>();
        static readonly Color WayMapRaised = Shapes.Hex("#E7D9B8");
        /// The little squares DrawWay leaves on the map: the map draws Ways as lines instead.
        public bool IsWayMapMark(Rect area, Color c, int layer) => layer == 3 && Mathf.Abs(c.r - WayMapRaised.r) < 0.01f && Mathf.Abs(c.g - WayMapRaised.g) < 0.01f && Mathf.Abs(c.b - WayMapRaised.b) < 0.01f && WaysAt(area.center.x, area.center.y, 1, hitsA).Count > 0
            || layer == 2 && Mathf.Abs(c.r - MapRoad.r) < 0.01f && Mathf.Abs(c.g - MapRoad.g) < 0.01f && WaysAt(area.center.x, area.center.y, 0, hitsA).Count > 0 && !Roads.Exists(r => r.Area.Contains(area.center));

        public static float WayEase(float t) => Ease(t, 0.25f);
        static long WayKey(float x, float z) => ((long)Mathf.FloorToInt(x / WayCell) << 32) ^ (uint)Mathf.FloorToInt(z / WayCell);

        /// Adds a Way to the world (so cars can ride it). Call DrawWays once they're all in.
        public Way AddWay(Way w)
        {
            w.Id = Ways.Count;
            Ways.Add(w);
            const float Pad = 4;
            for (int i = 0; i + 1 < w.P.Count; i++)
            {
                Vector3 a = w.P[i], b = w.P[i + 1];
                int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - w.Half - Pad) / WayCell), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + w.Half + Pad) / WayCell);
                int z0 = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - w.Half - Pad) / WayCell), z1 = Mathf.FloorToInt((Mathf.Max(a.z, b.z) + w.Half + Pad) / WayCell);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        long k = ((long)x << 32) ^ (uint)z;
                        if (!wayGrid.TryGetValue(k, out var l)) wayGrid[k] = l = new List<(int, int)>();
                        l.Add((w.Id, i));
                    }
            }
            return w;
        }

        static readonly List<WayHit> hitsA = new List<WayHit>(), hitsB = new List<WayHit>(), hitsC = new List<WayHit>();

        /// Every Way at (x, z), at any height. pad widens them (up to 4 m) or narrows them.
        public List<WayHit> WaysAt(float x, float z, float pad, List<WayHit> into)
        {
            into.Clear();
            if (Ways.Count == 0 || !wayGrid.TryGetValue(WayKey(x, z), out var cell)) return into;
            int cur = -1; float bd = 0; var hit = new WayHit();
            void Take() { if (cur >= 0 && bd <= hit.W.Half + pad) into.Add(hit); }
            foreach (var (wi, i) in cell)
            {
                var w = Ways[wi];
                if (wi != cur) { Take(); cur = wi; bd = float.MaxValue; hit.W = w; }
                Vector3 a = w.P[i], b = w.P[i + 1];
                float dx = b.x - a.x, dz = b.z - a.z, l2 = dx * dx + dz * dz;
                if (l2 < 1e-6f) continue;
                float raw = ((x - a.x) * dx + (z - a.z) * dz) / l2, t = Mathf.Clamp01(raw);
                // Square ends, not round ones.
                if ((i == 0 && raw < -0.05f) || (i == w.P.Count - 2 && raw > 1.05f)) continue;
                float ox = x - a.x - dx * t, oz = z - a.z - dz * t, d = Mathf.Sqrt(ox * ox + oz * oz);
                if (d >= bd) continue;
                bd = d;
                hit.H = Mathf.Lerp(a.y, b.y, t); hit.S = Mathf.Lerp(w.S[i], w.S[i + 1], t);
                hit.Lat = ox * dz - oz * dx >= 0 ? d : -d;
            }
            Take();
            return into;
        }

        /// The highest Way deck at (x, z) no higher than 'limit' (0 if none).
        float WayBelow(float x, float z, float limit, float pad)
        {
            float best = 0;
            foreach (var h in WaysAt(x, z, pad, hitsA)) if (h.H > best && h.H <= limit) best = h.H;
            return best;
        }

        bool OnWayDeck(Vector3 p)
        {
            foreach (var h in WaysAt(p.x, p.z, 0.05f, hitsA)) if (h.H > 0.05f && p.y >= h.H - 0.6f && p.y <= h.H + 5f) return true;
            return false;
        }

        /// Riding on a Way deck: do the parapets stop a move to 'to'? carried = another deck has it.
        bool WayRail(Vector3 from, Vector3 to, bool carried)
        {
            if (carried) return false;
            foreach (var h in WaysAt(to.x, to.z, -0.5f, hitsB)) if (Mathf.Abs(h.H - from.y) <= 1.6f) return false;   // still on this one, or on the one it joins
            WaysAt(to.x, to.z, 3.5f, hitsC);
            foreach (var h in WaysAt(from.x, from.z, 0.05f, hitsB))
            {
                if (h.H < 0.45f || Mathf.Abs(h.H - from.y) > 1.6f) continue;     // low enough to just drive off
                foreach (var t in hitsC)
                    if (t.W == h.W && Mathf.Abs(t.Lat) > h.W.Half - 0.5f && Mathf.Abs(t.Lat) >= Mathf.Abs(h.Lat) - 0.01f && RailAt(t)) return true;
            }
            return false;
        }

        /// Is there a rail on the deck's side here? None where another road leaves it or runs into it (as DrawWay draws them).
        bool RailAt(WayHit t)
        {
            int s = t.Lat > 0 ? 1 : -1; if (t.W.IsOpen(t.S, s)) return false;
            var p = t.W.At(t.S) + Way.Right(t.W.Dir(t.S)) * (s * (t.W.Half + 0.5f)); return !Covered(t.W, p, t.H, -0.3f);
        }

        /// Down on the ground: the solid sides of a ramp.
        bool WaySide(Vector3 from, Vector3 to)
        {
            WaysAt(to.x, to.z, 0.3f, hitsB);
            if (hitsB.Count == 0) return false;
            WaysAt(from.x, from.z, -0.3f, hitsC);
            foreach (var h in hitsB)
            {
                if (h.H <= from.y + 0.6f || h.H >= from.y + FillBelow) continue;
                bool along = false;
                foreach (var f in hitsC) if (f.W == h.W && Mathf.Abs(f.H - from.y) < 1) along = true;    // driving up it
                if (!along) return true;
            }
            return false;
        }

        /// On foot (always at street level) you can't walk through the solid part of a ramp.
        bool WayStopsWalk(Vector3 p)
        {
            bool hills = p.x < Mtn.East; float g = hills ? Mtn.H(p.x, p.z) : 0, top = hills ? 2.6f : FillBelow;      // in the mountains the ground comes up to the road
            if (hills && p.z > 482 && p.z < 486 && p.x > -1281 && p.x < -1259) return false;      // two ramps meet the pass road here: the ground is open up to the slab you see
            foreach (var h in WaysAt(p.x, p.z, 0.4f, hitsA)) if (h.H - g > 0.35f && h.H - g < top) return true;
            return false;
        }

        /// Is (x, z) on or near any Way (for keeping trees and posts off the roads)?
        public bool NearWay(float x, float z, float pad)
        {
            if (pad <= 4) return WaysAt(x, z, pad, hitsA).Count > 0;
            foreach (var w in Ways) foreach (var p in w.P) if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < (w.Half + pad) * (w.Half + pad)) return true;
            return false;
        }

        /// Does another Way carry the road at p, at height y? With 'earlier', only ones added before w.
        bool Covered(Way w, Vector3 p, float y, float pad, bool earlier = false)
        {
            foreach (var h in WaysAt(p.x, p.z, pad, hitsA)) if (h.W != w && (!earlier || h.W.Id < w.Id) && Mathf.Abs(h.H - y) < 0.7f) return true;
            return false;
        }

        // ---------- Building them ----------

        public void DrawWays(Transform parent, int first = 0, int last = -1)
        {
            for (int i = first; i < (last < 0 ? Ways.Count : last); i++) DrawWay(parent, Ways[i]);
        }

        void DrawWay(Transform parent, Way w)
        {
            var holder = new GameObject("Way " + w.Name).transform;
            holder.SetParent(parent, false);
            var k = new Kit();
            var tar = Look.Asphalt();
            float lift = 0.014f + (w.Id % 16) * 0.002f;       // so overlapping merges never flicker
            int n = w.P.Count;
            var R = new Vector3[n];
            for (int i = 0; i < n; i++) R[i] = Way.Right(w.Along(i));
            Vector3 E(int i, float lat, float y) { var p = w.P[i] + R[i] * lat; p.y = y; return p; }
            float Y(int i) => w.P[i].y + lift + (w.P[i].y > 0.05f ? 0.016f : 0);
            void Flat(Material m, int i, float l0, float r0, float up)
            {
                Vector3 a = E(i, l0, Y(i) + up), b = E(i + 1, l0, Y(i + 1) + up), c = E(i + 1, r0, Y(i + 1) + up), d = E(i, r0, Y(i) + up);
                k.Quad(m, a, b, c, d, new Vector2(a.x, a.z) / 2, new Vector2(b.x, b.z) / 2, new Vector2(c.x, c.z) / 2, new Vector2(d.x, d.z) / 2);
            }
            // An upright face along the way at lateral l; out: 1 faces right, -1 faces left.
            void Side(Material m, int i, float l, float y0a, float y1a, float y0b, float y1b, int face)
            {
                Vector3 a = E(i, l, y0a), b = E(i, l, y1a), c = E(i + 1, l, y1b), d = E(i + 1, l, y0b);
                if (face > 0) k.Face(m, a, b, c, d, Vector2.one * 0.5f); else k.Face(m, d, c, b, a, Vector2.one * 0.5f);
            }
            float Under(float h) => h < FillBelow ? -0.02f : h - 0.6f;

            const int Chunk = 40;
            for (int from = 0; from < n - 1; from += Chunk)
            {
                int to = Mathf.Min(from + Chunk, n - 1);
                for (int i = from; i < to; i++)
                {
                    float h = w.P[i].y, h1 = w.P[i + 1].y;
                    Flat(tar, i, -w.Half, w.Half, 0);
                    if (w.Lines)
                    {
                        // Yellow on the left, white on the right, like a real one-way road.
                        foreach (int s in new[] { -1, 1 })
                        {
                            float e = s * (w.Half - 0.45f);
                            if (!Covered(w, E(i, e, 0), h, -0.2f) && !Covered(w, E(i + 1, e, 0), h1, -0.2f)) Flat(s < 0 ? WayYellow : WayPaint, i, e - 0.09f, e + 0.09f, 0.012f);
                        }
                        if (i % 4 == 0 && !Covered(w, w.P[i], h, 0, true))
                            for (int l = 1; l < w.Lanes; l++)
                            {
                                float e = -(w.Half - 0.6f) + (w.Half * 2 - 1.2f) * l / w.Lanes;
                                Flat(WayPaint, i, e - 0.08f, e + 0.08f, 0.012f);
                            }
                    }
                    if (h < 0.03f && h1 < 0.03f) continue;
                    float o = w.Half + 0.3f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        // The slab's edge: solid down to the ground where the ramp is low, a deep beam higher up.
                        if (h < FillBelow == h1 < FillBelow) Side(Fascia, i, s * o, Under(h), h + 0.02f, Under(h1), h1 + 0.02f, s);
                        if (Mathf.Max(h, h1) < 0.2f || w.IsOpen(w.S[i], s)) continue;
                        if (Covered(w, E(i, s * (w.Half + 0.5f), 0), h, -0.3f) && Covered(w, E(i + 1, s * (w.Half + 0.5f), 0), h1, -0.3f)) continue;     // the rail starts right where the other road leaves off
                        float up = 0.95f, inn = s * (w.Half - 0.05f);
                        Side(DeckSide, i, inn, h, h + up, h1, h1 + up, -s);
                        Side(DeckSide, i, s * o, h, h + up, h1, h1 + up, s);
                        Flat(DeckSide, i, Mathf.Min(inn, s * o), Mathf.Max(inn, s * o), up);
                        k.Tube(Rail, E(i, s * (w.Half + 0.12f), h + 1.32f), E(i + 1, s * (w.Half + 0.12f), h1 + 1.32f), 0.055f, 6, false);
                        if (i % 2 == 0) k.Box(Rail, E(i, s * (w.Half + 0.12f), h + 1.12f), new Vector3(0.09f, 0.4f, 0.09f), 0, 0.5f, false);
                    }
                    if (h < FillBelow != h1 < FillBelow)
                    {
                        // Where the solid ramp ends and the open deck begins: a wall right across, with the headroom behind it.
                        float t = (FillBelow - h) / (h1 - h); bool rising = h1 > h;
                        Vector3 At(float u, float l, float y) { var q = Vector3.Lerp(E(i, l, 0), E(i + 1, l, 0), u); q.y = y; return q; }
                        void Part(float u0, float u1, bool solid)
                        {
                            float y0 = Mathf.Lerp(h, h1, u0), y1 = Mathf.Lerp(h, h1, u1), f0 = solid ? -0.02f : y0 - 0.6f, f1 = solid ? -0.02f : y1 - 0.6f;
                            k.Face(Fascia, At(u0, o, f0), At(u0, o, y0 + 0.02f), At(u1, o, y1 + 0.02f), At(u1, o, f1), Vector2.one * 0.5f);
                            k.Face(Fascia, At(u1, -o, f1), At(u1, -o, y1 + 0.02f), At(u0, -o, y0 + 0.02f), At(u0, -o, f0), Vector2.one * 0.5f);
                            if (!solid) k.Face(DeckUnder, At(u0, -o, f0), At(u0, o, f0), At(u1, o, f1), At(u1, -o, f1), Vector2.one * 0.5f);
                        }
                        Part(0, t, rising); Part(t, 1, !rising);
                        float e = rising ? o : -o; k.Face(Fascia, At(t, e, -0.02f), At(t, e, FillBelow), At(t, -e, FillBelow), At(t, -e, -0.02f), Vector2.one * 0.5f);
                        k.Face(Fascia, At(t, -e, -0.02f), At(t, -e, FillBelow), At(t, e, FillBelow), At(t, e, -0.02f), Vector2.one * 0.5f);
                    }
                    if (h >= FillBelow && h1 >= FillBelow)
                    {
                        // Seen from below: the underside with two girders.
                        Vector3 a = E(i, -o, h - 0.6f), b = E(i, o, h - 0.6f), c = E(i + 1, o, h1 - 0.6f), d = E(i + 1, -o, h1 - 0.6f);
                        k.Face(DeckUnder, a, b, c, d, Vector2.one * 0.5f);
                        foreach (float g in new[] { -0.55f * w.Half, 0.55f * w.Half })
                        {
                            float y0 = h - 1.15f, y1 = h1 - 1.15f;
                            Side(DeckUnder, i, g - 0.35f, y0, h - 0.6f, y1, h1 - 0.6f, -1);
                            Side(DeckUnder, i, g + 0.35f, y0, h - 0.6f, y1, h1 - 0.6f, 1);
                            k.Face(DeckUnder, E(i, g - 0.35f, y0), E(i, g + 0.35f, y0), E(i + 1, g + 0.35f, y1), E(i + 1, g - 0.35f, y1), Vector2.one * 0.5f);
                        }
                    }
                }
                k.Build(holder, w.Name, true, true);   // GPU copy only: nothing reads road meshes back
                k = new Kit();
            }
            if (w.Raised && !w.OwnPiers) WayPiers(holder, w);
            // On the map: small overlapping squares.
            float step = Mathf.Max(3, w.Half * 0.8f), size = w.Half * 1.7f;
            for (float s = 0; s <= w.Len; s += step)
            {
                var p = w.At(s);
                Map.Add((new Rect(p.x - size / 2, p.z - size / 2, size, size), p.y > 1 ? Shapes.Hex("#E7D9B8") : MapRoad, p.y > 1 ? 3 : 2));
            }
        }

        /// Round piers with a wide cap every 20 m, wherever there's headroom and nothing drives below.
        void WayPiers(Transform holder, Way w)
        {
            var k = new Kit();
            float last = -99;
            for (float s = 2; s < w.Len; s += 2)
            {
                if (s - last < 20) continue;
                var p = w.At(s);
                if (p.y < 4.2f || Covered(w, p, p.y, 0, true)) continue;     // the way it merged into has its own
                bool busy = false;
                foreach (var h in WaysAt(p.x, p.z, 1.6f, hitsA)) if (h.W != w && h.H < p.y - 1) busy = true;
                foreach (var h in WaysAt(p.x, p.z, 1.6f, hitsA)) if (h.W == w && h.H < p.y - 1) busy = true;
                var q = new Vector2(p.x, p.z);
                foreach (var r in Roads) if (new Rect(r.Area.x - 1.4f, r.Area.y - 1.4f, r.Area.width + 2.8f, r.Area.height + 2.8f).Contains(q) && DeckOn(r, S(r, p)) < p.y - 1) { busy = true; break; }
                if (!busy) foreach (var r in Solids) if (r.Contains(q)) { busy = true; break; }
                if (!busy) foreach (var r in PierKeepOut) if (r.Contains(q)) { busy = true; break; }
                if (busy) continue;
                last = s;
                var foot = new Vector3(p.x, 0, p.z);
                float top = p.y - 1.15f, yaw = Quaternion.LookRotation(w.Dir(s)).eulerAngles.y;
                k.Cyl(DeckSide, foot, 0.85f, top - 0.9f, 14, false);
                k.Cyl(Footing, foot, 1.5f, 0.22f, 14);
                k.Box(DeckSide, foot + Vector3.up * (top - 0.45f), new Vector3(w.Half * 1.6f, 0.9f, 1.5f), yaw, 0.5f, true, true);
                pierRects.Add(new Rect(p.x - 0.95f, p.z - 0.95f, 1.9f, 1.9f));
            }
            k.Build(holder, "Piers", true, true);
        }

        /// A sign panel for a gantry: how far right of the road's middle, its size, what it says and
        /// which way its arrow points (0 straight on, -45 / 45 slanting off, 180 down at the lane; null none).
        public struct WayPanel { public float Lat, Width; public string Text, Color; public float? Arrow; }

        /// An overhead gantry across a Way with sign panels facing the drivers.
        public void WayGantry(Transform holder, Way w, float s, params WayPanel[] panels)
        {
            var at = w.At(s); var dir = w.Dir(s); var right = Way.Right(dir);
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            var k = new Kit();
            var ends = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1, lat = at.y > 1 ? w.Half + 0.1f : w.Half + 1;
                // Step a ground post out until it isn't standing in some other road.
                while (at.y < 1 && lat < w.Half + 16) { var q = at + right * side * lat; if (WaysAt(q.x, q.z, 0.8f, hitsA).Count == 0) break; lat += 0.5f; }
                var foot = ends[i] = at + right * side * lat;
                k.Tube(Pole, foot, foot + Vector3.up * 8.2f, 0.24f, 10);
                if (at.y < 1) Solids.Add(new Rect(foot.x - 0.35f, foot.z - 0.35f, 0.7f, 0.7f));
            }
            foreach (float y in new[] { 7.0f, 8.0f }) k.Tube(Pole, ends[0] + Vector3.up * y, ends[1] + Vector3.up * y, 0.13f, 8);
            float span = (ends[1] - ends[0]).magnitude;
            var u = (ends[1] - ends[0]) / span;
            for (float d = 0; d + 1.6f < span; d += 1.6f) k.Tube(Pole, ends[0] + u * d + Vector3.up * 7, ends[0] + u * (d + 1.6f) + Vector3.up * 8, 0.06f, 6, false);
            foreach (var p in panels)
            {
                var c = at + right * p.Lat - dir * 0.35f + Vector3.up * 7.3f;
                bool arrow = p.Arrow.HasValue;
                const float High = 2.3f;
                k.Box(WayPaint, c, new Vector3(p.Width, High, 0.1f), yaw, 0.5f, true, true);
                float textW = p.Width - 0.24f - (arrow ? 1.7f : 0);
                k.Box(Shapes.Mat(Shapes.Hex(p.Color), 0.35f), c - dir * 0.04f, new Vector3(p.Width - 0.16f, High - 0.16f, 0.1f), yaw, 0.5f, true, true);
                Sign(c - dir * 0.09f - right * (arrow ? 0.8f : 0), yaw + 180, p.Text, p.Color, textW, High - 0.3f, holder);
                if (!arrow) continue;
                // The arrow: a shaft and two barbs, turned the way it points.
                var o = c + right * (p.Width / 2 - 0.95f) - dir * 0.2f;
                var face = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, -p.Arrow.Value);
                void Bar(Vector3 mid, float len, float tilt) => k.Box(WayPaint, o + face * mid, new Vector3(0.2f, len, 0.04f), face * Quaternion.Euler(0, 0, tilt), Vector2.one, true, true);
                Bar(new Vector3(0, -0.1f, 0), 1.3f, 0);
                Bar(new Vector3(-0.25f, 0.33f, 0), 0.8f, -45);
                Bar(new Vector3(0.25f, 0.33f, 0), 0.8f, 45);
            }
            k.Build(holder, "Gantry", true, true);
        }

        /// Tall lamps along one side of a Way (1 right, -1 left), lit at night.
        public void WayLamps(Transform holder, Way w, float s0, float s1, float every, int side)
        {
            var k = new Kit();
            for (float s = s0; s < s1; s += every)
            {
                var p = w.At(s); var right = Way.Right(w.Dir(s)) * side;
                var foot = p + right * (w.Half + (p.y > 1 ? 0.12f : 1.1f));
                if (p.y < 1 && (NearWay(foot.x, foot.z, 0.4f) || !Walkable(foot))) continue;
                if (p.y > 1 && Covered(w, foot, p.y, 0.5f)) continue;
                if (p.y < 1)
                {
                    // Beside the road, where you can hit it.
                    k.Beside(t => PocketPet.Pole.Stand(t, "highway", foot, Quaternion.LookRotation(-right), 9, Vector3.forward, LampGlows, (post, bulb, glare) =>
                    {
                        var end = V(0, 9.3f, 2.4f);
                        post.Tube(Pole, Vector3.zero, V(0, 9, 0), 0.13f, 8, false, 0.08f); post.Tube(Pole, V(0, 8.9f, 0), end, 0.06f, 6);
                        bulb.Box(Shapes.Glow(Shapes.Hex("#FFE2A8")), end - V(0, 0.08f, 0), V(0.75f, 0.12f, 0.75f), 0, 0.5f, true, true);
                    }));
                    Solids.Add(new Rect(foot.x - 0.2f, foot.z - 0.2f, 0.4f, 0.4f));
                    continue;
                }
                k.Tube(Pole, foot, foot + Vector3.up * 9, 0.13f, 8, false, 0.08f);
                var tip = foot + Vector3.up * 9.3f - right * 2.4f;
                k.Tube(Pole, foot + Vector3.up * 8.9f, tip, 0.06f, 6);
                var glow = Shapes.Box(holder, tip - Vector3.up * 0.08f, new Vector3(0.75f, 0.12f, 0.75f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Glow");
                LampGlows.Add(glow.GetComponent<Renderer>());
            }
            k.Build(holder, "Lamps", true, true);
        }
    }
}
