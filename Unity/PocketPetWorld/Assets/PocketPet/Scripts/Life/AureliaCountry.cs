using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The rest of Italia around Aurelia:
    ///  - Costa Limone (west): a turquoise sea, a beach of striped umbrellas and fishing boats,
    ///    a pier, and Positina, a town of pastel houses stacked up the cliff with a tiled dome,
    ///    then lemon groves along the clifftop and a road down into Aurelia.
    ///  - Val d'Oro (north-east): rolling hills of vineyards, sunflowers, wheat and olive trees,
    ///    cypress roads, stone farmhouses, and Montecielo, a walled hill town of tall towers.
    ///  - Laguna Serena (east): an island city in a lagoon, cut by a grand canal and little
    ///    canals with arched footbridges, Gothic palazzi on the water, Piazza del Leone with its
    ///    bell tower, domed basilica and pink palace, and gondolas you can row.
    /// The hills and cliffs are real ground: you walk and drive up them.
    public static partial class Aurelia
    {
        static readonly Rect CoastR = Rect.MinMaxRect(-3000, -400, -1400, 1600);
        static readonly Rect HillsR = Rect.MinMaxRect(1400, 400, 3000, 1600);
        static readonly Rect LagoonR = Rect.MinMaxRect(1400, -1500, 3000, 400);
        const float SeaEdge = -2645, Beach = -2570, CliffTop = -2400;
        static readonly Vector2 Monte = new Vector2(2300, 1020);
        const float MonteR = 95;
        static float monteTop = -1;

        public static Vector3 GondolaAt, GondolaDock; public static float GondolaYaw;

        static bool OwnGround(float lx, float lz) => CoastR.Contains(new Vector2(lx, lz)) || HillsR.Contains(new Vector2(lx, lz)) || LagoonR.Contains(new Vector2(lx, lz));

        static float S01(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

        /// Ground height at a local point.
        public static float Height(float x, float z)
        {
            if (x > 746 && z < -636) { float up = RailGround(x, z); if (up > 0) return up; }
            float stair = Steps(x, z); if (stair > 0) return stair; bool coast = CoastR.Contains(new Vector2(x, z)); if (!coast && !HillsR.Contains(new Vector2(x, z))) return 0;
            return Basement.Leveled(L.Origin.x + x, L.Origin.y + z, coast ? CoastH(x, z) : HillsH(x, z));
        }

        static float CoastH(float x, float z)
        {
            float xc = x - 28 * Mathf.Sin(z / 130f) - 12 * Mathf.Sin(z / 37f);
            float plateau = 52 + 5 * Mathf.Sin(x / 90f) * Mathf.Cos(z / 120f) + 3 * Mathf.Sin(z / 47f + x / 63f);
            float h;
            if (xc < SeaEdge) h = Mathf.Lerp(-4, 0.3f, S01((xc - SeaEdge + 60) / 60));
            else if (xc < Beach) h = 0.3f + (xc - SeaEdge) / (Beach - SeaEdge) * 0.6f;
            else if (xc < CliffTop) h = 0.9f + (plateau - 0.9f) * S01((xc - Beach) / (CliffTop - Beach));
            else if (x < -1700) h = plateau;
            else h = plateau * (1 - S01((x + 1700) / 290));
            return h * S01((z + 400) / 160);
        }

        static float HillsBase(float x, float z) => 14 + 10 * Mathf.Sin(x / 150f + 0.7f) * Mathf.Cos(z / 120f) + 6 * Mathf.Sin((x + z) / 85f) + 3 * Mathf.Cos((x - z) / 47f);

        static float HillsH(float x, float z)
        {
            float f = S01((x - 1400) / 230) * S01((z - 400) / 200);
            if (monteTop < 0) monteTop = HillsBase(Monte.x, Monte.y) + 30;
            float d = (new Vector2(x, z) - Monte).magnitude;
            float h = HillsBase(x, z);
            if (d < MonteR) h = monteTop;
            else if (d < MonteR + 240) h = Mathf.Lerp(monteTop, h, S01((d - MonteR) / 240));
            // The road up is cut into an even grade.
            if (Mathf.Abs(x - 2300) < 9 && z < 930 && z > 560) h = Mathf.Lerp(h, Mathf.Lerp(HillsBase(2300, 600) * f, monteTop, S01((z - 600) / 330)), S01(1 - (Mathf.Abs(x - 2300) - 6) / 3));
            if (Mathf.Abs(z - 600) < 9 && x < 2300) h = Mathf.Lerp(h, HillsBase(x, 600), S01(1 - (Mathf.Abs(z - 600) - 6) / 3));
            return h * f;
        }

        // ---------- Ground meshes ----------

        static Material rock, beachSand, field, sun, wheat, olive, leaf, lemon;

        static void TerrainMesh(Rect local, float cell, System.Func<float, float, float, Material> pick)
        {
            for (float x = local.xMin; x < local.xMax - 0.01f; x += cell)
                for (float z = local.yMin; z < local.yMax - 0.01f; z += cell)
                {
                    float x1 = Mathf.Min(x + cell, local.xMax), z1 = Mathf.Min(z + cell, local.yMax);
                    float h00 = Height(x, z), h01 = Height(x, z1), h11 = Height(x1, z1), h10 = Height(x1, z);
                    float slope = Mathf.Max(Mathf.Abs(h00 - h11), Mathf.Abs(h01 - h10)) / (cell * 1.41f);
                    var m = pick((x + x1) / 2, (z + z1) / 2, slope);
                    var k = K((x + x1) / 2, (z + z1) / 2);
                    k.Hill(m, P(x, h00, z), P(x, h01, z1), P(x1, h11, z1), P(x1, h10, z), new Vector2(x, z) * 0.1f, new Vector2(x, z1) * 0.1f, new Vector2(x1, z1) * 0.1f, new Vector2(x1, z) * 0.1f);
                }
        }

        static Vector3 G(float x, float z) => P(x, Height(x, z), z);

        /// A house on whatever ground is there: its street floor sits on the high side, its foot reaches down the slope.
        static void House(Rect r, string look, int floors, int seed, bool flat, int paint = -1)
        {
            float h0 = 1e6f, h1 = -1e6f; foreach (float fx in new[] { r.xMin, r.center.x, r.xMax }) foreach (float fz in new[] { r.yMin, r.center.y, r.yMax }) { float h = Height(fx, fz); h0 = Mathf.Min(h0, h); h1 = Mathf.Max(h1, h); }
            // Doors only where the ground outside is level with the floor.
            float y = h1 - 0.12f; int streets = 0; bool Level(float x, float z) => Mathf.Abs(Height(x, z) - y) < 0.75f;
            if (Level(r.center.x, r.yMin - 0.8f)) streets |= 1; if (Level(r.center.x, r.yMax + 0.8f)) streets |= 2; if (Level(r.xMin - 0.8f, r.center.y)) streets |= 4; if (Level(r.xMax + 0.8f, r.center.y)) streets |= 8;
            Town.EuroAlone(L, r, y, look, floors, seed, streets, paint, flat ? 1 : -1, null, h1 - h0 + 0.7f);
        }

        // ---------- Costa Limone ----------

        static IEnumerator Coast()
        {
            rock = EuroTex.Stone("#B9A58A"); beachSand = Surf.Get("sand", "#E2CFA6", 1, true) ?? Shapes.Mat(Shapes.Hex("#E2CFA6"), 0.05f); leaf = Shapes.Mat(Shapes.Hex("#3F6B34"), 0.1f); lemon = Shapes.Mat(Shapes.Hex("#F2D43A"), 0.3f);
            TerrainMesh(Rect.MinMaxRect(-3000, -400, -1400, 1500), 8, (x, z, slope) => Height(x, z) < 1.2f && x < Beach + 20 ? beachSand : slope > 0.55f ? rock : grass);
            yield return null;
            // The sea, turquoise near the shore.
            var sea = EuroTex.Water("#2E8FA0");
            for (float z = -400; z < 1500; z += 200) K(-2900, z + 100).Ground(sea, L.R(-3000, z, -2560, Mathf.Min(z + 200, 1500)), Town.OceanY, 0.25f);
            L.Water.Add(L.R(-3000, -400, SeaEdge - 6, 1500));
            // At its south end the sea bed comes up out of the water: dry as far as you see sand.
            for (float z = -400; z < -200; z += 2) { float x = -3000; while (x < SeaEdge - 6 && Height(x, z + 1) < Town.OceanY + 0.02f) x += 0.5f; if (x < SeaEdge - 6) L.Dry.Add(L.R(x, z, SeaEdge - 5, z + 2)); }
            // Striped umbrellas in rows with their sunbeds, and fishing boats pulled up on the sand.
            string[] stripes = { "#E9762B", "#2F8F6B", "#E8D44D", "#3A6FB5", "#D94F5C" };
            for (float z = 380; z < 860; z += 7)
                for (int row = 0; row < 3; row++)
                {
                    float x = -2632 + row * 9 + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f);
                    BeachSpot(G(x, z), stripes[(int)(z / 7 + row) % stripes.Length], (int)z + row);
                }
            for (int b = 0; b < 14; b++)
            {
                float z = 300 + b * 40, x = -2600 + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f); int i = b;
                Town.EuroThing(L, G(x, z) + Vector3.up * 0.3f, 3, 1.5f, (k, p) => Town.EuroRowboat(k, p, 80 + i * 7, new[] { "#2F6BB5", "#D94F3A", "#2F8F6B", "#F2C230", "#F2F0EA" }[i % 5]));
                Solid(x - 2.6f, z - 2.6f, x + 2.6f, z + 2.6f);
            }
            // The pier: planks, posts, rope rails, lamps.
            float pz = 600, px0 = -2760, px1 = -2600 + 28 * Mathf.Sin(pz / 130f) + 12 * Mathf.Sin(pz / 37f);
            var plank = Look.Wood("#8A6A4A"); var plank2 = Look.Wood("#7A5C40"); var rope = Shapes.Mat(Shapes.Hex("#CDBB94"), 0.05f); var pk = K((px0 + px1) / 2, pz);
            pk.Box(plank2, P((px0 + px1) / 2, 0.45f, pz), new Vector3(px1 - px0, 0.2f, 4.6f), 0, 0.5f); { int i = 0; for (float x = px0; x < px1; x += 0.62f, i++) pk.Box(i % 3 == 0 ? plank2 : plank, P(x + 0.3f, 0.6f, pz), new Vector3(0.56f, 0.09f, 5), 0, 0.5f); }
            for (float x = px0 + 2; x < px1; x += 6) foreach (int e in new[] { -1, 1 })
                {
                    pk.Cyl(bark, P(x, Town.OceanY - 1, pz + e * 2.35f), 0.17f, 3.95f, 8); pk.Dome(white, P(x, 1.65f, pz + e * 2.35f), 0.17f, 0.12f, 8, 2); if (x + 6 > px1) continue; if (Enumerable.Range(0, 2).Any(b => (b == 1 ? -1 : 1) == e && x < px0 + 25 - b * 2 - (11 + b) * 0.3f + 0.6f && x + 6 > px0 + 25 - b * 2 - (11 + b) * 0.3f - 0.6f)) continue;
                    for (int s = 0; s < 6; s++) { Vector3 S(float t) => P(x + 6 * t, 1.45f - 0.34f * Mathf.Sin(Mathf.PI * t), pz + e * 2.35f); pk.Tube(rope, S(s / 6f), S((s + 1) / 6f), 0.035f, 5, false); }
                }
            for (float x = px0 + 8; x < px1; x += 30) Town.EuroLamp(L, P(x, 0.64f, pz - 1.9f), 0);
            for (int b = 0; b < 5; b++) { int i = b; Town.EuroThing(L, P(px0 + 14 + b * 22, Town.OceanY + 0.15f, pz + (b % 2 == 0 ? 5.5f : -5.5f)), 3, 1.5f, (k, p) => Town.EuroRowboat(k, p, 90 + i * 5, new[] { "#F2F0EA", "#2F6BB5", "#D94F3A", "#2F8F6B", "#F2C230" }[i], 5.8f)); }
            for (int b = 0; b < 4; b++) { int i = b; Town.EuroThing(L, P(-2820 - b % 2 * 60, Town.OceanY, 380 + b * 170), 5, 12, (k, p) => Town.EuroYacht(k, p, 20 + i * 40, true)); }
            // Two sailing boats made fast at the pier: step over and look round.
            for (int b = 0; b < 2; b++) { float len = 11 + b, x = px0 + 25 - b * 2; int e = b == 1 ? -1 : 1; var at = P(x, Town.OceanY, pz + e * (2.5f + Town.SailGap(len))); Town.MoorSail(L.Tile(at), "aurelia" + b, at, 90, len, new[] { "#1F3A5F", "#F4F1EA", "#7A2F2A" }[b], 40 + b, e, 0.645f); }
            L.Dry.Add(L.R(px0, pz - 2.5f, px1 + 4, pz + 2.5f)); L.Piers.Add((L.R(px0 - 0.3f, pz - 2.6f, px1 + 0.3f, pz + 2.6f), 0.645f));     // you walk on the planks, not on the sea bed under them
            yield return null;

            // Positina: pastel houses stacked up the cliff, white terraces, lanes of steps between.
            int row2 = 0; var stepStone = EuroTex.Slabs("#E4DAC6");
            for (float z = 330; z < 900; z += 12, row2++)
            {
                if (row2 % 4 == 0)
                {
                    // A lane of steps up the hill, with a white wall, pots of lemons and bougainvillea.
                    float z0 = z + 5; for (float x = -2560; x < -2392; x += 0.8f) { float cx = x + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f); float h = Mathf.Max(Height(cx, z0), Height(cx + 0.8f, z0)); K(cx, z0).Box(stepStone, P(cx + 0.4f, h - 0.35f, z0), new Vector3(0.84f, 0.8f, 2.6f)); }
                    for (float x = -2550; x < -2396; x += 9) { float cx = x + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f); Town.EuroTree(L, G(cx, z0 + 2), ((int)-x / 9) % 3 == 0 ? Town.EuroPlant.Lemon : Town.EuroPlant.Oleander, ((int)-x / 9) % 3 == 0 ? 2.6f : 1.5f); if (((int)-x / 9) % 3 == 1) Town.EuroLamp(L, G(cx, z0 - 1.8f), 0); }
                    continue;
                }
                for (float x = -2556; x < -2390; x += 11)
                {
                    if (rnd.NextDouble() < 0.18f) { float gx = x + 5 + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f); Town.EuroTree(L, G(gx, z + 4), RI(0, 2) == 0 ? Town.EuroPlant.Lemon : Town.EuroPlant.Umbrella, RI(0, 2) == 0 ? 3.4f : 6.5f); continue; }
                    float cx = x + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f);
                    House(Rect.MinMaxRect(cx, z, cx + R(7.5f, 10), z + R(7.5f, 10.5f)), "riviera", RI(2, 4), RI(0, 100000), rnd.NextDouble() < 0.7f);
                }
                if (row2 % 6 == 0) yield return null;
            }
            // The church with its glazed yellow-and-green tile dome and a bell tower.
            var cc = new Vector2(-2470 + 28 * Mathf.Sin(610 / 130f) + 12 * Mathf.Sin(610 / 37f), 610);
            float ch = Height(cc.x, cc.y);
            var kk = K(cc.x, cc.y);
            var front = EuroTex.Stucco("#F3EEE4"); var yellow = Shapes.Mat(Shapes.Hex("#D9A520"), 0.75f); var green = Shapes.Mat(Shapes.Hex("#2E7D4F"), 0.75f); var trimW = EuroTex.Stucco("#E3C98C");
            kk.Block(front, P(cc.x, ch - 8, cc.y), new Vector3(16, 22, 26), 0, 0.5f); kk.Gable(roof, front, P(cc.x, ch + 14, cc.y + 9), 8, 16, 3, 90, 0.3f, 0.5f);
            foreach (int e in new[] { -1, 1 }) for (int b = 0; b < 4; b++) { float z = cc.y - 9.5f + b * 6.4f; kk.Box(trimW, P(cc.x + e * 8, ch + 3, z - 3.2f), new Vector3(0.5f, 22, 0.8f)); kk.Box(trimW, P(cc.x + e * 8, ch + 7, z), new Vector3(0.3f, 5, 2.6f)); kk.Box(dark, P(cc.x + e * 8.05f, ch + 7, z), new Vector3(0.3f, 4, 1.7f)); }
            Town.EuroLedge(kk, trimW, P(cc.x + 8, ch + 13.2f, cc.y - 13), P(cc.x + 8, ch + 13.2f, cc.y + 13), 0.8f, 0.7f); Town.EuroLedge(kk, trimW, P(cc.x - 8, ch + 13.2f, cc.y + 13), P(cc.x - 8, ch + 13.2f, cc.y - 13), 0.8f, 0.7f); ChurchFront(kk, P(cc.x - 8, ch - 0.4f, cc.y - 13), P(cc.x + 8, ch - 0.4f, cc.y - 13), front, 16, 3);
            kk.Cyl(front, P(cc.x, ch + 14, cc.y), 6.3f, 4, 24, false); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; kk.Box(trimW, P(cc.x + Mathf.Cos(a) * 6.35f, ch + 16, cc.y + Mathf.Sin(a) * 6.35f), new Vector3(0.5f, 4, 0.7f), -a * Mathf.Rad2Deg); kk.Box(dark, P(cc.x + Mathf.Cos(a + 0.26f) * 6.2f, ch + 16, cc.y + Mathf.Sin(a + 0.26f) * 6.2f), new Vector3(0.3f, 2.4f, 1.3f), -(a + 0.26f) * Mathf.Rad2Deg); } kk.Cyl(trimW, P(cc.x, ch + 18, cc.y), 6.9f, 0.5f, 24);
            // The dome in diamonds of glazed tile.
            for (int ring = 0; ring < 9; ring++) for (int i = 0; i < 24; i++) { Vector3 D(int a, int f) { float g = a * Mathf.PI / 12, q = f * Mathf.PI / 2 / 9; return P(cc.x + Mathf.Cos(g) * Mathf.Cos(q) * 6.5f, ch + 18.5f + Mathf.Sin(q) * 7.2f, cc.y + Mathf.Sin(g) * Mathf.Cos(q) * 6.5f); } int w = (i + ring) % 4; kk.Quad(w == 0 ? green : w == 2 ? yellow : (i - ring + 48) % 4 == 1 ? Shapes.Mat(Shapes.Hex("#2F6F9A"), 0.75f) : yellow, D(i + 1, ring), D(i + 1, ring + 1), D(i, ring + 1), D(i, ring), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            Town.EuroDome(kk, green, trimW, P(cc.x, ch + 25.2f, cc.y), 0.8f, 0.4f, 0, 0.8f, 10, 3);
            var bt = new Vector2(cc.x + 6, cc.y - 16); kk.Block(front, P(bt.x, ch - 8, bt.y), new Vector3(6, 27, 6), 0, 0.5f); for (int i = 0; i < 4; i++) { var c0 = new[] { new Vector2(-3, -3), new Vector2(3, -3), new Vector2(3, 3), new Vector2(-3, 3) }; var u = bt + c0[i]; var v = bt + c0[(i + 1) % 4]; foreach (float y in new[] { 5f, 12f, 18.4f, 25.4f }) Town.EuroLedge(kk, trimW, P(u.x, ch + y, u.y), P(v.x, ch + y, v.y), 0.6f, 0.45f); Town.EuroArches(kk, front, P(u.x, ch + 19, u.y), P(v.x, ch + 19, v.y), 6.5f, 1, 0.42f, 3.8f, 1, 0.8f, null, trimW, true); }
            kk.Cyl(front, P(bt.x, ch + 26, bt.y), 2.6f, 2.2f, 8); Town.EuroDome(kk, green, yellow, P(bt.x, ch + 28.2f, bt.y), 2.8f, 3.4f, 8, 0.5f, 16, 5); kk.Cyl(Shapes.Mat(Shapes.Hex("#7A6236"), 0.6f), P(bt.x, ch + 21.4f, bt.y), 0.85f, 1.2f, 12, true, 0.5f, 0.35f);
            Solid(cc.x - 8, cc.y - 19, cc.x + 9, cc.y + 13);
            yield return null;

            // Lemon groves on the clifftop, little whitewashed huts among them.
            for (float x = -2340; x < -1760; x += 16)
                for (float z = 40; z < 1440; z += 16)
                {
                    if (L.NearWay(new Vector2(L.Origin.x + x, L.Origin.y + z), 5) != null) continue;   // the roads
                    if (((int)(x / 90) + (int)(z / 140)) % 3 == 0) continue;   // fields between groves
                    Town.EuroTree(L, G(x + R(-1, 1), z + R(-1, 1)), Town.EuroPlant.Lemon, R(3, 4));
                }
            for (float z = 60; z < 1440; z += 140)
                for (float x = -2340; x < -1760; x += 54) { var at = G(x, z); K(x, z).Block(EuroTex.Stucco("#F3EEE4"), at - Vector3.up * 0.5f, new Vector3(1.8f, 2.4f, 1.8f), 0, 0.5f); K(x, z).Hip(roof, at + Vector3.up * 1.9f, 1.8f, 1.8f, 0.6f, 0, 0.2f, 0.5f); K(x, z).Box(Shapes.Mat(Shapes.Hex("#3E7F86"), 0.3f), at + new Vector3(0, 0.75f, -0.9f), new Vector3(0.8f, 1.7f, 0.08f)); }
            yield return null;
            // The coast road: in from Aurelia along the hills, across the clifftop to Positina.
            Cypresses("Strada Costiera", 12, 16, 3.5f); Cypresses("Strada dei Limoni", 20, 24, 3);
            // A belvedere with a lemon kiosk at the cliff edge above the town.
            var bv = new Vector2(CliffTop + 12, 330); float bh = Height(bv.x, bv.y); var bk = K(bv.x, bv.y);
            bk.Block(travertine, P(bv.x, bh - 3, bv.y), new Vector3(10, 3.2f, 14), 0, 0.5f); bk.Ground(EuroTex.Slabs("#E4DAC6"), L.R(bv.x - 5, bv.y - 7, bv.x + 5, bv.y + 7), bh + 0.21f, 0.5f);
            Town.EuroRailing(L, travertine, P(bv.x - 4.8f, bh + 0.2f, bv.y - 7), P(bv.x - 4.8f, bh + 0.2f, bv.y + 7), 1.1f); Town.EuroRailing(L, travertine, P(bv.x - 4.8f, bh + 0.2f, bv.y + 6.8f), P(bv.x, bh + 0.2f, bv.y + 6.8f), 1.1f);
            Solid(bv.x - 5.3f, bv.y - 7, bv.x - 4.7f, bv.y + 7); Town.EuroBenchAt(L, P(bv.x - 2.6f, bh + 0.2f, bv.y - 3), 270, false); Town.EuroLamp(L, P(bv.x - 4, bh + 0.2f, bv.y - 6), 1);
            var ks = P(bv.x + 2, bh + 0.2f, bv.y + 4.6f); bk.Block(lemon, ks, new Vector3(2.4f, 1.05f, 1.2f), 0, 0.5f); bk.Box(white, ks + Vector3.up * 1.09f, new Vector3(2.6f, 0.08f, 1.4f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) bk.Block(white, ks + new Vector3(e * 1.15f, 0, f * 0.55f), new Vector3(0.08f, 2.4f, 0.08f)); for (int i = 0; i < 8; i++) bk.Box(i % 2 == 0 ? lemon : white, ks + new Vector3(-1.23f + i * 0.35f, 2.42f, -0.1f), new Vector3(0.35f, 0.05f, 1.9f), Quaternion.Euler(-9, 0, 0), Vector2.one * 0.5f, true, true); for (int i = 0; i < 15; i++) bk.Dome(lemon, ks + new Vector3(-0.8f + i % 5 * 0.13f, 1.14f + i / 10 * 0.08f, -0.3f + i / 5 % 2 * 0.13f), 0.06f, 0.1f, 6, 2);
            L.Spots.Add(("Positina", P(CliffTop + 12, 0, 316), 270));
            L.Spots.Add(("Costa Limone beach", P(-2585, 0, 640), 270));
            L.Districts.Insert(0, (L.R(-3000, -400, -1400, 1500), "Costa Limone"));
        }

        // ---------- Val d'Oro ----------

        static readonly List<(Rect r, int kind)> fields = new List<(Rect, int)>();

        static IEnumerator Hills()
        {
            sun = Surf.Get("dirt", "#B8A040", 1, true) ?? Shapes.Mat(Shapes.Hex("#E9C334"), 0.05f); wheat = Surf.Get("grass", "#D8B867", 1.6f, true) ?? Shapes.Mat(Shapes.Hex("#D8B867"), 0.05f); field = Look.Dirt(1);
            olive = Shapes.Mat(Shapes.Hex("#7F8F62"), 0.08f);
            fields.Clear();
            var fr = new System.Random(77);
            for (float x = 1500; x < 2980; x += 120)
                for (float z = 460; z < 1480; z += 110)
                {
                    if ((new Vector2(x + 55, z + 50) - Monte).magnitude < MonteR + 60) continue;
                    if (Mathf.Abs(z + 55 - 600) < 60 || Mathf.Abs(x + 60 - 2300) < 70) { if (fr.NextDouble() < 0.6f) continue; }
                    fields.Add((Rect.MinMaxRect(x + 4, z + 4, x + 116, z + 106), fr.Next(0, 4)));
                }
            Material Pick(float x, float z, float slope)
            {
                foreach (var (r, kind) in fields) if (r.Contains(new Vector2(x, z))) return kind == 0 ? field : kind == 1 ? sun : kind == 2 ? wheat : grass;
                return grass;
            }
            TerrainMesh(Rect.MinMaxRect(1400, 400, 3000, 1500), 10, Pick);
            yield return null;
            // Vine rows, sunflowers, round bales in the wheat, olive trees.
            int n = 0;
            foreach (var (r, kind) in fields)
            {
                if (kind == 0)
                    for (float z = r.yMin + 2; z < r.yMax - 1; z += 3)
                        for (float x = r.xMin + 2; x < r.xMax - 12; x += 13) VineRow(G(x, z), G(Mathf.Min(x + 13, r.xMax - 1), z));
                else if (kind == 1) { for (float z = r.yMin + 5; z < r.yMax - 4; z += 10) for (float x = r.xMin + 5; x < r.xMax - 4; x += 10) if (L.NearWay(new Vector2(L.Origin.x + x, L.Origin.y + z), 6) == null) Sunflowers(x, z); }
                else if (kind == 2) for (int b = 0; b < 7; b++) { float x = r.xMin + 10 + b * 37 % 92, z = r.yMin + 8 + b * 53 % 84; var at = G(x, z) + Vector3.up * 0.7f; float yaw = b * 40; Town.EuroThing(L, at, 1.2f, 1, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); var hay = Shapes.Mat(Shapes.Hex("#D9BC72"), 0.05f); k.Tube(hay, p - q * Vector3.right * 0.7f, p + q * Vector3.right * 0.7f, 0.75f, 14); foreach (int e in new[] { -1, 1 }) for (int i = 1; i < 4; i++) k.Tube(Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#C9A95E" : "#E3CB88"), 0.05f), p + q * Vector3.right * e * 0.7f, p + q * Vector3.right * e * (0.7f + i * 0.004f), 0.75f - i * 0.17f, 12); }); }
                else
                    for (float z = r.yMin + 6; z < r.yMax; z += 12)
                        for (float x = r.xMin + 6; x < r.xMax; x += 12) if (L.NearWay(new Vector2(L.Origin.x + x, L.Origin.y + z), 2.5f) == null) Town.EuroTree(L, G(x, z), Town.EuroPlant.Olive, R(3.6f, 4.8f));
                if (++n % 20 == 0) yield return null;
            }
            // Farmhouses on the hilltops with a cypress lane.
            for (int f = 0; f < 22; f++)
            {
                float x = R(1520, 2950), z = R(480, 1460);
                if ((new Vector2(x, z) - Monte).magnitude < MonteR + 70 || Mathf.Abs(z - 600) < 20 || Mathf.Abs(x - 2300) < 20) continue;
                Farm(x, z);
            }
            yield return null;
            // The road from Aurelia and up to the town gate.
            Cypresses("Strada del Vino", 12, 16, 3.5f); Cypresses("Salita di Montecielo", 12, 16, 3.5f);
            yield return null;
            Montecielo();
            L.Spots.Add(("Montecielo", P(2300, 0, 915), 0));
            L.Spots.Add(("Val d'Oro vineyards", P(1900, 0, 600), 90));
            L.Districts.Insert(0, (L.R(1400, 400, 3000, 1500), "Val d'Oro"));
        }

        static void Montecielo()
        {
            float cx = Monte.x, cz = Monte.y, top = monteTop;
            var k = K(cx, cz);
            var wallM = EuroTex.Stone("#BFA67F"); var pale = EuroTex.Stone("#D6C49C"); var shade = Shapes.Mat(Shapes.Hex("#2E2620"), 0.1f);
            // Cobbles over the hilltop.
            k.Hill(EuroTex.Cobble("#8A7A68"), P(cx - MonteR, top + 0.03f, cz - MonteR), P(cx - MonteR, top + 0.03f, cz + MonteR), P(cx + MonteR, top + 0.03f, cz + MonteR), P(cx + MonteR, top + 0.03f, cz - MonteR),
                new Vector2(0, 0), new Vector2(0, MonteR), new Vector2(MonteR, MonteR), new Vector2(MonteR, 0));
            // The walls, with battlements, round towers and a gate on the south.
            const int N = 48;
            for (int i = 0; i < N; i++)
            {
                float a0 = Mathf.PI * 2 * i / N, a1 = Mathf.PI * 2 * (i + 1) / N, deg = i * 360f / N;
                if (deg > 262 && deg < 277) continue;
                float r = MonteR - 6;
                var p0 = new Vector2(cx + Mathf.Cos(a0) * r, cz + Mathf.Sin(a0) * r); var p1 = new Vector2(cx + Mathf.Cos(a1) * r, cz + Mathf.Sin(a1) * r);
                var mid = (p0 + p1) / 2; var kk = K(mid.x, mid.y); float yaw = Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg - 90, len = (p1 - p0).magnitude; var q = Quaternion.Euler(0, yaw, 0);
                float lowest = Mathf.Min(Height(p0.x, p0.y), Height(p1.x, p1.y));
                kk.Block(wallM, P(mid.x, lowest - 4, mid.y), new Vector3(len + 0.4f, top - lowest + 12.4f, 2.2f), yaw, 0.5f); kk.Block(wallM, P(mid.x, lowest - 4, mid.y), new Vector3(len + 0.6f, top - lowest + 5.5f, 3.2f), yaw, 0.5f);
                kk.Box(pale, P(mid.x, top + 8.2f, mid.y), new Vector3(len + 0.5f, 0.4f, 2.9f), yaw, 0.5f, true, true); for (int m = 0; m < 6; m++) foreach (int e in new[] { -1, 1 }) { var c = P(mid.x, top + 9.2f, mid.y) + q * new Vector3((m + 0.5f) * len / 6 - len / 2, 0, e * 0.95f); if (m % 2 == 0) kk.Box(wallM, c, new Vector3(len / 6, 1.6f, 0.45f), q, Vector2.one * 0.5f); if (m % 2 == 1) kk.Box(pale, c - Vector3.up * 1.2f + q * new Vector3(0, 0, e * 0.4f), new Vector3(0.35f, 0.7f, 0.5f), q, Vector2.one * 0.5f, true, true); }
                if (i % 2 == 0) foreach (int e in new[] { -1, 1 }) kk.Box(shade, P(mid.x, top + 5, mid.y) + q * new Vector3(0, 0, e * 1.09f), new Vector3(0.22f, 1.5f, 0.1f), q, Vector2.one * 0.5f);
                Solid(mid.x - 3, mid.y - 3, mid.x + 3, mid.y + 3);
                if (i % 6 != 0) continue;
                kk.Cyl(wallM, P(mid.x, lowest - 4, mid.y), 4.2f, top - lowest + 6, 16, false, 0.5f, 3.6f); kk.Cyl(wallM, P(mid.x, top + 2, mid.y), 3.6f, 10.4f, 16); kk.Cyl(pale, P(mid.x, top + 11.4f, mid.y), 3.6f, 1, 16, true, 0.5f, 4.2f); kk.Cyl(wallM, P(mid.x, top + 12.4f, mid.y), 4.1f, 1.2f, 16); for (int m = 0; m < 9; m++) { float a = m * Mathf.PI / 4.5f; kk.Box(wallM, P(mid.x + Mathf.Cos(a) * 3.8f, top + 14.2f, mid.y + Mathf.Sin(a) * 3.8f), new Vector3(0.5f, 1.3f, 1.2f), -a * Mathf.Rad2Deg); }
                kk.Cyl(roof, P(mid.x, top + 13.8f, mid.y), 3.5f, 3, 16, true, 0.5f, 0.1f);
            }
            // The gate between its two square towers, the lily banners over it.
            float gz = cz - MonteR + 6; foreach (int e in new[] { -1, 1 }) { k.Block(wallM, P(cx + e * 8.6f, top - 5, gz), new Vector3(5, 21, 6), 0, 0.5f); k.Box(pale, P(cx + e * 8.6f, top + 15.4f, gz), new Vector3(5.8f, 0.5f, 6.8f), 0, 0.5f, true, true); for (int m = 0; m < 3; m++) foreach (int f in new[] { -1, 1 }) k.Block(wallM, P(cx + e * 8.6f + (m - 1) * 2.1f, top + 15.6f, gz + f * 3), new Vector3(1.2f, 1.5f, 0.6f)); k.Box(shade, P(cx + e * 8.6f, top + 9, gz - 3.02f), new Vector3(0.5f, 2, 0.1f)); k.Box(Shapes.Mat(Shapes.Hex(e < 0 ? "#A8322A" : "#E3C25A"), 0.1f), P(cx + e * 8.6f, top + 5, gz - 3.1f), new Vector3(1.3f, 4, 0.06f)); }
            Town.EuroArches(k, wallM, P(cx - 6.2f, top - 0.5f, gz - 2), P(cx + 6.2f, top - 0.5f, gz - 2), 12, 1, 0.72f, 4.4f, 2, 4, null, pale, true); k.Box(pale, P(cx, top + 11.6f, gz), new Vector3(12.4f, 0.5f, 5), 0, 0.5f, true, true); for (int m = 0; m < 4; m++) k.Block(wallM, P(cx - 4.6f + m * 3.1f, top + 11.8f, gz - 2), new Vector3(1.6f, 1.5f, 0.6f)); for (int m = 0; m < 9; m++) k.Box(dark, P(cx - 4 + m, top + 8.9f, gz - 0.6f), new Vector3(0.12f, 2.6f, 0.12f)); k.Box(dark, P(cx, top + 8, gz - 0.6f), new Vector3(8.6f, 0.12f, 0.12f));
            // Tall towers of rough stone, slits, a crown of battlements.
            for (int t = 0; t < 11; t++)
            {
                float a = t * 2.4f, rr = 20 + (t * 13) % 55;
                float x = cx + Mathf.Cos(a) * rr, z = cz + Mathf.Sin(a) * rr;
                float h = 26 + (t * 7) % 24; var m = t % 3 == 0 ? pale : wallM;
                k.Block(m, P(x, top, z), new Vector3(7, h, 7), 0, 0.5f); k.Block(m, P(x, top, z), new Vector3(7.5f, 1.6f, 7.5f)); k.Box(pale, P(x, top + h - 0.2f, z), new Vector3(7.8f, 0.5f, 7.8f), 0, 0.5f, true, true); for (int q = 0; q < 4; q++) for (int e = -1; e <= 1; e++) { var d = Quaternion.Euler(0, q * 90, 0); k.Box(m, P(x, top + h + 0.8f, z) + d * new Vector3(e * 2.8f, 0, 3.6f), new Vector3(1.4f, 1.6f, 0.5f), d, Vector2.one * 0.5f); }
                for (int q = 0; q < 4; q++) { var d = Quaternion.Euler(0, q * 90, 0); for (float y = 7 + q; y < h - 3; y += 6.5f) k.Box(shade, P(x, top + y, z) + d * new Vector3((q + t) % 3 - 1, 0, 3.5f), new Vector3(0.5f, 1.5f, 0.06f), d, Vector2.one * 0.5f); k.Box(pale, P(x, top + h - 4, z) + d * new Vector3(0, 0, 3.5f), new Vector3(1.9f, 3, 0.12f), d, Vector2.one * 0.5f); k.Box(shade, P(x, top + h - 4, z) + d * new Vector3(0, 0, 3.52f), new Vector3(1.3f, 2.4f, 0.14f), d, Vector2.one * 0.5f); for (int j = 0; j < 8; j++) k.Box(shade, P(x, top + 3 + j * 37 % (int)(h - 5), z) + d * new Vector3(-2.6f + j % 4 * 1.7f, 0, 3.5f), new Vector3(0.16f, 0.16f, 0.05f), d, Vector2.one * 0.5f); }
                Solid(x - 3.5f, z - 3.5f, x + 3.5f, z + 3.5f);
            }
            // Stone houses along two crossing lanes, a piazza with a well in the middle.
            for (int i = 0; i < 46; i++)
            {
                float x = cx + R(-78, 78), z = cz + R(-78, 78);
                if (Mathf.Abs(x - cx) < 8 || Mathf.Abs(z - cz) < 8 || (new Vector2(x, z) - Monte).magnitude > MonteR - 16 || (new Vector2(x, z) - Monte).magnitude < 22) continue;
                float w = R(7, 12), d = R(7, 11);
                var r = Rect.MinMaxRect(x - w / 2, z - d / 2, x + w / 2, z + d / 2);
                bool hit = Mathf.Abs(x - cx) < 4 + w / 2 || Mathf.Abs(z - cz) < 4 + d / 2; foreach (var s in L.Solids) if (!hit && s.Overlaps(L.R(r.xMin - 0.4f, r.yMin - 0.4f, r.xMax + 0.4f, r.yMax + 0.4f))) hit = true; if (hit || L.R(cx + 19, cz + 2, cx + 41, cz + 36).Overlaps(L.R(r.xMin, r.yMin, r.xMax, r.yMax))) continue;
                House(r, "tuscan", RI(2, 4), RI(0, 100000), false);
            }
            for (int i = 0; i < 9; i++) { float s = -70 + i * 17.5f; if (Mathf.Abs(s) > 12) { Town.EuroLamp(L, P(cx + 3.4f, top + 0.04f, cz + s), 0); if (i % 2 == 0) Town.EuroTree(L, P(cx - 3.2f, top, cz + s), Town.EuroPlant.Oleander, 1.5f); } }
            for (int i = 0; i < 6; i++) { float a = i * 1.047f; Town.EuroCafe(L, P(cx + Mathf.Cos(a) * 10, top + 0.04f, cz + Mathf.Sin(a) * 10), i * 60, "#B8432F", false); }
            for (int s = 0; s < 3; s++) k.Cyl(travertine, P(cx, top + s * 0.18f, cz), 3 - s * 0.45f, 0.18f, 8); k.Cyl(wallM, P(cx, top + 0.5f, cz), 1.5f, 0.9f, 16, false); k.Cyl(travertine, P(cx, top + 1.4f, cz), 1.65f, 0.16f, 16, true); k.Disc(water, P(cx, top + 1.57f, cz), 1.2f, 16, 0.25f);
            foreach (int e in new[] { -1, 1 }) Town.EuroColumn(k, travertine, P(cx + e * 1.4f, top + 1.5f, cz), 0.13f, 2.2f, true, 8); k.Box(travertine, P(cx, top + 3.8f, cz), new Vector3(3.4f, 0.24f, 0.4f), 0, 0.5f, true, true); k.Tube(dark, P(cx - 0.12f, top + 3.4f, cz), P(cx + 0.12f, top + 3.4f, cz), 0.2f, 10); k.Tube(dark, P(cx, top + 3.4f, cz), P(cx, top + 2.3f, cz), 0.012f, 4); k.Cyl(bark, P(cx, top + 2, cz), 0.15f, 0.3f, 9, true, 0.5f, 0.19f);
            Solid(cx - 1.7f, cz - 1.7f, cx + 1.7f, cz + 1.7f);
            // The cathedral in bands of white and green marble: three carved doors, a rose window, gables, a striped tower.
            var wht = EuroTex.Stucco("#EEEAE0"); var grn = EuroTex.Stucco("#4F7A64"); var gold = Shapes.Mat(Shapes.Hex("#D9B04A"), 0.6f); float x0 = cx + 20, x1 = cx + 40, z0 = cz + 5;
            for (int b = 0; b < 16; b++) k.Block(b % 2 == 0 ? wht : grn, P(cx + 30, top + b * 1.2f, cz + 20.3f), new Vector3(20 - (b % 2) * 0.04f, 1.2f, 29.4f), 0, 0.5f); k.Gable(roof, wht, P(cx + 30, top + 19.2f, cz + 20.3f), 29.4f, 20, 5, 90, 0.4f, 0.5f);
            foreach (var (t, w, h) in new[] { (0.17f, 2.4f, 7.5f), (0.5f, 3.4f, 9.5f), (0.83f, 2.4f, 7.5f) }) { float x = Mathf.Lerp(x0, x1, t); for (int s = 0; s < 3; s++) Town.EuroArches(k, s == 1 ? grn : wht, P(x - w + s * 0.35f, top, z0 - 0.6f + s * 0.25f), P(x + w - s * 0.35f, top, z0 - 0.6f + s * 0.25f), h - s * 0.5f, 1, 0.74f, h * 0.44f, 1, 0.25f, s == 2 ? Shapes.Mat(Shapes.Hex("#4A3222"), 0.3f) : null, gold); Town.EuroPediment(k, wht, wht, P(x - w - 0.2f, top + h, z0 - 0.7f), P(x + w + 0.2f, top + h, z0 - 0.7f), w * 1.3f, 0.6f); k.Tube(gold, P(x, top + h + w * 0.45f, z0 - 0.65f), P(x, top + h + w * 0.45f, z0 - 0.85f), w * 0.26f, 14); }
            var rose = P(cx + 30, top + 17.4f, z0 + 0.5f); k.Tube(wht, rose, rose + Vector3.back * 0.7f, 2.6f, 26); k.Tube(Shapes.Mat(Shapes.Hex("#2C3A5A"), 0.85f), rose, rose + Vector3.back * 0.74f, 2.1f, 26); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Tube(wht, rose + Vector3.back * 0.76f, rose + new Vector3(Mathf.Cos(a) * 2.1f, Mathf.Sin(a) * 2.1f, -0.76f), 0.07f, 5); } k.Tube(gold, rose, rose + Vector3.back * 0.85f, 0.45f, 14);
            foreach (float x in new[] { x0, x0 + 6.6f, x1 - 6.6f, x1 }) { k.Block(wht, P(x, top, z0), new Vector3(1.1f, 21.5f, 1.4f)); k.Cyl(wht, P(x, top + 21.5f, z0), 0.75f, 3.2f, 4, true, 0.5f, 0.02f); }
            for (int e = -1; e <= 1; e += 2) for (int b = 0; b < 4; b++) { float z = cz + 10 + b * 6.6f; k.Box(wht, P(cx + 30 + e * 10, top + 10, z), new Vector3(0.4f, 8, 1.8f)); k.Box(Shapes.Mat(Shapes.Hex("#2C3A5A"), 0.85f), P(cx + 30 + e * 10.08f, top + 10, z), new Vector3(0.4f, 7, 1.1f)); }
            Solid(cx + 20, cz + 5, cx + 40, cz + 35);
        }

        // ---------- Laguna Serena ----------

        const float IsW = 1800, IsE = 2620, IsS = -1150, IsN = -20, GrandS = -560, GrandN = -520;

        static IEnumerator Laguna()
        {
            var lag = EuroTex.Water("#4F8C8A");
            for (float x = 1400; x < 3000; x += 200)
                for (float z = -1600; z < 400; z += 200)      // on the same squares the country is switched on and off by
                    K(x + 100, z + 100).Ground(lag, L.R(x, Mathf.Max(z, -1500), x + 200, Mathf.Min(z + 200, 400)), Town.OceanY, 0.25f);
            L.Water.Add(L.R(1400, -1500, 3000, 400));
            var shore = Shapes.Mat(Shapes.Hex("#A99D84"), 0.1f);
            // The mainland shore along the city's edge.
            K(1350, -500).Box(stone, P(1402, -0.6f, -550), new Vector3(4, 1.4f, 1900), 0, 0.5f); L.Dry.Add(L.R(1399, -1500, 1403.8f, 400));
            // The causeway from the city to the island.
            L.Dry.Add(L.R(1390, -308, IsW + 2, -292));
            for (float x = 1400; x < IsW; x += 100)
            {
                var k = K(x + 50, -300);
                k.Box(travertine, P(x + 50, -0.3f, -300), new Vector3(100, 0.8f, 16), 0, 0.5f);
                k.Ground(asphalt, L.R(x, -306, x + 100, -294), 0.12f, 0.25f);
                k.Box(travertine, P(x + 50, 0.6f, -307.6f), new Vector3(100, 1.0f, 0.5f), 0, 0.5f);
                k.Box(travertine, P(x + 50, 0.6f, -292.4f), new Vector3(100, 1.0f, 0.5f), 0, 0.5f);
                for (float a = x + 8; a < x + 100; a += 16) k.Block(stone, P(a, Town.OceanY - 2, -300), new Vector3(3, 2.4f, 15), 0, 0.5f);
                Lamp(k, P(x + 25, -307.2f)); if (x != 1600) Lamp(k, P(x + 75, -292.8f));      // the viaduct crosses there
            }
            L.Roads.Add(L.R(1300, -306, IsW, -294));
            // The back of a corner house in Oltrefiume, between its two neighbours: the yard stops at a wall there.
            K(623, -222).Box(EuroTex.Stone("#CDBFA2"), P(623.3f, 6, -221.35f), new Vector3(3.9f, 12, 0.24f), 0, 0.5f);
            Solid(1399.6f, -308.2f, IsW, -307.4f); Solid(1399.6f, -292.6f, IsW, -291.8f);
            yield return null;

            // The island: blocks of palazzi between little canals (rii) and lanes (calli).
            L.Dry.Add(L.R(IsW, IsS, IsE, IsN));
            var rii = new List<float>(); for (float x = IsW + 92; x < IsE - 40; x += 100) rii.Add(x);
            var calli = new List<float>(); for (float z = IsS + 60; z < IsN - 30; z += 62) if (z < GrandS - 20 || z > GrandN + 20) calli.Add(z);
            const float RioW = 8, CalleW = 5;
            var piazza = Rect.MinMaxRect(2380, IsS + 10, IsE - 4, -950);
            // Grand canal across the middle and the rii north-south; bridges keep the calli dry.
            L.Canals.Add(L.R(IsW - 2, GrandS, 2190, GrandN)); L.Canals.Add(L.R(2210, GrandS, 2445, GrandN)); L.Canals.Add(L.R(2455, GrandS, IsE + 2, GrandN));
            foreach (var rx in rii)
            {
                float prev = IsS - 2;
                var stops = new List<float>(calli); stops.Add(IsN + 2);
                foreach (var cz in stops)
                {
                    float top = cz >= IsN ? IsN + 2 : cz - CalleW / 2;
                    float lo = prev;
                    if (rx > piazza.xMin - 6 && rx < piazza.xMax + 6) lo = Mathf.Max(lo, piazza.yMax);   // the piazza is paved over the old canal
                    if (top - lo > 1) L.Canals.Add(L.R(rx - RioW / 2, lo, rx + RioW / 2, top));
                    prev = cz + CalleW / 2;
                }
            }
            // Paving (fondamenta) everywhere that isn't canal, with stone edges.
            var pave = EuroTex.Slabs("#C9BFAE");
            var xsI = new List<float> { IsW }; foreach (var rx in rii) { xsI.Add(rx - RioW / 2); xsI.Add(rx + RioW / 2); } xsI.Add(IsE);
            for (int i = 0; i + 1 < xsI.Count; i += 2)
            {
                float x0 = xsI[i], x1 = xsI[i + 1];
                foreach (var (z0, z1) in new[] { (IsS, GrandS), (GrandN, IsN) })
                {
                    for (float z = z0; z < z1; z += 100)
                    {
                        float ze = Mathf.Min(z1, z + 100);
                        var k = K((x0 + x1) / 2, (z + ze) / 2);
                        k.Ground(pave, L.R(x0, z, x1, ze), 0.05f, 0.5f);
                        k.Box(stone, P(x0, -0.6f, (z + ze) / 2), new Vector3(0.6f, 1.3f, ze - z), 0, 0.5f);
                        k.Box(stone, P(x1, -0.6f, (z + ze) / 2), new Vector3(0.6f, 1.3f, ze - z), 0, 0.5f);
                    }
                    var kk = K((x0 + x1) / 2, z0);
                    kk.Box(stone, P((x0 + x1) / 2, -0.6f, z0), new Vector3(x1 - x0, 1.3f, 0.6f), 0, 0.5f);
                    kk.Box(stone, P((x0 + x1) / 2, -0.6f, z1), new Vector3(x1 - x0, 1.3f, 0.6f), 0, 0.5f);
                }
            }
            // Footbridges over every rio where a calle crosses, arched, with railings.
            foreach (var rx in rii)
                foreach (var cz in calli)
                {
                    if (piazza.Contains(new Vector2(rx, cz))) continue;
                    var bk = P(rx, 0, cz); Town.EuroThing(L, bk, 6, 3, (kk, p) =>
                    {
                        // Shallow steps up and over, a true arch below, stone rails that follow the rise.
                        const int steps = 16; const float half = 6.2f; float Y(float t) => 1.35f * (1 - t * t); int s = 0;
                        for (; s < steps; s++) { float t0 = -1 + 2f * s / steps, t1 = -1 + 2f * (s + 1) / steps, y = Mathf.Max(Y(t0), Y(t1)); kk.Box(travertine, p + new Vector3((t0 + t1) / 2 * half, y - 0.12f, 0), new Vector3(half * 2 / steps + 0.02f, 0.3f, CalleW), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { var a = p + new Vector3(t0 * half, Y(t0), e * (CalleW / 2 - 0.1f)); var b = p + new Vector3(t1 * half, Y(t1), e * (CalleW / 2 - 0.1f)); var d = b - a; var q = Quaternion.LookRotation(d); kk.Box(brick, (a + b) / 2 + Vector3.up * 0.3f, new Vector3(0.24f, 0.95f, d.magnitude + 0.04f), q, Vector2.one * 0.5f); kk.Box(travertine, (a + b) / 2 + Vector3.up * 0.84f, new Vector3(0.38f, 0.14f, d.magnitude + 0.06f), q, Vector2.one * 0.5f, true, true); if (Mathf.Abs(t0) * half < RioW / 2 + 0.6f) { kk.Box(travertine, (a + b) / 2 - Vector3.up * 0.38f + new Vector3(0, 0, e * 0.06f), new Vector3(0.3f, 0.4f, d.magnitude + 0.05f), q, Vector2.one * 0.5f, true, true); } } }
                        foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { var at = p + new Vector3(e * half, 0, f * (CalleW / 2 - 0.1f)); kk.Block(travertine, at, new Vector3(0.5f, 1.15f, 0.5f)); kk.Dome(travertine, at + Vector3.up * 1.15f, 0.2f, 0.3f, 8, 3); }
                    });
                }
            yield return null;
            // The palazzi: rows along each block, faces on the canals and calli.
            var zsI = new List<float> { IsS }; foreach (var c in calli) { if (c < GrandS) { zsI.Add(c - CalleW / 2); zsI.Add(c + CalleW / 2); } } zsI.Add(GrandS);
            var zsN = new List<float> { GrandN }; foreach (var c in calli) { if (c > GrandN) { zsN.Add(c - CalleW / 2); zsN.Add(c + CalleW / 2); } } zsN.Add(IsN);
            int count = 0;
            foreach (var zl in new[] { zsI, zsN })
                for (int j = 0; j + 1 < zl.Count; j += 2)
                    for (int i = 0; i + 1 < xsI.Count; i += 2)
                    {
                        float x0 = xsI[i] + 1.6f, x1 = xsI[i + 1] - 1.6f, z0 = zl[j] + 1.6f, z1 = zl[j + 1] - 1.6f;
                        if (x1 - x0 < 12 || z1 - z0 < 12) continue;
                        if (piazza.Overlaps(Rect.MinMaxRect(x0, z0, x1, z1))) { VeniceBlock(x0, x1, z0, z1, piazza); continue; }
                        VeniceBlock(x0, x1, z0, z1, Rect.zero);
                        if (++count % 10 == 0) yield return null;
                    }
            yield return null;
            PiazzaLeone(piazza);
            // The big stone bridge with shops over the grand canal, and a wooden one further east.
            var kb = K(2200, -540); var shopW = EuroTex.Stone("#E8DDC8"); float Rise(float t) => 3.6f * (1 - t * t);
            foreach (int e in new[] { -1, 1 }) Town.EuroArches(kb, travertine, e < 0 ? P(2189, -2, GrandN) : P(2211, -2, GrandS), e < 0 ? P(2189, -2, GrandS) : P(2211, -2, GrandN), 5.4f, 1, 0.8f, -11.6f, 1, 11, null, marble);
            for (int s = 0; s < 44; s++) { float t0 = -1 + s / 22f, t1 = -1 + (s + 1) / 22f, y = Mathf.Max(Rise(t0), Rise(t1)); kb.Block(travertine, P(2200, Mathf.Max(0, y - 1.3f), -540 + (t0 + t1) * 13), new Vector3(22, Mathf.Min(y, 1.3f) + 0.01f, 26 / 22f + 0.02f), 0, 0.5f); }
            foreach (int e in new[] { -1, 1 })
            {
                // The shops climb the bridge in steps, six arches a side, the great arch at the top.
                for (int s = 0; s < 6; s++) { float t = (s + 0.5f) / 3 - 1; t *= 0.8f; if (s == 2 || s == 3) t *= 0.75f; float z = -540 + t * 24, y = Rise(t) - 0.4f; var c = P(2200 + e * 7.4f, y, z); kb.Block(shopW, c, new Vector3(4.6f, 4.4f, 3.7f)); foreach (int f in new[] { -1, 1 }) { float x = 2200 + e * 7.4f + f * 2.32f; Town.EuroArches(kb, shopW, f < 0 ? P(x, y, z + 1.85f) : P(x, y, z - 1.85f), f < 0 ? P(x, y, z - 1.85f) : P(x, y, z + 1.85f), 4.4f, 1, 0.68f, 2.1f, 1, 0.03f, Shapes.Mat(Shapes.Hex(f == -e ? new[] { "#5A3A2A", "#3E5A4A", "#6A2A2E" }[s % 3] : "#2C3438"), 0.6f), marble); } kb.Gable(roof, shopW, c + Vector3.up * 4.4f, 3.7f, 5, 1.2f, 90, 0.25f, 0.5f); }
                Town.EuroArches(kb, travertine, P(2200 + e * 5, 3.2f, -538), P(2200 + e * 5, 3.2f, -542), 6.4f, 1, 0.7f, 3.2f, 1, 0.8f, null, marble, true);
                for (int s = 0; s < 12; s++) { float t0 = -1 + s / 6f, t1 = -1 + (s + 1) / 6f; Town.EuroRailing(L, travertine, P(2200 + e * 10.8f, Rise(t0), -540 + t0 * 26), P(2200 + e * 10.8f, Rise(t1), -540 + t1 * 26), 1); }
            }
            Town.EuroPediment(kb, travertine, roof, P(2194.6f, 9.6f, -542), P(2205.4f, 9.6f, -542), 2.4f, 4);
            L.Dry.Add(L.R(2194, GrandS - 2, 2206, GrandN + 2));
            var kw = K(2450, -540); var deckW = Look.Wood("#7A5A3C"); var beam = Look.Wood("#5E4430"); float Up(float t) => 2.6f * (1 - t * t) + 0.25f;
            for (int s = 0; s < 60; s++) { float t = -1 + (s + 0.5f) / 30; kw.Box(s % 4 == 0 ? beam : deckW, P(2450, Up(t), -540 + t * 23), new Vector3(6, 0.1f, 0.72f), 0, 0.5f, true, true); }
            foreach (int e in new[] { -1, 1 }) for (int s = 0; s < 12; s++) { float t0 = -1 + s / 6f, t1 = -1 + (s + 1) / 6f; Vector3 V3(float t, float y) => P(2450 + e * 2.85f, Up(t) + y, -540 + t * 23); foreach (float y in new[] { -0.3f, 0.55f, 1.1f }) kw.Tube(y < 0 ? beam : deckW, V3(t0, y), V3(t1, y), y < 0 ? 0.2f : 0.06f, 6, false); kw.Tube(beam, V3(t0, -0.3f), V3(t0, 1.2f), 0.09f, 6); kw.Tube(beam, V3(t0, 0), V3(t1, 1.05f), 0.04f, 5); if (s % 3 == 0 && s > 0) kw.Cyl(beam, P(2450 + e * 2.6f, -3, -540 + t0 * 23), 0.22f, 3 + Up(t0), 8); }
            L.Dry.Add(L.R(2446, GrandS - 2, 2454, GrandN + 2));
            // On each landing: an old stone well with an iron lid, a bench, a lemon tree in a pot.
            foreach (var q in landings)
            {
                bool south = q.center.y < -540; float x = q.xMax - 1.6f, z = south ? q.yMin + 2.2f : q.yMax - 2.2f; var kq = K(x, z); var w = P(x, 0.05f, z);
                kq.Cyl(travertine, w, 1.5f, 0.16f, 8); kq.Cyl(travertine, w + Vector3.up * 0.16f, 0.72f, 0.85f, 8, false, 0.5f, 0.86f); kq.Cyl(marble, w + Vector3.up * 1.01f, 1, 0.16f, 8); kq.Cyl(dark, w + Vector3.up * 1.17f, 0.74f, 0.05f, 16); Solid(x - 1, z - 1, x + 1, z + 1);
                Town.EuroBenchAt(L, P(x - 4.6f, 0.05f, z), south ? 0 : 180, false); Town.EuroTree(L, P(x - 7, 0.05f, z), Town.EuroPlant.Lemon, 2.8f);
            }
            // Mooring poles striped like candy along the grand canal.
            for (float x = IsW + 20; x < IsE; x += 26) { Pole(x, GrandN - 2.2f, (int)x); Pole(x + 9, GrandS + 2.2f, (int)x + 1); if ((int)x % 3 == 0) { float bx = x + 4; bool gon = (int)x % 2 == 0; Town.EuroThing(L, P(bx, Town.OceanY + 0.25f, gon ? GrandN - 3.4f : GrandS + 3.4f), 6, 2, (kk, p) => { if (gon) Town.EuroGondola(kk, p, 90); else Town.EuroRowboat(kk, p, 90, "#2F6B7A", 6); }); } }
            foreach (var rx in rii) for (float z = IsS + 40; z < IsN - 20; z += 62) { if (piazza.Contains(new Vector2(rx, z)) || z > GrandS - 8 && z < GrandN + 8) continue; int i = (int)(rx + z); Town.EuroThing(L, P(rx - 2.6f, Town.OceanY + 0.15f, z), 3, 1, (kk, p) => Town.EuroRowboat(kk, p, 0, new[] { "#3E6F86", "#A8322A", "#4C6B45", "#D9A441", "#E8E4DC" }[i % 5], 5)); }
            // Two little islands out in the lagoon: the cypress cemetery and the glassmakers.
            var cem = Rect.MinMaxRect(2720, -700, 2900, -540);
            L.Dry.Add(L.R(cem.xMin, cem.yMin, cem.xMax, cem.yMax));
            K(2810, -620).Ground(lawn, L.R(cem.xMin, cem.yMin, cem.xMax, cem.yMax), 0.05f, 0.1f);
            K(2810, -620).Box(Shapes.Mat(Shapes.Hex("#B8603E"), 0.2f), P(2810, 1.4f, -700), new Vector3(180, 3.6f, 0.6f), 0, 0.5f);
            for (float x = 2730; x < 2900; x += 12) for (float z = -690; z < -545; z += 18) Cypress(K(x, z), P(x, 0, z));
            yield return null;
            L.Spots.Add(("Piazza del Leone", P(2480, 0, -1000), 0));
            L.Spots.Add(("Venice: the Arch Bridge", P(2203, 0, -512), 180));
            L.Districts.Insert(0, (L.R(1400, -1500, 3000, 400), "Venice"));
        }

        static void VeniceRow(float x0, float x1, float z0, float z1, Rect skip)
        {
            bool alongX = x1 - x0 >= z1 - z0;
            float a = alongX ? x0 : z0, b = alongX ? x1 : z1;
            for (float s = a; s < b - 4;)
            {
                float w = 3 * RI(2, 6); if (b - (s + w) < 7) w = b - s;
                var r = alongX ? Rect.MinMaxRect(s, z0, s + w, z1) : Rect.MinMaxRect(x0, s, x1, s + w);
                s += w;
                if (skip.width > 0 && skip.Overlaps(r)) continue;
                int floors = RI(3, 5), seed = RI(0, 100000);
                if (System.Array.Exists(landings, q => q.Overlaps(r))) continue;
                Town.EuroBuilding(r, "laguna", floors, seed);
            }
        }

        /// Little squares left open where the two big bridges come down.
        static readonly Rect[] landings = { Rect.MinMaxRect(2198.5f, -520, 2209, -508), Rect.MinMaxRect(2198.5f, -572, 2209, -560), Rect.MinMaxRect(2446, -520, 2454, -508), Rect.MinMaxRect(2446, -572, 2454, -560) };

        static void PiazzaLeone(Rect pz)
        {
            var k = K(pz.center.x, pz.center.y);
            k.Ground(EuroTex.Slabs("#A8A299"), L.R(pz.xMin, pz.yMin, pz.xMax, pz.yMax), 0.07f, 0.5f);
            var pale = EuroTex.Slabs("#F4EFE4"); for (float x = pz.xMin + 6; x < pz.xMax; x += 12) k.Box(pale, P(x, 0.08f, pz.center.y), new Vector3(0.5f, 0.01f, pz.height - 4), 0, 0.5f, true); for (float z = pz.yMin + 4; z < pz.yMax; z += 24) k.Box(pale, P(pz.center.x, 0.081f, z), new Vector3(pz.width - 6, 0.01f, 0.5f), 0, 0.5f, true);
            // The basilica at the west end: five deep arches with gold mosaics, a terrace, pinnacles, five domes.
            float bx = pz.xMin + 22, bz = pz.center.y;
            var front = EuroTex.Stone("#E4D8C2"); var gold = Shapes.Mat(Shapes.Hex("#E0B84A"), 0.55f); var deep = Shapes.Mat(Shapes.Hex("#33261C"), 0.2f); var rose = Surf.Get("marble", "#C9948A") ?? marble; var mosaic = Surf.Get("mosaic", "#D9A93C") ?? gold;
            k.Block(front, P(bx - 1.5f, 0, bz), new Vector3(33, 20, 60), 0, 0.5f);
            Vector3 F(float z, float y, float o) => P(bx + 15 + o, y, bz + z);
            for (int a = 0; a < 5; a++)
            {
                float z = -24 + a * 12, w = a == 2 ? 6 : 5.6f; for (int s = 0; s < 3; s++) Town.EuroArches(k, s == 1 ? rose : front, F(z - w - 0.4f + s * 0.75f, 0, 3 - s), F(z + w + 0.4f - s * 0.75f, 0, 3 - s), 12 - s * 0.7f, 1, 0.72f, 5.6f - s * 0.1f, 1, 1.0f, s == 2 ? mosaic : null, gold); k.Box(deep, F(z, 2.8f, 0.35f), new Vector3(0.2f, 5.6f, w * 1.05f)); foreach (int e in new[] { -1, 1 }) for (int c = 0; c < 2; c++) Town.EuroColumn(k, c == 0 ? rose : marble, F(z + e * (w - 0.2f - c * 0.8f), 0, 3.1f - c), 0.26f, 5.6f, true, 9);
                Town.EuroArches(k, front, F(z - 5.4f, 12.8f, -0.4f), F(z + 5.4f, 12.8f, -0.4f), 8.4f, 1, 0.66f, 2.6f, 2, 0.8f, mosaic, gold); k.Tube(gold, F(z, 21.6f, -0.6f), F(z, 24.2f, -0.6f), 0.14f, 6, true, 0.03f);
                for (int q = 0; q < 6; q++) { float g = (q + 0.5f) * Mathf.PI / 6; k.Cyl(marble, F(z + Mathf.Cos(g) * 4.6f, 18 + Mathf.Sin(g) * 3.4f, -0.2f), 0.34f, 1, 5, true, 0.5f, 0.02f); }
            }
            Town.EuroLedge(k, marble, F(-30, 11.8f, 3), F(30, 11.8f, 3), 0.9f, 0.7f); k.Box(front, F(0, 12.2f, 1), new Vector3(4.4f, 0.6f, 60)); Town.EuroBalusters(k, marble, F(-29.6f, 12.6f, 3), F(29.6f, 12.6f, 3), 1);
            // The four bronze horses.
            var bronze = Shapes.Mat(Shapes.Hex("#6E6440"), 0.6f); for (int h = 0; h < 4; h++) { var c = F(-3 + h * 2, 12.6f, 1.6f); k.Block(marble, c, new Vector3(2.4f, 0.6f, 0.9f)); k.Tube(bronze, c + new Vector3(-0.7f, 1.8f, 0), c + new Vector3(0.6f, 1.9f, 0), 0.38f, 9, true, 0.42f); k.Tube(bronze, c + new Vector3(0.6f, 2.0f, 0), c + new Vector3(1.0f, 2.85f, 0), 0.28f, 8, true, 0.18f); k.Tube(bronze, c + new Vector3(0.95f, 2.85f, 0), c + new Vector3(1.4f, 2.6f, h % 2 * 0.2f - 0.1f), 0.17f, 7, true, 0.1f); foreach (int e in new[] { -1, 1 }) { k.Tube(bronze, c + new Vector3(-0.7f, 1.6f, e * 0.2f), c + new Vector3(-0.8f, 0.6f, e * 0.2f), 0.13f, 6, true, 0.07f); if (e > 0) k.Tube(bronze, c + new Vector3(0.6f, 1.7f, e * 0.2f), c + new Vector3(0.7f, 0.6f, e * 0.2f), 0.12f, 6, true, 0.07f); else { k.Tube(bronze, c + new Vector3(0.6f, 1.7f, e * 0.2f), c + new Vector3(1.1f, 1.4f, e * 0.2f), 0.12f, 6, true, 0.08f); k.Tube(bronze, c + new Vector3(1.1f, 1.4f, e * 0.2f), c + new Vector3(0.98f, 0.95f, e * 0.2f), 0.08f, 6); } } k.Tube(bronze, c + new Vector3(-1.05f, 1.9f, 0), c + new Vector3(-1.25f, 1.0f, 0), 0.12f, 6, true, 0.04f); }
            foreach (var (dx, dz, r) in new[] { (0f, 0f, 9f), (0f, -20f, 6.5f), (0f, 20f, 6.5f), (-14f, 0f, 6.5f), (12f, 0f, 6.5f) })
            {
                k.Cyl(front, P(bx + dx, 20, bz + dz), r, 3, 20, true); for (int c = 0; c < 14; c++) { float a = c * Mathf.PI / 7; k.Box(deep, P(bx + dx + Mathf.Cos(a) * r, 21.6f, bz + dz + Mathf.Sin(a) * r), new Vector3(0.1f, 1.7f, 0.7f), -a * Mathf.Rad2Deg); }
                Town.EuroDome(k, lead, lead, P(bx + dx, 23, bz + dz), r, r * 1.02f, 16, 0, 28, 7); k.Cyl(lead, P(bx + dx, 23 + r, bz + dz), 0.9f, 1.4f, 10, false, 0.5f, 0.6f); k.Dome(lead, P(bx + dx, 24.3f + r, bz + dz), 1.1f, 1.3f, 10, 4); k.Tube(gold, P(bx + dx, 25.4f + r, bz + dz), P(bx + dx, 28 + r, bz + dz), 0.1f, 6); foreach (int e in new[] { 0, 1 }) k.Box(gold, P(bx + dx, 27 + r, bz + dz), new Vector3(e == 0 ? 1.4f : 0.12f, 0.12f, e == 0 ? 0.12f : 1.4f));
            }
            Solid(bx - 18, bz - 30, bx + 18, bz + 30);
            // The bell tower: brick shaft with stone-edged flutes, open belfry, green pyramid with a gold angel.
            float tx = pz.xMin + 70, tz = pz.yMin + 14; var green = Shapes.Mat(Shapes.Hex("#5E8F6E"), 0.4f);
            k.Block(travertine, P(tx, 0, tz), new Vector3(13.4f, 2, 13.4f)); k.Block(brick, P(tx, 2, tz), new Vector3(11.4f, 50, 11.4f), 0, 0.5f);
            for (int q = 0; q < 4; q++) { var d = Quaternion.Euler(0, q * 90, 0); for (int c = 0; c < 5; c++) k.Box(brick, P(tx, 26, tz) + d * new Vector3(-5.4f + c * 2.7f, 0, 5.75f), new Vector3(1.1f, 47, 0.6f), d, Vector2.one * 0.5f); for (int w = 0; w < 6; w++) k.Box(deep, P(tx, 8 + w * 7.2f, tz) + d * new Vector3(1.35f, 0, 5.72f), new Vector3(0.5f, 1.4f, 0.1f), d, Vector2.one * 0.5f); }
            for (int i = 0; i < 4; i++) { var c0 = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) }; var u = c0[i]; var v = c0[(i + 1) % 4]; Vector3 A(Vector2 s, float half, float y) => P(tx + s.x * half, y, tz + s.y * half); Town.EuroLedge(k, travertine, A(u, 5.9f, 51), A(v, 5.9f, 51), 1.4f, 0.8f); Town.EuroArches(k, travertine, A(u, 6, 52.4f), A(v, 6, 52.4f), 8.6f, 4, 0.62f, 5.6f, 1, 1.0f, null, marble, true); Town.EuroLedge(k, travertine, A(u, 6, 61), A(v, 6, 61), 1.3f, 1); Town.EuroBalusters(k, travertine, A(u, 6.4f, 62.3f), A(v, 6.4f, 62.3f), 1); k.Box(marble, (A(u, 5, 66) + A(v, 5, 66)) / 2, new Vector3(4, 3.4f, 0.4f), i % 2 == 0 ? 0 : 90); Town.EuroLedge(k, travertine, A(u, 5, 69), A(v, 5, 69), 0.9f, 0.7f); }
            foreach (int q in new[] { -1, 1 }) { k.Cyl(bronze, P(tx + q * 1.8f, 56, tz), 1.05f, 1.6f, 14, true, 0.5f, 0.45f); } k.Box(bark, P(tx, 57.9f, tz), new Vector3(11, 0.4f, 0.4f)); k.Block(brick, P(tx, 62.3f, tz), new Vector3(10, 7, 10), 0, 0.5f);
            k.Cyl(green, P(tx, 69.9f, tz), 7.1f, 13, 4, true, 0.5f, 0.05f); Town.EuroStatue(k, gold, P(tx, 82.4f, tz), 3.4f, 180, 0); foreach (int e in new[] { -1, 1 }) k.Tri(gold, P(tx, 85, tz + 0.2f), P(tx + e * 1.5f, 86, tz + 0.5f), P(tx + e * 0.9f, 84, tz + 0.4f), Vector2.zero, Vector2.up, Vector2.right);
            Solid(tx - 6, tz - 6, tx + 6, tz + 6);
            // The pink palace along the quay: an open arcade, a gallery of pointed arches and quatrefoils, the diamond wall with great windows.
            float px0 = pz.xMin + 2, px1 = pz.xMin + 110, pzS = IsS + 1, pzN = IsS + 22; var pink = EuroTex.Diamond();
            k.Block(front, P((px0 + px1) / 2, 0, (pzS + pzN) / 2 + 1), new Vector3(px1 - px0 - 8, 14, pzN - pzS - 8)); k.Box(front, P((px0 + px1) / 2, 7, (pzS + pzN) / 2), new Vector3(px1 - px0 - 0.4f, 0.5f, pzN - pzS - 0.4f), 0, 0.5f, true, true);
            var pc = new[] { P(px0, 0, pzS), P(px1, 0, pzS), P(px1, 0, pzN), P(px0, 0, pzN) };
            for (int i = 0; i < 4; i++)
            {
                var p0 = pc[i]; var p1 = pc[(i + 1) % 4]; float len = (p1 - p0).magnitude; int n = Mathf.RoundToInt(len / 4.3f); var dir = (p1 - p0) / len; var o = Vector3.Cross(Vector3.up, dir); var up = Vector3.up;
                Town.EuroArches(k, marble, p0, p1, 7, n, 0.78f, 3.6f, 2, 1.2f, null, front, true); Town.EuroArches(k, marble, p0 + up * 7.3f, p1 + up * 7.3f, 6.7f, n * 2, 0.76f, 3.2f, 2, 0.8f, null, front, true);
                for (int c = 0; c <= n; c++) { var at = p0 + dir * (len * c / n) - o * 0.4f; k.Cyl(marble, at + o * 0.45f, 0.5f, 3.3f, 10, true); } for (int c = 0; c < n * 2; c++) { var at = p0 + dir * (len * (c + 1f) / (n * 2)) + up * 12.9f; for (int q = 0; q < 4; q++) { float g = q * Mathf.PI / 2; k.Tube(deep, at + dir * Mathf.Cos(g) * 0.24f + up * Mathf.Sin(g) * 0.24f, at + dir * Mathf.Cos(g) * 0.24f + up * Mathf.Sin(g) * 0.24f + o * 0.04f, 0.22f, 8); } k.Cyl(marble, p0 + dir * (len * c / (n * 2)) + up * 7.4f + o * 0.02f, 0.2f, 3, 8, false); }
                Town.EuroLedge(k, marble, p0 + up * 6.9f, p1 + up * 6.9f, 0.5f, 0.35f); Town.EuroBalusters(k, marble, p0 + up * 7.4f + o * 0.15f, p1 + up * 7.4f + o * 0.15f, 0.95f); Town.EuroLedge(k, marble, p0 + up * 13.8f, p1 + up * 13.8f, 0.5f, 0.35f);
                k.Quad(pink, p0 + up * 14, p0 + up * 26, p1 + up * 26, p1 + up * 14, Vector2.zero, new Vector2(0, 2), new Vector2(len / 6, 2), new Vector2(len / 6, 0));
                int wn = Mathf.Max(1, Mathf.RoundToInt(len / 15)); for (int w = 0; w < wn; w++) { bool mid = i == 0 && w == wn / 2; var c = p0 + dir * (len * (w + 0.5f) / wn) + up * 16 + o * 0.12f; float h = mid ? 1.35f : 1; Town.EuroArches(k, marble, c - dir * 2.3f * h, c + dir * 2.3f * h, 7 * h, 1, 0.66f, 3.6f * h, 2, 0.1f, Shapes.Mat(Shapes.Hex("#2C3438"), 0.8f), front); k.Box(marble, c + up * 1.8f * h + o * 0.03f, new Vector3(0.14f, 3.8f * h, 0.1f), Quaternion.LookRotation(-o), Vector2.one * 0.5f); if (mid) { k.Box(marble, c - up * 0.1f + o * 0.6f, new Vector3(6.4f, 0.4f, 1.6f), Quaternion.LookRotation(-o), Vector2.one * 0.5f, true, true); Town.EuroBalusters(k, marble, c - dir * 3 + o * 1.3f + up * 0.1f, c + dir * 3 + o * 1.3f + up * 0.1f, 1); Town.EuroPediment(k, marble, marble, c - dir * 3.2f + up * 9.4f, c + dir * 3.2f + up * 9.4f, 3, 0.5f); Town.EuroStatue(k, marble, c + up * 12.6f, 2.4f, 180, 0); } }
                for (int c = 0; c < len / 2; c++) { var at = p0 + dir * (1 + c * 2f) + up * 26.8f; k.Box(marble, at, new Vector3(0.9f, 1.4f, 0.24f), Quaternion.LookRotation(-o), Vector2.one * 0.5f); k.Cyl(marble, at + up * 0.7f, 0.5f, 1, 4, true, 0.5f, 0.02f); }
            }
            k.Box(marble, P((px0 + px1) / 2, 26, (pzS + pzN) / 2), new Vector3(px1 - px0 + 0.5f, 0.5f, pzN - pzS + 0.5f), 0, 0.5f, true, true); k.Hip(roof, P((px0 + px1) / 2, 26.2f, (pzS + pzN) / 2), px1 - px0 - 1, pzN - pzS - 1, 2.6f, 0, 0, 0.5f);
            Solid(px0, pzS, px1, pzN);
            // Two columns on the quay, a winged lion on one and a saint on the other.
            foreach (var (x, lion) in new[] { (pz.xMin + 128f, true), (pz.xMin + 150f, false) })
            {
                var at = P(x, 0, IsS + 6);
                for (int s = 0; s < 4; s++) k.Cyl(travertine, at + Vector3.up * s * 0.22f, 2.6f - s * 0.35f, 0.22f, 8); Town.EuroColumn(k, Surf.Get("marble", "#8E8078") ?? marble, at + Vector3.up * 0.88f, 0.86f, 15.4f, true, 20); k.Block(travertine, at + Vector3.up * 16.3f, new Vector3(2.4f, 0.7f, 2.4f), 0, 0.5f);
                if (lion)
                {
                    var c = at + Vector3.up * 17; k.Tube(bronze, c + new Vector3(0, 0.95f, -0.9f), c + new Vector3(0, 1.1f, 0.7f), 0.42f, 10, true, 0.5f); k.Dome(bronze, c + new Vector3(0, 1.35f, 1.0f), 0.55f, 0.55f, 10, 4); k.Dome(bronze, c + new Vector3(0, 1.35f, 1.0f), 0.55f, -0.45f, 10, 3); k.Tube(bronze, c + new Vector3(0, 1.4f, 1.3f), c + new Vector3(0, 1.3f, 1.7f), 0.24f, 8, true, 0.17f);
                    foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -0.8f, 0.7f }) { k.Tube(bronze, c + new Vector3(e * 0.28f, 0.8f, z), c + new Vector3(e * 0.3f, 0.05f, z + 0.1f), 0.15f, 7, true, 0.1f); } for (int f = 0; f < 5; f++) k.Quad(gold, c + new Vector3(e * 0.3f, 1.3f, 0.3f), c + new Vector3(e * (0.5f + f * 0.05f), 2.5f - f * 0.22f, -0.4f - f * 0.28f), c + new Vector3(e * (0.5f + f * 0.05f), 2.3f - f * 0.24f, -0.6f - f * 0.28f), c + new Vector3(e * 0.32f, 1.15f, 0.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } k.Tube(bronze, c + new Vector3(0, 1.0f, -0.9f), c + new Vector3(0.2f, 1.7f, -1.5f), 0.07f, 6);
                }
                else Town.EuroStatue(k, marble, at + Vector3.up * 17, 3.4f, 0, 0);
                var lp = new Vector3(at.x - L.Origin.x, 0, at.z - L.Origin.y); Solid(lp.x - 1.5f, lp.z - 1.5f, lp.x + 1.5f, lp.z + 1.5f);
            }
            // Café tables round an orchestra stand, and gondolas waiting at the quay between their striped poles.
            for (int t = 0; t < 16; t++) Cafe(K(pz.xMin + 60 + (t % 8) * 6, pz.yMax - 8 - (t / 8) * 5), P(pz.xMin + 60 + (t % 8) * 6, pz.yMax - 8 - (t / 8) * 5));
            var st = P(pz.xMin + 112, 0.07f, pz.yMax - 11); k.Cyl(Look.Wood("#7A5238"), st, 3, 0.5f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(white, st + new Vector3(Mathf.Cos(a) * 2.8f, 0.5f, Mathf.Sin(a) * 2.8f), 0.06f, 2.8f, 7); } k.Cyl(green, st + Vector3.up * 3.3f, 3.3f, 1.1f, 8, true, 0.5f, 0.1f); k.Cyl(white, st + Vector3.up * 3.15f, 3.35f, 0.16f, 8, false);
            for (int g = 0; g < 6; g++)
            {
                float gx = pz.xMin + 120 + g * 5; Town.EuroThing(L, P(gx, Town.OceanY + 0.25f, IsS - 5.6f), 6, 2, (kk, p) => Town.EuroGondola(kk, p, 0)); foreach (float dx in new[] { -1.4f }) Pole(gx + dx - 0.9f, IsS - 6 - g % 2, g);
            }
            for (int g = 0; g < 12; g++) Lamp(k, P(pz.xMin + 8 + g * 18, 0.07f, IsS + 0.9f + 24 * (g % 2)));
            GondolaAt = P(pz.xMin + 160, Town.OceanY, IsS - 8); GondolaYaw = 90;
            GondolaDock = P(pz.xMin + 160, 0, IsS + 3);
        }


        /// A striped umbrella, two sunbeds, a towel, sandals.
        static void BeachSpot(Vector3 at, string hex, int s)
        {
            var c = Shapes.Mat(Shapes.Hex(hex), 0.1f); var cloth = Shapes.Mat(Shapes.Hex("#F6F2E8"), 0.1f); var wood = Shapes.Mat(Shapes.Hex("#B8926A"), 0.2f);
            void Shade(Kit k, Vector3 p, int n) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 D(float g, float r, float y) => p + new Vector3(Mathf.Cos(g) * r, y, Mathf.Sin(g) * r); var m = i % 2 == 0 ? c : cloth; k.Quad(m, D(b, 1.6f, 2.08f), D(b, 0.7f, 2.45f), D(a, 0.7f, 2.45f), D(a, 1.6f, 2.08f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tri(m, D(b, 0.7f, 2.45f), p + Vector3.up * 2.58f, D(a, 0.7f, 2.45f), Vector2.zero, Vector2.up, Vector2.right); k.Quad(m, D(b, 1.6f, 1.9f), D(b, 1.6f, 2.08f), D(a, 1.6f, 2.08f), D(a, 1.6f, 1.9f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tri(m, D(a, 1.6f, 2.08f), p + Vector3.up * 2.5f, D(b, 1.6f, 2.08f), Vector2.zero, Vector2.up, Vector2.right); } }
            Town.EuroSwap(L, at, 2.2f, 2.7f, (k, p) => { k.Cyl(cloth, p, 0.04f, 2.4f, 4, false); Shade(k, p, 8); foreach (int e in new[] { -1, 1 }) if (e > 0 || s % 3 != 0) { var b = p + new Vector3(e * 1.15f, 0.3f, 0); k.Box(c, b - Vector3.forward * 0.3f, new Vector3(0.68f, 0.06f, 1.3f), 0, 0.5f); k.Box(cloth, b + new Vector3(0, 0.24f, 0.66f), new Vector3(0.68f, 0.06f, 0.78f), Quaternion.Euler(-38, 0, 0), Vector2.one * 0.5f); } },
                (k, p) =>
                {
                    k.Cyl(cloth, p, 0.035f, 2.6f, 8, true); Shade(k, p, 16);
                    foreach (int e in new[] { -1, 1 })
                    {
                        if (e < 0 && s % 3 == 0) continue; var b = p + new Vector3(e * 1.15f, 0, 0); foreach (float x in new[] { -0.32f, 0.32f }) { k.Box(wood, b + new Vector3(x, 0.3f, 0), new Vector3(0.05f, 0.06f, 1.95f), 0, 0.5f, true, true); foreach (float z in new[] { -0.8f, 0.7f }) k.Box(wood, b + new Vector3(x, 0.15f, z), new Vector3(0.05f, 0.3f, 0.05f)); }
                        for (int i = 0; i < 9; i++) k.Box(i % 2 == 0 ? c : cloth, b + new Vector3(0, 0.34f, -0.9f + i * 0.14f), new Vector3(0.62f, 0.03f, 0.14f), 0, 0.5f, true, true); var q = Quaternion.Euler(-38, 0, 0); for (int i = 0; i < 5; i++) k.Box(i % 2 == 0 ? c : cloth, b + new Vector3(0, 0.36f, 0.34f) + q * new Vector3(0, 0, 0.07f + i * 0.14f), new Vector3(0.62f, 0.03f, 0.14f), q, Vector2.one * 0.5f, true, true);
                    }
                    if (s % 2 == 0) { k.Box(Shapes.Mat(Shapes.Hex("#3E7F9A"), 0.1f), p + new Vector3(0.1f, 0.03f, -1.6f), new Vector3(0.9f, 0.02f, 1.7f), 8 + s % 20); foreach (float x in new[] { 0.7f, 0.85f }) k.Box(wood, p + new Vector3(x, 0.03f, -1.1f), new Vector3(0.09f, 0.03f, 0.25f), 12); }
                });
        }

        /// A 10 m patch of sunflowers.
        static void Sunflowers(float x, float z)
        {
            var stem = Shapes.Mat(Shapes.Hex("#5F7F34"), 0.08f); var petal = Shapes.Mat(Shapes.Hex("#F2BE22"), 0.12f); var heart = Shapes.Mat(Shapes.Hex("#4A2F1A"), 0.05f); var at = G(x, z);
            Vector3 Off(int i) { float dx = -4.4f + i % 9 * 1.1f + i * 7 % 5 * 0.09f, dz = -4.2f + i / 9 * 1.7f; return new Vector3(dx, Height(x + dx, z + dz) - at.y, dz); }
            Town.EuroSwap(L, at, 5, 2, (k, p) => { for (int r = 0; r < 5; r++) { k.Box(stem, p + Off(r * 9 + 4) + Vector3.up * 0.65f, new Vector3(9.4f, 1.2f, 0.7f)); k.Box(petal, p + Off(r * 9 + 4) + Vector3.up * 1.38f, new Vector3(9.4f, 0.26f, 0.5f)); } },
                (k, p) => { for (int i = 0; i < 45; i++) { var o = p + Off(i); float h = 1.3f + i * 5 % 7 * 0.07f; var head = o + new Vector3(0, h, 0); var face = new Vector3(0.55f, 0.35f, -0.75f).normalized; k.Tube(stem, o, head, 0.022f, 4, false); k.Tube(petal, head, head + face * 0.025f, 0.21f, 9); k.Tube(heart, head + face * 0.02f, head + face * 0.045f, 0.11f, 8); foreach (int e in new[] { -1, 1 }) { var l = o + Vector3.up * h * (0.45f + e * 0.1f); var d = new Vector3(e * 0.3f, 0.08f, (i % 3 - 1) * 0.12f); k.Quad(stem, l, l + d * 0.6f + new Vector3(0, 0.03f, 0.1f), l + d, l + d * 0.6f + new Vector3(0, 0.03f, -0.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(stem, l, l + d * 0.6f + new Vector3(0, 0.03f, -0.1f), l + d, l + d * 0.6f + new Vector3(0, 0.03f, 0.1f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); } } });
        }

        static void VeniceBlock(float x0, float x1, float z0, float z1, Rect skip)
        {
            Town.EuroBegin(L, Rect.MinMaxRect(x0, z0, x1, z1), 0.05f);
            if (skip.width > 0) { VeniceRow(x0, x1, z0, z1, skip); return; }
            float d = Mathf.Min(13, (z1 - z0) / 2);
            VeniceRow(x0, x1, z0, z0 + d, Rect.zero);
            VeniceRow(x0, x1, z1 - d, z1, Rect.zero);
            if (z1 - z0 > 2 * d + 6) { VeniceRow(x0, x0 + d, z0 + d, z1 - d, Rect.zero); VeniceRow(x1 - d, x1, z0 + d, z1 - d, Rect.zero); }
            for (float x = x0 + 14; x < x1 - 8; x += 30) { Lamp(null, P(x, 0.05f, z0 - 1.2f)); Lamp(null, P(x + 14, 0.05f, z1 + 1.2f)); }
        }

        /// A mooring pole wound with a stripe, a gold ball on top.
        static void Pole(float x, float z, int s)
        {
            var c = Shapes.Mat(Shapes.Hex(s % 3 == 0 ? "#A8322A" : "#2E4F8F"), 0.4f); var w = Shapes.Mat(Shapes.Hex("#EFEBE0"), 0.4f); var g = Shapes.Mat(Shapes.Hex("#C9A227"), 0.7f);
            Town.EuroThing(L, P(x, Town.OceanY - 0.8f, z), 0.4f, 4.6f, (k, p) =>
            {
                const int rows = 14, n = 6; const float r = 0.13f, h = 4.2f; for (int i = 0; i < rows; i++) for (int j = 0; j < n; j++) { Vector3 D(int a, int y) { float t = a * Mathf.PI * 2 / n; return p + new Vector3(Mathf.Cos(t) * r, y * h / rows, Mathf.Sin(t) * r); } k.Quad((i + j) % 6 < 3 ? c : w, D(j + 1, i), D(j + 1, i + 1), D(j, i + 1), D(j, i), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                k.Cyl(g, p + Vector3.up * h, 0.15f, 0.08f, 8); k.Dome(g, p + Vector3.up * (h + 0.08f), 0.12f, 0.2f, 8, 3);
            });
        }
    }
}
