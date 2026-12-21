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
                    if (cell.Overlaps(SlottetR) || cell.Overlaps(StortorgetR) || cell.Overlaps(KyrkanR)) continue;
                    float d = Mathf.Min(10, Mathf.Min(x1 - x0, z1 - z0) / 2 - 0.5f);
                    GamlaRow(x0, x1, z0, z0 + d, true, 2);
                    GamlaRow(x0, x1, z1 - d, z1, true, 0);
                    if (z1 - z0 > 2 * d + 3)
                    {
                        GamlaRow(z0 + d, z1 - d, x0, x0 + d, false, 3);
                        GamlaRow(z0 + d, z1 - d, x1 - d, x1, false, 1);
                    }
                    var k = K(cell.center.x, cell.center.y);
                    k.Ground(Look.Dirt(1), L.R(x0 + d, z0 + d, x1 - d, z1 - d), 0.01f, 0.2f);
                }
            // Lanterns hung over the lanes.
            foreach (var x in GXs) for (float z = -150; z < 75; z += 16) if (!SlottetR.Contains(new Vector2(x, z))) Lamp(K(x, z), P(x + 1.9f, z), true);
            // Stortorget: the well, café tables and the market stalls.
            var sq = StortorgetR;
            var kk = K(sq.center.x, sq.center.y);
            kk.Ground(EuroTex.Cobble("#8A847C"), L.R(sq.xMin, sq.yMin, sq.xMax, sq.yMax), 0.012f, 0.5f);
            var wc = P(sq.center.x, sq.center.y);
            kk.Cyl(stone, wc, 2.4f, 1.0f, 16, true);
            kk.Cyl(dark, wc + Vector3.up * 1.0f, 0.12f, 2.6f, 6, false);
            kk.Cyl(dark, wc + Vector3.up * 3.6f, 0.9f, 0.5f, 8, true, 0.5f, 0.05f);
            Solid(sq.center.x - 2.4f, sq.center.y - 2.4f, sq.center.x + 2.4f, sq.center.y + 2.4f);
            for (int t = 0; t < 6; t++) Cafe(kk, P(sq.xMin + 6 + t * 7.5f, sq.yMax - 5));
            for (int t = 0; t < 3; t++) Stall(kk, P(sq.xMin + 8 + t * 16, sq.yMin + 6), 0);
            Jet.Letters(L.Root, P(sq.center.x, 4.5f, sq.yMin - 0.2f), 180, "STORTORGET", "#2B2723", 10, 0.9f);
        }

        static void GamlaRow(float a, float b, float c, float e, bool alongX, int face)
        {
            float s = a;
            while (s < b - 3)
            {
                float w = R(4.5f, 7.5f);
                if (b - (s + w) < 4.5f) w = b - s;
                float t = s + w;
                var lot = alongX ? Rect.MinMaxRect(s, c, t, e) : Rect.MinMaxRect(c, s, e, t);
                GamlaHouse(lot, RI(4, 7), face, alongX);
                s = t;
            }
        }

        /// A tall narrow old-town house with its steep gable turned to the lane.
        static void GamlaHouse(Rect r, int floors, int face, bool alongX)
        {
            var k = K(r.center.x, r.center.y);
            string wall = GamlaWalls[RI(0, GamlaWalls.Length)];
            var bay = EuroTex.NordicBay(wall);
            var shop = EuroTex.ShopBay(wall, "#3A2E28");
            var plain = EuroTex.Stucco(wall);
            const float Storey = 3.1f;
            float h = floors * Storey;
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            int[] faceOf = { 2, 1, 0, 3 };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i]; var p1 = c[(i + 1) % 4];
                float len = (p1 - p0).magnitude;
                int bays = Mathf.Max(1, Mathf.RoundToInt(len / 2.6f));
                var sc = new Vector2(bays / len, 1 / Storey);
                bool street = faceOf[i] == face;
                Wall(k, street ? shop : bay, p0, p1, -0.4f, Storey, sc);
                Wall(k, bay, p0, p1, Storey, h, sc);
                if (street && rnd.NextDouble() < 0.4f)
                {
                    // A hanging shop sign on an iron bracket.
                    var dir = (p1 - p0).normalized; var outN = new Vector2(dir.y, -dir.x);
                    var at = p0 + dir * 0.8f + outN * 0.6f;
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    k.Box(dark, P(at.x, 3.5f, at.y), new Vector3(0.05f, 0.05f, 1.1f), yaw + 90, 0.5f);
                    k.Box(Shapes.Mat(Shapes.Hex(new[] { "#C9A227", "#7A2E2A", "#1E3A5F", "#2F5D46" }[RI(0, 4)]), 0.4f), P(at.x, 3.0f, at.y), new Vector3(0.04f, 0.7f, 0.8f), yaw + 90 + 90, 0.5f);
                }
            }
            // The gable: ridge running back from the lane.
            float front = alongX ? r.width : r.height, depth = alongX ? r.height : r.width;
            bool ridgeX = !alongX;
            var roofM = rnd.NextDouble() < 0.75f ? EuroTex.RoofTile("#9A4A34") : copper;
            k.Box(white, P(r.center.x, h + 0.1f, r.center.y), new Vector3(r.width + 0.2f, 0.2f, r.height + 0.2f), 0, 0.5f);
            k.Gable(roofM, plain, P(r.center.x, h + 0.2f, r.center.y), ridgeX ? r.width : r.height, ridgeX ? r.height : r.width, front * R(0.55f, 0.8f), ridgeX ? 0 : 90, 0.25f, 1f);
            if (rnd.NextDouble() < 0.5f) k.Block(brick, P(r.center.x, h + front * 0.4f, r.center.y), new Vector3(0.7f, 2.2f, 0.7f), 0, 0.5f);
        }

        static void Cafe(Kit k, Vector3 at)
        {
            k.Cyl(dark, at, 0.05f, 0.74f, 5, false);
            k.Cyl(white, at + Vector3.up * 0.72f, 0.42f, 0.04f, 10);
            for (int s = 0; s < 2; s++)
            {
                var o = new Vector3(s == 0 ? -0.65f : 0.65f, 0, 0);
                k.Block(wood, at + o, new Vector3(0.42f, 0.45f, 0.42f), 0, 0.5f);
                k.Block(wood, at + o * 1.3f + Vector3.up * 0.45f, new Vector3(0.06f, 0.45f, 0.42f), 0, 0.5f);
            }
            k.Cyl(white, at, 0.03f, 2.3f, 5, false);
            k.Cyl(Shapes.Mat(Shapes.Hex(new[] { "#F2EEE6", "#1E3A5F", "#7A2E2A" }[RI(0, 3)]), 0.1f), at + Vector3.up * 2.1f, 1.5f, 0.35f, 8, true, 0.5f, 0.05f);
        }

        /// A market stall with a striped awning and crates of produce.
        static void Stall(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            k.Box(wood, at + q * new Vector3(0, 0.45f, 0), new Vector3(3.2f, 0.9f, 1.4f), q, Vector2.one * 0.5f);
            for (int c = 0; c < 4; c++)
                k.Box(Shapes.Mat(Shapes.Hex(new[] { "#C8322E", "#E0B330", "#5C8A3E", "#E06A1B", "#7A3E8E" }[RI(0, 5)]), 0.1f), at + q * new Vector3(-1.2f + c * 0.8f, 0.98f, 0.1f), new Vector3(0.7f, 0.16f, 1.0f), q, Vector2.one * 0.5f);
            foreach (var x in new[] { -1.5f, 1.5f }) { k.Box(dark, at + q * new Vector3(x, 1.2f, -0.6f), new Vector3(0.06f, 2.4f, 0.06f), q, Vector2.one * 0.5f); k.Box(dark, at + q * new Vector3(x, 1.2f, 0.6f), new Vector3(0.06f, 2.4f, 0.06f), q, Vector2.one * 0.5f); }
            k.Box(Shapes.Mat(Shapes.Hex(new[] { "#F2F0EA", "#1E3A5F", "#2F5D46" }[RI(0, 3)]), 0.1f), at + q * new Vector3(0, 2.45f, 0), new Vector3(3.5f, 0.08f, 1.8f), q * Quaternion.Euler(-8, 0, 0), Vector2.one * 0.5f);
            var c0 = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            Solid(c0.x - 1.7f, c0.z - 0.8f, c0.x + 1.7f, c0.z + 0.8f);
        }

        // ---------- Slottet ----------

        static void Slottet()
        {
            var r = SlottetR;
            var k = K(r.center.x, r.center.y);
            var wallHex = "#C9B79A";
            var bay = EuroTex.NordicBay(wallHex);
            const float H = 20;
            // Outer walls and the courtyard walls.
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i]; var p1 = c[(i + 1) % 4]; float len = (p1 - p0).magnitude;
                Wall(k, granite, p0, p1, -0.5f, 3.2f, new Vector2(Mathf.Round(len / 4) / len, 1 / 3.2f));
                Wall(k, bay, p0, p1, 3.2f, H, new Vector2(Mathf.Round(len / 3.4f) / len, 1 / 4.2f));
            }
            var inner = Rect.MinMaxRect(r.xMin + 14, r.yMin + 10, r.xMax - 14, r.yMax - 10);
            var ci = new[] { new Vector2(inner.xMin, inner.yMin), new Vector2(inner.xMin, inner.yMax), new Vector2(inner.xMax, inner.yMax), new Vector2(inner.xMax, inner.yMin) };
            for (int i = 0; i < 4; i++) { var p0 = ci[i]; var p1 = ci[(i + 1) % 4]; float len = (p1 - p0).magnitude; Wall(k, bay, p0, p1, 0, H, new Vector2(Mathf.Round(len / 3.4f) / len, 1 / 4.2f)); }
            // Roof: a low copper roof behind a stone balustrade.
            foreach (var (a, b) in new[] { (r.yMin, inner.yMin), (inner.yMax, r.yMax) })
                k.Hip(copper, P(r.center.x, H + 0.3f, (a + b) / 2), r.width, b - a, 2.2f, 0, 0.2f, 1f);
            foreach (var (a, b) in new[] { (r.xMin, inner.xMin), (inner.xMax, r.xMax) })
                k.Hip(copper, P((a + b) / 2, H + 0.3f, r.center.y), b - a, inner.height, 2.2f, 0, 0.2f, 1f);
            k.Box(stone, P(r.center.x, H + 0.15f, r.center.y), new Vector3(r.width + 0.8f, 0.3f, r.height + 0.8f), 0, 0.5f);
            k.Box(stone, P(r.center.x, H + 0.8f, r.yMin - 0.2f), new Vector3(r.width + 0.8f, 1.0f, 0.3f), 0, 0.5f);
            k.Ground(EuroTex.Cobble("#9A948C"), L.R(inner.xMin, inner.yMin, inner.xMax, inner.yMax), 0.012f, 0.5f);
            // The south portal with columns, and the guards.
            var gate = P(r.center.x, r.yMin);
            for (int i = -2; i <= 2; i++) if (i != 0) k.Cyl(stone, gate + new Vector3(i * 2.4f, 0, -0.8f), 0.45f, 8, 12);
            k.Box(stone, gate + new Vector3(0, 8.6f, -0.8f), new Vector3(12, 1.2f, 1.6f), 0, 0.5f);
            k.Box(dark, gate + new Vector3(0, 2.4f, -0.05f), new Vector3(3.6f, 4.8f, 0.1f), 0, 0.5f);
            foreach (var x in new[] { -4.2f, 4.2f })
            {
                k.Block(Shapes.Mat(Shapes.Hex("#2E5E7E"), 0.3f), gate + new Vector3(x, 0, -2.2f), new Vector3(1.3f, 2.6f, 1.3f), 0, 0.5f);
                k.Cyl(copper, gate + new Vector3(x, 2.6f, -2.2f), 0.9f, 0.9f, 8, true, 0.5f, 0.05f);
            }
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            Jet.Letters(L.Root, P(r.center.x, 12.5f, r.yMin - 0.15f), 180, "SLOTTET", "#C9A227", 16, 1.6f);
            // A wide cobbled slope down to the quay on the north.
            K(r.center.x, 82).Ground(EuroTex.Cobble("#8A847C"), L.R(r.xMin, r.yMax, r.xMax, 80), 0.01f, 0.5f);
        }

        static void Storkyrkan()
        {
            var r = KyrkanR;
            var k = K(r.center.x, r.center.y);
            var wall = EuroTex.Stucco("#D9B48A");
            var body = Rect.MinMaxRect(r.xMin + 6, r.yMin + 14, r.xMax - 6, r.yMax - 4);
            var c = new[] { new Vector2(body.xMin, body.yMin), new Vector2(body.xMax, body.yMin), new Vector2(body.xMax, body.yMax), new Vector2(body.xMin, body.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, wall, p0, p1, -0.5f, 14, new Vector2(1 / 6f, 1 / 7f)); }
            k.Gable(copper, wall, P(body.center.x, 14, body.center.y), body.height, body.width, 8, 90, 0.4f, 1f);
            // Tall arched windows.
            for (float z = body.yMin + 6; z < body.yMax - 3; z += 7)
                foreach (var x in new[] { body.xMin - 0.05f, body.xMax + 0.05f }) k.Box(Shapes.Mat(Shapes.Hex("#3A4656"), 0.8f), P(x, 6.5f, z), new Vector3(0.06f, 7, 2.2f), 0, 0.5f);
            // The tower and its spire, with a gold ball on top.
            var tc = new Vector2(r.center.x, r.yMin + 7.5f);
            k.Block(wall, P(tc.x, -0.5f, tc.y), new Vector3(11, 46, 11), 0, 0.5f);
            k.Box(stone, P(tc.x, 45.6f, tc.y), new Vector3(11.8f, 0.8f, 11.8f), 0, 0.5f);
            k.Cyl(copper, P(tc.x, 46, tc.y), 5.2f, 8, 8, false, 0.5f, 3.2f);
            k.Cyl(copper, P(tc.x, 54, tc.y), 3.2f, 3, 8, true, 0.5f, 1.2f);
            k.Cyl(copper, P(tc.x, 57, tc.y), 1.2f, 14, 8, true, 0.5f, 0.05f);
            k.Dome(gold, P(tc.x, 71, tc.y), 0.5f, 1.0f, 8, 3);
            k.Box(dark, P(tc.x, 3, tc.y - 5.55f), new Vector3(2.8f, 5.6f, 0.1f), 0, 0.5f);
            Solid(body.xMin, body.yMin, body.xMax, body.yMax); Solid(tc.x - 5.5f, tc.y - 5.5f, tc.x + 5.5f, tc.y + 5.5f);
            Jet.Letters(L.Root, P(tc.x, 7.4f, tc.y - 5.6f), 180, "STORKYRKAN", "#2B2723", 7, 0.7f);
        }

        static void RiddaroChurch()
        {
            var r = Riddaro;
            var k = K(r.center.x, r.center.y);
            var body = Rect.MinMaxRect(-400, -80, -330, -20);
            var c = new[] { new Vector2(body.xMin, body.yMin), new Vector2(body.xMax, body.yMin), new Vector2(body.xMax, body.yMax), new Vector2(body.xMin, body.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, brick, p0, p1, -0.5f, 15, new Vector2(1 / 3f, 1 / 3f)); }
            k.Gable(copper, brick, P(body.center.x, 15, body.center.y), body.width, body.height, 9, 0, 0.4f, 1f);
            // The iron lattice spire.
            var t = new Vector2(-322, -50);
            k.Block(brick, P(t.x, -0.5f, t.y), new Vector3(12, 34, 12), 0, 0.5f);
            for (int s = 0; s < 8; s++)
            {
                float a = s * Mathf.PI / 4;
                k.Tube(dark, P(t.x + Mathf.Cos(a) * 5.4f, 33.5f, t.y + Mathf.Sin(a) * 5.4f), P(t.x + Mathf.Cos(a) * 0.2f, 78, t.y + Mathf.Sin(a) * 0.2f), 0.22f, 4, false);
            }
            for (float y = 38; y < 76; y += 4.5f) k.Ring(dark, P(t.x, y, t.y), 5.4f * (78 - y) / 44.5f, 0.25f, 8);
            Solid(body.xMin, body.yMin, body.xMax, body.yMax); Solid(t.x - 6, t.y - 6, t.x + 6, t.y + 6);
            // Two old palaces beside it.
            foreach (var pr in new[] { Rect.MinMaxRect(-412, 0, -360, 32), Rect.MinMaxRect(-412, -114, -360, -92) })
            {
                var kk = K(pr.center.x, pr.center.y);
                var cc = new[] { new Vector2(pr.xMin, pr.yMin), new Vector2(pr.xMax, pr.yMin), new Vector2(pr.xMax, pr.yMax), new Vector2(pr.xMin, pr.yMax) };
                var b2 = EuroTex.NordicBay("#E2CDA0");
                for (int i = 0; i < 4; i++) { var p0 = cc[i]; var p1 = cc[(i + 1) % 4]; float len = (p1 - p0).magnitude; Wall(kk, b2, p0, p1, -0.5f, 13, new Vector2(Mathf.Round(len / 3.4f) / len, 1 / 4.2f)); }
                kk.Hip(copper, P(pr.center.x, 13, pr.center.y), pr.width, pr.height, 5, 0, 0.3f, 1f);
                Solid(pr.xMin, pr.yMin, pr.xMax, pr.yMax);
            }
        }

        // ---------- Stadshuset ----------

        static void Stadshuset()
        {
            var r = Rect.MinMaxRect(-790, 72, -640, 140);
            var k = K(r.center.x, r.center.y);
            const float H = 26;
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, brick, p0, p1, -0.5f, H, new Vector2(1 / 3f, 1 / 3f)); }
            // Tall narrow windows in rows.
            for (float x = r.xMin + 4; x < r.xMax - 3; x += 5)
                for (int f = 0; f < 3; f++) { k.Box(Shapes.Mat(Shapes.Hex("#2D3846"), 0.85f), P(x, 6 + f * 7, r.yMax + 0.05f), new Vector3(1.4f, 4, 0.06f), 0, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#2D3846"), 0.85f), P(x, 6 + f * 7, r.yMin - 0.05f), new Vector3(1.4f, 4, 0.06f), 0, 0.5f); }
            k.Hip(copper, P(r.center.x, H, r.center.y), r.width, r.height, 5, 0, 0.3f, 1f);
            // The arcade facing the water on the south.
            for (float x = r.xMin + 3; x < r.xMax - 2; x += 6) k.Cyl(granite, P(x, 0, r.yMin - 3.5f), 0.6f, 6.5f, 10);
            k.Box(brick, P(r.center.x, 7.2f, r.yMin - 3.5f), new Vector3(r.width, 1.4f, 2), 0, 0.5f);
            // The tower: brick to 80 m, a copper lantern and a golden sun on a spire.
            var t = new Vector2(r.xMax - 10, r.yMin + 10);
            k.Block(brick, P(t.x, -0.5f, t.y), new Vector3(18, 80, 18), 0, 0.5f);
            for (int f = 0; f < 4; f++) k.Box(Shapes.Mat(Shapes.Hex("#2D3846"), 0.85f), P(t.x, 60 + f * 4, t.y - 9.05f), new Vector3(2.2f, 3, 0.06f), 0, 0.5f);
            k.Box(stone, P(t.x, 80, t.y), new Vector3(19.5f, 1, 19.5f), 0, 0.5f);
            k.Cyl(copper, P(t.x, 80.5f, t.y), 7.5f, 7, 8, false, 0.5f, 6.5f);
            k.Cyl(copper, P(t.x, 87.5f, t.y), 6.5f, 4, 8, true, 0.5f, 1.6f);
            k.Cyl(gold, P(t.x, 91.5f, t.y), 0.4f, 8, 6, true);
            k.Disc(gold, P(t.x, 101, t.y - 0.3f), 2.4f, 16);
            Solid(r.xMin, r.yMin - 4.5f, r.xMax, r.yMax); Solid(t.x - 9, t.y - 9, t.x + 9, t.y + 9);
            Jet.Letters(L.Root, P(r.center.x, 18, r.yMax + 0.2f), 0, "STADSHUSET", "#E9C46A", 22, 2f);
            // The garden on the tip of the point.
            K(-700, 64).Ground(lawn, L.R(-800, 60, -600, 68), 0.01f, 0.1f);
            for (float x = -790; x < -610; x += 14) Linden(K(x, 64), P(x, 64));
        }

        // ---------- Norrmalm sights ----------

        static void Centralen()
        {
            var r = Rect.MinMaxRect(10, 262, 190, 340);
            var k = K(r.center.x, r.center.y);
            var wall = EuroTex.Stone("#C9B28E");
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, wall, p0, p1, -0.5f, 18, new Vector2(1 / 6f, 1 / 6f)); }
            for (float x = r.xMin + 8; x < r.xMax - 6; x += 12)
                k.Box(Shapes.Mat(Shapes.Hex("#2D3846"), 0.85f), P(x, 8, r.yMin - 0.05f), new Vector3(6, 11, 0.06f), 0, 0.5f);
            k.Hip(tin, P(r.center.x, 18, r.center.y), r.width, r.height, 9, 0, 0.4f, 1f);
            // The big clock over the entrance and a glass canopy.
            k.Disc(white, P(r.center.x, 14.5f, r.yMin - 0.1f) + Vector3.zero, 2.2f, 20);
            k.Box(dark, P(r.center.x, 14.5f, r.yMin - 0.15f), new Vector3(0.12f, 1.8f, 0.05f), 0, 0.5f);
            k.Box(steel, P(r.center.x, 5.2f, r.yMin - 4), new Vector3(60, 0.3f, 8), 0, 0.5f);
            for (float x = r.center.x - 28; x <= r.center.x + 28; x += 14) k.Cyl(steel, P(x, 0, r.yMin - 7.6f), 0.2f, 5.2f, 8);
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            Jet.Letters(L.Root, P(r.center.x, 11, r.yMin - 0.2f), 180, "NORRHAMN CENTRAL", "#1E3A5F", 30, 1.8f);
            K(r.center.x, 256).Ground(slabs, L.R(r.xMin - 10, 254, r.xMax + 10, r.yMin), 0.02f, 0.5f);
        }

        static void Kungsparken()
        {
            var r = Rect.MinMaxRect(205, 160, 295, 445);
            var k = K(250, 300);
            k.Ground(lawn, L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.015f, 0.1f);
            k.Ground(EuroTex.Cobble("#9A948C"), L.R(240, r.yMin, 260, r.yMax), 0.02f, 0.5f);
            var blossom = Shapes.Mat(Shapes.Hex("#F2B8C6"), 0.08f);
            for (float z = r.yMin + 8; z < r.yMax - 4; z += 10)
                foreach (var x in new[] { 232f, 268f })
                {
                    k.Cyl(bark, P(x, z), 0.2f, 2.6f, 6, false);
                    k.Dome(blossom, P(x, 2.2f, z), 2.6f, 3.0f, 9, 3);
                }
            foreach (var z in new[] { 230f, 380f })
            {
                var c = P(250, z);
                k.Cyl(stone, c, 7, 0.7f, 20, false);
                k.Disc(water, c + Vector3.up * 0.55f, 6.6f, 20, 0.2f);
                k.Cyl(white, c, 0.4f, 3.5f, 8);
                Solid(243, z - 7, 257, z + 7);
            }
            for (int t = 0; t < 8; t++) Cafe(k, P(212 + (t % 2) * 6, 300 + t * 5));
            for (float z = r.yMin + 12; z < r.yMax; z += 24) { Bench(k, P(242, z), 90); Bench(k, P(258, z), 270); }
            k.Block(Shapes.Mat(Shapes.Hex("#3E4A3E"), 0.5f), P(250, 300), new Vector3(2.4f, 2.6f, 2.4f), 0, 0.5f);
            k.Block(Shapes.Mat(Shapes.Hex("#4C6B4E"), 0.7f), P(250, 2.6f, 300), new Vector3(1.0f, 3.4f, 1.0f), 0, 0.5f);
            Solid(248.8f, 298.8f, 251.2f, 301.2f);
            Jet.Letters(L.Root, P(250, 2.6f, r.yMin - 0.4f), 180, "KUNGSPARKEN", "#2F5D46", 10, 0.8f);
        }

        static void Torget()
        {
            var r = Rect.MinMaxRect(-195, 355, -105, 445);
            var k = K(r.center.x, r.center.y);
            k.Ground(EuroTex.Cobble("#8A847C"), L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.015f, 0.5f);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) Stall(k, P(-185 + i * 22, 370 + j * 14), 0);
            // Konserthuset: the blue concert hall with ten columns.
            var h = Rect.MinMaxRect(-195, 420, -105, 445);
            var blue = EuroTex.Stucco("#3E6FA8");
            var c = new[] { new Vector2(h.xMin, h.yMin), new Vector2(h.xMax, h.yMin), new Vector2(h.xMax, h.yMax), new Vector2(h.xMin, h.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, blue, p0, p1, -0.5f, 18, new Vector2(1 / 5f, 1 / 6f)); }
            for (int i = 0; i < 10; i++) k.Cyl(Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.3f), P(h.xMin + 9 + i * 8, h.yMin - 3), 0.8f, 14, 12);
            k.Box(Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.3f), P(h.center.x, 14.6f, h.yMin - 3), new Vector3(h.width - 6, 1.2f, 4), 0, 0.5f);
            k.Box(stone, P(h.center.x, 0.3f, h.yMin - 4), new Vector3(h.width - 4, 0.6f, 8), 0, 0.5f);
            k.Box(tin, P(h.center.x, 18.2f, h.center.y), new Vector3(h.width + 0.6f, 0.4f, h.height + 0.6f), 0, 0.5f);
            Solid(h.xMin, h.yMin - 5, h.xMax, h.yMax);
            Jet.Letters(L.Root, P(h.center.x, 16.2f, h.yMin - 5.1f), 180, "KONSERTHUSET", "#F2F0EA", 22, 1.4f);
        }

        static void Glastorget()
        {
            var r = Rect.MinMaxRect(105, 455, 195, 545);
            var k = K(r.center.x, r.center.y);
            // A black and white triangle pattern plaza and the glass obelisk.
            var blackM = Shapes.Mat(Shapes.Hex("#2A2A2E"), 0.3f); var whiteM = Shapes.Mat(Shapes.Hex("#E9E7E2"), 0.3f);
            for (float x = r.xMin; x < r.xMax; x += 6)
                for (float z = r.yMin; z < r.yMax; z += 6)
                {
                    bool flip = ((int)((x - r.xMin) / 6) + (int)((z - r.yMin) / 6)) % 2 == 0;
                    var a = P(x, 0.02f, z); var b = P(x, 0.02f, z + 6); var c = P(x + 6, 0.02f, z + 6); var d = P(x + 6, 0.02f, z);
                    k.Tri(flip ? blackM : whiteM, a, b, c, Vector2.zero, Vector2.up, Vector2.one);
                    k.Tri(flip ? whiteM : blackM, a, c, d, Vector2.zero, Vector2.one, Vector2.right);
                }
            var o = P(r.center.x, r.center.y);
            k.Cyl(Shapes.Mat(Shapes.Hex("#BFD8E6"), 0.95f), o, 2.4f, 34, 8, true, 0.5f, 1.4f);
            k.Cyl(Shapes.Glow(Shapes.Hex("#CFEFFF")), o + Vector3.up * 2, 1.0f, 30, 8, false, 0.5f, 0.8f);
            k.Cyl(stone, o, 7, 0.6f, 20, false);
            k.Disc(water, o + Vector3.up * 0.5f, 6.6f, 20, 0.2f);
            Solid(r.center.x - 7, r.center.y - 7, r.center.x + 7, r.center.y + 7);
            Jet.Letters(L.Root, P(r.center.x, 3.2f, r.yMin - 0.3f), 180, "GLASTORGET", "#2A2A2E", 9, 0.8f);
        }

        // ---------- The islands ----------

        static void SkeppsIsland()
        {
            var k = K(350, -40);
            foreach (var pr in new[] { Rect.MinMaxRect(320, -20, 380, 20), Rect.MinMaxRect(325, -120, 375, -80) })
            {
                var cc = new[] { new Vector2(pr.xMin, pr.yMin), new Vector2(pr.xMax, pr.yMin), new Vector2(pr.xMax, pr.yMax), new Vector2(pr.xMin, pr.yMax) };
                var b2 = EuroTex.NordicBay("#E8C468");
                for (int i = 0; i < 4; i++) { var p0 = cc[i]; var p1 = cc[(i + 1) % 4]; float len = (p1 - p0).magnitude; Wall(k, b2, p0, p1, -0.5f, 10, new Vector2(Mathf.Round(len / 3.4f) / len, 1 / 3.4f)); }
                k.Hip(Shapes.Mat(Shapes.Hex("#9A4A34"), 0.2f), P(pr.center.x, 10, pr.center.y), pr.width, pr.height, 4, 0, 0.4f, 1f);
                Solid(pr.xMin, pr.yMin, pr.xMax, pr.yMax);
            }
            // The white tall ship moored on the west quay (a hostel now).
            var hull = Shapes.Mat(Shapes.Hex("#F4F2EC"), 0.4f);
            var at = P(287, Town.OceanY, -40);
            k.Box(hull, at + Vector3.up * 1.6f, new Vector3(8, 4.6f, 54), 0, 0.5f);
            k.Box(wood, at + Vector3.up * 3.95f, new Vector3(7.6f, 0.12f, 52), 0, 0.5f);
            k.Box(hull, at + new Vector3(0, 4.6f, -22), new Vector3(7, 1.4f, 8), 0, 0.5f);
            k.Tube(wood, at + new Vector3(0, 3, 27), at + new Vector3(0, 7, 38), 0.3f, 6, true);
            foreach (var z in new[] { -14f, 4f, 20f })
            {
                k.Cyl(wood, at + new Vector3(0, 4, z), 0.35f, 30, 8, false, 0.5f, 0.15f);
                for (int y = 0; y < 3; y++) k.Box(wood, at + new Vector3(0, 12 + y * 7, z), new Vector3(13 - y * 3, 0.25f, 0.25f), 0, 0.5f);
            }
            Jet.Letters(L.Root, at + new Vector3(4.05f, 2.6f, 0), 90, "VINDROS", "#1E3A5F", 9, 1.1f);
        }

        static void DjuroPark()
        {
            var r = Djuro;
            // Oaks and paths across the park.
            for (int t = 0; t < 110; t++)
            {
                float x = R(r.xMin + 6, r.xMax - 6), z = R(r.yMin + 6, r.yMax - 6);
                if ((x > 470 && x < 640 && z < 95) || (x > 690 && x < 960 && z > -160 && z < 70) || (x > 1040 && z > -190 && z < 90)) continue;
                var k = K(x, z);
                k.Cyl(bark, P(x, z), 0.4f, 4.2f, 7, false);
                k.Dome(Shapes.Mat(Shapes.Hex(t % 2 == 0 ? "#577D3A" : "#668C44"), 0.08f), P(x, 3.2f, z), 4.4f, 5.4f, 10, 3);
                Solid(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f);
            }
            K(870, -190).Ground(EuroTex.Cobble("#9A948C"), L.R(r.xMin, -195, r.xMax, -185), 0.02f, 0.5f);
            K(870, 90).Ground(EuroTex.Cobble("#9A948C"), L.R(r.xMin, 85, r.xMax, 95), 0.02f, 0.5f);

            // Regalskeppet: the old warship in its dark museum hall, masts through the roof.
            {
                var hr = Rect.MinMaxRect(480, -160, 620, -80);
                var k = K(hr.center.x, hr.center.y);
                var c = new[] { new Vector2(hr.xMin, hr.yMin), new Vector2(hr.xMax, hr.yMin), new Vector2(hr.xMax, hr.yMax), new Vector2(hr.xMin, hr.yMax) };
                var walnut = EuroTex.Siding("#4A3A33");
                for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, walnut, p0, p1, -0.5f, 24, new Vector2(1 / 3f, 1 / 3f)); }
                k.Gable(copper, walnut, P(hr.center.x, 24, hr.center.y), hr.width, hr.height, 10, 0, 0.6f, 1f);
                foreach (var x in new[] { 520f, 552f, 584f }) { k.Cyl(wood, P(x, 30, -120), 0.5f, 28, 8, false, 0.5f, 0.2f); k.Box(wood, P(x, 46, -120), new Vector3(0.3f, 0.3f, 12), 0, 0.5f); }
                k.Box(glass, P(hr.center.x, 6, hr.yMax + 0.05f), new Vector3(30, 10, 0.1f), 0, 0.5f);
                Solid(hr.xMin, hr.yMin, hr.xMax, hr.yMax);
                Jet.Letters(L.Root, P(hr.center.x, 14, hr.yMax + 0.2f), 0, "REGALSKEPPET", "#E9C46A", 26, 2f);
            }
            // The castle-like Nordic museum.
            {
                var mr = Rect.MinMaxRect(500, 10, 640, 80);
                var k = K(mr.center.x, mr.center.y);
                var sandstone = EuroTex.NordicBay("#C9B28E");
                var c = new[] { new Vector2(mr.xMin, mr.yMin), new Vector2(mr.xMax, mr.yMin), new Vector2(mr.xMax, mr.yMax), new Vector2(mr.xMin, mr.yMax) };
                for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; float len = (p1 - p0).magnitude; Wall(k, sandstone, p0, p1, -0.5f, 22, new Vector2(Mathf.Round(len / 3.4f) / len, 1 / 4.4f)); }
                k.Gable(copper, EuroTex.Stucco("#C9B28E"), P(mr.center.x, 22, mr.center.y), mr.width, mr.height, 12, 0, 0.4f, 1f);
                foreach (var x in new[] { mr.xMin + 6, mr.center.x, mr.xMax - 6 })
                {
                    k.Block(EuroTex.Stucco("#C9B28E"), P(x, -0.5f, mr.yMin + 2), new Vector3(10, 36, 8), 0, 0.5f);
                    k.Cyl(copper, P(x, 35.5f, mr.yMin + 2), 5, 9, 4, true, 0.5f, 0.05f);
                }
                Solid(mr.xMin, mr.yMin - 2, mr.xMax, mr.yMax);
            }
            // Gamlegård: the open-air museum of old red cottages, a windmill and a bell tower.
            {
                var white2 = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f);
                var turf = Shapes.Mat(Shapes.Hex("#5F7F3A"), 0.05f);
                int n = 0;
                for (float x = 705; x < 950; x += 34)
                    for (float z = -145; z < 60; z += 30)
                    {
                        if (rnd.NextDouble() < 0.3f) continue;
                        float w = R(8, 12), d = R(6, 8);
                        var k = K(x, z);
                        var hr = Rect.MinMaxRect(x, z, x + w, z + d);
                        var c = new[] { new Vector2(hr.xMin, hr.yMin), new Vector2(hr.xMax, hr.yMin), new Vector2(hr.xMax, hr.yMax), new Vector2(hr.xMin, hr.yMax) };
                        for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, falu, p0, p1, -0.3f, 3.2f, new Vector2(1 / 2f, 1 / 3.2f)); }
                        k.Gable(n % 3 == 0 ? turf : Shapes.Mat(Shapes.Hex("#6B3A2C"), 0.2f), falu, P(hr.center.x, 3.2f, hr.center.y), w, d, 2.6f, 0, 0.4f, 1f);
                        // White window frames and corner boards.
                        k.Box(white2, P(hr.center.x - w * 0.25f, 1.7f, hr.yMin - 0.05f), new Vector3(1.0f, 1.1f, 0.06f), 0, 0.5f);
                        k.Box(white2, P(hr.center.x + w * 0.25f, 1.7f, hr.yMin - 0.05f), new Vector3(1.0f, 1.1f, 0.06f), 0, 0.5f);
                        k.Box(Shapes.Mat(Shapes.Hex("#3A4656"), 0.8f), P(hr.center.x - w * 0.25f, 1.7f, hr.yMin - 0.08f), new Vector3(0.8f, 0.9f, 0.04f), 0, 0.5f);
                        k.Box(Shapes.Mat(Shapes.Hex("#3A4656"), 0.8f), P(hr.center.x + w * 0.25f, 1.7f, hr.yMin - 0.08f), new Vector3(0.8f, 0.9f, 0.04f), 0, 0.5f);
                        foreach (var cx in new[] { hr.xMin, hr.xMax }) foreach (var cz in new[] { hr.yMin, hr.yMax }) k.Box(white2, P(cx, 1.5f, cz), new Vector3(0.2f, 3.0f, 0.2f), 0, 0.5f);
                        Solid(hr.xMin, hr.yMin, hr.xMax, hr.yMax);
                        n++;
                    }
                // The windmill.
                var mk = K(930, 50); var m = P(930, 50);
                mk.Cyl(wood, m, 3.2f, 9, 8, false, 0.5f, 2.2f);
                mk.Cyl(Shapes.Mat(Shapes.Hex("#6B3A2C"), 0.2f), m + Vector3.up * 9, 2.6f, 3, 8, true, 0.5f, 0.3f);
                for (int s = 0; s < 4; s++)
                {
                    float a = s * Mathf.PI / 2 + 0.4f;
                    var hub = m + new Vector3(0, 10, -2.8f);
                    mk.Box(white2, hub + new Vector3(Mathf.Cos(a) * 4.5f, Mathf.Sin(a) * 4.5f, 0), new Vector3(1.4f, 9, 0.1f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90), Vector2.one * 0.5f);
                }
                Solid(926.5f, 46.5f, 933.5f, 53.5f);
                Jet.Letters(L.Root, P(820, 3.4f, -162), 180, "GAMLEGÅRD", "#8E2A20", 10, 0.9f);
            }
            // Tivoli Lyckan: the ferris wheel, a drop tower, a carousel and a little coaster.
            {
                var k = K(1160, -50);
                k.Ground(EuroTex.Slabs("#B9B2A6"), L.R(1045, -185, 1290, 85), 0.02f, 0.5f);
                var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#E0B330"), 0.5f);
                var bulbs = Shapes.Glow(Shapes.Hex("#FFE7A8"));
                // Ferris wheel.
                var wc = P(1100, 26, 40);
                for (int s = 0; s < 16; s++)
                {
                    float a = s * Mathf.PI * 2 / 16, b = (s + 1) * Mathf.PI * 2 / 16;
                    var pa = wc + new Vector3(Mathf.Cos(a) * 22, Mathf.Sin(a) * 22, 0); var pb = wc + new Vector3(Mathf.Cos(b) * 22, Mathf.Sin(b) * 22, 0);
                    k.Tube(steel, pa, pb, 0.3f, 6, false);
                    k.Tube(steel, wc, pa, 0.15f, 4, false);
                    k.Box(s % 2 == 0 ? red : yellow, pa + Vector3.down * 1.4f, new Vector3(2.2f, 2.0f, 2.2f), 0, 0.5f);
                    k.Box(bulbs, pa, new Vector3(0.4f, 0.4f, 0.4f), 0, 0.5f);
                }
                k.Tube(steel, P(1090, 0, 40), wc, 0.6f, 8, false); k.Tube(steel, P(1110, 0, 40), wc, 0.6f, 8, false);
                Solid(1088, 37, 1112, 43);
                // Drop tower.
                var dt = P(1230, 0, -120);
                k.Cyl(steel, dt, 2.2f, 80, 10, true);
                k.Ring(red, dt + Vector3.up * 30, 3.6f, 3, 12);
                k.Box(bulbs, dt + Vector3.up * 80.5f, new Vector3(1.2f, 1, 1.2f), 0, 0.5f);
                Solid(1226, -124, 1234, -116);
                // Carousel.
                var cr = P(1150, 0, -100);
                k.Cyl(Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f), cr, 9, 0.6f, 20, true);
                k.Cyl(steel, cr, 0.6f, 6, 10);
                k.Cyl(red, cr + Vector3.up * 5.2f, 9.6f, 2.2f, 20, true, 0.5f, 0.6f);
                for (int s = 0; s < 12; s++) { float a = s * Mathf.PI / 6; var hp = cr + new Vector3(Mathf.Cos(a) * 7, 0.6f, Mathf.Sin(a) * 7); k.Cyl(gold, hp, 0.06f, 4.6f, 5, false); k.Box(white, hp + Vector3.up * 1.4f, new Vector3(0.5f, 0.9f, 1.4f), a * Mathf.Rad2Deg, 0.5f); }
                Solid(1141, -109, 1159, -91);
                // The coaster: a steel loop of track on legs.
                for (int s = 0; s < 40; s++)
                {
                    float a = s * Mathf.PI * 2 / 40, b = (s + 1) * Mathf.PI * 2 / 40;
                    float h0 = 8 + 6 * Mathf.Sin(a * 3), h1 = 8 + 6 * Mathf.Sin(b * 3);
                    var pa = P(1200 + Mathf.Cos(a) * 60, h0, 10 + Mathf.Sin(a) * 50); var pb = P(1200 + Mathf.Cos(b) * 60, h1, 10 + Mathf.Sin(b) * 50);
                    k.Tube(red, pa, pb, 0.35f, 6, false);
                    if (s % 2 == 0) k.Tube(steel, new Vector3(pa.x, L.Origin.y * 0 + 0, pa.z), pa, 0.18f, 4, false);
                }
                // The gate.
                k.Box(red, P(1047, 4, -50), new Vector3(1.2f, 8, 1.2f), 0, 0.5f);
                k.Box(red, P(1047, 4, -30), new Vector3(1.2f, 8, 1.2f), 0, 0.5f);
                k.Box(yellow, P(1047, 8.6f, -40), new Vector3(1.4f, 1.6f, 22), 0, 0.5f);
                Jet.Letters(L.Root, P(1046.2f, 8.6f, -40), 270, "TIVOLI LYCKAN", "#C8322E", 20, 1.3f);
            }
        }

        static void SoderSights()
        {
            // Utsikten: the lookout at the cliff edge, with railings and benches over the city.
            var k = K(-312, -430);
            k.Ground(EuroTex.Slabs("#B9B2A6"), L.R(-372, -515, -253, -421), SoderH + 0.02f, 0.5f);
            k.Box(dark, P(-312, SoderH + 0.55f, -404), new Vector3(118, 1.1f, 0.1f), 0, 0.5f);
            for (int b = 0; b < 8; b++) Bench(k, P(-360 + b * 14, SoderH, -410), 180);
            Solid(-372, -405, -253, -403);
            for (int t = 0; t < 10; t++) Linden(K(-370 + t * 13, -505), P(-370 + t * 13, SoderH, -505));
            Jet.Letters(L.Root, P(-312, SoderH + 2.8f, -516), 0, "UTSIKTEN", "#2F5D46", 8, 0.8f);
            // Södra Arenan: the big white dome.
            var ak = K(500, -910);
            var dome = Shapes.Mat(Shapes.Hex("#EEF0F2"), 0.6f);
            ak.Ground(concrete, L.R(378, -1005, 622, -815), SoderH + 0.02f, 0.2f);
            ak.Dome(dome, P(500, SoderH - 6, -910), 56, 62, 28, 10);
            for (int s = 0; s < 14; s++) { float a = s * Mathf.PI * 2 / 14; ak.Ring(Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.6f), P(500, SoderH - 6 + 8 + s * 3.5f, -910), Mathf.Sqrt(Mathf.Max(1, 56 * 56 * (1 - Mathf.Pow((8 + s * 3.5f) / 62f, 2)))), 0.3f, 28); }
            Solid(452, -958, 548, -862);
            Jet.Letters(L.Root, P(500, SoderH + 12, -855), 0, "SÖDRA ARENAN", "#1E3A5F", 30, 2.6f);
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

        // ---------- The forests around town (more in the lake country) ----------

        static IEnumerator Wilds()
        {
            int n = 0;
            // Spruce and birch forest in the southwest around the airport and its road.
            for (float x = -2990; x < -1410; x += 22)
                for (float z = -1490; z < -270; z += 22)
                {
                    float px = x + R(-8, 8), pz = z + R(-8, 8);
                    if (px > -2780 && px < -1620 && pz > -1290 && pz < -920) continue;      // the airport
                    if (Mathf.Abs(px + 2150) < 14 && pz > -1000) continue;                  // the airport road
                    if (pz > -292 && px > -2160) continue;                                  // the lakeshore road
                    var k = K(px, pz);
                    if (rnd.NextDouble() < 0.7f) Spruce(k, P(px, pz), R(0.9f, 1.5f)); else Birch(k, P(px, pz), R(0.9f, 1.3f));
                    Solid(px - 0.4f, pz - 0.4f, px + 0.4f, pz + 0.4f);
                    if (++n % 400 == 0) yield return null;
                }
            // The mainland past the city's edge: forest and red houses.
            for (float x = -2990; x < 2990; x += 26)
                for (float z = 160; z < 1490; z += 26)
                {
                    if (x > NX0 - 30 && x < NX1 + 30 && z < NZ1 + 30) continue;
                    if (StadsTip.Contains(new Vector2(x, z))) continue;
                    float px = x + R(-9, 9), pz = z + R(-9, 9);
                    var k = K(px, pz);
                    if (rnd.NextDouble() < 0.012f)
                    {
                        var hr = Rect.MinMaxRect(px - 5, pz - 4, px + 5, pz + 4);
                        var c = new[] { new Vector2(hr.xMin, hr.yMin), new Vector2(hr.xMax, hr.yMin), new Vector2(hr.xMax, hr.yMax), new Vector2(hr.xMin, hr.yMax) };
                        for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, falu, p0, p1, -0.3f, 5.2f, new Vector2(1 / 2f, 1 / 3.2f)); }
                        k.Gable(Shapes.Mat(Shapes.Hex("#2B2B2E"), 0.3f), falu, P(px, 5.2f, pz), 10, 8, 3.2f, 0, 0.4f, 1f);
                        Solid(hr.xMin, hr.yMin, hr.xMax, hr.yMax);
                        continue;
                    }
                    if (rnd.NextDouble() < 0.75f) Spruce(k, P(px, pz), R(0.9f, 1.4f)); else Birch(k, P(px, pz), R(0.9f, 1.3f));
                    Solid(px - 0.4f, pz - 0.4f, px + 0.4f, pz + 0.4f);
                    if (++n % 400 == 0) yield return null;
                }
        }
    }
}
