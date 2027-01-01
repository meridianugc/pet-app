using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The parts Palm Shores is built from: walls with real openings, sashes with rooms behind
    /// them, doors, porch rails, arches, fences, garden plants, boards, loungers and umbrellas.
    /// Everything is drawn from a Pen (its own x right, y up, z into the lot, street at -z). A null
    /// Pen draws nothing, so one function can lay down a house's shell and, later on, its details.
    public partial class Town
    {
        static Pen PenAt(Kit k, Vector3 p, float yaw = 0) => k == null ? null : new Pen(k, p.x, p.z, yaw, p.y);
        static Pen PenOn(Pen p, float x, float y, float z, float yaw = 0) => p == null ? null : new Pen(p.K, 0, 0) { At = p.P(x, y, z), Turn = p.Turn * Quaternion.Euler(0, yaw, 0) };

        /// A flat piece of wall facing the street, its pattern counted from the pen's corner.
        static void Sheet(Pen p, Material m, float x0, float x1, float y0, float y1, float z = 0)
        {
            if (p == null || x1 - x0 < 0.002f || y1 - y0 < 0.002f) return;
            p.K.Quad(m, p.P(x0, y0, z), p.P(x0, y1, z), p.P(x1, y1, z), p.P(x1, y0, z), new Vector2(x0, y0) / 2, new Vector2(x0, y1) / 2, new Vector2(x1, y1) / 2, new Vector2(x1, y0) / 2);
        }

        /// A box between two corners.
        static void Bit(Pen p, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true)
        {
            if (p == null || x1 - x0 < 0.001f || y1 - y0 < 0.001f || z1 - z0 < 0.001f) return;
            p.Box(m, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, x1 - x0, y1 - y0, z1 - z0, under);
        }

        /// A square post that gets thinner on the way up.
        static void Taper(Pen p, Material m, float x, float z, float y0, float y1, float w0, float w1)
        {
            if (p == null) return;
            float a = w0 / 2, b = w1 / 2, h = y1 - y0;
            for (int i = 0; i < 4; i++)
            {
                var q = PenOn(p, x, y0, z, i * 90);
                p.K.Quad(m, q.P(-a, 0, -a), q.P(-b, h, -b), q.P(b, h, -b), q.P(a, 0, -a), Vector2.zero, new Vector2(0, h / 2), new Vector2(w0 / 2, h / 2), new Vector2(w0 / 2, 0));
            }
        }

        // ---------- Walls, windows, doors ----------

        struct Hole
        {
            public float X0, X1, Y0, Y1; public int Kind;       // 0 window, 1 door, 2 garage door, 3 glass wall
            public Hole(float x, float wide, float y0, float y1, int kind = 0) { X0 = x - wide / 2; X1 = x + wide / 2; Y0 = y0; Y1 = y1; Kind = kind; }
        }

        class HouseLook { public Material Wall, Trim, Sash, Door, Shutter; public int Across = 1, Up = 2; }

        const float Reveal = 0.14f;

        /// One wall from (0, y0) to (wide, y1) with openings in it. `s` gets the wall and its trim, `f` what
        /// the openings look like from down the street, `n` the sashes, curtains and doors.
        static void Pierced(Pen s, Pen f, Pen n, HouseLook look, float wide, float y0, float y1, int seed, params Hole[] holes)
        {
            float at = 0;
            foreach (var h in holes)
            {
                Sheet(s, look.Wall, at, h.X0, y0, y1); Sheet(s, look.Wall, h.X0, h.X1, y0, h.Y0); Sheet(s, look.Wall, h.X0, h.X1, h.Y1, y1);
                at = h.X1;
                if (s != null)
                {
                    float a = h.X0, b = h.X1, c = h.Y0, d = h.Y1; var t = look.Trim; var o = Vector2.zero;
                    s.K.Quad(t, s.P(a, c, 0), s.P(a, d, 0), s.P(a, d, Reveal), s.P(a, c, Reveal), o, o, o, o);
                    s.K.Quad(t, s.P(b, c, Reveal), s.P(b, d, Reveal), s.P(b, d, 0), s.P(b, c, 0), o, o, o, o);
                    s.K.Quad(t, s.P(a, c, 0), s.P(a, c, Reveal), s.P(b, c, Reveal), s.P(b, c, 0), o, o, o, o);
                    s.K.Quad(t, s.P(a, d, Reveal), s.P(a, d, 0), s.P(b, d, 0), s.P(b, d, Reveal), o, o, o, o);
                    // Boards round it, a sill under it, a cap over it.
                    Bit(s, t, a - 0.11f, a, c, d + 0.02f, -0.03f, 0.01f); Bit(s, t, b, b + 0.11f, c, d + 0.02f, -0.03f, 0.01f);
                    Bit(s, t, a - 0.16f, b + 0.16f, d + 0.02f, d + 0.15f, -0.055f, 0.01f);
                    if (h.Kind == 0) Bit(s, t, a - 0.15f, b + 0.15f, c - 0.07f, c, -0.08f, 0.02f);
                }
                int r = Mathf.Abs(seed * 7 + Mathf.RoundToInt(h.X0 * 13 + h.Y0 * 5)) % 11;
                if (h.Kind == 2) { GarageDoor(s, look, h); continue; }
                Sheet(f, r % 3 == 0 ? LateRoom : FarPane, h.X0, h.X1, h.Y0, h.Y1, 0.1f);
                if (h.Kind == 1) Sheet(f, look.Door, h.X0, h.X1, h.Y0, h.Y0 + 0.9f, 0.09f);
                if (n == null) continue;
                if (h.Kind == 1) HouseDoor(n, look, h, r);
                else Sash(n, look, h, r);
            }
            Sheet(s, look.Wall, at, wide, y0, y1);
        }
        static Material FarPane => Pt("#52697A", 0.8f);

        /// A window you can see into: frame and bars, glass, curtains or a blind, the room behind.
        static void Sash(Pen n, HouseLook look, Hole h, int r)
        {
            var m = look.Sash; float a = h.X0, b = h.X1, c = h.Y0, d = h.Y1, w = b - a; const float t = 0.05f;
            Bit(n, m, a, a + t, c, d, 0.06f, 0.12f); Bit(n, m, b - t, b, c, d, 0.06f, 0.12f); Bit(n, m, a, b, d - t, d, 0.06f, 0.12f); Bit(n, m, a, b, c, c + t + 0.01f, 0.05f, 0.12f);
            int across = h.Kind == 3 ? Mathf.Max(2, Mathf.RoundToInt(w / 1.1f)) : look.Across * Mathf.Max(1, Mathf.RoundToInt(w / 1.1f)), up = h.Kind == 3 ? 1 : look.Up;
            for (int i = 1; i < across; i++) { float x = Mathf.Lerp(a, b, i / (float)across); Bit(n, m, x - 0.02f, x + 0.02f, c, d, 0.07f, 0.11f); }
            for (int i = 1; i < up; i++) { float y = Mathf.Lerp(c, d, i / (float)up); Bit(n, m, a, b, y - 0.018f, y + 0.018f, 0.07f, 0.11f); }
            Sheet(n, Pane, a, b, c, d, 0.09f);
            Sheet(n, r % 3 == 0 ? LateRoom : Shapes.Glow(Shapes.Hex("#2A2C30")), a - 0.4f, b + 0.4f, c - 0.3f, d + 0.3f, 1.2f);
            string[] cloth = { "#EFE8DA", "#CFE0E2", "#E7D3B4", "#F2EFE8" }; var cm = Sf("weave", cloth[r % 4]);
            if (r % 4 == 1)
                for (float y = Mathf.Lerp(c, d, 0.45f); y < d; y += 0.09f) n.K.Box(cm, n.P((a + b) / 2, y, 0.2f), V(w - 0.08f, 0.07f, 0.012f), n.Turn * Quaternion.Euler(24, 0, 0), Vector2.one * 0.5f);
            else if (r % 4 != 3)
                foreach (int e in new[] { -1, 1 }) for (int p = 0; p < 4; p++) { float x = e < 0 ? a + 0.05f + p * 0.08f : b - 0.05f - p * 0.08f; Bit(n, cm, x - 0.042f, x + 0.042f, c, d, 0.2f + p % 2 * 0.03f, 0.225f + p % 2 * 0.03f); }
            // Something on the ledge inside.
            if (r % 5 == 2) { n.Cyl(Sf("rooftile", "#B0603F", 3), (a + b) / 2, c, 0.24f, 0.06f, 0.12f, 10, 0.08f); Fern(PenOn(n, (a + b) / 2, c + 0.1f, 0.24f), 0.45f); }
        }

        static void HouseDoor(Pen n, HouseLook look, Hole h, int r)
        {
            float a = h.X0, b = h.X1, c = h.Y0, d = h.Y1, w = b - a; var m = look.Door; var dark = Pt("#23262A", 0.4f); var brass = Surf.Get("brushed", "#C09A5C");
            if (w > 1.6f)
            {
                // Sliding glass: two leaves and a track.
                for (int i = 0; i < 2; i++)
                {
                    float x0 = i == 0 ? a : a + w / 2 - 0.04f, x1 = i == 0 ? a + w / 2 + 0.04f : b, z = 0.05f + i * 0.05f;
                    Bit(n, look.Sash, x0, x0 + 0.07f, c, d, z, z + 0.04f); Bit(n, look.Sash, x1 - 0.07f, x1, c, d, z, z + 0.04f); Bit(n, look.Sash, x0, x1, c, c + 0.1f, z, z + 0.04f); Bit(n, look.Sash, x0, x1, d - 0.08f, d, z, z + 0.04f);
                    Sheet(n, Pane, x0, x1, c, d, z + 0.02f);
                }
                Sheet(n, r % 2 == 0 ? LateRoom : Shapes.Glow(Shapes.Hex("#2A2C30")), a - 0.5f, b + 0.5f, c - 0.2f, d + 0.3f, 1.6f);
                foreach (int e in new[] { -1, 1 }) for (int p = 0; p < 4; p++) { float x = e < 0 ? a + 0.06f + p * 0.09f : b - 0.06f - p * 0.09f; Bit(n, Sf("weave", "#EFE8DA"), x - 0.05f, x + 0.05f, c, d, 0.24f + p % 2 * 0.03f, 0.265f + p % 2 * 0.03f); }
                return;
            }
            Bit(n, m, a, b, c, d, 0.07f, 0.12f);
            float g0 = Mathf.Lerp(c, d, 0.56f), g1 = d - 0.16f;
            // Panes at eye height, two panels under them.
            for (int i = 0; i < 3; i++) { float x0 = a + 0.13f + i * (w - 0.26f) / 3, x1 = x0 + (w - 0.26f) / 3 - 0.03f; Bit(n, Pt("#6F8894", 0.85f), x0, x1, g0, g1, 0.064f, 0.075f); }
            foreach (int e in new[] { 0, 1 }) { float x0 = a + 0.13f + e * (w - 0.2f) / 2, x1 = x0 + (w - 0.32f) / 2; Bit(n, look.Trim, x0, x1, c + 0.18f, g0 - 0.12f, 0.062f, 0.075f); Bit(n, m, x0 + 0.035f, x1 - 0.035f, c + 0.215f, g0 - 0.155f, 0.056f, 0.075f); }
            n.Tube(brass, V(b - 0.09f, c + 1.0f, 0.07f), V(b - 0.09f, c + 1.0f, 0.0f), 0.014f); n.Ball(brass, b - 0.09f, c + 0.98f, 0.0f, 0.032f); Bit(n, brass, a + w / 2 - 0.13f, a + w / 2 + 0.13f, c + 1.06f, c + 1.1f, 0.05f, 0.075f);
            // Mat, a lamp beside it, the house number.
            Bit(n, Sf("weave", r % 2 == 0 ? "#7A6A50" : "#40566A"), a + 0.05f, b - 0.05f, c + 0.002f, c + 0.022f, -0.7f, -0.1f);
            Bit(n, dark, b + 0.24f, b + 0.4f, c + 1.72f, c + 1.98f, -0.13f, -0.03f); Bit(n, Shapes.Glow(Shapes.Hex("#FFE2B0")), b + 0.255f, b + 0.385f, c + 1.75f, c + 1.94f, -0.137f, -0.12f);
            for (int i = 0; i < 3; i++) Bit(n, dark, a - 0.42f + i * 0.09f, a - 0.36f + i * 0.09f, c + 1.6f, c + 1.72f, -0.045f, -0.03f);
        }

        static void GarageDoor(Pen s, HouseLook look, Hole h)
        {
            if (s == null) return;
            int rows = 4, cols = Mathf.Max(2, Mathf.RoundToInt((h.X1 - h.X0) / 0.75f)); var m = Pt("#EDEBE4", 0.35f); var line = Pt("#B9B6AE", 0.3f);
            Bit(s, m, h.X0, h.X1, h.Y0, h.Y1, 0.1f, 0.14f);
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    float x0 = Mathf.Lerp(h.X0, h.X1, j / (float)cols) + 0.07f, x1 = Mathf.Lerp(h.X0, h.X1, (j + 1) / (float)cols) - 0.07f, y0 = Mathf.Lerp(h.Y0, h.Y1, i / (float)rows) + 0.07f, y1 = Mathf.Lerp(h.Y0, h.Y1, (i + 1) / (float)rows) - 0.07f;
                    Sheet(s, i == rows - 1 ? Pt("#5E7482", 0.8f) : line, x0, x1, y0, y1, 0.094f);
                }
        }

        /// The four walls of a box: 0 front, 1 left, 2 back, 3 right, each a pen at its lower left corner
        /// as you'd see it from outside.
        static Pen WallPen(Pen p, int i, float x0, float x1, float z0, float z1, float y = 0)
            => i == 0 ? PenOn(p, x0, y, z0) : i == 1 ? PenOn(p, x0, y, z1, 90) : i == 2 ? PenOn(p, x1, y, z1, 180) : PenOn(p, x1, y, z0, 270);

        /// A wall with round arches standing open in it.
        static void Arches(Pen p, Material m, Material inside, float x0, float x1, float y0, float y1, float thick, float wide, float spring, params float[] mids)
        {
            if (p == null) return;
            const int N = 10; float at = x0, r = wide / 2;
            foreach (float c in mids)
            {
                Bit(p, m, at, c - r, y0, y1, 0, thick); at = c + r;
                for (int i = 0; i < N; i++)
                {
                    float a = Mathf.PI * (1 - i / (float)N), b = Mathf.PI * (1 - (i + 1) / (float)N);
                    float xa = c + Mathf.Cos(a) * r, xb = c + Mathf.Cos(b) * r, ya = spring + Mathf.Sin(a) * r, yb = spring + Mathf.Sin(b) * r;
                    Vector2 U(float x, float y) => new Vector2(x, y) / 2;
                    p.K.Quad(m, p.P(xa, ya, 0), p.P(xa, y1, 0), p.P(xb, y1, 0), p.P(xb, yb, 0), U(xa, ya), U(xa, y1), U(xb, y1), U(xb, yb));
                    p.K.Quad(m, p.P(xb, yb, thick), p.P(xb, y1, thick), p.P(xa, y1, thick), p.P(xa, ya, thick), U(-xb, yb), U(-xb, y1), U(-xa, y1), U(-xa, ya));
                    p.K.Quad(inside, p.P(xa, ya, thick), p.P(xa, ya, 0), p.P(xb, yb, 0), p.P(xb, yb, thick), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                }
            }
            Bit(p, m, at, x1, y0, y1, 0, thick);
            Sheet(p, m, x0, x1, y1, y1 + 0.001f);
        }

        /// A rail between two points along x: posts and top rail in the shell, balusters up close.
        static void PorchRail(Pen s, Pen n, Material m, float x0, float x1, float y, float z, float high = 0.9f, bool ends = true)
        {
            Bit(s, m, x0, x1, y + high - 0.06f, y + high, z - 0.05f, z + 0.05f); Bit(s, m, x0, x1, y + 0.1f, y + 0.15f, z - 0.025f, z + 0.025f);
            if (ends) foreach (float x in new[] { x0, x1 }) Bit(s, m, x - 0.05f, x + 0.05f, y, y + high + 0.08f, z - 0.05f, z + 0.05f);
            if (n == null) return;
            int c = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 0.14f));
            for (int i = 1; i < c; i++) { float x = Mathf.Lerp(x0, x1, i / (float)c); Bit(n, m, x - 0.016f, x + 0.016f, y + 0.15f, y + high - 0.06f, z - 0.016f, z + 0.016f, false); }
        }

        static void Steps(Pen p, Material m, float x0, float x1, float high, float z, int count = 3)
        {
            for (int i = 0; i < count; i++) Bit(p, m, x0, x1, 0, high * (count - i) / (count + 1), z - (i + 1) * 0.3f, z - i * 0.3f, false);
        }

        static void Ridge(Pen p, Material roof, Material wall, float x, float y, float z, float len, float depth, float rise, float yaw, float over)
        {
            if (p == null) return;
            p.K.Gable(roof, wall, p.P(x, y, z), len, depth, rise, p.Turn.eulerAngles.y + yaw, over);
        }

        /// The underside of a ball: a dome hanging down from c.
        static void Under(Kit k, Material m, Vector3 c, float r, float down, int sides = 8, int rings = 2)
        {
            for (int j = 0; j < rings; j++)
            {
                float p0 = j * Mathf.PI / 2 / rings, p1 = (j + 1) * Mathf.PI / 2 / rings, r0 = Mathf.Cos(p0) * r, r1 = Mathf.Cos(p1) * r; var y0 = Vector3.down * Mathf.Sin(p0) * down; var y1 = Vector3.down * Mathf.Sin(p1) * down;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides; var d0 = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var d1 = V(Mathf.Cos(b), 0, Mathf.Sin(b));
                    k.Quad(m, c + d1 * r0 + y0, c + d1 * r1 + y1, c + d0 * r1 + y1, c + d0 * r0 + y0, new Vector2(i + 1, j) / 2, new Vector2(i + 1, j + 1) / 2, new Vector2(i, j + 1) / 2, new Vector2(i, j) / 2);
                }
            }
        }

        // ---------- Garden ----------

        static Material LeafMat(string hex) => HouseMat.For("Leaf#" + hex);

        static void Orb(Kit k, Material m, Vector3 c, float r, int sides) { k.Dome(m, c, r, r, sides, 3); k.Dome(m, c, r, -r, sides, 3); }

        static void Agave(Pen p, float x, float z, float size, int seed, float y = 0)
        {
            if (p == null) return;
            var m = Pt(seed % 2 == 0 ? "#7FA08C" : "#6E9A6A", 0.3f); var c = p.P(x, y + 0.02f, z);
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + ring * 0.5f + seed) * Mathf.PI / 4; float lean = 0.95f - ring * 0.32f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-d.z, 0, d.x) * size * 0.1f;
                    var mid = c + d * size * 0.42f * lean + Vector3.up * size * (0.28f + ring * 0.13f); var tip = c + d * size * 0.85f * lean + Vector3.up * size * (0.5f + ring * 0.26f);
                    foreach (int e in new[] { 1, -1 }) { p.K.Quad(m, c - s * 0.7f * e, mid - s * e, mid + s * e, c + s * 0.7f * e, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); p.K.Tri(m, mid - s * e, tip, mid + s * e, Vector2.zero, Vector2.zero, Vector2.zero); }
                }
        }

        /// A round shrub, with or without flowers.
        static void Shrub(Pen p, float x, float z, float r, string leaf, string flower, int seed, float y = 0)
        {
            if (p == null) return;
            var m = LeafMat(leaf);
            for (int i = 0; i < 4; i++) { float a = i * 1.7f + seed; float q = i == 0 ? 0 : r * 0.45f; p.K.Dome(m, p.P(x + Mathf.Cos(a) * q, y + 0.02f, z + Mathf.Sin(a) * q), r * (i == 0 ? 0.85f : 0.62f), r * (i == 0 ? 1.15f : 0.8f), 9, 4); }
            if (flower == null) return;
            var fm = Pt(flower, 0.15f);
            for (int i = 0; i < 16; i++) { float a = i * 2.4f + seed, h = 0.25f + (i * 5 % 9) / 11f; float q = r * 1.02f * Mathf.Sqrt(Mathf.Max(0.05f, 1 - h * h * 0.8f)); (tiny ?? p.K).Dome(fm, p.P(x + Mathf.Cos(a) * q * 0.9f, y + h * r * 1.05f, z + Mathf.Sin(a) * q * 0.9f), r * 0.11f, r * 0.1f, 5, 2); }
        }

        /// Bougainvillea climbing a wall that faces the street.
        static void Climber(Pen p, float x, float z, float high, string hex, int seed)
        {
            if (p == null) return;
            float R(int i) { float v = Mathf.Sin(i * 12.9898f + seed * 7.13f) * 43758.547f; return v - Mathf.Floor(v); }
            var leaves = new[] { Pt("#4A7A38", 0.2f), Pt("#5E8F42", 0.2f) }; var c0 = Shapes.Hex(hex); var blooms = new[] { Pt(hex, 0.15f), Pt("#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(c0, Color.white, 0.22f)), 0.15f), Pt("#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(c0, Color.black, 0.18f)), 0.15f) };
            foreach (float d in new[] { 0f, 0.09f }) p.Tube(Pt("#6B5138", 0.1f), V(x + d, 0, z), V(x + 0.15f - d, high * 0.8f, z), 0.028f, 5);
            // Masses of leaves and paper flowers, thickest under the eave, hanging down at the edges.
            for (int i = 0; i < 420; i++)
            {
                float t = Mathf.Sqrt(R(i)), wide = 0.18f + 1.25f * t * t, u = R(i + 500) * 2 - 1, y = 0.35f + t * (high - 0.35f) - u * u * 0.55f * t, bulge = 0.05f + 0.22f * t * (1 - u * u) * R(i + 900);
                var c = p.P(x + u * wide, y, z - bulge); float size = 0.075f + 0.05f * R(i + 77);
                var q = p.Turn * Quaternion.Euler(R(i + 11) * 110 - 75, R(i + 22) * 140 - 70, R(i + 33) * 360); Vector3 a = q * V(size, 0, 0), b = q * V(0, size * 0.72f, 0);
                var m = i % 3 == 0 ? leaves[i / 3 % 2] : blooms[i % 7 % 3]; var o = Vector2.zero;
                p.K.Quad(m, c - a, c + b, c + a, c - b, o, o, o, o); p.K.Quad(m, c - b, c + a, c + b, c - a, o, o, o, o);
            }
        }

        /// The front edge of a yard, with gaps for the path and the drive. style: 0 pickets, 1 hedge, 2 low wall, 3 none.
        static void FrontFence(Pen s, Pen n, int style, float x0, float x1, float z, int seed)
        {
            if (x1 - x0 < 0.4f) return;
            if (style == 0)
            {
                var w = Pt("#F5F3EC", 0.3f);
                Bit(s, w, x0, x1, 0.28f, 0.36f, z, z + 0.04f); Bit(s, w, x0, x1, 0.72f, 0.8f, z, z + 0.04f);
                int c = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 0.17f));
                if (n != null) for (int i = 0; i <= c; i++) { float x = Mathf.Lerp(x0 + 0.05f, x1 - 0.05f, i / (float)c); Bit(n, w, x - 0.045f, x + 0.045f, 0.08f, 0.92f, z - 0.025f, z); n.K.Tri(w, n.P(x - 0.045f, 0.92f, z - 0.02f), n.P(x, 1.0f, z - 0.02f), n.P(x + 0.045f, 0.92f, z - 0.02f), Vector2.zero, Vector2.zero, Vector2.zero); }
                foreach (float x in new[] { x0, x1 }) { Bit(s, w, x - 0.06f, x + 0.06f, 0, 1.08f, z - 0.05f, z + 0.07f); Bit(s, w, x - 0.085f, x + 0.085f, 1.08f, 1.13f, z - 0.075f, z + 0.095f); }
            }
            else if (style == 1)
            {
                var m = LeafMat(seed % 2 == 0 ? "4C7D3A" : "5B8B45");
                Bit(s, m, x0, x1, 0, 0.85f, z - 0.05f, z + 0.5f, false);
                if (n != null) for (float x = x0 + 0.3f; x < x1; x += 0.55f) n.K.Dome(m, n.P(x, 0.8f, z + 0.22f), 0.33f, 0.2f, 7, 2);
            }
            else if (style == 2)
            {
                var w = Sf("stucco", "#F1E8D8"); Bit(s, w, x0, x1, 0, 0.62f, z, z + 0.22f, false); Bit(s, Sf("rooftile", "#B8633F", 2), x0 - 0.03f, x1 + 0.03f, 0.62f, 0.68f, z - 0.05f, z + 0.27f);
                foreach (float x in new[] { x0 + 0.16f, x1 - 0.16f }) { Bit(s, w, x - 0.2f, x + 0.2f, 0, 0.95f, z - 0.06f, z + 0.32f, false); Bit(s, Sf("rooftile", "#B8633F", 2), x - 0.25f, x + 0.25f, 0.95f, 1.02f, z - 0.11f, z + 0.37f); }
            }
        }

        static void Mailbox(Pen n, float x, float z, string hex)
        {
            if (n == null) return;
            Bit(n, Pt("#F2F0EA", 0.3f), x - 0.045f, x + 0.045f, 0, 1.05f, z - 0.045f, z + 0.045f); Bit(n, Pt(hex, 0.5f), x - 0.1f, x + 0.1f, 1.05f, 1.2f, z - 0.24f, z + 0.24f);
            n.K.Tube(Pt(hex, 0.5f), n.P(x, 1.2f, z - 0.24f), n.P(x, 1.2f, z + 0.24f), 0.1f, 12); Bit(n, Pt("#C8322E", 0.4f), x + 0.1f, x + 0.115f, 1.12f, 1.34f, z + 0.05f, z + 0.09f);
        }

        // ---------- Beach things ----------

        static readonly string[] BoardPaints = { "#F26B5E", "#FFD166", "#38B6A8", "#4F86C6", "#F2A0B5", "#F4EFE4", "#F08A3C", "#7CC6E8" };

        /// A surfboard: pointed nose, round tail, a stripe down the middle and three fins.
        static void Surfboard(Pen p, Vector3 foot, Quaternion turn, float len, int seed)
        {
            if (p == null) return;
            var deck = Pt(BoardPaints[Mathf.Abs(seed) % 8], 0.62f); var stripe = Pt(BoardPaints[Mathf.Abs(seed * 3 + 5) % 8], 0.62f); var t = p.Turn * turn; var o = p.P(foot.x, foot.y, foot.z);
            const int N = 9; Vector3 At(float x, float u, float z) => o + t * V(x, u * len, z);
            float Half(float u) => 0.27f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(0.06f + u * 0.94f) * Mathf.PI)), 0.55f) * (u > 0.65f ? 1 - (u - 0.65f) * 0.6f : 1);
            float Bow(float u) => -(u > 0.7f ? (u - 0.7f) * (u - 0.7f) * 1.6f : 0);
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N, b = (i + 1) / (float)N, ha = Half(a), hb = Half(b), za = Bow(a), zb = Bow(b); var u = Vector2.zero;
                p.K.Quad(deck, At(-ha, a, za), At(-hb, b, zb), At(hb, b, zb), At(ha, a, za), u, u, u, u);
                p.K.Quad(stripe, At(-0.035f, a, za - 0.004f), At(-0.035f, b, zb - 0.004f), At(0.035f, b, zb - 0.004f), At(0.035f, a, za - 0.004f), u, u, u, u);
                p.K.Quad(deck, At(ha, a, za + 0.05f), At(hb, b, zb + 0.05f), At(-hb, b, zb + 0.05f), At(-ha, a, za + 0.05f), u, u, u, u);
                p.K.Quad(stripe, At(-ha, a, za + 0.05f), At(-hb, b, zb + 0.05f), At(-hb, b, zb), At(-ha, a, za), u, u, u, u); p.K.Quad(stripe, At(ha, a, za), At(hb, b, zb), At(hb, b, zb + 0.05f), At(ha, a, za + 0.05f), u, u, u, u);
            }
            foreach (float x in new[] { -0.12f, 0, 0.12f }) p.K.Box(Pt("#2B2E33", 0.5f), At(x, 0.09f, 0.11f), V(0.012f, 0.16f, 0.13f), t, Vector2.one);
        }

        /// A beach or cafe umbrella: striped cloth on ribs, a hanging edge and a pole.
        static void Parasol(Pen p, float x, float z, float high, float r, string a, string b, float y = 0, int gores = 8)
        {
            if (p == null) return;
            var ma = Sf("weave", a); var mb = Sf("weave", b); var pole = Pt("#E9E6DE", 0.5f); var top = p.P(x, y + high + r * 0.32f, z); var c = p.P(x, y + high, z);
            p.K.Tube(pole, p.P(x, y, z), top + Vector3.up * 0.08f, 0.028f, 7); p.K.Dome(pole, top + Vector3.up * 0.05f, 0.045f, 0.06f, 6, 2);
            int n = gores * 2;
            for (int i = 0; i < n; i++)
            {
                var m = i / 2 % 2 == 0 ? ma : mb; float t0 = i * Mathf.PI * 2 / n, t1 = (i + 1) * Mathf.PI * 2 / n;
                var d0 = V(Mathf.Cos(t0), 0, Mathf.Sin(t0)); var d1 = V(Mathf.Cos(t1), 0, Mathf.Sin(t1));
                Vector3 m0 = c + d0 * r * 0.55f + Vector3.up * r * 0.2f, m1 = c + d1 * r * 0.55f + Vector3.up * r * 0.2f, e0 = c + d0 * r, e1 = c + d1 * r, h = Vector3.down * 0.14f;
                Vector2 ua = new Vector2(0, r / 2), ub = new Vector2(0.2f, r / 4), uc = new Vector2(-0.2f, r / 4), ud = new Vector2(0.4f, 0), ue = new Vector2(-0.4f, 0);
                p.K.Tri(m, top, m1, m0, ua, ub, uc); p.K.Tri(m, top, m0, m1, ua, uc, ub);
                p.K.Quad(m, e0, m0, m1, e1, ue, uc, ub, ud); p.K.Quad(m, e1, m1, m0, e0, ud, ub, uc, ue);
                p.K.Quad(m, e1 + h, e1, e0, e0 + h, ud, ub, uc, ue); p.K.Quad(m, e0 + h, e0, e1, e1 + h, ue, uc, ub, ud);
            }
        }

        /// A slatted lounger with a pad, head up or flat.
        static void Lounger(Pen p, float x, float z, float yaw, string pad, bool flat = false, float y = 0)
        {
            if (p == null) return;
            var q = PenOn(p, x, y, z, yaw); var w = Sf("timber", "#B98A58"); var c = Sf("weave", pad);
            foreach (int e in new[] { -1, 1 }) { Bit(q, w, e * 0.31f - 0.03f, e * 0.31f + 0.03f, 0.24f, 0.32f, -0.95f, 0.95f); foreach (float f in new[] { -0.8f, 0.75f }) Bit(q, w, e * 0.31f - 0.03f, e * 0.31f + 0.03f, 0, 0.24f, f - 0.03f, f + 0.03f); }
            Bit(q, c, -0.29f, 0.29f, 0.32f, 0.4f, -0.93f, flat ? 0.93f : 0.35f);
            if (!flat) { q.K.Box(c, q.P(0, 0.62f, 0.56f), V(0.58f, 0.08f, 0.76f), q.Turn * Quaternion.Euler(-48, 0, 0), Vector2.one * 0.5f, true, true); q.K.Box(w, q.P(0, 0.57f, 0.6f), V(0.62f, 0.03f, 0.76f), q.Turn * Quaternion.Euler(-48, 0, 0), Vector2.one * 0.5f, true, true); }
            q.K.Box(Sf("weave", "#F6F2E8"), flat ? q.P(0, 0.44f, 0.72f) : q.P(0, 0.82f, 0.68f), V(0.42f, 0.09f, 0.2f), q.Turn * Quaternion.Euler(flat ? 0 : -48, 0, 0), Vector2.one * 0.5f, true, true);
        }

        /// A string of warm bulbs hanging between two points.
        static void BulbString(Kit k, Vector3 a, Vector3 b, float sag, float every = 0.7f)
        {
            if (k == null) return;
            var wire = Pt("#1E2022", 0.3f); var lit = Shapes.Glow(Shapes.Hex("#FFDF9E")); int n = Mathf.Max(3, Mathf.RoundToInt((b - a).magnitude / every));
            Vector3 P(int i) { float t = i / (float)n; return Vector3.Lerp(a, b, t) + Vector3.down * sag * 4 * t * (1 - t); }
            for (int i = 0; i < n; i++) { k.Tube(wire, P(i), P(i + 1), 0.009f, 3, false); if (i > 0) { k.Cyl(wire, P(i) + Vector3.down * 0.07f, 0.018f, 0.07f, 5, false); Under(k, lit, P(i) + Vector3.down * 0.07f, 0.042f, 0.07f, 6); k.Dome(lit, P(i) + Vector3.down * 0.07f, 0.042f, 0.02f, 6, 1); } }
        }

        /// A light that burns after dark, drawn into a kit whose renderers go on Town.LampGlows.
        void LitAfterDark(Kit lit, Transform parent, string name)
        {
            foreach (var r in lit.Build(parent, name, false, true).GetComponentsInChildren<Renderer>()) { r.receiveShadows = false; r.enabled = false; LampGlows.Add(r); }
        }

        /// A globe lamp on a turned post, with its glow and its pool of light for the night.
        void GlobeLamp(Kit k, Vector3 at, float high = 3.9f)
        {
            k.Beside(t => PocketPet.Pole.Stand(t, "globe" + high, at, Quaternion.identity, high + 0.3f, Vector3.zero, LampGlows, (post, bulb, glare) =>
            {
                var iron = Pt("#2F4A52", 0.5f);
                post.Cyl(iron, Vector3.zero, 0.17f, 0.18f, 10); post.Cyl(iron, V(0, 0.18f, 0), 0.11f, 0.4f, 10, true, 0.5f, 0.07f); post.Cyl(iron, V(0, 0.58f, 0), 0.055f, high - 0.7f, 8, true, 0.5f, 0.042f);
                post.Cyl(iron, V(0, high - 0.14f, 0), 0.06f, 0.06f, 8, true, 0.5f, 0.13f);
                var c = V(0, high + 0.14f, 0); var day = Pt("#F3EFE2", 0.7f); post.Dome(day, c, 0.21f, 0.21f, 12, 4); Under(post, day, c, 0.21f, 0.2f, 12, 3); post.Cyl(iron, c + Vector3.up * 0.19f, 0.05f, 0.08f, 6, true, 0.5f, 0.01f);
                var glow = Shapes.Glow(Shapes.Hex("#FFE3AC")); bulb.Dome(glow, c, 0.215f, 0.215f, 12, 4); Under(bulb, glow, c, 0.215f, 0.205f, 12, 3);
                glare.Quad(LampPool, V(-4, 0.07f, -4), V(-4, 0.07f, 4), V(4, 0.07f, 4), V(4, 0.07f, -4), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }));
        }
    }
}
