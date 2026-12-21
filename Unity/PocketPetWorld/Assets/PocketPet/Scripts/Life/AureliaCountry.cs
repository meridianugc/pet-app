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
            if (CoastR.Contains(new Vector2(x, z))) return CoastH(x, z);
            if (HillsR.Contains(new Vector2(x, z))) return HillsH(x, z);
            return 0;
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
                    k.Quad(m, P(x, h00, z), P(x, h01, z1), P(x1, h11, z1), P(x1, h10, z), new Vector2(x, z) * 0.1f, new Vector2(x, z1) * 0.1f, new Vector2(x1, z1) * 0.1f, new Vector2(x1, z) * 0.1f);
                }
        }

        static Vector3 G(float x, float z) => P(x, Height(x, z), z);

        /// A road strip that follows the ground (from a to b in local x/z, straight).
        static void DrapedRoad(Vector2 a, Vector2 b, float w, bool cypress)
        {
            var d = (b - a); float len = d.magnitude; d /= len;
            var side = new Vector2(d.y, -d.x) * (w / 2);
            for (float s = 0; s < len - 0.01f; s += 4)
            {
                float e = Mathf.Min(len, s + 4);
                var p0 = a + d * s; var p1 = a + d * e;
                var l0 = p0 - side; var r0 = p0 + side; var l1 = p1 - side; var r1 = p1 + side;
                var k = K((p0.x + p1.x) / 2, (p0.y + p1.y) / 2);
                Vector3 Y(Vector2 q) => P(q.x, Height(q.x, q.y) + 0.06f, q.y);
                // Wind it so it faces up whichever way the road runs.
                if (Vector3.Cross(Y(r0) - Y(l0), Y(l1) - Y(l0)).y > 0) k.Quad(asphalt, Y(l0), Y(r0), Y(r1), Y(l1), l0 * 0.25f, r0 * 0.25f, r1 * 0.25f, l1 * 0.25f);
                else k.Quad(asphalt, Y(l0), Y(l1), Y(r1), Y(r0), l0 * 0.25f, l1 * 0.25f, r1 * 0.25f, r0 * 0.25f);
                if (cypress && ((int)(s / 4)) % 4 == 0) { var c1 = p0 - side * 1.7f; var c2 = p0 + side * 1.7f; Cypress(K(c1.x, c1.y), G(c1.x, c1.y)); Cypress(K(c2.x, c2.y), G(c2.x, c2.y)); }
            }
            var lo = Vector2.Min(a, b) - Vector2.one * (w / 2); var hi = Vector2.Max(a, b) + Vector2.one * (w / 2);
            L.Roads.Add(L.R(lo.x, lo.y, hi.x, hi.y));
        }

        static void House(Rect r, Material wall, float floors, Material roofM, bool flat)
        {
            float h0 = Mathf.Min(Mathf.Min(Height(r.xMin, r.yMin), Height(r.xMax, r.yMin)), Mathf.Min(Height(r.xMin, r.yMax), Height(r.xMax, r.yMax)));
            float h1 = Mathf.Max(Mathf.Max(Height(r.xMin, r.yMin), Height(r.xMax, r.yMin)), Mathf.Max(Height(r.xMin, r.yMax), Height(r.xMax, r.yMax)));
            var k = K(r.center.x, r.center.y);
            float top = h1 + floors * 3.2f;
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i]; var p1 = c[(i + 1) % 4]; float len = (p1 - p0).magnitude;
                var a = P(p0.x, h0 - 0.6f, p0.y); var b = P(p0.x, top, p0.y); var cc = P(p1.x, top, p1.y); var d = P(p1.x, h0 - 0.6f, p1.y);
                k.Face(wall, a, b, cc, d, new Vector2(Mathf.Max(1, Mathf.Round(len / 3)) / len, 1 / 3.5f), new Vector2(0, (h0 - 0.6f - top) / 3.5f));
            }
            if (flat)
            {
                k.Box(EuroTex.Stucco("#F1ECE2"), P(r.center.x, top + 0.05f, r.center.y), new Vector3(r.width + 0.2f, 0.1f, r.height + 0.2f), 0, 0.5f);
                k.Box(EuroTex.Stucco("#F1ECE2"), P(r.center.x, top + 0.5f, r.yMin + 0.1f), new Vector3(r.width, 0.9f, 0.2f), 0, 0.5f);
                k.Box(EuroTex.Stucco("#F1ECE2"), P(r.xMin + 0.1f, top + 0.5f, r.center.y), new Vector3(0.2f, 0.9f, r.height), 0, 0.5f);
            }
            else k.Hip(roofM, P(r.center.x, top, r.center.y), r.width, r.height, Mathf.Min(r.width, r.height) * 0.2f, 0, 0.5f, 1);
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
        }

        // ---------- Costa Limone ----------

        static IEnumerator Coast()
        {
            rock = EuroTex.Stone("#B9A58A"); beachSand = Shapes.Mat(Shapes.Hex("#E2CFA6"), 0.05f); leaf = Shapes.Mat(Shapes.Hex("#3F6B34"), 0.1f); lemon = Shapes.Mat(Shapes.Hex("#F2D43A"), 0.3f);
            TerrainMesh(Rect.MinMaxRect(-3000, -400, -1400, 1500), 8, (x, z, slope) => Height(x, z) < 1.2f && x < Beach + 20 ? beachSand : slope > 0.55f ? rock : grass);
            yield return null;
            // The sea, turquoise near the shore.
            var sea = EuroTex.Water("#2E8FA0");
            for (float z = -400; z < 1500; z += 200) K(-2900, z + 100).Ground(sea, L.R(-3000, z, -2560, Mathf.Min(z + 200, 1500)), Town.OceanY, 0.25f);
            L.Water.Add(L.R(-3000, -400, SeaEdge - 6, 1500));
            // Beach umbrellas in rows, sunbeds and fishing boats pulled up on the sand.
            string[] stripes = { "#E9762B", "#2F8F6B", "#E8D44D", "#3A6FB5", "#D94F5C" };
            for (float z = 380; z < 860; z += 7)
                for (int row = 0; row < 3; row++)
                {
                    float x = -2632 + row * 9 + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f);
                    var at = G(x, z);
                    var k = K(x, z);
                    k.Cyl(white, at, 0.04f, 2.4f, 5, false);
                    k.Cyl(Shapes.Mat(Shapes.Hex(stripes[(int)(z / 7 + row) % stripes.Length]), 0.1f), at + Vector3.up * 2.2f, 1.6f, 0.45f, 10, true, 0.5f, 0.06f);
                    k.Block(white, at + new Vector3(1.2f, 0, 0), new Vector3(0.7f, 0.3f, 1.9f), 0, 0.5f);
                }
            for (int b = 0; b < 14; b++)
            {
                float z = 300 + b * 40, x = -2600 + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f);
                var hull = Shapes.Mat(Shapes.Hex(new[] { "#2F6BB5", "#D94F3A", "#2F8F6B", "#F2C230", "#F2F0EA" }[b % 5]), 0.5f);
                var at = G(x, z);
                K(x, z).Block(hull, at, new Vector3(1.8f, 0.8f, 5.2f), 80 + b * 7, 0.5f);
                K(x, z).Block(white, at + Vector3.up * 0.8f, new Vector3(1.6f, 0.1f, 4.8f), 80 + b * 7, 0.5f);
                Solid(x - 2.6f, z - 2.6f, x + 2.6f, z + 2.6f);
            }
            // The pier.
            float pz = 600, px0 = -2760, px1 = -2600 + 28 * Mathf.Sin(pz / 130f) + 12 * Mathf.Sin(pz / 37f);
            var pk = K((px0 + px1) / 2, pz);
            var plank = Look.Wood("#8A6A4A");
            pk.Box(plank, P((px0 + px1) / 2, 0.55f, pz), new Vector3(px1 - px0, 0.25f, 5), 0, 0.5f);
            for (float x = px0 + 2; x < px1; x += 6) { pk.Cyl(bark, P(x, Town.OceanY - 1, pz - 2.3f), 0.18f, 2.0f, 6, false); pk.Cyl(bark, P(x, Town.OceanY - 1, pz + 2.3f), 0.18f, 2.0f, 6, false); }
            L.Dry.Add(L.R(px0, pz - 2.5f, px1 + 4, pz + 2.5f));
            yield return null;

            // Positina: pastel houses stacked up the cliff, white terraces, lanes of steps between.
            string[] pastels = { "#F1E3C4", "#F2C9A8", "#F4D57A", "#E8B7A8", "#C9DCE3", "#F3EEE4", "#EBC48C", "#E9A97D" };
            int row2 = 0;
            for (float z = 330; z < 900; z += 12, row2++)
            {
                if (row2 % 4 == 0) continue;   // a lane of steps up the hill
                for (float x = -2556; x < -2390; x += 11)
                {
                    if (rnd.NextDouble() < 0.18f) continue;
                    float cx = x + 28 * Mathf.Sin(z / 130f) + 12 * Mathf.Sin(z / 37f);
                    var r = Rect.MinMaxRect(cx, z, cx + R(7.5f, 10), z + R(7.5f, 10.5f));
                    var wall = EuroTex.ItalyBay(pastels[RI(0, pastels.Length)], rnd.NextDouble() < 0.5f ? "#4C6B4E" : "#6E8FA0", RI(0, 3));
                    House(r, wall, RI(2, 4), roof, rnd.NextDouble() < 0.7f);
                }
                if (row2 % 6 == 0) yield return null;
            }
            // The church with its glazed yellow-and-green tile dome and a bell tower.
            var cc = new Vector2(-2470 + 28 * Mathf.Sin(610 / 130f) + 12 * Mathf.Sin(610 / 37f), 610);
            float ch = Height(cc.x, cc.y);
            var kk = K(cc.x, cc.y);
            var front = EuroTex.Stucco("#F3EEE4");
            kk.Block(front, P(cc.x, ch - 8, cc.y), new Vector3(16, 22, 26), 0, 0.5f);
            kk.Cyl(front, P(cc.x, ch + 14, cc.y), 6.5f, 4, 16, false);
            kk.Dome(Shapes.Mat(Shapes.Hex("#D9A520"), 0.75f), P(cc.x, ch + 18, cc.y), 6.5f, 7, 16, 5);
            for (int s = 0; s < 8; s++) { float a = Mathf.PI * 2 * s / 8; kk.Tube(Shapes.Mat(Shapes.Hex("#2E7D4F"), 0.75f), P(cc.x + Mathf.Cos(a) * 6.55f, ch + 18, cc.y + Mathf.Sin(a) * 6.55f), P(cc.x + Mathf.Cos(a) * 1.2f, ch + 24.8f, cc.y + Mathf.Sin(a) * 1.2f), 0.35f, 4, false); }
            kk.Block(front, P(cc.x + 6, ch - 8, cc.y - 16), new Vector3(6, 34, 6), 0, 0.5f);
            kk.Cyl(Shapes.Mat(Shapes.Hex("#2E7D4F"), 0.75f), P(cc.x + 6, ch + 26, cc.y - 16), 4.2f, 5, 4, true, 0.5f, 0.1f);
            Solid(cc.x - 8, cc.y - 19, cc.x + 9, cc.y + 13);
            yield return null;

            // Lemon groves on the clifftop under pergolas.
            for (float x = -2340; x < -1760; x += 16)
                for (float z = 40; z < 1440; z += 16)
                {
                    if (Mathf.Abs(z - 300) < 14) continue;   // the road
                    if (((int)(x / 90) + (int)(z / 140)) % 3 == 0) continue;   // fields between groves
                    var at = G(x + R(-1, 1), z + R(-1, 1));
                    var k = K(x, z);
                    k.Cyl(bark, at, 0.12f, 1.2f, 5, false);
                    k.Dome(leaf, at + Vector3.up * 0.9f, 1.7f, 1.9f, 6, 2);
                    k.Box(lemon, at + new Vector3(R(-1.3f, 1.3f), R(1.2f, 2.0f), -1.45f), Vector3.one * 0.22f, 0, 0.5f);
                    k.Box(lemon, at + new Vector3(1.45f, R(1.2f, 2.0f), R(-1.3f, 1.3f)), Vector3.one * 0.22f, 0, 0.5f);
                }
            for (float z = 60; z < 1440; z += 140)
                for (float x = -2340; x < -1760; x += 54) { var at = G(x, z); K(x, z).Block(EuroTex.Stucco("#F3EEE4"), at - Vector3.up * 0.5f, new Vector3(1.6f, 2.4f, 1.6f), 0, 0.5f); }
            yield return null;
            // The coast road: in from Aurelia along the hills, across the clifftop to Positina.
            DrapedRoad(new Vector2(-1300, 300), new Vector2(CliffTop + 20, 300), 10, true);
            // A belvedere with a lemon kiosk at the cliff edge above the town.
            var bv = new Vector2(CliffTop + 12, 330); float bh = Height(bv.x, bv.y);
            K(bv.x, bv.y).Block(travertine, P(bv.x, bh - 0.3f, bv.y), new Vector3(10, 0.5f, 14), 0, 0.5f);
            K(bv.x, bv.y).Box(travertine, P(bv.x - 5, bh + 0.7f, bv.y), new Vector3(0.4f, 1.0f, 14), 0, 0.5f);
            Solid(bv.x - 5.3f, bv.y - 7, bv.x - 4.7f, bv.y + 7);
            K(bv.x, bv.y).Block(Shapes.Mat(Shapes.Hex("#F2D43A"), 0.3f), P(bv.x + 2, bh, bv.y + 5), new Vector3(2.4f, 1.1f, 1.2f), 0, 0.5f);
            K(bv.x, bv.y).Cyl(Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.1f), P(bv.x + 2, bh + 2.3f, bv.y + 5), 1.8f, 0.4f, 8, true, 0.5f, 0.06f);
            L.Spots.Add(("Positina", P(CliffTop + 12, 0, 316), 270));
            L.Spots.Add(("Costa Limone beach", P(-2585, 0, 640), 270));
            L.Districts.Insert(0, (L.R(-3000, -400, -1400, 1500), "Costa Limone"));
        }

        // ---------- Val d'Oro ----------

        static readonly List<(Rect r, int kind)> fields = new List<(Rect, int)>();

        static IEnumerator Hills()
        {
            sun = Shapes.Mat(Shapes.Hex("#E9C334"), 0.05f); wheat = Shapes.Mat(Shapes.Hex("#D8B867"), 0.05f); field = Look.Dirt(1);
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
            // Vine rows, sunflower heads, olive trees in their fields.
            int n = 0;
            foreach (var (r, kind) in fields)
            {
                if (kind == 0)
                    for (float z = r.yMin + 2; z < r.yMax - 1; z += 3)
                        for (float x = r.xMin + 2; x < r.xMax - 2; x += 8) { var k = K(x, z); var a = G(x, z); var b = G(x + 8, z); k.Box(vine, (a + b) / 2 + Vector3.up * 0.7f, new Vector3((b - a).magnitude, 1.3f, 0.7f), Quaternion.LookRotation(b - a) * Quaternion.Euler(0, 90, 0), Vector2.one * 0.5f); }
                else if (kind == 3)
                    for (float z = r.yMin + 6; z < r.yMax; z += 12)
                        for (float x = r.xMin + 6; x < r.xMax; x += 12) { var at = G(x, z); var k = K(x, z); k.Cyl(bark, at, 0.18f, 1.6f, 5, false); k.Dome(olive, at + Vector3.up * 1.3f, 2.2f, 2.0f, 7, 2); }
                if (++n % 20 == 0) yield return null;
            }
            // Farmhouses on the hilltops with a cypress lane.
            for (int f = 0; f < 22; f++)
            {
                float x = R(1520, 2950), z = R(480, 1460);
                if ((new Vector2(x, z) - Monte).magnitude < MonteR + 70 || Mathf.Abs(z - 600) < 20 || Mathf.Abs(x - 2300) < 20) continue;
                House(Rect.MinMaxRect(x - 8, z - 5, x + 8, z + 5), EuroTex.Stone("#C9B08A"), 2, roof, false);
                House(Rect.MinMaxRect(x + 8, z - 3, x + 13, z + 3), EuroTex.Stone("#C9B08A"), 3, roof, false);
                for (int t = 0; t < 6; t++) { float tz = z - 10 - t * 7; Cypress(K(x - 3, tz), G(x - 3, tz)); Cypress(K(x + 3, tz), G(x + 3, tz)); }
            }
            yield return null;
            // The road from Aurelia and up to the town gate.
            DrapedRoad(new Vector2(X1, 600), new Vector2(2300, 600), 10, true);
            DrapedRoad(new Vector2(2300, 600), new Vector2(2300, 932), 9, true);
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
            var wallM = EuroTex.Stone("#BFA67F");
            // Cobbles over the hilltop.
            k.Quad(EuroTex.Cobble("#8A7A68"), P(cx - MonteR, top + 0.03f, cz - MonteR), P(cx - MonteR, top + 0.03f, cz + MonteR), P(cx + MonteR, top + 0.03f, cz + MonteR), P(cx + MonteR, top + 0.03f, cz - MonteR),
                new Vector2(0, 0), new Vector2(0, MonteR), new Vector2(MonteR, MonteR), new Vector2(MonteR, 0));
            // The walls, with round towers and a gate on the south.
            const int N = 48;
            for (int i = 0; i < N; i++)
            {
                float a0 = Mathf.PI * 2 * i / N, a1 = Mathf.PI * 2 * (i + 1) / N, deg = i * 360f / N;
                if (deg > 262 && deg < 278) continue;
                float r = MonteR - 6;
                var p0 = new Vector2(cx + Mathf.Cos(a0) * r, cz + Mathf.Sin(a0) * r); var p1 = new Vector2(cx + Mathf.Cos(a1) * r, cz + Mathf.Sin(a1) * r);
                var mid = (p0 + p1) / 2;
                float lowest = Mathf.Min(Height(p0.x, p0.y), Height(p1.x, p1.y));
                K(mid.x, mid.y).Block(wallM, P(mid.x, lowest - 4, mid.y), new Vector3((p1 - p0).magnitude + 0.4f, top - lowest + 14, 2.2f), Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg - 90, 0.5f);
                Solid(mid.x - 3, mid.y - 3, mid.x + 3, mid.y + 3);
                if (i % 6 == 0) { K(mid.x, mid.y).Cyl(wallM, P(mid.x, lowest - 4, mid.y), 3.6f, top - lowest + 18, 12); K(mid.x, mid.y).Cyl(roof, P(mid.x, top + 14, mid.y), 4.0f, 3, 12, true, 0.5f, 0.1f); }
            }
            // Tall towers.
            for (int t = 0; t < 11; t++)
            {
                float a = t * 2.4f, rr = 20 + (t * 13) % 55;
                float x = cx + Mathf.Cos(a) * rr, z = cz + Mathf.Sin(a) * rr;
                float h = 26 + (t * 7) % 24;
                k.Block(wallM, P(x, top, z), new Vector3(7, h, 7), 0, 0.5f);
                k.Box(dark, P(x, top + h - 3, z - 3.52f), new Vector3(1.4f, 2.4f, 0.05f), 0, 0.5f);
                Solid(x - 3.5f, z - 3.5f, x + 3.5f, z + 3.5f);
            }
            // Stone houses along two crossing lanes, a piazza with a well in the middle.
            for (int i = 0; i < 46; i++)
            {
                float x = cx + R(-78, 78), z = cz + R(-78, 78);
                if (Mathf.Abs(x - cx) < 8 || Mathf.Abs(z - cz) < 8 || (new Vector2(x, z) - Monte).magnitude > MonteR - 16 || (new Vector2(x, z) - Monte).magnitude < 22) continue;
                float w = R(7, 12), d = R(7, 11);
                var r = Rect.MinMaxRect(x - w / 2, z - d / 2, x + w / 2, z + d / 2);
                if (L.Hit(new Vector2(r.center.x + L.Origin.x, r.center.y + L.Origin.y))) continue;
                House(r, EuroTex.Stone(rnd.NextDouble() < 0.5f ? "#C9B08A" : "#B79E7C"), RI(2, 4), roof, false);
            }
            k.Cyl(wallM, P(cx, top, cz), 1.6f, 1.0f, 12);
            k.Disc(water, P(cx, top + 0.8f, cz), 1.3f, 12, 0.25f);
            k.Box(dark, P(cx, top + 2.4f, cz), new Vector3(3.2f, 0.15f, 0.15f), 0, 0.5f);
            Solid(cx - 1.7f, cz - 1.7f, cx + 1.7f, cz + 1.7f);
            // The cathedral front in white and green marble bands.
            var wht = Shapes.Mat(Shapes.Hex("#EEEAE0"), 0.4f); var grn = Shapes.Mat(Shapes.Hex("#3F6B54"), 0.4f);
            for (int b = 0; b < 12; b++) k.Block(b % 2 == 0 ? wht : grn, P(cx + 30, top + b * 1.6f, cz + 20), new Vector3(20, 1.6f, 30), 0, 0.5f);
            k.Gable(roof, wht, P(cx + 30, top + 19.2f, cz + 20), 30, 20, 5, 90, 0.4f, 1);
            Solid(cx + 20, cz + 5, cx + 40, cz + 35);
        }

        // ---------- Laguna Serena ----------

        const float IsW = 1800, IsE = 2620, IsS = -1150, IsN = -20, GrandS = -560, GrandN = -520;

        static IEnumerator Laguna()
        {
            var lag = EuroTex.Water("#4F8C8A");
            for (float x = 1400; x < 3000; x += 200)
                for (float z = -1500; z < 400; z += 200)
                    K(x + 100, z + 100).Ground(lag, L.R(x, z, x + 200, Mathf.Min(z + 200, 400)), Town.OceanY, 0.25f);
            L.Water.Add(L.R(1400, -1500, 3000, 400));
            var shore = Shapes.Mat(Shapes.Hex("#A99D84"), 0.1f);
            // The mainland shore along the city's edge.
            K(1350, -500).Box(stone, P(1402, -0.6f, -550), new Vector3(4, 1.4f, 1900), 0, 0.5f);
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
                Lamp(k, P(x + 25, -307.2f)); Lamp(k, P(x + 75, -292.8f));
            }
            L.Roads.Add(L.R(1300, -306, IsW, -294));
            Solid(1390, -308.2f, IsW, -307.4f); Solid(1390, -292.6f, IsW, -291.8f);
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
                    var k = K(rx, cz);
                    for (int s = 0; s < 5; s++) { float t = (s - 2) / 2f; float y = 0.9f * (1 - t * t); k.Box(travertine, P(rx + t * 4.4f, y - 0.1f, cz), new Vector3(2.3f, 0.3f, CalleW), 0, 0.5f); }
                    k.Box(Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.3f), P(rx, 1.1f, cz - CalleW / 2), new Vector3(RioW + 1, 0.6f, 0.2f), 0, 0.5f);
                    k.Box(Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.3f), P(rx, 1.1f, cz + CalleW / 2), new Vector3(RioW + 1, 0.6f, 0.2f), 0, 0.5f);
                }
            yield return null;
            // The palazzi: rows along each block, faces on the canals and calli.
            string[] vwalls = { "#A8473A", "#D9908A", "#D8A35A", "#E8D8B8", "#B8603E", "#C97B6A", "#E0B48C" };
            var zsI = new List<float> { IsS }; foreach (var c in calli) { if (c < GrandS) { zsI.Add(c - CalleW / 2); zsI.Add(c + CalleW / 2); } } zsI.Add(GrandS);
            var zsN = new List<float> { GrandN }; foreach (var c in calli) { if (c > GrandN) { zsN.Add(c - CalleW / 2); zsN.Add(c + CalleW / 2); } } zsN.Add(IsN);
            int count = 0;
            foreach (var zl in new[] { zsI, zsN })
                for (int j = 0; j + 1 < zl.Count; j += 2)
                    for (int i = 0; i + 1 < xsI.Count; i += 2)
                    {
                        float x0 = xsI[i] + 1.6f, x1 = xsI[i + 1] - 1.6f, z0 = zl[j] + 1.6f, z1 = zl[j + 1] - 1.6f;
                        if (x1 - x0 < 12 || z1 - z0 < 12) continue;
                        if (piazza.Overlaps(Rect.MinMaxRect(x0, z0, x1, z1))) { VeniceRow(x0, x1, z0, z1, piazza, vwalls); continue; }
                        VeniceBlock(x0, x1, z0, z1, vwalls);
                        if (++count % 10 == 0) yield return null;
                    }
            yield return null;
            PiazzaLeone(piazza);
            // The big stone bridge with shops over the grand canal, and a wooden one further east.
            var kb = K(2200, -540);
            for (int s = 0; s < 9; s++) { float t = (s - 4) / 4f; float y = 3.2f * (1 - t * t); kb.Box(travertine, P(2200, y, -540 + t * 26), new Vector3(22, 0.6f, 6.6f), 0, 0.5f); }
            kb.Block(EuroTex.Stucco("#E8DDC8"), P(2192, 2.6f, -540), new Vector3(5, 4, 24), 0, 0.5f);
            kb.Block(EuroTex.Stucco("#E8DDC8"), P(2208, 2.6f, -540), new Vector3(5, 4, 24), 0, 0.5f);
            kb.Gable(roof, EuroTex.Stucco("#E8DDC8"), P(2200, 6.6f, -540), 26, 22, 3.4f, 90, 0.4f, 1);
            L.Dry.Add(L.R(2194, GrandS - 2, 2206, GrandN + 2));
            var kw = K(2450, -540);
            kw.Box(Look.Wood("#7A5A3C"), P(2450, 0.5f, -540), new Vector3(6, 0.3f, 46), 0, 0.5f);
            kw.Box(Look.Wood("#7A5A3C"), P(2447.2f, 1.2f, -540), new Vector3(0.15f, 1.2f, 46), 0, 0.5f);
            kw.Box(Look.Wood("#7A5A3C"), P(2452.8f, 1.2f, -540), new Vector3(0.15f, 1.2f, 46), 0, 0.5f);
            L.Dry.Add(L.R(2446, GrandS - 2, 2454, GrandN + 2));
            // Mooring poles striped like candy along the grand canal.
            var poleA = Shapes.Mat(Shapes.Hex("#2E4F8F"), 0.4f);
            for (float x = IsW + 20; x < IsE; x += 26) { K(x, GrandN - 2).Cyl(poleA, P(x, Town.OceanY - 1, GrandN - 2.2f), 0.14f, 4.4f, 6); K(x, GrandS + 2).Cyl(white, P(x + 9, Town.OceanY - 1, GrandS + 2.2f), 0.14f, 4.4f, 6); }
            // Two little islands out in the lagoon: the cypress cemetery and the glassmakers.
            var cem = Rect.MinMaxRect(2720, -700, 2900, -540);
            L.Dry.Add(L.R(cem.xMin, cem.yMin, cem.xMax, cem.yMax));
            K(2810, -620).Ground(lawn, L.R(cem.xMin, cem.yMin, cem.xMax, cem.yMax), 0.05f, 0.1f);
            K(2810, -620).Box(Shapes.Mat(Shapes.Hex("#B8603E"), 0.2f), P(2810, 1.4f, -700), new Vector3(180, 3.6f, 0.6f), 0, 0.5f);
            for (float x = 2730; x < 2900; x += 12) for (float z = -690; z < -545; z += 18) Cypress(K(x, z), P(x, 0, z));
            yield return null;
            L.Spots.Add(("Piazza del Leone", P(2480, 0, -1000), 0));
            L.Spots.Add(("Laguna Serena: the Arch Bridge", P(2200, 0, -505), 180));
            L.Districts.Insert(0, (L.R(1400, -1500, 3000, 400), "Laguna Serena"));
        }

        static void VeniceBlock(float x0, float x1, float z0, float z1, string[] walls)
        {
            float d = Mathf.Min(13, (z1 - z0) / 2);
            VeniceRow(x0, x1, z0, z0 + d, Rect.zero, walls);
            VeniceRow(x0, x1, z1 - d, z1, Rect.zero, walls);
            if (z1 - z0 > 2 * d + 6) { VeniceRow(x0, x0 + d, z0 + d, z1 - d, Rect.zero, walls); VeniceRow(x1 - d, x1, z0 + d, z1 - d, Rect.zero, walls); }
        }

        static void VeniceRow(float x0, float x1, float z0, float z1, Rect skip, string[] walls)
        {
            bool alongX = x1 - x0 >= z1 - z0;
            float a = alongX ? x0 : z0, b = alongX ? x1 : z1;
            for (float s = a; s < b - 4;)
            {
                float w = 3 * RI(2, 6); if (b - (s + w) < 7) w = b - s;
                var r = alongX ? Rect.MinMaxRect(s, z0, s + w, z1) : Rect.MinMaxRect(x0, s, x1, s + w);
                s += w;
                if (skip.width > 0 && skip.Overlaps(r)) continue;
                string wall = walls[RI(0, walls.Length)];
                var bay = EuroTex.VeniceBay(wall, RI(0, 3));
                int floors = RI(3, 6);
                float h = floors * 3.5f;
                var k = K(r.center.x, r.center.y);
                Solid(r.xMin, r.yMin, r.xMax, r.yMax);
                var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
                for (int i = 0; i < 4; i++)
                {
                    var p0 = c[i]; var p1 = c[(i + 1) % 4]; float len = (p1 - p0).magnitude;
                    Wall(k, bay, p0, p1, 0, h, new Vector2(Mathf.Max(1, Mathf.Round(len / 3)) / len, 1 / 3.5f));
                }
                k.Box(Shapes.Mat(Shapes.Hex("#EDE8DE"), 0.3f), P(r.center.x, h + 0.15f, r.center.y), new Vector3(r.width + 0.4f, 0.3f, r.height + 0.4f), 0, 0.5f);
                k.Hip(roof, P(r.center.x, h + 0.3f, r.center.y), r.width, r.height, Mathf.Min(r.width, r.height) * 0.14f, 0, 0.3f, 1);
                if (rnd.NextDouble() < 0.6f) { var ch = P(r.xMin + 1.2f, h + 0.3f, r.center.y); k.Cyl(brick, ch, 0.35f, 2.4f, 6, false); k.Cyl(brick, ch + Vector3.up * 2.4f, 0.35f, 0.9f, 6, true, 0.5f, 0.8f); }
                if (rnd.NextDouble() < 0.3f) { var ch = P(r.center.x, h + 0.3f, r.center.y); k.Box(Look.Wood("#6E5236"), ch + Vector3.up * 2.2f, new Vector3(4, 0.15f, 3), 0, 0.5f); for (int q = 0; q < 4; q++) k.Box(Look.Wood("#6E5236"), ch + new Vector3(q % 2 == 0 ? -1.9f : 1.9f, 1.1f, q < 2 ? -1.4f : 1.4f), new Vector3(0.12f, 2.2f, 0.12f), 0, 0.5f); }
            }
        }

        static void PiazzaLeone(Rect pz)
        {
            var k = K(pz.center.x, pz.center.y);
            k.Ground(EuroTex.Slabs("#D6CCBA"), L.R(pz.xMin, pz.yMin, pz.xMax, pz.yMax), 0.07f, 0.5f);
            for (float x = pz.xMin + 6; x < pz.xMax; x += 12) k.Box(Shapes.Mat(Shapes.Hex("#F0ECE4"), 0.3f), P(x, 0.08f, pz.center.y), new Vector3(0.5f, 0.01f, pz.height - 4), 0, 0.5f, true);
            // The basilica at the west end: five domes over a front of arches with gold mosaics.
            float bx = pz.xMin + 22, bz = pz.center.y;
            var front = EuroTex.Stone("#E4D8C2"); var gold = Shapes.Glow(Shapes.Hex("#D9B04A"));
            k.Block(front, P(bx, 0, bz), new Vector3(36, 20, 60), 0, 0.5f);
            for (int a = 0; a < 5; a++) { k.Box(gold, P(bx + 18.05f, 13, bz - 22 + a * 11), new Vector3(0.1f, 5, 7), 0, 0.5f); k.Box(dark, P(bx + 18.05f, 3.6f, bz - 22 + a * 11), new Vector3(0.12f, 6.4f, 5), 0, 0.5f); }
            foreach (var (dx, dz, r) in new[] { (0f, 0f, 9f), (0f, -20f, 6.5f), (0f, 20f, 6.5f), (-14f, 0f, 6.5f), (13f, 0f, 6.5f) })
            {
                k.Cyl(front, P(bx + dx, 20, bz + dz), r, 3, 16, false);
                k.Dome(lead, P(bx + dx, 23, bz + dz), r, r * 0.9f, 16, 5);
                k.Cyl(Shapes.Mat(Shapes.Hex("#C9A227"), 0.7f), P(bx + dx, 23 + r * 0.9f, bz + dz), 0.6f, 2.4f, 6, true, 0.5f, 0.15f);
            }
            Solid(bx - 18, bz - 30, bx + 18, bz + 30);
            // The bell tower: brick shaft, open belfry, green pyramid with a gold angel.
            float tx = pz.xMin + 70, tz = pz.yMin + 14;
            k.Block(brick, P(tx, 0, tz), new Vector3(12, 52, 12), 0, 1);
            k.Block(travertine, P(tx, 52, tz), new Vector3(12.6f, 1, 12.6f), 0, 0.5f);
            for (int q = 0; q < 4; q++) k.Block(travertine, P(tx + (q % 2 == 0 ? -5.2f : 5.2f), 53, tz + (q < 2 ? -5.2f : 5.2f)), new Vector3(2.2f, 8, 2.2f), 0, 0.5f);
            k.Block(travertine, P(tx, 61, tz), new Vector3(12.6f, 1.4f, 12.6f), 0, 0.5f);
            k.Block(brick, P(tx, 62.4f, tz), new Vector3(10, 7, 10), 0, 1);
            k.Cyl(Shapes.Mat(Shapes.Hex("#5E8F6E"), 0.4f), P(tx, 69.4f, tz), 7.1f, 13, 4, true, 0.5f, 0.05f);
            k.Box(Shapes.Mat(Shapes.Hex("#E0B84A"), 0.8f), P(tx, 83.4f, tz), new Vector3(0.8f, 2.2f, 0.8f), 0, 0.5f);
            Solid(tx - 6, tz - 6, tx + 6, tz + 6);
            // The pink palace along the quay: two tiers of white arcades under the diamond wall.
            float px0 = pz.xMin + 2, px1 = pz.xMin + 110, pzS = IsS + 1, pzN = IsS + 22;
            var arc = EuroTex.Arcade("#EFE9DE");
            var c = new[] { new Vector2(px0, pzS), new Vector2(px1, pzS), new Vector2(px1, pzN), new Vector2(px0, pzN) };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i]; var p1 = c[(i + 1) % 4]; float len = (p1 - p0).magnitude;
                Wall(k, arc, p0, p1, 0, 14, new Vector2(Mathf.Round(len / 4) / len, 1 / 7f));
                Wall(k, EuroTex.Diamond(), p0, p1, 14, 26, new Vector2(1 / 6f, 1 / 6f));
            }
            k.Box(Shapes.Mat(Shapes.Hex("#F1ECE4"), 0.3f), P((px0 + px1) / 2, 26.6f, (pzS + pzN) / 2), new Vector3(px1 - px0 + 0.6f, 1.2f, pzN - pzS + 0.6f), 0, 0.5f);
            for (float x = px0 + 2; x < px1; x += 4) k.Box(Shapes.Mat(Shapes.Hex("#F1ECE4"), 0.3f), P(x, 27.8f, pzS - 0.1f), new Vector3(1.2f, 1.2f, 0.4f), 45, 0.5f);
            Solid(px0, pzS, px1, pzN);
            // Two columns on the quay, a lion on one and a saint on the other.
            foreach (var (x, lion) in new[] { (pz.xMin + 128f, true), (pz.xMin + 150f, false) })
            {
                var at = P(x, 0, IsS + 6);
                k.Block(travertine, at, new Vector3(3, 2, 3), 0, 0.5f);
                k.Cyl(Shapes.Mat(Shapes.Hex("#9AA3A8"), 0.5f), at + Vector3.up * 2, 0.9f, 14, 12);
                k.Block(travertine, at + Vector3.up * 16, new Vector3(2.4f, 1, 2.4f), 0, 0.5f);
                if (lion) { k.Box(Shapes.Mat(Shapes.Hex("#5F6A5E"), 0.6f), at + Vector3.up * 17.8f, new Vector3(1.2f, 1.4f, 2.6f), 0, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#5F6A5E"), 0.6f), at + new Vector3(0, 18.4f, 1.4f), new Vector3(1.0f, 1.0f, 0.8f), 0, 0.5f); }
                else { k.Cyl(marble, at + Vector3.up * 17, 0.5f, 2.6f, 8); k.Dome(marble, at + Vector3.up * 19.6f, 0.35f, 0.5f, 8, 2); }
                var lp = new Vector3(at.x - L.Origin.x, 0, at.z - L.Origin.y); Solid(lp.x - 1.5f, lp.z - 1.5f, lp.x + 1.5f, lp.z + 1.5f);
            }
            // Café tables with an orchestra stand, and gondolas waiting at the quay.
            for (int t = 0; t < 16; t++) Cafe(K(pz.xMin + 60 + (t % 8) * 6, pz.yMax - 8 - (t / 8) * 5), P(pz.xMin + 60 + (t % 8) * 6, pz.yMax - 8 - (t / 8) * 5));
            var gon = Shapes.Mat(Shapes.Hex("#15161A"), 0.6f);
            for (int g = 0; g < 6; g++)
            {
                var at = P(pz.xMin + 120 + g * 5, Town.OceanY + 0.1f, IsS - 5);
                var kk = K(pz.xMin + 120 + g * 5, IsS - 5);
                kk.Box(gon, at + Vector3.up * 0.3f, new Vector3(1.4f, 0.5f, 10), 0, 0.5f);
                kk.Box(gon, at + new Vector3(0, 0.8f, 4.9f), new Vector3(0.3f, 1.2f, 0.5f), 0, 0.5f);
                kk.Box(Shapes.Mat(Shapes.Hex("#B8342B"), 0.2f), at + new Vector3(0, 0.6f, 0), new Vector3(1.1f, 0.2f, 1.6f), 0, 0.5f);
                kk.Cyl(poleStripe, at + new Vector3(0.9f, -0.5f, 0), 0.12f, 3.8f, 6);
            }
            GondolaAt = P(pz.xMin + 160, Town.OceanY, IsS - 8); GondolaYaw = 90;
            GondolaDock = P(pz.xMin + 160, 0, IsS + 3);
        }

        static Material poleStripe => Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.4f);
    }
}
