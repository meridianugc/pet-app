using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The parts houses are made of: walls of clapboard, shingle or brick, roofs with thickness,
    /// windows with a room behind them (Tower.shader), doors, porches, dormers, chimneys, garages,
    /// fences. TownHouseStyles.cs puts them together into kinds of houses. A house is described once
    /// and built in two goes: the body, which is always there, and the small parts (porch rails,
    /// louvers, flowers, chairs), which are put out as you come near like the city's shops.
    public partial class Town
    {
        /// Paint and materials for one house.
        class HousePaint
        {
            public string Wall = "siding", WallHex = "#D9D4C7", Trim = "#F4F1EA", Roof = "#4A4744", RoofSet = "shingle", Door = "#7A2E2A", Shutter, Base = "#8A7F73", BaseSet = "brick", Accent = "#B9A27C", Sash = "#F4F1EA", Porch = "#8C8478";
            public int Across = 2, Up = 2;          // panes in a window
            public bool Worn;                       // boarded, stained and patched
            Material wall, trim, roof;
            public Material W => wall != null ? wall : wall = Surf.Get(Wall, WallHex, Wall == "brick" ? 1.6f : 1);
            public Material T => trim != null ? trim : trim = Pt(Trim, Worn ? 0.12f : 0.32f);
            public Material R => roof != null ? roof : roof = Surf.Get(RoofSet, Roof);
            public Material B => Surf.Get(BaseSet, Base, BaseSet == "brick" ? 1.6f : 1);
        }

        static readonly Dictionary<string, Material> houseGlass = new Dictionary<string, Material>();

        /// Glass for a window w wide and h high whose sill is 0.8 m above the floor of its room.
        static Material HouseGlass(float w, float h, string sash, int across, int up, bool worn)
        {
            string key = w.ToString("0.00") + "x" + h.ToString("0.00") + sash + across + up + worn;
            if (houseGlass.TryGetValue(key, out var m) && m != null) return m;
            return houseGlass[key] = TowerWall("house " + key, "siding", sash, 1, sash, sash, worn ? "#8E9A94" : "#C6D6DA",
                new Vector4(w, 3.2f, w < 1.5f ? 3 : 2, 4.2f), new Vector4(0, 0.8f, 0.8f + h, 0.1f), new Vector4(across, up, 0.045f, 0), new Vector4(worn ? 0.3f : 0.6f, 0.8f, 0.07f, 0));
        }

        /// A spot to build on: x to the right seen from the street, y up, z back from the front wall.
        partial class Plot
        {
            public Kit K; public Kit Glow; public Transform Holder;
            public Vector3 O; public Quaternion R; public float M = 1;      // M -1 builds it mirrored
            public bool Near;                                                // building the small parts
            public HousePaint C; public int Seed;
            /// The front doors of the house being built now, and how high each stands: people live behind them.
            public static List<(Vector3 at, float deck)> Doors;

            public Vector3 P(float x, float y, float z) => O + R * new Vector3(M * x, y, z);
            public Vector3 D(float x, float y, float z) => R * new Vector3(M * x, y, z);
            public Plot At(float x, float y, float z, float yaw = 0) => new Plot { K = K, Glow = Glow, Holder = Holder, O = P(x, y, z), R = R * Quaternion.Euler(0, M * yaw, 0), M = M, Near = Near, C = C, Seed = Seed };
            public int Pick(int n, int salt = 0) => Mathf.Abs((Seed * 73 + salt * 31 + (Seed + salt) * (Seed + 7) % 53) % n);

            // ---------- Shapes: Body... only in the first go, Bit... only in the second ----------

            /// A flat face whose pattern runs level and true whatever way it leans, and lines up with its neighbors.
            public void Flat(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                a = P(a.x, a.y, a.z); b = P(b.x, b.y, b.z); c = P(c.x, c.y, c.z); d = P(d.x, d.y, d.z); outward = D(outward.x, outward.y, outward.z);
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), outward) < 0) { var t = b; b = d; d = t; }
                Axes(Vector3.Cross(b - a, d - a).normalized, out var u, out var v);
                Vector2 T(Vector3 p) => new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) / 2;
                K.Quad(m, a, b, c, d, T(a), T(b), T(c), T(d));
            }

            public void Tri(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                a = P(a.x, a.y, a.z); b = P(b.x, b.y, b.z); c = P(c.x, c.y, c.z); outward = D(outward.x, outward.y, outward.z);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { var t = b; b = c; c = t; }
                Axes(Vector3.Cross(b - a, c - a).normalized, out var u, out var v);
                Vector2 T(Vector3 p) => new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) / 2;
                K.Tri(m, a, b, c, T(a), T(b), T(c));
            }

            static void Axes(Vector3 n, out Vector3 u, out Vector3 v)
            {
                u = Mathf.Abs(n.y) > 0.98f ? Vector3.right : Vector3.Cross(n, Vector3.up).normalized;
                v = Vector3.Cross(u, n);
            }

            public void Box(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool top = true, bool under = false)
            {
                if (x1 - x0 < 0.001f || y1 - y0 < 0.001f || z1 - z0 < 0.001f) return;
                Vector3 A(float x, float y, float z) => new Vector3(x, y, z);
                Flat(m, A(x0, y0, z0), A(x0, y1, z0), A(x1, y1, z0), A(x1, y0, z0), Vector3.back);
                Flat(m, A(x0, y0, z1), A(x0, y1, z1), A(x1, y1, z1), A(x1, y0, z1), Vector3.forward);
                Flat(m, A(x0, y0, z0), A(x0, y1, z0), A(x0, y1, z1), A(x0, y0, z1), Vector3.left);
                Flat(m, A(x1, y0, z0), A(x1, y1, z0), A(x1, y1, z1), A(x1, y0, z1), Vector3.right);
                if (top) Flat(m, A(x0, y1, z0), A(x0, y1, z1), A(x1, y1, z1), A(x1, y1, z0), Vector3.up);
                if (under) Flat(m, A(x0, y0, z0), A(x0, y0, z1), A(x1, y0, z1), A(x1, y0, z0), Vector3.down);
            }

            /// A small box by its middle and size, turned if need be.
            public void Bit(Material m, float x, float y, float z, float sx, float sy, float sz, float yaw = 0, float pitch = 0, float roll = 0)
                => K.Box(m, P(x, y, z), new Vector3(sx, sy, sz), R * Quaternion.Euler(pitch, M * yaw, M * roll), Vector2.one * 0.5f, true, true);
            /// A squared timber from one point to another.
            public void Bar(Material m, Vector3 a, Vector3 b, float wide, float tall)
            {
                a = P(a.x, a.y, a.z); b = P(b.x, b.y, b.z);
                K.Box(m, (a + b) / 2, new Vector3(wide, tall, (b - a).magnitude), Quaternion.LookRotation(b - a), Vector2.one * 0.5f, true, true);
            }
            public void Tube(Material m, Vector3 a, Vector3 b, float r, int sides = 6, float r2 = -1) => K.Tube(m, P(a.x, a.y, a.z), P(b.x, b.y, b.z), r, sides, true, r2);
            public void Cyl(Material m, float x, float y, float z, float r, float h, int sides = 10, float top = -1) => K.Cyl(m, P(x, y, z), r, h, sides, true, 0.5f, top);
            public void Dome(Material m, float x, float y, float z, float r, float h, int sides = 8, int rings = 3) => K.Dome(m, P(x, y, z), r, h, sides, rings);

            // ---------- Things on a wall. Side 0 front, 1 back, 2 left, 3 right; c is where the wall stands ----------

            static Vector3 On(int side, float c, float u, float y, float o)
                => side == 0 ? new Vector3(u, y, c - o) : side == 1 ? new Vector3(u, y, c + o) : side == 2 ? new Vector3(c - o, y, u) : new Vector3(c + o, y, u);
            static Vector3 OutOf(int side) => side == 0 ? Vector3.back : side == 1 ? Vector3.forward : side == 2 ? Vector3.left : Vector3.right;

            public void WallBox(Material m, int side, float c, float u0, float u1, float y0, float y1, float from, float to, bool under = true)
            {
                var a = On(side, c, u0, y0, from); var b = On(side, c, u1, y1, to);
                Box(m, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x), y0, y1, Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z), true, under);
            }

            public void Wall(Material m, int side, float c, float u0, float u1, float y0, float y1)
                => Flat(m, On(side, c, u0, y0, 0), On(side, c, u0, y1, 0), On(side, c, u1, y1, 0), On(side, c, u1, y0, 0), OutOf(side));

            /// Four walls, with boards at the corners when they're clad in wood.
            public void Walls(Material m, float x0, float x1, float z0, float z1, float y0, float y1, bool corners = true)
            {
                if (Near) return;
                Wall(m, 0, z0, x0, x1, y0, y1); Wall(m, 1, z1, x0, x1, y0, y1); Wall(m, 2, x0, z0, z1, y0, y1); Wall(m, 3, x1, z0, z1, y0, y1);
                if (!corners || C.Wall == "brick" || C.Wall == "stucco" || C.Wall == "ashlar") return;
                foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 })
                    { float cx = x == x0 ? x + 0.045f : x - 0.045f, cz = z == z0 ? z + 0.045f : z - 0.045f; Box(C.T, cx - 0.07f, cx + 0.07f, y0, y1, cz - 0.07f, cz + 0.07f, false); }
            }

            /// The masonry the house stands on, a ledge over it, and the shade where it meets the ground.
            public void Foot(float x0, float x1, float z0, float z1, float h)
            {
                if (Near) return;
                Box(C.B, x0 - 0.03f, x1 + 0.03f, 0, h, z0 - 0.03f, z1 + 0.03f, false);
                Box(C.T, x0 - 0.06f, x1 + 0.06f, h, h + 0.09f, z0 - 0.06f, z1 + 0.06f);
                if (FootShade == null) return;
                const float w = 1.2f, y = 0.04f; var a = new Vector2(0, 1); var b = Vector2.zero;
                void Dark(Vector3 p, Vector3 q, Vector3 r, Vector3 s)
                {
                    p = P(p.x, p.y, p.z); q = P(q.x, q.y, q.z); r = P(r.x, r.y, r.z); s = P(s.x, s.y, s.z);
                    if (Vector3.Cross(q - p, s - p).y < 0) K.Quad(FootShade, s, r, q, p, a, b, b, a); else K.Quad(FootShade, p, q, r, s, a, b, b, a);
                }
                Dark(new Vector3(x0 - w, y, z0 - w), new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1 + w, y, z0 - w));
                Dark(new Vector3(x0 - w, y, z1 + w), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1 + w, y, z1 + w));
                Dark(new Vector3(x0 - w, y, z0 - w), new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0 - w, y, z1 + w));
                Dark(new Vector3(x1 + w, y, z0 - w), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x1 + w, y, z1 + w));
            }

            public enum Trimmed { Plain, Shutters, Box, Stone, Hood }

            /// A window: glass with a room behind it, casing, a sill that sheds water, and what goes with it.
            public void Window(int side, float c, float u, float sill, float w, float h, Trimmed kind = Trimmed.Plain, int across = 0, int up = 0)
            {
                int n = Pick(7, Mathf.RoundToInt(u * 10 + sill * 7) + side * 5);
                if (C.Worn && n < 2) { Boarded(side, c, u, sill, w, h); return; }
                float a = u - w / 2, b = u + w / 2;
                bool stone = kind == Trimmed.Stone;
                var t = stone ? Surf.Get("concrete", C.Trim) : C.T;
                if (!Near)
                {
                    var glass = HouseGlass(w, h, C.Sash, across > 0 ? across : C.Across, up > 0 ? up : C.Up, C.Worn);
                    // Which room of the endless row this is: the middle bay of one, picked by the seed.
                    int bays = w < 1.5f ? 3 : 2; float cell = (Pick(40, n + side) * bays + (bays == 3 ? 1 : 0)) * w, floor = Pick(30, n * 3) * 3.2f + 0.8f;
                    Vector3 p0 = On(side, c, a, sill, 0.015f), p1 = On(side, c, a, sill + h, 0.015f), p2 = On(side, c, b, sill + h, 0.015f), p3 = On(side, c, b, sill, 0.015f);
                    p0 = P(p0.x, p0.y, p0.z); p1 = P(p1.x, p1.y, p1.z); p2 = P(p2.x, p2.y, p2.z); p3 = P(p3.x, p3.y, p3.z);
                    var o = OutOf(side); o = D(o.x, o.y, o.z);
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p3 - p0), o) < 0) { var s = p0; p0 = p3; p3 = s; s = p1; p1 = p2; p2 = s; }
                    K.Quad(glass, p0, p1, p2, p3, new Vector2(cell, floor) / 2, new Vector2(cell, floor + h) / 2, new Vector2(cell + w, floor + h) / 2, new Vector2(cell + w, floor) / 2);
                    float e = stone ? 0.05f : 0.1f;
                    WallBox(t, side, c, a - e, a, sill - 0.02f, sill + h, 0, 0.055f); WallBox(t, side, c, b, b + e, sill - 0.02f, sill + h, 0, 0.055f);
                    WallBox(t, side, c, a - e - (stone ? 0.1f : 0), b + e + (stone ? 0.1f : 0), sill + h, sill + h + (stone ? 0.24f : 0.13f), 0, 0.06f);
                    WallBox(t, side, c, a - e - 0.04f, b + e + 0.04f, sill - 0.08f, sill, 0, 0.12f);
                    if (kind == Trimmed.Hood) { WallBox(t, side, c, a - e - 0.05f, b + e + 0.05f, sill + h + 0.13f, sill + h + 0.19f, 0, 0.15f); }
                    if (C.Shutter != null && (kind == Trimmed.Shutters || kind == Trimmed.Box))
                    {
                        var sh = Pt(C.Shutter, 0.3f); float sw = Mathf.Min(w * 0.48f, 0.46f);
                        foreach (int i in new[] { -1, 1 }) { float x = i < 0 ? a - e - sw - 0.02f : b + e + 0.02f; WallBox(sh, side, c, x, x + sw, sill, sill + h, 0, 0.035f); }
                    }
                    return;
                }
                if (C.Shutter != null && (kind == Trimmed.Shutters || kind == Trimmed.Box))
                {
                    // Frames round the shutters and their louvers.
                    var sh = Pt(C.Shutter, 0.3f); float sw = Mathf.Min(w * 0.48f, 0.46f);
                    foreach (int i in new[] { -1, 1 })
                    {
                        float x = i < 0 ? a - 0.1f - sw - 0.02f : b + 0.1f + 0.02f;
                        WallBox(sh, side, c, x, x + 0.05f, sill, sill + h, 0.03f, 0.065f); WallBox(sh, side, c, x + sw - 0.05f, x + sw, sill, sill + h, 0.03f, 0.065f);
                        foreach (float y in new[] { sill, sill + h * 0.5f - 0.04f, sill + h - 0.08f }) WallBox(sh, side, c, x, x + sw, y, y + 0.08f, 0.03f, 0.065f);
                        for (float y = sill + 0.12f; y < sill + h - 0.1f; y += 0.085f) WallBox(sh, side, c, x + 0.05f, x + sw - 0.05f, y, y + 0.04f, 0.03f, 0.052f);
                    }
                }
                if (kind == Trimmed.Box || (kind == Trimmed.Stone && n == 3 && !C.Worn))
                {
                    WallBox(Pt(C.Shutter ?? C.Door, 0.3f), side, c, a, b, sill - 0.3f, sill - 0.08f, 0.02f, 0.26f);
                    string[] petals = { "#D9455F", "#F2C14E", "#F1ECE4", "#B07CD8", "#E8788A" };
                    int many = Mathf.Max(3, Mathf.RoundToInt(w / 0.13f));
                    for (int i = 0; i < many; i++)
                    {
                        var g = On(side, c, a + (i + 0.5f) * w / many, sill - 0.1f, 0.14f + i % 2 * 0.05f);
                        Dome(Pt("#4C7A38", 0.1f), g.x, g.y, g.z, 0.1f, 0.15f, 6, 2); Dome(Pt(petals[(n + i) % 5], 0.15f), g.x, g.y + 0.11f, g.z, 0.05f, 0.06f, 5, 2);
                    }
                }
                if (C.Worn && n == 4 && side != 0) WallUnit(side, c, u, sill);
                if (C.Worn && sill < 2.5f && n != 4)
                {
                    // Bars over the street-floor windows.
                    var iron = Pt("#2A2826", 0.3f);
                    for (float x = a + 0.06f; x < b; x += 0.14f) WallBox(iron, side, c, x, x + 0.018f, sill - 0.05f, sill + h + 0.05f, 0.11f, 0.128f);
                    foreach (float y in new[] { sill, sill + h * 0.5f, sill + h }) WallBox(iron, side, c, a - 0.05f, b + 0.05f, y, y + 0.025f, 0.1f, 0.13f);
                }
            }

            /// An air conditioner hanging out of a window.
            public void WallUnit(int side, float c, float u, float sill)
            {
                WallBox(Pt("#C4C2B8", 0.3f), side, c, u - 0.31f, u + 0.31f, sill, sill + 0.42f, 0, 0.4f);
                for (int i = 0; i < 6; i++) WallBox(Pt("#6E7276", 0.3f), side, c, u - 0.26f, u + 0.26f, sill + 0.06f + i * 0.055f, sill + 0.08f + i * 0.055f, 0.4f, 0.41f);
            }

            /// Plywood nailed over a hole, never quite straight.
            void Boarded(int side, float c, float u, float sill, float w, float h)
            {
                if (!Near)
                {
                    WallBox(Surf.Get("timber", "#9A7B52", 0.5f), side, c, u - w / 2 - 0.06f, u + w / 2 + 0.06f, sill - 0.04f, sill + h + 0.05f, 0, 0.04f);
                    WallBox(C.T, side, c, u - w / 2 - 0.14f, u + w / 2 + 0.14f, sill - 0.1f, sill - 0.04f, 0, 0.1f);
                    return;
                }
                var plank = Surf.Get("timber", "#7C6140"); var nail = Pt("#3A3734", 0.5f);
                for (int i = 0; i < 2; i++)
                {
                    float y = sill + h * (0.3f + i * 0.42f); int tilt = (Pick(9, i) - 4);
                    var at = On(side, c, u, y, 0.06f); bool along = side < 2;
                    Bit(plank, at.x, at.y, at.z, along ? w + 0.35f : 0.03f, 0.16f, along ? 0.03f : w + 0.35f, 0, along ? 0 : tilt * 1.4f, along ? tilt * 1.4f : 0);
                    foreach (int e in new[] { -1, 1 }) { var q = On(side, c, u + e * (w / 2 + 0.08f), y + (along ? e * tilt * 0.012f : 0), 0.08f); Bit(nail, q.x, q.y, q.z, 0.025f, 0.025f, 0.02f); }
                }
            }

            /// The front door in its frame, with glass over or beside it and a lantern.
            public void Door(float x, float y, float z, bool lights = false, bool arched = false, int lantern = 1, float w = 1.0f)
            {
                if (!Near) Doors?.Add((P(x, y + 0.02f, z - 0.12f), y));
                const float h = 2.15f; float a = x - w / 2, b = x + w / 2, wide = lights ? 0.42f : 0;
                var leaf = Pt(C.Door, C.Worn ? 0.15f : 0.5f);
                if (!Near)
                {
                    Box(leaf, a, b, y, y + h, z - 0.03f, z);
                    foreach (int e in new[] { -1, 1 }) { float s = e < 0 ? a - wide - 0.14f : b + wide; Box(C.T, s, s + 0.14f, y, y + h + 0.1f, z - 0.1f, z); }
                    Box(C.T, a - wide - 0.2f, b + wide + 0.2f, y + h, y + h + 0.16f, z - 0.12f, z, true, true);
                    Box(C.T, a - wide - 0.26f, b + wide + 0.26f, y + h + 0.16f, y + h + 0.22f, z - 0.2f, z, true, true);
                    if (lights) foreach (int e in new[] { -1, 1 }) { float s = e < 0 ? a - wide + 0.06f : b + 0.06f; Pane(s, s + wide - 0.12f, y + 0.55f, y + h - 0.08f, z - 0.02f); Box(C.T, s - 0.06f, s + wide - 0.06f, y, y + 0.5f, z - 0.05f, z); }
                    if (arched)
                        for (int i = 0; i < 7; i++)
                        {
                            float t0 = Mathf.PI * i / 7, t1 = Mathf.PI * (i + 1) / 7, r = w / 2 + 0.14f; float yy = y + h + 0.12f;
                            Tri(leaf, new Vector3(x, yy, z - 0.125f), new Vector3(x + Mathf.Cos(t0) * r, yy + Mathf.Sin(t0) * r, z - 0.125f), new Vector3(x + Mathf.Cos(t1) * r, yy + Mathf.Sin(t1) * r, z - 0.125f), Vector3.back);
                            Bar(C.T, new Vector3(x + Mathf.Cos(t0) * r, yy + Mathf.Sin(t0) * r, z - 0.1f), new Vector3(x + Mathf.Cos(t1) * r, yy + Mathf.Sin(t1) * r, z - 0.1f), 0.12f, 0.12f);
                        }
                    if (Glow != null && (!C.Worn || Pick(3, 9) == 0))
                    {
                        // The porch light, and what it does to the floor.
                        var lit = Shapes.Glow(Shapes.Hex("#FFD9A0")); var l = P(x + lantern * (w / 2 + wide + 0.42f), y + 1.86f, z - 0.17f);
                        Glow.Box(lit, l, new Vector3(0.13f, 0.2f, 0.13f), R, Vector2.one * 0.5f, true, true);
                        Vector3 q0 = P(x - 1.9f, y + 0.02f, z - 2.4f), q1 = P(x - 1.9f, y + 0.02f, z + 0.1f), q2 = P(x + 1.9f, y + 0.02f, z + 0.1f), q3 = P(x + 1.9f, y + 0.02f, z - 2.4f);
                        if (M < 0) { var s = q0; q0 = q3; q3 = s; s = q1; q1 = q2; q2 = s; }
                        Glow.Quad(PoolSoft, q0, q1, q2, q3, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    }
                    return;
                }
                // Raised panels, a window in the door, knob, bell, letter slot, mat, numbers, lantern.
                var deep = Pt(C.Door, 0.3f); var brass = Surf.Get("brushed", "#B8925A"); var iron = Pt("#1F2123", 0.45f);
                foreach (int e in new[] { -1, 1 })
                {
                    float px = x + e * w * 0.22f;
                    Box(leaf, px - w * 0.16f, px + w * 0.16f, y + 0.18f, y + 0.82f, z - 0.05f, z - 0.03f); Box(deep, px - w * 0.12f, px + w * 0.12f, y + 0.24f, y + 0.76f, z - 0.062f, z - 0.05f);
                    Box(leaf, px - w * 0.16f, px + w * 0.16f, y + 0.98f, y + 1.5f, z - 0.05f, z - 0.03f); Box(deep, px - w * 0.12f, px + w * 0.12f, y + 1.04f, y + 1.44f, z - 0.062f, z - 0.05f);
                }
                Box(Pt("#5E7078", 0.85f), x - w * 0.36f, x + w * 0.36f, y + 1.62f, y + 1.98f, z - 0.045f, z - 0.03f);
                foreach (float s in new[] { -0.12f, 0.12f }) Box(leaf, x + s * w - 0.012f, x + s * w + 0.012f, y + 1.62f, y + 1.98f, z - 0.055f, z - 0.045f);
                Dome(brass, x + w * 0.41f, y + 1.0f, z - 0.075f, 0.035f, 0.035f); Box(brass, x + w * 0.38f, x + w * 0.44f, y + 0.94f, y + 1.14f, z - 0.04f, z - 0.03f);
                Box(brass, x - 0.13f, x + 0.13f, y + 0.87f, y + 0.93f, z - 0.056f, z - 0.03f);
                float lx = x + lantern * (w / 2 + wide + 0.42f);
                Bit(iron, lx, y + 1.86f, z - 0.05f, 0.09f, 0.3f, 0.06f); Bit(iron, lx, y + 1.98f, z - 0.17f, 0.17f, 0.03f, 0.17f); Bit(iron, lx, y + 1.74f, z - 0.17f, 0.15f, 0.03f, 0.15f); Bit(Pt("#E9DDC2", 0.7f), lx, y + 1.86f, z - 0.17f, 0.11f, 0.19f, 0.11f);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Bit(iron, lx + e * 0.065f, y + 1.86f, z - 0.17f + f * 0.065f, 0.014f, 0.22f, 0.014f);
                Bit(Surf.Get("weave", C.Worn ? "#5A5348" : "#8C7248"), x, y + 0.015f, z - 0.55f, 0.95f, 0.025f, 0.55f);
                Bit(brass, x - lantern * (w / 2 + wide + 0.3f), y + 1.18f, z - 0.02f, 0.05f, 0.09f, 0.03f);
                if (Holder != null) { var g = new GameObject("House number").transform; g.SetParent(Holder, false); g.SetPositionAndRotation(P(x - lantern * (w / 2 + wide + 0.42f), y + 1.62f, z - 0.02f), R); Letters(g, Vector3.zero, (100 + Pick(80) * 2 + 1).ToString(), Shapes.Hex(C.Worn ? "#3A352F" : "#2A2C2E"), 0.5f, 0.2f); }
            }

            /// Plain glass for sidelights.
            void Pane(float x0, float x1, float y0, float y1, float z)
            {
                Box(Pt("#4C5E66", 0.88f), x0, x1, y0, y1, z - 0.01f, z);
                for (int i = 1; i < 4; i++) { float y = Mathf.Lerp(y0, y1, i / 4f); Box(C.T, x0, x1, y - 0.012f, y + 0.012f, z - 0.025f, z - 0.01f); }
            }

            // ---------- Roofs ----------

            const float Thick = 0.17f;

            /// A pitched roof with real thickness, boards along its edges and gutters, over x0..x1 by z0..z1.
            public void Gable(float x0, float x1, float z0, float z1, float y, float rise, bool ridgeX, float over = 0.45f, float rake = 0.32f, Material fill = null, bool front = true, bool back = true)
            {
                if (Near) return;
                float s0 = ridgeX ? x0 : z0, s1 = ridgeX ? x1 : z1, t0 = ridgeX ? z0 : x0, t1 = ridgeX ? z1 : x1;
                float mid = (t0 + t1) / 2, half = (t1 - t0) / 2, slope = rise / half, low = y - over * slope;
                float a = front ? s0 - rake : s0, b = back ? s1 + rake : s1;
                Vector3 A(float s, float h, float t) => ridgeX ? new Vector3(s, h, t) : new Vector3(t, h, s);
                var along = A(1, 0, 0);
                foreach (int e in new[] { -1, 1 })
                {
                    float edge = mid + e * (half + over); var o = A(0, 0, e);
                    Flat(C.R, A(a, low + Thick, edge), A(a, y + rise + Thick, mid), A(b, y + rise + Thick, mid), A(b, low + Thick, edge), A(0, 1, e * slope));
                    Flat(C.T, A(a, low, edge), A(a, y + rise, mid), A(b, y + rise, mid), A(b, low, edge), A(0, -1, -e * slope));
                    Flat(C.T, A(a, low, edge), A(a, low + Thick, edge), A(b, low + Thick, edge), A(b, low, edge), o);
                    // Boards up the gable ends.
                    foreach (int f in new[] { -1, 1 })
                    {
                        if (f < 0 ? !front : !back) continue;
                        float s = f < 0 ? a : b, d = 0.09f;
                        Flat(C.T, A(s, low - d, edge), A(s, low + Thick, edge), A(s, y + rise + Thick, mid), A(s, y + rise - d, mid), along * f);
                        Flat(C.T, A(s - f * 0.05f, low - d, edge), A(s - f * 0.05f, low + Thick, edge), A(s - f * 0.05f, y + rise + Thick, mid), A(s - f * 0.05f, y + rise - d, mid), along * -f);
                    }
                    // The gutter.
                    var g = Pt(C.Trim, 0.45f); var g0 = A(a + 0.04f, low + 0.03f, edge + e * 0.05f); var g1 = A(b - 0.04f, low + 0.14f, edge + e * 0.05f);
                    Box(g, Mathf.Min(g0.x, g1.x) - (ridgeX ? 0 : 0.055f), Mathf.Max(g0.x, g1.x) + (ridgeX ? 0 : 0.055f), low + 0.03f, low + 0.14f, Mathf.Min(g0.z, g1.z) - (ridgeX ? 0.055f : 0), Mathf.Max(g0.z, g1.z) + (ridgeX ? 0.055f : 0), true, true);
                }
                Bar(C.R, A(a, y + rise + Thick, mid), A(b, y + rise + Thick, mid), 0.26f, 0.06f);
                fill = fill ?? C.W;
                if (front) Tri(fill, A(s0, y, t0), A(s0, y + rise, mid), A(s0, y, t1), along * -1);
                if (back) Tri(fill, A(s1, y, t0), A(s1, y + rise, mid), A(s1, y, t1), along);
            }

            /// Four slopes up to a short ridge.
            public void Hip(float x0, float x1, float z0, float z1, float y, float rise, float over = 0.5f)
            {
                if (Near) return;
                float a = x0 - over, b = x1 + over, c = z0 - over, d = z1 + over, h = Mathf.Min(b - a, d - c) / 2, top = y + Thick;
                Vector3 V3(float x, float yy, float z) => new Vector3(x, yy, z);
                Vector3 r0, r1; bool wide = b - a >= d - c;
                if (wide) { r0 = V3(a + h, top + rise, (c + d) / 2); r1 = V3(b - h, top + rise, (c + d) / 2); } else { r0 = V3((a + b) / 2, top + rise, c + h); r1 = V3((a + b) / 2, top + rise, d - h); }
                if (wide)
                {
                    Flat(C.R, V3(a, top, c), r0, r1, V3(b, top, c), V3(0, 1, -1)); Flat(C.R, V3(a, top, d), r0, r1, V3(b, top, d), V3(0, 1, 1));
                    Tri(C.R, V3(a, top, c), r0, V3(a, top, d), V3(-1, 1, 0)); Tri(C.R, V3(b, top, c), r1, V3(b, top, d), V3(1, 1, 0));
                }
                else
                {
                    Flat(C.R, V3(a, top, c), r0, r1, V3(a, top, d), V3(-1, 1, 0)); Flat(C.R, V3(b, top, c), r0, r1, V3(b, top, d), V3(1, 1, 0));
                    Tri(C.R, V3(a, top, c), r0, V3(b, top, c), V3(0, 1, -1)); Tri(C.R, V3(a, top, d), r1, V3(b, top, d), V3(0, 1, 1));
                }
                foreach (var (p, q) in new[] { (V3(a, top, c), r0), (V3(b, top, c), wide ? r1 : r0), (V3(a, top, d), wide ? r0 : r1), (V3(b, top, d), r1), (r0, r1) }) if ((p - q).sqrMagnitude > 0.01f) Bar(C.R, p, q, 0.22f, 0.07f);
                Box(C.T, a, b, y, top, c, d, false, true);
                Box(C.T, a - 0.09f, b + 0.09f, y + 0.05f, y + 0.15f, c - 0.09f, d + 0.09f, true, true);
            }

            /// One slope leaning on a wall (porches, garages). It falls toward side 0, 2 or 3.
            public void Lean(float x0, float x1, float z0, float z1, float low, float high, int side = 0, float over = 0.3f, Material roof = null)
            {
                if (Near) return;
                roof = roof ?? C.R; Vector3 V3(float x, float yy, float z) => new Vector3(x, yy, z);
                const float th = 0.14f;
                if (side == 0)
                {
                    float s = (high - low) / (z1 - z0), f = z0 - over, yf = low - over * s, a = x0 - 0.2f, b = x1 + 0.2f;
                    Flat(roof, V3(a, yf + th, f), V3(a, high + th, z1), V3(b, high + th, z1), V3(b, yf + th, f), V3(0, 1, -s));
                    Flat(C.T, V3(a, yf, f), V3(a, high, z1), V3(b, high, z1), V3(b, yf, f), V3(0, -1, s));
                    Flat(C.T, V3(a, yf - 0.05f, f), V3(a, yf + th, f), V3(b, yf + th, f), V3(b, yf - 0.05f, f), Vector3.back);
                    foreach (int e in new[] { -1, 1 }) { float x = e < 0 ? a : b; Flat(C.T, V3(x, yf - 0.05f, f), V3(x, yf + th, f), V3(x, high + th, z1), V3(x, high - 0.05f, z1), V3(e, 0, 0)); }
                    Box(C.T, a, b, yf + 0.02f, yf + 0.13f, f - 0.1f, f, true, true);
                    return;
                }
                {
                    int e = side == 2 ? -1 : 1; float inner = e < 0 ? x1 : x0, outer = e < 0 ? x0 : x1, s = (high - low) / (x1 - x0), f = outer + e * over, yf = low - over * s, a = z0 - 0.3f, b = z1 + 0.3f;
                    Flat(roof, V3(f, yf + th, a), V3(inner, high + th, a), V3(inner, high + th, b), V3(f, yf + th, b), V3(e * s, 1, 0));
                    Flat(C.T, V3(f, yf, a), V3(inner, high, a), V3(inner, high, b), V3(f, yf, b), V3(-e * s, -1, 0));
                    Flat(C.T, V3(f, yf - 0.05f, a), V3(f, yf + th, a), V3(f, yf + th, b), V3(f, yf - 0.05f, b), V3(e, 0, 0));
                    foreach (int g in new[] { -1, 1 }) { float z = g < 0 ? a : b; Flat(C.T, V3(f, yf - 0.05f, z), V3(f, yf + th, z), V3(inner, high + th, z), V3(inner, high - 0.05f, z), V3(0, 0, g)); }
                }
            }

            /// A little house on the roof with a window in it. z is its front, y where it comes out of the slope.
            public void Dormer(float x, float z, float y, float w, float h, float back, bool hip = false, Material skin = null, float win = 0)
            {
                skin = skin ?? C.W; float a = x - w / 2, b = x + w / 2, ww = win > 0 ? win : Mathf.Min(1.0f, w - 0.5f);
                if (!Near) { Wall(skin, 0, z, a, b, y - 0.5f, y + h); Wall(skin, 2, a, z, back, y - 0.5f, y + h); Wall(skin, 3, b, z, back, y - 0.5f, y + h); foreach (float c in new[] { a, b }) Box(C.T, c - 0.06f, c + 0.06f, y - 0.5f, y + h, z - 0.03f, z + 0.08f); }
                Window(0, z, x, y + 0.22f, ww, h - 0.42f, Trimmed.Plain);
                if (hip) Hip(a, b, z, back, y + h, w * 0.3f, 0.22f); else Gable(a, b, z, back, y + h, w * 0.42f, false, 0.2f, 0.2f, skin, true, false);
            }

            public void Chimney(float x, float z, float w, float d, float from, float top, string hex = "#8A4A3A", string set = "brick")
            {
                var m = Surf.Get(set, hex, set == "brick" ? 1.6f : 1);
                if (!Near)
                {
                    Box(m, x - w / 2, x + w / 2, from, top, z - d / 2, z + d / 2);
                    Box(m, x - w / 2 - 0.06f, x + w / 2 + 0.06f, top - 0.32f, top - 0.16f, z - d / 2 - 0.06f, z + d / 2 + 0.06f, true, true);
                    Box(Surf.Get("concrete", "#B4AA9A"), x - w / 2 - 0.09f, x + w / 2 + 0.09f, top, top + 0.09f, z - d / 2 - 0.09f, z + d / 2 + 0.09f, true, true);
                    return;
                }
                foreach (int e in new[] { -1, 1 }) Cyl(Pt("#A65C40", 0.15f), x + e * w * 0.2f, top + 0.09f, z, 0.13f, 0.4f, 10, 0.1f);
            }

            // ---------- Porches ----------

            public enum Posts { Square, Tapered, Turned, Round, Iron }

            /// One porch post, from the deck to the beam.
            public void Post(Posts kind, float x, float z, float y0, float y1)
            {
                switch (kind)
                {
                    case Posts.Tapered:
                        if (Near) return;
                        Box(C.B, x - 0.28f, x + 0.28f, 0, y0 + 0.85f, z - 0.28f, z + 0.28f); Box(Surf.Get("concrete", "#C6BEB0"), x - 0.33f, x + 0.33f, y0 + 0.85f, y0 + 0.93f, z - 0.33f, z + 0.33f, true, true);
                        Vector3 L(float s, float t, float r, float y) => new Vector3(x + s * r, y, z + t * r);
                        foreach (var (s, t, n) in new[] { (0, -1, Vector3.back), (0, 1, Vector3.forward), (-1, 0, Vector3.left), (1, 0, Vector3.right) })
                        {
                            const float r0 = 0.21f, r1 = 0.13f; float yb = y0 + 0.93f;
                            var p = s == 0 ? L(-1, t, r0, yb) : L(s, -1, r0, yb); var q = s == 0 ? L(1, t, r0, yb) : L(s, 1, r0, yb); var p1 = s == 0 ? L(-1, t, r1, y1) : L(s, -1, r1, y1); var q1 = s == 0 ? L(1, t, r1, y1) : L(s, 1, r1, y1);
                            Flat(C.T, p, p1, q1, q, n);
                        }
                        Box(C.T, x - 0.19f, x + 0.19f, y1 - 0.12f, y1, z - 0.19f, z + 0.19f, true, true);
                        return;
                    case Posts.Turned:
                        if (!Near) { Box(C.T, x - 0.07f, x + 0.07f, y0, y0 + 0.95f, z - 0.07f, z + 0.07f); Cyl(C.T, x, y0 + 0.95f, z, 0.055f, y1 - y0 - 1.3f, 8, 0.05f); Box(C.T, x - 0.07f, x + 0.07f, y1 - 0.4f, y1, z - 0.07f, z + 0.07f, true, true); return; }
                        foreach (float h in new[] { 0.98f, 1.12f, 1.55f }) Cyl(C.T, x, y0 + h, z, 0.075f, 0.06f, 8);
                        // Scrolled brackets either side.
                        foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float t0 = i * 22.5f * Mathf.Deg2Rad, t1 = (i + 1) * 22.5f * Mathf.Deg2Rad; Bar(C.T, new Vector3(x + e * (0.5f - 0.44f * Mathf.Cos(t0)), y1 - 0.5f + 0.44f * Mathf.Sin(t0), z), new Vector3(x + e * (0.5f - 0.44f * Mathf.Cos(t1)), y1 - 0.5f + 0.44f * Mathf.Sin(t1), z), 0.05f, 0.07f); }
                        return;
                    case Posts.Round:
                        if (Near) return;
                        Box(C.T, x - 0.2f, x + 0.2f, y0, y0 + 0.12f, z - 0.2f, z + 0.2f); Cyl(C.T, x, y0 + 0.12f, z, 0.155f, y1 - y0 - 0.3f, 16, 0.13f); Cyl(C.T, x, y1 - 0.26f, z, 0.16f, 0.08f, 16, 0.19f); Box(C.T, x - 0.2f, x + 0.2f, y1 - 0.18f, y1, z - 0.2f, z + 0.2f, true, true);
                        return;
                    case Posts.Iron:
                        if (Near) return;
                        foreach (int e in new[] { -1, 1 }) Box(Pt("#2B2C2E", 0.4f), x + e * 0.12f - 0.015f, x + e * 0.12f + 0.015f, y0, y1, z - 0.015f, z + 0.015f);
                        for (float h = y0 + 0.2f; h < y1 - 0.3f; h += 0.4f) Bar(Pt("#2B2C2E", 0.4f), new Vector3(x - 0.12f, h, z), new Vector3(x + 0.12f, h + 0.4f, z), 0.015f, 0.015f);
                        return;
                    default:
                        if (Near) return;
                        Box(C.T, x - 0.1f, x + 0.1f, y0, y1, z - 0.1f, z + 0.1f); Box(C.T, x - 0.14f, x + 0.14f, y0, y0 + 0.2f, z - 0.14f, z + 0.14f); Box(C.T, x - 0.15f, x + 0.15f, y1 - 0.16f, y1, z - 0.15f, z + 0.15f, true, true);
                        return;
                }
            }

            /// A railing between two points at the same height: rails all the time, balusters up close.
            public void Rail(float x0, float z0, float x1, float z1, float y, Material m = null, float high = 0.9f)
            {
                m = m ?? C.T; var a = new Vector3(x0, y, z0); var b = new Vector3(x1, y, z1); float len = (b - a).magnitude; if (len < 0.25f) return;
                if (!Near) { Bar(m, a + Vector3.up * high, b + Vector3.up * high, 0.09f, 0.06f); Bar(m, a + Vector3.up * 0.12f, b + Vector3.up * 0.12f, 0.05f, 0.05f); return; }
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.13f)); var turn = Quaternion.LookRotation(D(x1 - x0, 0, z1 - z0));
                for (int i = 1; i < n; i++) { if (C.Worn && (i * 7 + Seed) % 9 < 2) continue; var q = Vector3.Lerp(a, b, i / (float)n); K.Box(m, P(q.x, y + (0.12f + high) / 2, q.z), new Vector3(0.032f, high - 0.12f, 0.032f), turn, Vector2.one * 0.5f, false); }
            }

            /// Steps down from height y at the front edge z, `wide` across.
            public void Steps(float x, float y, float z, float wide, Material m, bool cheeks = false)
            {
                if (Near) return;
                int n = Mathf.Max(1, Mathf.RoundToInt(y / 0.17f));
                for (int i = 1; i < n; i++) Box(m, x - wide / 2, x + wide / 2, 0, y - i * y / n, z - i * 0.29f, z - (i - 1) * 0.29f);
                if (cheeks) foreach (int e in new[] { -1, 1 }) { float c = x + e * (wide / 2 + 0.13f); Box(C.B, c - 0.13f, c + 0.13f, 0, y + 0.02f, z - (n - 1) * 0.29f, z); Box(Surf.Get("concrete", "#C2B9AA"), c - 0.17f, c + 0.17f, y + 0.02f, y + 0.1f, z - (n - 1) * 0.29f - 0.04f, z, true, true); }
            }

            /// Deck, skirt, steps, posts, beam and rails, from x0 to x1 and `deep` out from the wall at z.
            public void Porch(float x0, float x1, float deep, float y, float beam, Posts kind, int bays, float door, float z = 0, bool rails = true)
            {
                float f = z - deep; var deck = Surf.Get("planks", C.Porch, 1);
                if (!Near)
                {
                    Box(deck, x0, x1, y - 0.07f, y, f - 0.05f, z, true, true);
                    Box(C.T, x0, x1, y - 0.24f, y - 0.07f, f, z, false);
                    // Lattice hides what's under the deck; the dark behind it is real.
                    Box(Pt("#26241F", 0.05f), x0 + 0.05f, x1 - 0.05f, 0, y - 0.24f, f + 0.06f, z, false);
                    foreach (float x in new[] { x0, x1 }) Box(C.T, x - 0.06f, x + 0.06f, 0, y - 0.07f, f - 0.02f, f + 0.12f);
                    Box(C.T, x0 - 0.02f, x1 + 0.02f, beam, beam + 0.24f, f + 0.02f, f + 0.22f, true, true);
                    foreach (float x in new[] { x0 + 0.1f, x1 - 0.1f }) Box(C.T, x - 0.1f, x + 0.1f, beam, beam + 0.24f, f + 0.02f, z, true, true);
                }
                else
                {
                    if (y > 0.35f)
                        for (float x = x0 + 0.1f; x < x1 - 0.1f; x += 0.17f)
                        {
                            if (Mathf.Abs(x - door) < 0.8f) continue;
                            float h = y - 0.26f; Bar(C.T, new Vector3(x, 0.02f, f + 0.03f), new Vector3(Mathf.Min(x + h, x1), Mathf.Min(h, x1 - x) + 0.02f, f + 0.03f), 0.02f, 0.03f); Bar(C.T, new Vector3(x, 0.02f, f + 0.045f), new Vector3(Mathf.Max(x - h, x0), Mathf.Min(h, x - x0) + 0.02f, f + 0.045f), 0.02f, 0.03f);
                        }
                }
                float step = (x1 - x0 - 0.36f) / bays, pz = f + 0.13f;
                for (int i = 0; i <= bays; i++)
                {
                    float x = x0 + 0.18f + i * step;
                    if (Mathf.Abs(x - door) < 0.6f && i > 0 && i < bays) x = door + (x >= door ? 0.75f : -0.75f);
                    Post(kind, x, pz, y, beam);
                    if (!rails || i == bays) continue;
                    float n = x0 + 0.18f + (i + 1) * step;
                    if (door > x && door < n) { if (door - 0.8f - x > 0.4f) { Rail(x, pz, door - 0.75f, pz, y); if (!Near) Box(C.T, door - 0.81f, door - 0.71f, y, y + 1.02f, pz - 0.05f, pz + 0.05f); } if (n - door - 0.8f > 0.4f) { Rail(door + 0.75f, pz, n, pz, y); if (!Near) Box(C.T, door + 0.71f, door + 0.81f, y, y + 1.02f, pz - 0.05f, pz + 0.05f); } }
                    else Rail(x, pz, n, pz, y);
                }
                if (rails) foreach (float x in new[] { x0 + 0.14f, x1 - 0.14f }) Rail(x, pz, x, z, y);
                Steps(door, y, f - 0.05f, 1.4f, C.BaseSet == "brick" ? C.B : Surf.Get("concrete", "#B9B1A4"), kind == Posts.Tapered);
            }

            // ---------- Garages, fences, yards ----------

            /// A sectional garage door with a row of small windows, in its frame.
            public void GarageDoor(float x, float z, float w, float h = 2.2f, string hex = null)
            {
                var m = Pt(hex ?? C.Trim, 0.35f); float a = x - w / 2, b = x + w / 2;
                if (!Near)
                {
                    Box(m, a, b, 0.03f, h, z - 0.03f, z);
                    foreach (int e in new[] { -1, 1 }) { float s = e < 0 ? a - 0.13f : b; Box(C.T, s, s + 0.13f, 0, h + 0.13f, z - 0.08f, z); }
                    Box(C.T, a - 0.2f, b + 0.2f, h, h + 0.16f, z - 0.1f, z, true, true);
                    int n0 = Mathf.RoundToInt(w / 0.62f);
                    for (int i = 0; i < n0; i++) { float px = a + (i + 0.5f) * w / n0; Box(Pt("#35434A", 0.85f), px - w / n0 * 0.36f, px + w / n0 * 0.36f, h * 0.78f, h * 0.94f, z - 0.045f, z - 0.03f); }
                    return;
                }
                var line = Pt("#3E3C39", 0.1f); int n = Mathf.RoundToInt(w / 0.62f);
                for (int r = 0; r < 4; r++)
                {
                    float y0 = 0.03f + r * (h - 0.03f) / 4, y1 = y0 + (h - 0.03f) / 4;
                    if (r > 0) Box(line, a, b, y0 - 0.008f, y0 + 0.008f, z - 0.033f, z - 0.03f);
                    if (r == 3) continue;
                    for (int i = 0; i < n; i++) { float px = a + (i + 0.5f) * w / n, s = w / n * 0.38f; Box(m, px - s, px + s, y0 + 0.09f, y1 - 0.09f, z - 0.05f, z - 0.03f, true, true); Box(line, px - s, px + s, y0 + 0.078f, y0 + 0.09f, z - 0.034f, z - 0.03f); }
                }
                Bit(Pt("#2A2C2E", 0.5f), x, 0.62f, z - 0.07f, 0.24f, 0.05f, 0.04f);
            }

            /// White pickets along a line, or a tall board fence round the back.
            public void Fence(float x0, float z0, float x1, float z1, bool tall)
            {
                var a = new Vector3(x0, 0, z0); var b = new Vector3(x1, 0, z1); float len = (b - a).magnitude; if (len < 0.3f) return; var turn = Quaternion.LookRotation(D(x1 - x0, 0, z1 - z0));
                if (tall)
                {
                    if (Near) return;
                    var wood = Surf.Get("boards", Pick(3) == 0 ? "#8A7258" : Pick(3) == 1 ? "#A58A68" : "#7C7468"); int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.4f));
                    K.Box(wood, P((x0 + x1) / 2, 0.95f, (z0 + z1) / 2), new Vector3(0.04f, 1.7f, len), turn, Vector2.one * 0.5f);
                    for (int i = 0; i <= n; i++) { var q = Vector3.Lerp(a, b, i / (float)n); K.Box(wood, P(q.x, 0.95f, q.z), new Vector3(0.11f, 1.9f, 0.11f), turn, Vector2.one * 0.5f); }
                    Bar(wood, a + Vector3.up * 1.83f, b + Vector3.up * 1.83f, 0.14f, 0.04f);
                    return;
                }
                int posts = Mathf.Max(1, Mathf.RoundToInt(len / 2));
                if (!Near)
                {
                    foreach (float y in new[] { 0.25f, 0.68f }) Bar(C.T, a + Vector3.up * y, b + Vector3.up * y, 0.035f, 0.07f);
                    for (int i = 0; i <= posts; i++) { var q = Vector3.Lerp(a, b, i / (float)posts); K.Box(C.T, P(q.x, 0.5f, q.z), new Vector3(0.09f, 1.0f, 0.09f), turn, Vector2.one * 0.5f); }
                    return;
                }
                int m = Mathf.Max(1, Mathf.RoundToInt(len / 0.14f)); var side = turn * Vector3.right * 0.03f;
                for (int i = 0; i < m; i++)
                {
                    var q = Vector3.Lerp(a, b, (i + 0.5f) / m); var at = P(q.x, 0.46f, q.z) + side;
                    K.Box(C.T, at, new Vector3(0.02f, 0.78f, 0.075f), turn, Vector2.one * 0.5f); K.Box(C.T, at + Vector3.up * 0.39f, new Vector3(0.019f, 0.053f, 0.053f), turn * Quaternion.Euler(45, 0, 0), Vector2.one * 0.5f);
                }
            }

            /// A bush, fern or patch of flowers from the plant pack.
            public void Plant(string name, float x, float z, float w, float h, float y = 0)
            {
                if (!Near || Holder == null) return;
                var at = P(x, y, z); int turn = Mathf.Abs((int)(at.x * 57 + at.z * 91)) % 360;
                Catalog.Spawn(Holder, new[] { name, "Bush_Common" }, at, turn, new Vector3(w, h, w), true, "Garden");
            }

            /// Dug earth with an edge of stones and things growing in it.
            public void Bed(float x0, float x1, float z0, float z1, bool flowers = true)
            {
                if (!Near)
                {
                    Box(Surf.Get("dirt", "#5A4330"), x0, x1, 0, 0.08f, z0, z1);
                    return;
                }
                var stone = Surf.Get("concrete", "#A79F92"); float w = x1 - x0;
                for (float x = x0; x < x1; x += 0.27f) Bit(stone, x + 0.12f, 0.06f, z0 - 0.05f, 0.23f, 0.13f, 0.12f, (Seed + (int)(x * 9)) % 9 - 4);
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.95f)); string[] kinds = { "Bush_Common_Flowers", "Bush_Common", "Fern_1", "Plant_7", "Flower_3_Group", "Flower_4_Group" };
                for (int i = 0; i < n; i++) { int s = Pick(6, i * 3); float h = s < 2 ? 0.85f : 0.55f; Plant(kinds[flowers ? s : s % 4], x0 + (i + 0.5f) * w / n, (z0 + z1) / 2, 0.95f, h, 0.05f); }
            }

            public void Path(float x0, float x1, float z0, float z1, string set = "slabs", string hex = "#B7AEA0")
            {
                if (Near) return;
                Box(Surf.Get(set, hex, set == "brick" ? 1.6f : 1), Mathf.Min(x0, x1), Mathf.Max(x0, x1), 0, 0.035f, Mathf.Min(z0, z1), Mathf.Max(z0, z1));
            }

            /// Downpipe from the gutter to the ground.
            public void Downpipe(float x, float z, float y)
            {
                if (!Near) return;
                var m = Pt(C.Trim, 0.45f); Bit(m, x, y / 2 + 0.1f, z, 0.08f, y - 0.2f, 0.07f); Bit(m, x, 0.1f, z - 0.14f, 0.08f, 0.07f, 0.32f);
                for (float h = 1; h < y; h += 1.8f) Bit(m, x, h, z, 0.12f, 0.03f, 0.09f);
            }

            /// The mailbox by the sidewalk.
            public void Mailbox(float x, float z, string hex)
            {
                if (!Near) return;
                var wood = Surf.Get("timber", "#E8E2D6"); var tin = Pt(hex, 0.5f);
                Bit(wood, x, 0.55f, z, 0.1f, 1.1f, 0.1f); Bit(wood, x, 1.0f, z - 0.08f, 0.09f, 0.08f, 0.5f);
                Bit(tin, x, 1.14f, z - 0.1f, 0.19f, 0.15f, 0.46f); Tube(tin, new Vector3(x, 1.215f, z - 0.33f), new Vector3(x, 1.215f, z + 0.13f), 0.095f, 12);
                Bit(Pt("#C8322E", 0.4f), x + 0.11f, 1.3f, z - 0.02f, 0.015f, 0.18f, 0.05f);
            }

            public void Rocker(float x, float y, float z, float yaw, string hex)
            {
                if (!Near) return;
                var p = At(x, y, z, yaw); var m = Pt(hex, 0.35f);
                foreach (int e in new[] { -1, 1 })
                {
                    for (int i = 0; i < 4; i++) { float a = -0.42f + i * 0.21f, b = a + 0.21f; p.Bar(m, new Vector3(e * 0.25f, 0.03f + a * a * 0.35f, a), new Vector3(e * 0.25f, 0.03f + b * b * 0.35f, b), 0.035f, 0.045f); }
                    p.Bit(m, e * 0.25f, 0.33f, -0.2f, 0.04f, 0.58f, 0.04f); p.Bit(m, e * 0.25f, 0.62f, -0.02f, 0.08f, 0.03f, 0.5f); p.Bar(m, new Vector3(e * 0.25f, 0.06f, 0.2f), new Vector3(e * 0.22f, 1.12f, 0.34f), 0.04f, 0.04f);
                }
                for (int i = 0; i < 5; i++) { p.Bit(m, 0, 0.4f, -0.18f + i * 0.09f, 0.48f, 0.02f, 0.075f); p.Bar(m, new Vector3(-0.17f + i * 0.085f, 0.42f, 0.23f), new Vector3(-0.17f + i * 0.085f, 1.06f, 0.33f), 0.05f, 0.016f); }
                p.Bar(m, new Vector3(-0.24f, 1.08f, 0.335f), new Vector3(0.24f, 1.08f, 0.335f), 0.03f, 0.09f);
            }

            /// A swing for two on chains under the porch roof.
            public void Swing(float x, float y, float z, float beam)
            {
                if (!Near) return;
                var m = Surf.Get("timber", "#A37A4E"); var chain = Pt("#5E6164", 0.6f);
                for (int i = 0; i < 4; i++) Bit(m, x, y + 0.45f, z - 0.2f + i * 0.12f, 1.35f, 0.025f, 0.1f);
                for (int i = 0; i < 4; i++) Bit(m, x, y + 0.58f + i * 0.12f, z + 0.24f + i * 0.02f, 1.35f, 0.09f, 0.025f);
                foreach (int e in new[] { -1, 1 }) { Bit(m, x + e * 0.66f, y + 0.68f, z, 0.06f, 0.04f, 0.5f); Bit(m, x + e * 0.66f, y + 0.55f, z - 0.2f, 0.05f, 0.25f, 0.05f); Tube(chain, new Vector3(x + e * 0.66f, y + 0.68f, z - 0.2f), new Vector3(x + e * 0.66f, beam, z), 0.012f, 4); Tube(chain, new Vector3(x + e * 0.66f, y + 0.9f, z + 0.28f), new Vector3(x + e * 0.66f, beam, z), 0.012f, 4); }
            }

            public void Pot(float x, float y, float z, float s = 1)
            {
                if (!Near) return;
                Cyl(Pt(Pick(2, (int)(x * 9)) == 0 ? "#A65C40" : "#5C6A70", 0.2f), x, y, z, 0.14f * s, 0.3f * s, 12, 0.19f * s); Plant(Pick(2, (int)(x * 5)) == 0 ? "Fern_1" : "Bush_Common_Flowers", x, z, 0.6f * s, 0.6f * s, y + 0.26f * s);
            }

            /// The working side of a house: meter, conditioner, bins, hose.
            public void Service(float x, float z, int side)
            {
                if (!Near) return;
                int e = side == 2 ? -1 : 1; var grey = Pt("#8D9298", 0.55f); var dark = Pt("#3A3E42", 0.4f);
                Bit(grey, x + e * 0.07f, 1.5f, z, 0.14f, 0.42f, 0.28f); Tube(grey, new Vector3(x + e * 0.06f, 1.7f, z), new Vector3(x + e * 0.06f, 3.2f, z), 0.025f, 6);
                Bit(Pt("#B9BCB6", 0.4f), x + e * 0.5f, 0.4f, z + 1.3f, 0.7f, 0.72f, 0.7f); for (int i = 0; i < 7; i++) Bit(dark, x + e * 0.5f, 0.14f + i * 0.09f, z + 1.3f, 0.72f, 0.02f, 0.72f); Cyl(dark, x + e * 0.5f, 0.76f, z + 1.3f, 0.28f, 0.03f, 14);
                foreach (var (dz, hex) in new[] { (2.4f, "#2E5B45"), (3.05f, "#2F4F78") })
                {
                    var bin = Pt(hex, 0.35f); Bit(bin, x + e * 0.42f, 0.52f, z + dz, 0.56f, 0.92f, 0.52f); Bit(bin, x + e * 0.42f, 1.01f, z + dz, 0.62f, 0.07f, 0.58f, 0, 0, e * -4); Tube(dark, new Vector3(x + e * 0.2f, 0.12f, z + dz - 0.3f), new Vector3(x + e * 0.2f, 0.12f, z + dz + 0.3f), 0.12f, 10);
                }
            }
        }
    }
}
