using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What New York is made of that no other city has: towers of any height with a room behind every window (the same walls
    /// Maple City's towers wear), walls at any angle, wooden tanks on the roofs and iron stairs down the fronts.
    public partial class Town
    {
        static TowerStyle[] nyLooks;
        /// 0 pale limestone, 1 blue glass, 2 bronze glass, 3 white brick with steel, 4 red brick, 5 tan brick, 6 clear glass, 7 pale concrete grid, 8 cream terracotta, 9 green glass, 10 black steel, 11 gray stone.
        static TowerStyle NyLook(int i)
        {
            nyLooks ??= new[] { Tailored(2, "#CFC6B2", "#A79F8C", "#B4C2C4", 3.7f), Tailored(4, "#4E6B7C", "#93A6B1", "#A9CDE4", 3.9f), Tailored(6, "#4A3A2C", "#6A5644", "#D9B48A", 3.8f), Tailored(2, "#D9D8D2", "#8E9499", "#B9C8CC", 3.6f), Tailored(0, "#8E4C3A", "#C9BFAC", "#C8D6DA", 3.4f), Tailored(1, "#B79A78", "#E2D9C6", "#C4D2D0", 3.4f), Tailored(4, "#7E97A6", "#C9D3DA", "#CFE6F2", 4), Tailored(7, "#CFCAC0", "#E2DED4", "#B4C4CC", 4.6f), Tailored(2, "#E6DCC4", "#B9AC90", "#BFD0CE", 3.6f), Tailored(5, "#3E554E", "#6F837B", "#A5D2C0", 3.9f), Tailored(6, "#22262A", "#3A3F44", "#8FA0AA", 3.8f), Tailored(2, "#A8A69E", "#8A887F", "#AEBEC4", 3.7f) }; return nyLooks[(i % nyLooks.Length + nyLooks.Length) % nyLooks.Length];
        }
        public static float NyFloor(int look) => NyLook(look).Cell.y;
        public static Material NyPlain(int look) => NyLook(look).Plain;
        public static Material NyStone(int look) => NyLook(look).Stone;

        /// One stretch of tower on a footprint in the world, from y0 up; gives back where it ends. blank: sides without windows (1 S, 2 N, 4 W, 8 E).
        public static float NyShaft(Kit k, int look, Rect r, float y0, int floors, int seed, int blank = 0) { var s = NyLook(look); Shaft(k, s, r, y0, floors, seed, blank); float top = y0 + floors * s.Cell.y; Belt(k, s.Stone, r, top - 0.02f, top + 0.35f, 0.22f); return top; }
        /// A flat roof with its wall and, if you like, its machines and its tank.
        public static void NyRoof(Kit k, int look, Rect r, float y, int seed, bool things) => RoofTop(k, NyLook(look), r, y, 1, seed, things);

        /// A whole tower. crown: 0 flat, 1 stepped back three times with a lantern, 2 stepped once, 3 a slanted top, 4 a copper pyramid.
        public static float NyTower(Kit k, int look, Rect r, float y0, int floors, int seed, int crown, List<(Rect r, float y)> roofs)
        {
            var s = NyLook(look); float small = Mathf.Min(r.width, r.height); void Flat(Rect q, float y, bool things) { RoofTop(k, s, q, y + 0.3f, 1, seed, things); roofs?.Add((q, y + 0.32f)); }
            if (crown == 1)
            {
                int a = Mathf.RoundToInt(floors * 0.46f), b = Mathf.RoundToInt(floors * 0.3f), c = Mathf.Max(2, floors - a - b); var r1 = Inset(r, small * 0.11f); var r2 = Inset(r, small * 0.22f); float y = NyShaft(k, look, r, y0, a, seed); Flat(r, y, false); y = NyShaft(k, look, r1, y, b, seed + 3); Flat(r1, y, false); y = NyShaft(k, look, r2, y, c, seed + 5); Flat(r2, y, false); var m = V(r2.center.x, y + 0.3f, r2.center.y); float w = Mathf.Min(r2.width, r2.height) * 0.52f; k.Block(s.Plain, m, V(w, 6, w)); var lit = Shapes.Glow(Shapes.Hex(seed % 3 == 0 ? "#BFE0FF" : "#FFD9A0")); k.Box(lit, m + Vector3.up * 3.6f, V(w + 0.05f, 3, w * 0.66f)); k.Box(lit, m + Vector3.up * 3.6f, V(w * 0.66f, 3, w + 0.05f)); Belt(k, s.Stone, new Rect(m.x - w / 2, m.z - w / 2, w, w), m.y + 6, m.y + 6.5f, 0.3f); k.Cyl(Sf("brushed", "#7FA08F"), m + Vector3.up * 6.5f, w * 0.55f, w * 0.8f, 8, false, 0.5f, 0.2f); k.Tube(Pt("#C9A45C", 0.6f), m + Vector3.up * (6.4f + w * 0.8f), m + Vector3.up * (18 + w * 0.8f), 0.16f, 6, false, 0.03f); return y;
            }
            if (crown == 2) { int a = Mathf.RoundToInt(floors * 0.62f); var r1 = Inset(r, small * 0.14f); float y = NyShaft(k, look, r, y0, a, seed); Flat(r, y, false); y = NyShaft(k, look, r1, y, floors - a, seed + 3); Flat(r1, y, true); return y; }
            float top = NyShaft(k, look, r, y0, floors, seed);
            if (crown == 3)
            {
                // One long slope to the south, all glass.
                float h = r.height * 0.9f; var g = Pt("#C9D6DC", 0.85f); Vector3 A(float x, float y, float z) => V(x, top + y, z); k.Face(g, A(r.xMin, 0.3f, r.yMin), A(r.xMin, h, r.yMax), A(r.xMax, h, r.yMax), A(r.xMax, 0.3f, r.yMin), Vector2.one * 0.3f); k.Face(s.Plain, A(r.xMax, 0, r.yMax), A(r.xMax, h, r.yMax), A(r.xMin, h, r.yMax), A(r.xMin, 0, r.yMax), Vector2.one * 0.3f); k.Tri(s.Plain, A(r.xMin, 0, r.yMax), A(r.xMin, h, r.yMax), A(r.xMin, 0, r.yMin), Vector2.zero, Vector2.up * h * 0.3f, Vector2.right * r.height * 0.3f); k.Tri(s.Plain, A(r.xMax, 0, r.yMin), A(r.xMax, h, r.yMax), A(r.xMax, 0, r.yMax), Vector2.zero, new Vector2(r.height, h) * 0.3f, Vector2.right * r.height * 0.3f); return top + h;
            }
            if (crown == 4) { Flat(r, top, false); var c = V(r.center.x, top + 0.3f, r.center.y); k.Hip(Sf("brushed", "#6E9A86"), c, r.width - 2.6f, r.height - 2.6f, small * 0.7f, 0, 0.2f); k.Tube(Pt("#C9A45C", 0.6f), c + Vector3.up * small * 0.68f, c + Vector3.up * (small * 0.68f + 9), 0.2f, 6, false, 0.03f); return top; }
            Flat(r, top, true); return top;
        }

        /// A wall between two spots in the world, windows all the way up. Seen from outside, a is on the left.
        public static void NyWall(Kit k, int look, Vector3 a, Vector3 b, float y0, int floors, int seed)
        {
            var s = NyLook(look); var d = b - a; d.y = 0; float wide = d.magnitude, tall = floors * s.Cell.y; int n = Mathf.Max(1, Mathf.FloorToInt((wide - 0.4f) / s.Cell.x)); float pier = (wide - n * s.Cell.x) / 2, u0 = (seed % 60 + 60) * s.Cell.x * Mathf.Max(1, s.Cell.z); d /= wide;
            void Part(Material m, float x0, float x1, float u) { if (x1 - x0 < 0.01f) return; Vector3 A(float x, float y) => new Vector3(a.x + d.x * x, y, a.z + d.z * x); k.Quad(m, A(x0, y0), A(x0, y0 + tall), A(x1, y0 + tall), A(x1, y0), new Vector2(u, 0) / 2, new Vector2(u, tall) / 2, new Vector2(u + x1 - x0, tall) / 2, new Vector2(u + x1 - x0, 0) / 2); }
            Part(s.Plain, 0, pier, 0); Part(s.Wall, pier, wide - pier, u0); Part(s.Plain, wide - pier, wide, 0);
        }

        /// The wooden water tank on its iron legs. at: the roof under it.
        public static void NyTank(Kit k, Vector3 at, float size = 1)
        {
            var dark = Pt("#3D4147", 0.4f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(dark, at + V(a * 0.95f, 0, b * 0.95f) * size, at + V(a * 0.86f, 2.6f, b * 0.86f) * size, 0.08f * size, 5, false); k.Tube(dark, at + V(-0.9f, 0.2f, -0.9f) * size, at + V(0.88f, 2.4f, -0.88f) * size, 0.04f, 4, false); k.Tube(dark, at + V(-0.9f, 0.2f, 0.9f) * size, at + V(-0.88f, 2.4f, -0.88f) * size, 0.04f, 4, false);
            k.Cyl(dark, at + Vector3.up * 2.6f * size, 1.55f * size, 0.12f, 14); k.Cyl(Sf("timber", "#7A5A3E", 0.5f), at + Vector3.up * (2.6f * size + 0.12f), 1.45f * size, 2.7f * size, 14, false); k.Cyl(Sf("shingle", "#4A4642"), at + Vector3.up * (5.3f * size + 0.12f), 1.62f * size, 1.05f * size, 14, false, 0.5f, 0.03f); foreach (var h in new[] { 3f, 3.9f, 4.9f }) k.Ring(dark, at + Vector3.up * h * size, 1.465f * size, 0.06f, 14);
        }

        /// The iron stair down the front of an old building: a landing at every floor, a flight between each two, and the ladder nobody lets down.
        static void NyEscape(Kit k, Side e, EuroLook s, float foot, int rows, int n, float pier)
        {
            var iron = Pt("#1E2023", 0.45f); int c = n / 2 - 1; float a = pier + Mathf.Max(0, c) * s.Cell.x + 0.2f, b = Mathf.Min(e.Wide - 0.2f, a + Mathf.Max(3.4f, s.Cell.x * 2 - 0.4f)); const float O = 1.15f;
            for (int r = 0; r < rows; r++)
            {
                float y = foot + r * s.Cell.y + 0.12f; e.Box(k, iron, a, b, y - 0.05f, y, O, 0); foreach (float h in new[] { 0.5f, 0.95f }) { k.Tube(iron, e.P(a, y + h, O), e.P(b, y + h, O), 0.022f, 4, false); foreach (float x in new[] { a, b }) k.Tube(iron, e.P(x, y + h, 0), e.P(x, y + h, O), 0.022f, 4, false); } for (float x = a; x <= b + 0.01f; x += (b - a) / 9) k.Tube(iron, e.P(x, y, O), e.P(x, y + 0.95f, O), 0.014f, 3, false); foreach (float x in new[] { a + 0.1f, b - 0.1f }) k.Tube(iron, e.P(x, y - 0.8f, 0), e.P(x, y - 0.05f, O - 0.1f), 0.03f, 4, false);
                if (r + 1 >= rows) continue; bool up = r % 2 == 0; float x0 = up ? a + 0.35f : b - 0.35f, x1 = up ? b - 0.7f : a + 0.7f, y1 = y + s.Cell.y; foreach (float o in new[] { 0.3f, 0.8f }) k.Tube(iron, e.P(x0, y, o), e.P(x1, y1, o), 0.03f, 4, false); k.Tube(iron, e.P(x0, y + 0.8f, 0.82f), e.P(x1, y1 + 0.8f, 0.82f), 0.018f, 4, false); for (int i = 1; i < 12; i++) { float t = i / 12f; k.Box(iron, e.P(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y, y1, t), 0.55f), V(0.2f, 0.03f, 0.5f), e.Turn, Vector2.one, true, true); }
            }
            { float y = foot + 0.12f; foreach (float o in new[] { 0f, 0.4f }) k.Tube(iron, e.P(b - 0.6f + o, y - 1.5f, O + 0.06f), e.P(b - 0.6f + o, y + 1.4f, O + 0.06f), 0.02f, 4, false); for (float t = -1.4f; t < 1.4f; t += 0.3f) k.Tube(iron, e.P(b - 0.6f, y + t, O + 0.06f), e.P(b - 0.2f, y + t, O + 0.06f), 0.014f, 3, false); }
        }

        /// A yellow cab, or any other car of the same build, for the curb.
        public static void NyCab(Kit k, Vector3 at, float yaw, string hex = "#F2B21E", bool cab = true)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var body = Pt(hex, 0.6f); var glass = Pt("#2E3C46", 0.92f); var black = Pt("#17191C", 0.3f); void Bx(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, A(x, y, z), V(sx, sy, sz), q, Vector2.one, true, true);
            Bx(body, 0, 0.62f, 0, 1.84f, 0.56f, 4.7f); Bx(body, 0, 0.94f, 1.6f, 1.7f, 0.12f, 1.3f); Bx(body, 0, 0.96f, -1.75f, 1.7f, 0.14f, 1); Vector3 G(float x, float y, float z) => A(x, y, z); float w = 0.82f, t = 0.66f;
            k.Quad(glass, G(w, 0.92f, 1.05f), G(t, 1.44f, 0.4f), G(-t, 1.44f, 0.4f), G(-w, 0.92f, 1.05f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glass, G(-w, 0.92f, -1.5f), G(-t, 1.44f, -0.95f), G(t, 1.44f, -0.95f), G(w, 0.92f, -1.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glass, G(-w, 0.92f, 1.05f), G(-t, 1.44f, 0.4f), G(-t, 1.44f, -0.95f), G(-w, 0.92f, -1.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glass, G(w, 0.92f, -1.5f), G(t, 1.44f, -0.95f), G(t, 1.44f, 0.4f), G(w, 0.92f, 1.05f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); Bx(body, 0, 1.46f, -0.27f, 1.36f, 0.06f, 1.4f);
            foreach (int e in new[] { -1, 1 }) { Bx(body, e * 0.76f, 1.18f, -0.2f, 0.06f, 0.54f, 0.1f); Bx(Pt("#F6F4E8", 0.9f), e * 0.62f, 0.7f, 2.34f, 0.36f, 0.16f, 0.06f); Bx(Pt("#B8242B", 0.8f), e * 0.68f, 0.76f, -2.34f, 0.3f, 0.2f, 0.06f); foreach (float z in new[] { 1.45f, -1.45f }) k.Tube(black, A(e * 0.72f, 0.33f, z), A(e * 0.95f, 0.33f, z), 0.33f, 12); foreach (float z in new[] { 1.45f, -1.45f }) k.Tube(Pt("#C9CED2", 0.8f), A(e * 0.94f, 0.33f, z), A(e * 0.965f, 0.33f, z), 0.19f, 10); Bx(body, e * 1.02f, 1, 0.72f, 0.16f, 0.12f, 0.1f); } Bx(black, 0, 0.42f, 2.33f, 1.6f, 0.18f, 0.08f); Bx(Pt("#B9BDC1", 0.7f), 0, 0.6f, 2.36f, 0.8f, 0.14f, 0.04f);
            if (!cab) return; Bx(Shapes.Glow(Shapes.Hex("#FFF3C8")), 0, 1.58f, -0.2f, 0.62f, 0.18f, 0.22f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) Bx(black, e * 0.925f, 0.8f, -0.9f + i * 0.24f, 0.012f, 0.07f, 0.12f);
        }
    }
}
