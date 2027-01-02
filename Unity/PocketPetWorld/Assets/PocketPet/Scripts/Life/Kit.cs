using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Builds lots of small parts (window sills, shutters, cornices, roof tiles, seats) into a
    /// few big meshes, one per material, so a whole detailed street costs a handful of draw
    /// calls instead of thousands of game objects. Faces are flat shaded; UVs are in meters
    /// (times a per-part scale) so textures tile evenly whatever the part's size.
    public class Kit
    {
        internal class Part
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<int> T = new List<int>();
        }

        readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();
        readonly List<Material> order = new List<Material>();

        public int Verts { get { int n = 0; foreach (var p in parts.Values) n += p.V.Count; return n; } }

        /// Every triangle, as its box: what a shop's floor plan is read from.
        public void Boxes(System.Action<Vector3, Vector3> each)
        {
            foreach (var p in parts.Values)
                for (int i = 0; i + 2 < p.T.Count; i += 3)
                {
                    Vector3 a = p.V[p.T[i]], b = p.V[p.T[i + 1]], c = p.V[p.T[i + 2]];
                    each(Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
                }
        }

        /// Plain colors share one material: each color is a dot on a small chart and its faces point at
        /// that dot. A shop with thirty colors of goods then costs a few draw calls, not thirty.
        public bool Chart;
        /// Only ever seen from far away: patterned walls and roofs become their average color, and so one shape.
        public bool Far;

        const int ChartSize = 64;
        static Texture2D chart;
        static bool chartDirty;
        static int chartNext;
        static readonly Dictionary<string, Material> chartMats = new Dictionary<string, Material>();
        static readonly Dictionary<Material, (Material m, Vector2 at)> charted = new Dictionary<Material, (Material, Vector2)>();

        /// A shape whose color was never made: it gets plain gray, and the log says who asked, so that one slip can't stop a whole city.
        static readonly HashSet<string> missingTold = new HashSet<string>();
        static Material Missing()
        {
            string who = StackTraceUtility.ExtractStackTrace(); if (missingTold.Add(who)) Debug.LogError("[PocketPet] Exception avoided: a shape without a material, drawn gray, from " + who.Replace("PocketPet.", "").Replace("\n", " < "));
            return Shapes.Mat(new Color(0.55f, 0.55f, 0.55f), 0.2f);
        }

        static bool OnChart(Material m, out Material shared, out Vector2 at)
        {
            if (m is null) { shared = null; at = default; return false; }
            if (charted.TryGetValue(m, out var hit)) { shared = hit.m; at = hit.at; return shared != null; }
            shared = null; at = default;
            bool glow = Shapes.IsGlow(m, out var color); float smooth = 0;
            bool fits = glow || (Shapes.IsPlain(m, out color, out smooth) && smooth < 0.9f && color.a > 0.99f);
            if (!fits || chartNext >= ChartSize * ChartSize) { charted[m] = (null, default); return false; }
            if (chart == null) chart = new Texture2D(ChartSize, ChartSize, TextureFormat.RGBA32, false) { name = "Color chart", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float shine = smooth < 0.25f ? 0.15f : smooth < 0.52f ? 0.38f : 0.66f;
            string key = glow ? "glow" : shine.ToString("0.00");
            if (!chartMats.TryGetValue(key, out shared) || shared == null)
            {
                shared = new Material(glow ? Shapes.Glow(Color.white) : Shapes.Mat(Color.white, shine)) { name = "Chart " + key };
                shared.SetTexture("_BaseMap", chart);
                chartMats[key] = shared;
            }
            int x = chartNext % ChartSize, y = chartNext / ChartSize; chartNext++;
            chart.SetPixel(x, y, color); chartDirty = true;
            at = new Vector2((x + 0.5f) / ChartSize, (y + 0.5f) / ChartSize);
            charted[m] = (shared, at);
            return true;
        }

        /// The spot on the color chart that stands for a surface seen from hundreds of metres away.
        public static bool FarInk(Material m, out Material shared, out Vector2 at) => OnChart(Surf.Flat(m, true), out shared, out at);
        /// The chart itself, and the dot on it for any color (one for each step of it you could tell apart from far off).
        public static Texture2D ChartSheet => chart;
        public static bool Dot(Color c, out Vector2 at) { float S(float v) => Mathf.Round(Mathf.Clamp01(v) * 64) / 64; return OnChart(Shapes.Mat(new Color(S(c.r), S(c.g), S(c.b), 1), 0.15f), out _, out at); }
        public static int Dots => chartNext;
        public static void InkDry() { if (chartDirty) { chart.Apply(false); chartDirty = false; } }

        Part Of(Material m)
        {
            if (m is null) m = Missing();
            if (!parts.TryGetValue(m, out var p)) { p = spare.Count > 0 ? spare.Pop() : new Part(); parts[m] = p; order.Add(m); }
            return p;
        }

        /// Everything in another kit, moved by at. Both must chart their colors, or neither.
        public void Add(Kit other, Vector3 at)
        {
            foreach (var m in other.order)
            {
                var q = other.parts[m]; var p = Of(m); int n = p.V.Count; foreach (var v in q.V) p.V.Add(v + at); p.N.AddRange(q.N); p.U.AddRange(q.U); foreach (int t in q.T) p.T.Add(t + n);
            }
        }

        /// One flat four-sided face: a, b, c, d go around it clockwise seen from the front
        /// (so Cross(b - a, d - a) points out of the front).
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            if (Far) m = Surf.Flat(m); if (Chart && OnChart(m, out var shared, out var dot)) { m = shared; ua = ub = uc = ud = dot; }
            var p = Of(m);
            var n = Facing(Vector3.Cross(b - a, d - a), Vector3.Cross(c - b, a - b), Vector3.Cross(d - c, b - c));
            int i = p.V.Count;
            p.V.Add(a); p.V.Add(b); p.V.Add(c); p.V.Add(d);
            p.N.Add(n); p.N.Add(n); p.N.Add(n); p.N.Add(n);
            p.U.Add(ua); p.U.Add(ub); p.U.Add(uc); p.U.Add(ud);
            p.T.Add(i); p.T.Add(i + 1); p.T.Add(i + 2);
            p.T.Add(i); p.T.Add(i + 2); p.T.Add(i + 3);
        }

        /// Which way a face points, from the crosses at its corners (one can be empty where two corners meet).
        /// Not Vector3.normalized: that gives zero for faces under a few millimeters, such as the end of a
        /// spoke, and a face pointing nowhere lights up as a blinding white spot.
        static Vector3 Facing(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = a.sqrMagnitude > b.sqrMagnitude ? a : b;
            if (c.sqrMagnitude > n.sqrMagnitude) n = c;
            n *= 1e4f;
            float len = n.magnitude;
            return len > 1e-6f ? n / len : Vector3.up;
        }

        public void Tri(Material m, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            if (Far) m = Surf.Flat(m); if (Chart && OnChart(m, out var shared, out var dot)) { m = shared; ua = ub = uc = dot; }
            var p = Of(m);
            var n = Facing(Vector3.Cross(b - a, c - a), Vector3.zero, Vector3.zero);
            int i = p.V.Count;
            p.V.Add(a); p.V.Add(b); p.V.Add(c);
            p.N.Add(n); p.N.Add(n); p.N.Add(n);
            p.U.Add(ua); p.U.Add(ub); p.U.Add(uc);
            p.T.Add(i); p.T.Add(i + 1); p.T.Add(i + 2);
        }

        /// A quad with UVs taken from its own edges in meters (u along a->d, v along a->b) times scale.
        public void Face(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 scale, Vector2 offset = default)
        {
            float w = (d - a).magnitude, h = (b - a).magnitude;
            var o = offset;
            Quad(m, a, b, c, d, o, o + new Vector2(0, h * scale.y), o + new Vector2(w * scale.x, h * scale.y), o + new Vector2(w * scale.x, 0));
        }

        /// A box: center, size, turned by rot. uv = texture repeats per meter on each face.
        public void Box(Material m, Vector3 c, Vector3 s, Quaternion rot, Vector2 uv, bool top = true, bool bottom = false)
        {
            var e = s / 2;
            Vector3 P(float x, float y, float z) => c + rot * new Vector3(x * e.x, y * e.y, z * e.z);
            // Sides seen from outside: lower-left, upper-left, upper-right, lower-right.
            Face(m, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), uv);     // -z
            Face(m, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), uv);         // +z
            Face(m, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), uv);     // -x
            Face(m, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), uv);         // +x
            if (top) Face(m, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), uv);
            if (bottom) Face(m, P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), uv);
        }

        public void Box(Material m, Vector3 c, Vector3 s, float yaw = 0, float uv = 0.5f, bool top = true, bool bottom = false)
            => Box(m, c, s, Quaternion.Euler(0, yaw, 0), Vector2.one * uv, top, bottom);

        /// A box standing on y0 (so c.y is its foot, not its middle).
        public void Block(Material m, Vector3 foot, Vector3 s, float yaw = 0, float uv = 0.5f, bool top = true)
            => Box(m, foot + Vector3.up * (s.y / 2), s, yaw, uv, top);

        /// A pitched roof over a rectangle (length along local x, depth along local z), ridge along x.
        /// Two sloped planes plus the two gable triangles (in the wall material if given).
        public void Gable(Material roof, Material gableWall, Vector3 center, float len, float depth, float rise, float yaw, float overhang = 0.35f, float uv = 0.5f)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            float hx = len / 2 + overhang, hz = depth / 2 + overhang;
            Vector3 P(float x, float y, float z) => center + r * new Vector3(x, y, z);
            float drop = overhang * rise / (depth / 2);
            var l0 = P(-hx, -drop, -hz); var l1 = P(hx, -drop, -hz);
            var r0 = P(-hx, -drop, hz); var r1 = P(hx, -drop, hz);
            var t0 = P(-hx, rise, 0); var t1 = P(hx, rise, 0);
            Face(roof, l1, t1, t0, l0, Vector2.one * uv);
            Face(roof, r0, t0, t1, r1, Vector2.one * uv);
            // Underside of the eaves so the roof isn't paper thin from below.
            Face(roof, l0, t0, t1, l1, Vector2.one * uv);
            Face(roof, r1, t1, t0, r0, Vector2.one * uv);
            if (gableWall != null)
            {
                float gx = len / 2;
                Tri(gableWall, P(-gx, 0, -depth / 2), P(-gx, 0, depth / 2), P(-gx, rise * (1 - 0.0f), 0), new Vector2(0, 0), new Vector2(depth * uv, 0), new Vector2(depth * uv / 2, rise * uv));
                Tri(gableWall, P(gx, 0, depth / 2), P(gx, 0, -depth / 2), P(gx, rise, 0), new Vector2(0, 0), new Vector2(depth * uv, 0), new Vector2(depth * uv / 2, rise * uv));
            }
        }

        /// A hipped roof: four slopes rising to a short ridge (a pyramid when len == depth).
        public void Hip(Material roof, Vector3 center, float len, float depth, float rise, float yaw, float overhang = 0.4f, float uv = 0.5f)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            float hx = len / 2 + overhang, hz = depth / 2 + overhang;
            float ridge = Mathf.Max(0, hx - hz);
            Vector3 P(float x, float y, float z) => center + r * new Vector3(x, y, z);
            var a = P(-hx, 0, -hz); var b = P(hx, 0, -hz); var c = P(hx, 0, hz); var d = P(-hx, 0, hz);
            var t0 = P(-ridge, rise, 0); var t1 = P(ridge, rise, 0);
            Face(roof, a, t0, t1, b, Vector2.one * uv);
            Face(roof, c, t1, t0, d, Vector2.one * uv);
            Tri(roof, a, d, t0, new Vector2(0, 0), new Vector2(2 * hz * uv, 0), new Vector2(hz * uv, rise * uv));
            Tri(roof, c, b, t1, new Vector2(0, 0), new Vector2(2 * hz * uv, 0), new Vector2(hz * uv, rise * uv));
            // The eaves from below: without this, the roof seems to float when you stand close under it.
            var up = Vector3.up * 0.03f; Face(roof, a + up, b + up, c + up, d + up, Vector2.one * uv);
        }

        /// An upright cylinder (or prism with few sides) from foot y up by h.
        public void Cyl(Material m, Vector3 foot, float radius, float h, int sides = 12, bool cap = true, float uv = 0.5f, float topRadius = -1)
        {
            if (topRadius < 0) topRadius = radius;
            float circ = 2 * Mathf.PI * radius;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                float u0 = circ * uv * i / sides, u1 = circ * uv * (i + 1) / sides;
                Quad(m, foot + d0 * radius, foot + d0 * topRadius + Vector3.up * h, foot + d1 * topRadius + Vector3.up * h, foot + d1 * radius,
                    new Vector2(u0, 0), new Vector2(u0, h * uv), new Vector2(u1, h * uv), new Vector2(u1, 0));
                if (cap && topRadius > 0.001f)
                    Tri(m, foot + Vector3.up * h, foot + d1 * topRadius + Vector3.up * h, foot + d0 * topRadius + Vector3.up * h,
                        new Vector2(0, 0), new Vector2(d1.x, d1.z) * topRadius * uv, new Vector2(d0.x, d0.z) * topRadius * uv);
            }
        }

        /// A cylinder lying along a direction (pipes, fuselages, engines, rails).
        public void Tube(Material m, Vector3 a, Vector3 b, float radius, int sides = 10, bool caps = true, float radiusB = -1, float uv = 0.5f)
        {
            if (radiusB < 0) radiusB = radius;
            var ax = b - a; float len = ax.magnitude;
            if (len < 1e-5f) return;
            var f = ax / len;
            var up = Mathf.Abs(f.y) > 0.9f ? Vector3.right : Vector3.up;
            var x = Vector3.Cross(up, f).normalized; var y = Vector3.Cross(f, x);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var d0 = x * Mathf.Cos(a0) + y * Mathf.Sin(a0); var d1 = x * Mathf.Cos(a1) + y * Mathf.Sin(a1);
                Quad(m, a + d1 * radius, b + d1 * radiusB, b + d0 * radiusB, a + d0 * radius,
                    new Vector2((i + 1) * uv, 0), new Vector2((i + 1) * uv, len * uv), new Vector2(i * uv, len * uv), new Vector2(i * uv, 0));
                if (caps)
                {
                    if (radius > 0.001f) Tri(m, a, a + d1 * radius, a + d0 * radius, Vector2.zero, Vector2.right, Vector2.up);
                    if (radiusB > 0.001f) Tri(m, b, b + d0 * radiusB, b + d1 * radiusB, Vector2.zero, Vector2.right, Vector2.up);
                }
            }
        }

        /// A soft surface through a grid of points, lit smoothly across its cells. pick gives each cell's material, null for a hole.
        /// Clockwise from the front: (i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j).
        public void Sheet(Vector3[,] g, System.Func<int, int, Material> pick)
        {
            int w = g.GetLength(0), h = g.GetLength(1); var n = new Vector3[w, h];
            for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) n[i, j] = Facing(Vector3.Cross(g[i, Mathf.Min(j + 1, h - 1)] - g[i, Mathf.Max(j - 1, 0)], g[Mathf.Min(i + 1, w - 1), j] - g[Mathf.Max(i - 1, 0), j]), Vector3.zero, Vector3.zero);
            for (int i = 0; i + 1 < w; i++) for (int j = 0; j + 1 < h; j++)
            {
                var m = pick(i, j); if (m == null) continue; var dot = Vector2.zero; if (Chart && OnChart(m, out var shared, out var at)) { m = shared; dot = at; }
                var p = Of(m); int k = p.V.Count;
                foreach (var (x, y) in new[] { (i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j) }) { p.V.Add(g[x, y]); p.N.Add(n[x, y]); p.U.Add(dot); }
                p.T.Add(k); p.T.Add(k + 1); p.T.Add(k + 2); p.T.Add(k); p.T.Add(k + 2); p.T.Add(k + 3);
            }
        }

        /// Part of a big soft surface (a cave's wall, floor or roof): its corners are shared, so it takes a quarter of the room,
        /// and the way it's lit is given for the whole surface, so parts of it meet without a seam. Clockwise like Sheet; want skips cells.
        public void Skin(Material m, Vector3[,] g, Vector3[,] n, Vector2[,] u, int i0, int i1, int j0, int j1, System.Func<int, int, bool> want = null)
        {
            var p = Of(m); int h = j1 - j0 + 1; var at = new int[(i1 - i0 + 1) * h];
            int Corner(int i, int j) { int q = (i - i0) * h + j - j0; if (at[q] == 0) { p.V.Add(g[i, j]); p.N.Add(n[i, j]); p.U.Add(u[i, j]); at[q] = p.V.Count; } return at[q] - 1; }
            for (int i = i0; i < i1; i++) for (int j = j0; j < j1; j++)
            {
                if (want != null && !want(i, j)) continue;
                int a = Corner(i, j), b = Corner(i, j + 1), c = Corner(i + 1, j + 1), d = Corner(i + 1, j);
                // Folded along whichever corner to corner is flatter, so slopes have no saw teeth.
                if ((g[i, j] - g[i + 1, j + 1]).sqrMagnitude <= (g[i, j + 1] - g[i + 1, j]).sqrMagnitude) { p.T.Add(a); p.T.Add(b); p.T.Add(c); p.T.Add(a); p.T.Add(c); p.T.Add(d); } else { p.T.Add(a); p.T.Add(b); p.T.Add(d); p.T.Add(b); p.T.Add(c); p.T.Add(d); }
            }
        }

        /// A dome (half sphere, squashed to height h) sitting on foot.
        public void Dome(Material m, Vector3 foot, float radius, float h, int sides = 16, int rings = 6, float uv = 0.5f)
        {
            for (int j = 0; j < rings; j++)
            {
                float p0 = j * Mathf.PI / 2 / rings, p1 = (j + 1) * Mathf.PI / 2 / rings;
                float r0 = Mathf.Cos(p0) * radius, r1 = Mathf.Cos(p1) * radius, y0 = Mathf.Sin(p0) * h, y1 = Mathf.Sin(p1) * h;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                    var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    Quad(m, foot + d0 * r0 + Vector3.up * y0, foot + d0 * r1 + Vector3.up * y1, foot + d1 * r1 + Vector3.up * y1, foot + d1 * r0 + Vector3.up * y0,
                        new Vector2(i * uv, j * uv), new Vector2(i * uv, (j + 1) * uv), new Vector2((i + 1) * uv, (j + 1) * uv), new Vector2((i + 1) * uv, j * uv));
                }
            }
        }

        /// A flat disc (fountain basins, table tops) facing up.
        public void Disc(Material m, Vector3 c, float radius, int sides = 16, float uv = 0.5f)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius; var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius;
                Tri(m, c, c + d1, c + d0, new Vector2(c.x, c.z) * uv, new Vector2(c.x + d1.x, c.z + d1.z) * uv, new Vector2(c.x + d0.x, c.z + d0.z) * uv);
            }
        }

        /// A flat band round a point (painted circles, stone rims, paving), facing up.
        public void Flat(Material m, Vector3 c, float r0, float r1, int sides = 24, float uv = 0.5f)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides; var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector2 U(Vector3 d, float r) => new Vector2(c.x + d.x * r, c.z + d.z * r) * uv; if (r0 > 0.001f) Tri(m, c + d0 * r0, c + d1 * r1, c + d0 * r1, U(d0, r0), U(d1, r1), U(d0, r1)); Tri(m, c + d0 * r0, c + d1 * r0, c + d1 * r1, U(d0, r0), U(d1, r0), U(d1, r1));
            }
        }

        /// A flat ground patch with UVs in world meters times uv.
        /// Every floor laid while this is on: a city abroad looks here for its big squares.
        public static List<(Material m, Rect r, float y)> Laid;
        public void Ground(Material m, Rect r, float y, float uv = 0.5f)
        {
            if (Laid != null && r.width > 0.5f && r.height > 0.5f) Laid.Add((m, r, y));
            // Abroad, where sheets are laid at their place in the world, a ramp down to a garage is a hole in each of them.
            if (r.yMax < -5000)
            {
                List<Rect> left = null;
                foreach (var b in Basement.All)
                {
                    // Lower than the street (the sea under a quay) it would run through the hall too.
                    if (!b.Far || y > b.Origin.y + 1.5f || y < b.Origin.y - b.Deep - 1) continue;
                    var cut = y < b.Origin.y - 0.3f ? b.Whole : b.Cut; if (cut.Overlaps(r)) left = Basement.Without(left ?? new List<Rect> { r }, cut);
                }
                if (left != null) { foreach (var part in left) if (part.width > 0.005f && part.height > 0.005f) Sheet(m, part, y, uv); return; }
            }
            Sheet(m, r, y, uv);
        }

        void Sheet(Material m, Rect r, float y, float uv)
        {
            Quad(m, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMin, y, r.yMax), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMax, y, r.yMin),
                new Vector2(r.xMin, r.yMin) * uv, new Vector2(r.xMin, r.yMax) * uv, new Vector2(r.xMax, r.yMax) * uv, new Vector2(r.xMax, r.yMin) * uv);
        }

        /// A level triangle of ground abroad, left open where a ramp goes down. T gives a point's place in the picture.
        public void Flat(Material m, Vector3 a, Vector3 b, Vector3 c, System.Func<Vector3, Vector2> T)
        {
            var left = new List<List<Vector3>> { new List<Vector3> { a, b, c } };
            foreach (var g in Basement.All)
            {
                if (!g.Far || Mathf.Abs(a.y - g.Origin.y) > 1.5f || !g.Cut.Overlaps(Rect.MinMaxRect(PocketPet.Num.Min(a.x, b.x, c.x), PocketPet.Num.Min(a.z, b.z, c.z), PocketPet.Num.Max(a.x, b.x, c.x), PocketPet.Num.Max(a.z, b.z, c.z)))) continue;
                var cut = g.Cut; var next = new List<List<Vector3>>();
                foreach (var whole in left)
                {
                    // Slice off what lies past each side of the hole; what remains after four slices is the hole.
                    var rest = whole;
                    for (int i = 0; i < 4 && rest.Count > 2; i++)
                    {
                        float Past(Vector3 p) => i == 0 ? cut.xMin - p.x : i == 1 ? p.x - cut.xMax : i == 2 ? cut.yMin - p.z : p.z - cut.yMax;
                        var beyond = new List<Vector3>(); var within = new List<Vector3>();
                        for (int j = 0; j < rest.Count; j++)
                        {
                            Vector3 p = rest[j], q = rest[(j + 1) % rest.Count]; float u = Past(p), v = Past(q);
                            if (u >= 0) beyond.Add(p); if (u <= 0) within.Add(p);
                            if (u > 0 && v < 0 || u < 0 && v > 0) { var on = Vector3.Lerp(p, q, u / (u - v)); beyond.Add(on); within.Add(on); }
                        }
                        if (beyond.Count > 2) next.Add(beyond); rest = within;
                    }
                }
                left = next;
            }
            foreach (var part in left) for (int i = 1; i + 1 < part.Count; i++) Tri(m, part[0], part[i], part[i + 1], T(part[0]), T(part[i]), T(part[i + 1]));
        }

        /// One square of rolling ground abroad (corners near-left, far-left, far-right, near-right, in the world), left open where a ramp goes down.
        public void Hill(Material m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector2 t0, Vector2 t1, Vector2 t2, Vector2 t3)
        {
            var r = Rect.MinMaxRect(p0.x, p0.z, p2.x, p2.z);
            foreach (var b in Basement.All)
            {
                if (!b.Far || !b.Cut.Overlaps(r)) continue;
                foreach (var part in Basement.Without(new List<Rect> { r }, b.Cut))
                {
                    float x0 = (part.xMin - r.xMin) / r.width, x1 = (part.xMax - r.xMin) / r.width, z0 = (part.yMin - r.yMin) / r.height, z1 = (part.yMax - r.yMin) / r.height;
                    Vector3 P(float x, float z) => Vector3.Lerp(Vector3.Lerp(p0, p1, z), Vector3.Lerp(p3, p2, z), x); Vector2 T(float x, float z) => Vector2.Lerp(Vector2.Lerp(t0, t1, z), Vector2.Lerp(t3, t2, z), x);
                    if (part.width > 0.005f && part.height > 0.005f) Quad(m, P(x0, z0), P(x0, z1), P(x1, z1), P(x1, z0), T(x0, z0), T(x0, z1), T(x1, z1), T(x1, z0));
                }
                return;
            }
            Quad(m, p0, p1, p2, p3, t0, t1, t2, t3);
        }

        /// A ring wall (round arena, tower drums): outside face of a band between radii, open on top.
        public void Ring(Material m, Vector3 foot, float radius, float h, int sides, float a0Deg = 0, float a1Deg = 360, bool inside = false, float uv = 0.5f)
        {
            float span = (a1Deg - a0Deg) * Mathf.Deg2Rad, s0 = a0Deg * Mathf.Deg2Rad;
            for (int i = 0; i < sides; i++)
            {
                float a0 = s0 + span * i / sides, a1 = s0 + span * (i + 1) / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius; var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius;
                float u0 = radius * (a0 - s0) * uv, u1 = radius * (a1 - s0) * uv;
                if (inside) Quad(m, foot + d1, foot + d1 + Vector3.up * h, foot + d0 + Vector3.up * h, foot + d0, new Vector2(u1, 0), new Vector2(u1, h * uv), new Vector2(u0, h * uv), new Vector2(u0, 0));
                else Quad(m, foot + d0, foot + d0 + Vector3.up * h, foot + d1 + Vector3.up * h, foot + d1, new Vector2(u0, 0), new Vector2(u0, h * uv), new Vector2(u1, h * uv), new Vector2(u1, 0));
            }
        }

        /// Which way each face's texture runs, so bumps are lit from the right side.
        internal static List<Vector4> Tangents(List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t, List<Vector4> list = null)
        {
            list ??= stan; list.Clear();
            for (int i = 0; i < v.Count; i++) list.Add(new Vector4(1, 0, 0, -1));
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                Vector3 e1 = v[b] - v[a], e2 = v[c] - v[a]; Vector2 d1 = u[b] - u[a], d2 = u[c] - u[a];
                float det = d1.x * d2.y - d2.x * d1.y;
                if (Mathf.Abs(det) < 1e-12f) continue;
                Vector3 along = ((e1 * d2.y - e2 * d1.y) / det).normalized, up = (e2 * d1.x - e1 * d2.x) / det;
                float w = Vector3.Dot(Vector3.Cross(n[a], along), up) < 0 ? -1 : 1;
                var tan = new Vector4(along.x, along.y, along.z, w);
                list[a] = tan; list[b] = tan; list[c] = tan;
            }
            return list;
        }

        /// Makes the meshes (one object per material, split under 65k vertices) under parent.
        public const string KitMesh = "kit mesh";

        /// The triangles go into squares of ground; the very long ones (floors, roads) go together.
        internal static void IntoSquares(List<Vector3> v, List<int> t, Dictionary<long, List<int>> squares)
        {
            int top = -1; List<int> into = null; long of = long.MinValue;
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                if (into == null || a > top && b > top && c > top)
                {
                    Vector3 p = v[a], q = v[b], o = v[c]; float x0 = Mathf.Min(p.x, Mathf.Min(q.x, o.x)), x1 = Mathf.Max(p.x, Mathf.Max(q.x, o.x)), z0 = Mathf.Min(p.z, Mathf.Min(q.z, o.z)), z1 = Mathf.Max(p.z, Mathf.Max(q.z, o.z));
                    long key = Mathf.Max(x1 - x0, z1 - z0) > ShadeSquare ? long.MaxValue : ((long)Mathf.FloorToInt((x0 + x1) / 2 / ShadeSquare) << 32) ^ (uint)Mathf.FloorToInt((z0 + z1) / 2 / ShadeSquare);
                    if (into == null || key != of) { of = key; if (!squares.TryGetValue(key, out into)) squares[key] = into = new List<int>(); }
                }
                top = Mathf.Max(top, Mathf.Max(a, Mathf.Max(b, c))); into.Add(a); into.Add(b); into.Add(c);
            }
        }

        /// The lists one kit works in while it's put up, handed on to the next one: a kit put up a little at a time holds on to its own.
        internal class Bench
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<Vector4> Along = new List<Vector4>(); public readonly List<int> T = new List<int>();
            public readonly Dictionary<long, List<int>> Squares = new Dictionary<long, List<int>>(); public readonly List<Vector3> V2 = new List<Vector3>(), N2 = new List<Vector3>(); public readonly MeshThin.Sorter Sorter = new MeshThin.Sorter(); public readonly List<Vector3> WV = new List<Vector3>(), WN = new List<Vector3>();
            // Where each corner of a part went in the shape being filled, good only where Mark holds this shape's number.
            public int[] Map = new int[4000], Mark = new int[4000]; public int Round;
            public void Room(int n) { if (Map.Length < n) { Map = new int[n + n / 2]; Mark = new int[Map.Length]; } }
            public void Clear() { V.Clear(); N.Clear(); U.Clear(); Along.Clear(); T.Clear(); Squares.Clear(); V2.Clear(); N2.Clear(); WV.Clear(); WN.Clear(); Sorter.Clear(); }
        }
        static readonly Stack<Bench> benches = new Stack<Bench>();
        static Bench Borrow() => benches.Count > 0 ? benches.Pop() : new Bench();
        static void Return(Bench b) { b.Clear(); if (benches.Count < 3 && (!settled || b.V.Capacity < 140000)) benches.Push(b); }

        /// Everything in the kit as a single shape that is never seen and only casts the shadow. The sun
        /// draws its shadows up to four times over, so one shape instead of a dozen saves a lot.
        /// A corner of something no bigger than a fist (a bulb, a bolt, a leaf of trim): too small to throw a shadow anyone could see.
        internal static bool Speck(List<Vector3> v, List<int> t, int i)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; const float S = 0.13f;
            return Mathf.Abs(a.x - b.x) < S && Mathf.Abs(a.x - c.x) < S && Mathf.Abs(b.x - c.x) < S && Mathf.Abs(a.y - b.y) < S && Mathf.Abs(a.y - c.y) < S && Mathf.Abs(b.y - c.y) < S && Mathf.Abs(a.z - b.z) < S && Mathf.Abs(a.z - c.z) < S && Mathf.Abs(b.z - c.z) < S;
        }

        /// All of it that throws a shadow, in one: for the shade worked out on another core.
        internal static void Dark(List<Part> from, List<Vector3> v, List<Vector3> n, List<int> t)
        {
            foreach (var p in from) { int at = v.Count; v.AddRange(p.V); n.AddRange(p.N); for (int i = 0; i + 2 < p.T.Count; i += 3) if (!Speck(p.V, p.T, i)) { t.Add(at + p.T[i]); t.Add(at + p.T[i + 1]); t.Add(at + p.T[i + 2]); } }
        }

        /// Where the corners lie.
        static Bounds Around(List<Vector3> v, List<int> t)
        {
            float x0 = float.MaxValue, y0 = x0, z0 = x0, x1 = float.MinValue, y1 = x1, z1 = x1;
            for (int i = 0; i < t.Count; i++) { var p = v[t[i]]; if (p.x < x0) x0 = p.x; if (p.x > x1) x1 = p.x; if (p.y < y0) y0 = p.y; if (p.y > y1) y1 = p.y; if (p.z < z0) z0 = p.z; if (p.z > z1) z1 = p.z; }
            var b = new Bounds(); if (x1 >= x0) b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b;
        }

        static readonly List<KitLater.Piece> later = new List<KitLater.Piece>();

        /// While the world is built: puts the objects up and leaves their shapes to the other cores (KitLater). False for the few
        /// that must go the plain way: giant ones, which are read afterwards, and ones cut into several shapes.
        static string why;     // why the last one went the plain way, for the launch line
        bool Later(Transform root, bool shadows, bool release, bool one)
        {
            why = MeshPack.Keep ? "kits that stay open" : "kits after all"; if (!ShapeShelf.Taking || Pace.Aside || MeshDiet.Off || MeshPack.Keep || order.Count == 0) return false;
            int points = 0, corners = 0; bool any = false; Bounds all = default;
            foreach (var m in order) { var p = parts[m]; if (p.V.Count > 60000 || p.V.Count > 0 && p.T.Count == 0) { why = "kits with a huge part"; return false; } if (one && p.V.Count > 0 && m.renderQueue <= 2500) { points += p.V.Count; corners += p.T.Count; } }
            if (points > 65000 || release && corners > 3 * ShadeWhole) { why = points > 65000 ? "kits with a huge shade" : "kits with shade in squares"; return false; }
            later.Clear(); var shades = new List<Part>(); var held = new List<Part>(); KitLater.Piece shade = null; if (one && points > 0) later.Add(shade = new KitLater.Piece { Shade = true });
            foreach (var m in order)
            {
                var p = parts[m]; if (p.V.Count == 0) continue; held.Add(p); var box = Around(p.V, p.T); bool shines = Shines(m), dark = m.renderQueue <= 2500, thin = dark && !shines;
                if (!release && box.size.x > 139 && box.size.z > 139) { foreach (var q in later) if (q.Own) q.T.Clear(); why = "giant kits"; return false; }
                if (one && dark) { shades.Add(p); if (any) all.Encapsulate(box); else { all = box; any = true; } }
                if (!release && !shines && Split(p))
                {
                    var thick = KitLater.Corners(); thick.AddRange(bulk); var small = KitLater.Corners(); small.AddRange(fine);
                    later.Add(new KitLater.Piece { Part = p, T = thick, Own = true, Thin = thin, Box = Around(p.V, thick) }); later.Add(new KitLater.Piece { Part = p, T = small, Own = true, Thin = thin, Box = Around(p.V, small) });
                }
                else later.Add(new KitLater.Piece { Part = p, T = p.T, Thin = thin, Box = box });
            }
            if (shade != null) { shade.Box = all; if (!release && all.size.x > 139 && all.size.z > 139) { why = "giant kits"; return false; } }
            if (KitLater.Check) { KitLater.Expect(shades, later); return false; }
            int at = 0; foreach (var p in later) p.Mesh = new Mesh { name = KitMesh, bounds = p.Box };
            if (shade != null) { var go = Dim(root, shade.Mesh); if (root.parent != null && root.parent.name == "Inside") go.layer = Reach.RoomShade; at = 1; }
            foreach (var m in order)
            {
                if (parts[m].V.Count == 0) continue;
                for (int pass = 0; pass < (later[at].Own ? 2 : 1); pass++)
                {
                    var p = later[at + pass]; var go = new GameObject(m.name); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                    if (pass == 1 && p.Box.size.magnitude >= Reach.Big) go.layer = Reach.Fine;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = shadows && !(one && m.renderQueue <= 2500) ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                at += later[at].Own ? 2 : 1;
            }
            // The empty ones first: Start may finish this very kit and hand its parts on, and then they'd look empty too.
            foreach (var m in order) if (parts[m].V.Count == 0) Spare(parts[m]); KitLater.Start(held, shades, later);
            return true;
        }

        void Shade(Transform root, bool release) { var b = Borrow(); var all = ShadeSteps(root, release, b); while (all.MoveNext()) { } Return(b); }
        System.Collections.IEnumerator ShadeSteps(Transform root, bool release, Bench bench)
        {
            bool any = false; bench.Clear(); var v = bench.V; var n = bench.N; var t = bench.T;
            foreach (var m in order)
            {
                if (m.renderQueue > 2500) continue;
                var p = parts[m]; int at = v.Count; if (p.V.Count == 0) continue;
                any = true;
                v.AddRange(p.V); n.AddRange(p.N); for (int i = 0; i + 2 < p.T.Count; i += 3) { if (!Speck(p.V, p.T, i)) { t.Add(at + p.T[i]); t.Add(at + p.T[i + 1]); t.Add(at + p.T[i + 2]); } if (i % 4095 == 0 && Pace.Long) yield return null; }
            }
            if (!any) yield break;
            // A whole block in one shape would be drawn into every one of the sun's four rings, however small the ring:
            // cut into squares, each piece is only drawn where it lies.
            if (release && t.Count > 3 * ShadeWhole)
            {
                // The triangles go into squares of ground; the very long ones (floors, roads) go together. If it all fits in one or two it stays whole.
                var squares = bench.Squares; int top = -1; List<int> into = null; long of = long.MinValue;
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    // The two halves of one face stay together.
                    if (into == null || a > top && b > top && c > top)
                    {
                        Vector3 p = v[a], q = v[b], o = v[c]; float x0 = Mathf.Min(p.x, Mathf.Min(q.x, o.x)), x1 = Mathf.Max(p.x, Mathf.Max(q.x, o.x)), z0 = Mathf.Min(p.z, Mathf.Min(q.z, o.z)), z1 = Mathf.Max(p.z, Mathf.Max(q.z, o.z));
                        long key = Mathf.Max(x1 - x0, z1 - z0) > ShadeSquare ? long.MaxValue : ((long)Mathf.FloorToInt((x0 + x1) / 2 / ShadeSquare) << 32) ^ (uint)Mathf.FloorToInt((z0 + z1) / 2 / ShadeSquare);
                        if (into == null || key != of) { of = key; if (!squares.TryGetValue(key, out into)) squares[key] = into = new List<int>(); }
                    }
                    top = Mathf.Max(top, Mathf.Max(a, Mathf.Max(b, c))); into.Add(a); into.Add(b); into.Add(c);
                    if (i % 768 == 765 && Pace.Long) yield return null;
                }
                if (squares.Count > 2)
                {
                    bench.Room(v.Count); var v2 = bench.V2; var n2 = bench.N2; var map = bench.Map; var mark = bench.Mark;
                    foreach (var w in squares.Values)
                    {
                        if (Pace.Long) yield return null;
                        v2.Clear(); n2.Clear(); int round = ++bench.Round; for (int i = 0; i < w.Count; i++) { int src = w[i]; if (mark[src] != round) { mark[src] = round; map[src] = v2.Count; v2.Add(v[src]); n2.Add(n[src]); } w[i] = map[src]; if ((i & 4095) == 4095 && Pace.Long) yield return null; }
                        MeshThin.Order(w, v2, bench.Sorter); Weld(v2, n2, w, bench); if (Pace.Long) yield return null; ShadePiece(root, v2, n2, w, true, bench.Sorter);
                    }
                    yield break;
                }
            }
            if (Pace.Long) yield return null; MeshThin.Order(t, v, bench.Sorter); if (Pace.Long) yield return null; Weld(v, n, t, bench); if (Pace.Long) yield return null;
            var go = ShadePiece(root, v, n, t, release, bench.Sorter);
            // What stands inside a shop throws no shadow you could see through the glass from across the street.
            if (root.parent != null && root.parent.name == "Inside") go.layer = Reach.RoomShade;
        }
        /// A shadow doesn't care which way each face of a corner looks, so the faces of a piece share their corners: a box is 8
        /// points instead of 24, and the shadow copy takes a third of the memory. The triangles and their order stay as they are.
        internal static void Weld(List<Vector3> v, List<Vector3> n, List<int> t, Bench bench)
        {
            const int Back = 24;        // a piece's faces come one after another, so a corner's twin is never far behind
            bench.Room(v.Count); var smap = bench.Map; var smark = bench.Mark; int sround = ++bench.Round; var wv = bench.WV; var wn = bench.WN; wv.Clear(); wn.Clear();
            for (int i = 0; i < t.Count; i++)
            {
                int c = t[i];
                if (smark[c] != sround)
                {
                    var at = v[c]; int same = -1;
                    for (int k = wv.Count - 1, end = Mathf.Max(0, wv.Count - Back); k >= end; k--) { var o = wv[k]; float x = o.x - at.x, y = o.y - at.y, z = o.z - at.z; if (x * x + y * y + z * z < 1e-8f) { same = k; break; } }
                    if (same < 0) { same = wv.Count; wv.Add(at); wn.Add(n[c]); } else wn[same] += n[c];
                    smark[c] = sround; smap[c] = same;
                }
                t[i] = smap[c];
            }
            v.Clear(); n.Clear(); v.AddRange(wv); for (int i = 0; i < wn.Count; i++) n.Add(wn[i].normalized);
        }
        static GameObject ShadePiece(Transform root, List<Vector3> v, List<Vector3> n, List<int> t, bool release, MeshThin.Sorter sorter)
        {
            var mesh = new Mesh { name = KitMesh, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); MeshThin.Mark(mesh, 0, t.Count, true, sorter);
            if (release) MeshPack.Finish(mesh); else MeshPack.Early(mesh);
            return Dim(root, mesh);
        }
        static GameObject Dim(Transform root, Mesh mesh)
        {
            var go = new GameObject("Shade"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; r.receiveShadows = false; r.sharedMaterial = shadeOnly != null ? shadeOnly : shadeOnly = Shapes.Mat(Color.gray, 0.1f); return go;
        }
        static Material shadeOnly;
        internal const int ShadeWhole = 5000; const float ShadeSquare = 36;

        // Work lists that are used again for every shape. Thousands of new ones while the world is built would
        // make the scripts' memory grow far past what the game needs, and it never shrinks again.
        static readonly List<Vector4> stan = new List<Vector4>(65000);
        static readonly List<int> bulk = new List<int>(100000), fine = new List<int>(100000);
        public static long FineTriangles, AllTriangles;

        /// Neon and lit signs glow well past their own width, however thin.
        static bool Shines(Material m) => Shapes.IsGlow(m, out _) || m.IsKeywordEnabled("_EMISSION") || m.shader.name.Contains("Unlit");

        /// Sorts a part's triangles into bulk and fine: whatever hangs together and is under 10 cm across is fine
        /// (Reach.Fine). False when there's too little of it to be worth a draw of its own.
        static bool Split(Part p)
        {
            const float Thin = 0.1f; const int Least = 1500;       // corners, so 500 triangles
            AllTriangles += p.T.Count / 3;
            if (p.T.Count < Least * 2) return false;
            bulk.Clear(); fine.Clear();
            var t = p.T; var v = p.V;
            for (int i = 0; i < t.Count;)
            {
                // Pieces are added one after another, so a triangle with only new corners starts the next piece.
                int from = i, top = -1; Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                while (i < t.Count)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    if (top >= 0 && a > top && b > top && c > top) break;
                    top = Mathf.Max(top, Mathf.Max(a, Mathf.Max(b, c)));
                    for (int q = 0; q < 3; q++) { var at = v[t[i + q]]; lo = Vector3.Min(lo, at); hi = Vector3.Max(hi, at); }
                    i += 3;
                }
                var s = hi - lo;
                float middle = s.x + s.y + s.z - Mathf.Max(s.x, Mathf.Max(s.y, s.z)) - Mathf.Min(s.x, Mathf.Min(s.y, s.z));
                var to = middle < Thin ? fine : bulk;
                for (int q = from; q < i; q++) to.Add(t[q]);
            }
            if (fine.Count < Least || bulk.Count == 0) return false;
            FineTriangles += fine.Count / 3;
            return true;
        }

        static readonly Stack<Part> spare = new Stack<Part>();
        static bool settled;

        /// The world stands: the big work lists go (75 MB). What's built while you play needs far less.
        public static void Slim()
        {
            settled = true; spare.Clear(); spare.TrimExcess();
            stan.Clear(); stan.Capacity = 4000;
            bulk.Clear(); bulk.Capacity = 4000; fine.Clear(); fine.Capacity = 4000; benches.Clear(); KitLater.Slim();
        }

        internal static void Spare(Part p)
        {
            if (settled ? spare.Count > 12 || p.V.Capacity > 8000 : spare.Count > 60 || p.V.Capacity > 70000) return;
            p.V.Clear(); p.N.Clear(); p.U.Clear(); p.T.Clear(); spare.Push(p);
        }

        readonly List<System.Action<Transform>> beside = new List<System.Action<Transform>>();
        /// Something of its own that goes up next to the kit's shapes when they're built (a lamp that can be knocked down).
        public void Beside(System.Action<Transform> put) => beside.Add(put);

        public GameObject Build(Transform parent, string name, bool shadows = true, bool release = false)
        {
            var steps = BuildSteps(parent, name, shadows, release);
            while (steps.MoveNext()) { }
            return Built;
        }

        /// What the last build made (from the first step of BuildSteps on).
        public GameObject Built { get; private set; }

        static int spoilt;

        /// One point that isn't a number spoils the size of the whole shape, so pieces with one are left out.
        /// The graphics chip never drew them anyway. The log says whose they were.
        void LeaveOutSpoilt(string name, Transform parent)
        {
            foreach (var m in order)
            {
                var p = parts[m]; bool any = false;
                for (int i = 0; i < p.V.Count; i++)
                {
                    var a = p.V[i]; float all = a.x + a.y + a.z;
                    if (!float.IsNaN(all) && !float.IsInfinity(all)) continue;
                    if (!any && spoilt++ < 12) Debug.Log($"SPOILT PIECE in {name} ({(parent ? parent.name : "")}), {m.name}: point {i} of {p.V.Count} is {a}, the last good one {(i > 0 ? p.V[i - 1] : Vector3.zero)}, paint {p.U[i]}");
                    if (!any) { any = true; for (int k = p.T.Count - 3; k >= 0; k -= 3) if (Bad(p.V[p.T[k]]) || Bad(p.V[p.T[k + 1]]) || Bad(p.V[p.T[k + 2]])) p.T.RemoveRange(k, 3); }
                    p.V[i] = i > 0 ? p.V[i - 1] : Vector3.zero;
                }
            }
        }

        /// Set on the kits a garage's own driveway and ramp are made of: they belong in the hole.
        public bool OverRamps;
        /// On while a piece of the West is made: round zero, where the garages at home are, before it goes to its own place.
        public static bool Elsewhere;
        /// The ramps out west that go down through the piece being made, as holes round its own zero, and the height of their street there.
        public static List<(Rect hole, float y)> Cuts;

        void OpenCuts(Transform parent)
        {
            if (parent != null && parent.up.y < 0.999f) return; bool plain = parent == null || parent.localToWorldMatrix.isIdentity; Vector3 At(Vector3 p) => plain ? p : parent.TransformPoint(p);
            foreach (var m in order)
            {
                var p = parts[m]; float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
                for (int i = 0; i < p.V.Count; i++) { if (p.N[i].y < 0.999f) continue; var w = At(p.V[i]); x0 = Mathf.Min(x0, w.x); x1 = Mathf.Max(x1, w.x); z0 = Mathf.Min(z0, w.z); z1 = Mathf.Max(z1, w.z); }
                if (x1 < x0) continue; foreach (var (hole, y) in Cuts) if (x0 < hole.xMax && x1 > hole.xMin && z0 < hole.yMax && z1 > hole.yMin) Open(p, hole, y - 0.6f, y + 0.19f, At);
            }
        }

        /// At home, whatever lies flat on the street (a lot's paving, dirt, painted lines) is left open where a ramp goes
        /// down to a garage. Done here, where it's known at last where in the world the pieces end up.
        void OpenRamps(Transform parent)
        {
            if (Basement.All.Count == 0 || parent != null && parent.up.y < 0.999f) return;
            bool plain = parent == null || parent.localToWorldMatrix.isIdentity; Vector3 World(Vector3 p) => plain ? p : parent.TransformPoint(p);
            foreach (var m in order)
            {
                var p = parts[m]; int flat = 0; float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
                for (int i = 0; i < p.V.Count; i++)
                {
                    if (p.N[i].y < 0.999f) continue; var w = World(p.V[i]); if (w.z < -5000 || w.z > 2600) continue;
                    flat++; x0 = Mathf.Min(x0, w.x); x1 = Mathf.Max(x1, w.x); z0 = Mathf.Min(z0, w.z); z1 = Mathf.Max(z1, w.z);
                }
                if (flat == 0) continue; var all = Rect.MinMaxRect(x0, z0, x1, z1);
                foreach (var b in Basement.All) if (!b.Far && b.Cut.Overlaps(all)) Open(p, b.Cut, b.Origin.y - 0.2f, b.Origin.y + 0.2f, World);
            }
        }

        struct Corner { public Vector3 W, V; public Vector2 U; }

        static void Open(Part p, Rect cut, float lo, float hi, System.Func<Vector3, Vector3> World)
        {
            int n = p.T.Count, kept = 0; var add = new List<int>();
            for (int t = 0; t < n; t += 3)
            {
                int i0 = p.T[t], i1 = p.T[t + 1], i2 = p.T[t + 2]; bool hit = p.N[i0].y > 0.999f; Vector3 a = default, c = default, d = default;
                if (hit)
                {
                    a = World(p.V[i0]); c = World(p.V[i1]); d = World(p.V[i2]);
                    hit = a.y > lo && a.y < hi && Mathf.Min(a.x, Mathf.Min(c.x, d.x)) < cut.xMax - 0.005f && Mathf.Max(a.x, Mathf.Max(c.x, d.x)) > cut.xMin + 0.005f
                        && Mathf.Min(a.z, Mathf.Min(c.z, d.z)) < cut.yMax - 0.005f && Mathf.Max(a.z, Mathf.Max(c.z, d.z)) > cut.yMin + 0.005f;
                }
                if (!hit) { p.T[kept++] = i0; p.T[kept++] = i1; p.T[kept++] = i2; continue; }
                // Slice off what lies past each side of the hole; what remains after four slices is the hole.
                var up = p.N[i0]; var rest = new List<Corner> { new Corner { W = a, V = p.V[i0], U = p.U[i0] }, new Corner { W = c, V = p.V[i1], U = p.U[i1] }, new Corner { W = d, V = p.V[i2], U = p.U[i2] } };
                for (int side = 0; side < 4 && rest.Count > 2; side++)
                {
                    float Past(Vector3 w) => side == 0 ? cut.xMin - w.x : side == 1 ? w.x - cut.xMax : side == 2 ? cut.yMin - w.z : w.z - cut.yMax;
                    var beyond = new List<Corner>(); var within = new List<Corner>();
                    for (int j = 0; j < rest.Count; j++)
                    {
                        Corner f = rest[j], g = rest[(j + 1) % rest.Count]; float u = Past(f.W), v = Past(g.W);
                        if (u >= 0) beyond.Add(f); if (u <= 0) within.Add(f);
                        if (u > 0 && v < 0 || u < 0 && v > 0) { float s = u / (u - v); var on = new Corner { W = Vector3.Lerp(f.W, g.W, s), V = Vector3.Lerp(f.V, g.V, s), U = Vector2.Lerp(f.U, g.U, s) }; beyond.Add(on); within.Add(on); }
                    }
                    if (beyond.Count > 2)
                    {
                        int first = p.V.Count; foreach (var f in beyond) { p.V.Add(f.V); p.N.Add(up); p.U.Add(f.U); }
                        for (int j = 1; j + 1 < beyond.Count; j++) { add.Add(first); add.Add(first + j); add.Add(first + j + 1); }
                    }
                    rest = within;
                }
            }
            p.T.RemoveRange(kept, n - kept); p.T.AddRange(add);
        }

        static bool Bad(Vector3 a) { float all = a.x + a.y + a.z; return float.IsNaN(all) || float.IsInfinity(all); }

        /// The same, one shape at a time, for things put up while you're playing.
        public System.Collections.IEnumerator BuildSteps(Transform parent, string name, bool shadows = true, bool release = false)
        {
            var root = Built = new GameObject(name);
            root.transform.SetParent(parent, false);
            long began = Launch.Now;
            if (chartDirty) { chart.Apply(false); chartDirty = false; if (Pace.Long) yield return null; }
            LeaveOutSpoilt(name, parent); if (Pace.Aside && Pace.Long) yield return null;
            if (!OverRamps) { if (!Elsewhere) OpenRamps(parent); else if (Cuts != null) OpenCuts(parent); }
            bool one = Chart && shadows && order.Count > 2;
            if (Later(root.transform, shadows, release, one)) { parts.Clear(); order.Clear(); foreach (var put in beside) put(parent); beside.Clear(); Launch.Job("filling kits (with packing)", began); yield break; }
            // A big one, while you play: another core does the counting. A small one is done before that has even begun.
            if (Pace.Aside && Verts > 1500 && !ShapeShelf.Taking && !MeshDiet.Off && !MeshPack.Keep)
            {
                var load = KitAside.Borrow(); load.Cut = release; for (int i = 0; i < order.Count; i++) { var m = order[i]; var p = parts[m]; if (p.V.Count > 0) load.Jobs.Add(new KitAside.Job { V = p.V, N = p.N, U = p.U, T = p.T, Of = i, Thin = m.renderQueue <= 2500 && !Shines(m), Shades = m.renderQueue <= 2500 }); }
                var work = load.Work = System.Threading.Tasks.Task.Run(() => KitAside.Make(load, one));
                while (!work.IsCompleted) { if (!Pace.Aside) { try { work.Wait(); } catch (System.AggregateException) { } break; } Pace.Waiting = true; yield return null; }
                if (work.Exception != null) Debug.LogException(work.Exception);
                else
                {
                    foreach (var s in load.Pieces)
                    {
                        var shape = KitAside.Up(load, s);
                        if (s.Shade) { var dim = Dim(root.transform, shape); if (!load.Cut && parent != null && parent.name == "Inside") dim.layer = Reach.RoomShade; if (Pace.Long) yield return null; continue; }
                        var m = order[s.Of]; var go = new GameObject(m.name); go.transform.SetParent(root.transform, false); go.AddComponent<MeshFilter>().sharedMesh = shape; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m;
                        mr.shadowCastingMode = shadows && !(one && m.renderQueue <= 2500) ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                        if (Pace.Long) yield return null;
                    }
                    KitAside.Return(load); foreach (var p in parts.Values) Spare(p); parts.Clear(); order.Clear(); foreach (var put in beside) put(parent); beside.Clear(); yield break;
                }
            }
            var bench = Borrow(); if (one) { var under = ShadeSteps(root.transform, release, bench); while (under.MoveNext()) yield return null; yield return null; }
            foreach (var m in order)
            {
                var p = parts[m];
                if (p.V.Count == 0) continue;
                const int Max = 60000;
                bool split = !release && ShapeShelf.Taking && !Shines(m) && Split(p);
                for (int pass = 0; pass < (split ? 2 : 1); pass++)
                {
                    var T = !split ? p.T : pass == 0 ? bulk : fine;
                    bool thin = m.renderQueue <= 2500 && !Shines(m); if (thin) MeshThin.Order(T, p.V, bench.Sorter);
                    for (int start = 0; start < T.Count;)
                    {
                        // Take whole quads/triangles until the vertex budget is used.
                        // Bulk and fine are shared by all kits, so a part that's split goes up in one go.
                        bench.Room(p.V.Count); var map = bench.Map; var mark = bench.Mark; int round = ++bench.Round; var v = bench.V; var n = bench.N; var u = bench.U; var t = bench.T;
                        v.Clear(); n.Clear(); u.Clear(); t.Clear();
                        int k = start, begin = start;
                        while (k < T.Count && v.Count < Max)
                        {
                            for (int q = 0; q < 3; q++)
                            {
                                int src = T[k + q];
                                int dst = map[src];
                                if (mark[src] != round) { mark[src] = round; map[src] = dst = v.Count; v.Add(p.V[src]); n.Add(p.N[src]); u.Add(p.U[src]); }
                                t.Add(dst);
                            }
                            k += 3; if (!split && k % 1536 == 0 && Pace.Long) yield return null;
                        }
                        start = k;
                        var mesh = new Mesh { indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(Tangents(v, n, u, t, bench.Along)); if (!split && Pace.Long) yield return null; mesh.SetUVs(0, u); mesh.SetTriangles(t, 0);
                        mesh.RecalculateBounds();
                        mesh.name = KitMesh; if (thin) MeshThin.Mark(mesh, begin, t.Count, false, bench.Sorter); if (!split && Pace.Long) yield return null;
                        if (release) MeshPack.Finish(mesh); else MeshPack.Early(mesh);   // the graphics copy is all we need
                        var go = new GameObject(m.name);
                        go.transform.SetParent(root.transform, false);
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        if (pass == 1 && mesh.bounds.size.magnitude >= Reach.Big) go.layer = Reach.Fine;     // otherwise it's filed by size like the rest
                        var mr = go.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = m;
                        mr.shadowCastingMode = shadows && !(one && m.renderQueue <= 2500) ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                yield return null;
            }
            Return(bench); foreach (var p in parts.Values) Spare(p);
            parts.Clear(); order.Clear();
            foreach (var put in beside) put(parent);
            beside.Clear();
            Launch.Job("filling kits (with packing)", began); if (ShapeShelf.Taking) Launch.Job(why ?? "kits", began);
        }
    }
}
