using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Getty Center on its hilltop over the 405: a short drive off Mulholland, the white and travertine pavilions round their courtyard, the
    /// round garden with its maze, the tram down the hill, a gallery you can walk through. Runs after every other road, so those keep their places.
    public static partial class West
    {
        public static Road GettyDrive; public static readonly Rect Getty = Rect.MinMaxRect(-1384, 742, -1262, 852); public const float GettyY = TownY + 48.9f;
        /// The house that hung where the drive now turns off; its number stays empty, so all the others keep theirs.
        const int GettyGate = 22;

        static void PlanGetty()
        {
            GettyDrive = Lay("Getty Center Dr", 4.5f, 1.5f, 2, true, new Vector3(-1399, GettyY, 841), new Vector3(-1391, GettyY, 837), new Vector3(-1382, GettyY, 832.5f), new Vector3(-1370, GettyY, 829), new Vector3(-1356, GettyY, 828)); GettyDrive.Onto = new[] { Mulholland };
            Hill(GettyDrive, 1e4f, -1e4f, 0, 40); GettyDrive.Bank = 60; Shelves.Add(new Shelf { R = Getty, Y = GettyY, Place = "Getty Center", N = Shelves.Count });
        }
        static bool LowRim(Shelf s) => s.View || s.Place == "Getty Center" || s.Place == "Griffith Observatory";
    }

    /// Its buildings. Zero is the corner of the level ground nearest the Valley and the sea; x runs to the city, z to the 405.
    public static class Hilltop
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material white, groove, stone, pale, glass, steel, floor, leaf; static List<Rect> stop; static System.Action<Vector2, float> round;
        public const float GardenX = 26, GardenZ = 52; public static System.Action<Kit, Material, Vector3, float, float, int> Statue;

        static void Solid(float x0, float x1, float z0, float z1) => stop.Add(Rect.MinMaxRect(x0, z0, x1, z1));

        /// A wall of enamel squares between two corners: thin dark joints over white, or blocks of split travertine below.
        static void Joints(Kit k, float x0, float x1, float z0, float z1, float y0, float y1)
        {
            const float Out = 0.012f, Wide = 0.035f; float w = x1 - x0, d = z1 - z0, h = y1 - y0; var c = V((x0 + x1) / 2, 0, (z0 + z1) / 2);
            for (float y = y0 + 1.5f; y < y1 - 0.4f; y += 1.5f) k.Box(groove, c + Vector3.up * y, V(w + Out * 2, Wide, d + Out * 2), 0, 0.5f, false);
            int n = Mathf.RoundToInt(w / 1.5f); for (int i = 1; i < n; i++) k.Box(groove, V(x0 + w * i / n, y0 + h / 2, c.z), V(Wide, h, d + Out * 2), 0, 0.5f, false);
            n = Mathf.RoundToInt(d / 1.5f); for (int i = 1; i < n; i++) k.Box(groove, V(c.x, y0 + h / 2, z0 + d * i / n), V(w + Out * 2, h, Wide), 0, 0.5f, false);
        }

        /// A big window in a white frame, on the side that looks to (nx, nz). Glows after dark.
        static void Window(Kit k, Kit lit, float x, float z, int nx, int nz, float y0, float wide, float high, int panes)
        {
            bool alongX = nz != 0; Vector3 Size(float w, float h, float t) => alongX ? V(w, h, t) : V(t, h, w); var n = V(nx, 0, nz); var a = alongX ? Vector3.right : Vector3.forward; var c = V(x, y0 + high / 2, z);
            k.Box(white, c + n * 0.05f, Size(wide + 0.3f, high + 0.3f, 0.16f), 0, 0.5f, true, true); k.Box(glass, c + n * 0.08f, Size(wide, high, 0.13f)); HillHouses.After(lit).Box(HillHouses.Lamp(), c + n * 0.197f, Size(wide - 0.06f, high - 0.06f, 0.006f));
            for (int i = 1; i < panes; i++) k.Box(white, c + n * 0.13f + a * (wide * i / panes - wide / 2), Size(0.07f, high, 0.1f)); int rows = Mathf.Max(1, Mathf.RoundToInt(high / 1.6f)); for (int i = 1; i < rows; i++) k.Box(white, c + n * 0.13f + Vector3.up * (high * i / rows - high / 2), Size(wide, 0.07f, 0.1f));
        }

        /// One of the pavilions: travertine to head height and more, white squares above, a cornice, lanterns of glass on the roof that let the light in.
        static void Pavilion(Kit k, Kit lit, float x0, float x1, float z0, float z1, float high, float foot, int lanterns)
        {
            var c = V((x0 + x1) / 2, 0, (z0 + z1) / 2); float w = x1 - x0, d = z1 - z0; k.Block(white, c, V(w, high, d)); Joints(k, x0, x1, z0, z1, foot, high);
            if (foot > 0.5f) { k.Block(stone, c, V(w + 0.24f, foot, d + 0.24f)); for (float y = 0.76f; y < foot - 0.2f; y += 0.76f) k.Box(pale, c + Vector3.up * y, V(w + 0.26f, 0.025f, d + 0.26f), 0, 0.5f, false); k.Box(white, c + Vector3.up * (foot + 0.04f), V(w + 0.34f, 0.1f, d + 0.34f), 0, 0.5f, true, true); }
            k.Box(white, c + Vector3.up * (high + 0.1f), V(w + 0.5f, 0.3f, d + 0.5f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(white, c + V(e * (w / 2 - 0.1f), high + 0.55f, 0), V(0.2f, 0.7f, d)); k.Box(white, c + V(0, high + 0.55f, e * (d / 2 - 0.1f)), V(w, 0.7f, 0.2f)); }
            for (int i = 0; i < lanterns; i++) { float x = x0 + w * (i + 0.5f) / lanterns, s = Mathf.Min(w / lanterns, d) * 0.55f; k.Block(white, V(x, high, c.z), V(s, 1.5f, s)); k.Hip(glass, V(x, high + 1.5f, c.z), s, s, 1.4f, 0, 0.1f); HillHouses.After(lit).Hip(HillHouses.Lamp(), V(x, high + 1.53f, c.z), s + 0.1f, s + 0.1f, 1.42f, 0, 0.1f); }
            Solid(x0 - 0.12f, x1 + 0.12f, z0 - 0.12f, z1 + 0.12f);
        }

        /// A round one.
        static void Drum(Kit k, Kit lit, float x, float z, float r, float high, float foot, float band0, float band1)
        {
            var c = V(x, 0, z); int n = r > 10 ? 48 : 32; k.Cyl(white, c, r, high, n); if (foot > 0) { k.Cyl(stone, c, r + 0.12f, foot, n); k.Cyl(white, c + Vector3.up * foot, r + 0.18f, 0.1f, n); for (float y = 0.76f; y < foot - 0.2f; y += 0.76f) k.Ring(pale, c + Vector3.up * y, r + 0.13f, 0.03f, n); }
            for (float y = Mathf.Max(foot, 0) + 1.5f; y < high - 0.3f; y += 1.5f) if (y < band0 || y > band1) k.Ring(groove, c + Vector3.up * y, r + 0.014f, 0.035f, n); int cut = Mathf.RoundToInt(r * 2 * Mathf.PI / 1.6f); for (int i = 0; i < cut; i++) { float a = i * Mathf.PI * 2 / cut; k.Box(groove, V(x + Mathf.Cos(a) * r, (foot + high) / 2, z + Mathf.Sin(a) * r), V(0.03f, high - foot, 0.035f), -a * Mathf.Rad2Deg, 0.5f, false); }
            if (band1 > band0) { k.Ring(glass, c + Vector3.up * band0, r + 0.05f, band1 - band0, n); HillHouses.After(lit).Ring(HillHouses.Lamp(), c + Vector3.up * band0, r + 0.13f, band1 - band0, n); foreach (float y in new[] { band0, (band0 + band1) / 2, band1 }) k.Ring(white, c + Vector3.up * (y - 0.05f), r + 0.1f, 0.1f, n); for (int i = 0; i < cut; i++) { float a = i * Mathf.PI * 2 / cut; k.Box(white, V(x + Mathf.Cos(a) * (r + 0.07f), (band0 + band1) / 2, z + Mathf.Sin(a) * (r + 0.07f)), V(0.1f, band1 - band0, 0.07f), -a * Mathf.Rad2Deg, 0.5f, false); } }
            k.Cyl(white, c + Vector3.up * high, r + 0.25f, 0.3f, n); k.Ring(white, c + Vector3.up * (high + 0.3f), r, 0.6f, n); k.Ring(white, c + Vector3.up * (high + 0.3f), r - 0.2f, 0.6f, n, 0, 360, true); round(new Vector2(x, z), r + 0.1f);
        }

        static float Any(float n) { float v = Mathf.Sin(n * 12.9898f + 4.1f) * 43758.547f; return v - Mathf.Floor(v); }
        /// What color one of the five pictures has at a spot (0..1 from the left and from the bottom); n shifts it a little, as brush strokes do.
        static string Stroke(int kind, float u, float v, float n)
        {
            string Mix(params string[] of) => of[Mathf.Min(of.Length - 1, (int)(n * of.Length))]; bool In(float a, float b, float ru, float rv) => (u - a) * (u - a) / (ru * ru) + (v - b) * (v - b) / (rv * rv) < 1;
            switch (kind)
            {
                case 0:     // irises by a path
                    for (int i = 0; i < 15; i++) { float a = 0.05f + i * 0.065f, b = 0.42f + Any(i * 1.7f) * 0.36f; if (In(a, b + 0.01f, 0.014f, 0.02f)) return "#E8C04A"; if (In(a, b, 0.042f, 0.06f)) return i == 4 ? Mix("#F4F1E8", "#D9DCEB") : Mix("#4A4FB0", "#3A3E8E", "#6E78D0", "#8E9FE0"); }
                    if (v < 0.16f + 0.05f * Mathf.Sin(u * 9)) return Mix("#C98A4A", "#B87440", "#D9A05E"); if (v > 0.8f) return Mix("#D9B45A", "#7FA05A", "#E8862E", "#A8B860"); return Mathf.Sin(u * 70 + v * 9) > 0.1f ? Mix("#3E6E4A", "#4F8A5A") : Mix("#7FA05A", "#5E9A78", "#2F5A3E");
                case 1:     // a harbor at sunrise
                    if (In(0.62f, 0.7f, 0.034f, 0.045f)) return "#E8612A"; foreach (var (a, b, r) in new[] { (0.24f, 0.3f, 0.09f), (0.43f, 0.42f, 0.055f) }) { if (In(a, b, r, 0.035f) || Mathf.Abs(u - a) < 0.018f && v > b && v < b + r * 1.7f) return Mix("#26323E", "#2E3E4C"); }
                    if (v < 0.48f) return Mathf.Abs(u - 0.62f) < 0.035f + (0.48f - v) * 0.07f && n > 0.35f ? Mix("#E88A4A", "#E8612A", "#F0B070") : Mix("#5E7E96", "#4A6A84", "#6E90A2", "#88A4AE"); if (v < 0.58f) return Mix("#4E6478", "#5E7488", "#6E8090"); return v < 0.78f ? Mix("#E0A070", "#D9946E", "#B89A98", "#EAB888") : Mix("#8FA6B8", "#A8A8AE", "#C8A898", "#7E98AE");
                case 2:     // somebody in a dark coat and a wide hat
                    if (In(0.5f, 0.77f, 0.25f, 0.035f) || In(0.5f, 0.82f, 0.115f, 0.1f)) return Mix("#1E1B1F", "#2A2428"); if (In(0.455f, 0.645f, 0.02f, 0.016f) || In(0.545f, 0.645f, 0.02f, 0.016f)) return "#22262A"; if (In(0.5f, 0.54f, 0.04f, 0.014f)) return "#A85A4A"; if (In(0.5f, 0.62f, 0.1f, 0.15f)) return u > 0.54f ? Mix("#B8835E", "#A87450") : Mix("#E0B48E", "#D9A982", "#E8C09A"); if (In(0.5f, 0.62f, 0.14f, 0.17f)) return Mix("#4A3022", "#5E3E2A"); if (In(0.5f, 0.42f, 0.14f, 0.06f)) return Mix("#F1ECDF", "#E8E2D2", "#D2CCBC"); if (In(0.5f, 0, 0.4f, 0.44f)) return Mathf.Abs(u - 0.5f) < 0.02f && v < 0.3f && (int)(v * 24) % 3 == 0 ? "#B8903E" : Mix("#1E1B1F", "#2A2428", "#241F26"); return u + v < 0.9f ? Mix("#3A2E26", "#2E2420", "#46382C") : Mix("#5E4A36", "#6A543C", "#54422F");
                case 3:     // haystacks in the evening
                    foreach (var (a, r) in new[] { (0.32f, 0.17f), (0.74f, 0.1f) }) { float t = (v - 0.24f) / (r * 2.1f); if (t > 0 && t < 1 && Mathf.Abs(u - a) < r * (t < 0.45f ? 1 : (1 - t) / 0.55f)) return u < a ? Mix("#D98A4A", "#C8703E", "#E8A860") : Mix("#8A4A3A", "#7A4048", "#9A5A4A"); if (v > 0.1f && v <= 0.24f && u > a - r * 0.7f && u < a + r + (0.24f - v) * 1.4f) return Mix("#6A4A7A", "#5A4A84", "#7E5A80"); }
                    if (v < 0.44f) return Mix("#C8A050", "#D9B45A", "#B8944A", "#E0A070"); if (v < 0.53f) return Mix("#7A6A9A", "#8A78A4", "#6A6290"); return v < 0.74f ? Mix("#F0B878", "#E8A070", "#F4CC90") : Mix("#E8B8A0", "#C8A0B0", "#A8A0C0", "#F0C8A0");
                default:    // fruit on a table by a blue jug
                    if (In(0.8f, 0.42f, 0.1f, 0.15f) || In(0.8f, 0.6f, 0.045f, 0.13f)) return u < 0.78f ? Mix("#4E8698", "#3E7488") : Mix("#2E5E6E", "#24505E"); foreach (var (a, b, r, q) in new[] { (0.24f, 0.36f, 0.075f, 0), (0.37f, 0.33f, 0.075f, 1), (0.5f, 0.36f, 0.075f, 2), (0.31f, 0.48f, 0.07f, 1), (0.43f, 0.48f, 0.07f, 0), (0.62f, 0.25f, 0.06f, 3) }) if (In(a, b, r, r * 1.35f)) { bool lit = u - a < 0 && v - b > 0; return q == 0 ? lit ? "#E05A42" : Mix("#C8322E", "#A82828") : q == 1 ? lit ? "#F0A848" : Mix("#E0872A", "#C87020") : q == 2 ? lit ? "#F0D868" : Mix("#D9B43A", "#C09A2E") : lit ? "#8AB050" : Mix("#4F7A3A", "#5E8A42"); }
                    if (In(0.38f, 0.26f, 0.27f, 0.08f)) return Mix("#F1ECDF", "#DAD8D6"); if (v < 0.36f) return u + v * 0.4f < 0.72f && v > 0.08f ? Mix("#F1ECDF", "#D2D4DC", "#E4DCC8") : Mix("#8A5E3A", "#7A5032", "#9A6C44"); return u < 0.3f + 0.1f * v ? Mix("#7A8A70", "#6A7E66") : Mix("#5A6E66", "#4E6260", "#66786E");
            }
        }

        /// A flowering bush: a low mound of leaves with blossoms all over it, each with five petals and a bright heart.
        static void Bush(Kit k, Vector3 p, float s, string hex, int seed)
        {
            k.Dome(Leaves ?? HillHouses.Paint("#4F7D3A", 0.05f), p, s, s * 0.95f, 8, 3); var dark = HillHouses.Paint("#3E6A30", 0.05f); var m = HillHouses.Paint(hex, 0.1f); var heart = HillHouses.Paint(hex == "#F0B03C" ? "#8A4A2A" : "#F4D860", 0.1f); int n = 24;
            for (int i = 0; i < n + 14; i++)
            {
                float t = (i + 0.5f) / n, a = i * 2.4f + seed, up = i < n ? 1 - t * 0.85f : Any(i + seed) * 0.8f + 0.1f, flat = Mathf.Sqrt(1 - up * up); var o = V(Mathf.Cos(a) * flat, up, Mathf.Sin(a) * flat); var at = p + V(o.x * s, o.y * s * 0.95f, o.z * s) + o * 0.03f; var side = Vector3.Cross(o, V(0.3f, 0.2f, 1)).normalized; var fore = Vector3.Cross(side, o);
                if (i >= n) { for (int e = 0; e < 2; e++) { var l = (e == 0 ? side : fore) * 0.05f; var tip = at + o * 0.13f + (e == 0 ? fore : side) * 0.05f; k.Tri(dark, at - l, tip, at + l, Vector2.zero, Vector2.up, Vector2.right); k.Tri(dark, at + l, tip, at - l, Vector2.zero, Vector2.up, Vector2.right); } continue; }
                float r = 0.075f + Any(i * 2 + seed) * 0.045f; Vector3 P(float b, float q) => at + (side * Mathf.Cos(b) + fore * Mathf.Sin(b)) * q + o * (q * 0.35f); for (int q = 0; q < 5; q++) { float b = q * 1.2566f + i; Petal(k, m, o, at, P(b - 0.5f, r), P(b + 0.5f, r)); } Petal(k, heart, o, P(0, r * 0.3f) + o * 0.02f, P(2.09f, r * 0.3f) + o * 0.02f, P(4.19f, r * 0.3f) + o * 0.02f);
            }
        }
        /// A petal that faces outward, whichever way round its corners come.
        static void Petal(Kit k, Material m, Vector3 o, Vector3 a, Vector3 b, Vector3 c) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), o) < 0) (b, c) = (c, b); k.Tri(m, a, b, c, Vector2.zero, Vector2.up, Vector2.right); }
        public static Material Leaves;

        /// A picture in its gold frame on a wall. Face is the way it looks: 1 to +z, -1 to -z. Four kinds of painter.
        static void Picture(Kit k, float x, float y, float z, int face, float w, float h, int seed)
        {
            var gold = HillHouses.Paint("#B8903E", 0.7f);
            k.Box(gold, V(x, y + h / 2, z + face * 0.03f), V(w + 0.24f, h + 0.24f, 0.06f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(gold, V(x + e * (w / 2 + 0.07f), y + h / 2, z + face * 0.07f), V(0.1f, h + 0.24f, 0.07f), 0, 0.5f, true, true); k.Box(gold, V(x, y + h / 2 + e * (h / 2 + 0.07f), z + face * 0.07f), V(w + 0.04f, 0.1f, 0.07f), 0, 0.5f, true, true); }
            // The canvas is a mosaic of brush strokes: little crooked patches, each with the color the picture has there.
            const int Nx = 32, Ny = 24; Vector3 At(int i, int j) { float u = i / (float)Nx, v = j / (float)Ny; if (i > 0 && i < Nx) u += (Any(i * 3.1f + j * 7.7f + seed) - 0.5f) * 0.7f / Nx; if (j > 0 && j < Ny) v += (Any(i * 5.3f + j * 2.9f + seed + 40) - 0.5f) * 0.7f / Ny; return V(x + (u - 0.5f) * w * -face, y + v * h, z + face * 0.066f); }
            for (int i = 0; i < Nx; i++) for (int j = 0; j < Ny; j++) { var m = HillHouses.Paint(Stroke(seed % 5, (i + 0.5f) / Nx, (j + 0.5f) / Ny, Any(i * 12.7f + j * 31.3f + seed * 3)), 0.12f); Vector3 a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), d = At(i, j + 1); k.Quad(m, a, d, c, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            k.Box(HillHouses.Paint("#F7F5EF", 0.2f), V(x + w / 2 + 0.34f, y + 0.12f, z + face * 0.012f), V(0.22f, 0.14f, 0.02f));
        }

        /// The gallery: open at both ends, a tall glass front on the courtyard with its doors slid back, pictures down both sides, the city through the window at the far end.
        static void Gallery(Kit k, Kit lit, Kit see, float x0, float x1, float z0, float z1, float high)
        {
            const float T = 0.5f, Door = 3; float cz = (z0 + z1) / 2, cx = (x0 + x1) / 2, w = x1 - x0, d = z1 - z0; var inside = HillHouses.Paint("#EFEAE0", 0.1f); var wood = HillHouses.Skin("boards", "#B88A5A") ?? HillHouses.Paint("#B88A5A", 0.3f);
            k.Ground(wood, Rect.MinMaxRect(x0, z0, x1, z1), 0.06f);
            foreach (int e in new[] { -1, 1 }) { float z = e < 0 ? z0 + T / 2 : z1 - T / 2; k.Block(white, V(cx, 0, z), V(w, high, T)); Solid(x0, x1, z - T / 2, z + T / 2); k.Box(inside, V(cx, high / 2, z - e * (T / 2 + 0.01f)), V(w - 0.1f, high, 0.02f)); k.Box(HillHouses.Paint("#7A5A40", 0.3f), V(cx, 0.12f, z - e * (T / 2 + 0.03f)), V(w - 0.1f, 0.18f, 0.03f)); k.Block(stone, V(cx, 0, z + e * (T / 2 + 0.06f)), V(w + 0.2f, 3.04f, 0.12f)); for (float y = 0.76f; y < 2.9f; y += 0.76f) k.Box(pale, V(cx, y, z + e * (T / 2 + 0.122f)), V(w + 0.2f, 0.025f, 0.01f)); for (float y = 4.5f; y < high; y += 1.5f) k.Box(groove, V(cx, y, z + e * (T / 2 + 0.005f)), V(w, 0.035f, 0.01f)); for (float x = x0 + 1.5f; x < x1; x += 1.5f) k.Box(groove, V(x, (high + 3) / 2, z + e * (T / 2 + 0.005f)), V(0.035f, high - 3, 0.01f)); }
            // The end to the city: one sheet of glass. The end to the courtyard: glass left and right of the way in.
            k.Box(white, V(x1 - 0.1f, high - 0.4f, cz), V(0.3f, 0.8f, d), 0, 0.5f, true, true); k.Block(white, V(x1 - 0.1f, 0, cz), V(0.3f, 0.35f, d)); see.Box(HillHouses.Clear(), V(x1 - 0.1f, high / 2, cz), V(0.04f, high - 1, d - 1), 0, 0.5f, false); for (int i = 1; i < 6; i++) k.Box(white, V(x1 - 0.1f, high / 2, z0 + d * i / 6), V(0.1f, high - 0.8f, 0.07f)); Solid(x1 - 0.3f, x1 + 0.1f, z0, z1);
            k.Box(white, V(x0 + 0.1f, high - 1.2f, cz), V(0.3f, 2.4f, d), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { float a = cz + e * Door, b = e < 0 ? z0 + T : z1 - T, m = (a + b) / 2, l = Mathf.Abs(b - a); see.Box(HillHouses.Clear(), V(x0 + 0.1f, (high - 2.4f) / 2, m), V(0.04f, high - 2.4f, l), 0, 0.5f, false); for (int i = 0; i <= 3; i++) k.Box(white, V(x0 + 0.1f, (high - 2.4f) / 2, Mathf.Lerp(a, b, i / 3f)), V(0.14f, high - 2.4f, 0.08f)); k.Box(white, V(x0 + 0.1f, 0.05f, m), V(0.14f, 0.1f, l)); Solid(x0 - 0.02f, x0 + 0.22f, Mathf.Min(a, b), Mathf.Max(a, b)); }
            // The roof: white coffers with strips of light between them.
            k.Box(white, V(cx, high + 0.15f, cz), V(w + 0.5f, 0.3f, d + 0.5f)); for (int i = 0; i < 6; i++) { float x = x0 + w * (i + 0.5f) / 6; k.Box(inside, V(x, high - 0.25f, cz), V(0.3f, 0.5f, d - 1), 0, 0.5f, false, true); lit.Box(HillHouses.Glow(), V(x + w / 12, high - 0.03f, cz), V(0.6f, 0.03f, d - 3), 0, 0.5f, false, true); } k.Box(inside, V(cx, high - 0.012f, cz), V(w - 0.2f, 0.02f, d - 0.9f), 0, 0.5f, false, true);
            for (int i = 0; i < 3; i++) { float x = x0 + w * (i + 0.5f) / 3; k.Block(white, V(x, high + 0.3f, cz), V(3, 1.4f, 3)); k.Hip(glass, V(x, high + 1.7f, cz), 3, 3, 1.3f, 0, 0.1f); }
            for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) { float x = x0 + 2.6f + i * (w - 5) / 3, wide = i % 2 == 0 ? 3.3f : 2.4f, tall = i % 2 == 0 ? 2.4f : 3; Picture(k, x, 2.55f - tall / 2, e < 0 ? z0 + T + 0.02f : z1 - T - 0.02f, -e, wide, tall, i + (e < 0 ? 0 : 3)); }
            // Two benches, and marble on its plinths.
            foreach (float z in new[] { cz - 6, cz + 6 }) { k.Box(HillHouses.Paint("#3A2E28", 0.35f), V(cx - 3, 0.46f, z), V(2.4f, 0.12f, 0.8f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(steel, V(cx - 3 + e, 0.23f, z), V(0.08f, 0.4f, 0.7f)); Solid(cx - 4.2f, cx - 1.8f, z - 0.4f, z + 0.4f); }
            foreach (var (x, z) in new[] { (cx + 4f, cz - 5.5f), (cx + 4, cz + 5.5f) }) { k.Block(inside, V(x, 0.06f, z), V(0.9f, 1.1f, 0.9f)); k.Block(stone, V(x, 1.16f, z), V(0.75f, 0.08f, 0.75f)); Statue?.Invoke(k, HillHouses.Skin("marble", "#F3EFE6") ?? white, V(x, 1.24f, z), 1.7f, 270, z < cz ? 0 : 1); Solid(x - 0.45f, x + 0.45f, z - 0.45f, z + 0.45f); }
        }

        /// The garden in its bowl: a ring of paths, flower beds, a pool with a maze of azaleas that floats in it, steel trees with bougainvillea for leaves.
        static void Garden(Kit k, Material water)
        {
            var c = V(GardenX, 0, GardenZ); var grass = HillHouses.Skin("grass", "#6F9C46") ?? HillHouses.Paint("#6F9C46", 0.05f); var path = HillHouses.Skin("gravel", "#D8C8A8") ?? pale; var rust = HillHouses.Paint("#7A4630", 0.25f); string[] bloom = { "#C2347A", "#E05A9A", "#F0B03C", "#8E6CC8", "#D9472F", "#F4F1E8" };
            k.Disc(grass, c + Vector3.up * 0.03f, 15, 48); k.Flat(path, c + Vector3.up * 0.045f, 12.2f, 14, 48); k.Flat(path, c + Vector3.up * 0.045f, 7.2f, 9, 40);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); if (i % 2 == 0) k.Box(path, c + o * 10.6f + Vector3.up * 0.025f, V(3.6f, 0.05f, 1.6f), -a * Mathf.Rad2Deg); }
            // Beds between the two rings, each in colors of its own.
            for (int i = 0; i < 72; i++) { float a = i * Mathf.PI / 36; if (i % 18 < 2 || i % 18 > 16) continue; for (int j = 0; j < 2; j++) { float r = 9.8f + j * 1.3f, s = 0.42f + (i * 7 + j * 3) % 4 * 0.07f; var p = c + V(Mathf.Cos(a + j * 0.04f) * r, 0, Mathf.Sin(a + j * 0.04f) * r); Bush(k, p, s, bloom[(i / 6 + j * 2) % 6], i * 2 + j); } }
            // The pool in its steel rim, and the maze: rings that open on alternate sides.
            k.Ring(rust, c, 6.9f, 0.5f, 40); k.Ring(rust, c, 6.65f, 0.5f, 40, 0, 360, true); k.Flat(rust, c + Vector3.up * 0.5f, 6.65f, 6.9f, 40); k.Disc(water, c + Vector3.up * 0.32f, 6.66f, 40); round(new Vector2(c.x, c.z), 6.95f); var hedge = HillHouses.Paint("#A83A62", 0.05f); var green = HillHouses.Paint("#4C7D3A", 0.05f);
            for (int q = 0; q < 4; q++) { float r = 1.2f + q * 1.3f; int n = 10 + q * 6; for (int i = 0; i < n; i++) { float a = (i + 0.5f) * Mathf.PI * 2 / n; if (q > 0 && i == (q % 2 == 0 ? 0 : n / 2)) continue; k.Box((i + q) % 3 == 0 ? green : hedge, c + V(Mathf.Cos(a) * r, 0.52f, Mathf.Sin(a) * r), V(0.42f, 0.46f, r * Mathf.PI * 2 / n + 0.06f), -a * Mathf.Rad2Deg); for (int j = 0; j < 5; j++) { float b = a + (Any(i * 9 + j + q * 50) - 0.5f) * 5.6f / n, rr = r + (Any(i * 4 + j * 3 + q) - 0.5f) * 0.36f; var at = c + V(Mathf.Cos(b) * rr, 0.765f + j * 0.004f, Mathf.Sin(b) * rr); var m = HillHouses.Paint(j % 2 == 0 ? "#E0709A" : "#F0A0BE", 0.1f); for (int e = 0; e < 5; e++) { float w = e * 1.2566f + j; Petal(k, m, Vector3.up, at, at + V(Mathf.Cos(w - 0.5f) * 0.1f, 0.03f, Mathf.Sin(w - 0.5f) * 0.1f), at + V(Mathf.Cos(w + 0.5f) * 0.1f, 0.03f, Mathf.Sin(w + 0.5f) * 0.1f)); } } } }
            // Trees of steel bars that open like a vase.
            for (int t = 0; t < 4; t++) { float a = Mathf.PI / 4 + t * Mathf.PI / 2; var p = c + V(Mathf.Cos(a) * 13.1f, 0, Mathf.Sin(a) * 13.1f); for (int i = 0; i < 10; i++) { float b = i * Mathf.PI / 5; var o = V(Mathf.Cos(b), 0, Mathf.Sin(b)); k.Tube(rust, p + o * 0.22f, p + o * 0.3f + Vector3.up * 2.4f, 0.03f, 5, false); k.Tube(rust, p + o * 0.3f + Vector3.up * 2.4f, p + o * 1.7f + Vector3.up * 4.1f, 0.03f, 5, false); }
                // Bougainvillea over the top: a loose roof of papery flowers with leaves in between, hanging down at the rim.
                for (int i = 0; i < 620; i++) { float q = Mathf.Sqrt(Any(i + t * 700)), b = Any(i * 1.3f + t * 90) * Mathf.PI * 2, r = q * 2.15f, hang = q > 0.75f ? Any(i * 2.7f) * 0.75f : 0; var at = p + V(Mathf.Cos(b) * r, 4.25f - q * q * 0.35f - hang + Any(i * 4.1f) * 0.22f, Mathf.Sin(b) * r); var turn = Quaternion.Euler(Any(i * 1.9f) * 90 - 45, Any(i * 2.3f) * 360, Any(i * 3.7f) * 90 - 45); float s = 0.15f + Any(i * 5.9f) * 0.1f; Vector3 u = turn * V(s, 0, 0), v = turn * V(0, 0, s); var m = HillHouses.Paint(i % 5 == 4 ? "#4C7D3A" : i % 3 == 0 ? "#C2347A" : i % 3 == 1 ? "#D94A90" : "#A82868", 0.05f); k.Tri(m, at - u, at + v, at + u, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, at - u, at + u, at + v, Vector2.zero, Vector2.right, Vector2.up); k.Tri(m, at - u, at + u, at - v, Vector2.zero, Vector2.right, Vector2.up); k.Tri(m, at - u, at - v, at + u, Vector2.zero, Vector2.up, Vector2.right); }
                round(new Vector2(p.x, p.z), 0.34f); }
        }

        /// The tram: white cars at their platform, and its track down the hill to the 405.
        static void Tram(Kit k, Kit lit, System.Func<float, float, float> land)
        {
            const float X = 56; var beam = HillHouses.Paint("#C9C4B8", 0.15f); float H(float z) { float t = Mathf.Clamp01((z - 110) / 190); return Mathf.Lerp(-0.1f, -33.5f, t * t * (3 - 2 * t) * 0.35f + t * 0.65f); }
            k.Block(stone, V(X + 3.4f, 0, 103), V(3, 0.12f, 13)); k.Block(beam, V(X, -0.02f, 102.5f), V(2.6f, 0.1f, 15)); for (int i = 0; i < 4; i++) { var p = V(X + 4.4f, 0, 98 + i * 3.4f); k.Cyl(white, p, 0.12f, 3.5f, 10); round(new Vector2(p.x, p.z), 0.14f); } k.Box(white, V(X + 2.2f, 3.6f, 103), V(6.4f, 0.16f, 13), 0, 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(white, V(X + 2.2f, 3.78f, 97.4f + i * 1.4f), V(6.4f, 0.2f, 0.08f));
            void Car(float z, float y, float tilt) { var r = Quaternion.Euler(tilt, 0, 0); var c = V(X, y, z); void B(Material m, Vector3 at, Vector3 s) => k.Box(m, c + r * at, s, r, Vector2.one, true, true); B(white, V(0, 0.75f, 0), V(2.3f, 1.1f, 5)); B(glass, V(0, 1.85f, 0), V(2.24f, 1.15f, 4.94f)); B(white, V(0, 2.55f, 0), V(2.3f, 0.3f, 5)); foreach (float q in new[] { -2.45f, -0.8f, 0.8f, 2.45f }) B(white, V(0, 1.85f, q), V(2.3f, 1.2f, 0.12f)); foreach (int e in new[] { -1, 1 }) B(HillHouses.Paint("#3E5E8E", 0.4f), V(e * 1.16f, 0.95f, 0), V(0.02f, 0.12f, 4.9f)); lit.Box(HillHouses.Glow(), c + r * V(0, 2.38f, 0), V(1.8f, 0.03f, 4.5f), r, Vector2.one, false, true); }
            for (int i = 0; i < 2; i++) Car(99.5f + i * 5.3f, 0.05f, 0); Solid(X - 1.2f, X + 1.2f, 96.8f, 107.5f);
            for (float z = 110.4f; z < 300; z += 9.5f) { float b = z + 9.5f, h0 = H(z), h1 = H(b), len = Mathf.Sqrt(90.25f + (h1 - h0) * (h1 - h0)); var r = Quaternion.Euler(Mathf.Atan2(h0 - h1, 9.5f) * Mathf.Rad2Deg, 0, 0); var m = V(X, (h0 + h1) / 2, z + 4.75f); k.Box(beam, m + Vector3.down * 0.35f, V(2.6f, 0.7f, len + 0.1f), r, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(steel, m + V(e * 0.8f, 0.06f, 0), V(0.14f, 0.14f, len + 0.1f), r, Vector2.one); k.Box(white, m + V(e * 1.35f, 0.25f, 0), V(0.08f, 0.5f, len + 0.1f), r, Vector2.one); } float g = land(X, b); if (h1 - 0.7f > g) k.Cyl(beam, V(X, g - 1, b), 0.6f, h1 - 0.6f - g + 1, 12); }
            for (int i = 0; i < 2; i++) { float z = 205 + i * 5.3f; Car(z, H(z) + 0.1f, Mathf.Atan2(H(z - 2) - H(z + 2), 4) * Mathf.Rad2Deg); }
        }

        public static IEnumerable<int> Build(Kit k, Kit lit, Kit see, List<Rect> solids, System.Action<Vector2, float> ring, System.Func<float, float, float> land)
        {
            stop = solids; round = ring; var P = HillHouses.Paint; var S = HillHouses.Skin; white = P("#F4F1E8", 0.45f); groove = P("#CFCABD", 0.2f); yield return 0; stone = S("ashlar", "#DCCBA8") ?? P("#DCCBA8", 0.1f); yield return 0; pale = P("#B9A57E", 0.1f); glass = P("#34505E", 0.9f); steel = P("#8C9398", 0.6f); leaf = P("#4C7D3A", 0.05f); yield return 0;
            // Under your feet: big square slabs of the same stone, grass at the edges, asphalt where the cars stop.
            var slab = S("slabs", "#E3D7BF") ?? pale; yield return 0; var lawn = S("grass", "#7A9E4C") ?? leaf; yield return 0; k.Ground(lawn, Rect.MinMaxRect(0.3f, 0.3f, 48, 79), 0.02f); k.Ground(slab, Rect.MinMaxRect(48, 0.3f, 121.7f, 109.7f), 0.03f); yield return 0; k.Ground(S("asphalt", "#5C5F60") ?? P("#5C5F60", 0), Rect.MinMaxRect(27.5f, 72, 48, 109.7f), 0.035f); k.Ground(lawn, Rect.MinMaxRect(0.3f, 92.6f, 27.5f, 109.7f), 0.025f); yield return 0; k.Ground(S("gravel", "#D8C8A8") ?? pale, Rect.MinMaxRect(40, 50.8f, 48, 53.2f), 0.04f); yield return 0;
            // The round hall everybody comes in by, the north and south pavilions with their towers, the hall for talks, the round library.
            Drum(k, lit, 58, 47, 8.5f, 12, 3.04f, 4, 9.5f); k.Box(white, V(50, 3.5f, 52), V(7, 0.24f, 5), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Cyl(white, V(47.2f, 0, 52 + e * 2), 0.16f, 3.4f, 12); round(new Vector2(47.2f, 52 + e * 2), 0.18f); } yield return 0;
            Pavilion(k, lit, 52, 78, 8, 25, 12, 4.56f, 3); Drum(k, lit, 78, 16.5f, 5.6f, 13.6f, 4.56f, 6, 11.5f); for (int i = 0; i < 3; i++) Window(k, lit, 56.5f + i * 7, 25.1f, 0, 1, 5.6f, 4.4f, 4.8f, 3); Window(k, lit, 62, 25.2f, 0, 1, 0.3f, 7, 3.4f, 5); Window(k, lit, 51.9f, 16.5f, -1, 0, 5.6f, 9, 4.8f, 6); for (int i = 0; i < 3; i++) Window(k, lit, 56.5f + i * 7, 7.9f, 0, -1, 5.6f, 4.4f, 4.8f, 3); yield return 0;
            Pavilion(k, lit, 92, 112, 60, 79, 12, 4.56f, 2); Drum(k, lit, 92, 69.5f, 5, 13.6f, 4.56f, 6, 11.5f); for (int i = 0; i < 2; i++) { Window(k, lit, 100 + i * 7, 59.9f, 0, -1, 5.6f, 4.6f, 4.8f, 3); Window(k, lit, 100 + i * 7, 79.1f, 0, 1, 5.6f, 4.6f, 4.8f, 3); } Window(k, lit, 112.1f, 69.5f, 1, 0, 5.2f, 13, 5.6f, 8); Window(k, lit, 104, 59.8f, 0, -1, 0.3f, 7, 3.4f, 5); yield return 0;
            Pavilion(k, lit, 58, 80, 66, 80, 7.6f, 3.04f, 1); for (int i = 0; i < 3; i++) Window(k, lit, 62 + i * 7, 80.1f, 0, 1, 0.3f, 5.4f, 5.6f, 4); for (int i = 0; i < 2; i++) Window(k, lit, 65 + i * 8, 65.9f, 0, -1, 3.6f, 5, 3, 4); yield return 0;
            Drum(k, lit, 24, 16, 12, 8.6f, 3.04f, 4, 7.4f); k.Cyl(white, V(24, 8.9f, 16), 5, 1.8f, 32); k.Dome(glass, V(24, 10.7f, 16), 4.8f, 1.7f, 32, 5); yield return 0;
            Gallery(k, lit, see, 99, 117, 25, 51, 7.4f); yield return 0;
            // A walk under white louvers ties them together.
            for (int i = 0; i < 6; i++) foreach (float z in new[] { 27.6f, 30.8f }) { if (i == 5 && z > 30) continue; var p = V(67 + i * 5.4f, 0, z); k.Cyl(white, p, 0.16f, 4, 12); round(new Vector2(p.x, p.z), 0.18f); } foreach (float z in new[] { 27.6f, 30.8f }) k.Box(white, V(80.5f, 4.1f, z), V(28.4f, 0.26f, 0.2f), 0, 0.5f, true, true); for (float x = 66.6f; x < 94.6f; x += 0.7f) k.Box(white, V(x, 4.3f, 29.2f), V(0.07f, 0.22f, 4.4f), 0, 0.5f, true, true); yield return 0;
            // The long basin of the courtyard with its row of jets, and boulders at the end.
            var water = HillHouses.Pool(); { float a = 70, b = 92, z0 = 40, z1 = 45; k.Ground(water, Rect.MinMaxRect(a, z0, b, z1), 0.34f); foreach (float z in new[] { z0, z1 }) k.Block(stone, V((a + b) / 2, 0, z), V(b - a + 0.5f, 0.45f, 0.5f)); foreach (float x in new[] { a, b }) k.Block(stone, V(x, 0, 42.5f), V(0.5f, 0.45f, 5)); Solid(a - 0.25f, b + 0.25f, z0 - 0.25f, z1 + 0.25f); var spray = P("#DCEBF0", 0.8f); for (int i = 0; i < 9; i++) foreach (int e in new[] { -1, 1 }) { Vector3 o = V(72 + i * 1.9f, 0.34f, 42.5f + e * 1.9f); for (int j = 0; j < 5; j++) { Vector3 Q(float t) => o + V(0, 4 * 1.25f * t * (1 - t), -e * 1.7f * t); k.Tube(spray, Q(j / 5f), Q((j + 1) / 5f), 0.025f, 4, false); } } } yield return 0;
            Garden(k, water); yield return 0;
            // The round terrace of the cactus garden, over the whole city.
            { var c = V(112.5f, 0, 99); k.Flat(stone, c + Vector3.up * 0.06f, 6.6f, 7.6f, 40); k.Disc(S("sand", "#D2B48A") ?? pale, c + Vector3.up * 0.05f, 6.6f, 40); k.Ring(stone, c, 4.9f, 0.45f, 32); k.Disc(S("gravel", "#C9A878") ?? pale, c + Vector3.up * 0.44f, 4.9f, 32); round(new Vector2(c.x, c.z), 4.95f); var cactus = P("#5E8A5A", 0.1f); var gold = P("#9AA84A", 0.1f); for (int i = 0; i < 17; i++) { float a = i * 2.4f, r = 0.9f + Mathf.Sqrt(i) * 0.88f; var p = c + V(Mathf.Cos(a) * r, 0.44f, Mathf.Sin(a) * r); if (i % 3 == 0) { float h = 1.7f + i % 4 * 0.5f; k.Tube(cactus, p, p + Vector3.up * h, 0.2f, 9, false, 0.17f); k.Dome(cactus, p + Vector3.up * h, 0.17f, 0.2f, 9, 3); foreach (int e in new[] { -1, 1 }) { var q = p + Vector3.up * h * 0.45f; var o = V(Mathf.Cos(a + 1) * e, 0, Mathf.Sin(a + 1) * e) * 0.45f; k.Tube(cactus, q, q + o, 0.11f, 7, false); k.Tube(cactus, q + o, q + o + Vector3.up * (0.6f + i % 2 * 0.3f), 0.11f, 7, false); k.Dome(cactus, q + o + Vector3.up * (0.6f + i % 2 * 0.3f), 0.11f, 0.14f, 7, 2); } } else if (i % 3 == 1) { k.Dome(gold, p, 0.42f, 0.55f, 11, 5); k.Dome(P("#F0C04A", 0.1f), p + Vector3.up * 0.53f, 0.12f, 0.08f, 7, 2); } else for (int j = 0; j < 9; j++) { float b = j * Mathf.PI * 2 / 9; k.Tube(P("#7E9A7A", 0.1f), p, p + V(Mathf.Cos(b) * 0.55f, 0.5f + j % 2 * 0.2f, Mathf.Sin(b) * 0.55f), 0.07f, 4, false, 0.005f); } } } yield return 0;
            Tram(k, lit, land); yield return 0;
            // Posts that keep the cars off the plaza, and bays for eight of them.
            for (float z = 74; z < 109; z += 1.9f) { k.Cyl(steel, V(48.3f, 0, z), 0.09f, 0.95f, 10); k.Dome(steel, V(48.3f, 0.95f, z), 0.09f, 0.07f, 10, 2); round(new Vector2(48.3f, z), 0.1f); } var line = P("#F4F4F0", 0.2f); for (int i = 0; i < 6; i++) { float x = 29 + i * 3; k.Ground(line, Rect.MinMaxRect(x - 0.06f, 103.8f, x + 0.06f, 109), 0.045f); k.Ground(line, Rect.MinMaxRect(x - 0.06f, 73, x + 0.06f, 78), 0.045f); }
            // The name, cut in stone where the drive comes in.
            k.Block(stone, V(11, 0, 78), V(8.4f, 1.9f, 0.6f)); k.Block(pale, V(11, 1.9f, 78), V(8.6f, 0.1f, 0.8f)); Solid(6.7f, 15.3f, 77.6f, 78.4f); yield return 0;
        }
    }

    public partial class Town
    {
        void PlanGettyParcels(Rect r)
        {
            // The hilltop shows from the freeway and half of the west side; what's small comes when you're there.
            Put("Getty Center", r.xMin, r.yMin, r.xMax, r.yMax, 1150, West.GettyY, t => t.GettySteps(), r.xMin, r.yMin).First = 300; Put("Getty gardens", r.xMin, r.yMin, r.xMax, r.yMax, 240, West.GettyY, t => t.GettyLifeSteps(), r.xMin, r.yMin);
        }

        IEnumerator GettySteps()
        {
            HillHousePaints(); Hilltop.Statue = EuroStatue; Hilltop.Leaves = LeafMat("4F7D3A"); yield return null; var k = new Kit { Chart = true }; var lit = new Kit(); var see = new Kit(); var g = West.Getty; foreach (int _ in Hilltop.Build(k, lit, see, Solids, (c, r) => SolidRound(c, r, r), (x, z) => West.Ground(g.xMin + x, g.yMin + z) - West.GettyY)) yield return null;
            void M(float x0, float z0, float x1, float z1, string hex, int layer) => Map.Add((Rect.MinMaxRect(x0, z0, x1, z1), Shapes.Hex(hex), layer)); M(0, 0, 122, 110, "#E3D7BF", 1); M(0, 0, 48, 72, "#8FB45F", 2); foreach (var (x0, z0, x1, z1) in new[] { (52f, 8f, 82f, 25f), (88, 60, 112, 79), (58, 66, 80, 80), (99, 25, 117, 51), (50, 39, 66, 55), (13, 5, 35, 27) }) M(x0, z0, x1, z1, "#F4F1E8", 3);
            Sign(V(11, 1.1f, 78.32f), 0, "GETTY CENTER", "#8A7650", 7, 0.85f, root); Sign(V(99, 6.3f, 38), 270, "PAINTINGS", "#8A8478", 3.4f, 0.5f, root); yield return null;
            lit.Build(root, "Getty lights", false, true); LitAfterDark(HillHouses.After(lit), root, "Windows after dark"); see.Build(root, "Getty glass", false, true); var up = Steps(k, root, "Getty Center"); while (up.MoveNext()) yield return null;
        }

        /// Trees, tables with a view, benches, flowers, parked cars, people.
        IEnumerator GettyLifeSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(0, 0, 122, 110)); fronts.Pick = WestPick;
            foreach (var (x, z) in new[] { (4f, 4f), (4, 34), (6, 70), (42, 6), (44, 34), (38, 69), (20, 70), (4, 98), (14, 104), (22, 98), (86, 8), (96, 12), (106, 10), (116, 16), (70, 56), (82, 56), (56, 62), (86, 84), (98, 84) }) { StreetTree(V(x, 0, z), (int)(x * 3 + z)); if (x > 50) k.Disc(Sf("gravel", "#C9B890"), V(x, 0.045f, z), 1.1f, 16); } yield return null;
            string[] shade = { "#F4F1E8", "#E8DCC0" }; for (int i = 0; i < 8; i++) { var t = V(64 + i % 4 * 6, 0.03f, 90 + i / 4 * 8); BayTable(k, t, i * 40, shade[i % 2]); SolidRound(new Vector2(t.x, t.z), 0.5f, 0.5f); } yield return null;
            string[] paint = { "#1F2226", "#E9E8E4", "#7A1B1F", "#23426B", "#8C8F92", "#C9CED2" }; for (int i = 0; i < 7; i++) { bool up = i < 4; float x = 30.5f + (up ? i : i - 4 + 1) * 3, z = up ? 106.3f : 75.4f; ParkedCars.Put(ParkedCars.Any(i * 5 + 2), V(x, 0.04f, z), up ? 180 : 0, paint[i % 6]); Solids.Add(new Rect(x - 0.95f, z - 2.3f, 1.9f, 4.6f)); } yield return null;
            foreach (var (x, z) in new[] { (50f, 60f), (50, 30), (68, 36), (94, 36), (94, 54), (84, 88), (102, 88), (88, 104), (16, 72), (41, 46), (41, 58), (60, 106) }) GlobeLamp(k, V(x, 0, z), 3.9f);
            foreach (var (x, z, yaw) in new[] { (74f, 47.4f, 180f), (82, 47.4f, 180), (88, 47.4f, 0), (78, 37.6f, 0), (106, 88.6f, 0), (30, 68, 180), (52, 94, 90) }) SeatAt(V(x, 0, z), yaw, Rest.Stand); foreach (var (x, z, yaw) in new[] { (76f, 36.2f, 0f), (86, 36.2f, 0), (76, 49, 180), (86, 49, 180) }) SeatAt(V(x + 0.3f, 0, z), yaw, Rest.Chair);
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); foreach (var (x, z, yaw) in new[] { (76f, 36.2f, 0f), (86, 36.2f, 0), (76, 49, 180), (86, 49, 180), (92, 106, 0), (100, 106.5f, 0), (26, 69.5f, 180), (44, 48, 270) }) Bench(p, x, z, yaw);
                for (int i = 0; i < 9; i++) { Shrub(p, 7.4f + i * 0.9f, 79.2f, 0.36f, i % 2 == 0 ? "5B8B45" : "7E9A56", i % 3 == 0 ? "#C2347A" : i % 3 == 1 ? "#F0B03C" : null, i); Agave(p, 3 + i * 2.6f, 94, 0.8f, i); } for (int i = 0; i < 12; i++) Shrub(p, 53 + i * 2.1f, 26.3f, 0.4f, "5B8B45", i % 2 == 0 ? "#8E6CC8" : "#F4F1E8", i); for (int i = 0; i < 8; i++) Shrub(p, 97 + i * 2, 81, 0.42f, "6F8F4A", i % 2 == 0 ? "#D9472F" : "#F0B03C", i + 30); foreach (var (x, z) in new[] { (51f, 88f), (84f, 90f), (96, 56) }) Bin(d, V(x, 0, z));
            });
            var done = Done(k, lit, fronts, "Getty gardens"); while (done.MoveNext()) yield return null;
        }
    }
}
