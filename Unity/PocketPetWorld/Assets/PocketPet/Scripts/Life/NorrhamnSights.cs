using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Norrhamn's old town and sights.
    public static partial class Norrhamn
    {
        // ---------- Gamla Öya ----------

        static readonly float[] GXs = { -255, -200, -130, -60, 0, 60, 130, 190, 235 };
        static readonly float[] GZs = { -158, -110, -40, 30, 78 };
        const float Lane = 5;
        static readonly Rect SlottetR = Rect.MinMaxRect(-197.5f, 32.5f, -2.5f, 77.5f);
        static readonly Rect SlottsbackenR = Rect.MinMaxRect(-127.5f, -37.5f, -62.5f, 27.5f);   // the open square in front of the palace
        static readonly Rect StortorgetR = Rect.MinMaxRect(-57.5f, -107.5f, -2.5f, -42.5f);
        static readonly Rect KyrkanR = Rect.MinMaxRect(2.5f, -37.5f, 57.5f, 27.5f);

        static void GamlaOya()
        {
            for (int i = 0; i + 1 < GXs.Length; i++)
                for (int j = 0; j + 1 < GZs.Length; j++)
                {
                    float x0 = GXs[i] + (i == 0 ? 0 : Lane / 2), x1 = GXs[i + 1] - (i + 1 == GXs.Length - 1 ? 0 : Lane / 2);
                    float z0 = GZs[j] + (j == 0 ? 0 : Lane / 2), z1 = GZs[j + 1] - (j + 1 == GZs.Length - 1 ? 0 : Lane / 2);
                    var cell = Rect.MinMaxRect(x0, z0, x1, z1);
                    if (cell.Overlaps(SlottetR) || cell.Overlaps(StortorgetR) || cell.Overlaps(KyrkanR) || cell.Overlaps(SlottsbackenR)) continue;
                    Town.EuroBegin(L, cell, 0.05f);
                    float d = Mathf.Min(10, Mathf.Min(x1 - x0, z1 - z0) / 2 - 0.5f);
                    GamlaRow(x0, x1, z0, z0 + d, true);
                    GamlaRow(x0, x1, z1 - d, z1, true);
                    if (z1 - z0 > 2 * d + 3)
                    {
                        GamlaRow(z0 + d, z1 - d, x0, x0 + d, false);
                        GamlaRow(z0 + d, z1 - d, x1 - d, x1, false);
                    }
                    var k = K(cell.center.x, cell.center.y);
                    k.Ground(cobble, L.R(x0 + d, z0 + d, x1 - d, z1 - d), 0.01f, 0.5f);
                    if (x1 - x0 > 2 * d + 6) { Town.EuroTree(L, P(cell.center.x, cell.center.y), Town.EuroPlant.Birch, 9); Town.EuroBenchAt(L, P(cell.center.x + 2.4f, cell.center.y), 90, true); }
                }
            // Lanterns along the lanes.
            foreach (var x in GXs) for (float z = -150; z < 75; z += 16) if (!SlottetR.Contains(new Vector2(x, z)) && !StortorgetR.Contains(new Vector2(x, z)) && !SlottsbackenR.Contains(new Vector2(x + 1.9f, z))) Lamp(null, P(x + 1.9f, z), true);
            // Stortorget: the well, café tables and the market stalls.
            var sq = StortorgetR;
            var kk = K(sq.center.x, sq.center.y);
            kk.Ground(EuroTex.Cobble("#8A847C"), L.R(sq.xMin, sq.yMin, sq.xMax, sq.yMax), 0.012f, 0.5f);
            var wc = P(sq.center.x, sq.center.y); var up = Vector3.up;
            for (int s = 0; s < 3; s++) kk.Cyl(granite, wc + up * s * 0.17f, 3.9f - s * 0.45f, 0.17f, 8);
            kk.Block(stone, wc + up * 0.5f, new Vector3(2.4f, 0.5f, 2.4f)); kk.Block(stone, wc + up, new Vector3(1.9f, 2.1f, 1.9f), 0, 0.5f); kk.Box(granite, wc + up * 3.2f, new Vector3(2.4f, 0.24f, 2.4f), 0, 0.5f, true, true); kk.Cyl(stone, wc + up * 3.3f, 0.9f, 0.7f, 12, true, 0.5f, 0.5f); kk.Dome(stone, wc + up * 4.0f, 0.55f, 0.9f, 12, 4);
            for (int e = 0; e < 4; e++) { var q = Quaternion.Euler(0, e * 90, 0); kk.Tube(Shapes.Mat(Shapes.Hex("#6E6440"), 0.6f), wc + up * 1.9f + q * new Vector3(0, 0, 0.95f), wc + up * 1.8f + q * new Vector3(0, 0, 1.35f), 0.06f, 7); kk.Cyl(granite, wc + up * 0.5f + q * new Vector3(0, 0, 1.75f), 0.55f, 0.5f, 12, false); kk.Disc(water, wc + up * 0.92f + q * new Vector3(0, 0, 1.75f), 0.48f, 12, 0.3f); kk.Box(granite, wc + up * 2.4f + q * new Vector3(0, 0, 0.98f), new Vector3(0.8f, 0.8f, 0.1f), q, Vector2.one * 0.5f, true, true); }
            Solid(sq.center.x - 2.4f, sq.center.y - 2.4f, sq.center.x + 2.4f, sq.center.y + 2.4f);
            for (int t = 0; t < 6; t++) Cafe(kk, P(sq.xMin + 6 + t * 7.5f, sq.yMax - 5));
            for (int t = 0; t < 3; t++) Stall(kk, P(sq.xMin + 8 + t * 16, sq.yMin + 6), 0);
            for (int t = 0; t < 4; t++) { Lamp(null, P(t % 2 == 0 ? sq.xMin + 4 : sq.xMax - 4, t < 2 ? sq.yMin + 12 : sq.yMax - 9), false); Bench(null, P(sq.center.x + (t % 2 == 0 ? -6.5f : 6.5f), sq.center.y + (t < 2 ? -4 : 4)), t % 2 == 0 ? 270 : 90); }
            Jet.Letters(L.Root, P(sq.center.x, 4.5f, sq.yMin - 0.2f), 180, "STORTORGET", "#2B2723", 10, 0.9f);
        }

        static void GamlaRow(float a, float b, float c, float e, bool alongX)
        {
            float s = a;
            while (s < b - 3)
            {
                float w = R(4.8f, 8.2f);
                if (b - (s + w) < 4.8f) w = b - s;
                float t = s + w;
                Town.EuroBuilding(alongX ? Rect.MinMaxRect(s, c, t, e) : Rect.MinMaxRect(c, s, e, t), "old town", RI(4, 6), RI(0, 100000), -1, -1, rnd.NextDouble() < 0.72f ? null : "copper|#6E9C8A");
                s = t;
            }
        }

        static void Cafe(Kit k, Vector3 at) => Town.EuroCafe(L, at, 0, new[] { "#F2EEE6", "#24405E", "#7A2E2A" }[RI(0, 3)], true);

        /// A market stall: striped canopy on poles, crates heaped with fruit, flowers or fish.
        static void Stall(Kit k, Vector3 at, float yaw)
        {
            string stripe = new[] { "#24405E", "#A8322A", "#2F5D46" }[RI(0, 3)]; int goods = RI(0, 3), seed = RI(0, 100);
            void Canopy(Kit kk, Vector3 p, Quaternion q) { var c = Shapes.Mat(Shapes.Hex(stripe), 0.1f); var w = Shapes.Mat(Shapes.Hex("#F6F2E8"), 0.1f); for (int i = 0; i < 9; i++) { float x0 = -1.8f + i * 0.4f, x1 = x0 + 0.4f; var m = i % 2 == 0 ? c : w; Vector3 V3(float x, float y, float z) => p + q * new Vector3(x, y, z); foreach (var (z0, y0, z1, y1) in new[] { (-1.2f, 2.15f, 0f, 2.75f), (0f, 2.75f, 1.2f, 2.15f) }) { kk.Quad(m, V3(x0, y0, z0), V3(x0, y1, z1), V3(x1, y1, z1), V3(x1, y0, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); kk.Quad(m, V3(x1, y0 - 0.01f, z0), V3(x1, y1 - 0.01f, z1), V3(x0, y1 - 0.01f, z1), V3(x0, y0 - 0.01f, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } kk.Box(m, V3((x0 + x1) / 2, 2.04f, -1.2f), new Vector3(0.4f, 0.24f, 0.02f), q, Vector2.one * 0.5f); kk.Box(m, V3((x0 + x1) / 2, 2.04f, 1.2f), new Vector3(0.4f, 0.24f, 0.02f), q, Vector2.one * 0.5f); } }
            Town.EuroSwap(L, at, 2.2f, 2.8f, (kk, p) => { var q = Quaternion.Euler(0, yaw, 0); Canopy(kk, p, q); kk.Box(wood, p + q * new Vector3(0, 0.45f, 0), new Vector3(3.2f, 0.9f, 1.4f), q, Vector2.one * 0.5f); }, (kk, p) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); Canopy(kk, p, q); Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y, z); var pole = Shapes.Mat(Shapes.Hex("#D9D6CE"), 0.5f);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) kk.Tube(pole, A(e * 1.7f, 0, f * 1.05f), A(e * 1.7f, 2.2f, f * 1.05f), 0.03f, 6); kk.Tube(pole, A(-1.75f, 2.7f, 0), A(1.75f, 2.7f, 0), 0.03f, 6);
                for (int b = 0; b < 10; b++) kk.Box(wood, A(-1.44f + b * 0.32f, 0.4f, -0.6f), new Vector3(0.3f, 0.76f, 0.03f), q, Vector2.one * 0.5f); kk.Box(wood, A(0, 0.8f, 0), new Vector3(3.3f, 0.05f, 1.4f), q, Vector2.one * 0.5f, true, true);
                string[] fruit = { "#C8322E", "#E0B330", "#6E9A3E", "#E8792B", "#6B3A7A", "#F2D43A" }, petals = { "#D9455F", "#F2C14E", "#F1ECE4", "#B07CD8", "#E8788A", "#5B7FD0" };
                for (int c = 0; c < 4; c++) for (int r = 0; r < 2; r++)
                {
                    float x = -1.2f + c * 0.8f, z = -0.34f + r * 0.6f, y = 0.86f + r * 0.14f; int g = (c * 5 + r * 3 + seed) % 6; kk.Box(Shapes.Mat(Shapes.Hex("#C9A77A"), 0.1f), A(x, y, z), new Vector3(0.7f, 0.16f, 0.5f), q, Vector2.one * 0.5f);
                    if (goods == 1) { for (int i = 0; i < 9; i++) { var s = A(x - 0.24f + i % 3 * 0.24f, y + 0.08f, z - 0.15f + i / 3 * 0.15f); kk.Tube(Shapes.Mat(Shapes.Hex("#4C7A38"), 0.1f), s, s + Vector3.up * 0.24f, 0.03f, 4, false, 0.07f); kk.Dome(Shapes.Mat(Shapes.Hex(petals[(g + i / 3) % 6]), 0.2f), s + Vector3.up * 0.24f, 0.075f, 0.08f, 7, 2); } }
                    else { var m = Shapes.Mat(Shapes.Hex(goods == 2 && r == 0 ? "#C9D3D8" : fruit[g]), goods == 2 ? 0.7f : 0.35f); for (int i = 0; i < 20; i++) { var s = A(x - 0.27f + i % 5 * 0.135f, y + 0.07f + (i * 7 % 5) * 0.012f, z - 0.17f + i / 5 * 0.115f); if (goods == 2 && r == 0) kk.Tube(m, s - q * new Vector3(0.09f, 0, 0), s + q * new Vector3(0.09f, 0.02f, 0), 0.03f, 6, true, 0.008f); else { kk.Dome(m, s, 0.062f, 0.075f, 7, 2); } } }
                    kk.Box(Shapes.Mat(Shapes.Hex("#24272C"), 0.1f), A(x, y + 0.2f, z - 0.26f), new Vector3(0.24f, 0.15f, 0.015f), q, Vector2.one * 0.5f);
                }
                foreach (int e in new[] { -1, 1 }) kk.Box(Shapes.Mat(Shapes.Hex("#B8926A"), 0.1f), A(e * 1.2f, 0.18f, -0.95f), new Vector3(0.6f, 0.32f, 0.4f), q, Vector2.one * 0.5f);
            });
            var c0 = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            Solid(c0.x - 1.7f, c0.z - 0.8f, c0.x + 1.7f, c0.z + 0.8f);
        }

        // ---------- Slottet ----------

        static void Slottet()
        {
            var r = SlottetR; var k = K(r.center.x, r.center.y); var up = Vector3.up; const int paint = 0;
            // Four wings round a courtyard, the corners a floor higher.
            void Wing(float x0, float z0, float x1, float z1, int floors) => Town.EuroAlone(L, Rect.MinMaxRect(x0, z0, x1, z1), 0.02f, "palace", floors, 9, 15, paint, 5, null, 0.6f, false);
            float a0 = r.xMin, a1 = r.xMax, b0 = r.yMin, b1 = r.yMax;
            foreach (float x in new[] { a0, a1 - 16 }) { Wing(x, b0, x + 16, b0 + 13, 5); Wing(x, b1 - 13, x + 16, b1, 5); Wing(x + (x == a0 ? 1 : 0), b0 + 13, x + (x == a0 ? 16 : 15), b1 - 13, 4); }
            float gx = r.center.x; Wing(a0 + 16, b0 + 1, gx - 11, b0 + 12, 4); Wing(gx + 11, b0 + 1, a1 - 16, b0 + 12, 4); Wing(a0 + 16, b1 - 12, a1 - 16, b1 - 1, 4); Wing(gx - 11, b0 + 0.6f, gx + 11, b0 + 13, 5);
            k.Ground(EuroTex.Cobble("#9A948C"), L.R(a0 + 15, b0 + 11, a1 - 15, b1 - 11), 0.012f, 0.5f);
            // The south portal: paired columns on a plinth, a balcony, a coat of arms held by lions, the great doors.
            var gate = P(gx, b0 + 0.6f); var g = EuroTex.Stone("#D9CDB6"); Vector3 A(float x, float y, float o) => gate + new Vector3(x, y, -o);
            foreach (float x in new[] { -7.4f, -5.4f, 5.4f, 7.4f }) { k.Block(g, A(x, 0, 1.3f), new Vector3(1.6f, 1.5f, 1.6f), 0, 0.5f); Town.EuroColumn(k, g, A(x, 1.5f, 1.3f), 0.52f, 8.4f, true, 16); }
            Town.EuroArches(k, g, A(-4.2f, 0, 0.5f), A(4.2f, 0, 0.5f), 9.9f, 1, 0.58f, 4.6f, 1, 0.5f, Shapes.Mat(Shapes.Hex("#33261C"), 0.35f), stone); k.Box(g, A(0, 10.5f, 0.9f), new Vector3(17.4f, 1.2f, 2.9f), 0, 0.5f, true, true); Town.EuroLedge(k, g, A(-8.7f, 11.0f, 2.3f), A(8.7f, 11.0f, 2.3f), 0.5f, 0.5f); Town.EuroBalusters(k, g, A(-8.5f, 11.5f, 2.1f), A(8.5f, 11.5f, 2.1f), 1.05f);
            foreach (int e in new[] { -1, 1 }) { for (int p = 0; p < 4; p++) { k.Box(Look.Wood("#5A3A26"), A(e * 1.15f, 0.8f + p * 1.25f, 0.08f), new Vector3(1.8f, 1.05f, 0.1f), 0, 0.5f, true, true); k.Box(Look.Wood("#6B4830"), A(e * 1.15f, 0.8f + p * 1.25f, 0.13f), new Vector3(1.35f, 0.7f, 0.1f), 0, 0.5f, true, true); } }
            k.Tube(gold, A(0, 16.6f, 0.05f), A(0, 16.6f, 0.35f), 1.2f, 20); k.Tube(Shapes.Mat(Shapes.Hex("#2D5DA8"), 0.4f), A(0, 16.6f, 0.05f), A(0, 16.6f, 0.4f), 0.95f, 20); for (int i = 0; i < 3; i++) k.Dome(gold, A(i == 0 ? 0 : i == 1 ? -0.4f : 0.4f, i == 0 ? 16.0f : 16.6f, 0.45f), 0.24f, 0.3f, 6, 2); k.Cyl(gold, A(0, 17.8f, 0.2f), 0.55f, 0.5f, 10, true, 0.5f, 0.75f); foreach (int e in new[] { -1, 1 }) Town.EuroStatue(k, g, A(e * 2.3f, 15.2f, 0.4f), 2.6f, 180, 1);
            // The guards' blue sentry boxes, cannon and chained posts.
            foreach (float x in new[] { -11.5f, 11.5f })
            {
                var c = A(x, 0, 2.6f); var blue = Shapes.Mat(Shapes.Hex("#2E5E8E"), 0.35f); var yel = Shapes.Mat(Shapes.Hex("#E0B330"), 0.35f);
                k.Box(blue, c + new Vector3(0, 1.3f, 0.6f), new Vector3(1.4f, 2.6f, 0.08f)); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? blue : yel, c + new Vector3(e * 0.68f, 0.22f + i * 0.433f, 0), new Vector3(0.08f, 0.434f, 1.25f), 0, 0.5f); k.Cyl(copper, c + up * 2.6f, 1.1f, 0.8f, 4, true, 0.5f, 0.06f); k.Dome(gold, c + up * 3.4f, 0.12f, 0.24f, 8, 3); Solid(gx + x - 0.8f, b0 - 2.8f, gx + x + 0.8f, b0 - 1.2f);
            }
            for (int i = 0; i < 14; i++) { float x = -88 + i * 12.5f + (i > 6 ? 13 : 0); var c = A(x, 0, 2); k.Cyl(granite, c, 0.2f, 0.85f, 8, true, 0.5f, 0.16f); k.Dome(granite, c + up * 0.85f, 0.18f, 0.16f, 8, 2); if (i == 6 || i == 13) continue; for (int s = 0; s < 8; s++) { Vector3 C(float t) => c + new Vector3(t * 12.5f, 0.75f - 0.4f * Mathf.Sin(t * Mathf.PI), 0); k.Tube(dark, C(s / 8f), C((s + 1) / 8f), 0.025f, 4, false); } }
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            Jet.Letters(L.Root, P(gx, 10.5f, b0 - 1.95f), 180, "SLOTTET", "#8A6A1E", 8, 0.8f);
            // Slottsbacken, the square before the portal: pale bands to the gate, an obelisk, lamps, benches and guns.
            var sq = SlottsbackenR; var yk = K(sq.center.x, sq.center.y); var pave = EuroTex.Slabs("#CFC6B4"); yk.Ground(EuroTex.Cobble("#8A847C"), L.R(sq.xMin, sq.yMin, sq.xMax, sq.yMax + 5), 0.013f, 0.5f);
            foreach (float x in new[] { -112f, -106f, -94f, -88f }) yk.Ground(pave, L.R(x - 0.5f, sq.yMin, x + 0.5f, sq.yMax + 4), 0.02f, 0.5f); for (float z = sq.yMin + 5; z < sq.yMax; z += 10) yk.Ground(pave, L.R(sq.xMin, z - 0.4f, sq.xMax, z + 0.4f), 0.022f, 0.5f);
            var ob = P(-100, -14); for (int s = 0; s < 4; s++) yk.Block(granite, ob + up * s * 0.2f, new Vector3(6.4f - s * 0.9f, 0.2f, 6.4f - s * 0.9f), 0, 0.5f); yk.Block(granite, ob + up * 0.8f, new Vector3(2.4f, 2.6f, 2.4f), 0, 0.5f); yk.Box(granite, ob + up * 3.5f, new Vector3(2.9f, 0.3f, 2.9f), 0, 0.5f, true, true); yk.Cyl(granite, ob + up * 3.65f, 1.25f, 15, 4, false, 0.5f, 0.8f); yk.Cyl(gold, ob + up * 18.65f, 0.82f, 1.3f, 4, true, 0.5f, 0.02f); Solid(-103.2f, -17.2f, -96.8f, -10.8f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float z = -30 + i * 14; Lamp(null, P(-100 + e * 14, z), false); Bench(null, P(-100 + e * 17, z + 6), e < 0 ? 90 : 270); if (i < 3) Linden(null, P(-100 + e * 27, z + 3)); var gun = P(-100 + e * 9.5f, 22 - i * 3.2f); yk.Block(granite, gun, new Vector3(1.5f, 0.35f, 0.8f), 0, 0.5f); yk.Tube(Shapes.Mat(Shapes.Hex("#3E5A4C"), 0.6f), gun + new Vector3(-e * 0.8f, 0.6f, 0), gun + new Vector3(e * 1.1f, 0.85f, 0), 0.26f, 10, true, 0.17f); Solid(-100 + e * 9.5f - 1, 21.6f - i * 3.2f, -100 + e * 9.5f + 1, 22.4f - i * 3.2f); }
            // A wide cobbled slope down to the quay on the north.
            K(r.center.x, 82).Ground(EuroTex.Cobble("#8A847C"), L.R(r.xMin, r.yMax, r.xMax, 80), 0.01f, 0.5f);
        }

        static void Storkyrkan()
        {
            var r = KyrkanR;
            var k = K(r.center.x, r.center.y); var up = Vector3.up;
            var wall = EuroTex.Stucco("#D9B48A"); var trim = EuroTex.Stone("#E6DAC4");
            var body = Rect.MinMaxRect(r.xMin + 6, r.yMin + 14, r.xMax - 6, r.yMax - 4);
            k.Block(wall, P(body.center.x, -0.4f, body.center.y), new Vector3(body.width, 14.4f, body.height), 0, 0.5f); k.Block(granite, P(body.center.x, -0.4f, body.center.y), new Vector3(body.width + 0.3f, 1.3f, body.height + 0.3f), 0, 0.5f);
            k.Gable(copper, wall, P(body.center.x, 14, body.center.y), body.height, body.width, 8, 90, 0.5f, 0.5f); Ledges(k, trim, body, 13.1f, 0.9f, 0.6f);
            int side = 0; foreach (var (a, b) in Around(body)) { bool ends = side++ % 2 == 0; Lancets(k, trim, a, b, 3.2f, 7.6f, ends ? 4 : 6, 0.42f, 1); int n = ends ? 4 : 6; for (int i = 0; i <= n; i++) { var c = Vector3.Lerp(a, b, i / (float)n); k.Block(wall, c, new Vector3(1.2f, 11.4f, 1.2f), 0, 0.5f); k.Block(trim, c + up * 11.4f, new Vector3(1.35f, 0.3f, 1.35f)); k.Cyl(trim, c + up * 11.7f, 0.85f, 0.8f, 4, true, 0.5f, 0.1f); } }
            // The tower: a clock on each face, arches where the bells hang, a stepped copper spire with gold balls.
            var tc = new Vector2(r.center.x, r.yMin + 7.5f); var tr = Rect.MinMaxRect(tc.x - 5.5f, tc.y - 5.5f, tc.x + 5.5f, tc.y + 5.5f);
            k.Block(wall, P(tc.x, -0.5f, tc.y), new Vector3(11, 34, 11), 0, 0.5f); k.Block(granite, P(tc.x, -0.5f, tc.y), new Vector3(11.4f, 1.6f, 11.4f), 0, 0.5f); foreach (float y in new[] { 11f, 22f, 33f, 45.4f }) Ledges(k, trim, tr, y, y > 40 ? 1.2f : 0.7f, y > 40 ? 0.9f : 0.5f);
            foreach (float x in new[] { -5.1f, 5.1f }) foreach (float z in new[] { -5.1f, 5.1f }) for (int i = 0; i < 44; i++) k.Box(trim, P(tc.x + x, 1.6f + i, tc.y + z), new Vector3(i % 2 == 0 ? 1.4f : 1.0f, 0.9f, i % 2 == 0 ? 1.0f : 1.4f), 0, 0.5f, false);
            foreach (var (a, b) in Around(tr))
            {
                var o = Vector3.Cross(up, (b - a).normalized); var m = (a + b) / 2; var turn = Quaternion.LookRotation(-o); Town.EuroArches(k, wall, a + up * 33.5f, b + up * 33.5f, 12, 2, 0.5f, 6.6f, 1, 1.1f, Shapes.Mat(Shapes.Hex("#241F1A"), 0.1f), trim);
                k.Tube(trim, m + up * 27.6f, m + up * 27.6f + o * 0.25f, 2.3f, 28); k.Tube(Shapes.Mat(Shapes.Hex("#1E2F4A"), 0.4f), m + up * 27.6f, m + up * 27.6f + o * 0.3f, 2.05f, 28); for (int i = 0; i < 12; i++) { float g = i * Mathf.PI / 6; k.Box(gold, m + up * (27.6f + Mathf.Cos(g) * 1.75f) + (b - a).normalized * Mathf.Sin(g) * 1.75f + o * 0.32f, new Vector3(0.12f, 0.36f, 0.05f), turn * Quaternion.Euler(0, 0, -g * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); } k.Box(gold, m + up * 28.2f + o * 0.33f, new Vector3(0.14f, 1.4f, 0.05f), turn, Vector2.one * 0.5f); k.Box(gold, m + up * 27.6f + (b - a).normalized * 0.45f + o * 0.33f, new Vector3(1.0f, 0.16f, 0.05f), turn, Vector2.one * 0.5f, true, true);
                Lancets(k, trim, Vector3.Lerp(a, b, 0.3f), Vector3.Lerp(a, b, 0.7f), 14, 5.4f, 1, 0.42f, 1);
            }
            k.Block(wall, P(tc.x, 45, tc.y), new Vector3(10.6f, 1, 10.6f)); k.Cyl(copper, P(tc.x, 46, tc.y), 6.6f, 2.4f, 8, false, 0.5f, 5.0f); k.Cyl(copper, P(tc.x, 48.4f, tc.y), 5.0f, 5.4f, 8, false, 0.5f, 3.4f);
            for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4 + 0.39f; Town.EuroColumn(k, copper, P(tc.x + Mathf.Cos(g) * 2.6f, 53.8f, tc.y + Mathf.Sin(g) * 2.6f), 0.2f, 3.8f, false, 8); } k.Cyl(dark, P(tc.x, 53.8f, tc.y), 1.7f, 3.8f, 8); k.Cyl(copper, P(tc.x, 57.6f, tc.y), 3.5f, 0.5f, 8); k.Cyl(copper, P(tc.x, 58.1f, tc.y), 3.1f, 2.6f, 8, false, 0.5f, 1.2f); k.Cyl(copper, P(tc.x, 60.7f, tc.y), 1.2f, 11, 8, true, 0.5f, 0.08f); k.Dome(gold, P(tc.x, 71.6f, tc.y), 0.55f, 0.6f, 12, 4); k.Dome(gold, P(tc.x, 71.6f, tc.y), 0.55f, -0.55f, 12, 4); k.Tube(gold, P(tc.x, 72, tc.y), P(tc.x, 74.4f, tc.y), 0.06f, 6); k.Box(gold, P(tc.x, 73.8f, tc.y), new Vector3(1.1f, 0.1f, 0.1f), 0, 0.5f, true, true);
            // The door under its carved hood.
            float dz = tc.y - 5.5f; Town.EuroArches(k, trim, P(tc.x - 3, 0, dz - 0.5f), P(tc.x + 3, 0, dz - 0.5f), 7, 1, 0.52f, 3.8f, 1, 0.5f, Look.Wood("#4A2F20"), gold); foreach (int e in new[] { -1, 1 }) Town.EuroColumn(k, trim, P(tc.x + e * 2.5f, 0, dz - 0.9f), 0.32f, 6.6f); Town.EuroPediment(k, trim, copper, P(tc.x - 3.3f, 7, dz - 1.1f), P(tc.x + 3.3f, 7, dz - 1.1f), 1.7f, 1.2f); for (int s = 0; s < 3; s++) k.Block(granite, P(tc.x, 0, dz - 1.4f - s * 0.4f), new Vector3(6.6f + s * 0.8f, 0.36f - s * 0.12f, 1.8f)); k.Box(dark, P(tc.x, 2.6f, dz - 0.08f), new Vector3(0.05f, 5, 0.1f));
            Solid(body.xMin, body.yMin, body.xMax, body.yMax); Solid(tc.x - 5.5f, tc.y - 5.5f, tc.x + 5.5f, tc.y + 5.5f);
            Jet.Letters(L.Root, P(tc.x, 10, tc.y - 5.6f), 180, "STORKYRKAN", "#2B2723", 7, 0.7f);
        }

        static void RiddaroChurch()
        {
            var r = Riddaro;
            var k = K(r.center.x, r.center.y); var up = Vector3.up; var trim = EuroTex.Stone("#CDBFA6");
            var body = Rect.MinMaxRect(-400, -80, -330, -20);
            k.Block(brick, P(body.center.x, -0.5f, body.center.y), new Vector3(body.width, 15.5f, body.height), 0, 0.5f); k.Block(granite, P(body.center.x, -0.5f, body.center.y), new Vector3(body.width + 0.4f, 1.6f, body.height + 0.4f), 0, 0.5f); Ledges(k, trim, body, 14.2f, 0.8f, 0.6f);
            k.Gable(copper, brick, P(body.center.x, 15, body.center.y), body.width, body.height, 9, 0, 0.5f, 0.5f);
            int side = 0; foreach (var (a, b) in Around(body)) { int n = side++ % 2 == 0 ? 8 : 6; Lancets(k, trim, a, b, 3.4f, 9, n, 0.4f, 2); for (int i = 0; i <= n; i++) { var c = Vector3.Lerp(a, b, i / (float)n); k.Block(brick, c, new Vector3(1.5f, 6.5f, 1.5f), 0, 0.5f); k.Block(brick, c + up * 6.5f, new Vector3(1.1f, 6, 1.1f), 0, 0.5f); k.Cyl(trim, c + up * 12.5f, 0.95f, 1.1f, 4, true, 0.5f, 0.05f); } }
            foreach (int e in new[] { 0, 1 }) Lancets(k, trim, P(e == 0 ? body.xMin : body.xMax, e == 0 ? body.center.y + 5 : body.center.y - 5), P(e == 0 ? body.xMin : body.xMax, e == 0 ? body.center.y - 5 : body.center.y + 5), 16, 4.6f, 3, 0.55f, 2);
            // The tower and the iron lattice spire.
            var t = new Vector2(-322, -50); var tr = Rect.MinMaxRect(t.x - 6, t.y - 6, t.x + 6, t.y + 6);
            k.Block(brick, P(t.x, -0.5f, t.y), new Vector3(12, 34, 12), 0, 0.5f); foreach (float y in new[] { 12f, 23f, 32.6f }) Ledges(k, trim, tr, y, 0.8f, 0.6f); foreach (var (a, b) in Around(tr)) { Lancets(k, trim, a, b, 24.6f, 6.4f, 2, 0.4f, 2); Lancets(k, trim, a, b, 14, 6.6f, 2, 0.34f, 2); }
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { k.Block(brick, P(t.x + e * 6, 0, t.y + f * 6), new Vector3(2, 34, 2), 0, 0.5f); k.Cyl(dark, P(t.x + e * 6, 34, t.y + f * 6), 1.1f, 6.5f, 8, true, 0.5f, 0.04f); }
            Vector3 S(int i, float y) { float g = i * Mathf.PI / 4, w = 5.6f * (78 - y) / 44.5f + 0.12f; return P(t.x + Mathf.Cos(g) * w, y, t.y + Mathf.Sin(g) * w); }
            for (int s = 0; s < 8; s++)
            {
                k.Tube(dark, S(s, 33.5f), S(s, 78), 0.24f, 5, false, 0.08f);
                for (float y = 33.5f; y < 74; y += 4.05f) { k.Tube(dark, S(s, y), S(s + 1, y), 0.12f, 4, false); k.Tube(dark, S(s, y), S(s + 1, y + 4.05f), 0.07f, 3, false); k.Tube(dark, S(s + 1, y), S(s, y + 4.05f), 0.07f, 3, false); if (y < 60) k.Dome(dark, S(s, y + 4.05f), 0.32f, 0.6f, 5, 2); }
            }
            k.Tube(gold, P(t.x, 77.6f, t.y), P(t.x, 82, t.y), 0.1f, 6); k.Dome(gold, P(t.x, 79, t.y), 0.5f, 0.6f, 10, 3);
            Solid(body.xMin, body.yMin, body.xMax, body.yMax); Solid(t.x - 6, t.y - 6, t.x + 6, t.y + 6);
            // Two old palaces beside it.
            Town.EuroAlone(L, Rect.MinMaxRect(-412, 0, -360, 32), 0.03f, "palace", 4, 21, 15, 1, 2, null, 0.6f, false); Town.EuroAlone(L, Rect.MinMaxRect(-412, -114, -360, -92), 0.03f, "palace", 3, 33, 15, 3, 2, null, 0.6f, false);
            for (int i = 0; i < 6; i++) { Linden(null, P(-350 + i * 8, 24 - i % 2 * 5)); Bench(null, P(-346 + i * 8, 14), 0); } Lamp(null, P(-334, -86), false); Lamp(null, P(-334, 6), false); Lamp(null, P(-408, -86), false);
        }

        // ---------- Stadshuset ----------

        static void Stadshuset()
        {
            var r = Rect.MinMaxRect(-790, 72, -640, 140);
            var k = K(r.center.x, r.center.y); var up = Vector3.up; var trim = EuroTex.Stone("#BDB2A0"); var dk = EuroTex.Brick("#84402E");
            const float H = 26;
            k.Block(brick, P(r.center.x, -0.5f, r.center.y), new Vector3(r.width, H + 0.5f, r.height), 0, 0.5f); k.Block(granite, P(r.center.x, -0.5f, r.center.y), new Vector3(r.width + 0.5f, 2.3f, r.height + 0.5f), 0, 0.5f);
            // Rows of windows: small and barred, tall and pointed, a row of little ones under the eaves, brick bands between.
            int side = 0; foreach (var (a, b) in Around(r))
            {
                bool wide = side++ % 2 == 0; int n = wide ? 25 : 11; var o = Vector3.Cross(up, (b - a).normalized); var turn = Quaternion.LookRotation(-o); Lancets(k, trim, a, b, 10.2f, 7.6f, n, 0.36f, 2); Lancets(k, trim, a, b, 20.4f, 3, n, 0.3f, 1);
                for (int i = 0; i < n; i++) { var c = Vector3.Lerp(a, b, (i + 0.5f) / n) + up * 5; k.Box(trim, c, new Vector3(1.7f, 2.7f, 0.3f), turn, Vector2.one * 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#2D3846"), 0.85f), c, new Vector3(1.3f, 2.3f, 0.36f), turn, Vector2.one * 0.5f); for (int j = -1; j <= 1; j++) k.Box(dark, c + o * 0.2f + (b - a).normalized * j * 0.36f, new Vector3(0.05f, 2.3f, 0.05f), turn, Vector2.one * 0.5f); }
                for (int i = 0; i <= n; i++) { var c = Vector3.Lerp(a, b, i / (float)n); k.Box(dk, c + up * 16.8f, new Vector3(0.7f, 14.6f, 0.5f), turn, Vector2.one * 0.5f); } foreach (float y in new[] { 8.6f, 19.2f }) Town.EuroLedge(k, trim, a + up * y, b + up * y, 0.5f, 0.35f);
                Town.EuroLedge(k, dk, a + up * 24.6f, b + up * 24.6f, 1.4f, 0.8f); for (int i = 0; i < n * 2; i++) { var c = Vector3.Lerp(a, b, (i + 0.5f) / n / 2) + up * 26.6f; k.Box(brick, c - o * 0.2f, new Vector3((b - a).magnitude / n / 4, 1.3f, 0.5f), turn, Vector2.one * 0.5f, true); }
            }
            k.Hip(copper, P(r.center.x, H, r.center.y), r.width - 1.5f, r.height - 1.5f, 6, 0, 0, 0.5f);
            for (int i = 0; i < 6; i++) { float x = r.xMin + 16 + i * 19; k.Cyl(copper, P(x, H + 5.6f, r.center.y), 1.4f, 2.2f, 8); k.Cyl(copper, P(x, H + 7.8f, r.center.y), 1.7f, 2.4f, 8, true, 0.5f, 0.08f); k.Dome(gold, P(x, H + 10.1f, r.center.y), 0.24f, 0.45f, 8, 3); }
            // The arcade facing the water on the south, with a terrace on top.
            Town.EuroArches(k, brick, P(r.xMin, 0, r.yMin - 4.5f), P(r.xMax - 20, 0, r.yMin - 4.5f), 8, 20, 0.74f, 4, 1, 1.1f, null, trim, true); k.Box(brick, P(r.center.x - 10, 7.8f, r.yMin - 2.2f), new Vector3(r.width - 20, 0.6f, 4.4f), 0, 0.5f, true, true); Town.EuroLedge(k, trim, P(r.xMin, 7.8f, r.yMin - 4.5f), P(r.xMax - 20, 7.8f, r.yMin - 4.5f), 0.5f, 0.35f); Town.EuroBalusters(k, trim, P(r.xMin, 8.3f, r.yMin - 4.3f), P(r.xMax - 20, 8.3f, r.yMin - 4.3f), 1);
            for (int i = 0; i <= 20; i++) Town.EuroColumn(k, granite, P(Mathf.Lerp(r.xMin, r.xMax - 20, i / 20f), 0, r.yMin - 4.8f), 0.4f, 4, false, 10);
            // The tower: brick to 80 m, tapering, slit windows, an open belfry, a green lantern and three gold crowns.
            var t = new Vector2(r.xMax - 10, r.yMin + 10); var tr = Rect.MinMaxRect(t.x - 9, t.y - 9, t.x + 9, t.y + 9);
            k.Block(brick, P(t.x, -0.5f, t.y), new Vector3(18, 66.5f, 18), 0, 0.5f); k.Block(granite, P(t.x, -0.5f, t.y), new Vector3(18.8f, 3, 18.8f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Block(dk, P(t.x + e * 8.6f, 0, t.y + f * 8.6f), new Vector3(1.9f, 80, 1.9f), 0, 0.5f);
            foreach (var (a, b) in Around(tr)) { for (int f = 0; f < 5; f++) Lancets(k, trim, Vector3.Lerp(a, b, 0.2f), Vector3.Lerp(a, b, 0.8f), 14 + f * 9.6f, 5, 3, 0.22f, 1); Town.EuroLedge(k, trim, a + up * 65, b + up * 65, 1.1f, 0.7f); Town.EuroArches(k, brick, a + up * 66, b + up * 66, 13.6f, 4, 0.56f, 8.4f, 1, 1.4f, null, trim, true); Town.EuroLedge(k, trim, a + up * 79.4f, b + up * 79.4f, 1.4f, 1.1f); }
            k.Box(brick, P(t.x, 66.2f, t.y), new Vector3(17, 0.5f, 17)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { k.Cyl(copper, P(t.x + e * 7.6f, 80.8f, t.y + f * 7.6f), 1.1f, 2.6f, 8); k.Cyl(copper, P(t.x + e * 7.6f, 83.4f, t.y + f * 7.6f), 1.4f, 2.6f, 8, true, 0.5f, 0.05f); }
            k.Cyl(copper, P(t.x, 80.6f, t.y), 7.6f, 1.8f, 8, true, 0.5f, 6.6f); for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4 + 0.39f; Town.EuroColumn(k, copper, P(t.x + Mathf.Cos(g) * 5.4f, 82.4f, t.y + Mathf.Sin(g) * 5.4f), 0.5f, 7, false, 10); } k.Cyl(dark, P(t.x, 82.4f, t.y), 3, 7, 8); k.Cyl(copper, P(t.x, 89.4f, t.y), 6.8f, 0.7f, 8); k.Cyl(copper, P(t.x, 90.1f, t.y), 6.2f, 4.4f, 8, false, 0.5f, 2.4f); k.Cyl(copper, P(t.x, 94.5f, t.y), 2.4f, 2.4f, 8, false, 0.5f, 1.2f);
            k.Tube(gold, P(t.x, 96, t.y), P(t.x, 103, t.y), 0.3f, 8, true, 0.12f); for (int i = 0; i < 3; i++) { var c = P(t.x + (i - 1) * 1.9f, i == 1 ? 102.4f : 100, t.y); k.Ring(gold, c, 0.7f, 0.4f, 12); for (int j = 0; j < 6; j++) { float g = j * Mathf.PI / 3; k.Tube(gold, c + new Vector3(Mathf.Cos(g) * 0.8f, 0, Mathf.Sin(g) * 0.8f), c + new Vector3(Mathf.Cos(g) * 1.0f, 1.1f, Mathf.Sin(g) * 1.0f), 0.13f, 5, true, 0.03f); } if (i != 1) k.Tube(gold, P(t.x, 100, t.y), c, 0.08f, 5); }
            // The gate on the north and the steps to the water with their statues.
            Town.EuroArches(k, trim, P(r.center.x + 5, 0, r.yMax + 0.6f), P(r.center.x - 5, 0, r.yMax + 0.6f), 9.4f, 1, 0.5f, 5, 1, 0.6f, Look.Wood("#4A2F20"), granite);
            Solid(r.xMin, r.yMin - 4.5f, r.xMax, r.yMax); Solid(t.x - 9, t.y - 9, t.x + 9, t.y + 9);
            Jet.Letters(L.Root, P(r.center.x, 18.6f, r.yMax + 0.5f), 0, "STADSHUSET", "#E9C46A", 22, 2f);
            K(-700, 64).Ground(lawn, L.R(-800, 60, -600, 68), 0.01f, 0.1f);
            for (float x = -790; x < -610; x += 14) { Linden(null, P(x, 61.8f)); Town.EuroTree(L, P(x + 7, 62), Town.EuroPlant.Flowers, 1); } foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { var at = P(-715 + e * (14 + i * 26), 64.5f); k.Block(granite, at, new Vector3(1, 1.6f, 1)); Town.EuroStatue(k, Shapes.Mat(Shapes.Hex("#4C6B4E"), 0.6f), at + up * 1.6f, 2.4f, 180, i * 2 + e + 1); }
        }

        // ---------- Norrmalm sights ----------

        static void Centralen()
        {
            var r = Rect.MinMaxRect(10, 262, 190, 340);
            var k = K(r.center.x, r.center.y); var up = Vector3.up;
            var wall = EuroTex.Stone("#C9B28E"); var trim = EuroTex.Stone("#E3D6BC"); var pane = Shapes.Mat(Shapes.Hex("#2D3846"), 0.88f);
            k.Block(wall, P(r.center.x, -0.5f, r.center.y), new Vector3(r.width, 18.5f, r.height), 0, 0.5f); k.Block(granite, P(r.center.x, -0.5f, r.center.y), new Vector3(r.width + 0.5f, 1.9f, r.height + 0.5f), 0, 0.5f); Ledges(k, trim, r, 16.8f, 1.2f, 0.8f); Ledges(k, trim, r, 6, 0.4f, 0.3f);
            int side = 0; foreach (var (a, b) in Around(r)) { int n = side++ % 2 == 0 ? 18 : 8; Lancets(k, trim, a, b, 7, 7.4f, n, 0.5f, 1); var o = Vector3.Cross(up, (b - a).normalized); var turn = Quaternion.LookRotation(-o); for (int i = 0; i < n; i++) { var c = Vector3.Lerp(a, b, (i + 0.5f) / n) + up * 3.4f; k.Box(trim, c, new Vector3(4.2f, 3.8f, 0.3f), turn, Vector2.one * 0.5f, true, true); k.Box(pane, c, new Vector3(3.6f, 3.3f, 0.36f), turn, Vector2.one * 0.5f); for (int j = -1; j <= 1; j++) k.Box(trim, c + (b - a).normalized * j * 0.9f, new Vector3(0.1f, 3.3f, 0.42f), turn, Vector2.one * 0.5f); } for (int i = 0; i <= n; i++) k.Box(trim, Vector3.Lerp(a, b, i / (float)n) + up * 9, new Vector3(1.1f, 15.6f, 0.5f), turn, Vector2.one * 0.5f); }
            // A long glass vault over the hall, tin round it.
            k.Hip(tin, P(r.center.x, 18, r.center.y), r.width, r.height, 5, 0, 0.4f, 0.5f); for (int s = 0; s < 10; s++) { float g0 = s * Mathf.PI / 10, g1 = g0 + Mathf.PI / 10; Vector3 V3(float g, float x) => P(x, 21 + Mathf.Sin(g) * 9, r.center.y + Mathf.Cos(g) * 15); k.Quad(glass, V3(g1, 40), V3(g0, 40), V3(g0, 160), V3(g1, 160), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(glass, V3(g0, 40), V3(g1, 40), V3(g1, 160), V3(g0, 160), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Tube(steel, V3(g0, 40), V3(g0, 160), 0.12f, 4, false); for (float x = 40; x <= 160; x += 8) k.Tube(steel, V3(g0, x), V3(g1, x), 0.16f, 4, false); foreach (float x in new[] { 40f, 160f }) k.Tri(pane, x < 100 ? V3(g0, x) : V3(g1, x), x < 100 ? V3(g1, x) : V3(g0, x), P(x, 21, r.center.y), Vector2.zero, Vector2.up, Vector2.right); }
            // The middle: a great arch of glass, a gable, the clock, a canopy on iron brackets.
            float z = r.yMin; Vector3 F(float x, float y, float o) => P(r.center.x + x, y, z - o); k.Block(wall, P(r.center.x, 0, z), new Vector3(26, 21, 3), 0, 0.5f); Town.EuroArches(k, trim, F(-10, 5.4f, 1.8f), F(10, 5.4f, 1.8f), 14, 1, 0.8f, 5, 1, 0.3f, pane, trim); for (int i = -3; i <= 3; i++) k.Box(trim, F(i * 2.1f, 9.4f, 1.72f), new Vector3(0.18f, 8 + (3 - Mathf.Abs(i)) * 1.2f, 0.16f)); foreach (float y in new[] { 8f, 10.8f }) k.Box(trim, F(0, y, 1.72f), new Vector3(16, 0.18f, 0.16f));
            Town.EuroPediment(k, trim, copper, F(-13.4f, 21, 1.6f), F(13.4f, 21, 1.6f), 5, 3); k.Tube(trim, F(0, 23, 1.6f), F(0, 23, 2.1f), 1.8f, 24); k.Tube(white, F(0, 23, 1.6f), F(0, 23, 2.16f), 1.55f, 24); k.Box(dark, F(0, 23.5f, 2.2f), new Vector3(0.12f, 1.1f, 0.05f)); k.Box(dark, F(0.35f, 23, 2.2f), new Vector3(0.75f, 0.12f, 0.05f)); foreach (int e in new[] { -1, 1 }) { k.Block(trim, F(e * 12.4f, 21, 1.2f), new Vector3(1.6f, 1.6f, 1.6f)); Town.EuroStatue(k, trim, F(e * 12.4f, 22.6f, 1.2f), 3, 180, e + 1); }
            k.Box(tin, F(0, 5.3f, 4.6f), new Vector3(60, 0.24f, 7.6f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#1E3A5F"), 0.4f), F(0, 5.4f, 8.4f), new Vector3(60, 0.7f, 0.14f), 0, 0.5f, true, true); for (int i = 0; i < 11; i++) { float x = -28 + i * 5.6f; k.Tube(dark, F(x, 7.8f, 0.4f), F(x, 5.4f, 7.8f), 0.05f, 5); k.Tube(dark, F(x, 3.8f, 0.3f), F(x, 5.2f, 2.6f), 0.06f, 5); }
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            // Six pairs of oak and glass doors under the canopy, clocks and timetables between them.
            var oak = Look.Wood("#5A3820"); var brass = Shapes.Mat(Shapes.Hex("#C9A24A"), 0.8f); k.Block(granite, F(0, 0, 2), new Vector3(25, 0.14f, 1.4f), 0, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float x = -10 + i * 4; k.Box(trim, F(x, 2.1f, 1.56f), new Vector3(3.1f, 4.2f, 0.14f), 0, 0.5f); k.Box(pane, F(x, 3.55f, 1.62f), new Vector3(2.6f, 0.7f, 0.1f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) { k.Box(oak, F(x + e * 0.67f, 1.6f, 1.64f), new Vector3(1.28f, 2.9f, 0.1f), 0, 0.5f); k.Box(pane, F(x + e * 0.67f, 1.95f, 1.68f), new Vector3(0.92f, 1.7f, 0.08f), 0, 0.5f); k.Box(brass, F(x + e * 0.67f, 0.42f, 1.7f), new Vector3(1.1f, 0.4f, 0.03f)); k.Tube(brass, F(x + e * 0.13f, 1.1f, 1.8f), F(x + e * 0.13f, 1.75f, 1.8f), 0.025f, 6); }
                if (i < 5) { k.Box(dark, F(x + 2, 2, 1.58f), new Vector3(0.66f, 1.2f, 0.1f)); k.Box(white, F(x + 2, 2, 1.64f), new Vector3(0.54f, 1.08f, 0.04f)); for (int q = 0; q < 6; q++) k.Box(q == 0 ? Shapes.Mat(Shapes.Hex("#1E3A5F"), 0.4f) : dark, F(x + 2, 2.4f - q * 0.15f, 1.67f), new Vector3(0.44f, q == 0 ? 0.1f : 0.025f, 0.01f)); }
            }
            Jet.Letters(L.Root, P(r.center.x, 5.4f, r.yMin - 8.5f), 180, "NORRHAMN CENTRAL", "#F2F0EA", 12, 0.55f);
            K(r.center.x, 256).Ground(slabs, L.R(r.xMin - 10, 254, r.xMax + 10, r.yMin), 0.02f, 0.5f);
            for (int i = 0; i < 6; i++) { Lamp(null, P(16 + i * 34, 255), false); if (i < 5) Bench(null, P(30 + i * 34, 259.4f), 180); }
        }

        static void Kungsparken()
        {
            var r = Rect.MinMaxRect(205, 160, 295, 445);
            var k = K(250, 300); var up = Vector3.up; var bronze = Shapes.Mat(Shapes.Hex("#4C6B4E"), 0.6f);
            k.Ground(lawn, L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.015f, 0.1f);
            k.Ground((Surf.Get("gravel", "#CDBFA6") ?? concrete), L.R(240, r.yMin, 260, r.yMax), 0.02f, 0.5f); foreach (float x in new[] { 239.9f, 260.1f }) k.Box(granite, P(x, 0.06f, r.center.y), new Vector3(0.2f, 0.12f, r.height), 0, 0.5f);
            // Cherry trees in blossom, in two rows, petals on the ground under them.
            var pink = Shapes.Mat(Shapes.Hex("#F2B8C6"), 0.08f); var pale = Shapes.Mat(Shapes.Hex("#F8D3DC"), 0.08f); int n = 0;
            for (float z = r.yMin + 8; z < r.yMax - 4; z += 10)
                foreach (var x in new[] { 232f, 268f })
                {
                    int s = n++ * 7; void Tree(Kit kk, Vector3 p, int clumps, int sides) { kk.Tube(bark, p, p + up * 1.9f, 0.2f, sides, false, 0.15f); for (int i = 0; i < 5; i++) { float a = i * 1.257f + s; kk.Tube(bark, p + up * 1.8f, p + new Vector3(Mathf.Cos(a) * 1.7f, 3.6f, Mathf.Sin(a) * 1.7f), 0.1f, 5, false, 0.04f); } for (int i = 0; i < clumps; i++) { float a = i * 2.4f + s, d = 2.5f * Mathf.Sqrt((i + 0.5f) / clumps), y = 4.5f - d * d * 0.18f + i * 5 % 3 * 0.25f, w = clumps > 20 ? 0.62f : 1.35f; var c = p + new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d); var m = i % 2 == 0 ? pink : pale; kk.Dome(m, c, w, w * 0.7f, sides, 2); kk.Dome(m, c, w, -w * 0.5f, sides, 1); } }
                    Town.EuroSwap(L, P(x, z), 3, 6, (kk, p) => Tree(kk, p, 9, 7), (kk, p) => { Tree(kk, p, 60, 7); for (int i = 0; i < 40; i++) { float a = i * 2.4f, d = 3.2f * Mathf.Sqrt(i / 40f); kk.Box(i % 2 == 0 ? pink : pale, p + new Vector3(Mathf.Cos(a) * d, 0.03f, Mathf.Sin(a) * d), new Vector3(0.09f, 0.01f, 0.06f), i * 40, 0.5f, true); } });
                }
            foreach (var z in new[] { 230f, 380f }) { Town.EuroFountain(k, granite, stone, water, P(250, z), 7, 0); Solid(243, z - 7, 257, z + 7); }
            for (int t = 0; t < 8; t++) Cafe(k, P(212 + (t % 2) * 6, 300 + t * 5));
            for (float z = r.yMin + 12; z < r.yMax; z += 24) { Bench(k, P(242, z), 90); Bench(k, P(258, z), 270); Lamp(null, P(241, z + 8), false); Lamp(null, P(259, z + 8), false); }
            // The king on his plinth, four lions at his feet.
            for (int s = 0; s < 3; s++) k.Block(granite, P(250, s * 0.2f, 300), new Vector3(5 - s * 0.8f, 0.2f, 5 - s * 0.8f)); k.Block(granite, P(250, 0.6f, 300), new Vector3(2, 3, 2), 0, 0.5f); k.Box(granite, P(250, 3.7f, 300), new Vector3(2.4f, 0.3f, 2.4f), 0, 0.5f, true, true); Town.EuroStatue(k, bronze, P(250, 3.85f, 300), 3.4f, 180, 2);
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90 + 45, 0); var c = P(250, 0.6f, 300) + q * new Vector3(0, 0, 1.9f); k.Tube(bronze, c + q * new Vector3(0, 0.32f, -0.5f), c + q * new Vector3(0, 0.42f, 0.4f), 0.24f, 8, true, 0.28f); k.Dome(bronze, c + q * new Vector3(0, 0.5f, 0.55f), 0.3f, 0.32f, 9, 3); k.Tube(bronze, c + q * new Vector3(0, 0.62f, 0.7f), c + q * new Vector3(0, 0.55f, 0.95f), 0.15f, 7, true, 0.1f); foreach (int e in new[] { -1, 1 }) k.Tube(bronze, c + q * new Vector3(e * 0.18f, 0.1f, 0.2f), c + q * new Vector3(e * 0.18f, 0.08f, 0.9f), 0.09f, 6); }
            Solid(248.8f, 298.8f, 251.2f, 301.2f);
            for (int i = 0; i < 24; i++) Town.EuroTree(L, P(i % 2 == 0 ? 236.5f : 263.5f, 172 + i / 2 * 22), Town.EuroPlant.Flowers, 0.9f);
            // An iron arch over the way in from the north; the hot dog stand has the south end.
            foreach (int e in new[] { -1, 1 }) { k.Block(granite, P(250 + e * 5.6f, 0, r.yMax), new Vector3(0.9f, 2.3f, 0.9f)); k.Dome(granite, P(250 + e * 5.6f, 2.3f, r.yMax), 0.4f, 0.5f, 10, 3); Solid(250 + e * 5.6f - 0.5f, r.yMax - 0.5f, 250 + e * 5.6f + 0.5f, r.yMax + 0.5f); } for (int i = 0; i < 12; i++) { Vector3 V3(float t, float u) => P(250 - Mathf.Cos(t) * 5.6f, 2.1f + Mathf.Sin(t) * (1.7f + u), r.yMax); float a = i * Mathf.PI / 12, b = a + Mathf.PI / 12; k.Tube(dark, V3(a, 0), V3(b, 0), 0.05f, 5, false); k.Tube(dark, V3(a, 0.6f), V3(b, 0.6f), 0.05f, 5, false); k.Tube(dark, V3(a, 0), V3(b, 0.6f), 0.025f, 4, false); }
            Jet.Letters(L.Root, P(250, 3.45f, r.yMax + 0.2f), 0, "KUNGSPARKEN", "#E9C46A", 6, 0.5f);
        }

        static void Torget()
        {
            var r = Rect.MinMaxRect(-195, 355, -105, 445);
            var k = K(r.center.x, r.center.y); var up = Vector3.up;
            k.Ground(EuroTex.Cobble("#8A847C"), L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.015f, 0.5f);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) Stall(k, P(-185 + i * 22, 370 + j * 14), 0);
            for (int i = 0; i < 4; i++) { Lamp(null, P(-174 + i * 22, 361), false); Bench(null, P(-174 + i * 22, 406), 180); }
            // Konserthuset: the blue concert hall with its row of slim columns.
            var h = Rect.MinMaxRect(-195, 420, -105, 445);
            var blue = EuroTex.Stucco("#3E6FA8"); var pale = EuroTex.Stone("#E9E4DA"); var pane = Shapes.Mat(Shapes.Hex("#26323E"), 0.88f);
            k.Block(blue, P(h.center.x, -0.5f, h.center.y), new Vector3(h.width, 20.5f, h.height), 0, 0.5f); foreach (float y in new[] { 0.6f, 18.8f }) Ledges(k, pale, h, y, y > 5 ? 1.2f : 0.3f, y > 5 ? 0.8f : 0.2f); k.Box(tin, P(h.center.x, 20.3f, h.center.y), new Vector3(h.width - 2, 0.6f, h.height - 2), 0, 0.5f);
            for (int i = 0; i < 10; i++) Town.EuroColumn(k, pale, P(h.xMin + 9 + i * 8, 0.75f, h.yMin - 3), 0.72f, 14, true, 16); k.Box(pale, P(h.center.x, 15.5f, h.yMin - 2.4f), new Vector3(h.width - 6, 1.5f, 5), 0, 0.5f, true, true); Town.EuroLedge(k, pale, P(h.xMin + 3, 16.1f, h.yMin - 4.8f), P(h.xMax - 3, 16.1f, h.yMin - 4.8f), 0.6f, 0.5f);
            for (int s = 0; s < 5; s++) k.Block(granite, P(h.center.x, 0, h.yMin - 2.6f - s * 0.35f), new Vector3(h.width - 4 + s * 0.4f, 0.75f - s * 0.15f, 5), 0, 0.5f);
            for (int i = 0; i < 9; i++) { float x = h.xMin + 13 + i * 8; k.Box(pale, P(x, 3.4f, h.yMin - 0.1f), new Vector3(3.4f, 5.4f, 0.4f), 0, 0.5f); k.Box(pane, P(x, 3.3f, h.yMin - 0.14f), new Vector3(2.8f, 5, 0.42f)); foreach (float q in new[] { -0.7f, 0, 0.7f }) k.Box(gold, P(x + q, 3.3f, h.yMin - 0.38f), new Vector3(0.07f, 5, 0.05f)); k.Box(pale, P(x, 10.4f, h.yMin - 0.1f), new Vector3(2.4f, 5.4f, 0.36f), 0, 0.5f); k.Box(pane, P(x, 10.4f, h.yMin - 0.14f), new Vector3(1.9f, 4.9f, 0.4f)); for (int q = 0; q < 3; q++) k.Box(pale, P(x, 9 + q * 1.3f, h.yMin - 0.36f), new Vector3(1.9f, 0.08f, 0.05f)); }
            foreach (var (a, b) in new[] { (P(h.xMax, h.yMin), P(h.xMax, h.yMax)), (P(h.xMax, h.yMax), P(h.xMin, h.yMax)), (P(h.xMin, h.yMax), P(h.xMin, h.yMin)) }) Lancets(k, pale, a, b, 6, 8, Mathf.RoundToInt((b - a).magnitude / 8), 0.3f, 1);
            // The bronze singers and their fountain by the steps.
            var bronze = Shapes.Mat(Shapes.Hex("#4C6B4E"), 0.6f); var c0 = P(-112, 412); Town.EuroFountain(k, granite, granite, water, c0, 3.4f, 0); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Town.EuroStatue(k, bronze, c0 + new Vector3(Mathf.Cos(a) * 2.3f, 0.6f, Mathf.Sin(a) * 2.3f), 2, 90 - a * Mathf.Rad2Deg, i); } Solid(-115.4f, 408.6f, -108.6f, 415.4f);
            Solid(h.xMin, h.yMin - 5, h.xMax, h.yMax);
            Jet.Letters(L.Root, P(h.center.x, 15.5f, h.yMin - 5.0f), 180, "KONSERTHUSET", "#1E3A5F", 22, 1.0f);
        }

        static void Glastorget()
        {
            var r = Rect.MinMaxRect(105, 455, 195, 545);
            var k = K(r.center.x, r.center.y); var up = Vector3.up;
            // A black and white triangle pattern plaza and the glass obelisk.
            var blackM = EuroTex.Slabs("#3A3A3E"); var whiteM = EuroTex.Slabs("#E9E7E2");
            for (float x = r.xMin; x < r.xMax; x += 5)
                for (float z = r.yMin; z < r.yMax; z += 5)
                {
                    bool flip = ((int)((x - r.xMin) / 5) + (int)((z - r.yMin) / 5)) % 2 == 0;
                    var a = P(x, 0.02f, z); var b = P(x, 0.02f, z + 5); var c = P(x + 5, 0.02f, z + 5); var d = P(x + 5, 0.02f, z);
                    Vector2 T(Vector3 p) => new Vector2(p.x - L.Origin.x, p.z - L.Origin.y) / 2;
                    k.Tri(flip ? blackM : whiteM, a, b, c, T(a), T(b), T(c));
                    k.Tri(flip ? whiteM : blackM, a, c, d, T(a), T(c), T(d));
                }
            var o = P(r.center.x, r.center.y); var pane = Shapes.Mat(Shapes.Hex("#BFD8E6"), 0.95f); var lit = Shapes.Glow(Shapes.Hex("#CFEFFF"));
            // Stacked glass prisms with steel between, light inside.
            for (int i = 0; i < 24; i++) { float y = 0.6f + i * 1.42f, w = 2.5f - i * 0.045f; for (int s = 0; s < 8; s++) { float g0 = s * Mathf.PI / 4 + i * 0.05f, g1 = g0 + Mathf.PI / 8, g2 = g0 + Mathf.PI / 4; Vector3 A(float g, float q, float yy) => o + new Vector3(Mathf.Cos(g) * w * q, yy, Mathf.Sin(g) * w * q); k.Quad(pane, A(g1, 0.8f, y), A(g1, 0.8f, y + 1.34f), A(g0, 1, y + 1.34f), A(g0, 1, y), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(s % 2 == 0 ? glass : pane, A(g2, 1, y), A(g2, 1, y + 1.34f), A(g1, 0.8f, y + 1.34f), A(g1, 0.8f, y), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } k.Cyl(steel, o + up * (y + 1.34f), w * 0.9f, 0.08f, 8); k.Cyl(lit, o + up * y, w * 0.4f, 1.34f, 8, false); }
            Town.EuroFountain(k, granite, granite, water, o, 9, 0); for (int j = 0; j < 20; j++) { float a = j * Mathf.PI / 10; Vector3 J(float t) => o + new Vector3(Mathf.Cos(a) * (8 - t * 3.6f), 0.6f + 6 * t * (1 - t), Mathf.Sin(a) * (8 - t * 3.6f)); for (int q = 0; q < 6; q++) k.Tube(Shapes.Mat(Shapes.Hex("#E6F1F4"), 0.8f), J(q / 6f), J((q + 1) / 6f), 0.05f, 4, false); }
            Solid(r.center.x - 9, r.center.y - 9, r.center.x + 9, r.center.y + 9);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Bench(null, o + new Vector3(Mathf.Cos(a) * 15, 0, Mathf.Sin(a) * 15), 90 - a * Mathf.Rad2Deg); Lamp(null, o + new Vector3(Mathf.Cos(a + 0.39f) * 27, 0, Mathf.Sin(a + 0.39f) * 27), false); }
            Jet.Letters(L.Root, P(r.center.x, 3.2f, r.yMin - 0.3f), 180, "GLASTORGET", "#2A2A2E", 9, 0.8f);
        }

        // ---------- The islands ----------

        static void SkeppsIsland()
        {
            var up = Vector3.up;
            Town.EuroAlone(L, Rect.MinMaxRect(320, -20, 380, 20), 0.03f, "stone town", 3, 40, 15, 2, 2, "rooftile|#8E4A36", 0.6f, false); Town.EuroAlone(L, Rect.MinMaxRect(325, -120, 375, -80), 0.03f, "stone town", 3, 43, 15, 0, 2, "rooftile|#8E4A36", 0.6f, false);
            for (int i = 0; i < 9; i++) { Linden(null, P(312, -128 + i * 21)); Linden(null, P(390, -128 + i * 21)); if (i < 8) { Lamp(null, P(308, -118 + i * 21), false); Bench(null, P(309, -122 + i * 21), 90); } }
            // The white tall ship moored on the west quay (a hostel now).
            var hull = Shapes.Mat(Shapes.Hex("#F4F2EC"), 0.45f); var spar = Look.Wood("#A87A48"); var deckM = Look.Wood("#B08A5E"); var rope = Shapes.Mat(Shapes.Hex("#3A342C"), 0.1f); var sail = Shapes.Mat(Shapes.Hex("#EDE6D4"), 0.05f);
            var at = P(293.6f, Town.OceanY, -40); var k = K(293, -40); var q = Quaternion.identity;
            Town.EuroHull(k, at - up * 1.4f, q, Shapes.Mat(Shapes.Hex("#8E3A2A"), 0.3f), deckM, 55, 8.4f, 1.6f, 0.1f, 0.1f); Town.EuroHull(k, at + up * 0.2f, q, hull, deckM, 58, 9, 3.6f, 1.6f, 0.9f); Vector3 A(float x, float y, float z) => at + new Vector3(x, y, z);
            for (int i = 0; i < 13; i++) foreach (int e in new[] { -1, 1 }) { k.Tube(gold, A(e * 4.36f, 2.3f, -18 + i * 2.8f), A(e * 4.56f, 2.3f, -18 + i * 2.8f), 0.26f, 12); k.Tube(dark, A(e * 4.36f, 2.3f, -18 + i * 2.8f), A(e * 4.58f, 2.3f, -18 + i * 2.8f), 0.19f, 12); }
            foreach (var (z, w, len) in new[] { (-20f, 5f, 9f), (-6f, 3.4f, 6f), (13f, 3.4f, 5f) }) { k.Block(hull, A(0, 3.7f, z), new Vector3(w, 2.1f, len), 0, 0.5f); k.Box(spar, A(0, 5.9f, z), new Vector3(w + 0.4f, 0.16f, len + 0.4f), 0, 0.5f, true, true); for (float c = -len / 2 + 0.8f; c < len / 2; c += 1.4f) foreach (int e in new[] { -1, 1 }) k.Box(Shapes.Mat(Shapes.Hex("#2C3E4C"), 0.9f), A(e * w / 2, 5, z + c), new Vector3(0.06f, 0.8f, 0.8f), 0, 0.5f); }
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 20; i++) { float c = -24 + i * 2.35f; k.Tube(hull, A(e * 4.1f, 3.8f, c), A(e * 4.1f, 4.85f, c), 0.04f, 4, false); } k.Tube(spar, A(e * 4.1f, 4.9f, -24), A(e * 4.1f, 4.9f, 20.6f), 0.07f, 5); foreach (float c in new[] { -12f, 4f }) { Town.EuroHull(k, A(e * 3.4f, 6.2f, c), q, hull, deckM, 6, 1.7f, 0.8f, 0.2f, 0.1f); foreach (int f in new[] { -1, 1 }) { k.Tube(dark, A(e * 2.6f, 3.8f, c + f * 2), A(e * 2.8f, 8.4f, c + f * 2), 0.06f, 5); k.Tube(dark, A(e * 2.8f, 8.4f, c + f * 2), A(e * 3.8f, 8.2f, c + f * 2), 0.06f, 5); } } }
            k.Tube(spar, A(0, 5, 26), A(0, 9.2f, 41), 0.36f, 8, true, 0.12f); Town.EuroStatue(k, gold, A(0, 3.4f, 29.6f), 2, 0, 1);
            foreach (var (z, high) in new[] { (-16f, 34f), (0f, 40f), (15f, 37f) })
            {
                k.Tube(spar, A(0, 3.6f, z), A(0, 4 + high * 0.55f, z), 0.4f, 9, false, 0.3f); k.Tube(spar, A(0, 4 + high * 0.5f, z + 0.3f), A(0, 4 + high, z + 0.3f), 0.24f, 8, true, 0.07f); k.Cyl(spar, A(0, 4 + high * 0.5f, z), 1.4f, 0.14f, 10);
                for (int y = 0; y < 5; y++) { float yy = 4 + high * (0.3f + y * 0.145f), w = 10.5f - y * 1.7f; k.Tube(spar, A(-w, yy, z + 0.4f), A(0, yy, z + 0.4f), 0.06f, 6, true, 0.17f); k.Tube(spar, A(0, yy, z + 0.4f), A(w, yy, z + 0.4f), 0.17f, 6, true, 0.06f); for (int s = -4; s < 4; s++) k.Tube(sail, A(s * w * 0.23f, yy + 0.24f, z + 0.42f), A((s + 1) * w * 0.23f, yy + 0.24f, z + 0.42f), s % 2 == 0 ? 0.26f : 0.2f, 7, false, s % 2 == 0 ? 0.2f : 0.26f); foreach (int e in new[] { -1, 1 }) k.Tube(rope, A(e * w, yy, z + 0.4f), A(0, Mathf.Min(4 + high, yy + high * 0.13f), z + 0.3f), 0.02f, 3, false); }
                foreach (int e in new[] { -1, 1 }) { for (int s = 0; s < 5; s++) k.Tube(rope, A(e * 4.3f, 4.6f, z - 2.6f + s * 0.9f), A(e * 0.4f, 4 + high * 0.5f, z), 0.025f, 3, false); for (int s = 1; s < 12; s++) { float t = s / 13f; Vector3 R0(int i) => Vector3.Lerp(A(e * 4.3f, 4.6f, z - 2.6f + i * 0.9f), A(e * 0.4f, 4 + high * 0.5f, z), t); k.Tube(rope, R0(0), R0(4), 0.014f, 3, false); } }
                k.Tube(rope, A(0, 4 + high, z), z > 10 ? A(0, 9.2f, 41) : A(0, 5 + high * 0.6f, z + 15.5f), 0.025f, 3, false); k.Box(Shapes.Mat(Shapes.Hex("#2D5DA8"), 0.1f), A(0, 4 + high - 0.6f, z - 1.4f), new Vector3(0.02f, 0.6f, 2.2f));
            }
            // The gangway from the quay.
            k.Box(deckM, A(5.2f, 2.0f, 6), new Vector3(4.6f, 0.12f, 1.4f), Quaternion.Euler(0, 0, -28), Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(rope, A(3.4f, 4.2f, 6 + e * 0.7f), A(7.2f, 2.1f, 6 + e * 0.7f), 0.03f, 4);
            Jet.Letters(L.Root, at + new Vector3(4.62f, 3.1f, -14), 90, "VINDROS", "#1E3A5F", 9, 0.9f);
        }

        static void DjuroPark()
        {
            var r = Djuro; var up = Vector3.up;
            // Oaks and paths across the park.
            for (int t = 0; t < 110; t++)
            {
                float x = R(r.xMin + 6, r.xMax - 6), z = R(r.yMin + 6, r.yMax - 6);
                if ((x > 465 && x < 655 && z < 95) || (x > 655 && x < 690 && z > 60) || (x > 690 && x < 960 && z > -165 && z < 70) || (x > 1040 && z > -190 && z < 90)) continue;
                Town.EuroTree(L, P(x, z), t % 5 == 0 ? Town.EuroPlant.Birch : Town.EuroPlant.Linden, R(9, 13)); Solid(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f);
            }
            foreach (float z in new[] { -190f, 90f }) { for (float x = r.xMin; x < r.xMax; x += 170) K(x + 85, z).Ground((Surf.Get("gravel", "#C4B69C") ?? concrete), L.R(x, z - 5, Mathf.Min(x + 170, r.xMax), z + 5), 0.02f, 0.5f); for (float x = r.xMin + 10; x < r.xMax; x += 30) { Lamp(null, P(x, z + (z < 0 ? 4.4f : -4.4f)), false); Bench(null, P(x + 12, z + (z < 0 ? 4.6f : -4.6f)), z < 0 ? 180 : 0); } }

            // A graveled court between the two museums: cobbled walks, clipped limes in tubs, benches, flags.
            {
                var k = K(565, -36); var gravel = Surf.Get("gravel", "#C4B69C") ?? concrete; k.Ground(gravel, L.R(500, -72, 640, 4), 0.02f, 0.5f); k.Ground(cobble, L.R(556, -72, 584, 4), 0.026f, 0.5f); k.Ground(cobble, L.R(500, -38, 640, -30), 0.028f, 0.5f);
                foreach (float x in new[] { 500f, 640f }) k.Box(granite, P(x, 0.08f, -34), new Vector3(0.3f, 0.16f, 76), 0, 0.5f);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++)
                {
                    float x = 570 + e * 19, z = -62 + i * 18; k.Block(granite, P(x, 0, z), new Vector3(2.2f, 0.7f, 2.2f), 0, 0.5f); k.Box(lawn, P(x, 0.72f, z), new Vector3(1.8f, 0.05f, 1.8f)); Town.EuroTree(L, P(x, 0.7f, z), Town.EuroPlant.Linden, 6); Solid(x - 1.1f, z - 1.1f, x + 1.1f, z + 1.1f);
                    Bench(null, P(570 + e * 16.6f, z + 8), e < 0 ? 90 : 270); if (i < 3) Lamp(null, P(570 + e * 16, z + 4), false);
                    float fx = 570 + e * 40, fz = -60 + i * 16; k.Tube(white, P(fx, 0, fz), P(fx, 9, fz), 0.07f, 7, true, 0.04f); k.Dome(Shapes.Mat(Shapes.Hex("#C9A24A"), 0.8f), P(fx, 9, fz), 0.11f, 0.14f, 7, 3); var flag = Shapes.Mat(Shapes.Hex(new[] { "#1F5C99", "#8E2F2F", "#2E6B4F", "#C98A2B" }[i]), 0.1f);
                    for (int q = 0; q < 6; q++) { Vector3 W(int n, float y) => P(fx + 0.06f + n * 0.34f, y, fz + Mathf.Sin(n * 1.1f + i) * 0.13f * n / 3); foreach (bool back in new[] { false, true }) { var a = W(back ? q + 1 : q, 7.4f); var b = W(back ? q : q + 1, 7.4f); var up1 = up * 1.4f; k.Quad(flag, a, a + up1, b + up1, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
                }
            }
            // Regalskeppet: the old warship in its dark museum hall, masts through the copper roof.
            {
                var hr = Rect.MinMaxRect(480, -160, 620, -80);
                var k = K(hr.center.x, hr.center.y); var walnut = EuroTex.Siding("#4A3A33"); var pane = Shapes.Mat(Shapes.Hex("#33444F"), 0.9f); var concreteM = (Surf.Get("concrete", "#8E8A84") ?? concrete);
                k.Block(walnut, P(hr.center.x, -0.5f, hr.center.y), new Vector3(hr.width, 22, hr.height), 0, 0.5f); k.Block(concreteM, P(hr.center.x, -0.5f, hr.center.y), new Vector3(hr.width + 3, 4.2f, hr.height + 3), 0, 0.5f);
                foreach (var (a, b) in Around(hr)) { int n = Mathf.RoundToInt((b - a).magnitude / 5); var o = Vector3.Cross(up, (b - a).normalized); var turn = Quaternion.LookRotation(-o); for (int i = 0; i <= n; i++) k.Box(EuroTex.Siding(i % 3 == 0 ? "#8E3A2A" : "#3A2C26"), Vector3.Lerp(a, b, i / (float)n) + up * 12.5f, new Vector3(0.6f, 18.5f, 0.7f), turn, Vector2.one * 0.5f, true, true); for (int i = 0; i < n; i += 3) { var c = Vector3.Lerp(a, b, (i + 1.5f) / n) + up * 9 + o * 0.05f; k.Box(pane, c, new Vector3(9, 5, 0.1f), turn, Vector2.one * 0.5f); for (int j = -2; j <= 2; j++) k.Box(dark, c + (b - a).normalized * j * 2 + o * 0.06f, new Vector3(0.1f, 5, 0.1f), turn, Vector2.one * 0.5f); } }
                // The roof in folded copper planes at three heights.
                foreach (var (x0, x1, h, rise) in new[] { (478f, 530f, 21.5f, 7f), (526f, 578f, 24f, 11f), (574f, 622f, 21.5f, 8f) }) { k.Block(walnut, P((x0 + x1) / 2, 18, hr.center.y), new Vector3(x1 - x0 - 4, h - 18, hr.height - 1)); k.Gable(copper, walnut, P((x0 + x1) / 2, h, hr.center.y), hr.height + 3, x1 - x0, rise, 90, 0.6f, 0.5f); for (float z = hr.yMin; z <= hr.yMax; z += 4) foreach (int e in new[] { -1, 1 }) k.Tube(copper, P((x0 + x1) / 2, h + rise + 0.05f, z), P((x0 + x1) / 2 + e * (x1 - x0) / 2, h + 0.05f, z), 0.07f, 4, false); }
                foreach (var (x, h) in new[] { (504f, 26f), (552f, 33f), (598f, 24f) }) { k.Tube(wood, P(x, 24, -120), P(x, 30 + h, -120), 0.6f, 9, true, 0.2f); for (int y = 0; y < 3; y++) { float yy = 36 + y * h * 0.24f; k.Tube(wood, P(x, yy, -127 + y * 1.6f), P(x, yy, -113 - y * 1.6f), 0.16f, 6); } k.Cyl(wood, P(x, 30 + h * 0.5f, -120), 1.5f, 0.6f, 12, true, 0.5f, 1.8f); for (int s = 0; s < 5; s++) foreach (int e in new[] { -1, 1 }) k.Tube(dark, P(x - 2 + s, 30, -120 + e * 5), P(x, 30 + h * 0.5f, -120), 0.03f, 3, false); k.Box(Shapes.Mat(Shapes.Hex("#2D5DA8"), 0.1f), P(x + 1.6f, 30 + h - 0.8f, -120), new Vector3(3, 0.9f, 0.03f)); }
                // The way in: a glass porch, a cannon on each side.
                k.Box(pane, P(hr.center.x, 3.4f, hr.yMax + 3), new Vector3(24, 6, 6), 0, 0.5f); for (int i = 0; i <= 12; i++) k.Box(dark, P(hr.center.x - 12 + i * 2, 3.4f, hr.yMax + 6.02f), new Vector3(0.12f, 6, 0.12f)); k.Box(copper, P(hr.center.x, 6.6f, hr.yMax + 3.4f), new Vector3(27, 0.4f, 9), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { var c = P(hr.center.x + e * 17, 0, hr.yMax + 6); k.Block(wood, c, new Vector3(1, 0.7f, 2.2f)); k.Tube(dark, c + new Vector3(0, 1, -1.2f), c + new Vector3(0, 1.15f, 1.9f), 0.3f, 10, true, 0.2f); foreach (int f in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) k.Tube(wood, c + new Vector3(f * 0.5f, 0.3f, g * 0.8f), c + new Vector3(f * 0.68f, 0.3f, g * 0.8f), 0.3f, 10); }
                Solid(hr.xMin, hr.yMin, hr.xMax, hr.yMax); Solid(hr.center.x - 12, hr.yMax, hr.center.x + 12, hr.yMax + 6);
                Jet.Letters(L.Root, P(hr.center.x, 16, hr.yMax + 0.6f), 0, "REGALSKEPPET", "#E9C46A", 26, 2f);
            }
            // The castle-like Nordic museum: sandstone, stepped gables, onion spires.
            {
                var mr = Rect.MinMaxRect(500, 10, 640, 80); var k = K(mr.center.x, mr.center.y); var sst = EuroTex.Stone("#C9B28E"); var trim = EuroTex.Stone("#DCCBA8");
                Town.EuroAlone(L, mr, 0.05f, "palace", 5, 14, 15, 3, 5, null, 0.6f, false); k.Gable(copper, sst, P(mr.center.x, 22.2f, mr.center.y), mr.width - 6, mr.height - 8, 14, 0, 0, 0.5f);
                foreach (var x in new[] { mr.xMin + 7, mr.center.x, mr.xMax - 7 })
                {
                    bool mid = x == mr.center.x; float w = mid ? 22 : 12, h = mid ? 27 : 31; var tr = Rect.MinMaxRect(x - w / 2, mr.yMin - 3, x + w / 2, mr.yMin + 9); k.Block(sst, P(x, -0.5f, tr.center.y), new Vector3(w, h + 0.5f, 12), 0, 0.5f); foreach (float y in new[] { 1.2f, 9f, 18f, h - 1 }) Ledges(k, trim, tr, y, 0.6f, 0.4f); int sd = 0; foreach (var (a, b) in Around(tr)) { int n = sd++ % 2 == 0 && mid ? 4 : 2; Lancets(k, trim, a, b, 10.4f, 5.6f, n, 0.42f, 1); Lancets(k, trim, a, b, 19.6f, 4.6f, n, 0.42f, 1); if (!(mid && sd == 1)) Lancets(k, trim, a, b, 3, 4.6f, n, 0.42f, 1); }
                    if (mid)
                    {
                        // The stepped gable over the great door.
                        for (int s = 0; s < 6; s++) { float hw = 11 - s * 1.8f; k.Box(sst, P(x, h + 1.1f + s * 2.2f, mr.yMin - 2), new Vector3(hw * 2, 2.2f, 2), 0, 0.5f); foreach (int e in new[] { -1, 1 }) k.Cyl(trim, P(x + e * (hw - 0.6f), h + 2.2f + s * 2.2f, mr.yMin - 2), 0.45f, 1.5f, 4, true, 0.5f, 0.04f); } Lancets(k, trim, P(x - 5, mr.yMin - 3), P(x + 5, mr.yMin - 3), h + 1.4f, 5, 3, 0.4f, 1); k.Gable(copper, sst, P(x, h, mr.yMin + 14), 30, 22, 12, 90, 0.2f, 0.5f);
                        Town.EuroArches(k, trim, P(x - 5, 0, mr.yMin - 3.7f), P(x + 5, 0, mr.yMin - 3.7f), 8.6f, 1, 0.56f, 4.6f, 1, 0.7f, Look.Wood("#4A2F20"), granite);
                        // Two oak leaves on iron straps.
                        var oak = Look.Wood("#5A3820"); var iron = Shapes.Mat(Shapes.Hex("#23242A"), 0.5f); foreach (int e in new[] { -1, 1 }) { for (int q = 0; q < 6; q++) k.Box(oak, P(x + e * (0.24f + q * 0.44f), 2.8f, mr.yMin - 3.5f), new Vector3(0.42f, 4.1f, 0.12f + q % 2 * 0.03f)); foreach (float y in new[] { 1.3f, 2.8f, 4.3f }) k.Box(iron, P(x + e * 1.4f, y, mr.yMin - 3.6f), new Vector3(2.3f, 0.12f, 0.05f)); k.Tube(iron, P(x + e * 0.3f, 2.3f, mr.yMin - 3.7f), P(x + e * 0.3f, 2.8f, mr.yMin - 3.7f), 0.04f, 6); } k.Box(trim, P(x, 5, mr.yMin - 3.55f), new Vector3(5.6f, 0.3f, 0.25f));
                        foreach (int e in new[] { -1, 1 }) foreach (float c in new[] { 3.4f, 4.6f }) Town.EuroColumn(k, granite, P(x + e * c, 0, mr.yMin - 4.2f), 0.34f, 8); Town.EuroPediment(k, trim, copper, P(x - 5.4f, 8.8f, mr.yMin - 4.2f), P(x + 5.4f, 8.8f, mr.yMin - 4.2f), 2.4f, 1.2f); for (int s = 0; s < 5; s++) k.Block(granite, P(x, 0, mr.yMin - 5 - s * 0.45f), new Vector3(12 + s, 0.75f - s * 0.15f, 3));
                    }
                    else { k.Cyl(copper, P(x, h, tr.center.y), 8, 2.4f, 4, false, 0.5f, 6); k.Cyl(copper, P(x, h + 2.4f, tr.center.y), 3.6f, 2, 8); Town.EuroDome(k, copper, copper, P(x, h + 4.4f, tr.center.y), 4.2f, 4.6f, 8, 0.9f, 16, 6); k.Cyl(copper, P(x, h + 10, tr.center.y), 0.6f, 7, 8, true, 0.5f, 0.05f); }
                }
                Solid(mr.xMin, mr.yMin - 4, mr.xMax, mr.yMax);
            }
            // Gamlegård: the open-air museum of old red cottages, a windmill and a bell tower.
            {
                int n = 0;
                for (float x = 705; x < 950; x += 34)
                    for (float z = -145; z < 60; z += 30)
                    {
                        if (rnd.NextDouble() < 0.3f || x > 900 && z > 25) continue;
                        float w = R(8.4f, 12.5f), d = R(5.8f, 7.6f); var hr = Rect.MinMaxRect(x - w / 2, z - d / 2, x + w / 2, z + d / 2);
                        Town.EuroCottage(L, hr, 0, n % 2, n % 5 == 3 ? "#D9A441" : n % 7 == 5 ? "#E7D7B8" : "#8E2A20", n % 4 == 1 ? 2 : 1, n % 3, n * 7 + 1, false); n++;
                        Town.EuroFence(L, P(x - 9, z - d / 2 - 5), P(x - 1.5f, z - d / 2 - 5), "#F2F0EA", false); Town.EuroFence(L, P(x + 1.5f, z - d / 2 - 5), P(x + 9, z - d / 2 - 5), "#F2F0EA", false); Town.EuroTree(L, P(x + w / 2 + 4, z + 2), Town.EuroPlant.Birch, R(7, 10)); Town.EuroTree(L, P(x - w / 2 - 3, z - 3), Town.EuroPlant.Flowers, 1.1f);
                    }
                for (float z = -160; z < 65; z += 15) K(720, z).Ground((Surf.Get("gravel", "#C4B69C") ?? concrete), L.R(721, z, 723.4f, z + 15), 0.015f, 0.5f);
                // The windmill: tarred boards on a stone foot, a cap, lattice sails with canvas, a gallery.
                var m = P(930, 50); var mk = K(930, 50); var tar = EuroTex.Siding("#6B4A34"); mk.Cyl(granite, m, 3.9f, 2, 12, true, 0.5f, 3.6f); mk.Cyl(tar, m + up * 2, 3.4f, 8, 8, false, 0.5f, 2.3f); mk.Cyl(wood, m + up * 3.6f, 4.6f, 0.18f, 16); for (int s = 0; s < 16; s++) { float a = s * Mathf.PI / 8, b = a + Mathf.PI / 8; Vector3 C(float g, float y) => m + new Vector3(Mathf.Cos(g) * 4.45f, y, Mathf.Sin(g) * 4.45f); mk.Tube(wood, C(a, 3.7f), C(a, 4.7f), 0.05f, 4, false); mk.Tube(wood, C(a, 4.7f), C(b, 4.7f), 0.05f, 4, false); mk.Tube(wood, C(a, 4.2f), C(b, 4.2f), 0.035f, 4, false); if (s % 2 == 0) mk.Tube(wood, C(a, 3.6f), m + new Vector3(Mathf.Cos(a) * 3.4f, 2.2f, Mathf.Sin(a) * 3.4f), 0.07f, 4); }
                Town.EuroDome(mk, Look.Wood("#54382A"), wood, m + up * 10, 2.6f, 2.5f, 8, 0, 16, 5); mk.Tube(wood, m + new Vector3(0, 11, 1), m + new Vector3(0, 11.2f, -3.3f), 0.26f, 8); foreach (int f in new[] { 0, 1, 2 }) { float a = f * 2.09f; mk.Box(white, m + new Vector3(Mathf.Sin(a) * 2.95f, 6, -Mathf.Cos(a) * 2.95f), new Vector3(0.9f, 1.2f, 0.3f), -a * Mathf.Rad2Deg, 0.5f); mk.Box(dark, m + new Vector3(Mathf.Sin(a) * 2.98f, 6, -Mathf.Cos(a) * 2.98f), new Vector3(0.66f, 0.96f, 0.32f), -a * Mathf.Rad2Deg, 0.5f); }
                var hub = m + new Vector3(0, 11.2f, -3.2f); for (int s = 0; s < 4; s++) { float a = s * Mathf.PI / 2 + 0.4f; var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var v = new Vector3(-o.y, o.x, 0); mk.Tube(wood, hub, hub + o * 8.8f, 0.14f, 6, true, 0.06f); for (int i = 0; i < 15; i++) mk.Tube(wood, hub + o * (1.6f + i * 0.5f) - v * 0.1f, hub + o * (1.6f + i * 0.5f) + v * 1.5f, 0.025f, 3, false); foreach (float e in new[] { 0.75f, 1.5f }) mk.Tube(wood, hub + o * 1.6f + v * e, hub + o * 8.6f + v * e, 0.03f, 3, false); Vector3 q0 = hub + o * 1.6f + v * 0.12f, q1 = hub + o * 6.6f + v * 0.12f, q2 = hub + o * 6.6f + v * 1.45f, q3 = hub + o * 1.6f + v * 1.45f; var z = Vector3.back * 0.04f; mk.Quad(white, q0 + z, q1 + z, q2 + z, q3 + z, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); mk.Quad(white, q3 - z, q2 - z, q1 - z, q0 - z, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                Solid(926.5f, 46.5f, 933.5f, 53.5f);
                // The wooden bell tower.
                var bt = P(892, 52); mk.Block(granite, bt, new Vector3(4.6f, 0.5f, 4.6f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { mk.Tube(tar, bt + new Vector3(e * 2, 0.5f, f * 2), bt + new Vector3(e * 1.1f, 9, f * 1.1f), 0.16f, 6); mk.Tube(tar, bt + new Vector3(e * 1.9f, 1.5f, f * 1.9f), bt + new Vector3(-e * 1.35f, 6.6f, f * 1.35f), 0.09f, 5); mk.Tube(tar, bt + new Vector3(e * 1.9f, 1.5f, f * 1.9f), bt + new Vector3(e * 1.35f, 6.6f, -f * 1.35f), 0.09f, 5); } mk.Box(wood, bt + up * 6.8f, new Vector3(3.2f, 0.16f, 3.2f), 0, 0.5f, true, true); mk.Cyl(Shapes.Mat(Shapes.Hex("#7A6236"), 0.6f), bt + up * 7.3f, 0.75f, 0.95f, 14, true, 0.5f, 0.35f); mk.Cyl(Surf.Get("shingle", "#4A3A30") ?? tar, bt + up * 9, 2.6f, 4.4f, 4, true, 0.5f, 0.05f); mk.Dome(gold, bt + up * 13.3f, 0.16f, 0.3f, 8, 3); Solid(889.7f, 49.7f, 894.3f, 54.3f);
                // The maypole, wound in leaves and flowers.
                var mp = P(800, -160); var green = Shapes.Mat(Shapes.Hex("#4F7F3A"), 0.08f); Town.EuroThing(L, mp, 2.4f, 10, (kk, p) => { kk.Tube(green, p, p + up * 9, 0.14f, 7); kk.Tube(green, p + new Vector3(-2, 7.2f, 0), p + new Vector3(2, 7.2f, 0), 0.12f, 6); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; Vector3 C(float g) => p + new Vector3(e * 1.6f + Mathf.Cos(g) * 0.55f, 6.4f + Mathf.Sin(g) * 0.55f, 0); kk.Tube(green, C(a), C(a + Mathf.PI / 7), 0.09f, 5, false); if (i % 2 == 0) kk.Dome(Shapes.Mat(Shapes.Hex(i % 4 == 0 ? "#F2C14E" : "#5B7FD0"), 0.2f), C(a) + Vector3.back * 0.1f, 0.09f, 0.09f, 6, 2); } for (int i = 0; i < 16; i++) kk.Dome(Shapes.Mat(Shapes.Hex(new[] { "#F1ECE4", "#F2C14E", "#D9455F" }[i % 3]), 0.2f), p + new Vector3(Mathf.Cos(i) * 0.14f, 0.8f + i * 0.5f, Mathf.Sin(i) * 0.14f), 0.08f, 0.08f, 6, 2); });
                Jet.Letters(L.Root, P(820, 3.4f, -168), 180, "GAMLEGÅRD", "#8E2A20", 10, 0.9f); foreach (int e in new[] { -1, 1 }) mk.Block(wood, P(820 + e * 6, -167.8f), new Vector3(0.4f, 4.4f, 0.4f)); K(820, -167).Box(wood, P(820, 4.3f, -167.8f), new Vector3(13, 0.3f, 0.3f));
            }
            Tivoli();
        }

        static void SoderSights()
        {
            var up = Vector3.up;
            // Utsikten: the lookout at the cliff edge, with railings and benches over the city.
            var k = K(-312, -430);
            k.Ground(EuroTex.Slabs("#B9B2A6"), L.R(-372, -515, -253, -421), SoderH + 0.02f, 0.5f); k.Box(granite, P(-312, SoderH + 0.2f, -404), new Vector3(119, 0.5f, 0.6f), 0, 0.5f);
            for (int i = 0; i < 20; i++) { IronRail(P(-371.5f + i * 5.95f, SoderH + 0.4f, -404), P(-365.55f + i * 5.95f, SoderH + 0.4f, -404), 0.95f); if (i % 3 == 0) k.Block(granite, P(-371.5f + i * 5.95f, SoderH, -404), new Vector3(0.6f, 1.6f, 0.6f), 0, 0.5f); }
            foreach (int e in new[] { -1, 1 }) { var c = P(-312 + e * 22, SoderH, -405.6f); k.Cyl(steel, c, 0.12f, 1.1f, 9); k.Tube(steel, c + new Vector3(0, 1.35f, -0.35f), c + new Vector3(0, 1.3f, 0.35f), 0.16f, 10, true, 0.12f); k.Box(steel, c + up * 1.2f, new Vector3(0.3f, 0.2f, 0.3f)); }
            for (int b = 0; b < 8; b++) { Bench(k, P(-360 + b * 14, SoderH, -410), 180); Lamp(null, P(-353 + b * 14, SoderH, -412), false); }
            Solid(-372, -405, -253, -403);
            for (int t = 0; t < 10; t++) Linden(null, P(-370 + t * 13, SoderH, -505)); for (int t = 0; t < 6; t++) Cafe(null, P(-346 + t * 7, SoderH, -470 + t % 2 * 4)); for (int t = 0; t < 12; t++) Town.EuroTree(L, P(-366 + t * 10, SoderH, -500), Town.EuroPlant.Flowers, 1);
            Jet.Letters(L.Root, P(-312, SoderH + 2.8f, -516), 0, "UTSIKTEN", "#2F5D46", 8, 0.8f);
            // Södra Arenan: the big white dome, paneled, with a glass ring at its foot and a cable car up its side.
            var ak = K(500, -910); var c0 = P(500, SoderH - 6, -910); var skin = Shapes.Mat(Shapes.Hex("#EEF0F2"), 0.6f); var skin2 = Shapes.Mat(Shapes.Hex("#E2E6EA"), 0.6f); var seam = Shapes.Mat(Shapes.Hex("#B9C0C8"), 0.6f); var pane = Shapes.Mat(Shapes.Hex("#33444F"), 0.92f);
            ak.Ground(EuroTex.Slabs("#C4C0B8"), L.R(378, -1005, 622, -815), SoderH + 0.02f, 0.5f);
            Vector3 D(float a, float f, float g) => c0 + new Vector3(Mathf.Cos(a) * Mathf.Cos(f) * 56 * g, Mathf.Sin(f) * 62 * g, Mathf.Sin(a) * Mathf.Cos(f) * 56 * g); const int S = 48, Q = 14; float f0 = Mathf.Asin(11f / 62);
            for (int j = 0; j < Q; j++) for (int i = 0; i < S; i++) { float a = i * Mathf.PI * 2 / S, b = (i + 1) * Mathf.PI * 2 / S, f = Mathf.Lerp(f0, Mathf.PI / 2, j / (float)Q), g = Mathf.Lerp(f0, Mathf.PI / 2, (j + 1) / (float)Q); ak.Quad((i + j) % 2 == 0 ? skin : skin2, D(b, f, 1), D(b, g, 1), D(a, g, 1), D(a, f, 1), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); if (i % 2 == 0) ak.Tube(seam, D(a, f, 1.001f), D(a, g, 1.001f), 0.12f, 3, false); ak.Tube(seam, D(a, f, 1.001f), D(b, f, 1.001f), 0.08f, 3, false); if (j == 5 && i % 4 == 0) ak.Tube(pane, D((a + b) / 2, (f + g) / 2, 0.995f), D((a + b) / 2, (f + g) / 2, 1.004f), 1.3f, 12); }
            ak.Cyl(pane, P(500, SoderH, -910), 55.4f, 5, 48, false); ak.Cyl(skin, P(500, SoderH + 5, -910), 57.4f, 0.9f, 48); for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; ak.Box(steel, P(500 + Mathf.Cos(a) * 55.6f, SoderH + 2.5f, -910 + Mathf.Sin(a) * 55.6f), new Vector3(0.4f, 5, 0.3f), -a * Mathf.Rad2Deg); }
            for (int i = 0; i < 12; i++) { float f = Mathf.Lerp(f0, 1.45f, i / 12f), g = Mathf.Lerp(f0, 1.45f, (i + 1) / 12f); foreach (float e in new[] { -0.02f, 0.02f }) ak.Tube(steel, D(1.2f + e, f, 1.02f), D(1.2f + e, g, 1.02f), 0.2f, 5, false); } foreach (float f in new[] { 0.62f, 1.3f }) { var c = D(1.2f, f, 1.07f); ak.Dome(pane, c, 2.4f, 2.2f, 14, 4); ak.Dome(skin, c, 2.4f, -2.2f, 14, 4); }
            Solid(452, -958, 548, -862); foreach (var (dx, dz) in new[] { (-54f, 0f), (54f, 0f), (0f, -54f), (0f, 54f) }) Solid(500 + dx - 4, -910 + dz - 4, 500 + dx + 4, -910 + dz + 4);
            for (int i = 0; i < 12; i++) { Lamp(null, P(390 + i * 20, SoderH, -822), false); Bench(null, P(400 + i * 20, SoderH, -826), 0); if (i % 2 == 0) Linden(null, P(394 + i * 20, SoderH, -1000)); }
            Jet.Letters(L.Root, P(500, SoderH + 5.5f, -852.4f), 0, "SÖDRA ARENAN", "#1E3A5F", 18, 0.8f);
        }

        // ---------- Norrhamn Airport ----------

        static void Airport()
        {
            var k = K(-2150, -1100);
            var tarmac = Look.Asphalt();
            var yellowM = Shapes.Mat(Shapes.Hex("#E8C23A"), 0.3f);
            k.Ground(tarmac, L.R(-2760, -1272.5f, -1640, -1227.5f), 0.015f, 0.25f);
            for (float x = -2690; x < -1710; x += 30) k.Box(white, P(x, 0.03f, -1250), new Vector3(15, 0.01f, 0.6f), 0, 0.5f, true);
            for (int b = 0; b < 8; b++) { k.Box(white, P(-2740, 0.03f, -1268 + b * 4.6f + 2), new Vector3(16, 0.01f, 1.8f), 0, 0.5f, true); k.Box(white, P(-1660, 0.03f, -1268 + b * 4.6f + 2), new Vector3(16, 0.01f, 1.8f), 0, 0.5f, true); }
            for (float x = -2750; x <= -1650; x += 30) { k.Box(lamp, P(x, 0.2f, -1273.5f), new Vector3(0.3f, 0.3f, 0.3f), 0, 0.5f); k.Box(lamp, P(x, 0.2f, -1226.5f), new Vector3(0.3f, 0.3f, 0.3f), 0, 0.5f); }
            k.Ground(tarmac, L.R(-2700, -1212, -1700, -1194), 0.014f, 0.25f);
            for (float x = -2690; x < -1710; x += 8) k.Box(yellowM, P(x, 0.025f, -1203), new Vector3(4, 0.01f, 0.3f), 0, 0.5f, true);
            k.Ground(concrete, L.R(-2380, -1194, -1920, -1086), 0.013f, 0.1f);
            // The terminal: timber and glass under a long low roof.
            float tx0 = -2300, tx1 = -2000, tz0 = -1086, tz1 = -1020;
            var timber = EuroTex.Siding("#B38B5D");
            k.Block(EuroTex.Stone("#B8B4AE"), P(-2150, 0, (tz0 + tz1) / 2), new Vector3(tx1 - tx0, 1.2f, tz1 - tz0), 0, 0.5f);
            k.Box(glass, P(-2150, 6.2f, tz1 - 0.2f), new Vector3(tx1 - tx0, 10, 0.2f), 0, 0.2f);
            k.Box(glass, P(-2150, 6.2f, tz0 + 0.2f), new Vector3(tx1 - tx0, 10, 0.2f), 0, 0.2f);
            k.Box(timber, P(tx0, 6, (tz0 + tz1) / 2), new Vector3(1, 12, tz1 - tz0), 0, 0.5f);
            k.Box(timber, P(tx1, 6, (tz0 + tz1) / 2), new Vector3(1, 12, tz1 - tz0), 0, 0.5f);
            for (float x = tx0; x <= tx1; x += 4) { k.Box(wood, P(x, 6.2f, tz1 - 0.1f), new Vector3(0.3f, 10, 0.4f), 0, 0.5f); k.Box(wood, P(x, 6.2f, tz0 + 0.1f), new Vector3(0.3f, 10, 0.4f), 0, 0.5f); }
            k.Box(timber, P(-2150, 11.6f, (tz0 + tz1) / 2), new Vector3(tx1 - tx0 + 12, 0.8f, tz1 - tz0 + 14), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#3A3F46"), 0.4f), P(-2150, 12.1f, (tz0 + tz1) / 2), new Vector3(tx1 - tx0 + 12.2f, 0.2f, tz1 - tz0 + 14.2f), 0, 0.5f);
            Solid(tx0 - 0.5f, tz0, tx1 + 0.5f, tz1);
            Jet.Letters(L.Root, P(-2150, 14.4f, tz1 + 6.9f), 0, "NORRHAMN AIRPORT", "#1E3A5F", 80, 3.6f);
            Jet.Letters(L.Root, P(-2150, 9.6f, tz1 + 0.3f), 0, "AVGÅNGAR · ANKOMSTER", "#1E3A5F", 40, 1.6f);
            k.Box(Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f), P(-2150, 1.6f, tz1 + 0.05f), new Vector3(5, 3, 0.1f), 0, 0.5f);
            for (float x = tx0 + 15; x < tx1 - 10; x += 22) k.Cyl(wood, P(x, 0, tz1 + 6.5f), 0.3f, 11.2f, 8);
            k.Box(slabs, P(-2150, 0.05f, -1013), new Vector3(tx1 - tx0 + 60, 0.1f, 14), 0, 0.5f);
            k.Ground(tarmac, L.R(-2420, -1006, -1880, -994), 0.014f, 0.25f);
            L.Roads.Add(L.R(-2420, -1006, -1880, -994));
            k.Ground(tarmac, L.R(-2400, -990, -1900, -930), 0.013f, 0.25f);
            L.Parking.Add(L.R(-2400, -990, -1900, -930));
            for (float x = -2395; x < -1905; x += 3.2f) { k.Box(white, P(x, 0.03f, -976), new Vector3(0.12f, 0.01f, 5), 0, 0.5f, true); k.Box(white, P(x, 0.03f, -944), new Vector3(0.12f, 0.01f, 5), 0, 0.5f, true); }
            for (int c = 0; c < 70; c++) if (rnd.NextDouble() < 0.6f) ParkedCar(K(-2394 + c * 7, -976), P(-2393.4f + c * 7, -976.2f), 0);
            for (int c = 0; c < 70; c++) if (rnd.NextDouble() < 0.5f) ParkedCar(K(-2394 + c * 7, -944), P(-2393.4f + c * 7, -944.2f), 180);
            // Taxis at the rank and the car rental kiosk.
            for (int t = 0; t < 3; t++)
            {
                var at = P(-2100 + t * 7, -1001.5f);
                var body = Shapes.Mat(Shapes.Hex("#1E1E24"), 0.6f);
                k.Box(body, at + new Vector3(0, 0.6f, 0), new Vector3(4.6f, 0.7f, 1.8f), 0, 0.5f);
                k.Box(body, at + new Vector3(-0.2f, 1.2f, 0), new Vector3(2.6f, 0.6f, 1.6f), 0, 0.5f);
                k.Box(glass, at + new Vector3(-0.2f, 1.2f, 0), new Vector3(2.4f, 0.45f, 1.62f), 0, 0.5f, false);
                k.Box(Shapes.Glow(Shapes.Hex("#F2C230")), at + new Vector3(-0.2f, 1.6f, 0), new Vector3(0.6f, 0.2f, 0.3f), 0, 0.5f);
                foreach (var w in new[] { new Vector3(1.5f, 0.32f, 0.85f), new Vector3(1.5f, 0.32f, -0.85f), new Vector3(-1.5f, 0.32f, 0.85f), new Vector3(-1.5f, 0.32f, -0.85f) }) k.Box(dark, at + w, new Vector3(0.64f, 0.64f, 0.24f), 0, 0.5f);
            }
            k.Block(Shapes.Mat(Shapes.Hex("#1E3A5F"), 0.4f), P(-2205, 0.1f, -1014.4f), new Vector3(3, 1.1f, 0.9f), 0, 0.5f);
            k.Box(Shapes.Glow(Shapes.Hex("#F2C230")), P(-2205, 2.4f, -1014.4f), new Vector3(2.8f, 0.6f, 0.2f), 0, 0.5f);
            k.Cyl(steel, P(-2205, 0.1f, -1014.4f), 0.06f, 2.1f, 6, false);
            Jet.Letters(L.Root, P(-2205, 2.4f, -1014.25f), 0, "BILUTHYRNING · CAR RENTAL", "#1E3A5F", 2.8f, 0.4f);
            Solid(-2420, -1090, tx0, -1086); Solid(tx1, -1090, -1880, -1086);
            for (float x = -2420; x < -1880; x += 3) { if (x > tx0 && x < tx1) continue; k.Box(steel, P(x, 1.2f, -1088), new Vector3(0.08f, 2.4f, 0.08f), 0, 0.5f); }
            var tw = P(-1880, 0, -1120);
            k.Cyl(EuroTex.Stone("#D9D6D0"), tw, 4, 34, 16);
            k.Cyl(glass, tw + Vector3.up * 34, 6.5f, 5, 16, false, 0.5f, 7.2f);
            k.Cyl(Shapes.Mat(Shapes.Hex("#2B313A"), 0.4f), tw + Vector3.up * 39, 7.4f, 1.2f, 16, true);
            Solid(-1885, -1125, -1875, -1115);
            for (int h = 0; h < 2; h++)
            {
                float hx = -2560 + h * 90;
                k.Block(Shapes.Mat(Shapes.Hex("#C9CDD3"), 0.5f), P(hx, 0, -1150), new Vector3(70, 18, 50), 0, 0.5f);
                k.Box(Shapes.Mat(Shapes.Hex("#5E6670"), 0.5f), P(hx, 8, -1175.1f), new Vector3(60, 16, 0.2f), 0, 0.5f);
                Solid(hx - 35, -1175, hx + 35, -1125);
            }
            var lv = new[] { Jet.Nordvind, Jet.MapleAir, Jet.Nordvind, Jet.AureliaAir, Jet.Nordvind };
            for (int g = 0; g < 5; g++) Jet.Build(L.Tile(P(-2270 + g * 60, -1130)), lv[g], P(-2270 + g * 60, -1132), 0).GearDown(true);
        }

        static void Tivoli()
        {
            var k = K(1160, -50); var up = Vector3.up;
            k.Ground(EuroTex.Slabs("#B9B2A6"), L.R(1045, -185, 1290, 85), 0.02f, 0.5f);
            var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#E0B330"), 0.5f); var teal = Shapes.Mat(Shapes.Hex("#2F8F8A"), 0.5f); var cream = Shapes.Mat(Shapes.Hex("#F4EEDF"), 0.4f);
            var bulbs = Shapes.Glow(Shapes.Hex("#FFE7A8")); var paints = new[] { red, yellow, teal, cream };
            // Ferris wheel: two rims laced together, cabins with roofs and benches, a bulb at every joint.
            var wc = P(1100, 26, 40); const int N = 20;
            for (int s = 0; s < N; s++)
            {
                float a = s * Mathf.PI * 2 / N, b = (s + 1) * Mathf.PI * 2 / N; Vector3 C(float g, float r, float z) => wc + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
                foreach (int e in new[] { -1, 1 }) { k.Tube(cream, C(a, 22, e * 1.6f), C(b, 22, e * 1.6f), 0.16f, 6, false); k.Tube(cream, C(a, 19.6f, e * 1.6f), C(b, 19.6f, e * 1.6f), 0.1f, 5, false); k.Tube(cream, C(a, 19.6f, e * 1.6f), C(b, 22, e * 1.6f), 0.06f, 4, false); k.Tube(cream, C(a, 22, e * 1.6f), C(b, 19.6f, e * 1.6f), 0.06f, 4, false); k.Tube(steel, C(a, 1, e * 2.2f), C(a, 22, e * 1.6f), 0.07f, 4, false); k.Box(bulbs, C(a, 22, e * 1.85f), Vector3.one * 0.3f, 0, 0.5f); k.Box(bulbs, C((a + b) / 2, 22, e * 1.85f), Vector3.one * 0.2f, 0, 0.5f); }
                k.Tube(cream, C(a, 22, -1.6f), C(a, 22, 1.6f), 0.12f, 5); var c = C(a, 22, 0) + Vector3.down * 0.5f; var m = paints[s % 4]; foreach (int e in new[] { -1, 1 }) k.Tube(dark, c + up * 0.5f, c + new Vector3(e * 0.9f, -0.6f, 0), 0.04f, 4, false); k.Cyl(m, c - up * 1.1f, 1.45f, 0.5f, 10, true, 0.5f, 0.2f); k.Cyl(m, c - up * 3, 1.0f, 0.85f, 10, false, 0.5f, 1.2f); k.Cyl(m, c - up * 3.05f, 1.0f, 0.06f, 10); for (int i = 0; i < 5; i++) { float g = i * 1.257f; k.Tube(cream, c + new Vector3(Mathf.Cos(g) * 1.15f, -2.15f, Mathf.Sin(g) * 1.15f), c + new Vector3(Mathf.Cos(g) * 1.15f, -1.05f, Mathf.Sin(g) * 1.15f), 0.035f, 4, false); }
            }
            k.Tube(red, wc - Vector3.forward * 2.8f, wc + Vector3.forward * 2.8f, 1.2f, 16); foreach (int e in new[] { -1, 1 }) { k.Tube(yellow, wc + Vector3.forward * e * 2.8f, wc + Vector3.forward * e * 2.95f, 0.8f, 16); foreach (int f in new[] { -1, 1 }) { k.Tube(steel, P(1100 + f * 11, 0, 40 + e * 3.4f), wc + Vector3.forward * e * 2.6f, 0.5f, 9, false, 0.35f); k.Block(concrete, P(1100 + f * 11, 0, 40 + e * 3.4f), new Vector3(2, 0.7f, 2)); } k.Tube(steel, P(1100 - 5.6f, 13, 40 + e * 3), P(1100 + 5.6f, 13, 40 + e * 3), 0.22f, 6); }
            k.Block(red, P(1100, 0, 34.6f), new Vector3(9, 0.8f, 3), 0, 0.5f); Solid(1088, 36.4f, 1112, 43.6f);
            // Drop tower: a lattice mast, the ring of seats, colored bands.
            var dt = P(1230, 0, -120); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { k.Tube(cream, dt + new Vector3(e * 1.6f, 0, f * 1.6f), dt + new Vector3(e * 1.6f, 80, f * 1.6f), 0.2f, 6, false); }
            for (int i = 0; i < 26; i++) { float y = i * 3.08f; for (int q = 0; q < 4; q++) { var t = Quaternion.Euler(0, q * 90, 0); Vector3 C(float x, float yy) => dt + t * new Vector3(x, yy, 1.6f); k.Tube(i % 4 < 2 ? red : cream, C(-1.6f, y), C(1.6f, y + 3.08f), 0.08f, 4, false); k.Tube(cream, C(-1.6f, y), C(1.6f, y), 0.08f, 4, false); if (i % 3 == 0) k.Box(bulbs, C(1.6f, y), Vector3.one * 0.35f, 0, 0.5f); } }
            k.Block(yellow, dt + up * 80, new Vector3(5, 1.2f, 5)); k.Cyl(red, dt + up * 81.2f, 2.4f, 2.6f, 8, true, 0.5f, 0.1f); k.Cyl(dark, dt + up * 28, 3, 1.4f, 16); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = Quaternion.LookRotation(o); var c = dt + up * 28 + o * 3.3f; k.Box(paints[i % 3], c + up * 0.1f, new Vector3(0.75f, 0.16f, 0.75f), t, Vector2.one * 0.5f, true, true); k.Box(paints[i % 3], c + up * 0.8f - o * 0.3f, new Vector3(0.75f, 1.5f, 0.16f), t, Vector2.one * 0.5f, true, true); k.Tube(dark, c + up * 1.3f - o * 0.2f, c + up * 0.5f + o * 0.35f, 0.07f, 5); }
            Solid(1226, -124, 1234, -116);
            // Carousel: striped top with a scalloped edge, mirrors, galloping horses on twisted poles.
            var cr = P(1150, 0, -100); k.Cyl(cream, cr, 9.4f, 0.3f, 28); k.Cyl(Look.Wood("#A87A48"), cr + up * 0.3f, 9, 0.3f, 28); k.Cyl(cream, cr + up * 0.6f, 1.8f, 4.8f, 12, false); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6 + 0.26f; k.Box(i % 2 == 0 ? Shapes.Mat(Shapes.Hex("#AFC4CE"), 0.95f) : red, cr + new Vector3(Mathf.Cos(a) * 1.78f, 3, Mathf.Sin(a) * 1.78f), new Vector3(0.1f, 3.4f, 0.75f), -a * Mathf.Rad2Deg); }
            for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, b = a + Mathf.PI / 14; Vector3 C(float g, float r, float y) => cr + new Vector3(Mathf.Cos(g) * r, y, Mathf.Sin(g) * r); var m = i % 2 == 0 ? red : cream; k.Quad(m, C(b, 9.7f, 5.8f), C(b, 0.9f, 8.4f), C(a, 0.9f, 8.4f), C(a, 9.7f, 5.8f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(cream, C(a, 9.7f, 5.78f), C(a, 0.9f, 5.9f), C(b, 0.9f, 5.9f), C(b, 9.7f, 5.78f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(i % 2 == 0 ? yellow : red, C(b, 9.7f, 5.1f), C(b, 9.7f, 5.8f), C(a, 9.7f, 5.8f), C(a, 9.7f, 5.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tri(i % 2 == 0 ? yellow : red, C(b, 9.7f, 5.1f), C(a, 9.7f, 5.1f), C((a + b) / 2, 9.7f, 4.7f), Vector2.zero, Vector2.up, Vector2.one); k.Box(bulbs, C(a, 9.8f, 5.75f), Vector3.one * 0.16f, 0, 0.5f); } k.Dome(gold, cr + up * 8.4f, 0.9f, 1.2f, 12, 4); k.Tube(gold, cr + up * 9.5f, cr + up * 11, 0.06f, 5); k.Box(red, cr + new Vector3(0.6f, 10.7f, 0), new Vector3(1.2f, 0.5f, 0.03f));
            for (int s = 0; s < 18; s++) { bool inner = s % 3 == 2; float a = s * Mathf.PI / 9; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var hp = cr + o * (inner ? 4.8f : 7.4f) + up * (1.3f + s % 4 * 0.18f); var t = Quaternion.LookRotation(new Vector3(-o.z, 0, o.x)); var skin = new[] { cream, Shapes.Mat(Shapes.Hex("#6B4A34"), 0.5f), Shapes.Mat(Shapes.Hex("#D9D6CE"), 0.5f), dark }[s % 4]; Vector3 H(float x, float y, float z) => hp + t * new Vector3(x, y, z); k.Tube(gold, new Vector3(hp.x, 0.6f, hp.z), new Vector3(hp.x, 5.8f, hp.z), 0.05f, 6, false); k.Tube(skin, H(0, 0, -0.55f), H(0, 0.05f, 0.5f), 0.24f, 9, true, 0.27f); k.Tube(skin, H(0, 0.1f, 0.5f), H(0, 0.75f, 0.85f), 0.2f, 8, true, 0.13f); k.Tube(skin, H(0, 0.78f, 0.78f), H(0, 0.6f, 1.25f), 0.14f, 7, true, 0.08f); foreach (int e in new[] { -1, 1 }) { k.Tube(skin, H(e * 0.14f, -0.1f, 0.45f), H(e * 0.14f, -0.4f, 0.9f), 0.08f, 6, true, 0.06f); k.Tube(skin, H(e * 0.14f, -0.4f, 0.9f), H(e * 0.14f, -0.75f, 0.7f), 0.055f, 5); k.Tube(skin, H(e * 0.14f, -0.1f, -0.5f), H(e * 0.14f, -0.7f, -0.95f), 0.09f, 6, true, 0.05f); } k.Box(paints[s % 3], H(0, 0.25f, -0.05f), new Vector3(0.52f, 0.12f, 0.6f), t, Vector2.one * 0.5f, true, true); k.Tube(gold, H(0, 0.1f, -0.75f), H(0, -0.35f, -1.05f), 0.09f, 5, true, 0.02f); }
            Solid(1141, -109, 1159, -91);
            // The coaster: twin rails, ties and a spine on trestles, a train coming down.
            Vector3 T(float t) { float a = t * Mathf.PI * 2; return P(1200 + Mathf.Cos(a) * 60, 8.5f + 6 * Mathf.Sin(a * 3) + 2 * Mathf.Sin(a), 10 + Mathf.Sin(a) * 50); } const int M = 120;
            for (int s = 0; s < M; s++)
            {
                var a = T(s / (float)M); var b = T((s + 1) / (float)M); var d = (b - a).normalized; var sd = Vector3.Cross(up, d).normalized; var sd2 = Vector3.Cross(up, (T((s + 2) / (float)M) - b).normalized).normalized; var kk = K((a.x + b.x) / 2 - L.Origin.x, (a.z + b.z) / 2 - L.Origin.y); foreach (int e in new[] { -1, 1 }) kk.Tube(red, a + sd * e * 0.6f, b + sd2 * e * 0.6f, 0.09f, 6, false); kk.Tube(red, a - up * 0.6f, b - up * 0.6f, 0.2f, 6, false); for (int j = 0; j < 2; j++) { var c = Vector3.Lerp(a, b, j / 2f); kk.Tube(red, c - sd * 0.6f, c - up * 0.6f, 0.05f, 4, false); kk.Tube(red, c + sd * 0.6f, c - up * 0.6f, 0.05f, 4, false); }
                if (s % 5 == 0) { foreach (int e in new[] { -1, 1 }) kk.Tube(cream, new Vector3(a.x, 0, a.z) + sd * e * 2, a - up * 0.7f, 0.17f, 6, false); for (float y = 3; y < a.y - 2; y += 3.4f) { float w = 2 * (1 - y / a.y); kk.Tube(cream, new Vector3(a.x, y, a.z) - sd * w, new Vector3(a.x, y, a.z) + sd * w, 0.08f, 4); } }
                if (s >= 34 && s < 44 && s % 2 == 0) { var t = Quaternion.LookRotation(d); kk.Box(s == 42 ? yellow : teal, a + up * 0.55f, new Vector3(1.3f, 0.7f, 2.4f), t, Vector2.one * 0.5f, true, true); foreach (float z in new[] { -0.7f, 0.3f }) kk.Box(dark, a + up * 1.05f + d * z, new Vector3(1.1f, 0.8f, 0.2f), t, Vector2.one * 0.5f, true, true); }
            }
            // The gate: striped towers with onion tops, an arch of bulbs, and booths with striped awnings inside.
            foreach (float z in new[] { -52f, -28f }) { var g = P(1047, z); for (int i = 0; i < 8; i++) k.Cyl(i % 2 == 0 ? red : cream, g + up * i * 1.2f, 1.5f, 1.2f, 12, false); k.Cyl(yellow, g + up * 9.6f, 1.9f, 0.4f, 12); Town.EuroDome(k, teal, gold, g + up * 10, 1.9f, 2.6f, 8, 0.4f, 16, 6); Solid(1045.4f, z - 1.6f, 1048.6f, z + 1.6f); }
            for (int i = 0; i < 16; i++) { Vector3 V3(float t, float r) => P(1047, 7.4f + Mathf.Sin(t) * r * 0.3f, -40 - Mathf.Cos(t) * r); float a = i * Mathf.PI / 16, b = a + Mathf.PI / 16; k.Tube(yellow, V3(a, 11), V3(b, 11), 0.22f, 6, false); k.Tube(yellow, V3(a, 11) + up * 2.2f, V3(b, 11) + up * 2.2f, 0.22f, 6, false); k.Quad(red, V3(a, 11), V3(a, 11) + up * 2.2f, V3(b, 11) + up * 2.2f, V3(b, 11), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(red, V3(b, 11), V3(b, 11) + up * 2.2f, V3(a, 11) + up * 2.2f, V3(a, 11), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (float y in new[] { 0f, 2.2f }) k.Box(bulbs, V3(a, 11) + up * y - Vector3.right * 0.26f, Vector3.one * 0.18f, 0, 0.5f); }
            Jet.Letters(L.Root, P(1046.5f, 11.6f, -40), 270, "TIVOLI LYCKAN", "#F4EEDF", 13, 1.2f);
            // A colored walk from the gate through the rides, booths and planted rounds along it.
            var walkA = EuroTex.Slabs("#C98A72"); var walkB = EuroTex.Slabs("#E8DDC8"); for (int i = 0; i < 38; i++) k.Ground(i % 2 == 0 ? walkA : walkB, L.R(1050 + i * 6, -46, 1056 + i * 6, -34), 0.03f, 0.5f); for (int i = 0; i < 18; i++) k.Ground(i % 2 == 0 ? walkA : walkB, L.R(1150 - 5, -46 - i * 6 - 6, 1150 + 5, -46 - i * 6), 0.03f, 0.5f);
            foreach (var (gx, gz) in new[] { (1080f, -78f), (1120f, -70f), (1180f, -84f), (1210f, -64f), (1250f, -76f), (1130f, -140f), (1185f, -140f), (1078f, 4f), (1135f, 6f), (1262f, -24f), (1075f, -118f), (1265f, -150f) }) { var g = P(gx, gz); k.Cyl(concrete, g, 4.4f, 0.55f, 20, false); k.Cyl(lawn, g + up * 0.45f, 4.1f, 0.05f, 20); Solid(gx - 3.6f, gz - 3.6f, gx + 3.6f, gz + 3.6f); Town.EuroTree(L, g + up * 0.5f, Town.EuroPlant.Linden, 9); for (int q = 0; q < 5; q++) { float a = q * 1.257f; Town.EuroTree(L, g + new Vector3(Mathf.Cos(a) * 2.8f, 0.5f, Mathf.Sin(a) * 2.8f), Town.EuroPlant.Flowers, 0.9f); Bench(null, g + new Vector3(Mathf.Cos(a) * 5.4f, 0, Mathf.Sin(a) * 5.4f), 90 - a * Mathf.Rad2Deg); } }
            for (int i = 0; i < 7; i++) { Stall(k, P(1172 + i * 12, -54), 180); Stall(k, P(1066 + i * 12, -26.5f), 0); }
            for (int i = 0; i < 6; i++) Stall(k, P(1062 + i * 9, -150), 0); for (int i = 0; i < 8; i++) { Lamp(null, P(1056 + i * 11, -44), false); Bench(null, P(1060 + i * 11, -36), 0); Town.EuroTree(L, P(1062 + i * 11, -46), Town.EuroPlant.Flowers, 1); }
            // Strings of colored bulbs across the way.
            for (int i = 0; i < 7; i++) for (int s = 0; s < 10; s++) { float x = 1056 + i * 11; Vector3 V3(float t) => P(x, 3.9f + (t * t - t) * 4 * -0.0f + 0.9f - 3.6f * t * (1 - t) * 0.4f, -44 + t * 9); k.Box(s % 2 == 0 ? bulbs : Shapes.Glow(Shapes.Hex(new[] { "#FF9A7A", "#9AD8FF", "#B8F0A0" }[s % 3])), V3((s + 0.5f) / 10), Vector3.one * 0.14f, 0, 0.5f, true, true); k.Tube(dark, V3(s / 10f), V3((s + 1) / 10f), 0.012f, 3, false); }
        }
    }
}
