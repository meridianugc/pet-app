using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The parts Pinecrest's buildings are made of: walls of round logs, boards or stone with real
    /// openings in them, windows with a room behind, roofs with rafters under and a thick soft blanket
    /// of snow on top, porches, balconies, chimneys and icicles.
    ///
    /// A building is made in its own meters: x along the front, y up, and local -z toward the street
    /// (as on Main Street in Maple City), so the shop fronts and rooms made there fit here too.
    public partial class Town
    {
        // ---------- Soft shapes (snow) ----------

        /// Smoothly rounded sheets, for snow. Each is a grid of points with soft light across it.
        class SnowPile
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            /// f gives the point at (i, j); up is roughly the way the sheet faces.
            public void Sheet(int nu, int nv, Func<int, int, Vector3> f, Vector3 up)
            {
                var p = new Vector3[nu, nv];
                for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) p[i, j] = f(i, j);
                int at = V.Count; 
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        var a = p[Mathf.Min(i + 1, nu - 1), j] - p[Mathf.Max(i - 1, 0), j];
                        var b = p[i, Mathf.Min(j + 1, nv - 1)] - p[i, Mathf.Max(j - 1, 0)];
                        var n = Vector3.Cross(b, a);
                        n = n.sqrMagnitude < 1e-8f ? up : n.normalized;
                        V.Add(p[i, j]); N.Add(n); U.Add(new Vector2(p[i, j].x + p[i, j].y * 0.3f, p[i, j].z + p[i, j].y * 0.3f) / 2f);
                    }
                // Which way round it was laid: ask the middle of the sheet.
                var mid = N[at + (nu / 2) * nv + nv / 2];
                bool flip = Vector3.Dot(mid, up) < 0;
                if (flip) for (int i = at; i < N.Count; i++) N[i] = -N[i];
                for (int i = 0; i + 1 < nu; i++)
                    for (int j = 0; j + 1 < nv; j++)
                    {
                        int a = at + i * nv + j, b = a + 1, c = a + nv + 1, d = a + nv;
                        if (flip) { T.Add(a); T.Add(c); T.Add(b); T.Add(a); T.Add(d); T.Add(c); }
                        else { T.Add(a); T.Add(b); T.Add(c); T.Add(a); T.Add(c); T.Add(d); }
                    }
            }

            /// A round heap: radius r, height h, squashed along z by k.
            public void Heap(Vector3 at, float r, float h, float k = 1, float yaw = 0, int sides = 14, int rings = 5, float rough = 0.12f)
            {
                var q = Quaternion.Euler(0, yaw, 0);
                Sheet(sides + 1, rings, (i, j) =>
                {
                    float a = (i % sides) * Mathf.PI * 2 / sides, t = j / (rings - 1f);
                    float w = 1 + rough * Mathf.Sin(a * 3 + at.x * 2) + rough * 0.6f * Mathf.Sin(a * 5 + at.z * 3);
                    float rr = r * Mathf.Cos(t * Mathf.PI / 2) * w;
                    return at + q * new Vector3(Mathf.Cos(a) * rr, h * Mathf.Sin(t * Mathf.PI / 2), Mathf.Sin(a) * rr * k);
                }, Vector3.up);
            }

            public GameObject Build(Transform parent, Material m, string name, bool shadows = false, bool release = true)
            {
                if (V.Count == 0) return null;
                var mesh = new Mesh { name = Kit.KitMesh, indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0, U); mesh.SetTriangles(T, 0);
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                if (release) MeshPack.Finish(mesh); else MeshPack.Early(mesh);
                var go = new GameObject(name); go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                return go;
            }
        }

        // ---------- Materials ----------

        static Material PLog(string hex) => Surf.Get("timber", hex, 0.5f);
        static readonly Material PineIce = Shapes.Mat(new Color(0.80f, 0.90f, 0.96f, 1), 0.85f);
        static readonly Material PineRubble = Surf.Get("cobble", "#7D776E", 0.5f, false, 1.4f);
        static readonly Material PineCap = Surf.Get("concrete", "#8E8A82");
        static readonly Material PineIron = Shapes.Mat(Shapes.Hex("#24262A"), 0.5f);
        static readonly Material PineDark = Shapes.Glow(Shapes.Hex("#1E1F22"));
        static readonly Material PineWarm = Shapes.Glow(Shapes.Hex("#FFD79A"));

        /// What a wall is made of.
        class PineWall
        {
            public string Kind = "log", Hex = "#9A6A40";
            public Material Main, Alt, PineGap;
            public float Proud;     // how far it stands out from the plane of the wall
            public PineWall(string kind, string hex)
            {
                Kind = kind; Hex = hex;
                var c = Shapes.Hex(hex); var d = c * 0.86f; d.a = 1;
                switch (kind)
                {
                    case "log": Main = Surf.Get("timber", c, 0.5f) ?? Shapes.Mat(c, 0.2f); Alt = Surf.Get("timber", d, 0.5f) ?? Shapes.Mat(d, 0.2f); PineGap = Surf.Get("plaster", "#B9AD98"); Proud = 0.17f; break;
                    case "board": Main = Surf.Get("boards", c) ?? Shapes.Mat(c, 0.2f); break;
                    case "siding": Main = Surf.Get("siding", c) ?? Shapes.Mat(c, 0.2f); break;
                    case "shake": Main = Surf.Get("shingle", c, 1.2f) ?? Shapes.Mat(c, 0.2f); break;
                    case "stone": Main = Surf.Get("cobble", c, 0.5f, false, 1.4f) ?? Shapes.Mat(c, 0.2f); break;
                    case "ashlar": Main = Surf.Get("ashlar", c) ?? Shapes.Mat(c, 0.2f); break;
                    case "brick": Main = Surf.Get("brick", c, 1.6f) ?? Shapes.Mat(c, 0.2f); break;
                    default: Main = Surf.Get("stucco", c) ?? Shapes.Mat(c, 0.2f); break;
                }
            }
        }

        struct PineGap { public float X0, X1, Y0, Y1; public PineGap(float x0, float x1, float y0, float y1) { X0 = x0; X1 = x1; Y0 = y0; Y1 = y1; } public float W => X1 - X0; public float H => Y1 - Y0; public float X => (X0 + X1) / 2; }

        /// One side of a building: x runs along it, y up, -z out of it.
        class PineFace
        {
            public Vector3 O; public Quaternion Q = Quaternion.identity; public float Half;
            public Vector3 P(float x, float y, float z) => O + Q * new Vector3(x, y, z);

            /// A block whose pattern follows its place on the wall. up turns the grain upright.
            public void Slab(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool up = false, bool under = true)
            {
                if (x1 - x0 < 0.001f || y1 - y0 < 0.001f) return;
                Vector2 U(float a, float b) => up ? new Vector2(b, a) * 0.5f : new Vector2(a, b) * 0.5f;
                k.Quad(m, P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0), U(x0, y0), U(x0, y1), U(x1, y1), U(x1, y0));
                k.Quad(m, P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y0, z1), U(-x1, y0), U(-x1, y1), U(-x0, y1), U(-x0, y0));
                k.Quad(m, P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y0, z0), U(-z1, y0), U(-z1, y1), U(-z0, y1), U(-z0, y0));
                k.Quad(m, P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1), U(z0, y0), U(z0, y1), U(z1, y1), U(z1, y0));
                k.Quad(m, P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0), U(x0, z0), U(x0, z1), U(x1, z1), U(x1, z0));
                if (under) k.Quad(m, P(x0, y0, z1), P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), U(x0, z1), U(x0, z0), U(x1, z0), U(x1, z1));
            }

            /// A turned block (braces, rafters): center, size, tilt round the axis that sticks out of the wall.
            public void Lean(Kit k, Material m, float x, float y, float z, float w, float h, float d, float tilt)
                => k.Box(m, P(x, y, z), new Vector3(w, h, d), Q * Quaternion.Euler(0, 0, tilt), Vector2.one * 0.5f, true, true);

            /// The same, tilted out from the wall instead of along it.
            public void Tip(Kit k, Material m, float x, float y, float z, float w, float h, float d, float tilt)
                => k.Box(m, P(x, y, z), new Vector3(w, h, d), Q * Quaternion.Euler(tilt, 0, 0), Vector2.one * 0.5f, true, true);

            public void Post(Kit k, Material m, float x, float y0, float y1, float z, float r, int sides = 9) { k.Tube(m, P(x, y0, z), P(x, y1, z), r, sides); }
        }

        static PineFace[] PineFaces(float w, float d) => new[]
        {
            new PineFace { Half = w / 2 },
            new PineFace { O = V(0, 0, d), Q = Quaternion.Euler(0, 180, 0), Half = w / 2 },
            new PineFace { O = V(-w / 2, 0, d / 2), Q = Quaternion.Euler(0, 90, 0), Half = d / 2 },
            new PineFace { O = V(w / 2, 0, d / 2), Q = Quaternion.Euler(0, 270, 0), Half = d / 2 },
        };

        // ---------- Walls ----------

        /// A wall from y0 to y1, rising to a point by rise if it's a gable end, with openings left in it.
        static void PineWallOn(Kit k, PineFace f, PineWall w, float y0, float y1, float rise, List<PineGap> gaps, float x0 = float.NaN, float x1 = float.NaN)
        {
            if (float.IsNaN(x0)) x0 = -f.Half;
            if (float.IsNaN(x1)) x1 = f.Half;
            float mid = (x0 + x1) / 2, half = (x1 - x0) / 2;
            float Top(float x) => y1 + rise * Mathf.Clamp01(1 - Mathf.Abs(x - mid) / half);
            var cuts = new List<float> { x0, x1 }; if (rise > 0) cuts.Add(mid);
            foreach (var g in gaps) { if (g.Y1 <= y0 || g.Y0 >= y1 + rise) continue; cuts.Add(Mathf.Clamp(g.X0, x0, x1)); cuts.Add(Mathf.Clamp(g.X1, x0, x1)); }
            cuts.Sort();
            var face = w.Kind == "log" ? w.PineGap : w.Main;
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1], c = (a + b) / 2;
                if (b - a < 0.002f) continue;
                float y = y0;
                var here = gaps.FindAll(g => g.X0 < c && g.X1 > c && g.Y1 > y0 && g.Y0 < y1 + rise); here.Sort((p, q) => p.Y0.CompareTo(q.Y0));
                void Piece(float ya, float ybA, float ybB)
                {
                    if (Mathf.Max(ybA, ybB) - ya < 0.002f) return;
                    if (ybA <= ya + 0.001f) { k.Tri(face, f.P(a, ya, 0), f.P(b, ybB, 0), f.P(b, ya, 0), new Vector2(a, ya) / 2, new Vector2(b, ybB) / 2, new Vector2(b, ya) / 2); return; }
                    k.Quad(face, f.P(a, ya, 0), f.P(a, Mathf.Max(ya, ybA), 0), f.P(b, Mathf.Max(ya, ybB), 0), f.P(b, ya, 0), new Vector2(a, ya) / 2, new Vector2(a, ybA) / 2, new Vector2(b, ybB) / 2, new Vector2(b, ya) / 2);
                }
                foreach (var g in here) { Piece(y, g.Y0, g.Y0); y = Mathf.Max(y, g.Y1); }
                Piece(y, Top(a), Top(b));
            }
            // The sides of each opening.
            foreach (var g in gaps)
            {
                if (g.X1 <= x0 || g.X0 >= x1 || g.Y0 < y0 - 0.5f || g.Y0 >= y1 + rise) continue;
                const float t = 0.26f; float z = -w.Proud;
                void In(float ax, float ay, float bx, float by) => k.Face(face, f.P(ax, ay, t), f.P(bx, by, t), f.P(bx, by, z), f.P(ax, ay, z), Vector2.one * 0.5f);
                In(g.X0, g.Y1, g.X0, g.Y0); In(g.X1, g.Y0, g.X1, g.Y1); In(g.X0, g.Y0, g.X1, g.Y0); In(g.X1, g.Y1, g.X0, g.Y1);
            }
            if (w.Kind == "log") Logs(k, f, w, y0, y1, rise, gaps, x0, x1);
        }

        const float LogTall = 0.34f;

        /// Courses of round logs. Each is five flats of a half circle, enough for the light to roll round it.
        static void Logs(Kit k, PineFace f, PineWall w, float y0, float y1, float rise, List<PineGap> gaps, float x0, float x1)
        {
            float mid = (x0 + x1) / 2, half = (x1 - x0) / 2; int row = 0;
            for (float y = y0; y < y1 + rise - 0.1f; y += LogTall, row++)
            {
                float lo = y, hi = Mathf.Min(y + LogTall, y1 + rise), c = (lo + hi) / 2, r = (hi - lo) / 2, reach = half;
                if (c > y1) reach = half * (1 - (c - y1) / rise) - 0.05f;
                if (reach < 0.15f) break;
                var runs = new List<(float a, float b)> { (mid - reach, mid + reach) };
                foreach (var g in gaps)
                {
                    if (g.Y1 <= lo + 0.05f || g.Y0 >= hi - 0.05f) continue;
                    var next = new List<(float, float)>();
                    foreach (var (a, b) in runs)
                    {
                        if (g.X1 <= a || g.X0 >= b) { next.Add((a, b)); continue; }
                        if (g.X0 - a > 0.05f) next.Add((a, g.X0));
                        if (b - g.X1 > 0.05f) next.Add((g.X1, b));
                    }
                    runs = next;
                }
                var m = (row * 7 + (int)(f.Half * 3)) % 3 == 0 ? w.Alt : w.Main; float shift = row * 0.37f;
                foreach (var (a, b) in runs)
                    for (int s = 0; s < 5; s++)
                    {
                        float p = (s / 5f - 0.5f) * Mathf.PI, q = ((s + 1) / 5f - 0.5f) * Mathf.PI;
                        float ya = c + Mathf.Sin(p) * r, yb = c + Mathf.Sin(q) * r, za = -Mathf.Cos(p) * w.Proud, zb = -Mathf.Cos(q) * w.Proud;
                        float u0 = a / 2 + shift, u1 = b / 2 + shift, va = row * 0.6f + s * 0.05f, vb = va + 0.05f;
                        k.Quad(m, f.P(a, ya, za), f.P(a, yb, zb), f.P(b, yb, zb), f.P(b, ya, za), new Vector2(u0, va), new Vector2(u0, vb), new Vector2(u1, vb), new Vector2(u1, va));
                    }
            }
        }

        /// Log ends crossing at the corners, sawn faces showing.
        static void LogCorner(Kit k, PineWall w, Vector3 at, float sx, float sz, float y0, float y1)
        {
            var cut = Surf.Get("timber", "#D9B588", 1); int row = 0;
            for (float y = y0; y < y1 - 0.1f; y += LogTall, row++)
            {
                var m = row % 3 == 0 ? w.Alt : w.Main; bool along = row % 2 == 0; float r = LogTall / 2;
                var c = at + V(0, y + r, 0); var o = along ? V(sx, 0, 0) : V(0, 0, sz);
                var side = along ? V(0, 0, sz * 0.02f) : V(sx * 0.02f, 0, 0);
                k.Tube(m, c + side - o * 0.12f, c + side + o * 0.36f, r, 8, false);
                k.Tube(cut, c + side + o * 0.35f, c + side + o * 0.362f, r * 0.93f, 8);
            }
        }

        // ---------- Windows and doors ----------

        class PineTrimSet { public Material Frame, Sash, Shutter; public bool Boxes, Wreath, Candle, Square = true; }

        /// A window in an opening: casing, sash bars, glass, a lit or dark room behind, and the small
        /// things (curtains, shutters, a candle, snow on the sill) in the near kit.
        static void PineWindow(Kit k, Kit glass, SnowPile snow, List<Action<Kit>> near, PineFace f, PineWall w, PineGap g, PineTrimSet t, int seed)
        {
            float o = -w.Proud, x = g.X; int h = Mathf.Abs(seed * 13 + (int)(g.X0 * 7)) % 12;
            // The room: five dark sides and a back that's warm at night.
            const float z0 = 0.26f, z1 = 1.15f; var back = h % 5 < 3 ? LateRoom : PineDark;
            k.Quad(back, f.P(g.X0 - 0.3f, g.Y0 - 0.2f, z1), f.P(g.X0 - 0.3f, g.Y1 + 0.1f, z1), f.P(g.X1 + 0.3f, g.Y1 + 0.1f, z1), f.P(g.X1 + 0.3f, g.Y0 - 0.2f, z1), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            void Side(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy) => k.Quad(back, f.P(ax, ay, z1), f.P(bx, by, z1), f.P(cx, cy, z0), f.P(dx, dy, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            float l = g.X0 - 0.3f, r = g.X1 + 0.3f, b0 = g.Y0 - 0.2f, t0 = g.Y1 + 0.1f;
            Side(l, t0, l, b0, g.X0, g.Y0, g.X0, g.Y1); Side(r, b0, r, t0, g.X1, g.Y1, g.X1, g.Y0); Side(l, b0, r, b0, g.X1, g.Y0, g.X0, g.Y0); Side(r, t0, l, t0, g.X0, g.Y1, g.X1, g.Y1);
            // Casing, a deeper head and a sill that sheds water.
            const float c = 0.13f;
            f.Slab(k, t.Frame, g.X0 - c, g.X0, g.Y0, g.Y1, o - 0.05f, 0.1f, true); f.Slab(k, t.Frame, g.X1, g.X1 + c, g.Y0, g.Y1, o - 0.05f, 0.1f, true);
            f.Slab(k, t.Frame, g.X0 - c - 0.05f, g.X1 + c + 0.05f, g.Y1, g.Y1 + 0.18f, o - 0.08f, 0.1f);
            f.Slab(k, t.Frame, g.X0 - c - 0.05f, g.X1 + c + 0.05f, g.Y0 - 0.09f, g.Y0, o - 0.14f, 0.2f);
            // Sash.
            const float s = 0.06f; float my = g.Y0 + g.H * 0.52f;
            f.Slab(k, t.Sash, g.X0, g.X0 + s, g.Y0, g.Y1, 0.04f, 0.13f); f.Slab(k, t.Sash, g.X1 - s, g.X1, g.Y0, g.Y1, 0.04f, 0.13f);
            f.Slab(k, t.Sash, g.X0 + s, g.X1 - s, g.Y1 - s, g.Y1, 0.04f, 0.13f); f.Slab(k, t.Sash, g.X0 + s, g.X1 - s, g.Y0, g.Y0 + s, 0.04f, 0.13f);
            int pairs = Mathf.Max(1, Mathf.RoundToInt(g.W / 1.25f));
            for (int i = 1; i < pairs; i++) { float ux = Mathf.Lerp(g.X0, g.X1, i / (float)pairs); f.Slab(k, t.Sash, ux - 0.05f, ux + 0.05f, g.Y0 + s, g.Y1 - s, 0.03f, 0.13f); }
            glass.Quad(Pane, f.P(g.X0, g.Y0, 0.09f), f.P(g.X0, g.Y1, 0.09f), f.P(g.X1, g.Y1, 0.09f), f.P(g.X1, g.Y0, 0.09f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            // Snow along the sill.
            SnowLine(snow, f, g.X0 - c, g.X1 + c, g.Y0, o - 0.13f, 0.03f, 0.05f + (h % 3) * 0.02f, seed);
            near.Add(n =>
            {
                float wide = g.W / pairs;
                for (int i = 0; i < pairs; i++)
                {
                    float a = g.X0 + i * wide; int bars = wide > 0.8f ? 3 : 2, rows = g.H > 1.5f ? 4 : 3;
                    for (int v = 1; v < bars; v++) f.Slab(n, t.Sash, a + wide * v / bars - 0.012f, a + wide * v / bars + 0.012f, g.Y0 + s, g.Y1 - s, 0.055f, 0.1f);
                    for (int v = 1; v < rows; v++) f.Slab(n, t.Sash, a + 0.03f, a + wide - 0.03f, g.Y0 + g.H * v / rows - 0.012f, g.Y0 + g.H * v / rows + 0.012f, 0.055f, 0.1f);
                }
                string[] cloth = { "#E9E2D2", "#B5493A", "#C9B79C", "#54705A" }; var cm = Sf("weave", cloth[h % 4]);
                if (h % 4 != 3)
                    foreach (int e in new[] { -1, 1 })
                        for (int p = 0; p < 4; p++)
                        {
                            // Tied back: narrow at the waist, full at the top.
                            float cx = x + e * (g.W / 2 - 0.05f - p * 0.075f), low = g.Y0 + g.H * 0.45f;
                            f.Slab(n, cm, cx - 0.04f, cx + 0.04f, low, g.Y1, 0.24f + p % 2 * 0.03f, 0.26f + p % 2 * 0.03f, false, false);
                            float dx = x + e * (g.W / 2 - 0.05f - p * 0.035f); f.Slab(n, cm, dx - 0.03f, dx + 0.03f, g.Y0, low, 0.24f + p % 2 * 0.03f, 0.26f + p % 2 * 0.03f, false, false);
                        }
                if (t.Candle && h % 3 != 1)
                {
                    // An electric candle in the window, the way mountain towns do in winter.
                    n.Cyl(Pt("#C9A24B", 0.7f), f.P(x, g.Y0, 0.19f), 0.05f, 0.02f, 8); n.Cyl(Pt("#F4EFE2", 0.4f), f.P(x, g.Y0 + 0.02f, 0.19f), 0.015f, 0.2f, 6); n.Dome(PineWarm, f.P(x, g.Y0 + 0.22f, 0.19f), 0.022f, 0.05f, 6, 3);
                }
                if (t.Shutter != null && g.W < 1.6f)
                    foreach (int e in new[] { -1, 1 })
                    {
                        float a = e < 0 ? g.X0 - c - 0.46f : g.X1 + c + 0.02f, b = a + 0.44f;
                        f.Slab(n, t.Shutter, a, b, g.Y0 - 0.04f, g.Y1 + 0.04f, o - 0.05f, o + 0.02f, true);
                        foreach (var y in new[] { g.Y0 + g.H * 0.16f, g.Y0 + g.H * 0.84f }) f.Slab(n, t.Shutter, a + 0.03f, b - 0.03f, y - 0.05f, y + 0.05f, o - 0.08f, o - 0.04f);
                        f.Slab(n, PineIron, e < 0 ? b - 0.02f : a - 0.02f, e < 0 ? b + 0.04f : a + 0.04f, g.Y0 + 0.2f, g.Y0 + 0.24f, o - 0.09f, o - 0.04f);
                        // A little pine tree cut through the board.
                        for (int i = 0; i < 3; i++) f.Slab(n, PineDark, (a + b) / 2 - 0.09f + i * 0.028f, (a + b) / 2 + 0.09f - i * 0.028f, my + i * 0.07f, my + 0.055f + i * 0.07f, o - 0.054f, o - 0.05f);
                    }
                if (t.Boxes && h % 2 == 0) WindowBox(n, f, g, o, seed);
                if (t.Wreath && h % 3 == 0) Wreath(n, f.P(x, g.Y1 - 0.42f, 0.0f), f.Q, 0.26f);
            });
        }

        /// A window box of fir, berries and a dusting of snow.
        static void WindowBox(Kit n, PineFace f, PineGap g, float o, int seed)
        {
            var wood = Surf.Get("timber", "#6B4428"); float y = g.Y0 - 0.32f;
            f.Slab(n, wood, g.X0 - 0.05f, g.X1 + 0.05f, y, y + 0.22f, o - 0.34f, o - 0.06f);
            for (float x = g.X0 + 0.05f; x < g.X1; x += 0.13f)
            {
                int i = (int)((x + 50) * 9) + seed; float z = o - 0.2f - (i % 3) * 0.04f;
                n.Cyl(Pt(i % 2 == 0 ? "#2F5A3C" : "#3D6B45", 0.1f), f.P(x, y + 0.2f, z), 0.1f, 0.2f + (i % 4) * 0.05f, 6, false, 0.5f, 0.01f);
                if (i % 2 == 1) n.Dome(Pt("#C0262D", 0.6f), f.P(x + 0.04f, y + 0.27f, z - 0.08f), 0.024f, 0.03f, 5, 2);
                if (i % 3 == 0) n.Dome(PineSnow, f.P(x, y + 0.33f, z), 0.05f, 0.05f, 6, 2);
            }
        }

        static void Wreath(Kit n, Vector3 at, Quaternion q, float r)
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8; var c = at + q * V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.05f);
                n.Box(Pt(i % 2 == 0 ? "#2C5638" : "#3B6843", 0.1f), c, V(0.16f, 0.12f, 0.1f), q * Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 60 + i * 17 % 40), Vector2.one, true, true);
                if (i % 4 == 1) n.Dome(Pt("#C0262D", 0.6f), c + q * V(0, 0, -0.07f), 0.03f, 0.03f, 6, 2);
            }
            var red = Pt("#B3202A", 0.35f);
            foreach (int e in new[] { -1, 1 })
            {
                n.Box(red, at + q * V(e * 0.08f, -r + 0.02f, -0.12f), V(0.15f, 0.09f, 0.03f), q * Quaternion.Euler(0, 0, e * 22), Vector2.one, true, true);
                n.Box(red, at + q * V(e * 0.05f, -r - 0.13f, -0.11f), V(0.05f, 0.24f, 0.015f), q * Quaternion.Euler(0, 0, e * 14), Vector2.one, true, true);
            }
        }

        /// A plank or paneled front door with glass, its frame, a mat and a lantern each side.
        static void PineDoor(Kit k, Kit glass, List<Action<Kit>> near, PineFace f, PineWall w, PineGap g, PineTrimSet t, string hex, bool twin)
        {
            float o = -w.Proud; var m = Surf.Get("timber", hex, 1);
            const float c = 0.16f;
            f.Slab(k, t.Frame, g.X0 - c, g.X0, g.Y0, g.Y1, o - 0.05f, 0.12f, true); f.Slab(k, t.Frame, g.X1, g.X1 + c, g.Y0, g.Y1, o - 0.05f, 0.12f, true);
            f.Slab(k, t.Frame, g.X0 - c - 0.08f, g.X1 + c + 0.08f, g.Y1, g.Y1 + 0.24f, o - 0.09f, 0.12f);
            int n = twin ? 2 : 1; float wide = g.W / n;
            for (int i = 0; i < n; i++)
            {
                float a = g.X0 + i * wide, b = a + wide, lo = g.Y0 + 0.95f, hi = g.Y1 - 0.18f;
                f.Slab(k, m, a, b, g.Y0, lo, 0.05f, 0.12f, true); f.Slab(k, m, a, b, hi, g.Y1, 0.05f, 0.12f);
                f.Slab(k, m, a, a + 0.15f, lo, hi, 0.05f, 0.12f, true); f.Slab(k, m, b - 0.15f, b, lo, hi, 0.05f, 0.12f, true);
                k.Quad(LateRoom, f.P(a, lo, 0.4f), f.P(a, hi, 0.4f), f.P(b, hi, 0.4f), f.P(b, lo, 0.4f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                glass.Quad(Pane, f.P(a + 0.15f, lo, 0.085f), f.P(a + 0.15f, hi, 0.085f), f.P(b - 0.15f, hi, 0.085f), f.P(b - 0.15f, lo, 0.085f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                int e = twin && i == 0 ? 1 : -1; float hx = e > 0 ? b - 0.08f : a + 0.08f;
                near.Add(q =>
                {
                    // Crossed boards below, bars in the glass, a forged handle.
                    float len = Mathf.Sqrt((wide - 0.2f) * (wide - 0.2f) + 0.7f * 0.7f), an = Mathf.Atan2(0.7f, wide - 0.2f) * Mathf.Rad2Deg; var dk = Surf.Get("timber", hex, 1.4f);
                    foreach (int s in new[] { -1, 1 }) f.Lean(q, dk, (a + b) / 2, g.Y0 + 0.5f, 0.035f, len, 0.09f, 0.04f, s * an);
                    f.Slab(q, dk, a + 0.03f, b - 0.03f, g.Y0 + 0.02f, g.Y0 + 0.14f, 0.02f, 0.06f); f.Slab(q, dk, a + 0.03f, b - 0.03f, g.Y0 + 0.84f, g.Y0 + 0.95f, 0.02f, 0.06f);
                    f.Slab(q, m, (a + b) / 2 - 0.02f, (a + b) / 2 + 0.02f, lo, hi, 0.06f, 0.1f); f.Slab(q, m, a + 0.1f, b - 0.1f, (lo + hi) / 2 - 0.02f, (lo + hi) / 2 + 0.02f, 0.06f, 0.1f);
                    q.Tube(PineIron, f.P(hx, g.Y0 + 0.9f, -0.03f), f.P(hx, g.Y0 + 1.25f, -0.03f), 0.016f, 6); f.Slab(q, PineIron, hx - 0.03f, hx + 0.03f, g.Y0 + 0.86f, g.Y0 + 1.3f, 0.03f, 0.052f);
                });
            }
            near.Add(q =>
            {
                q.Box(Sf("weave", "#5A4A3A"), f.P(g.X, g.Y0 + 0.012f, o - 0.62f), V(1.2f, 0.025f, 0.7f), f.Q, Vector2.one * 0.5f);
                foreach (int e in new[] { -1, 1 }) Lantern(q, f.P(e < 0 ? g.X0 - 0.42f : g.X1 + 0.42f, g.Y0 + 1.95f, o), f.Q, 1);
                if (!twin) Wreath(q, f.P(g.X, g.Y0 + 1.55f, 0.03f), f.Q, 0.2f);
            });
        }

        /// A wall lantern on a curled bracket.
        static void Lantern(Kit n, Vector3 at, Quaternion q, float s)
        {
            Vector3 P(float x, float y, float z) => at + q * (V(x, y, z) * s);
            n.Box(PineIron, P(0, 0, -0.01f), V(0.09f, 0.22f, 0.02f) * s, q, Vector2.one, true, true);
            n.Tube(PineIron, P(0, 0.06f, 0), P(0, 0.16f, -0.16f), 0.011f * s, 5, false); n.Tube(PineIron, P(0, 0.16f, -0.16f), P(0, 0.1f, -0.2f), 0.011f * s, 5, false);
            n.Cyl(PineIron, P(0, 0.02f, -0.2f), 0.1f * s, 0.09f * s, 6, true, 0.5f, 0.02f * s); n.Cyl(PineWarm, P(0, -0.18f, -0.2f), 0.055f * s, 0.2f * s, 6, true, 0.5f, 0.075f * s); n.Cyl(PineIron, P(0, -0.21f, -0.2f), 0.07f * s, 0.03f * s, 6);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); n.Tube(PineIron, P(0, -0.18f, -0.2f) + o * 0.06f * s, P(0, 0.02f, -0.2f) + o * 0.08f * s, 0.006f * s, 4, false); }
        }

        // ---------- Snow, ice ----------

        /// A ridge of snow along a sill, a rail or the top of a wall.
        static void SnowLine(SnowPile s, PineFace f, float x0, float x1, float y, float z0, float z1, float tall, int seed)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt((x1 - x0) / 0.5f), 2, 40) + 3; float zm = (z0 + z1) / 2, hz = (z1 - z0) / 2 + 0.015f;
            s.Sheet(n, 5, (i, j) =>
            {
                float t = i == 0 ? 0 : i == n - 1 ? 1 : i == 1 ? 0.02f : i == n - 2 ? 0.98f : (i - 1f) / (n - 3f), x = Mathf.Lerp(x0, x1, t);
                float h = tall * (0.75f + 0.5f * Mathf.PerlinNoise(x * 1.3f + seed * 3.1f, seed * 1.7f)) * (i == 0 || i == n - 1 ? 0 : i == 1 || i == n - 2 ? 0.7f : 1);
                float a = (j / 4f - 0.5f) * Mathf.PI;
                return f.P(x, y - 0.005f + h * Mathf.Pow(Mathf.Max(0, Mathf.Cos(a)), 0.6f), zm + Mathf.Sin(a) * hz);
            }, Vector3.up);
        }

        static void Icicles(Kit k, Vector3 a, Vector3 b, int seed, float longest = 0.55f)
        {
            float len = (b - a).magnitude; var d = (b - a) / Mathf.Max(len, 0.01f);
            for (float s = 0.1f; s < len; s += 0.13f)
            {
                float n = Mathf.PerlinNoise(s * 0.7f + seed * 5.3f, seed * 2.1f), r = Mathf.PerlinNoise(s * 7 + seed, seed * 4.7f);
                if (n < 0.42f) continue;
                float l = longest * (0.15f + (n - 0.42f) * 1.6f) * (0.35f + r); var at = a + d * (s + r * 0.06f);
                k.Tube(PineIce, at + Vector3.up * 0.03f, at + Vector3.down * l, 0.012f + l * 0.035f, 5, false, 0.001f);
            }
        }

        // ---------- Roofs ----------

        class PineRoof
        {
            public Material Skin, Under = Surf.Get("planks", "#7A5638"), Trim = PineTrim;
            public float Deep = 0.3f, Bare = 0.35f;      // how thick the snow lies, how far up from the eave it has slid off
            public bool Truss, Tails = true, Ice = true;
        }

        /// A pitched roof: ridge along the frame's x, center at eave height. Boards and rafter tails below,
        /// a snow blanket above that thins and hangs over at the eaves.
        static void PineGable(Kit k, SnowPile snow, List<Action<Kit>> near, Vector3 at, float yaw, float len, float deep, float rise, float over, float endOver, PineRoof look, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); float hz = deep / 2, ang = Mathf.Atan2(rise, hz), sl = Mathf.Tan(ang), hx = len / 2 + endOver, run = hz + over;
            const float t = 0.16f; float c = Mathf.Cos(ang), s = Mathf.Sin(ang), slant = run / c;
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
            foreach (int e in new[] { -1, 1 })
            {
                // Points on the slope: x along the ridge, d down from it, u out of it.
                Vector3 S(float x, float d, float u) => P(x, rise - d * s + u * c, e * (d * c + u * s));
                void Q(Material m, Vector3 a, Vector3 b, Vector3 cc, Vector3 d) { if (e < 0) k.Face(m, a, b, cc, d, Vector2.one * 0.5f); else k.Face(m, d, cc, b, a, Vector2.one * 0.5f); }
                float top = -t * s / c;   // where the two slopes meet on the outside
                Q(look.Skin, S(-hx, slant, t), S(-hx, top, t), S(hx, top, t), S(hx, slant, t));
                Q(look.Under, S(hx, slant, 0), S(hx, 0, 0), S(-hx, 0, 0), S(-hx, slant, 0));
                Q(look.Trim, S(-hx, slant, -0.05f), S(-hx, slant, t), S(hx, slant, t), S(hx, slant, -0.05f));
                // Boards up the two gable edges.
                var turn = q * Quaternion.Euler(e * ang * Mathf.Rad2Deg, 0, 0);
                foreach (int g in new[] { -1, 1 }) k.Box(look.Trim, S(g * (hx + 0.03f), slant / 2 - 0.08f, t / 2 - 0.06f), V(0.07f, 0.34f, slant + 0.16f), turn, Vector2.one * 0.5f, true, true);
                // The blanket.
                float bare = look.Bare; int nu = Mathf.Clamp(Mathf.CeilToInt(len / 0.7f), 4, 60) + 4;
                float[] vs = { 0, 0.12f, 0.35f, 0.6f, 0.8f, 0.92f, 0.98f, 1.0f };
                if (look.Deep > 0) snow.Sheet(nu, vs.Length, (i, j) =>
                {
                    int m = i < nu / 2 ? i : nu - 1 - i; float edge = m == 0 ? 0 : m == 1 ? 0.03f : m == 2 ? 0.16f : -1;
                    float x = edge >= 0 ? (i < nu / 2 ? -hx + edge : hx - edge) : Mathf.Lerp(-hx + 0.16f, hx - 0.16f, (i - 2f) / (nu - 5f));
                    float wav = Mathf.PerlinNoise(x * 0.45f + seed * 7.7f, e * 3 + seed), end = slant + 0.1f - bare * Mathf.Max(0, wav * 2.2f - 0.55f), d = Mathf.Lerp(top, end, vs[j]);
                    float thick = look.Deep * (0.75f + 0.5f * Mathf.PerlinNoise(x * 0.5f + seed, d * 0.5f + e * 9)) * (m == 0 ? 0.02f : m == 1 ? 0.55f : m == 2 ? 0.9f : 1) * (j == 7 ? 0.0f : j == 6 ? 0.62f : j == 5 ? 0.9f : 1);
                    float soft = Mathf.Clamp01((d - top) / 0.7f); var p = S(x, d, t + (j == 0 ? 0 : 0.01f)); var n = Vector3.Lerp(Vector3.up, q * new Vector3(0, c, e * s), soft).normalized;
                    if (j == 7) p += Vector3.down * 0.02f;
                    return p + n * thick;
                }, Vector3.up);
                if (look.Tails)
                    near.Add(n => { for (float x = -len / 2 + 0.25f; x <= len / 2; x += 0.75f) n.Box(look.Trim, S(x, slant - over * 0.55f, -0.08f), V(0.09f, 0.15f, over * 1.1f / c), turn, Vector2.one * 0.5f, true, true); });
                if (look.Ice) near.Add(n => Icicles(n, S(-hx + 0.1f, slant, -0.02f), S(hx - 0.1f, slant, -0.02f), seed * 3 + e));
            }
            if (!look.Truss) return;
            // An open truss under each gable end: tie beam, king post, struts.
            foreach (int g in new[] { -1, 1 })
            {
                float x = g * (hx - 0.14f), w = hz * 0.62f, y = rise * 0.42f;
                k.Box(look.Trim, P(x, y, 0), V(0.16f, 0.2f, w * 2 * 0.98f), q, Vector2.one * 0.5f, true, true);
                k.Box(look.Trim, P(x, (y + rise) / 2 - 0.05f, 0), V(0.17f, rise - y, 0.18f), q, Vector2.one * 0.5f, true, true);
                float l = rise - y; foreach (int e in new[] { -1, 1 }) k.Box(look.Trim, P(x, y + l * 0.3f, e * l * 0.32f), V(0.13f, l * 0.8f, 0.13f), q * Quaternion.Euler(-e * 48, 0, 0), Vector2.one * 0.5f, true, true);
            }
        }

        /// A lean-to roof off a wall: from high (at the wall) down to low (reach out).
        static void PineLean(Kit k, SnowPile snow, List<Action<Kit>> near, PineFace f, float x0, float x1, float high, float low, float reach, PineRoof look, int seed)
        {
            float ang = Mathf.Atan2(high - low, reach), slant = Mathf.Sqrt(reach * reach + (high - low) * (high - low)), c = Mathf.Cos(ang), s = Mathf.Sin(ang), hx = (x1 - x0) / 2, mx = (x0 + x1) / 2; const float t = 0.12f;
            Vector3 S(float x, float d, float u) => f.P(x, high - d * s + u * c, -(d * c + u * s));
            k.Face(look.Skin, S(x0, slant, t), S(x0, 0, t), S(x1, 0, t), S(x1, slant, t), Vector2.one * 0.5f);
            k.Face(look.Under, S(x1, slant, 0), S(x1, 0, 0), S(x0, 0, 0), S(x0, slant, 0), Vector2.one * 0.5f);
            k.Face(look.Trim, S(x0, slant, -0.1f), S(x0, slant, t), S(x1, slant, t), S(x1, slant, -0.1f), Vector2.one * 0.5f);
            var turn = f.Q * Quaternion.Euler(-ang * Mathf.Rad2Deg, 0, 0);
            foreach (int g in new[] { -1, 1 }) k.Box(look.Trim, S(mx + g * hx, slant / 2, 0.02f), V(0.06f, 0.24f, slant), turn, Vector2.one * 0.5f, true, true);
            int nu = Mathf.Clamp(Mathf.CeilToInt((x1 - x0) / 0.6f), 4, 60) + 4; float[] vs = { 0, 0.04f, 0.3f, 0.65f, 0.88f, 0.97f, 1 };
            snow.Sheet(nu, vs.Length, (i, j) =>
            {
                int m = i < nu / 2 ? i : nu - 1 - i; float edge = m == 0 ? 0 : m == 1 ? 0.03f : m == 2 ? 0.14f : -1;
                float x = edge >= 0 ? (i < nu / 2 ? x0 + edge : x1 - edge) : Mathf.Lerp(x0 + 0.14f, x1 - 0.14f, (i - 2f) / (nu - 5f));
                float wav = Mathf.PerlinNoise(x * 0.6f + seed * 2.7f, seed), end = slant + 0.07f - look.Bare * 0.6f * Mathf.Max(0, wav * 2 - 0.6f);
                float thick = look.Deep * 0.75f * (0.7f + 0.6f * Mathf.PerlinNoise(x * 0.7f + seed, vs[j] * 2)) * (m == 0 ? 0.02f : m == 1 ? 0.55f : m == 2 ? 0.9f : 1) * (j == 6 ? 0 : j == 5 ? 0.65f : 1);
                return S(x, vs[j] * end, t + 0.01f) + Vector3.up * thick;
            }, Vector3.up);
            if (look.Tails) near.Add(n => { for (float x = x0 + 0.3f; x < x1; x += 0.6f) n.Box(look.Trim, S(x, slant * 0.5f, -0.06f), V(0.07f, 0.11f, slant * 0.98f), turn, Vector2.one * 0.5f, true, true); });
            if (look.Ice) near.Add(n => Icicles(n, S(x0 + 0.1f, slant, -0.06f), S(x1 - 0.1f, slant, -0.06f), seed * 5 + 2, 0.42f));
        }

        /// A flat roof behind a parapet, under a smooth drift.
        static void PineFlat(SnowPile snow, float x0, float x1, float y, float z0, float z1, float tall, int seed)
        {
            int nu = Mathf.CeilToInt((x1 - x0) / 1.2f) + 2, nv = Mathf.CeilToInt((z1 - z0) / 1.2f) + 2;
            snow.Sheet(nu, nv, (i, j) => { float x = Mathf.Lerp(x0, x1, i / (nu - 1f)), z = Mathf.Lerp(z0, z1, j / (nv - 1f)); return V(x, y + tall * (0.6f + 0.8f * Mathf.PerlinNoise(x * 0.35f + seed, z * 0.35f)), z); }, Vector3.up);
        }

        /// A stone chimney with a stepped cap, pots and snow on its shoulders.
        static void PineChimney(Kit k, SnowPile snow, Vector3 foot, float w, float d, float top, bool shoulders, Material stone = null)
        {
            stone = stone ?? PineRubble; float y = foot.y;
            if (shoulders)
            {
                float sh = y + (top - y) * 0.45f; k.Block(stone, foot, V(w * 1.5f, sh - y, d * 1.15f));
                foreach (int e in new[] { -1, 1 }) snow.Heap(V(foot.x + e * w * 0.62f, sh, foot.z), w * 0.2f, 0.1f, d * 2.2f / w);
            }
            k.Block(stone, foot, V(w, top - y, d));
            k.Block(PineCap, V(foot.x, top, foot.z), V(w + 0.2f, 0.12f, d + 0.2f)); k.Block(PineCap, V(foot.x, top + 0.12f, foot.z), V(w + 0.04f, 0.1f, d + 0.04f));
            foreach (int e in new[] { -1, 1 }) k.Cyl(Sf("rooftile", "#8F5038", 2), V(foot.x + e * w * 0.22f, top + 0.22f, foot.z), 0.13f, 0.38f, 10, true, 0.5f, 0.1f);
            snow.Heap(V(foot.x, top + 0.2f, foot.z), w * 0.5f, 0.12f, d / w);
        }

        // ---------- Porches and balconies ----------

        /// A rail of flat boards with cut edges, the way alpine balconies have, snow along the top.
        static void PineRailing(Kit k, SnowPile snow, List<Action<Kit>> near, PineFace f, float x0, float x1, float y, float z, Material wood, Material boards, bool carved, int seed)
        {
            f.Slab(k, wood, x0, x1, y + 0.92f, y + 1.0f, z - 0.07f, z + 0.07f); f.Slab(k, wood, x0, x1, y + 0.08f, y + 0.15f, z - 0.04f, z + 0.04f);
            SnowLine(snow, f, x0, x1, y + 1.0f, z - 0.07f, z + 0.07f, 0.09f, seed);
            float step = carved ? 0.2f : 0.16f; int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step));
            void Bars(Kit q)
            {
                for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(x0, x1, (i + 0.5f) / n);
                    if (!carved) { f.Slab(q, boards, x - 0.022f, x + 0.022f, y + 0.15f, y + 0.92f, z - 0.02f, z + 0.02f, true, false); continue; }
                    f.Slab(q, boards, x - 0.08f, x + 0.08f, y + 0.15f, y + 0.38f, z - 0.015f, z + 0.015f, true, false); f.Slab(q, boards, x - 0.045f, x + 0.045f, y + 0.38f, y + 0.52f, z - 0.015f, z + 0.015f, true, false);
                    f.Slab(q, boards, x - 0.085f, x + 0.085f, y + 0.52f, y + 0.7f, z - 0.015f, z + 0.015f, true, false); f.Slab(q, boards, x - 0.05f, x + 0.05f, y + 0.7f, y + 0.92f, z - 0.015f, z + 0.015f, true, false);
                }
            }
            if (carved) Bars(k); else near.Add(Bars);
        }

        static void PineBalcony(Kit k, SnowPile snow, List<Action<Kit>> near, PineFace f, float x0, float x1, float y, float reach, Material wood, Material boards, int seed)
        {
            float o = -reach;
            f.Slab(k, wood, x0, x1, y - 0.14f, y, o, 0); f.Slab(k, wood, x0 - 0.04f, x1 + 0.04f, y - 0.24f, y - 0.04f, o - 0.06f, o);
            PineRailing(k, snow, near, f, x0, x1, y, o + 0.06f, wood, boards, true, seed);
            foreach (int e in new[] { -1, 1 })
            {
                var side = new PineFace { O = f.P(e < 0 ? x0 + 0.04f : x1 - 0.04f, 0, o / 2), Q = f.Q * Quaternion.Euler(0, e < 0 ? 90 : 270, 0) };
                PineRailing(k, snow, near, side, -reach / 2 + 0.05f, reach / 2, y, 0, wood, boards, true, seed + 3);
            }
            int n = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 2.6f) + 1);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0 + 0.2f, x1 - 0.2f, i / (n - 1f));
                f.Slab(k, wood, x - 0.09f, x + 0.09f, y - 0.36f, y - 0.14f, o + 0.1f, 0); f.Tip(k, wood, x, y - 0.62f, -0.42f, 0.13f, 0.95f, 0.13f, 48);
            }
            SnowLine(snow, f, x0 + 0.1f, x1 - 0.1f, y, o + 0.12f, o + 0.5f, 0.1f, seed + 9);
        }

        /// Peeled-log posts, a carrying beam and curved-looking braces.
        static void PinePosts(Kit k, PineFace f, float x0, float x1, float y0, float y1, float z, int n, Material wood, bool round)
        {
            f.Slab(k, wood, x0 - 0.1f, x1 + 0.1f, y1, y1 + 0.24f, z - 0.11f, z + 0.11f);
            for (int i = 0; i < n; i++)
            {
                float x = n == 1 ? (x0 + x1) / 2 : Mathf.Lerp(x0, x1, i / (n - 1f));
                if (round) f.Post(k, wood, x, y0, y1, z, 0.13f); else f.Slab(k, wood, x - 0.1f, x + 0.1f, y0, y1, z - 0.1f, z + 0.1f, true);
                f.Slab(k, PineCap, x - 0.17f, x + 0.17f, y0, y0 + 0.16f, z - 0.17f, z + 0.17f);
                foreach (int e in new[] { -1, 1 }) if (!(i == 0 && e < 0) && !(i == n - 1 && e > 0)) f.Lean(k, wood, x + e * 0.36f, y1 - 0.32f, z, 0.1f, 0.92f, 0.1f, -e * 46);
            }
        }

        /// Plank decking with a step along its open edge. Feet follow it (PorchY).
        void PineDeck(Kit k, Transform g, PineFace f, float x0, float x1, float reach, float y, Material planks)
        {
            float z = -reach;
            k.Quad(planks, f.P(x0, y, z), f.P(x0, y, 0.05f), f.P(x1, y, 0.05f), f.P(x1, y, z), new Vector2(z, x0) / 2, new Vector2(0, x0) / 2, new Vector2(0, x1) / 2, new Vector2(z, x1) / 2);
            f.Slab(k, PineTrim, x0, x1, y - 0.3f, y - 0.005f, z - 0.02f, z + 0.06f);
            foreach (int e in new[] { -1, 1 }) f.Slab(k, PineTrim, e < 0 ? x0 : x1 - 0.06f, e < 0 ? x0 + 0.06f : x1, y - 0.3f, y - 0.005f, z, 0);
            var a = g.TransformPoint(f.P(x0, 0, z)); var b = g.TransformPoint(f.P(x1, 0, 0));
            PineDecks.Add((Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)), PorchTall));
        }

        public const float PorchTall = 0.18f;
        static readonly List<(Rect r, float y)> PineDecks = new List<(Rect, float)>();

        /// How far a boardwalk or porch lifts someone standing at (x, z), stepping up over its edge.
        public static float PorchY(float x, float z)
        {
            var p = new Vector2(x, z);
            foreach (var (r, y) in PineDecks)
            {
                if (!r.Contains(p)) continue;
                float edge = Mathf.Min(Mathf.Min(x - r.xMin, r.xMax - x), Mathf.Min(z - r.yMin, r.yMax - z));
                return y * Mathf.Clamp01(edge / 0.25f);
            }
            return 0;
        }

        // ---------- Showing it ----------

        /// A building: its shell is always there; the small parts, the signs and the room come and go with you.
        class PineBlock
        {
            public Vector3 At; public float Reach; public GameObject Near, Room, Far; public Transform G; public Rect Foot;
            public readonly List<Action<Kit>> Parts = new List<Action<Kit>>();
            public readonly List<Action<Transform>> Signs = new List<Action<Transform>>();
            public Action<Transform, MainRoom> Fit; public MainRoom Inside;
        }
        readonly List<PineBlock> pineBlocks = new List<PineBlock>();

        const float PineNear = 95, PineGone = 240, PineRoom = 44;
        float pineLodClock;

        /// Puts out what's near and takes in what's far, one building at a time.
        public void PineLod(Vector3 cam)
        {
            FirLod(cam); SmokeLod(cam); if (pineMade != null) MakePine();
            if ((pineLodClock -= Time.unscaledDeltaTime) > 0) return;
            pineLodClock = 0.05f;
            if (cam.x > Mtn.East + 100 || cam.z < -5000) { if (pineOut) foreach (var b in pineBlocks) TakeInPine(b); pineOut = false; if (westPines.Count > 0) PineShow(westPines, cam); return; }
            pineOut = true; PineShow(pineBlocks, cam);
        }

        void PineShow(List<PineBlock> blocks, Vector3 cam)
        {
            PineBlock next = null; float best = PineNear; bool room = false;
            foreach (var b in blocks)
            {
                if (b.G == null) continue; var at = blocks == westPines ? b.G.position : b.At; // a piece of the West is moved after it is made, and taken away again
                float d = Mathf.Max(0, new Vector2(at.x - cam.x, at.z - cam.z).magnitude - b.Reach) + Mathf.Max(0, cam.y - at.y - 45);
                if (b.Near == null && d < best) { best = d; next = b; room = false; }
                else if (b.Near != null && b.Fit != null && b.Room == null && d < PineRoom && d < best) { best = d; next = b; room = true; }
                if (b.Near != null)
                {
                    if (d > PineGone) { TakeInPine(b); continue; }
                    bool on = d < PineNear + 12; if (b.Near.activeSelf != on) b.Near.SetActive(on);
                }
                if (b.Room != null)
                {
                    bool on = d < PineRoom + 6; if (b.Room.activeSelf != on) { b.Room.SetActive(on); if (b.Far != null) b.Far.SetActive(!on); }
                    foreach (var l in b.Inside.Lamps) if (l.enabled != d < 24) l.enabled = d < 24;
                }
            }
            if (next == null || pineMade != null) return;
            if (room)
            {
                next.Inside = new MainRoom(); next.Room = new GameObject("Inside"); next.Room.transform.SetParent(next.G, false);
                next.Fit(next.Room.transform, next.Inside); PineSort(next.Room.transform); if (next.Far != null) next.Far.SetActive(false);
                return;
            }
            pineMade = next; pineMadeAt = 0; pineMadeKit = null;
            next.Near = new GameObject("Near"); next.Near.transform.SetParent(next.G, false);
        }

        // The close-up parts being put together: a little each frame, so walking up to a lodge never stutters.
        PineBlock pineMade; int pineMadeAt; Kit pineMadeKit;

        void MakePine()
        {
            var b = pineMade; if (b.Near == null) { pineMade = null; pineMadeKit = null; return; }
            float until = Time.realtimeSinceStartup + 0.003f;
            pineMadeKit ??= new Kit { Chart = true };
            while (pineMadeAt < b.Parts.Count && pineMadeKit.Verts < 30000)
            {
                b.Parts[pineMadeAt++](pineMadeKit);
                if (Time.realtimeSinceStartup > until && pineMadeAt < b.Parts.Count) return;
            }
            if (pineMadeKit.Verts > 0) { pineMadeKit.Build(b.Near.transform, "Parts", true, true); pineMadeKit = null; if (pineMadeAt < b.Parts.Count) return; }
            foreach (var s in b.Signs) s(b.Near.transform);
            PineSort(b.Near.transform); pineMade = null; pineMadeKit = null;
        }
        bool pineOut;

        static void PineSort(Transform t) => Reach.Sort(t);

        static void TakeInPine(PineBlock b)
        {
            foreach (var go in new[] { b.Near, b.Room })
            {
                if (go == null) continue;
                foreach (var m in go.GetComponentsInChildren<MeshFilter>(true)) if (m.sharedMesh != null && m.sharedMesh.name == Kit.KitMesh) UnityEngine.Object.Destroy(m.sharedMesh);
                UnityEngine.Object.Destroy(go);
            }
            b.Near = b.Room = null; if (b.Far != null) b.Far.SetActive(true);
        }
    }
}
