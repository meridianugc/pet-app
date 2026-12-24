using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Silver Bay's edge: the river and its walls, the port, the two bridges, and Cliff Ridge with
    /// the tunnel through it.
    public partial class Town
    {
        // ---------- The river ----------

        void River()
        {
            float zEnd = NorthZ + 1; var bed = Rect.MinMaxRect(RiverW, SandEdge, RiverE, zEnd); Look.Ground(root, bed, RiverY, Surf.Water("#2B6478", 0.35f), "River"); Look.Ground(root, bed, RiverY - 1.2f, Pt("#2B4F5C", 0.2f), "River bed"); Map.Add((Rect.MinMaxRect(RiverW, SandEdge, RiverE, zEnd), MapWater, 2));
            var wall = Sf("ashlar", "#A39B8B"); var cap = Sf("ashlar", "#CFC8B8"); var iron = Pt("#2F353B", 0.5f); var weed = Pt("#3E4A36", 0.15f);
            // In lengths, so what's behind you isn't drawn.
            for (float z0 = SandEdge; z0 < zEnd; z0 += 120)
            {
                float z1 = Mathf.Min(z0 + 120, zEnd), mid = (z0 + z1) / 2, len = z1 - z0; var k = new Kit { Chart = true };
                foreach (int e in new[] { -1, 1 })
                {
                    float x = e < 0 ? RiverW : RiverE; k.Box(wall, V(x, (RiverY - 1.4f) / 2, mid), V(0.8f, -RiverY + 1.4f, len)); foreach (var (a, b) in BayBetween(z0, z1)) k.Box(cap, V(x, 0.1f, (a + b) / 2), V(1.2f, 0.2f, b - a), 0, 0.5f, true, true); k.Box(weed, V(x - e * 0.41f, RiverY + 0.12f, mid), V(0.02f, 0.3f, len));
                    float rx = x + e * 0.3f; bool rail = z1 < World.yMax + 1 || z0 < World.yMax; if (!rail) continue;
                    for (float z = z0 + 1.5f; z < z1; z += 3) { if (BayRiverGap(z)) continue; k.Box(iron, V(rx, 0.7f, z), V(0.1f, 1.0f, 0.1f)); k.Dome(iron, V(rx, 1.2f, z), 0.075f, 0.1f, 7, 2); foreach (float y in new[] { 0.45f, 0.8f, 1.12f }) k.Box(iron, V(rx, y, z), V(y > 1 ? 0.09f : 0.035f, 0.045f, 3.0f), 0, 0.5f, true, true); if (Mathf.RoundToInt(z / 3) % 4 == 0) { k.Box(wall, V(x - e * 0.5f, -0.55f, z), V(0.5f, 1.5f, 0.9f)); k.Ring(iron, V(x - e * 0.8f, -0.4f, z), 0.2f, 0.06f, 10); } }
                }
                k.Build(root, "River wall", true, true);
            }
            RiverMouths(zEnd, wall, cap, iron);
            float bh = 6 + Sidewalk + 0.3f, th = 5 + Sidewalk + 0.3f, ch = 4.5f + Sidewalk + 0.3f;   // the water can't be walked on, except over the bridges
            Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, SandEdge - 900, RiverE + 0.5f, CoastZ - ch)); Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, CoastZ + ch, RiverE + 0.5f, BridgeZ - bh)); Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, BridgeZ + bh, RiverE + 0.5f, TunnelZ - th)); Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, TunnelZ + th, RiverE + 0.5f, World.yMax));
            Pins.Add((new Vector2((RiverW + RiverE) / 2, 160), MapWater, "Silver River")); BayQuay(); BayRiverwalk();
        }
        /// Where the river goes underground: a stone wall across it with a row of arches, a rail on top,
        /// and the airport's meadow above.
        void RiverMouths(float z, Material wall, Material cap, Material iron)
        {
            const int N = 10; float w = (RiverE - RiverW) / N, span = w * 0.74f, bottom = RiverY - 1.4f, rise = 0.88f; var k = new Kit { Chart = true }; var dark = Pt("#0B0E10", 0.05f);
            k.Box(dark, V((RiverW + RiverE) / 2, bottom / 2, z + 0.9f), V(RiverE - RiverW, -bottom, 0.2f));
            k.Box(cap, V((RiverW + RiverE) / 2, 0.05f, z), V(RiverE - RiverW, 0.3f, 1.3f), 0, 0.5f, true, true);
            for (int i = 0; i <= N; i++) { float x = RiverW + i * w; k.Box(wall, V(x, bottom / 2, z), V(w - span, -bottom, 0.9f)); k.Box(cap, V(x, RiverY + 0.1f, z - 0.7f), V(w - span + 0.5f, 0.9f, 0.8f), 0, 0.5f, true, true); }
            for (int i = 0; i < N; i++)
            {
                float cx = RiverW + (i + 0.5f) * w; const int S = 22;
                for (int j = 0; j < S; j++)
                {
                    float x0 = -span / 2 + span * j / S, xm = x0 + span / S / 2, u = xm / (span / 2), under = RiverY + rise * Mathf.Sqrt(Mathf.Max(0, 1 - u * u));
                    k.Box(wall, V(cx + xm, under / 2, z), V(span / S + 0.01f, -under, 0.9f));
                }
                for (int j = 0; j < 17; j++)
                {
                    float a = Mathf.PI * (j + 0.5f) / 17; k.Box(cap, V(cx + Mathf.Cos(a) * (span / 2), RiverY + Mathf.Sin(a) * rise, z - 0.5f), V(j == 8 ? 0.6f : 0.42f, j == 8 ? 0.75f : 0.42f, 0.2f), Quaternion.Euler(0, 0, Mathf.Atan2(Mathf.Sin(a) * span / 2, Mathf.Cos(a) * rise) * Mathf.Rad2Deg - 90), Vector2.one * 0.5f, true, true);
                }
            }
            for (float x = RiverW + 1.5f; x < RiverE; x += 3) { k.Box(iron, V(x, 0.7f, z), V(0.1f, 1.0f, 0.1f)); foreach (float y in new[] { 0.45f, 0.8f, 1.12f }) k.Box(iron, V(x, y, z), V(3, 0.045f, y > 1 ? 0.09f : 0.035f), 0, 0.5f, true, true); }
            k.Build(root, "River wall", true, true);
        }
        /// The stretches of river wall that no bridge crosses.
        static IEnumerable<(float a, float b)> BayBetween(float z0, float z1)
        {
            float at = z0; foreach (var (z, half) in new[] { (CoastZ, 4.5f + Sidewalk + 0.4f), (BridgeZ, 6 + Sidewalk + 0.4f), (TunnelZ, 5 + Sidewalk + 0.4f) }) { if (z + half <= at || z - half >= z1) continue; if (z - half > at) yield return (at, z - half); at = z + half; }
            if (at < z1) yield return (at, z1);
        }
        static bool BayRiverGap(float z) => Mathf.Abs(z - BridgeZ) < 9 || Mathf.Abs(z - TunnelZ) < 8 || Mathf.Abs(z - CoastZ) < 8;

        /// The walk along the east bank: a paved path under trees, lamps, benches looking at the water.
        void BayRiverwalk()
        {
            foreach (var (a, c) in new[] { (-118f, TunnelZ - 9), (TunnelZ + 9, 296f) })
            {
                var area = Rect.MinMaxRect(RiverE + 0.8f, a, RiverE + 11, c); var g = new Kit(); g.Ground(Sf("slabs", "#C6BEAE"), Rect.MinMaxRect(RiverE + 0.6f, a, RiverE + 5.4f, c), 0.03f); g.Build(root, "Riverwalk", false, true); var f = OpenBay(area); int n = 0;
                for (float z = a + 5; z < c - 3; z += 13, n++) { if (z < -99) continue;   // I-10 passes over here
                    var at = V(RiverE + 8.2f, 0, z); Plant(at, 3.6f, 7 + n % 2, n); Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f)); }
                for (float z0 = a; z0 < c; z0 += 40)
                {
                    float from = z0, to = Mathf.Min(z0 + 40, c); f.Details.Add(k =>
                    {
                        var iron = Pt("#2B2E33", 0.5f); var wood = Sf("timber", "#8A6142"); int i = 0;
                        for (float z = from + 5; z < to - 3; z += 13, i++)
                        {
                            var p = new Pen(k, RiverE + 4.7f, z + 4, 270); foreach (int e in new[] { -1, 1 }) { p.Box(iron, e * 0.85f, 0.22f, 0, 0.07f, 0.44f, 0.5f); p.Box(iron, e * 0.85f, 0.7f, 0.26f, 0.06f, 0.5f, 0.06f); } for (int s = 0; s < 4; s++) p.Box(wood, 0, 0.46f, -0.18f + s * 0.13f, 2.0f, 0.04f, 0.1f, true); for (int s = 0; s < 3; s++) p.Box(wood, 0, 0.64f + s * 0.14f, 0.27f, 2.0f, 0.1f, 0.035f, true);
                            var l = V(RiverE + 5.2f, 0, z + 9.5f); k.Cyl(iron, l, 0.14f, 0.4f, 10); k.Cyl(iron, l, 0.05f, 3.3f, 8); k.Dome(Shapes.Glow(Shapes.Hex("#FFE9BE")), l + Vector3.up * 3.3f, 0.2f, 0.32f, 12, 4); k.Cyl(iron, l + Vector3.up * 3.62f, 0.12f, 0.12f, 10); k.Box(Pt("#2F5D4A", 0.4f), V(RiverE + 5.1f, 0.5f, z + 6.2f), V(0.5f, 0.95f, 0.5f)); k.Box(iron, V(RiverE + 5.1f, 1.0f, z + 6.2f), V(0.56f, 0.08f, 0.56f)); for (int s = 0; s < 4; s++) BayShrub(k, V(RiverE + 6.6f + s % 2, 0, z + 2 + s * 2.6f), 0.5f, i * 4 + s);
                        }
                    });
                }
                CloseFronts(f, new Kit { Chart = true }, "Riverwalk things");
            }
        }

        // ---------- The port ----------

        /// The quay south of the Bay Bridge: two cranes on rails, and a ship under them.
        void BayQuay()
        {
            var k = new Kit { Chart = true }; const float x0 = 851, z0 = -379, z1 = -311; var conc = Sf("concrete", "#9C978B"); var iron = Pt("#2B2E33", 0.45f); var yellow = Pt("#E2A51E", 0.4f); float w = RiverE - x0;
            k.Box(conc, V(x0 + w / 2, -0.35f, (z0 + z1) / 2), V(w, 0.9f, z1 - z0), 0, 0.5f, true, true); k.Box(yellow, V(x0 + 0.5f, 0.11f, (z0 + z1) / 2), V(0.35f, 0.02f, z1 - z0)); foreach (float rx in new[] { x0 + 3, x0 + 23 }) foreach (float d in new[] { -0.35f, 0.35f }) k.Box(Pt("#6B6F74", 0.6f), V(rx + d, 0.12f, (z0 + z1) / 2), V(0.08f, 0.06f, z1 - z0));
            for (float z = z0 + 2; z < z1; z += 5) { k.Cyl(conc, V(x0 + 0.8f, RiverY - 1.2f, z), 0.45f, 1.9f, 10); k.Cyl(iron, V(x0 + 0.9f, 0.1f, z + 1.5f), 0.24f, 0.42f, 12, true, 0.5f, 0.3f); k.Tube(Pt("#17181A", 0.15f), V(x0 - 0.35f, -0.4f, z - 0.5f), V(x0 - 0.35f, -0.4f, z + 0.5f), 0.4f, 12); }
            BayPortCrane(k, V(x0 + 13, 0.1f, -329), "#C8402F"); BayPortCrane(k, V(x0 + 13, 0.1f, -362), "#2D5FA8"); BayShip(k, V(837, 0, -345));
            var go = k.Build(root, "Quay, cranes and ship", true, true); Sightline.Add(go); Map.Add((Rect.MinMaxRect(x0, z0, RiverE, z1), MapLot, 3)); Map.Add((new Rect(828, -377, 18, 64), Shapes.Hex("#8A3B33"), 3));
        }

        /// A ship-to-shore crane: four legs on wheels, braced, a boom out over the water with its trolley.
        static void BayPortCrane(Kit k, Vector3 at, string hex)
        {
            var m = Pt(hex, 0.45f); var white = Pt("#EDEBE4", 0.4f); var dark = Pt("#26282B", 0.45f); var steel = Pt("#9BA1A6", 0.6f); Vector3 P(float x, float y, float z) => at + V(x, y, z); void Beam(float x0, float y0, float z0, float x1, float y1, float z1, float t) => k.Tube(m, P(x0, y0, z0), P(x1, y1, z1), t, 4, true);
            foreach (int ex in new[] { -1, 1 }) { foreach (int ez in new[] { -1, 1 }) { Beam(ex * 10, 1.4f, ez * 8, ex * 10, 27, ez * 7, 0.75f); k.Box(dark, P(ex * 10, 0.95f, ez * 8), V(1.2f, 0.9f, 4.2f)); for (int i = 0; i < 4; i++) k.Tube(Pt("#6B6F74", 0.6f), P(ex * 10 - 0.35f, 0.4f, ez * 8 - 1.5f + i), P(ex * 10 + 0.35f, 0.4f, ez * 8 - 1.5f + i), 0.36f, 12); Beam(ex * 10, 15, ez * 7.4f, ex * 10, 26.5f, 0, 0.35f); } Beam(ex * 10, 3.2f, -8, ex * 10, 3.2f, 8, 0.55f); Beam(ex * 10, 14.5f, -7.5f, ex * 10, 14.5f, 7.5f, 0.6f); Beam(ex * 10, 27, -7.2f, ex * 10, 27, 7.2f, 0.7f); }
            foreach (int ez in new[] { -1, 1 }) { Beam(-10, 14.5f, ez * 7.5f, 10, 14.5f, ez * 7.5f, 0.5f); Beam(-10, 3.5f, ez * 7.9f, 10, 14.3f, ez * 7.5f, 0.3f); Beam(-10, 27, ez * 7, 10, 27, ez * 7, 0.6f); Beam(-46, 28.6f, ez * 2, 16, 28.6f, ez * 2, 0.62f); Beam(-10, 27, ez * 6.6f, -8, 44, ez * 1.2f, 0.45f); Beam(10, 27, ez * 6.6f, -8, 44, ez * 1.2f, 0.32f); k.Tube(steel, P(-8, 44, ez * 1.2f), P(-28, 29, ez * 2), 0.13f, 6, false); k.Tube(steel, P(-8, 44, ez * 1.2f), P(-44, 29, ez * 2), 0.13f, 6, false); k.Tube(steel, P(-8, 44, ez * 1.2f), P(15, 29, ez * 2), 0.13f, 6, false); for (float x = -45; x < 15; x += 2) { k.Tube(white, P(x, 29.2f, ez * 2.6f), P(x, 30.2f, ez * 2.6f), 0.03f, 4, false); } k.Tube(white, P(-46, 30.2f, ez * 2.6f), P(16, 30.2f, ez * 2.6f), 0.03f, 4, false); }
            for (float x = -44; x < 16; x += 4) Beam(x, 28.6f, -2, x, 28.6f, 2, 0.2f); k.Box(white, P(9, 31, 0), V(9, 3.6f, 5.4f)); k.Box(m, P(9, 32.95f, 0), V(9.4f, 0.3f, 5.8f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(dark, P(5.8f + i * 2.1f, 31.2f, -2.72f), V(1.3f, 1.0f, 0.04f));
            // Trolley, cab, spreader with a box on it, the stairs up one leg.
            k.Box(dark, P(-24, 27.7f, 0), V(4, 0.8f, 5), 0, 0.5f, true, true); k.Box(white, P(-20.6f, 26, 0), V(2.4f, 2.4f, 2.4f), 0, 0.5f, true, true); k.Box(Pt("#2A3B44", 0.92f), P(-20.6f, 25.8f, 0), V(2.45f, 1.5f, 2.0f), 0, 0.5f, true, true); foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) k.Tube(dark, P(-24 + ex * 1.2f, 27.4f, ez * 2.0f), P(-24 + ex, 19.4f, ez * 2.6f), 0.035f, 4, false); k.Box(Pt("#E2A51E", 0.4f), P(-24, 19.2f, 0), V(2.5f, 0.45f, 6.1f), 0, 0.5f, true, true); BayBox(k, P(-24, 17.6f, 0), "#E06A2B");
            for (int f = 0; f < 6; f++) { float y = 2 + f * 4; k.Tube(steel, P(11, y, 6.2f), P(11, y + 4, 8.8f), 0.05f, 4, false); k.Tube(steel, P(11.7f, y, 6.2f), P(11.7f, y + 4, 8.8f), 0.05f, 4, false); k.Box(steel, P(11.4f, y + 4, 7.5f), V(1.1f, 0.06f, 3.2f), 0, 0.5f, true, true); } var red = Shapes.Glow(Shapes.Hex("#FF3B30")); k.Dome(red, P(-8, 44.2f, 0), 0.3f, 0.4f, 7, 2); k.Dome(red, P(-46, 29, 0), 0.25f, 0.35f, 7, 2); for (int i = 0; i < 5; i++) k.Box(Shapes.Glow(Shapes.Hex("#FFF1D0")), P(-40 + i * 11, 27.95f, 2.4f), V(0.8f, 0.1f, 0.4f), 0, 0.5f, true, true);
        }

        /// A six meter container: ribs, corner posts, doors with their bars.
        static void BayBox(Kit k, Vector3 at, string hex)
        {
            k.Box(Surf.Get("corrugated", hex), at, V(2.36f, 2.5f, 5.98f), 0, 0.5f, true, true); foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) k.Box(Pt(hex, 0.3f), at + V(ex * 1.17f, 0, ez * 2.98f), V(0.12f, 2.6f, 0.12f)); for (int b = 0; b < 4; b++) k.Box(Pt("#C9CED2", 0.6f), at + V(-0.8f + b * 0.53f, 0, -3.02f), V(0.04f, 2.3f, 0.04f));
        }

        /// A feeder ship along the quay, bow to the south: hull with its red bottom, boxes, the white house aft.
        static void BayShip(Kit k, Vector3 c)
        {
            var hull = Pt("#1F3F63", 0.45f); var red = Pt("#8E3228", 0.3f); var deck = Pt("#7A4638", 0.2f); var white = Pt("#EFEDE6", 0.45f); var dark = Pt("#26282B", 0.4f); var glass = Pt("#2A3B44", 0.92f); float y0 = RiverY - 0.3f, wl = RiverY + 0.7f, top = 4.2f; const int n = 24;
            // Half widths from bow (0) to stern (1), at the water and at the rail.
            float Wide(float t, bool up) => 8.6f * Mathf.Min(1, Mathf.Pow(Mathf.Clamp01(t / (up ? 0.22f : 0.32f) + (up ? 0.03f : 0)), 0.6f)) * (t > 0.9f && !up ? 1 - (t - 0.9f) * 3 : 1); float Z(float t, bool up) => c.z - 31 + t * 62 - (up ? 2.2f * Mathf.Clamp01(1 - t / 0.15f) : 0); float Rail(float t) => top + 2.0f * Mathf.Pow(Mathf.Clamp01(1 - t / 0.25f), 2);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1f) / n; foreach (int e in new[] { -1, 1 })
                {
                    Vector3 L(float t) => V(c.x + e * Wide(t, false), y0, Z(t, false)); Vector3 M(float t) => V(c.x + e * Mathf.Lerp(Wide(t, false), Wide(t, true), 0.18f), wl, Mathf.Lerp(Z(t, false), Z(t, true), 0.18f)); Vector3 U(float t) => V(c.x + e * Wide(t, true), Rail(t), Z(t, true));
                    void Q(Material m, Vector3 p, Vector3 q, Vector3 r, Vector3 s) { if (e > 0) k.Quad(m, p, q, r, s, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(m, s, r, q, p, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                    Q(red, L(a), M(a), M(b), L(b)); Q(hull, M(a), U(a), U(b), M(b)); Q(white, U(a), U(a) + Vector3.up * 0.12f, U(b) + Vector3.up * 0.12f, U(b)); Vector3 In(float t) => V(c.x, Rail(t) - 0.9f, Z(t, true)); Q(deck, U(a) - Vector3.up * 0.9f, In(a), In(b), U(b) - Vector3.up * 0.9f);
                    if (i % 2 == 0) k.Tube(white, U(a), U(a) + Vector3.up * 1.1f, 0.03f, 4, false); k.Tube(white, U(a) + Vector3.up * 1.1f, U(b) + Vector3.up * 1.1f, 0.03f, 4, false);
                }
            }
            { float t = 1; k.Quad(hull, V(c.x + Wide(t, false), y0, Z(t, false)), V(c.x + Wide(t, true), top, Z(t, true)), V(c.x - Wide(t, true), top, Z(t, true)), V(c.x - Wide(t, false), y0, Z(t, false)), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            string[] colors = { "#C2362F", "#2D6CDF", "#E0A32E", "#3E9E5C", "#6B7280", "#E06A2B", "#1E3A5F", "#EDE9DF" }; for (int r = 0; r < 5; r++) { k.Box(dark, V(c.x, top - 0.6f, c.z - 20 + r * 7.1f), V(15, 0.9f, 6.4f), 0, 0.5f, true, true); for (int x = 0; x < 6; x++) { int high = 1 + (r * 5 + x * 3) % 3; for (int s = 0; s < high; s++) BayBox(k, V(c.x - 6.25f + x * 2.5f, top + 1.15f + s * 2.62f, c.z - 20 + r * 7.1f), colors[(r * 3 + x * 5 + s * 2) % 8]); } }
            float hz = c.z + 21; for (int f = 0; f < 5; f++) { float w = 15.5f - f * 0.7f, d = 9.5f - f * 0.9f, y = top - 0.9f + f * 2.8f; k.Box(white, V(c.x, y + 1.4f, hz + f * 0.3f), V(w, 2.8f, d)); k.Box(white, V(c.x, y + 2.75f, hz + f * 0.3f), V(w + 1.4f, 0.12f, d + 1.4f), 0, 0.5f, true, true); if (f < 4) for (int i = 0; i < 7; i++) { foreach (int e in new[] { -1, 1 }) k.Box(glass, V(c.x - w / 2 + 1.2f + i * (w - 2.4f) / 6, y + 1.5f, hz + f * 0.3f + e * (d / 2 + 0.01f)), V(0.7f, 0.8f, 0.05f)); } else k.Box(glass, V(c.x, y + 1.6f, hz + f * 0.3f), V(w + 0.06f, 1.1f, d + 0.06f)); }
            float ty = top - 0.9f + 14; k.Box(white, V(c.x, ty + 0.4f, hz + 1), V(19, 0.3f, 2.4f), 0, 0.5f, true, true); k.Cyl(Pt("#E0702B", 0.5f), V(c.x, ty - 3, hz + 6.6f), 1.5f, 6, 18, true, 0.5f, 1.3f); k.Cyl(dark, V(c.x, ty + 3, hz + 6.6f), 1.32f, 0.9f, 18); k.Tube(white, V(c.x, ty, hz), V(c.x, ty + 6, hz), 0.14f, 6); k.Box(white, V(c.x, ty + 4.2f, hz), V(4.6f, 0.14f, 0.14f), 0, 0.5f, true, true); k.Tube(white, V(c.x - 1.3f, ty + 5.2f, hz), V(c.x + 1.3f, ty + 5.2f, hz), 0.12f, 6); foreach (int e in new[] { -1, 1 }) { k.Dome(Pt("#E0702B", 0.5f), V(c.x + e * 8.3f, top + 3, hz + 3), 0.9f, 0.9f, 12, 4); k.Box(Pt("#E0702B", 0.5f), V(c.x + e * 8.3f, top + 2.6f, hz + 3), V(1.7f, 0.9f, 4.4f), 0, 0.5f, true, true); }
            k.Tube(white, V(c.x, 5.4f, c.z - 28), V(c.x, 12, c.z - 28), 0.16f, 6); foreach (int i in new[] { -1, 1 }) foreach (float z in new[] { -29f, 26f }) k.Tube(Pt("#D8C9A4", 0.1f), V(c.x + 6.5f, 4.4f, c.z + z), V(852, 0.5f, c.z + z + i * 6), 0.05f, 5, false);
        }

        /// A block of the port: a warehouse with working doors, trucks and forklifts, stacks of boxes.
        void PortBlock(Rect inner, int k, Transform near)
        {
            var hall = Rect.MinMaxRect(inner.xMin + 3, inner.center.y + 2, inner.xMax - 3, inner.yMax - 3); string skin = k % 3 == 0 ? "#6F7F8C" : k % 3 == 1 ? "#8A7D6B" : "#7C4F42"; HallBody(root, hall, 12, k % 3 == 2 ? "brick" : "corrugated", skin, "#4A525C", k, "Warehouse"); Solid(hall, 12.6f, MapBlock);
            var kit = new Kit { Chart = true }; var f = OpenBay(inner); var e = new Side(hall, 0); var dark = Pt("#26282B", 0.4f); var steel = Nickel; string[] names = { "PIER 4  COLD STORE", "BAY FREIGHT CO", "ANCHOR CHANDLERS", "HARBOR TIMBER", "GULL LINE SHIPPING" }; int n = 0;
            for (float x = 5; x < e.Wide - 4; x += 9, n++)
            {
                bool open = (n + k) % 4 == 1; e.Box(kit, Pt("#D9D4C6", 0.3f), x - 2.4f, x + 2.4f, 0, 5.0f, 0.22f); if (open) e.Box(kit, Pt("#15161A"), x - 2.1f, x + 2.1f, 0, 4.7f, 0.24f); else for (int l = 0; l < 9; l++) e.Box(kit, Pt(l % 2 == 0 ? "#B9BEC2" : "#AEB3B8", 0.5f), x - 2.1f, x + 2.1f, l * 0.52f, l * 0.52f + 0.5f, 0.26f); foreach (int s in new[] { -1, 1 }) { kit.Cyl(Pt("#E2A51E"), e.P(x + s * 2.7f, 0, 0.7f), 0.13f, 1.1f, 9); } kit.Tube(dark, e.P(x, 6.2f, 0), e.P(x, 6.4f, 0.9f), 0.04f, 5); kit.Cyl(dark, e.P(x, 6.1f, 0.95f), 0.28f, 0.24f, 12, true, 0.5f, 0.08f); int no = n + 1; BayName(f, e.P(x, 5.5f, 0.03f), 0, no.ToString(), "#E9E4DA", 1.2f, 0.8f);
            }
            BayName(f, e.P(e.Wide / 2, 9.2f, 0.2f), 0, names[k % names.Length], "#F1EFEA", Mathf.Min(24, e.Wide - 6), 2.0f); for (float x = 2; x < e.Wide - 2; x += 5.6f) e.Box(kit, Pt("#7F98A6", 0.9f), x, x + 3.4f, 7.2f, 7.9f, 0.03f);
            var yard = Rect.MinMaxRect(inner.xMin + 3, inner.yMin + 3, inner.xMax - 3, inner.center.y - 5); Containers(near, yard, k); var gy = new Kit(); gy.Ground(Look.Asphalt(), Rect.MinMaxRect(inner.xMin + 1, inner.center.y - 5, inner.xMax - 1, inner.center.y + 2), 0.03f); gy.Build(root, "Port road", false, true);
            f.Details.Add(d =>
            {
                float z = inner.center.y - 1.6f; BayForklift(d, V(hall.xMin + 14, 0.03f, z), 60, "#C9A57A"); BayPallet(d, V(hall.xMin + 18.5f, 0.03f, z + 1.6f), 8, "#C9A57A", 3); BayPallet(d, V(hall.xMin + 20.2f, 0.03f, z + 1.4f), -5, "#A9793F", 2); BaySemi(d, V(hall.xMax - 6, 0.03f, z - 0.6f), 270, k % 2 == 0 ? "#2D5FA8" : "#8E2A2A"); BayVan(d, V(hall.xMin + 5, 0.03f, z), 90, "#E9E6DE", "#2F5D73"); foreach (float x in new[] { inner.xMin + 0.7f, inner.xMax - 0.7f }) BayWire(d, V(x, 0, inner.yMin + 0.6f), V(x, 0, inner.center.y - 6), 2.4f); BayWire(d, V(inner.xMin + 0.7f, 0, inner.yMin + 0.6f), V(inner.xMax - 0.7f, 0, inner.yMin + 0.6f), 2.4f); foreach (float x in new[] { inner.xMin + 1.6f, inner.xMax - 1.6f }) BayLamp(d, V(x, 0, inner.center.y - 4.6f), 90, false);
                for (int i = 0; i < 8; i++) { var at = V(hall.xMin + 24 + i % 4 * 0.75f, 0.03f, z + 1.2f + i / 4 * 0.75f); d.Cyl(Pt(i % 3 == 0 ? "#C8402F" : "#2D5FA8", 0.4f), at, 0.3f, 0.88f, 12); foreach (float y in new[] { 0.28f, 0.58f }) d.Ring(Pt("#1F2A36"), at + Vector3.up * y, 0.315f, 0.04f, 12); }
            });
            CloseFronts(f, kit, "Port hall " + k);
        }

        void BayArenaLot(Rect inner, int k)
        {
            var f = OpenBay(inner); var kit = new Kit { Chart = true }; BayParking(f, Inset(inner, 1.5f), k, 0.62f); var at = V(inner.xMin + 6, 0, inner.yMin + 0.8f); var red = Pt("#B8152C", 0.5f); foreach (int e in new[] { -1, 1 }) kit.Box(Pt("#26282B", 0.4f), at + V(e * 2.4f, 1.6f, 0), V(0.18f, 3.2f, 0.18f)); kit.Box(red, at + V(0, 3.0f, 0), V(5.4f, 1.5f, 0.25f), 0, 0.5f, true, true); BayName(f, at + V(0, 3.0f, -0.14f), 0, "ARENA PARKING", "#FFFFFF", 5, 0.8f); BayName(f, at + V(0, 3.0f, 0.14f), 180, "ARENA PARKING", "#FFFFFF", 5, 0.8f); CloseFronts(f, kit, "Arena lot " + k);
        }

        // ---------- The Bay Bridge ----------

        /// A suspension bridge: riveted red towers that step in as they rise, two main cables, hangers in pairs.
        void BayBridge()
        {
            var g = new GameObject("Bay Bridge").transform; g.SetParent(root, false); float half = 6 + Sidewalk, z = BridgeZ; Deck(z, half, g); var k = new Kit { Chart = true }; var red = Pt("#B23A2B", 0.4f); var deep = Pt("#9A2F23", 0.4f); var stone = Sf("ashlar", "#A9A294"); float tw = RiverW + 30, te = RiverE - 30, top = 46, mid = (tw + te) / 2, sag = 9;
            foreach (float tx in new[] { tw, te })
            {
                k.Box(stone, V(tx, RiverY + 0.3f, z), V(9, 2.4f, half * 2 + 9), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Cyl(stone, V(tx, RiverY - 0.9f, z + e * (half + 4.5f)), 4.5f, 2.4f, 18);
                foreach (int side in new[] { -1, 1 })
                {
                    float zz = z + side * (half + 1.3f); (float y0, float y1, float w)[] steps = { (RiverY + 1.4f, 14, 2.9f), (14, 31, 2.4f), (31, top, 1.9f) };
                    foreach (var (y0, y1, w) in steps) { k.Box(red, V(tx, (y0 + y1) / 2, zz), V(w, y1 - y0, w * 0.95f)); foreach (int e in new[] { -1, 1 }) { k.Box(deep, V(tx + e * w * 0.3f, (y0 + y1) / 2, zz), V(w * 0.16f, y1 - y0, w * 1.05f)); k.Box(deep, V(tx, (y0 + y1) / 2, zz + e * w * 0.28f), V(w * 1.08f, y1 - y0, w * 0.15f)); } k.Box(deep, V(tx, y1, zz), V(w + 0.35f, 0.5f, w + 0.35f), 0, 0.5f, true, true); } k.Box(deep, V(tx, top + 0.7f, zz), V(3.2f, 0.8f, 1.7f), 0, 0.5f, true, true); k.Dome(Shapes.Glow(Shapes.Hex("#FF3B30")), V(tx, top + 1.1f, zz), 0.4f, 0.6f, 9, 3);
                }
                // Portals: beams with stepped corners over the road, crossed bracing under it.
                foreach (var (y, t) in new[] { (12f, 2.6f), (22f, 1.6f), (32f, 1.8f), (top - 1.5f, 2.2f) }) { k.Box(red, V(tx, y, z), V(1.7f, t, (half + 1.3f) * 2), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(deep, V(tx + e * 0.86f, y, z), V(0.12f, t * 0.55f, half * 2 - 1.5f), 0, 0.5f, true, true); k.Box(red, V(tx, y - t / 2 - 0.5f, z + e * (half - 0.7f)), V(1.5f, 1.0f, 1.8f), 0, 0.5f, true, true); k.Box(red, V(tx, y - t / 2 - 1.3f, z + e * (half - 0.2f)), V(1.5f, 0.8f, 0.8f), 0, 0.5f, true, true); } }
            }
            float CableY(float x) { if (x >= tw && x <= te) { float t = (x - mid) / (te - tw) * 2; return sag + (top - sag) * t * t; } if (x < tw) return Mathf.Lerp(1.4f, top, (x - (RiverW - 5)) / (tw - (RiverW - 5))); return Mathf.Lerp(top, 1.4f, (x - te) / ((RiverE + 5) - te)); }
            foreach (int side in new[] { -1, 1 })
            {
                float zz = z + side * (half + 1.0f); var last = V(RiverW - 5, CableY(RiverW - 5), zz); for (float x = RiverW - 3.5f; x <= RiverE + 5.01f; x += 1.5f) { var p = V(x, CableY(x), zz); k.Tube(deep, last, p, 0.27f, 9, false); last = p; }
                for (float x = RiverW + 3; x < RiverE - 2; x += 3.2f) { if (Mathf.Abs(x - tw) < 2 || Mathf.Abs(x - te) < 2) continue; float y = CableY(x); if (y < 1.8f) continue; k.Cyl(deep, V(x, y - 0.32f, zz), 0.36f, 0.6f, 9); foreach (float d in new[] { -0.09f, 0.09f }) k.Tube(deep, V(x + d, 0, zz), V(x + d, y, zz), 0.035f, 5, false); }
                // The truss that keeps the deck stiff, under its edge.
                for (float x = RiverW; x < RiverE - 1; x += 4) { k.Tube(red, V(x, -0.4f, zz), V(x + 2, -1.05f, zz), 0.1f, 4, false); k.Tube(red, V(x + 2, -1.05f, zz), V(x + 4, -0.4f, zz), 0.1f, 4, false); } k.Box(red, V((RiverW + RiverE) / 2, -0.35f, zz), V(RiverE - RiverW, 0.35f, 0.3f), 0, 0.5f, true, true); k.Box(red, V((RiverW + RiverE) / 2, -1.08f, zz), V(RiverE - RiverW, 0.2f, 0.26f), 0, 0.5f, true, true);
                foreach (float ax in new[] { RiverW - 5, RiverE + 5 }) { k.Box(stone, V(ax, 1.0f, zz + side * 0.7f), V(4.4f, 2.0f, 2.6f)); k.Box(Sf("ashlar", "#CFC8B8"), V(ax, 2.1f, zz + side * 0.7f), V(4.8f, 0.25f, 3.0f), 0, 0.5f, true, true); }
            }
            Sightline.Add(k.Build(g, "Towers and cables", true, true)); Sign(V(RiverW - 4, 3.6f, z - half - 4.6f), 270, "BAY BRIDGE", "#9E2F24", 4.6f, 1.0f); Sign(V(RiverE + 12, 3.2f, z + half + 2.6f), 90, "WELCOME TO SILVER BAY", "#1F5F8F", 6.4f, 1.0f); Map.Add((Rect.MinMaxRect(RiverW, z - half, RiverE, z + half), Shapes.Hex("#C0392B"), 3)); Pins.Add((new Vector2(mid, z - 14), Shapes.Hex("#C0392B"), "Bay Bridge"));
        }

        /// Tunnel Road's crossing: a green steel truss with arched top, gusset plates and braces overhead.
        void TunnelBridge()
        {
            var g = new GameObject("Truss bridge").transform; g.SetParent(root, false); float half = 5 + Sidewalk, z = TunnelZ; Deck(z, half, g); var k = new Kit { Chart = true }; var steel = Pt("#3F6E5A", 0.4f); var plate = Pt("#35604E", 0.4f); var stone = Sf("ashlar", "#A9A294"); float x0 = RiverW + 1, x1 = RiverE - 1; int bays = 16; float step = (x1 - x0) / bays; float Top(int i) => i == 0 || i == bays ? 0.4f : 6.4f + 3.2f * Mathf.Sin((i - 1f) / (bays - 2) * Mathf.PI);
            void Beam(Vector3 a, Vector3 b, float w, float h) { var d = b - a; var q = Quaternion.LookRotation(d); k.Box(steel, (a + b) / 2, V(w * 0.25f, h, d.magnitude), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Box(steel, (a + b) / 2 + q * V(0, e * h / 2, 0), V(w, h * 0.16f, d.magnitude), q, Vector2.one, true, true); }
            foreach (int side in new[] { -1, 1 })
            {
                float zz = z + side * (half + 0.75f); Vector3 B(int i) => V(x0 + i * step, 0.4f, zz); Vector3 T(int i) => V(x0 + i * step, Top(i), zz);
                for (int i = 0; i < bays; i++) { Beam(B(i), B(i + 1), 0.4f, 0.5f); Beam(T(i), T(i + 1), 0.45f, 0.5f); if (i > 0) Beam(B(i), T(i), 0.32f, 0.36f); if (i > 0 && i < bays - 1) { if (i < bays / 2) Beam(T(i), B(i + 1), 0.24f, 0.28f); else Beam(B(i), T(i + 1), 0.24f, 0.28f); } foreach (var c in new[] { B(i), T(i) }) { k.Box(plate, c, V(1.1f, 0.95f, 0.36f), 0, 0.5f, true, true); for (int r = 0; r < 6; r++) k.Dome(plate, c + V(-0.4f + r % 3 * 0.4f, -0.25f + r / 3 * 0.5f, side * -0.2f), 0.05f, 0.05f, 5, 1); } }
            }
            for (int i = 1; i < bays; i++) { float x = x0 + i * step, y = Top(i); Beam(V(x, y, z - half - 0.75f), V(x, y, z + half + 0.75f), 0.3f, 0.45f); if (i + 1 < bays) { float yn = Top(i + 1); k.Tube(steel, V(x, y, z - half - 0.7f), V(x + step, yn, z + half + 0.7f), 0.07f, 5, false); k.Tube(steel, V(x, y, z + half + 0.7f), V(x + step, yn, z - half - 0.7f), 0.07f, 5, false); } }
            foreach (int i in new[] { 1, bays - 1 }) { float x = x0 + i * step; for (int q = 0; q < 8; q++) { float za = z - half + q * half / 4; k.Tube(steel, V(x, Top(i), za), V(x, Top(i) - 0.9f, za + half / 8), 0.06f, 4, false); k.Tube(steel, V(x, Top(i) - 0.9f, za + half / 8), V(x, Top(i), za + half / 4), 0.06f, 4, false); } k.Box(steel, V(x, Top(i) - 0.95f, z), V(0.3f, 0.2f, half * 2), 0, 0.5f, true, true); }
            foreach (float px in new[] { (RiverW + RiverE) / 2, RiverW + 32, RiverE - 32 }) { k.Box(stone, V(px, RiverY - 0.2f, z), V(4.2f, 1.9f, half * 2 + 3)); foreach (int e in new[] { -1, 1 }) k.Cyl(stone, V(px, RiverY - 1.1f, z + e * (half + 1.5f)), 2.1f, 1.9f, 14); }
            Sightline.Add(k.Build(g, "Truss", true, true)); Map.Add((Rect.MinMaxRect(RiverW, z - half, RiverE, z + half), Shapes.Hex("#3F6E5A"), 3));
        }

        // ---------- Cliff Ridge ----------

        /// Smooth bumps from 0 to 1, the same every time.
        static float BayNoise(float x, float z)
        {
            int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z); float u = x - xi, w = z - zi; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w);
            float R(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
            return Mathf.Lerp(Mathf.Lerp(R(xi, zi), R(xi + 1, zi), u), Mathf.Lerp(R(xi, zi + 1), R(xi + 1, zi + 1), u), w);
        }

        /// Cliff Ridge, the rocky hill east of the river, and the Ridge Tunnel through it: ledges of
        /// stone with grass on them, pines along the top. The rock over the road hides while you're inside.
        void CliffRidge()
        {
            float x0 = BayW + 8.5f, x1 = BayAves[0] - 5 - Sidewalk - 0.4f, zS = BayStreetZ[2] + 4.5f + Sidewalk + 0.4f, zN = BayStreetZ[3] - 4.5f - Sidewalk - 0.4f, hole = 5 + Sidewalk + 0.4f; var g = new GameObject("Cliff Ridge").transform; g.SetParent(root, false);
            Material[] rock = { Sf("stucco", "#8F8270", 0.45f), Sf("stucco", "#7D7162", 0.45f), Sf("stucco", "#9C8E79", 0.45f) }; var grass = Look.Lawn(0.45f); var dirt = Look.Dirt(0.4f); float N(float x, float z) => BayNoise(x + 71.3f, z + 19.7f);
            float High(float x, float z)
            {
                float edge = Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(z - zS, zN - z)); if (edge <= 0.01f) return 0; float body = 16 + 16 * Mathf.Sin(Mathf.Clamp01((z - zS) / (zN - zS)) * Mathf.PI) + (N(x * 0.045f, z * 0.045f) - 0.5f) * 16 + (N(x * 0.15f, z * 0.15f) - 0.5f) * 6; float rise = Mathf.Pow(Mathf.Clamp01((edge + (N(x * 0.3f, z * 0.3f) - 0.5f) * 3) / 13), 0.62f), h = Mathf.Max(0.3f, body * rise);
                float ledge = 3.6f, f = h / ledge, k0 = Mathf.Floor(f), r = f - k0; return Mathf.Lerp(h, (k0 + Mathf.SmoothStep(0, 1, Mathf.Clamp01(r * 1.9f - 0.45f))) * ledge, 0.75f) + (N(x * 0.8f, z * 0.8f) - 0.5f) * 0.8f;
            }
            const float cell = 1.9f; int nx = Mathf.RoundToInt((x1 - x0) / cell); float sx = (x1 - x0) / nx; Vector3 At(float x, float z, float least) => V(x + (x > x0 + 0.1f && x < x1 - 0.1f ? (N(x * 0.7f, z * 0.5f + 40) - 0.5f) * 1.3f : 0), Mathf.Max(least, High(x, z)), z);
            void Sheet(Kit k, float za, float zb, float least)
            {
                int nz = Mathf.RoundToInt((zb - za) / cell); float sz = (zb - za) / nz; for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var a = At(x0 + i * sx, za + j * sz, least); var b = At(x0 + i * sx, za + (j + 1) * sz, least); var c = At(x0 + (i + 1) * sx, za + (j + 1) * sz, least); var d = At(x0 + (i + 1) * sx, za + j * sz, least); Face(k, a, b, c); Face(k, a, c, d); }
            }
            void Face(Kit k, Vector3 a, Vector3 b, Vector3 c) { var n = Vector3.Cross(b - a, c - a).normalized; bool steep = n.y < 0.72f; var m = steep ? rock[Mathf.Abs(Mathf.FloorToInt(a.y / 3.6f) + (int)(a.z / 9)) % 3] : n.y < 0.84f ? dirt : grass; Vector2 U(Vector3 p) => steep ? (Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) / 2 : new Vector2(p.x, p.z) / 2; k.Tri(m, a, b, c, U(a), U(b), U(c)); }
            float tS = TunnelZ - hole, tN = TunnelZ + hole; var sides = new Kit(); Sheet(sides, zS, tS, 0); Sheet(sides, tN, zN, 0);
            // The cut faces along the road, behind the tunnel's walls.
            for (int i = 0; i < nx; i++) foreach (var (z, e) in new[] { (tS, 1), (tN, -1) }) { var a = At(x0 + i * sx, z, 0); var b = At(x0 + (i + 1) * sx, z, 0); var a0 = V(a.x, 0, z); var b0 = V(b.x, 0, z); if (e > 0) sides.Quad(rock[i % 3], b0, b, a, a0, new Vector2(b.x, 0) / 2, new Vector2(b.x, b.y) / 2, new Vector2(a.x, a.y) / 2, new Vector2(a.x, 0) / 2); else sides.Quad(rock[i % 3], a0, a, b, b0, new Vector2(a.x, 0) / 2, new Vector2(a.x, a.y) / 2, new Vector2(b.x, b.y) / 2, new Vector2(b.x, 0) / 2); }
            Sightline.Add(sides.Build(g, "Rock", true, true)); foreach (var (a, b) in new[] { (zS, tS), (tN, zN) }) { var r = Rect.MinMaxRect(x0, a, x1, b); Solids.Add(r); Map.Add((r, Shapes.Hex("#7A8F5E"), 3)); }
            var cap = new GameObject("Tunnel roof").transform; cap.SetParent(g, false); tunnelCap = cap.gameObject; const float least = 8.9f; var over = new Kit(); Sheet(over, tS, tN, least);
            foreach (var (x, e) in new[] { (x0, -1), (x1, 1) }) for (int j = 0; j < 7; j++) { float za = Mathf.Lerp(tS, tN, j / 7f), zb = Mathf.Lerp(tS, tN, (j + 1) / 7f); var a = V(x, least, za); var b = V(x, least, zb); var a0 = V(x, 6.6f, za); var b0 = V(x, 6.6f, zb); if (e < 0) over.Quad(rock[1], b0, b, a, a0, new Vector2(zb, 0) / 2, new Vector2(zb, 2.3f) / 2, new Vector2(za, 2.3f) / 2, new Vector2(za, 0) / 2); else over.Quad(rock[1], a0, a, b, b0, new Vector2(za, 0) / 2, new Vector2(za, 2.3f) / 2, new Vector2(zb, 2.3f) / 2, new Vector2(zb, 0) / 2); }
            // Pines and boulders where the ground is flat enough for them.
            var rng = new System.Random(11); int trees = 0; for (int i = 0; i < 260 && trees < 30; i++) { float x = Mathf.Lerp(x0 + 4, x1 - 4, (float)rng.NextDouble()), z = Mathf.Lerp(zS + 4, zN - 4, (float)rng.NextDouble()), h = High(x, z); if (Mathf.Abs(z - TunnelZ) < hole + 2 || Mathf.Abs(High(x + 1.5f, z) - h) + Mathf.Abs(High(x, z + 1.5f) - h) > 1.6f) continue; float s = 5.5f + (float)rng.NextDouble() * 5; Catalog.Spawn(g, new[] { "Pine_" + (1 + trees % 5), "Pine_1" }, V(x, h - 0.3f, z), i * 47 % 360, V(s * 0.45f, s, s * 0.45f), true, "Pine"); trees++; if (trees % 3 == 0) Catalog.Spawn(g, new[] { "Rock_Medium_" + (1 + trees / 3 % 3), "Rock_Medium_1" }, V(x + 2.2f, High(x + 2.2f, z + 1) - 0.4f, z + 1), i * 70 % 360, V(2.6f, 1.9f, 2.6f), true, "Boulder"); }
            // The tunnel: tiled walls with a blue band, lamps, fans, pipes, doors to the escape passage.
            var k = new Kit { Chart = true }; var tile = Sf("tile", "#E4DFD0"); var blue = Sf("tile", "#2F6F8F"); var stone = Sf("ashlar", "#B3AA98"); var trim = Sf("ashlar", "#CFC6B2"); var steel = Nickel; var dark = Pt("#26282B", 0.4f); var glow = Shapes.Glow(Shapes.Hex("#FFD9A0")); float tx0 = TunnelBox.xMin, tx1 = TunnelBox.xMax, wallZ = 5 + Sidewalk + 0.15f, mx = (tx0 + tx1) / 2, len = tx1 - tx0;
            foreach (int e in new[] { -1, 1 })
            {
                float w = TunnelZ + e * wallZ; k.Box(tile, V(mx, 3.2f, w), V(len, 6.4f, 0.3f)); k.Box(blue, V(mx, 1.9f, w - e * 0.16f), V(len, 0.35f, 0.03f), 0, 0.5f, true, true); k.Box(stone, V(mx, 0.3f, w - e * 0.2f), V(len, 0.6f, 0.14f), 0, 0.5f, true, true); foreach (float y in new[] { 4.3f, 4.5f }) k.Tube(steel, V(tx0, y, w - e * 0.24f), V(tx1, y, w - e * 0.24f), 0.05f, 6, false); for (float x = tx0 + 3; x < tx1; x += 5) k.Box(dark, V(x, 4.4f, w - e * 0.2f), V(0.08f, 0.5f, 0.14f), 0, 0.5f, true, true); for (float x = tx0 + 1.5f; x < tx1 - 1; x += 4) k.Box(glow, V(x + 1, 5.6f, w - e * 0.24f), V(2.2f, 0.14f, 0.14f), 0, 0.5f, true, true);
                float dx = mx + e * 12; k.Box(Pt("#2F7F4E", 0.4f), V(dx, 1.35f, w - e * 0.18f), V(1.2f, 2.3f, 0.08f)); k.Box(Shapes.Glow(Shapes.Hex("#58E08A")), V(dx, 2.8f, w - e * 0.2f), V(0.9f, 0.32f, 0.06f), 0, 0.5f, true, true); Solids.Add(Rect.MinMaxRect(tx0, w - 0.2f, tx1, w + 0.2f));
            }
            k.Build(g, "Tunnel", false, true); over.Box(tile, V(mx, 6.65f, TunnelZ), V(len, 0.5f, wallZ * 2 + 0.6f), 0, 0.5f, true, true); for (float x = tx0 + 14; x < tx1 - 8; x += 20) foreach (float d in new[] { -1.6f, 1.6f }) { over.Tube(Pt("#8D9399", 0.6f), V(x - 1.6f, 5.8f, TunnelZ + d), V(x + 1.6f, 5.8f, TunnelZ + d), 0.48f, 16); over.Tube(dark, V(x - 1.63f, 5.8f, TunnelZ + d), V(x + 1.63f, 5.8f, TunnelZ + d), 0.38f, 14); over.Box(dark, V(x, 6.32f, TunnelZ + d), V(0.3f, 0.3f, 0.3f)); } over.Build(cap, "Rock over the tunnel", true, true);
            // Portals: dressed stone with a round arch, a cornice, lamps on the piers.
            var pt = new Kit { Chart = true }; foreach (var (px, e) in new[] { (tx0, -1), (tx1, 1) })
            {
                float f = px + e * 0.75f; foreach (int s in new[] { -1, 1 }) { pt.Box(stone, V(px, 4.4f, TunnelZ + s * (wallZ + 1.1f)), V(1.5f, 8.8f, 2.0f)); pt.Box(trim, V(px, 0.6f, TunnelZ + s * (wallZ + 1.1f)), V(1.9f, 1.2f, 2.4f)); pt.Box(trim, V(px, 6.9f, TunnelZ + s * (wallZ + 1.1f)), V(1.8f, 0.4f, 2.3f), 0, 0.5f, true, true); pt.Box(dark, V(f + e * 0.2f, 4.4f, TunnelZ + s * (wallZ + 1.1f)), V(0.3f, 0.6f, 0.3f), 0, 0.5f, true, true); pt.Box(Shapes.Glow(Shapes.Hex("#FFE2A6")), V(f + e * 0.22f, 4.35f, TunnelZ + s * (wallZ + 1.1f)), V(0.34f, 0.4f, 0.2f), 0, 0.5f, true, true); }
                pt.Box(stone, V(px, 7.8f, TunnelZ), V(1.4f, 2.4f, wallZ * 2 + 2), 0, 0.5f, true, true); pt.Box(trim, V(px, 9.15f, TunnelZ), V(2.0f, 0.4f, wallZ * 2 + 4.8f), 0, 0.5f, true, true); const int an = 14; for (int i = 0; i < an; i++) { float a = Mathf.PI * i / an, b = Mathf.PI * (i + 1) / an; Vector3 O(float q, float r) => V(px, 4.4f + Mathf.Sin(q) * r * 0.36f, TunnelZ + Mathf.Cos(q) * r); float mida = (a + b) / 2; var c = O(mida, wallZ + 0.1f); var q0 = Quaternion.LookRotation(O(b, wallZ) - O(a, wallZ)); pt.Box(i == an / 2 || i == an / 2 - 1 ? trim : stone, c + V(e * 0.12f, 0.15f, 0), V(1.45f, 0.75f, (O(b, wallZ) - O(a, wallZ)).magnitude * 1.03f), q0, Vector2.one * 0.5f, true, true); }
                for (int i = 0; i < 9; i++) pt.Box(trim, V(px, 9.6f, TunnelZ - wallZ - 1.6f + i * (wallZ * 2 + 3.2f) / 8), V(1.2f, 0.6f, 0.9f)); Sign(V(f + e * 0.08f, 7.95f, TunnelZ), e < 0 ? 270 : 90, "RIDGE TUNNEL", "#3A3F4C", 6.4f, 1.0f, g);
            }
            pt.Build(g, "Portals", true, true); Roofs.Add((Rect.MinMaxRect(x0 + 10, zS + 14, x1 - 10, tS - 3), 9)); Roofs.Add((Rect.MinMaxRect(x0 + 10, tN + 3, x1 - 10, zN - 14), 9)); Pins.Add((new Vector2((x0 + x1) / 2, TunnelZ), Shapes.Hex("#857A69"), "Ridge Tunnel"));
        }
    }
}
