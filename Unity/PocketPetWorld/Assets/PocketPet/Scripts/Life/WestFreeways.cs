using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The freeways of Los Angeles, on their decks over the streets: the 10 from Lincoln Boulevard to the Arts District, the 405 along
    /// Sepulveda, the 110 up from the south that goes on as the 101 to Hollywood. Where two cross, eight ramps join them every way
    /// round; the big boulevards have ramps down to the street, and each freeway comes down to a street at its ends.
    public static partial class West
    {
        public const float FreeHalf = 6.6f, FreeOff = 7.4f, RampHalf = 3.2f, FreeY = TownY + 7.5f, OverY = TownY + 14.2f, FreeFoot = TownY + 0.16f;
        /// A freeway: the middle of both its carriageways, and each of those on its own (Up: the way the middle line runs).
        public class Freeway { public string Name; public Road Mid, Up, Down; }
        public static readonly List<Freeway> Freeways = new List<Freeway>();
        public static readonly List<Road> Ramps = new List<Road>();
        /// Everything you can drive on up there, each one way.
        public static readonly List<Road> FreeRoads = new List<Road>();

        static Road Line(string name, float half, List<Vector3> p) { var r = new Road { Name = name, Half = half, Lanes = half > 5 ? 3 : 1, Main = half > 5, Flat = true, City = true }; r.P.AddRange(p); return Close(r); }

        /// Heights without kinks: each point becomes the middle of its neighbours, the two ends stay where they are.
        static void Ease(List<Vector3> p, int reach, int from, int to)
        {
            var y = new float[p.Count]; for (int i = 0; i < y.Length; i++) y[i] = p[i].y;
            for (int i = from + 1; i < to; i++) { int w = PocketPet.Num.Min(reach, i - from, to - i); float sum = 0; for (int j = -w; j <= w; j++) sum += y[i + j]; var q = p[i]; q.y = sum / (2 * w + 1); p[i] = q; }
        }

        static void PlanFreeways()
        {
            Freeways.Clear(); Ramps.Clear(); FreeRoads.Clear();
            // How high it stands: a straight climb from the street at both ends.
            float Between(float q, params (float at, float y)[] k) { if (q <= k[0].at) return k[0].y; for (int i = 0; i + 1 < k.Length; i++) if (q <= k[i + 1].at) return Mathf.Lerp(k[i].y, k[i + 1].y, (q - k[i].at) / (k[i + 1].at - k[i].at)); return k[k.Length - 1].y; }
            var ten = new List<Vector3>(); for (float z = 512; z <= 3768.1f; z += 4) ten.Add(new Vector3(TenX, Between(z, (512, FreeFoot), (610, FreeY), (3676, FreeY), (3768, FreeFoot)), z)); AddFreeway("I-10", ten);
            // The 405 and the 110 climb over the 10.
            float South(float x) => Between(-x, (-419, FreeFoot), (-234, OverY), (-196, OverY), (-108, FreeY));
            var w = new List<Vector3>(); for (float x = 419; x >= -1037.1f; x -= 4) w.Add(new Vector3(x, x > -500 ? South(x) : Between(-x, (932, FreeY), (1037, FreeFoot)), FourOhFiveZ)); AddFreeway("I-405", w);
            var flat = new List<Vector3>(); Curve(flat, new[] { new Vector3(419, 0, OneTenZ), new Vector3(200, 0, OneTenZ), new Vector3(-200, 0, OneTenZ), new Vector3(-590, 0, OneTenZ), new Vector3(-612, 0, OneTenZ), new Vector3(-700, 0, 3111), new Vector3(-814, 0, 3040), new Vector3(-930, 0, 2942), new Vector3(-978, 0, 2870), new Vector3(-985, 0, 2800), new Vector3(-985, 0, 2650), new Vector3(-985, 0, 2512) });
            for (int i = 0; i < flat.Count; i++) { var q = flat[i]; q.y = q.x > -500 ? South(q.x) : Between(-q.z, (-2630, FreeY), (-2512, FreeFoot)); if (q.x < -500 && q.x > -970) q.y = FreeY; flat[i] = q; } AddFreeway("US-101", flat);

            foreach (float zc in new[] { FourOhFiveZ, OneTenZ }) Cloverleaf(TenX, zc);
            foreach (float z in new[] { 1940f, 2640 }) Diamond(z, true, TenX); Diamond(-400, false, FourOhFiveZ); Diamond(-400, false, OneTenZ);
        }

        /// Two freeways crossing: a wide ramp for each right turn, a loop inside it for each left turn.
        static void Cloverleaf(float xc, float zc)
        {
            var wide = new[] { (10.8f, 172f), (11.4f, 155f), (17.8f, 124f), (33, 92), (62, 64), (92, 33), (124, 17.8f), (155, 11.4f), (172, 10.8f) }; var loop = new List<(float u, float v)> { (12, 10.8f), (24, 10.8f) }; for (int i = 0; i <= 18; i++) { float a = (-90 + i * 15) * Mathf.Deg2Rad; loop.Add((36.8f + Mathf.Cos(a) * 26, 36.8f + Mathf.Sin(a) * 26)); } loop.Add((10.8f, 24)); loop.Add((10.8f, 12));
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            {
                Vector3 P((float u, float v) q) => sx * sz < 0 ? new Vector3(xc + sx * q.u, 0, zc + sz * q.v) : new Vector3(xc + sx * q.v, 0, zc + sz * q.u);
                AddRamp("Ramp", System.Array.ConvertAll(wide, P)); AddRamp("Ramp", System.Array.ConvertAll(loop.ToArray(), P));
            }
        }

        /// Off and on, both ways, at a street under the freeway: along z (the 10) or along x (the others, that run north).
        static void Diamond(float at, bool alongZ, float mid)
        {
            float edge = 0; foreach (var r in LaRoads) if (r != SunsetSlant && r != MonicaSlant && Mathf.Abs((alongZ ? r.P[0].z : r.P[0].x) - at) < 1 && Mathf.Abs((alongZ ? r.P[r.P.Count - 1].z : r.P[r.P.Count - 1].x) - at) < 1) edge = Mathf.Max(edge, r.Half); edge += 0.6f;
            foreach (int way in new[] { -1, 1 })
            {
                // a = metres past the street the way you're going, l = metres right of the middle.
                Vector3 P(float a, float l) => alongZ ? new Vector3(mid + way * l, 0, at + way * a) : new Vector3(at - way * a, 0, mid + way * l);
                AddRamp("Exit", new[] { P(-195, 10.8f), P(-172, 11.4f), P(-138, 17.9f), P(-112, 18.1f), P(-60, 18.1f), P(-edge, 18.1f) }); AddRamp("Entrance", new[] { P(edge, 18.1f), P(60, 18.1f), P(112, 18.1f), P(138, 17.9f), P(172, 11.4f), P(195, 10.8f) });
            }
        }

        /// A freeway whose middle runs along mid.
        static void AddFreeway(string name, List<Vector3> mid)
        {
            Ease(mid, 5, 0, mid.Count - 1); var f = new Freeway { Name = name, Mid = Line(name, FreeOff + FreeHalf, mid) }; List<Vector3> a = new List<Vector3>(), b = new List<Vector3>();
            for (int i = 0; i < mid.Count; i++) { var d = mid[Mathf.Min(i + 1, mid.Count - 1)] - mid[Mathf.Max(i - 1, 0)]; d.y = 0; d.Normalize(); var right = new Vector3(d.z, 0, -d.x) * FreeOff; a.Add(mid[i] + right); b.Add(mid[i] - right); }
            b.Reverse(); f.Up = Line(name, FreeHalf, a); f.Down = Line(name, FreeHalf, b); Freeways.Add(f); FreeRoads.Add(f.Up); FreeRoads.Add(f.Down);
        }

        /// A ramp from one carriageway or street to another. top: how high it climbs in between (0: straight from one to the other).
        static void AddRamp(string name, Vector3[] knots, float top = 0)
        {
            var p = new List<Vector3>(); Curve(p, knots); int n = p.Count, i0 = 0, i1 = n - 1;
            // On a carriageway it lies level with it; from where it's clear of the one to where it meets the other it climbs or falls evenly.
            Road On(Vector3 q, Vector3 dir) { Road best = null; float near = 6; foreach (var f in Freeways) foreach (var r in new[] { f.Up, f.Down }) { float d = r.Off(q.x, q.z, out _, out float s); if (d < near) { r.At(Mathf.Clamp(s, 0, r.Len - 0.1f), out var way); way.y = 0; if (Vector3.Dot(way.normalized, dir.normalized) > 0.8f) { near = d; best = r; } } } return best; }
            Road from = On(p[0], p[1] - p[0]), to = On(p[n - 1], p[n - 1] - p[n - 2]); const float Clear = FreeHalf + RampHalf + 0.7f; bool Lies(Road r, int i, out float y) { y = 0; return r != null && r.Off(p[i].x, p[i].z, out y, out _) < Clear; }
            float y0 = FreeFoot, y1 = FreeFoot, h; while (i0 < n - 1 && Lies(from, i0, out h)) { var q = p[i0]; q.y = y0 = h; p[i0++] = q; } while (i1 > i0 && Lies(to, i1, out h)) { var q = p[i1]; q.y = y1 = h; p[i1--] = q; }
            int a = Mathf.Max(0, i0 - 1), b = Mathf.Min(n - 1, i1 + 1); if (from == null) { var q = p[0]; q.y = y0; p[0] = q; a = 0; } if (to == null) { var q = p[n - 1]; q.y = y1; p[n - 1] = q; b = n - 1; }
            float len = 0; for (int i = a; i < b; i++) len += Flat(p[i + 1] - p[i]); float s0 = 0, up = Mathf.Clamp((top - y0) / 0.06f, 1, 211), down = Mathf.Clamp((top - y1) / 0.06f, 1, 211); for (int i = a; i < b; i++) { var q = p[i]; q.y = top <= 0 ? Mathf.Lerp(y0, y1, s0 / len) : Mathf.Min(Mathf.Lerp(y0, top, s0 / up), Mathf.Lerp(y1, top, (len - s0) / down)); s0 += Flat(p[i + 1] - p[i]); p[i] = q; } Ease(p, top > 0 ? 5 : 3, a, b);
            var road = Line(name, RampHalf, p); Ramps.Add(road); FreeRoads.Add(road);
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// Is there a freeway or a ramp over (x, z), or within pad metres of one? y: how high the lowest lies.
        public static bool Roofed(float x, float z, float pad, out float y)
        {
            y = 1e9f; foreach (var r in FreeRoads) { float reach = r.Half + pad; if (x < r.Box.xMin - reach || x > r.Box.xMax + reach || z < r.Box.yMin - reach || z > r.Box.yMax + reach) continue; if (r.Off(x, z, out float h, out _) < reach) y = Mathf.Min(y, h); } return y < 1e8f;
        }
        public static bool Roofed(float x, float z, float pad = 1) => Roofed(x, z, pad, out _);
        static readonly List<Road> over = new List<Road>();
        static bool Roofed(Rect q, float pad)
        {
            // Only the roads that can reach it: one whose middle line is further from the middle of q than its own reach and q's corners can't.
            over.Clear(); float wide = Mathf.Sqrt(q.width * q.width + q.height * q.height) / 2 + 0.05f; foreach (var r in FreeRoads) if (q.xMax > r.Box.xMin - 10 && q.xMin < r.Box.xMax + 10 && q.yMax > r.Box.yMin - 10 && q.yMin < r.Box.yMax + 10 && r.Off(q.center.x, q.center.y, out _, out _) < r.Half + pad + wide) over.Add(r); if (over.Count == 0) return false;
            int n = Mathf.Max(1, Mathf.CeilToInt(q.width / 5)), m = Mathf.Max(1, Mathf.CeilToInt(q.height / 5)); for (int i = 0; i <= n; i++) for (int j = 0; j <= m; j++) { float x = Mathf.Lerp(q.xMin, q.xMax, i / (float)n), z = Mathf.Lerp(q.yMin, q.yMax, j / (float)m); foreach (var r in over) if (r.Near(x, z, r.Half + pad) && r.Off(x, z, out _, out _) < r.Half + pad) return true; } return false;
        }

        /// A freeway's middle line, one of its sides, or a ramp: FreewaySteps draws those, not WestRoadSteps.
        public static bool Free(Road r) => FreeRoads.Contains(r) || Freeways.Exists(f => f.Mid == r);

        /// Is there a street down here? The freeways and their ramps are in Roads too, but they don't count: their columns stand under them.
        public static bool StreetAt(float x, float z, float pad)
        {
            foreach (var r in Roads)
            {
                float reach = r.Half + pad; if (x < r.Box.xMin - reach || x > r.Box.xMax + reach || z < r.Box.yMin - reach || z > r.Box.yMax + reach || FreeRoads.Contains(r) || Freeways.Exists(f => f.Mid == r)) continue;
                if (r.Off(x, z, out _, out _) < reach) return true;
            }
            return false;
        }

        static readonly Dictionary<Road, List<(int i, float[] lats)>> columns = new Dictionary<Road, List<(int i, float[] lats)>>();
        /// What a freeway (its middle line) or a ramp stands on: at which point of its line, and how far to each side. Never in a street,
        /// a house or a deck below. Where it crosses over others a beam reaches across them, from a column on either side.
        public static List<(int i, float[] lats)> Columns(Road r, bool main)
        {
            var all = ColumnSteps(r, main); while (all.MoveNext()) { } return columns[r];
        }
        /// The same, a little at a time: a long road takes a while to find its footing.
        public static IEnumerator ColumnSteps(Road r, bool main)
        {
            if (columns.ContainsKey(r)) yield break; var l = new List<(int i, float[] lats)>(); var plots = new Dictionary<Cell, Plot>(); float last = -1; Freeway own = main ? Freeways.Find(f => f.Mid == r) : null;
            Vector3 Q(int i, float lat) { var d = r.P[Mathf.Min(i + 1, r.P.Count - 1)] - r.P[Mathf.Max(i - 1, 0)]; d.y = 0; d.Normalize(); return r.P[i] + new Vector3(d.z, 0, -d.x) * lat; }
            bool Deck(Vector3 q, float pad, float lo, float hi) { foreach (var o in FreeRoads) { if (o == r || own != null && (o == own.Up || o == own.Down)) continue; float reach = o.Half + pad; if (q.x < o.Box.xMin - reach || q.x > o.Box.xMax + reach || q.z < o.Box.yMin - reach || q.z > o.Box.yMax + reach) continue; if (o.Off(q.x, q.z, out float y, out _) < reach && y > lo && y < hi) return true; } return false; }
            bool House(Vector3 q) { foreach (var c in Cells) if (c.R.Contains(new Vector2(q.x, q.z))) foreach (var h in Plotted(c).Shells) if (q.x > h.Foot.xMin - 1.4f && q.x < h.Foot.xMax + 1.4f && q.z > h.Foot.yMin - 1.4f && q.z < h.Foot.yMax + 1.4f) return true; return false; }
            Plot Plotted(Cell c) { if (!plots.TryGetValue(c, out var p)) plots[c] = p = PlotOf(c); return p; }
            bool Fits(int i, float lat) { var q = Q(i, lat); return !StreetAt(q.x, q.z, 4.6f) && !Deck(q, 1.4f, -1e6f, r.P[i].y - 2) && !House(q); }
            // A long beam runs clear over whatever drives under it, and touches no deck beside it.
            bool Reaches(int i, float a, float b) { for (float q = a - 1; q <= b + 1; q += 1.5f) if (Deck(Q(i, q), 0.8f, r.P[i].y - 6.4f, Mathf.Abs(q) < r.Half ? r.P[i].y - 2 : r.P[i].y + 2)) return false; return true; }
            for (int i = 2; i < r.P.Count - 1; i++)
            {
                if (Pace.Long) yield return null; if (r.P[i].y - TownY < 6.4f) { last = -1; continue; } if (last < 0) last = r.L[i] - 12; float since = r.L[i] - last; if (since < 23) continue;
                if (main ? Fits(i, -6.6f) && Fits(i, 6.6f) : Fits(i, 0)) { l.Add((i, main ? new[] { -6.6f, 6.6f } : new[] { 0f })); last = r.L[i]; continue; }
                if (since < 35) continue; foreach (float lat in main ? new[] { 16f, 18.5f, 21, 24, 27 } : new[] { 6f, 8, 10, 12.5f, 15, 18, 21, 24 }) if (Fits(i, -lat) && Fits(i, lat) && Reaches(i, -lat, lat)) { l.Add((i, new[] { -lat, lat })); last = r.L[i]; break; }
                // No room on one side: a single column beside the road below, with an arm out under the deck.
                if (!main && last < r.L[i]) foreach (float lat in new[] { 5f, -5, 6, -6, 7, -7, 8, -8 }) if (Fits(i, lat) && Reaches(i, Mathf.Min(-2.5f, lat), Mathf.Max(2.5f, lat))) { l.Add((i, new[] { lat })); last = r.L[i]; break; }
            }
            columns[r] = l;
        }

        /// Does another freeway road lie here at this height, so that there's no barrier between the two?
        public static bool Joins(Road me, Freeway mine, Vector3 q, float pad = -0.1f)
        {
            foreach (var r in FreeRoads) { if (r == me || mine != null && (r == mine.Up || r == mine.Down)) continue; float reach = r.Half + pad; if (q.x < r.Box.xMin - reach || q.x > r.Box.xMax + reach || q.z < r.Box.yMin - reach || q.z > r.Box.yMax + reach) continue; if (r.Off(q.x, q.z, out float y, out float s) < reach && s > 0.05f && s < r.Len - 0.05f && Mathf.Abs(y - q.y) < 0.9f) return true; } return false;
        }

        static System.Collections.IEnumerator PlanFreewayDecks(Abroad.Land l)
        {
            foreach (var r in FreeRoads)
            {
                if (Pace.Long) yield return null;
                // Only the points that bend it: a straight deck is two points, and quick to look up.
                var p = new List<Vector3> { r.P[0] }; int last = 0; for (int i = 1; i < r.P.Count; i++) { bool keep = i == r.P.Count - 1; if (!keep) for (int j = last + 1; j <= i && !keep; j++) { float t = (r.L[j] - r.L[last]) / (r.L[i + 1] - r.L[last]); keep = (Vector3.Lerp(r.P[last], r.P[i + 1], t) - r.P[j]).magnitude > 0.03f; } if (keep) { p.Add(r.P[i]); last = i; } }
                l.Decks.Add(Deck(r.Main ? r.Name : "Freeway ramp", r.Half, 0, p));
                // Near the ground the barriers and what fills the space under it stop you; from where you fit under it you walk through below, and the edge stops you above.
                for (int i = 0; i + 1 < r.P.Count; i++)
                {
                    if (Pace.Long) yield return null; Vector3 a = r.P[i], b = r.P[i + 1], m = (a + b) / 2; float up = m.y - TownY; if (up > 3.6f || up < 0.3f) continue; var d = b - a; d.y = 0; d.Normalize(); var right = new Vector3(d.z, 0, -d.x); if (Mathf.Min(Mathf.Abs(d.x), Mathf.Abs(d.z)) > 0.02f) continue;
                    foreach (int e in new[] { -1, 1 }) { var q = m + right * e * (r.Half + 0.3f); if (Joins(r, null, q + right * e * 0.3f)) continue; l.Solid(W(Around(a + right * e * (r.Half + 0.05f), b + right * e * (r.Half + 0.4f))), TownY - 1, m.y + 1); }
                    if (up > 1.3f) l.Solid(W(Around(a - right * r.Half, b + right * r.Half)), TownY - 1, m.y - 1.2f);
                }
            }
            foreach (var f in Freeways) { var w = new Abroad.Way { Name = f.Name, Width = 24, Main = true, High = true }; foreach (var p in f.Mid.P) { var q = W(p); w.P.Add(new Vector2(q.x, q.z)); } w.Close(); l.Ways.Add(w); }
            foreach (var r in Ramps) { var w = new Abroad.Way { Name = "", Width = 6, High = true }; foreach (var p in r.P) { var q = W(p); w.P.Add(new Vector2(q.x, q.z)); } w.Close(); l.Ways.Add(w); }
        }
        static Rect Around(Vector3 a, Vector3 b) => Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
    }

    public partial class Town
    {
        void PlanWestFreeways()
        {
            const int N = 36; float T = West.TownY;
            void Pieces(string name, West.Road r, West.Freeway f)
            {
                for (int i = 0; i + 1 < r.P.Count; i += N) { int a = i, b = Mathf.Min(i + N, r.P.Count - 1); float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f, reach = r.Half + 1; for (int j = a; j <= b; j++) { x0 = Mathf.Min(x0, r.P[j].x); x1 = Mathf.Max(x1, r.P[j].x); z0 = Mathf.Min(z0, r.P[j].z); z1 = Mathf.Max(z1, r.P[j].z); } Put(name, x0 - reach, z0 - reach, x1 + reach, z1 + reach, 1300, T, t => t.FreewaySteps(r, f, a, b)).Hi = 5; }
            }
            foreach (var f in West.Freeways) Pieces("LA freeway " + f.Name, f.Mid, f); foreach (var r in West.Ramps) Pieces("LA freeway ramp", r, null);
            // The green signs over the lanes: which freeway, which way, how far along, two lines.
            foreach (var (road, up, near, top, under) in new[]
            {
                (0, true, 660f, "10 EAST", "LOS ANGELES"), (0, true, 850f, "405", "LAX  ·  BEL AIR"), (0, true, 1700f, "LA CIENEGA BLVD", "EXIT ONLY"), (0, true, 2400f, "WESTERN AVE", "EXIT ONLY"), (0, true, 2890f, "110", "DOWNTOWN  ·  SAN PEDRO"), (0, true, 3500f, "FREEWAY ENDS", "ARTS DISTRICT"),
                (0, false, 3600f, "10 WEST", "SANTA MONICA"), (0, false, 3370f, "110", "HOLLYWOOD  ·  SAN PEDRO"), (0, false, 2880f, "WESTERN AVE", "EXIT ONLY"), (0, false, 2180f, "LA CIENEGA BLVD", "EXIT ONLY"), (0, false, 1320f, "405", "LAX  ·  BEL AIR"), (0, false, 720f, "FREEWAY ENDS", "LINCOLN BLVD"),
                (1, true, -140f, "WILSHIRE BLVD", "WESTWOOD"), (1, true, -760f, "405 NORTH", "VAN NUYS  ·  PALMDALE"), (1, false, -860f, "405 SOUTH", "LAX  ·  LONG BEACH"), (1, false, -660f, "WILSHIRE BLVD", "WESTWOOD"), (1, false, 10f, "10", "LOS ANGELES  ·  SANTA MONICA"),
                (2, true, -140f, "WILSHIRE BLVD", "DOWNTOWN"), (2, true, -590f, "101 NORTH", "HOLLYWOOD"), (2, false, -660f, "WILSHIRE BLVD", "DOWNTOWN"), (2, false, 10f, "10", "SANTA MONICA  ·  ARTS DISTRICT"),
                (3, true, -880f, "635", "LAKE LBJ  ·  GARLAND"), (3, true, -1010f, "635 WEST", "FORT WORTH"), (3, true, -1760f, "FREEWAY ENDS", "BUSH TURNPIKE"), (3, false, -1840f, "75 SOUTH", "DALLAS"), (3, false, -1590f, "635 EAST", "GARLAND  ·  MESQUITE"), (3, false, -900f, "FREEWAY ENDS", "DOWNTOWN DALLAS"),
                (4, true, 8480f, "75", "DALLAS  ·  RICHARDSON"), (4, true, 9400f, "FREEWAY ENDS", "BUSH TURNPIKE"), (4, false, 9420f, "635 WEST", "FORT WORTH"), (4, false, 9130f, "75", "RICHARDSON  ·  DALLAS"),
                (5, true, 960f, "101 SOUTH", "HOLLYWOOD  ·  BURBANK"), (5, true, 1290f, "COLDWATER CYN AVE", "EXIT ONLY"), (5, true, 1900f, "134 EAST", "BURBANK  ·  GLENDALE"), (5, true, 2150f, "OLIVE AVE", "BURBANK STUDIOS"), (5, true, 2800f, "BRAND BLVD", "GLENDALE"), (5, true, 3290f, "FREEWAY ENDS", "CHEVY CHASE DR"),
                (5, false, 3380f, "134 WEST", "BURBANK  ·  VENTURA"), (5, false, 2720f, "OLIVE AVE", "BURBANK STUDIOS"), (5, false, 1930f, "101 NORTH", "SHERMAN OAKS"), (5, false, 1420f, "405", "SANTA MONICA  ·  PALMDALE"), (5, false, 820f, "FREEWAY ENDS", "BALBOA BLVD"),
                (6, true, -1850f, "101", "VENTURA  ·  LOS ANGELES"), (6, true, -2090f, "14 NORTH", "PALMDALE  ·  LANCASTER"), (6, false, -2140f, "101", "VENTURA  ·  LOS ANGELES"), (6, false, -1800f, "405 SOUTH", "WESTWOOD  ·  LAX"),
            })
            {
                var f = West.Freeways[road]; var r = up ? f.Up : f.Down; bool inland = Mathf.Abs(f.Mid.P[0].x - f.Mid.P[f.Mid.P.Count - 1].x) < 1; int at = 0; for (int i = 1; i < r.P.Count; i++) if (Mathf.Abs((inland ? r.P[i].z : r.P[i].x) - near) < Mathf.Abs((inland ? r.P[at].z : r.P[at].x) - near)) at = i; var p = r.P[at]; int n = at; Put("LA freeway sign", p.x - 10, p.z - 10, p.x + 10, p.z + 10, 420, T, t => t.FreewaySignSteps(r, n, top, under)).Hi = 1e5f;
            }
        }

        /// One stretch of freeway (both carriageways) or ramp: deck, barriers, lines, the columns it stands on, lamps between the lanes.
        IEnumerator FreewaySteps(West.Road r, West.Freeway f, int from, int to)
        {
            var k = new Kit { Chart = true }; float T = West.TownY, H = r.Half; bool main = f != null; var tar = main ? Sf("asphalt", "#77787B") : Sf("asphalt", "#6E6F73"); var conc = Sf("concrete", "#C6C0B4"); var side = Sf("concrete", "#B5AFA3"); var white = Pt("#F1EFE8", 0.2f); var yellow = Pt("#F2B92E", 0.25f); float lift = main ? 0.02f : 0.034f; const float Wall = 0.86f, Slab = 1.15f;
            Vector3 Right(int i) { var d = r.P[Mathf.Min(i + 1, r.P.Count - 1)] - r.P[Mathf.Max(i - 1, 0)]; d.y = 0; d.Normalize(); return V(d.z, 0, -d.x); }
            Vector3 At(int i, float lat, float y) { var p = r.P[i] + Right(i) * lat; return V(p.x, p.y - T + y, p.z); }
            // Where the deck comes down too low to walk under (PlanFreewayDecks), it stands on a wall down to the ground, closed at its end.
            bool Filled(int i) { if (i < 0 || i + 1 >= r.P.Count) return false; var d = r.P[i + 1] - r.P[i]; d.y = 0; d.Normalize(); float up = (r.P[i].y + r.P[i + 1].y) / 2 - T; return up <= 3.6f && up >= 0.3f && Mathf.Min(Mathf.Abs(d.x), Mathf.Abs(d.z)) <= 0.02f; }
            bool filled = false; float Low(int i) => filled ? -0.3f - (r.P[i].y - T) : Mathf.Max(-0.3f - (r.P[i].y - T), -Slab);
            void Close(int i, float half) { float low = -0.3f - (r.P[i].y - T); if (low > -Slab) return; var q = new[] { At(i, -half, low), At(i, half, low), At(i, half, -Slab + 0.05f), At(i, -half, -Slab + 0.05f) }; Sheet(k, side, q[0], q[1], q[2], q[3]); Sheet(k, side, q[1], q[0], q[3], q[2]); }
            void Strip(Material m, int i, float l0, float l1, float y) => k.Quad(m, At(i, l0, y), At(i + 1, l0, y), At(i + 1, l1, y), At(i, l1, y), new Vector2(l0, r.L[i]) / 2, new Vector2(l0, r.L[i + 1]) / 2, new Vector2(l1, r.L[i + 1]) / 2, new Vector2(l1, r.L[i]) / 2);
            // A barrier along lateral l, with the side of the deck under it; e = the way out.
            void Edge(int i, float l, int e, bool deep)
            {
                float a = l - e * 0.02f, b = l + e * 0.22f, c = l + e * 0.38f; Sheet(k, conc, At(i, a, 0), At(i + 1, a, 0), At(i + 1, b, Wall), At(i, b, Wall)); Sheet(k, conc, At(i, b, Wall), At(i + 1, b, Wall), At(i + 1, c, Wall), At(i, c, Wall)); Sheet(k, side, At(i, c, deep ? Low(i) : 0), At(i + 1, c, deep ? Low(i + 1) : 0), At(i + 1, c, Wall), At(i, c, Wall));
            }
            for (int i = from; i < to; i++)
            {
                var mid = (r.P[i] + r.P[i + 1]) / 2; var right = Right(i); float y = lift + 0.008f; bool dash = i % 3 == 0;
                filled = Filled(i); if (filled) { if (!Filled(i - 1)) Close(i, H + 0.38f); if (!Filled(i + 1)) Close(i + 1, H + 0.38f); }
                if (main)
                {
                    const float O = West.FreeOff, W = West.FreeHalf; foreach (int e in new[] { -1, 1 })
                    {
                        float a = O - W, b = O + W; Strip(tar, i, e < 0 ? -b : a, e < 0 ? -a : b, lift); Edge(i, e * a, -e, filled); bool open = West.Joins(null, f, mid + right * e * (b + 0.3f)); if (!open) Edge(i, e * b, e, true);
                        Strip(yellow, i, e * (a + 0.6f) - 0.07f, e * (a + 0.6f) + 0.07f, y); if (!open || i % 2 == 0) Strip(white, i, e * (b - 0.75f) - 0.07f, e * (b - 0.75f) + 0.07f, y); if (dash) foreach (float q in new[] { 1f, 2 }) { float at = e * (a + 0.9f + q * 3.8f); Strip(white, i, at - 0.07f, at + 0.07f, y); }
                    }
                    Sheet(k, conc, At(i, -0.6f, Wall), At(i + 1, -0.6f, Wall), At(i + 1, 0.6f, Wall), At(i, 0.6f, Wall)); Sheet(k, side, At(i, -H - 0.38f, Low(i)), At(i + 1, -H - 0.38f, Low(i + 1)), At(i + 1, H + 0.38f, Low(i + 1)), At(i, H + 0.38f, Low(i)));
                }
                else
                {
                    Strip(tar, i, -H, H, lift); bool under = !West.Joins(r, null, mid, -2);
                    foreach (int e in new[] { -1, 1 }) { bool open = West.Joins(r, null, mid + right * e * (H + 0.3f)); if (open) continue; Edge(i, e * H, e, true); Strip(e < 0 ? yellow : white, i, e * (H - 0.4f) - 0.06f, e * (H - 0.4f) + 0.06f, y); }
                    if (under) Sheet(k, side, At(i, -H - 0.38f, Low(i)), At(i + 1, -H - 0.38f, Low(i + 1)), At(i + 1, H + 0.38f, Low(i + 1)), At(i, H + 0.38f, Low(i)));
                }
                if ((i - from) % 4 == 3 || Pace.Long) yield return null;
            }
            var footing = West.ColumnSteps(r, main); while (footing.MoveNext()) yield return null;
            foreach (var (i, lats) in West.Columns(r, main))
            {
                if (Pace.Long) yield return null;
                if (i < from + (from == 0 ? 2 : 0) || i >= to) continue; var right = Right(i); float yaw = Mathf.Atan2(right.x, right.z) * Mathf.Rad2Deg + 90, top = r.P[i].y - T - Slab, l0 = Mathf.Min(main ? -12 : -2.5f, lats[0] - 1.3f), l1 = Mathf.Max(main ? 12 : 2.5f, lats[lats.Length - 1] + 1.3f); var c = At(i, (l0 + l1) / 2, 0);
                k.Box(side, V(c.x, top - 0.6f, c.z), V(1.9f, 1.3f, l1 - l0), yaw + 90, 0.5f, false, true);
                foreach (float q in lats) { var g = At(i, q, 0); k.Cyl(conc, V(g.x, -0.1f, g.z), 0.85f, top - 1.1f, 14, false); k.Cyl(side, V(g.x, -0.1f, g.z), 1.15f, 0.45f, 14); k.Cyl(side, V(g.x, top - 1.75f, g.z), 0.85f, 0.55f, 14, false, 0.5f, 1.2f); Solids.Add(new Rect(g.x - 0.78f, g.z - 0.78f, 1.56f, 1.56f)); }
            }
            yield return null; if (main) for (int i = from + 6; i < to; i += 12) { if (Pace.Long) yield return null; if (West.Roofed(r.P[i].x, r.P[i].z, 2, out _) && Above(r.P[i])) continue; var p = At(i, 0, Wall); RoadLamp(k, p, Right(i), 9); RoadLamp(k, p, -Right(i), 9); }
            bool Above(Vector3 q) { foreach (var o in West.FreeRoads) if (o != f.Up && o != f.Down && o.Near(q.x, q.z, o.Half + 3) && o.Off(q.x, q.z, out float y, out _) < o.Half + 3 && y > q.y + 2) return true; return false; }
            var steps = k.BuildSteps(root, main ? "Freeway" : "Ramp", true, true); while (steps.MoveNext()) yield return null; PaintNear(k.Built, white, yellow);
        }

        IEnumerator FreewaySignSteps(West.Road r, int i, string top, string under)
        {
            var k = new Kit { Chart = true }; var d = r.P[Mathf.Min(i + 1, r.P.Count - 1)] - r.P[Mathf.Max(i - 1, 0)]; d.y = 0; d.Normalize(); var right = V(d.z, 0, -d.x); var p = r.P[i] - Vector3.up * West.TownY; var steel = Pt("#9AA2A7", 0.55f); var green = Pt("#0E6B43", 0.4f); var white = Pt("#F7F7F2", 0.3f); float yaw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg, h = 6.6f;
            foreach (float l in new[] { -West.FreeHalf - 0.7f, West.FreeHalf + 0.75f }) k.Cyl(steel, p + right * l + Vector3.up * (l > 0 ? -0.9f : 0.8f), 0.2f, h + (l > 0 ? 2.9f : 1.2f), 10); foreach (float y in new[] { h, h + 1.4f }) k.Tube(steel, p + right * -7.3f + Vector3.up * y, p + right * 7.35f + Vector3.up * y, 0.1f, 8); for (int j = 0; j < 7; j++) k.Tube(steel, p + right * (-7.3f + j * 2.1f) + Vector3.up * (h + (j % 2) * 1.4f), p + right * (-5.2f + j * 2.1f) + Vector3.up * (h + ((j + 1) % 2) * 1.4f), 0.06f, 6);
            var c = p + right * 1.4f + Vector3.up * (h + 1) - d * 0.35f; k.Box(white, c, V(9.4f, 3.2f, 0.1f), yaw, 0.5f, true, true); k.Box(green, c - d * 0.04f, V(9.2f, 3, 0.1f), yaw, 0.5f, true, true); Sign(c - d * 0.11f + Vector3.up * 0.62f, yaw, top, "#F7F7F2", 8.6f, 1.25f, root); Sign(c - d * 0.11f - Vector3.up * 0.72f, yaw, under, "#F7F7F2", 8.6f, 0.95f, root);
            var steps = k.BuildSteps(root, "Freeway sign", true, true); while (steps.MoveNext()) yield return null;
        }
    }

    public partial class Life
    {
        /// Puts a driver on a freeway near you, somewhere you aren't looking. They keep their lane, and turn round where it ends.
        bool PutOnFreeway(AwayDriver d, Vector3 me)
        {
            var s = West.S(me.x, me.z); bool texas = s.y > West.TxFrom; var f = West.Freeways[texas ? Random.Range(3, 5) : s.x < -1600 ? Random.Range(5, West.Freeways.Count) : Random.Range(0, 3)]; var r = Random.value < 0.5f ? f.Up : f.Down; if (s.x < r.Box.xMin - 200 || s.x > r.Box.xMax + 200 || s.y < r.Box.yMin - 200 || s.y > r.Box.yMax + 200) return false;
            for (int go = 0; go < 24; go++)
            {
                int i = Random.Range(2, r.P.Count - 8); var p = West.W(r.P[i]); float far = (Flat(p) - Flat(me)).magnitude; if (far < 80 || far > 300) continue; var seen = Rig.Cam.WorldToViewportPoint(p + Vector3.up); if (far < 230 && seen.z > 0 && seen.x > -0.1f && seen.x < 1.1f) continue;
                bool full = false; foreach (var o in awayDrivers) if (o != d && (o.At - p).magnitude < 22) full = true; if (full) continue;
                d.Free = r; d.FreeAt = i; d.FreeLane = -3.7f + Random.Range(0, 3) * 3.8f; d.Line.Clear(); d.Top.Clear(); d.Cruise = 22 + Random.value * 6 - d.FreeLane * 0.4f; d.Speed = d.Cruise; d.Along = d.Dodge = d.Stuck = 0; d.Shift = Vector3.zero; AheadFree(d); d.At = d.Line[0]; if (d.Car != null) d.Car.transform.SetPositionAndRotation(d.At, Quaternion.LookRotation(d.Line[1] - d.Line[0])); return d.Line.Count > 1;
            }
            return false;
        }

        void AheadFree(AwayDriver d)
        {
            float left = -d.Along; for (int i = 0; i + 1 < d.Line.Count; i++) left += (d.Line[i + 1] - d.Line[i]).magnitude; void Add(Vector3 p, float top) { if (d.Line.Count > 0) left += (p - d.Line[d.Line.Count - 1]).magnitude; d.Line.Add(p); d.Top.Add(top); }
            for (int guard = 0; (left < 110 || d.Line.Count < 3) && guard < 60; guard++)
            {
                var r = d.Free; if (d.FreeAt < r.P.Count) { float s = r.L[d.FreeAt]; var p = r.P[d.FreeAt]; var w = r.Dir(s); w.y = 0; w.Normalize(); Add(West.W(p + new Vector3(w.z, 0, -w.x) * d.FreeLane), s > r.Len - 30 ? 9 : 40); d.FreeAt++; continue; }
                // Down on the street at the end: round, and back up the other side.
                foreach (var f in West.Freeways) if (r == f.Up || r == f.Down) { var o = r == f.Up ? f.Down : f.Up; var a = r.P[r.P.Count - 1]; var b = o.P[0]; var w = r.Dir(r.Len - 1); w.y = 0; w.Normalize(); var side = new Vector3(w.z, 0, -w.x); a += side * d.FreeLane; b -= side * d.FreeLane; for (int i = 1; i < 8; i++) { float t = i / 8f * Mathf.PI; Add(West.W((a + b) / 2 + (a - b) / 2 * Mathf.Cos(t) + w * Mathf.Sin(t) * 5), 5); } d.Free = o; d.FreeAt = 0; break; }
            }
        }
    }
}
