using System;
using UnityEngine;

namespace PocketPet
{
    /// The airports abroad: a glass terminal with doors, check-in halls behind the glass and jet
    /// bridges, a control tower, hangars, the trucks round the jets and the car park in front.
    /// Italy's has a rippling white roof on branching steel columns, Sweden's a flat one on timber beams.
    public partial class Town
    {
        const float EatX0 = -2300, EatX1 = -2000, EatZ0 = -1086, EatZ1 = -1020;

        public static void EuroAirport(Abroad.Land l, Func<float, float, Kit> K, bool north, string paint = null)
        {
            Vector3 P(float x, float y, float z) => l.W(x, y, z);
            var up = Vector3.up;
            var stone = EuroTex.Stone(north ? "#B8B4AE" : "#E6DCCB"); var white = Pt("#E9EBEE", 0.5f); var steel = Pt("#C7CCD3", 0.7f); var dark = Pt("#2A2E34", 0.45f);
            var beam = north ? Look.Wood("#B07F4E") : white; var side = north ? EuroTex.Siding("#B38B5D") : stone; var pane = Pt("#5F7F92", 0.92f); var accent = Pt(paint ?? (north ? "#1E3A5F" : "#0F6E66"), 0.4f);
            var yellow = Pt("#E8C23A", 0.3f); var red = Pt("#B8342B", 0.4f); var glow = Shapes.Glow(Shapes.Hex("#FFF3D6")); var rubber = Pt("#18191A", 0.15f); var paving = EuroTex.Slabs(north ? "#A9A7A2" : "#CFC4B0");
            float top = north ? 11.2f : 12.6f, mid = (EatZ0 + EatZ1) / 2, deep = EatZ1 - EatZ0;

            // ---------- The terminal, ten bays of 30 m ----------
            for (int b = 0; b < 10; b++)
            {
                float x0 = EatX0 + b * 30, x1 = x0 + 30, c = x0 + 15; var k = K(c, mid);
                k.Block(stone, P(c, 0, mid), V(30, 0.12f, deep), 0, 0.5f);
                foreach (int e in new[] { 1, -1 })
                {
                    float z = e > 0 ? EatZ1 - 0.2f : EatZ0 + 0.2f; Vector3 F(float x, float y, float o) => P(c + e * x, y, z + e * o);
                    // The halls behind the glass below, tall panes above, a steel band between the two.
                    k.Quad(HallGlass, F(15, 0.1f, 0), F(15, 7.1f, 0), F(-15, 7.1f, 0), F(-15, 0.1f, 0), Vector2.zero, new Vector2(0, 3.5f), new Vector2(15, 3.5f), new Vector2(15, 0));
                    k.Quad(pane, F(15, 7.1f, 0), F(15, top, 0), F(-15, top, 0), F(-15, 7.1f, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    k.Box(north ? beam : steel, F(0, 7.2f, 0.12f), V(30, 0.45f, 0.35f), 0, 0.5f, true, true); k.Box(steel, F(0, 9.4f, 0.06f), V(30, 0.1f, 0.14f), 0, 0.5f, true, true); k.Box(stone, F(0, 0.28f, 0.1f), V(30, 0.4f, 0.3f), 0, 0.5f);
                    for (int i = 0; i < 10; i++) k.Box(i % 5 == 0 ? beam : steel, F(-15 + i * 3, top / 2, 0.12f), V(i % 5 == 0 ? 0.42f : 0.12f, top, i % 5 == 0 ? 0.5f : 0.26f), 0, 0.5f);
                }

                if (north)
                {
                    // Laminated beams run through under a deep flat roof with a sedum top and skylights.
                    k.Box(EuroTex.Siding("#A87B4C"), P(c, top + 0.5f, mid), V(30, 0.5f, deep + 17), 0, 0.5f, true, true); k.Box(dark, P(c, top + 1, mid), V(30.02f, 0.55f, deep + 17.4f), 0, 0.5f); k.Box(Pt("#6F7F4A", 0.05f), P(c, top + 1.3f, mid), V(30, 0.08f, deep + 14), 0, 0.5f);
                    for (int i = 0; i < 5; i++) k.Box(beam, P(x0 + 3 + i * 6, top + 0.1f, mid), V(0.4f, 0.9f, deep + 16), 0, 0.5f, false, true);
                    for (int i = 0; i < 3; i++) { k.Block(white, P(x0 + 5 + i * 10, top + 1.3f, mid), V(4, 0.7f, 20), 0, 0.5f); k.Block(pane, P(x0 + 5 + i * 10, top + 2, mid), V(3.6f, 0.12f, 19.6f), 0, 0.5f); }
                }
                else
                {
                    // One wave of the roof: a white vault over each bay, ribbed underneath, open glass at its ends.
                    const int N = 10; float z0 = EatZ0 - 6, z1 = EatZ1 + 11;
                    Vector3 R(int i, float z, float lift) { float t = i / (float)N; return P(x0 + t * 30, top + lift + Mathf.Sin(t * Mathf.PI) * 3.6f, z); }
                    for (int i = 0; i < N; i++)
                    {
                        k.Quad(white, R(i, z0, 0.7f), R(i, z1, 0.7f), R(i + 1, z1, 0.7f), R(i + 1, z0, 0.7f), Vector2.zero, new Vector2(0, 20), new Vector2(1.5f, 20), new Vector2(1.5f, 0));
                        k.Quad(white, R(i + 1, z0, 0.2f), R(i + 1, z1, 0.2f), R(i, z1, 0.2f), R(i, z0, 0.2f), Vector2.zero, new Vector2(0, 20), new Vector2(1.5f, 20), new Vector2(1.5f, 0));
                        k.Quad(accent, R(i + 1, z1, 0.2f), R(i + 1, z1, 0.7f), R(i, z1, 0.7f), R(i, z1, 0.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(accent, R(i, z0, 0.2f), R(i, z0, 0.7f), R(i + 1, z0, 0.7f), R(i + 1, z0, 0.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        foreach (int e in new[] { 1, -1 }) { float z = e > 0 ? EatZ1 - 0.2f : EatZ0 + 0.2f; int a = e > 0 ? i + 1 : i, d = e > 0 ? i : i + 1; var u = R(a, z, 0); var v = R(d, z, 0); k.Quad(pane, P(u.x - l.Origin.x, top, z), R(a, z, 0.25f), R(d, z, 0.25f), P(v.x - l.Origin.x, top, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tube(steel, P(u.x - l.Origin.x, top, z + e * 0.1f), R(a, z + e * 0.1f, 0.2f), 0.06f, 4, false); }
                        if (i > 0) k.Tube(steel, R(i, EatZ1, 0.12f), R(i, z1 - 0.3f, 0.12f), 0.09f, 5);
                    }
                }

                // Columns that branch out to carry the roof over the curb.
                // Before the main doors they stand in a pair, so the way out is open.
                foreach (int pair in b == 5 ? new[] { -1, 1 } : new[] { 0 })
                {
                    float fx = x0 + 0.01f + pair * 4.6f, fz = EatZ1 + 8.4f; l.Solid(l.R(fx - 0.5f, fz - 0.5f, fx + 0.5f, fz + 0.5f)); var foot = P(fx, 0.1f, fz); var fork = foot + up * 5.6f;
                    k.Cyl(stone, foot, 0.62f, 0.7f, 12); k.Cyl(beam, foot, 0.34f, 5.7f, 12, true, 0.5f, 0.26f);
                    foreach (var (dx, dz) in new[] { (-7.5f, -5f), (7.5f, -5f), (-6f, 1.4f), (6f, 1.4f) }) { if (pair * dx < 0) continue; float t = Mathf.Abs(dx + pair * 4.6f) / 30; k.Tube(beam, fork, P(fx + dx, north ? top + 0.2f : top + 0.2f + Mathf.Sin(t * Mathf.PI) * 3.6f, EatZ1 + 8.4f + dz), 0.17f, 8, false, 0.1f); }
                }

                // The low glass canopy over the doors, and the doors: sliding glass in a deep steel portal.
                bool way = b == 1 || b == 3 || b == 6 || b == 8;
                if (way) Door(k, c, false);
                int bay = b;
                EuroSwap(l, P(c, 0, EatZ1 + 4), 15, 7, null, (q, p) =>
                {
                    // Curb life: bollards, bins, luggage carts in a row, posters and flight screens on the glass.
                    for (int i = 0; i < 10; i++) { var f = p + V(-13.5f + i * 3, 0.1f, 9); if (Mathf.Abs(f.x - l.Origin.x + 2100) < 12) continue; q.Cyl(steel, f, 0.09f, 0.85f, 10); q.Cyl(yellow, f + up * 0.62f, 0.095f, 0.1f, 10, false); }
                    if (bay != 3 && bay != 4 && bay != 5)
                    {
                        var r = p + V(way ? 6.5f : -3, 0.1f, -2.4f);
                        for (int i = 0; i < 7; i++) { var f = r + V(i * 0.42f, 0, 0); foreach (float dz in new[] { -0.3f, 0.3f }) { q.Tube(steel, f + V(0, 0.22f, dz), f + V(0.95f, 0.22f, dz * 0.7f), 0.018f, 5); q.Tube(steel, f + V(0, 0.22f, dz), f + V(-0.12f, 1.02f, dz), 0.018f, 5); q.Cyl(rubber, f + V(0.05f, 0, dz), 0.08f, 0.07f, 8); } q.Tube(accent, f + V(-0.12f, 1.02f, -0.34f), f + V(-0.12f, 1.02f, 0.34f), 0.03f, 6); q.Box(steel, f + V(0.45f, 0.24f, 0), V(0.9f, 0.02f, 0.5f)); }
                    }
                    foreach (float x in new[] { -9.5f, 9.5f }) { var f = p + V(x, 0.1f, 2.6f); q.Block(dark, f, V(0.5f, 0.95f, 0.5f), 0, 0.5f); q.Box(steel, f + up * 0.98f, V(0.56f, 0.06f, 0.56f)); q.Box(dark, f + V(0, 0.78f, 0.26f), V(0.34f, 0.14f, 0.02f)); }
                    var s = p + V(bay % 2 == 0 ? -11 : 11, 3.2f, -3.7f); q.Box(dark, s, V(3, 1.7f, 0.16f)); q.Box(Pt("#0E2238", 0.7f), s + V(0, 0, 0.09f), V(2.86f, 1.56f, 0.02f));
                    for (int i = 0; i < 8; i++) { float y = 0.62f - i * 0.17f; q.Box(i == 0 ? yellow : white, s + V(0.95f, y, 0.11f), V(0.7f, 0.06f, 0.01f)); q.Box(i == 0 ? yellow : white, s + V(-0.05f, y, 0.11f), V(0.9f - i * 37 % 5 * 0.1f, 0.06f, 0.01f)); q.Box(i == 0 ? yellow : i % 3 == 2 ? red : Pt("#4FB07A", 0.4f), s + V(-1.05f, y, 0.11f), V(0.5f, 0.06f, 0.01f)); }
                });
                if (b % 2 == 0) { EuroBenchAt(l, P(c - 5, 0.1f, EatZ1 + 2.2f), 0, north); EuroBenchAt(l, P(c + 3, 0.1f, EatZ1 + 2.2f), 0, north); }
            }
            Door(K(-2150, mid), -2150, true);

            void Door(Kit k, float x, bool main)
            {
                float w = main ? 9 : 6, h = main ? 4.6f : 3.6f, z = EatZ1; k.Box(steel, P(x, h - 0.15f, z + 1), V(w, 0.3f, 2.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(steel, P(x + e * (w / 2 - 0.12f), h / 2, z + 1), V(0.24f, h, 2.6f), 0, 0.5f); k.Box(accent, P(x, h + 0.25f, z + 2.2f), V(w + 0.3f, 0.7f, 0.2f), 0, 0.5f, true, true);
                k.Box(dark, P(x, h / 2, z + 0.02f), V(w - 0.4f, h - 0.2f, 0.1f)); foreach (int e in new[] { -1, 1 }) { k.Box(pane, P(x + e * w * 0.13f, 1.45f, z + 0.12f), V(w * 0.25f, 2.6f, 0.05f)); k.Box(pane, P(x + e * w * 0.37f, 1.45f, z + 0.08f), V(w * 0.2f, 2.6f, 0.05f)); foreach (float o in new[] { 0.01f, 0.245f }) k.Box(steel, P(x + e * w * o, 1.45f, z + 0.15f), V(0.07f, 2.7f, 0.06f)); }
                k.Box(glow, P(x, h - 0.34f, z + 1), V(w - 1.2f, 0.05f, 0.3f), 0, 0.5f, false, true); k.Box(rubber, P(x, 0.125f, z + 0.9f), V(w - 1, 0.03f, 1.6f)); if (h > 4) k.Box(pane, P(x, 3.6f, z + 0.1f), V(w - 0.6f, 1.2f, 0.06f));
            }

            // End walls: stone or boards in panels, with a band of windows and a tall sign fin.
            foreach (int e in new[] { -1, 1 })
            {
                float x = e < 0 ? EatX0 : EatX1; var k = K(x - e, mid); k.Box(side, P(x, top / 2, mid), V(1, top, deep), 0, 0.5f); k.Box(north ? dark : accent, P(x + e * 0.4f, top + 0.3f, mid), V(0.6f, 0.7f, deep + 0.4f), 0, 0.5f, true, true);
                for (int i = 0; i < 10; i++) { float z = EatZ0 + 3.3f + i * 6.6f; k.Box(steel, P(x + e * 0.52f, 7.4f, z), V(0.1f, 3.6f, 4.4f), 0, 0.5f, true, true); k.Box(pane, P(x + e * 0.56f, 7.4f, z), V(0.1f, 3.3f, 4.1f), 0, 0.5f); k.Box(steel, P(x + e * 0.6f, 7.4f, z), V(0.08f, 3.3f, 0.08f)); k.Box(stone, P(x + e * 0.55f, 2.4f, z + 3.3f), V(0.3f, 4.8f, 0.5f), 0, 0.5f); }
            }

            // ---------- Airside ----------
            string[] fleet = { "#0F6E66", "#C8372D", "#1D3F8A", "#5E3FA8" };
            for (int g = 0; g < 5; g++)
            {
                float gx = -2270 + g * 60; var k = K(gx, -1110);
                // Yellow lead-in line, stop bars, the red box to stay out of.
                k.Box(yellow, P(gx, 0.03f, -1150), V(0.3f, 0.01f, 86), 0, 0.5f); for (int i = 0; i < 3; i++) k.Box(yellow, P(gx, 0.03f, -1112 - i * 3), V(4, 0.01f, 0.25f)); foreach (int e in new[] { -1, 1 }) k.Box(red, P(gx + e * 22, 0.03f, -1132), V(0.25f, 0.01f, 46)); k.Box(red, P(gx, 0.03f, -1109), V(44, 0.01f, 0.25f));
                // The jet bridge: a rotunda on a column, a ribbed tunnel in two lengths on wheels, the hood at the door.
                var r = P(gx - 11, 4.9f, EatZ0 - 6); var hood = P(gx - 3.9f, 4.4f, -1119.4f); var way = hood - r; var turn = Quaternion.LookRotation(way); var half = Vector3.Lerp(r, hood, 0.52f);
                k.Box(white, P(gx - 11, 4.9f, EatZ0 - 2.2f), V(3, 3, 5), 0, 0.5f, true, true); k.Cyl(stone, P(gx - 11, 0, EatZ0 - 6), 0.9f, 3.3f, 14); k.Cyl(white, P(gx - 11, 3.3f, EatZ0 - 6), 2.4f, 3.3f, 16, true, 0.5f, 2.4f); k.Cyl(accent, P(gx - 11, 6.6f, EatZ0 - 6), 2.5f, 0.35f, 16);
                k.Box(white, (r + half) / 2, V(2.7f, 2.8f, (half - r).magnitude + 0.6f), turn, Vector2.one * 0.5f, true, true); k.Box(steel, (half + hood) / 2, V(3.1f, 3.2f, (hood - half).magnitude), turn, Vector2.one * 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { k.Box(pane, (r + half) / 2 + turn * V(e * 1.36f, 0.3f, 0), V(0.04f, 1.1f, (half - r).magnitude - 1), turn, Vector2.one * 0.5f); k.Box(accent, (half + hood) / 2 + turn * V(e * 1.57f, -0.9f, 0), V(0.04f, 0.4f, (hood - half).magnitude - 0.4f), turn, Vector2.one * 0.5f); for (int i = 0; i < 9; i++) k.Box(white, Vector3.Lerp(half, hood, (i + 0.5f) / 9) + turn * V(e * 1.6f, 0.25f, 0), V(0.08f, 2.4f, 0.16f), turn, Vector2.one * 0.5f); }
                k.Box(white, hood + V(0.2f, 0, 0), V(3, 3.3f, 3.6f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(dark, hood + V(1.75f + i * 0.09f, 0.05f, 0), V(0.05f, 3.1f - i * 0.1f, 3.3f - i * 0.1f), 0, 0.5f, true, true); k.Box(pane, hood + V(0, 0.4f, 1.82f), V(1.8f, 1.1f, 0.05f));
                var leg = Vector3.Lerp(half, hood, 0.6f); var ground = V(leg.x, 0, leg.z); foreach (int e in new[] { -1, 1 }) { k.Box(steel, ground + turn * V(e * 1.9f, 0, 0) + up * 2.1f, V(0.35f, 3.6f, 0.35f)); k.Tube(rubber, ground + turn * V(e * 1.5f, 0, 0) + up * 0.55f, ground + turn * V(e * 2.1f, 0, 0) + up * 0.55f, 0.55f, 14); k.Tube(yellow, ground + turn * V(e * 1.46f, 0, 0) + up * 0.55f, ground + turn * V(e * 2.14f, 0, 0) + up * 0.55f, 0.25f, 10); } k.Box(yellow, ground + up * 1.2f, V(4.2f, 0.3f, 0.4f), turn, Vector2.one * 0.5f, true, true);
                l.Solid(l.R(gx - 11.9f, EatZ0 - 6.9f, gx - 10.1f, EatZ0 - 5.1f)); for (int i = -2; i <= 2; i++) { var foot = ground + turn * V(i * 0.95f, 0, 0); l.Solid(new Rect(foot.x - 0.5f, foot.z - 0.5f, 1, 1)); }
                // The gate number on a mast.
                k.Cyl(steel, P(gx + 5, 0, EatZ0 - 5), 0.12f, 6, 8); k.Block(yellow, P(gx + 5, 5.2f, EatZ0 - 5), V(1.6f, 1.6f, 0.2f)); k.Block(dark, P(gx + 5, 5.3f, EatZ0 - 5.02f), V(1.4f, 1.4f, 0.2f)); Jet.Letters(l.Root, V(l.W(gx + 5, 0, 0).x, 6, l.W(0, 0, EatZ0 - 5.16f).z), 180, (north ? "A" : "B") + (g + 1), "#F2C230", 1.4f, 1.2f);
                int s = g;
                // Trucks round the jet: a tug with bag carts, a tanker, a stairs truck, cones and chocks.
                EuroSwap(l, P(gx + 13, 0, -1112), 10, 4, (q, p) => { q.Box(yellow, p + V(-6, 0.8f, 0), V(2.6f, 1.3f, 1.5f)); for (int i = 0; i < 3; i++) q.Box(steel, p + V(-2.4f + i * 3.2f, 1, 0), V(2.6f, 1.5f, 1.5f)); },
                    (q, p) =>
                    {
                        void Wheel(Vector3 a, float w) { foreach (int e in new[] { -1, 1 }) q.Tube(rubber, a + V(0, w, e * 0.62f), a + V(0, w, e * 0.8f), w, 12); }
                        q.Box(yellow, p + V(-6, 0.62f, 0), V(2.6f, 0.6f, 1.5f)); q.Box(yellow, p + V(-5.1f, 1.05f, 0), V(0.8f, 0.4f, 1.4f)); q.Box(dark, p + V(-6.2f, 1.05f, 0), V(0.7f, 0.5f, 1.1f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) q.Tube(dark, p + V(-6.1f + f * 0.9f, 0.9f, e * 0.66f), p + V(-6.1f + f * 0.8f, 2, e * 0.62f), 0.035f, 5); q.Box(white, p + V(-6.1f, 2.05f, 0), V(2, 0.08f, 1.5f)); q.Cyl(Shapes.Glow(Shapes.Hex("#FFA23A")), p + V(-6.1f, 2.1f, 0), 0.09f, 0.16f, 8); Wheel(p + V(-6.9f, 0, 0), 0.32f); Wheel(p + V(-5.2f, 0, 0), 0.32f);
                        for (int i = 0; i < 3; i++)
                        {
                            var c = p + V(-2.4f + i * 3.2f, 0, 0); q.Box(steel, c + up * 0.5f, V(2.6f, 0.12f, 1.5f)); q.Tube(dark, c + V(-1.3f, 0.45f, 0), c + V(-1.95f, 0.45f, 0), 0.04f, 5); Wheel(c + V(-0.85f, 0, 0), 0.2f); Wheel(c + V(0.85f, 0, 0), 0.2f); q.Box(steel, c + V(0, 2, 0), V(2.6f, 0.06f, 1.5f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) q.Tube(steel, c + V(e * 1.27f, 0.5f, f * 0.72f), c + V(e * 1.27f, 2, f * 0.72f), 0.03f, 5);
                            for (int j = 0; j < 9; j++) { var bag = Pt(new[] { "#7A2E2A", "#2E4A6B", "#3A3A3E", "#8A6B3E", "#4F6B4A", "#A84E6B" }[(i * 5 + j + s) % 6], 0.35f); var o = c + V(-0.85f + j % 3 * 0.84f, 0.76f + j / 3 * 0.38f, (j * 7 % 3 - 1) * 0.12f); q.Box(bag, o, V(0.72f, 0.36f, 0.95f), j * 5 % 9, 0.5f); q.Box(dark, o + V(0, 0, 0.5f), V(0.24f, 0.04f, 0.05f)); }
                        }
                        for (int i = 0; i < 6; i++) { var c = p + V(-9 + i * 3.4f, 0, -4.4f); q.Box(dark, c + up * 0.02f, V(0.4f, 0.04f, 0.4f)); q.Cyl(Pt("#E8622A", 0.3f), c + up * 0.04f, 0.15f, 0.62f, 10, true, 0.5f, 0.03f); q.Cyl(white, c + up * 0.3f, 0.1f, 0.1f, 10, false, 0.5f, 0.085f); }
                    });
                EuroSwap(l, P(gx + 14, 0, -1144), 6, 5, (q, p) => { q.Tube(white, p + V(0, 2, -3), p + V(0, 2, 3), 1.2f, 8); q.Box(Pt(fleet[s % 4], 0.5f), p + V(0, 1.4f, 4.4f), V(2.4f, 2.2f, 2)); },
                    (q, p) =>
                    {
                        var paint = Pt(fleet[s % 4], 0.5f); q.Tube(white, p + V(0, 2, -3.4f), p + V(0, 2, 3), 1.2f, 20); foreach (float z in new[] { -2.6f, -0.8f, 1, 2.6f }) q.Tube(steel, p + V(0, 2, z - 0.05f), p + V(0, 2, z + 0.05f), 1.23f, 20, false); q.Box(paint, p + V(0, 2, 0), V(2.44f, 0.35f, 6)); q.Box(dark, p + V(0, 0.75f, 0), V(1, 0.3f, 9.6f)); q.Box(steel, p + V(0, 3.24f, 0), V(0.7f, 0.05f, 5.8f)); foreach (float z in new[] { -2f, 0, 2 }) q.Cyl(steel, p + V(0, 3.24f, z), 0.28f, 0.16f, 12);
                        q.Box(paint, p + V(0, 1.5f, 4.4f), V(2.4f, 1.5f, 2)); q.Box(paint, p + V(0, 2.5f, 4.2f), V(2.3f, 0.7f, 1.5f)); q.Box(dark, p + V(0, 2.42f, 4.97f), V(2, 0.75f, 0.08f)); foreach (int e in new[] { -1, 1 }) { q.Box(dark, p + V(e * 1.17f, 2.42f, 4.2f), V(0.05f, 0.6f, 1.1f)); q.Box(glow, p + V(e * 0.85f, 1.1f, 5.42f), V(0.35f, 0.22f, 0.05f)); foreach (float z in new[] { -3f, -1.9f, 4.2f }) { q.Tube(rubber, p + V(e * 0.8f, 0.5f, z), p + V(e * 1.18f, 0.5f, z), 0.5f, 14); q.Tube(steel, p + V(e * 1.1f, 0.5f, z), p + V(e * 1.2f, 0.5f, z), 0.24f, 10); } }
                        for (int i = 0; i < 6; i++) q.Tube(steel, p + V(-0.3f, 0.7f + i * 0.45f, -3.7f), p + V(0.3f, 0.7f + i * 0.45f, -3.7f), 0.025f, 5); foreach (int e in new[] { -1, 1 }) q.Tube(steel, p + V(e * 0.3f, 0.6f, -3.7f), p + V(e * 0.3f, 3.5f, -3.6f), 0.03f, 5);
                    });
                l.Solid(l.R(gx + 12.6f, -1149, gx + 15.4f, -1138));
            }
            // Tall light masts along the apron.
            for (int i = 0; i < 6; i++)
            {
                float x = -2300 + i * 60; var k = K(x, -1096); k.Cyl(stone, P(x, 0, -1096), 0.7f, 0.6f, 12); k.Cyl(steel, P(x, 0.5f, -1096), 0.32f, 23, 10, true, 0.5f, 0.16f); k.Cyl(steel, P(x, 22.6f, -1096), 1.5f, 0.12f, 12);
                for (int j = 0; j < 8; j++) { float a = j * Mathf.PI / 4; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Box(dark, P(x, 22.3f, -1096) + o * 1.5f, V(0.6f, 0.45f, 0.3f), Quaternion.LookRotation(o + Vector3.down * 0.8f), Vector2.one * 0.5f, true, true); k.Box(glow, P(x, 22.3f, -1096) + (o + Vector3.down * 0.8f).normalized * 0.17f + o * 1.5f, V(0.5f, 0.36f, 0.02f), Quaternion.LookRotation(o + Vector3.down * 0.8f), Vector2.one * 0.5f); }
                l.Solid(l.R(x - 0.7f, -1096.7f, x + 0.7f, -1095.3f));
            }

            // ---------- The tower ----------
            {
                var k = K(-1880, -1120); var t = P(-1880, 0, -1120); Vector3 A(float a, float r, float y) => t + V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                k.Block(stone, t, V(16, 5, 12), 0, 0.5f); k.Block(dark, t + up * 5, V(16.4f, 0.35f, 12.4f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { k.Box(steel, t + V(-6 + i * 3, 2.9f, e * 6.02f), V(1.9f, 2, 0.1f)); k.Box(pane, t + V(-6 + i * 3, 2.9f, e * 6.06f), V(1.7f, 1.8f, 0.1f)); }
                k.Cyl(stone, t, 3.7f, 34, 20, false, 0.5f, 2.9f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Tube(north ? beam : accent, A(a, 3.75f, 5), A(a, 2.95f, 33.4f), 0.16f, 6, false); k.Tube(white, A(a, 3, 29.6f), A(a, 6.5f, 34), 0.2f, 6, false); } for (int i = 0; i < 6; i++) { float a = 0.4f + i * 0.35f, y = 8 + i * 4; k.Box(pane, A(a, 3.72f - y * 0.023f, y), V(0.2f, 1.7f, 0.9f), -a * Mathf.Rad2Deg); }
                k.Cyl(white, t + up * 32.6f, 3, 1.4f, 20, false, 0.5f, 7); k.Cyl(steel, t + up * 34, 8, 0.25f, 24); k.Cyl(white, t + up * 34.2f, 5.7f, 1, 16, false, 0.5f, 5.9f); k.Cyl(pane, t + up * 35.2f, 5.8f, 3.4f, 16, false, 0.5f, 6.8f); k.Cyl(dark, t + up * 38.6f, 7.6f, 0.9f, 16, true, 0.5f, 7.2f); k.Cyl(accent, t + up * 39.5f, 4.6f, 1.3f, 16); k.Cyl(steel, t + up * 40.8f, 0.16f, 7, 7, true, 0.5f, 0.05f);
                for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * Mathf.PI / 8, n = a + Mathf.PI / 8; k.Tube(white, A(a, 5.85f, 35.1f), A(a, 6.85f, 38.7f), 0.08f, 5, false); foreach (float y in new[] { 34.75f, 35.25f }) k.Tube(steel, A(a, 7.85f, y), A(n, 7.85f, y), 0.035f, 4, false); k.Tube(steel, A(a, 7.85f, 34.2f), A(a, 7.85f, 35.25f), 0.035f, 4, false); }
                k.Cyl(steel, t + V(2.6f, 40.8f, 0), 0.12f, 1.6f, 7); k.Box(red, t + V(2.6f, 42.6f, 0), V(3.4f, 0.8f, 0.2f), 24); k.Dome(white, t + V(-2.2f, 40.8f, 1), 1.1f, 1.7f, 12, 5); k.Cyl(Shapes.Glow(Shapes.Hex("#FF4A3A")), t + up * 47.8f, 0.14f, 0.25f, 7);
                k.Box(dark, t + V(0, 1.3f, 6.06f), V(1.6f, 2.5f, 0.12f)); k.Box(steel, t + V(0, 2.9f, 6.9f), V(2.6f, 0.12f, 1.8f), 0, 0.5f, true, true);
                l.Solid(l.R(-1888, -1126, -1872, -1114));
            }

            // ---------- Hangars ----------
            for (int h = 0; h < 2; h++)
            {
                float hx = -2560 + h * 90; var k = K(hx, -1150); var tin = EuroTex.Siding(h == 0 ? "#C9CDD3" : "#B9C4C6"); var door = Pt(h == 0 ? "#5E6670" : north ? "#24406E" : "#0F6E66", 0.45f); const int N = 12;
                k.Block(tin, P(hx, 0, -1150), V(70, 12, 50), 0, 0.5f, false); Vector3 C(int i, float z, float o) { float a = Mathf.PI * i / N; return P(hx - Mathf.Cos(a) * (35.6f + o), 12 + Mathf.Sin(a) * (8 + o), z); }
                for (int i = 0; i < N; i++)
                {
                    k.Quad(steel, C(i, -1176, 0), C(i, -1124, 0), C(i + 1, -1124, 0), C(i + 1, -1176, 0), Vector2.zero, new Vector2(0, 26), new Vector2(3, 26), new Vector2(3, 0));
                    foreach (int e in new[] { -1, 1 }) { float z = -1150 + e * 25; var hub = P(hx, 12, z); if (e > 0) k.Tri(tin, C(i + 1, z, 0), C(i, z, 0), hub, Vector2.zero, Vector2.right, Vector2.up); else k.Tri(tin, C(i, z, 0), C(i + 1, z, 0), hub, Vector2.zero, Vector2.right, Vector2.up); k.Tube(white, C(i, z + e, 0.05f), C(i + 1, z + e, 0.05f), 0.22f, 5, false); }
                    if (i > 0) for (int j = 0; j < 5; j++) k.Tube(white, C(i, -1174 + j * 12, 0.08f), C(i + 1, -1174 + j * 12, 0.08f), 0.08f, 4, false);
                }
                // Six sliding doors with ribs, windows in a row and a wicket, on a rail that runs past the walls.
                for (int i = 0; i < 6; i++) { float x = hx - 25 + i * 10, z = -1175.2f - i % 2 * 0.25f; k.Box(door, P(x, 5.6f, z), V(9.9f, 11, 0.22f), 0, 0.5f); for (int j = 0; j < 5; j++) k.Box(steel, P(x - 4.6f + j * 2.3f, 5.6f, z - 0.14f), V(0.14f, 11, 0.1f)); foreach (float y in new[] { 0.5f, 5.4f, 10.8f }) k.Box(steel, P(x, y, z - 0.14f), V(9.8f, 0.14f, 0.08f)); for (int j = 0; j < 4; j++) k.Box(pane, P(x - 3.45f + j * 2.3f, 8, z - 0.13f), V(1.7f, 1.6f, 0.06f)); }
                k.Box(dark, P(hx, 11.4f, -1175.6f), V(74, 0.4f, 0.9f), 0, 0.5f, true, true); k.Box(yellow, P(hx + 5, 1.2f, -1175.5f), V(1, 2.1f, 0.06f)); Jet.Letters(l.Root, l.W(hx, 15.2f, -1175.2f) - l.Root.position, 180, "HANGAR " + (h + 1), "#2A2E34", 30, 2.6f);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float z = -1171 + i * 8.4f; k.Box(steel, P(hx + e * 35.05f, 8.4f, z), V(0.12f, 2.2f, 5)); k.Box(pane, P(hx + e * 35.1f, 8.4f, z), V(0.12f, 1.9f, 4.7f)); k.Box(steel, P(hx + e * 35.15f, 6, z + 4.2f), V(0.4f, 12, 0.3f)); }
                // The office along its south side, oil drums and a trolley.
                k.Block(side, P(hx, 0, -1121.6f), V(30, 4, 6.8f), 0, 0.5f); k.Block(dark, P(hx, 4, -1121.6f), V(30.6f, 0.3f, 7.4f), 0, 0.5f); for (int i = 0; i < 7; i++) if (i != 3) { k.Box(white, P(hx - 12 + i * 4, 2.1f, -1118.18f), V(2.6f, 1.8f, 0.1f)); k.Box(pane, P(hx - 12 + i * 4, 2.1f, -1118.14f), V(2.3f, 1.5f, 0.1f)); } k.Box(accent, P(hx, 1.2f, -1118.14f), V(1.2f, 2.4f, 0.12f)); l.Solid(l.R(hx - 15, -1125, hx + 15, -1118));
                for (int i = 0; i < 7; i++) { var d = P(hx + 18 + i % 4 * 0.75f, 0, -1122 + i / 4 * 0.75f); k.Cyl(i % 3 == 0 ? red : door, d, 0.31f, 0.92f, 12); foreach (float y in new[] { 0.3f, 0.6f }) k.Cyl(steel, d + up * y, 0.325f, 0.03f, 12, false); }
            }
            // The windsock by the runway, and the signs along the taxiway.
            {
                var k = K(-2420, -1218); var w = P(-2420, 0, -1218); k.Cyl(steel, w, 0.1f, 7, 8); for (int i = 0; i < 5; i++) k.Tube(i % 2 == 0 ? Pt("#E8622A", 0.1f) : white, w + V(i * 0.8f, 6.8f - i * i * 0.05f, i * 0.2f), w + V(i * 0.8f + 0.8f, 6.8f - (i + 1) * (i + 1) * 0.05f, i * 0.2f + 0.2f), 0.5f - i * 0.06f, 12, false, 0.44f - i * 0.06f);
                for (int i = 0; i < 6; i++) { float x = -2600 + i * 160; var q = K(x, -1190); q.Block(dark, P(x, 0, -1190), V(2.6f, 0.9f, 0.3f)); q.Box(yellow, P(x, 0.5f, -1190.17f), V(2.4f, 0.7f, 0.02f)); q.Box(dark, P(x - 0.5f, 0.5f, -1190.19f), V(0.5f, 0.4f, 0.01f)); q.Box(dark, P(x + 0.4f, 0.5f, -1190.19f), V(0.8f, 0.08f, 0.01f)); }
            }

            // The fence between the street and the apron: posts, rails, close wires and barbs on top.
            foreach (var (f0, f1) in new[] { (-2420f, EatX0), (EatX1, -1880f) })
                for (float x = f0; x < f1; x += 20)
                {
                    float w = Mathf.Min(20, f1 - x); var k = K(x + w / 2, -1088);
                    foreach (float y in new[] { 0.15f, 1.3f, 2.4f }) k.Box(steel, P(x + w / 2, y, -1088), V(w, 0.06f, 0.06f));
                    for (int i = 0; i < 7; i++) k.Box(steel, P(x + w / 2, 0.32f + i * 0.31f, -1088), V(w, 0.014f, 0.014f));
                    for (int i = 0; i < 2; i++) k.Box(steel, P(x + w / 2, 2.6f + i * 0.16f, -1087.9f + i * 0.12f), V(w, 0.014f, 0.014f));
                    for (float p = 0; p < w; p += 2.5f) { k.Box(steel, P(x + p, 1.25f, -1088), V(0.09f, 2.5f, 0.09f)); k.Tube(steel, P(x + p, 2.45f, -1088), P(x + p, 2.8f, -1087.75f), 0.03f, 4); }
                }

            // ---------- The curb and the car park ----------
            for (int b = 0; b < 12; b++) { float x = -2330 + b * 30; var k = K(x + 15, -1008); k.Ground(paving, l.R(x, EatZ1 + 0.1f, x + 30, -1006.4f), 0.105f, 0.5f); k.Box(stone, P(x + 15, 0.07f, -1006.15f), V(30, 0.16f, 0.4f), 0, 0.5f); for (int i = 0; i < 3; i++) k.Box(yellow, P(x + 5 + i * 10, 0.025f, -1005.4f), V(6, 0.01f, 0.18f)); }
            for (int i = 0; i < 9; i++) for (int s = 0; s < 6; s++) if (i % 3 == 1) K(-2390 + i * 60, -1000).Box(white, P(-2390 + i * 60, 0.03f, -1005 + s * 2), V(4, 0.01f, 1), 0, 0.5f);
            for (float x = -2372; x < -1905; x += 48)
            {
                if (x > -2184 && x < -2116) continue;   // the road out
                // Islands with trees and lamps between the rows of cars.
                var k = K(x, -960); k.Block(stone, P(x, 0, -960), V(30, 0.16f, 4), 0, 0.5f); k.Box(Pt(north ? "#5F7F45" : "#7F8F4A", 0.05f), P(x, 0.17f, -960), V(29.4f, 0.05f, 3.4f)); 
                for (int i = 0; i < 3; i++) { EuroTree(l, P(x - 10 + i * 10, 0.15f, -960), north ? EuroPlant.Birch : EuroPlant.Umbrella, north ? 8 : 8.5f); l.Solid(l.R(x - 10.3f + i * 10, -960.3f, x - 9.7f + i * 10, -959.7f)); } for (int i = 0; i < 4; i++) EuroTree(l, P(x - 13 + i * 8.6f, 0.15f, -960), north ? EuroPlant.Bush : EuroPlant.Oleander, 1.3f); EuroLamp(l, P(x + 19, 0, -960), north ? 2 : 1);
            }
        }
    }
}
