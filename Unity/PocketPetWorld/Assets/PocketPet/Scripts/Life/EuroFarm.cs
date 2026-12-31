using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What stands along the country roads up north: farms with their barns, fields and cows, red cottages in
    /// their gardens, a white church, log piles, tents and caravans, benches for a break.
    public partial class Town
    {
        /// A spot by a road, measured from its own middle: x along the road, z away from it (the road is at -z).
        /// turn 0 has the road to the south, 1 west, 2 north, 3 east.
        public struct EuroSite
        {
            public Abroad.Land L; public float X, Z; public int Turn; public Func<float, float, Kit> K;
            public Vector2 At(float x, float z) => Turn == 0 ? new Vector2(X + x, Z + z) : Turn == 1 ? new Vector2(X + z, Z - x) : Turn == 2 ? new Vector2(X - x, Z - z) : new Vector2(X - z, Z + x);
            public Vector3 P(float x, float z, float y = 0) { var q = At(x, z); return L.W(q.x, y, q.y); }
            public Rect Box(float x0, float z0, float x1, float z1) { var a = At(x0, z0); var b = At(x1, z1); return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)); }
            /// Which way (degrees) something faces that looks along `yaw` here (0 is away from the road).
            public float Yaw(float yaw) => Turn * 90 + yaw;
            /// The side of a house (0 S, 1 N, 2 W, 3 E) that looks the way side s does here (0 at the road).
            public int Side(int s) { int[] round = { 0, 2, 1, 3 }; int i = s == 0 ? 0 : s == 2 ? 1 : s == 1 ? 2 : 3; return round[(i + Turn) % 4]; }
            public void Solid(float x0, float z0, float x1, float z1) { var r = Box(x0, z0, x1, z1); L.Solid(L.R(r.xMin, r.yMin, r.xMax, r.yMax)); }
            /// Ground of its own, cut up by the tiles it crosses.
            public void Ground(Material m, float x0, float z0, float x1, float z1, float y, float uv)
            {
                var r = Box(x0, z0, x1, z1); const float T = Abroad.TileSize;
                for (float x = Mathf.Floor(r.xMin / T) * T; x < r.xMax; x += T)
                    for (float z = Mathf.Floor(r.yMin / T) * T; z < r.yMax; z += T)
                    {
                        var q = Rect.MinMaxRect(Mathf.Max(x, r.xMin), Mathf.Max(z, r.yMin), Mathf.Min(x + T, r.xMax), Mathf.Min(z + T, r.yMax));
                        if (q.width > 0.05f && q.height > 0.05f) K(q.center.x, q.center.y).Ground(m, L.R(q.xMin, q.yMin, q.xMax, q.yMax), y, uv);
                    }
            }
        }

        static Material YardStone => Surf.Get("gravel", "#B9A98A", 1, true) ?? Pt("#B9A98A", 0.05f);

        // ---------- A cottage in its garden ----------

        /// 26 m along the road, 30 m deep, a drive down to the road's edge `road` m in front of the middle.
        public static void EuroHomestead(EuroSite s, float road, int seed)
        {
            var l = s.L; string[] walls = { "#8E2A20", "#8E2A20", "#D9B457", "#8E2A20", "#E8E2D2", "#7E241C", "#5E7A8A" }; string wall = walls[seed % walls.Length]; int e = seed % 2 == 0 ? 1 : -1;
            EuroCottage(l, s.Box(-5 - seed % 3 * 0.5f, 0, 5 + seed % 3 * 0.5f, 7.4f), 0, s.Side(0), wall, 1 + seed / 2 % 2, 1 + seed % 2, seed, false);
            // A shed or a garage at the end of the drive.
            EuroCottage(l, s.Box(e > 0 ? 8 : -13, 5, e > 0 ? 13 : -8, 11), 0, s.Side(0), wall == "#D9B457" ? "#8E2A20" : wall, 1, 0, seed + 3, false);
            s.Ground(YardStone, e > 0 ? 8.6f : -12, -road, e > 0 ? 12 : -8.6f, 5, 0.035f, 0.5f); s.Ground(Surf.Get("slabs", "#B7AEA0") ?? YardStone, -0.7f, -9.6f, 0.7f, -1.4f, 0.045f, 0.5f);
            if (seed % 3 != 1) { EuroCar(l, s.P(e * 10.3f, -1.5f, 0.02f), s.Yaw(seed % 2 * 180), seed % 2); s.Solid(e * 10.3f - 0.9f, -3.6f, e * 10.3f + 0.9f, 0.6f); }
            // The front garden: a picket fence with a gap for the path, flowers under the windows, apple trees and birches.
            foreach (var (a, b) in e > 0 ? new[] { (-12f, -0.9f), (0.9f, 8f) } : new[] { (-8f, -0.9f), (0.9f, 12f) }) EuroFence(l, s.P(a, -9.8f), s.P(b, -9.8f), "#F2F0EA", false);
            foreach (int f in new[] { -1, 1 }) for (int i = 0; i < 2; i++) EuroTree(l, s.P(f * (2.6f + i * 1.3f), -0.7f), i % 2 == 0 ? EuroPlant.Flowers : EuroPlant.Bush, 0.8f + i * 0.2f);
            EuroTree(l, s.P(-e * 9.5f, -5.5f), EuroPlant.Birch, 9 + seed % 4); EuroTree(l, s.P(-e * 10.5f, 9), EuroPlant.Linden, 6.5f); EuroTree(l, s.P(e * 3, 13), EuroPlant.Birch, 11); EuroTree(l, s.P(-e * 3.5f, 14), EuroPlant.Linden, 5);
            for (int i = 0; i < 5; i++) EuroTree(l, s.P(-e * 12.3f, -7 + i * 2.6f), EuroPlant.Bush, 1.3f);
            if (seed % 4 < 2) EuroFlag(l, s.P(-e * 7, -6.2f));
            // Something different behind each: a trampoline, a wash line, a greenhouse, a potato patch.
            var at = s.P(-e * 7.5f, 12.5f); float yaw = s.Yaw(0); int what = seed % 4;
            EuroThing(l, at, 3, 2.4f, (k, p) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y, z); var steel = Pt("#AEB4BA", 0.7f); var up = Vector3.up;
                if (what == 0) { k.Cyl(Pt("#17181B", 0.2f), p + up * 0.78f, 1.7f, 0.03f, 20); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = a + Mathf.PI / 10; k.Tube(Pt("#2D6FB8", 0.3f), A(Mathf.Cos(a) * 1.8f, 0.8f, Mathf.Sin(a) * 1.8f), A(Mathf.Cos(b) * 1.8f, 0.8f, Mathf.Sin(b) * 1.8f), 0.09f, 5, false); if (i % 4 == 0) k.Tube(steel, A(Mathf.Cos(a) * 1.8f, 0, Mathf.Sin(a) * 1.8f), A(Mathf.Cos(a) * 1.8f, 0.8f, Mathf.Sin(a) * 1.8f), 0.03f, 5); } }
                else if (what == 1)
                {
                    foreach (int f in new[] { -1, 1 }) { k.Cyl(steel, A(f * 2.4f, 0, 0), 0.035f, 2, 6); k.Tube(steel, A(f * 2.4f, 1.95f, -0.5f), A(f * 2.4f, 1.95f, 0.5f), 0.025f, 5); }
                    string[] cloth = { "#F2F0EA", "#7FA8C9", "#F2F0EA", "#D9705E", "#E3C689", "#F2F0EA" }; foreach (int f in new[] { -1, 1 }) { k.Tube(steel, A(-2.4f, 1.95f, f * 0.45f), A(2.4f, 1.95f, f * 0.45f), 0.008f, 3, false); for (int i = 0; i < 5; i++) k.Box(Pt(cloth[(i + f + 2) % 6], 0.05f), A(-1.8f + i * 0.9f, 1.95f - 0.4f - i % 2 * 0.12f, f * 0.45f), V(0.72f, 0.8f + i % 2 * 0.24f, 0.015f), q, Vector2.one, true, true); }
                }
                else if (what == 2)
                {
                    var pane = Pt("#BFD8DC", 0.9f); var frame = Pt("#F2F0EA", 0.4f); k.Box(YardStone, p + up * 0.1f, V(3, 0.2f, 2.2f), q, Vector2.one * 0.5f, true, true); k.Box(pane, p + up * 1, V(2.9f, 1.6f, 2.1f), q, Vector2.one, true, true); k.Gable(pane, pane, p + up * 1.8f, 2.9f, 2.1f, 0.7f, yaw, 0.02f);
                    for (int i = 0; i <= 4; i++) foreach (int f in new[] { -1, 1 }) k.Box(frame, A(-1.45f + i * 0.725f, 1, f * 1.06f), V(0.05f, 1.6f, 0.03f), q, Vector2.one, true, true);
                }
                else { k.Box(Pt("#5B4634", 0.03f), p + up * 0.03f, V(5, 0.06f, 4), q, Vector2.one, true, false); for (int r = 0; r < 4; r++) for (int i = 0; i < 9; i++) k.Dome(Pt(i % 2 == 0 ? "#5E8A3E" : "#4E7A34", 0.08f), A(-2.1f + i * 0.52f, 0.05f, -1.5f + r), 0.24f, 0.3f, 6, 2); }
            });
            EuroMailbox(l, s.P(e * 13, -road + 1.4f), s.Yaw(180), seed);
        }

        public static void EuroMailbox(Abroad.Land l, Vector3 at, float yaw, int seed) => EuroThing(l, at, 0.5f, 1.4f, (k, p) =>
        {
            var q = Quaternion.Euler(0, yaw, 0); var c = Pt(new[] { "#1F5FA8", "#2F5F3E", "#8E2A20", "#2A2C30" }[seed % 4], 0.5f); k.Cyl(Look.Wood("#6E5B48"), p, 0.05f, 1.05f, 6); k.Box(c, p + V(0, 1.2f, 0), V(0.4f, 0.32f, 0.26f), q, Vector2.one, true, true); k.Box(c, p + V(0, 1.38f, 0) + q * V(0, 0, 0.02f), V(0.44f, 0.03f, 0.34f), q * Quaternion.Euler(12, 0, 0), Vector2.one, true, true); k.Box(Pt("#F4F1EA", 0.3f), p + V(0, 1.2f, 0) + q * V(0, 0, 0.135f), V(0.22f, 0.08f, 0.01f), q, Vector2.one, true, true);
        });

        /// The blue flag with its yellow cross on a white pole.
        public static void EuroFlag(Abroad.Land l, Vector3 at)
        {
            l.Solid(new Rect(at.x - 0.15f, at.z - 0.15f, 0.3f, 0.3f));
            EuroThing(l, at, 2.6f, 10, (k, p) =>
            {
                var up = Vector3.up; var pole = Pt("#F4F3EE", 0.5f); k.Cyl(pole, p, 0.09f, 9, 8, true, 0.5f, 0.05f); k.Dome(Pt("#D9B24A", 0.85f), p + up * 9, 0.1f, 0.16f, 7, 2); var blue = Pt("#1F5FA8", 0.15f); var gold = Pt("#F2C62E", 0.15f);
                Vector3 W(float t, float y) => p + V(0.06f + t * 2.4f, 7.2f + y - t * t * 0.25f, Mathf.Sin(t * 6) * 0.16f * t);
                for (int i = 0; i < 16; i++) for (int j = 0; j < 5; j++)
                {
                    float a = i / 16f, b = (i + 1) / 16f; float[] h = { 0, 0.3f, 0.6f, 0.9f, 1.2f, 1.5f }; float y0 = h[j], y1 = h[j + 1]; var m = i == 5 || i == 6 || j == 2 ? gold : blue; Vector2 z = Vector2.zero;
                    k.Quad(m, W(a, y0), W(a, y1), W(b, y1), W(b, y0), z, z, z, z); k.Quad(m, W(b, y0), W(b, y1), W(a, y1), W(a, y0), z, z, z, z);
                }
            });
        }

        // ---------- A farm ----------

        /// 80 m along the road, `deep` m behind the yard for the field. field 0 hay in bales, 1 cows, 2 potatoes.
        public static void EuroFarm(EuroSite s, float road, float deep, int field, int seed)
        {
            var l = s.L; var up = Vector3.up;
            EuroCottage(l, s.Box(-20, 8, -8, 16), 0, s.Side(0), seed % 3 == 0 ? "#E3C46E" : "#8E2A20", 2, 2, seed, false);
            EuroCottage(l, s.Box(-32, -4, -26, 4), 0, s.Side(3), "#8E2A20", 1, 0, seed + 1, false);
            EuroBarn(s, 10, 2, 32, 14, seed);
            s.Ground(YardStone, -24, -10, 34, 8, 0.03f, 0.5f); s.Ground(YardStone, 8, 8, 34, 16, 0.03f, 0.5f); s.Ground(YardStone, -3, -road, 3, -10, 0.035f, 0.5f);
            EuroFlag(l, s.P(-5, 11)); EuroCar(l, s.P(-20, -4, 0.02f), s.Yaw(90), 1); s.Solid(-22.2f, -5, -17.8f, -3); EuroTractor(l, s.P(16, -4, 0.02f), s.Yaw(70 + seed % 40), seed); s.Solid(14.4f, -5.6f, 17.6f, -2.4f);
            EuroMailbox(l, s.P(4.2f, -road + 1.4f), s.Yaw(180), seed);
            for (int i = 0; i < 5; i++) EuroTree(l, s.P(-23 + i * 4.4f, 5.6f), i % 2 == 0 ? EuroPlant.Flowers : EuroPlant.Bush, 1);
            EuroTree(l, s.P(-24, 14), EuroPlant.Birch, 12); EuroTree(l, s.P(-5, 19), EuroPlant.Linden, 11); EuroTree(l, s.P(-36, -8), EuroPlant.Birch, 11); EuroTree(l, s.P(37, -7), EuroPlant.Linden, 12); EuroTree(l, s.P(-30, 12), EuroPlant.Linden, 6);
            // An avenue of birches along the drive.
            for (float z = -13; z > -road + 4; z -= 7) foreach (int e in new[] { -1, 1 }) EuroTree(l, s.P(e * 5, z), EuroPlant.Birch, 9 + (int)(-z) % 3);
            // Firewood under a little roof, and a stack of bales in white wrapping by the barn.
            var wood = s.P(-29, 9); float yw = s.Yaw(90);
            EuroThing(l, wood, 3, 2, (k, p) =>
            {
                var q = Quaternion.Euler(0, yw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y, z); var post = Look.Wood("#6E5B48");
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(post, A(e * 2.3f, 0.9f, f * 0.45f), V(0.1f, 1.8f, 0.1f), q, Vector2.one); k.Box(Pt("#3A3D40", 0.4f), A(0, 1.86f, 0), V(5.1f, 0.05f, 1.4f), q * Quaternion.Euler(9, 0, 0), Vector2.one, true, true); k.Box(Pt("#8A6A48", 0.1f), A(0, 0.72f, 0), V(4.4f, 1.36f, 0.7f), q, Vector2.one);
            }, (k, p) => { var q = Quaternion.Euler(0, yw, 0); for (int r = 0; r < 9; r++) for (int i = 0; i < 29; i++) { var c = p + q * V(-2.13f + i * 0.152f + r % 2 * 0.07f, 0.12f + r * 0.148f, 0); var o = q * V(0, 0, 0.39f + (i * 7 + r) % 4 * 0.012f); k.Tube((i + r) % 3 == 0 ? Pt("#E0C598", 0.1f) : Pt("#D2B07E", 0.1f), c - o, c + o, 0.072f, 6); } });
            s.Solid(-29.6f, 6.6f, -28.4f, 11.4f);
            for (int i = 0; i < 9; i++) { var b = s.P(37 + i % 3 * 1.35f, 6 + i / 3 * 1.35f, 0); EuroBale(l, b, s.Yaw(0), true); } s.Solid(36.3f, 5.3f, 40.4f, 9.4f);

            // The field behind.
            float z0 = 22, z1 = z0 + deep, x0 = -40, x1 = 40;
            if (field == 0)
            {
                s.Ground(Surf.Get("grass", "#B3AE5E", 1, true) ?? Pt("#B3AE5E", 0.05f), x0, z0, x1, z1, 0.02f, 0.1f); int n = 0;
                for (float z = z0 + 8; z < z1 - 5; z += 13) for (float x = x0 + 8 + n % 2 * 6; x < x1 - 5; x += 15, n++) if ((n * 7 + seed) % 5 != 0) { float bx = x + n * 5 % 4, bz = z + n * 3 % 5; EuroBale(l, s.P(bx, bz), s.Yaw(n * 47), n % 6 == 0); s.Solid(bx - 0.6f, bz - 0.6f, bx + 0.6f, bz + 0.6f); }
                // The rows the hay was raked in.
                for (float x = x0 + 4; x < x1 - 2; x += 8) for (float z = z0; z < z1 - 1; z += 20) { var c = s.P(x, z + 10); float yaw = s.Yaw(0); EuroSwap(l, c, 10, 0.3f, null, (k, p) => { for (int i = 0; i < 9; i++) k.Dome(Pt("#C9B766", 0.04f), p + Quaternion.Euler(0, yaw, 0) * V(i % 3 * 0.2f, 0, -9 + i * 2.2f), 0.75f, 0.13f, 7, 1); }); }
            }
            else if (field == 2)
            {
                s.Ground(Pt("#6B523C", 0.03f), x0, z0, x1, z1, 0.02f, 0.2f);
                for (float z = z0; z < z1 - 1; z += 20) for (float x = x0; x < x1 - 1; x += 20)
                {
                    float wide = Mathf.Min(20, x1 - x), len = Mathf.Min(20, z1 - z), yaw = s.Yaw(0); var c = s.P(x + wide / 2, z + len / 2);
                    void Rows(Kit k, Vector3 p, bool fine)
                    {
                        var q = Quaternion.Euler(0, yaw, 0); var soil = Pt("#5E4733", 0.03f); var a = Pt("#5A8A3C", 0.08f); var b = Pt("#6A9A46", 0.08f);
                        for (float r = 0.5f; r < wide; r += 1)
                        {
                            Vector3 A(float dx, float y, float t) => p + q * V(r - wide / 2 + dx, y, t); var m = Mathf.RoundToInt(r) % 2 == 0 ? a : b; float h = len / 2;
                            k.Quad(soil, A(-0.5f, 0, -h), A(-0.5f, 0, h), A(-0.12f, 0.22f, h), A(-0.12f, 0.22f, -h), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(soil, A(0.12f, 0.22f, -h), A(0.12f, 0.22f, h), A(0.5f, 0, h), A(0.5f, 0, -h), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                            if (!fine) { k.Quad(m, A(-0.32f, 0.2f, -h), A(-0.2f, 0.42f, -h) + q * V(0, 0, len), A(0, 0.46f, h), A(0, 0.46f, -h), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, A(0, 0.46f, -h), A(0, 0.46f, h), A(0.32f, 0.2f, h), A(0.32f, 0.2f, -h), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                            else for (float t = -h + 0.3f; t < h; t += 0.62f) k.Dome(((int)(t * 3 + 90) + (int)r) % 3 == 0 ? b : a, A((int)(t * 7 + 99) % 3 * 0.05f - 0.05f, 0.16f, t), 0.3f, 0.32f, 6, 2);
                        }
                    }
                    EuroSwap(l, c, 10, 0.6f, (k, p) => Rows(k, p, false), (k, p) => Rows(k, p, true));
                }
            }
            else for (int i = 0; i < 9; i++) { float x = -30 + (i * 37 + seed * 11) % 60, z = z0 + 6 + (i * 23 + seed * 7) % Mathf.Max(10, deep - 12); EuroCow(l, s.P(x, z), i * 83 + seed * 31, i + seed); s.Solid(x - 0.8f, z - 0.8f, x + 0.8f, z + 0.8f); }
            // The slanted pole fence of the north round it, open toward the yard.
            void Side(float ax, float az, float bx, float bz) { int n = Mathf.Max(1, Mathf.RoundToInt(new Vector2(bx - ax, bz - az).magnitude / 12)); for (int i = 0; i < n; i++) EuroPoleFence(l, s.P(Mathf.Lerp(ax, bx, i / (float)n), Mathf.Lerp(az, bz, i / (float)n)), s.P(Mathf.Lerp(ax, bx, (i + 1f) / n), Mathf.Lerp(az, bz, (i + 1f) / n))); s.Solid(Mathf.Min(ax, bx) - 0.2f, Mathf.Min(az, bz) - 0.2f, Mathf.Max(ax, bx) + 0.2f, Mathf.Max(az, bz) + 0.2f); }
            Side(x0, z0, x0, z1); Side(x0, z1, x1, z1); Side(x1, z1, x1, z0); if (field == 1) { Side(x0, z0, -3, z0); Side(3, z0, x1, z0); }
        }

        /// A round bale, golden or in white wrapping.
        public static void EuroBale(Abroad.Land l, Vector3 at, float yaw, bool wrapped) => EuroSwap(l, at, 0.8f, 1.3f, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); k.Tube(wrapped ? Pt("#EEF1EE", 0.5f) : Pt("#D2B45E", 0.05f), p + V(0, 0.62f, 0) - q * V(0.6f, 0, 0), p + V(0, 0.62f, 0) + q * V(0.6f, 0, 0), 0.64f, 10); }, (k, p) =>
        {
            var q = Quaternion.Euler(0, yaw, 0); var c = p + V(0, 0.62f, 0); var x = q * Vector3.right; var a = wrapped ? Pt("#EEF1EE", 0.55f) : Pt("#D2B45E", 0.05f); var b = wrapped ? Pt("#DDE2DF", 0.55f) : Pt("#BF9F4C", 0.05f);
            for (int i = 0; i < 8; i++) k.Tube(i % 2 == 0 ? a : b, c + x * (-0.6f + i * 0.15f), c + x * (-0.45f + i * 0.15f), 0.63f + i % 3 * 0.012f, 20, true); if (wrapped) return;
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 40; i++) { float g = i * 0.62f, r = 0.02f + i * 0.0148f, h = g + 0.62f, r2 = r + 0.0148f; Vector3 S(float t, float w) => c + x * e * 0.607f + q * V(0, Mathf.Sin(t) * w, Mathf.Cos(t) * w); k.Tube(i % 2 == 0 ? b : a, S(g, r), S(h, r2), 0.012f, 3, false); }
        });

        /// Gärdesgård: thin poles leaning between pairs of upright sticks.
        public static void EuroPoleFence(Abroad.Land l, Vector3 a, Vector3 b)
        {
            var d = b - a; float len = d.magnitude; if (len < 1) return; var turn = Quaternion.LookRotation(d); var grey = Look.Wood("#8C8479"); var brown = Look.Wood("#75695C");
            EuroSwap(l, (a + b) / 2, len / 2, 1.5f, (k, p) => { for (int i = 0; i < 3; i++) k.Box(i % 2 == 0 ? grey : brown, p + Vector3.up * (0.35f + i * 0.33f), V(0.07f, 0.1f, len), turn, Vector2.one * 0.5f, true, true); }, (k, p) =>
            {
                var s = p - d / 2; var f = d / len; var o = Vector3.Cross(Vector3.up, f) * 0.09f;
                for (float t = 0; t < len; t += 1.6f) foreach (int e in new[] { -1, 1 }) k.Tube(brown, s + f * (t + e * 0.05f) + o * e - Vector3.up * 0.1f, s + f * (t + e * 0.12f) + o * e * 0.8f + Vector3.up * (1.35f + (int)(t * 7) % 3 * 0.07f), 0.028f, 5, true, 0.02f);
                for (float t = -1.6f; t < len; t += 0.42f) { float t0 = Mathf.Max(0, t), t1 = Mathf.Min(len, t + 3.1f); float Y(float u) => 0.08f + (u - t) / 3.1f * 1.12f; k.Tube((int)(t * 10) % 3 == 0 ? brown : grey, s + f * t0 + Vector3.up * Y(t0), s + f * t1 + Vector3.up * Y(t1), 0.036f, 5, true, 0.026f); }
            });
        }

        /// The big red barn: stone foot, white corners, cross-braced doors, a hayloft hatch, a row of cowshed windows.
        static void EuroBarn(EuroSite s, float x0, float z0, float x1, float z1, int seed)
        {
            var l = s.L; float w = x1 - x0, d = z1 - z0; var paint = new HousePaint { Wall = "boards", WallHex = "#8A2A20", Trim = "#F3F0E8", Roof = seed % 2 == 0 ? "#8E4A36" : "#4A4E52", RoofSet = seed % 2 == 0 ? "rooftile" : "corrugated", Base = "#8E8A84", BaseSet = "ashlar" };
            var r = s.Box(x0, z0, x1, z1); l.Solid(l.R(r.xMin, r.yMin, r.xMax, r.yMax));
            EuroHome(l, s.P((x0 + x1) / 2, z0), s.Yaw(0), paint, seed, Mathf.Max(w, d) + 2, 13, p =>
            {
                float a = -w / 2, b = w / 2; const float f0 = 0.6f, eave = 4.6f; p.Foot(a, b, 0, d, f0); p.Walls(p.C.W, a, b, 0, d, f0, eave); p.Gable(a, b, 0, d, eave, d * 0.5f, true, 0.6f, 0.45f, p.C.W);
                // A pair of leaves with a white frame and a cross, on a rail.
                void Leaf(int side, float c, float u, float y, float lw, float lh, bool cross)
                {
                    if (!p.Near) { p.WallBox(Surf.Get("boards", "#7A231B"), side, c, u - lw / 2, u + lw / 2, y, y + lh, 0, 0.07f); return; }
                    foreach (int e in new[] { -1, 1 }) { p.WallBox(p.C.T, side, c, u + e * (lw / 2 - 0.08f) - 0.08f, u + e * (lw / 2 - 0.08f) + 0.08f, y, y + lh, 0.07f, 0.11f); p.WallBox(p.C.T, side, c, u - lw / 2, u + lw / 2, e < 0 ? y : y + lh - 0.16f, e < 0 ? y + 0.16f : y + lh, 0.07f, 0.112f); }
                    if (!cross) return; float o = 0.1f; Vector3 At(float v, float h) => side == 0 ? new Vector3(v, h, c - o) : side == 1 ? new Vector3(v, h, c + o) : side == 2 ? new Vector3(c - o, h, v) : new Vector3(c + o, h, v);
                    p.Bar(p.C.T, At(u - lw / 2 + 0.1f, y + 0.1f), At(u + lw / 2 - 0.1f, y + lh - 0.1f), 0.05f, 0.15f); p.Bar(p.C.T, At(u - lw / 2 + 0.1f, y + lh - 0.1f), At(u + lw / 2 - 0.1f, y + 0.1f), 0.05f, 0.15f);
                }
                float mid = -w * 0.16f; foreach (int e in new[] { -1, 1 }) Leaf(0, 0, mid + e * 1.02f, 0.12f, 2, 3.5f, true); Leaf(0, 0, w * 0.36f, 0.2f, 1.2f, 2.2f, false);
                if (p.Near) { p.WallBox(Pt("#2A2C30", 0.5f), 0, 0, mid - 4.2f, mid + 4.2f, 3.7f, 3.8f, 0, 0.14f); foreach (int e in new[] { -1, 1 }) p.WallBox(Pt("#2A2C30", 0.5f), 0, 0, mid + e * 0.2f - 0.03f, mid + e * 0.2f + 0.03f, 1.4f, 1.9f, 0.11f, 0.17f); }
                foreach (int side in new[] { 2, 3 }) { float c = side == 2 ? a : b; Leaf(side, c, d / 2, 5.4f, 1.6f, 1.9f, true); for (int i = 0; i < 3; i++) p.Window(side, c, d * (i + 1) / 4, 1.7f, 0.9f, 0.75f); }
                for (int i = 0; i < 4; i++) { float u = w * 0.06f + i * w * 0.075f; p.Window(0, 0, u, 1.7f, 0.95f, 0.75f); } for (int i = 0; i < 8; i++) p.Window(1, d, a + (i + 0.5f) * w / 8, 1.7f, 0.95f, 0.75f);
                // The ramp up to the hayloft is round the back; straw and a barrow by the doors.
                if (p.Near) { for (int i = 0; i < 14; i++) p.Dome(Pt("#CDB15E", 0.04f), mid - 2.8f + i % 5 * 0.7f, 0.02f, -0.8f - i % 4 * 0.35f, 0.4f, 0.09f, 6, 1); p.Cyl(Pt("#8C9298", 0.6f), b - 1.2f, 0, -0.8f, 0.35f, 0.9f, 12); p.Cyl(Pt("#8C9298", 0.6f), b - 2.1f, 0, -0.75f, 0.35f, 0.9f, 12); }
            });
            // A silo beside it, and lamps over the doors.
            var silo = s.P(x1 + 3.2f, z1 - 3); s.Solid(x1 + 1, z1 - 5.2f, x1 + 5.4f, z1 - 0.8f);
            EuroThing(l, silo, 2.4f, 11, (k, p) => { var up = Vector3.up; var a = Pt("#C9CED2", 0.6f); var b = Pt("#B4BABF", 0.6f); k.Cyl(YardStone, p, 2.35f, 0.3f, 18); for (int i = 0; i < 9; i++) k.Cyl(i % 2 == 0 ? a : b, p + up * (0.3f + i), 2.15f, 1, 18, false); k.Cyl(b, p + up * 9.3f, 2.25f, 1.5f, 18, false, 0.5f, 0.3f); k.Cyl(a, p + up * 10.8f, 0.3f, 0.3f, 10); for (int i = 0; i < 9; i++) k.Tube(b, p + up * (0.3f + i) + V(2.15f, 0, 0), p + up * (0.32f + i) + V(-2.15f, 0, 0), 0.02f, 3, false); },
                (k, p) => { var m = Pt("#8C9298", 0.6f); foreach (int e in new[] { -1, 1 }) k.Tube(m, p + V(e * 0.22f, 0.4f, -2.32f), p + V(e * 0.22f, 9.4f, -2.32f), 0.025f, 5); for (float y = 0.6f; y < 9.3f; y += 0.32f) k.Tube(m, p + V(-0.22f, y, -2.32f), p + V(0.22f, y, -2.32f), 0.016f, 4, false); });
        }

        // ---------- Animals and machines ----------

        /// A cow: black and white or red. Some graze, some lie down.
        public static void EuroCow(Abroad.Land l, Vector3 at, float yaw, int s)
        {
            var coat = Pt(s % 3 == 0 ? "#8A4A2E" : "#26221F", 0.15f); var patch = Pt("#EFE9DF", 0.12f); var pink = Pt("#D9A79A", 0.2f); var hoof = Pt("#3A322C", 0.2f); bool lie = s % 4 == 3, graze = s % 4 < 2; float up = lie ? -0.72f : 0;
            void Body(Kit k, Vector3 p, int n, bool fine)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y + up, z);
                k.Tube(coat, A(0, 1.12f, -0.85f), A(0, 1.1f, 0), 0.42f, n, true, 0.47f); k.Tube(coat, A(0, 1.1f, 0), A(0, 1.14f, 0.8f), 0.47f, n, true, 0.38f); k.Dome(patch, A(0, 0.9f, -0.35f), 0.4f, -0.24f, n, 2);
                if (fine) foreach (var (x, y, z, r) in new[] { (0.3f, 1.2f, 0.25f, 0.27f), (-0.28f, 1.25f, -0.3f, 0.3f), (0.24f, 1.15f, -0.62f, 0.24f), (-0.22f, 1.1f, 0.55f, 0.22f) }) k.Dome(patch, A(x * 0.55f, y - 0.14f, z), r, r * 1.02f, 9, 3);
                var nk = graze && !lie ? A(0, 0.72f, 1.35f) : A(0, 1.5f, 1.15f); var hd = graze && !lie ? A(0, 0.24f, 1.55f) : A(0, 1.36f, 1.62f); k.Tube(coat, A(0, 1.2f, 0.68f), nk, 0.31f, n, true, 0.2f); k.Tube(patch, nk + (nk - hd) * 0.2f, hd, 0.2f, n, true, 0.125f); k.Dome(pink, hd, 0.12f, 0.07f, 8, 2);
                var rt = q * Vector3.right; var fw = (hd - nk).normalized; var top = Vector3.Cross(fw, rt);
                foreach (int e in new[] { -1, 1 })
                {
                    if (!lie) foreach (float z in new[] { 0.6f, -0.68f }) { k.Tube(coat, A(e * 0.24f, 0.95f, z), A(e * 0.23f, 0.5f, z), 0.15f, n / 2 + 2, true, 0.08f); k.Tube(patch, A(e * 0.23f, 0.5f, z), A(e * 0.23f, 0.08f, z), 0.075f, n / 2 + 2, true, 0.06f); k.Cyl(hoof, A(e * 0.23f, 0, z), 0.085f, 0.1f, 7, true, 0.5f, 0.07f); }
                    else foreach (float z in new[] { 0.55f, -0.55f }) k.Tube(coat, p + q * V(e * 0.35f, 0.12f, z), p + q * V(e * 0.45f, 0.1f, z + 0.5f), 0.1f, 6);
                    if (fine) { k.Tube(coat, nk + rt * e * 0.14f, nk + rt * e * 0.42f + top * 0.02f, 0.075f, 6, true, 0.03f); k.Dome(hoof, nk + rt * e * 0.165f + fw * 0.14f, 0.03f, 0.03f, 5, 2); k.Tube(Pt("#F2C62E", 0.4f), nk + rt * e * 0.32f - top * 0.05f, nk + rt * e * 0.36f - top * 0.05f, 0.05f, 5); }
                }
                k.Tube(coat, A(0, 1.4f, -0.88f), A(0, 0.55f, -1.02f), 0.035f, 5, true, 0.022f); k.Dome(hoof, A(0, 0.45f, -1.02f), 0.06f, 0.16f, 6, 2); if (fine && !lie) { k.Dome(pink, A(0, 0.8f, -0.55f), 0.2f, -0.2f, 9, 2); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Cyl(pink, A(e * 0.07f, 0.53f, -0.55f + f * 0.07f), 0.02f, 0.1f, 5); }
            }
            EuroSwap(l, at, 1.8f, 1.8f, (k, p) => Body(k, p, 6, false), (k, p) => Body(k, p, 13, true));
        }

        /// A sheep: a woolly barrel on black legs. Some graze, some lie down.
        public static void EuroSheep(Abroad.Land l, Vector3 at, float yaw, int s)
        {
            var wool = Pt(s % 5 == 0 ? "#D9D2C2" : "#EFEBE0", 0.05f); var black = Pt("#26221F", 0.15f); bool lie = s % 4 == 3, graze = s % 4 < 2; float up = lie ? -0.34f : 0;
            void Body(Kit k, Vector3 p, int n, bool fine)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y + up, z);
                k.Tube(wool, A(0, 0.68f, -0.42f), A(0, 0.7f, 0.36f), 0.31f, n, true, 0.3f); k.Dome(wool, A(0, 0.72f, 0), 0.34f, 0.32f, n, 3); if (fine) for (int i = 0; i < 16; i++) { float a = i * 2.4f, z = -0.42f + i * 0.055f; k.Dome(wool, A(Mathf.Cos(a) * 0.24f, 0.7f + Mathf.Abs(Mathf.Sin(a)) * 0.2f, z), 0.13f, 0.13f, 7, 2); }
                var nk = A(0, 0.8f, 0.42f); var hd = graze && !lie ? A(0, 0.2f, 0.72f) : A(0, 0.94f, 0.76f); k.Tube(wool, nk, Vector3.Lerp(nk, hd, 0.55f), 0.18f, n, true, 0.12f); k.Tube(black, Vector3.Lerp(nk, hd, 0.5f), hd, 0.1f, n, true, 0.065f); foreach (int e in new[] { -1, 1 }) { var root = Vector3.Lerp(nk, hd, 0.6f); k.Tube(black, root, root + q * V(e * 0.2f, 0.02f, -0.02f), 0.035f, 5, true, 0.012f); if (!lie) foreach (float z in new[] { 0.28f, -0.34f }) k.Tube(black, A(e * 0.14f, 0, z), A(e * 0.15f, 0.5f, z), 0.035f, 6, true, 0.05f); }
            }
            EuroSwap(l, at, 0.9f, 1.1f, (k, p) => Body(k, p, 6, false), (k, p) => Body(k, p, 11, true)); l.Solid(new Rect(at.x - 0.35f, at.z - 0.35f, 0.7f, 0.7f));
        }

        /// A Highland cow: long ginger hair over its eyes and down to its knees, and horns as wide as a doorway.
        public static void EuroShaggy(Abroad.Land l, Vector3 at, float yaw, int s)
        {
            var coat = Pt(new[] { "#A85A2A", "#B8703A", "#8E4624", "#3A2A20" }[s % 4], 0.08f); var pale = Pt("#D9B48A", 0.1f); var horn = Pt("#E3D6B8", 0.4f); var hoof = Pt("#3A322C", 0.2f); bool graze = s % 3 == 0;
            void Body(Kit k, Vector3 p, int n, bool fine)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y, z); k.Tube(coat, A(0, 1.02f, -0.85f), A(0, 1.05f, 0.7f), 0.47f, n, true, 0.45f);
                var nk = graze ? A(0, 0.72f, 1.25f) : A(0, 1.35f, 1.1f); var hd = graze ? A(0, 0.26f, 1.42f) : A(0, 1.12f, 1.52f); k.Tube(coat, A(0, 1.12f, 0.55f), nk, 0.36f, n, true, 0.24f); k.Tube(coat, nk, hd, 0.22f, n, true, 0.14f); k.Dome(pale, hd, 0.15f, 0.08f, 8, 2);
                foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { 0.55f, -0.66f }) { k.Tube(coat, A(e * 0.25f, 0.95f, z), A(e * 0.24f, 0.24f, z), 0.17f, n / 2 + 2, true, 0.13f); k.Cyl(hoof, A(e * 0.24f, 0, z), 0.09f, 0.26f, 7, true, 0.5f, 0.07f); } var r = nk + q * V(e * 0.16f, 0.12f, 0); var m = r + q * V(e * 0.42f, 0.02f, 0.1f); k.Tube(horn, r, m, 0.05f, 7, false, 0.04f); k.Tube(horn, m, m + q * V(e * 0.2f, 0.34f, 0.12f), 0.04f, 7, true, 0.008f); }
                // The hair: strands over the brow and all along its sides.
                if (fine) { var d = new System.Random(s); for (int i = 0; i < 90; i++) { int e = i % 2 == 0 ? -1 : 1; float z = -0.85f + i / 90f * 1.6f, o = 0.44f + (float)d.NextDouble() * 0.04f, y = 1.05f + (float)d.NextDouble() * 0.2f; k.Tube(i % 5 == 0 ? pale : coat, A(e * o, y, z), A(e * (o + 0.05f), y - 0.5f - (float)d.NextDouble() * 0.2f, z - 0.06f), 0.035f, 4, false, 0.006f); } for (int i = 0; i < 16; i++) { float x = -0.18f + i * 0.024f; var top = nk + q * V(x, 0.18f, 0); k.Tube(i % 3 == 0 ? pale : coat, top, Vector3.Lerp(nk, hd, 0.8f) + q * V(x * 1.2f, 0.1f, 0.06f), 0.032f, 4, false, 0.008f); } k.Tube(coat, A(0, 1.3f, -0.98f), A(0, 0.35f, -1.12f), 0.05f, 6, true, 0.09f); }
            }
            EuroSwap(l, at, 1.8f, 2, (k, p) => Body(k, p, 7, false), (k, p) => Body(k, p, 13, true)); l.Solid(new Rect(at.x - 0.7f, at.z - 0.7f, 1.4f, 1.4f));
        }

        /// A moose at the edge of the woods: a hump, a long drooping nose, antlers like open hands.
        public static void EuroMoose(Abroad.Land l, Vector3 at, float yaw, bool bull)
        {
            var fur = Pt("#4A382C", 0.1f); var dark = Pt("#33271F", 0.1f); var leg = Pt("#9A8B7A", 0.1f); var horn = Pt("#B79B72", 0.25f);
            void Body(Kit k, Vector3 p, int n, bool fine)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y, z);
                k.Tube(fur, A(0, 1.5f, -0.95f), A(0, 1.55f, 0), 0.4f, n, true, 0.46f); k.Tube(fur, A(0, 1.55f, 0), A(0, 1.72f, 0.75f), 0.46f, n, true, 0.42f); k.Dome(dark, A(0, 1.8f, 0.6f), 0.34f, 0.36f, n, 3);
                k.Tube(fur, A(0, 1.8f, 0.65f), A(0, 1.95f, 1.3f), 0.33f, n, true, 0.2f); k.Tube(dark, A(0, 1.98f, 1.2f), A(0, 1.74f, 1.72f), 0.19f, n, true, 0.14f); k.Tube(dark, A(0, 1.74f, 1.7f), A(0, 1.6f, 1.88f), 0.15f, n, true, 0.12f); k.Tube(dark, A(0, 1.7f, 1.3f), A(0, 1.4f, 1.36f), 0.07f, 6, true, 0.02f);
                foreach (int e in new[] { -1, 1 })
                {
                    foreach (float z in new[] { 0.68f, -0.75f }) { k.Tube(fur, A(e * 0.22f, 1.45f, z), A(e * 0.2f, 0.85f, z + (z > 0 ? 0.03f : -0.1f)), 0.17f, n / 2 + 2, true, 0.08f); k.Tube(leg, A(e * 0.2f, 0.85f, z + (z > 0 ? 0.03f : -0.1f)), A(e * 0.2f, 0.08f, z), 0.07f, n / 2 + 2, true, 0.05f); k.Cyl(dark, A(e * 0.2f, 0, z), 0.08f, 0.1f, 7, true, 0.5f, 0.06f); }
                    k.Tube(fur, A(e * 0.12f, 2.08f, 1.12f), A(e * 0.3f, 2.3f, 1.02f), 0.07f, 6, true, 0.02f); if (!bull) continue;
                    var root = A(e * 0.12f, 2.1f, 1.25f); var palm = A(e * 0.62f, 2.3f, 1.2f); k.Tube(horn, root, palm, 0.05f, 6, false, 0.06f);
                    for (int i = 0; i < 6; i++) { float g = (-50 + i * 30) * Mathf.Deg2Rad; var tip = palm + q * V(e * (0.2f + Mathf.Cos(g) * 0.42f), 0.16f + Mathf.Abs(i - 2) * 0.05f, Mathf.Sin(g) * 0.55f); var next = palm + q * V(e * (0.2f + Mathf.Cos(g + 0.52f) * 0.42f), 0.16f + Mathf.Abs(i - 1) * 0.05f, Mathf.Sin(g + 0.52f) * 0.55f); if (i < 5) { var a = Vector3.Lerp(palm, tip, 0.75f); var b = Vector3.Lerp(palm, next, 0.75f); k.Tri(horn, palm, a, b, Vector2.zero, Vector2.up, Vector2.one); k.Tri(horn, palm, b, a, Vector2.zero, Vector2.one, Vector2.up); } k.Tube(horn, Vector3.Lerp(palm, tip, 0.6f), tip + Vector3.up * 0.1f, 0.035f, 5, true, 0.01f); }
                }
                if (fine) foreach (int e in new[] { -1, 1 }) { k.Dome(Pt("#0E0C0B", 0.8f), A(e * 0.165f, 1.98f, 1.36f), 0.03f, 0.03f, 6, 2); k.Dome(Pt("#0E0C0B", 0.3f), A(e * 0.09f, 1.64f, 1.95f), 0.03f, 0.02f, 5, 2); }
            }
            EuroSwap(l, at, 2.2f, 3, (k, p) => Body(k, p, 7, false), (k, p) => Body(k, p, 14, true)); l.Solid(new Rect(at.x - 0.9f, at.z - 0.9f, 1.8f, 1.8f));
        }

        /// A tractor with a glass cab.
        public static void EuroTractor(Abroad.Land l, Vector3 at, float yaw, int seed)
        {
            string hex = new[] { "#B8342B", "#3E7A3A", "#2D6FB8" }[seed % 3];
            void Body(Kit k, Vector3 p, bool fine)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y, z); var c = Pt(hex, 0.6f); var tyre = Pt("#1C1D1F", 0.1f); var grey = Pt("#54585C", 0.4f); var pane = Pt("#7E98A2", 0.9f); int n = fine ? 22 : 12;
                void B(Material m, float x, float y, float z, float sx, float sy, float sz, float pitch = 0) => k.Box(m, A(x, y, z), V(sx, sy, sz), q * Quaternion.Euler(pitch, 0, 0), Vector2.one, true, true);
                B(grey, 0, 0.85f, 0.4f, 0.6f, 0.5f, 2.6f); EuroHull(k, c, A, 0.41f, 0.34f, (0.28f, 0.98f), (0.28f, 1.78f), (1.2f, 1.75f), (1.72f, 1.68f), (1.95f, 1.54f), (2.05f, 1.32f), (2.05f, 1.02f), (1.92f, 0.96f)); B(Pt("#1A1B1D", 0.3f), 0, 1.24f, 2.06f, 0.56f, 0.4f, 0.03f);
                var post = Pt("#1A1B1D", 0.3f); EuroHull(k, pane, A, 0.7f, 0.58f, (-1.2f, 1.4f), (-1.08f, 2.66f), (0.02f, 2.66f), (0.3f, 1.4f)); EuroHull(k, c, A, 0.72f, 0.6f, (-1.28f, 2.62f), (-1.2f, 2.74f), (-0.9f, 2.82f), (-0.1f, 2.82f), (0.16f, 2.74f), (0.24f, 2.62f)); foreach (int e in new[] { -1, 1 }) { k.Tube(post, A(e * 0.7f, 1.4f, -1.2f), A(e * 0.59f, 2.66f, -1.08f), 0.04f, 6); k.Tube(post, A(e * 0.7f, 1.4f, 0.3f), A(e * 0.59f, 2.66f, 0.02f), 0.04f, 6); }
                foreach (int e in new[] { -1, 1 })
                {
                    var r = A(e * 0.92f, 0.85f, -0.75f); var o = q * V(0.24f, 0, 0); k.Tube(tyre, r - o, r + o, 0.85f, n); k.Tube(Pt("#E9E3D6", 0.4f), r - o * 1.05f, r + o * 1.05f, 0.46f, n); for (int i = 0; i < 7; i++) { float g = (35 + i * 20) * Mathf.Deg2Rad; k.Box(c, r + q * V(0, Mathf.Sin(g) * 0.98f, Mathf.Cos(g) * 0.98f), V(0.56f, 0.05f, 0.37f), q * Quaternion.Euler(90 - g * Mathf.Rad2Deg, 0, 0), Vector2.one, true, true); }
                    var t = A(e * 0.82f, 0.52f, 1.5f); var u = q * V(0.16f, 0, 0); k.Tube(tyre, t - u, t + u, 0.52f, n); k.Tube(Pt("#E9E3D6", 0.4f), t - u * 1.05f, t + u * 1.05f, 0.27f, n);
                    if (!fine) continue; B(Shapes.Glow(Shapes.Hex("#FFF3C4")), e * 0.24f, 1.5f, 2.09f, 0.16f, 0.11f, 0.03f); for (int i = 0; i < 18; i++) { float g = i * Mathf.PI / 9; k.Box(tyre, r + q * V(0, Mathf.Sin(g) * 0.86f, Mathf.Cos(g) * 0.86f), V(0.46f, 0.07f, 0.09f), q * Quaternion.Euler(-g * Mathf.Rad2Deg, 14, 0), Vector2.one, true, true); }
                }
                k.Cyl(grey, A(0.34f, 1.7f, 1.5f), 0.045f, 0.95f, 8); if (fine) { B(Pt("#26282B", 0.3f), 0, 1.55f, -0.7f, 0.5f, 0.6f, 0.14f); B(Pt("#26282B", 0.3f), 0, 1.3f, -0.45f, 0.5f, 0.12f, 0.5f); foreach (int e in new[] { -1, 1 }) B(grey, e * 0.75f, 0.75f, 0.15f, 0.3f, 0.05f, 0.3f); }
            }
            EuroSwap(l, at, 2.2f, 2.8f, (k, p) => Body(k, p, false), (k, p) => Body(k, p, true));
        }

        /// Logs stacked by the road, pale ends out. Along x here.
        public static void EuroLogs(Abroad.Land l, Vector3 at, float yaw, int rows, bool birch) => EuroThing(l, at, 4.5f, rows * 0.3f, (k, p) => LogPile(k, p, yaw, rows, birch, 7), (k, p) =>
        {
            var q = Quaternion.Euler(0, yaw, 0); foreach (int e in new[] { -1, 1 }) for (int r = 0; r < rows; r++) for (int i = 0; i < 12 - r; i++) { var c = p + q * V(-3.2f + i * 0.54f + r * 0.27f, 0.27f + r * 0.45f, e * (2.51f + (i * 7 + r * 3) % 4 * 0.04f)); foreach (float w in new[] { 0.17f, 0.09f }) k.Tube(Pt(w > 0.1f ? "#C99E62" : "#D9B47C", 0.1f), c, c + q * V(0, 0, e * (0.012f + (0.17f - w) * 0.05f)), w, 12); }
        });
        static void LogPile(Kit k, Vector3 p, float yaw, int rows, bool birch, int sides)
        {
            var q = Quaternion.Euler(0, yaw, 0); var a = Pt(birch ? "#D9D3C6" : "#6A4F3A", 0.08f); var b = Pt(birch ? "#C9C2B4" : "#7A5C44", 0.08f); var cut = Pt("#E0C08C", 0.1f);
            for (int r = 0; r < rows; r++) for (int i = 0; i < 12 - r; i++) { var c = p + q * V(-3.2f + i * 0.54f + r * 0.27f, 0.27f + r * 0.45f, 0); float half = 2.45f + (i * 7 + r * 3) % 4 * 0.04f, w = 0.24f + (i + r * 5) % 3 * 0.018f; k.Tube((i + r) % 2 == 0 ? a : b, c - q * V(0, 0, half), c + q * V(0, 0, half), w, sides, false); foreach (int e in new[] { -1, 1 }) k.Tube(cut, c + q * V(0, 0, e * (half - 0.02f)), c + q * V(0, 0, e * (half + 0.01f)), w * 0.94f, sides); }
        }

        /// Moss on a boulder the ice left behind, or a fallen trunk with its roots in the air.
        public static void EuroForestFloor(Abroad.Land l, Vector3 at, int s) => EuroThing(l, at, 2.5f, 1.6f, (k, p) =>
        {
            float yaw = s * 67; var q = Quaternion.Euler(0, yaw, 0); var rock = Surf.Get("concrete", "#8C8884", 1.6f) ?? Pt("#8C8884", 0.1f); var moss = Pt("#6E7F3A", 0.04f);
            if (s % 3 < 2) { float big = 0.8f + s % 5 * 0.24f; for (int i = 0; i < 3; i++) { var c = p + q * V(i * big * 0.85f - big * 0.6f, -0.15f, i % 2 * big * 0.5f); float r = big * (1 - i * 0.26f); k.Dome(rock, c, r, r * 1.05f, 8, 4); k.Dome(moss, c + V(0, r * 0.45f, 0), r * 0.82f, r * 0.66f, 8, 3); } }
            else { var bark = Pt("#5E4B3C", 0.08f); var a = p + V(0, 0.28f, 0) - q * V(2.6f, 0, 0); var b = p + V(0, 0.2f, 0) + q * V(2.8f, 0, 0); k.Tube(bark, a, b, 0.27f, 9, true, 0.13f); k.Tube(moss, Vector3.Lerp(a, b, 0.2f) + V(0, 0.07f, 0), Vector3.Lerp(a, b, 0.75f) + V(0, 0.06f, 0), 0.23f, 8, true, 0.14f); for (int i = 0; i < 9; i++) { float g = i * 0.7f; k.Tube(bark, a, a + q * V(-0.35f, Mathf.Sin(g) * 0.95f + 0.2f, Mathf.Cos(g) * 0.95f), 0.09f, 5, true, 0.02f); } }
        });

        // ---------- A break on the way ----------

        /// A shell with rounded ends: its outline from the side (z, y), going round, as wide as low at the bottom and as top at the top.
        static void EuroHull(Kit k, Material m, System.Func<float, float, float, Vector3> at, float low, float top, params (float z, float y)[] side)
        {
            float y0 = 99, y1 = -99, cz = 0, cy = 0; foreach (var (z, y) in side) { y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); cz += z / side.Length; cy += y / side.Length; }
            float W(float y) => Mathf.Lerp(low, top, (y - y0) / (y1 - y0)); var mid = at(0, cy, cz);
            for (int i = 0; i < side.Length; i++)
            {
                var (az, ay) = side[i]; var (bz, by) = side[(i + 1) % side.Length]; Lay2(k, m, at(-W(ay), ay, az), at(-W(by), by, bz), at(W(by), by, bz), at(W(ay), ay, az), at(0, (ay + by) / 2, (az + bz) / 2) - mid);
                foreach (int e in new[] { -1, 1 })
                {
                    Vector3 a = at(e * W(ay), ay, az), b = at(e * W(by), by, bz), c = at(e * W(cy), cy, cz); if (Vector3.Dot(Vector3.Cross(b - a, c - a), c - mid) < 0) { var t = a; a = b; b = t; }
                    k.Tri(m, a, b, c, Vector2.zero, Vector2.up, Vector2.right);
                }
            }
        }

        public static void EuroCaravan(Abroad.Land l, Vector3 at, float yaw, int seed)
        {
            string band = new[] { "#D9705E", "#3E6F86", "#D9A441", "#5E8A5A" }[seed % 4];
            void Body(Kit k, Vector3 p, bool fine)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * V(x, y, z); void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, A(x, y, z), V(sx, sy, sz), q, Vector2.one, true, true);
                var white = Pt("#F3F1EA", 0.5f); var b = Pt(band, 0.45f); var pane = Pt("#4E646E", 0.9f); var dark = Pt("#26282B", 0.3f);
                EuroHull(k, white, A, 1.05f, 1.0f, (-2.3f, 0.55f), (-2.48f, 0.9f), (-2.5f, 1.6f), (-2.4f, 2.0f), (-2.12f, 2.28f), (-1.5f, 2.41f), (1.2f, 2.41f), (1.85f, 2.29f), (2.26f, 1.98f), (2.46f, 1.45f), (2.48f, 0.95f), (2.3f, 0.55f)); B(b, 0, 1.02f, 0, 2.13f, 0.3f, 4.64f); foreach (int e in new[] { -1, 1 }) { B(pane, e * 1.04f, 1.65f, 1.1f, 0.05f, 0.62f, 1.2f);  var w = A(e * 0.95f, 0.33f, -0.2f); var o = q * V(0.1f, 0, 0); k.Tube(dark, w - o, w + o, 0.33f, 14); }
                Lay2(k, pane, A(-0.8f, 1.45f, 2.475f), A(-0.8f, 1.98f, 2.275f), A(0.8f, 1.98f, 2.275f), A(0.8f, 1.45f, 2.475f), q * Vector3.forward); Lay2(k, pane, A(-0.7f, 1.2f, -2.51f), A(-0.7f, 1.65f, -2.51f), A(0.7f, 1.65f, -2.51f), A(0.7f, 1.2f, -2.51f), q * Vector3.back);
                B(Pt("#E4E1D8", 0.4f), 1.06f, 1.35f, -0.9f, 0.04f, 1.6f, 0.7f); B(dark, 0, 0.45f, 2.9f, 0.1f, 0.1f, 1.2f);
                // The awning, two chairs and a table with coffee.
                for (int i = 0; i < 10; i++) { var m = i % 2 == 0 ? b : white; float z0 = -1.8f + i * 0.36f; k.Quad(m, A(1.05f, 2.25f, z0), A(1.05f, 2.25f, z0 + 0.36f), A(3.3f, 1.95f, z0 + 0.36f), A(3.3f, 1.95f, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, A(1.05f, 2.24f, z0 + 0.36f), A(1.05f, 2.24f, z0), A(3.3f, 1.94f, z0), A(3.3f, 1.94f, z0 + 0.36f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } foreach (int e in new[] { -1, 1 }) k.Cyl(Pt("#C7CCD3", 0.7f), A(3.25f, 0, e * 1.75f), 0.025f, 1.96f, 5);
                if (!fine) return; B(white, 2.3f, 0.68f, 0, 0.7f, 0.04f, 1); foreach (int e in new[] { -1, 1 }) { foreach (int f in new[] { -1, 1 }) k.Cyl(dark, A(2.3f + e * 0.28f, 0, f * 0.42f), 0.015f, 0.68f, 4); B(b, 2.3f, 0.42f, e * 0.95f, 0.5f, 0.04f, 0.46f); B(b, 2.3f, 0.72f, e * 1.19f, 0.5f, 0.55f, 0.04f); foreach (int f in new[] { -1, 1 }) k.Cyl(dark, A(2.3f + f * 0.22f, 0, e * 0.95f), 0.015f, 0.42f, 4); k.Cyl(Pt(band, 0.6f), A(2.3f, 0.7f, e * 0.22f), 0.045f, 0.1f, 9); }
                for (int i = 0; i < 9; i++) k.Dome(Shapes.Glow(Shapes.Hex("#FFE0A0")), A(3.3f, 1.86f - Mathf.Sin(i / 8f * Mathf.PI) * 0.12f, -1.75f + i * 0.4375f), 0.035f, 0.05f, 5, 2);
            }
            EuroSwap(l, at, 3.4f, 2.4f, (k, p) => Body(k, p, false), (k, p) => Body(k, p, true)); var s = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f; l.Solid(new Rect(at.x - (s ? 2.5f : 1.05f), at.z - (s ? 1.05f : 2.5f), s ? 5 : 2.1f, s ? 2.1f : 5));
        }

        public static void EuroTent(Abroad.Land l, Vector3 at, float yaw, int seed)
        {
            string hex = new[] { "#D9705E", "#4E8A6A", "#E0A33A", "#3E6FA8", "#7A8A4A" }[seed % 5]; l.Solid(new Rect(at.x - 1, at.z - 1, 2, 2));
            EuroThing(l, at, 1.9f, 1.5f, (k, p) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); var a = Pt(hex, 0.15f); var b = Pt("#E9E3D2", 0.12f); const int n = 14; Vector3 S(int i, float t) { float g = i / (float)n * Mathf.PI, r = Mathf.Lerp(1.45f, 0.75f, Mathf.Abs(t)) * (t < 0 ? 1.05f : 1); return p + q * V(Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.92f, t * 1.7f); } float[] ts = { -1, -0.5f, 0, 0.5f, 1 };
                for (int j = 0; j < 4; j++) for (int i = 0; i < n; i++) { var m = i < 3 || i >= n - 3 ? b : a; Vector2 z = Vector2.zero; k.Quad(m, S(i, ts[j]), S(i + 1, ts[j]), S(i + 1, ts[j + 1]), S(i, ts[j + 1]), z, z, z, z); k.Quad(m, S(i, ts[j + 1]), S(i + 1, ts[j + 1]), S(i + 1, ts[j]), S(i, ts[j]), z, z, z, z); }
                foreach (float t in new[] { -1f, 1f }) for (int i = 0; i < n; i++) { var m = i > 4 && i < 9 ? Pt("#3A3D40", 0.1f) : a; var c = p + q * V(0, 0, t * 1.7f); k.Tri(m, c, S(i, t), S(i + 1, t), Vector2.zero, Vector2.up, Vector2.one); k.Tri(m, c, S(i + 1, t), S(i, t), Vector2.zero, Vector2.one, Vector2.up); }
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(b, p + q * V(e * 0.9f, 0.9f, f * 1.1f), p + q * V(e * 2, 0, f * 1.7f), 0.008f, 3, false);
            });
        }

        /// A table with its benches, all of one piece.
        public static void EuroPicnic(Abroad.Land l, Vector3 at, float yaw) { l.Solid(new Rect(at.x - 0.8f, at.z - 0.8f, 1.6f, 1.6f)); EuroThing(l, at, 1.3f, 0.8f, (k, p) =>
        {
            var q = Quaternion.Euler(0, yaw, 0); var w = Look.Wood("#9A7B58"); var d = Look.Wood("#7E6446"); for (int i = 0; i < 5; i++) k.Box(i % 2 == 0 ? w : d, p + q * V(0, 0.74f, -0.32f + i * 0.16f), V(1.8f, 0.045f, 0.145f), q, Vector2.one * 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 2; i++) k.Box(w, p + q * V(0, 0.44f, e * (0.68f + i * 0.16f)), V(1.8f, 0.045f, 0.145f), q, Vector2.one * 0.5f, true, true); foreach (int f in new[] { -1, 1 }) k.Box(d, p + q * V(f * 0.65f, 0.36f, e * 0.42f), V(0.09f, 0.86f, 0.07f), q * Quaternion.Euler(e * 34, 0, 0), Vector2.one * 0.5f, true, true); } foreach (int f in new[] { -1, 1 }) k.Box(d, p + q * V(f * 0.65f, 0.4f, 0), V(0.07f, 0.07f, 1.6f), q, Vector2.one * 0.5f, true, true);
        }); }

        /// A white church with a black shingled spire: 12 m wide, 34 m long, its tower at the road end.
        public static void EuroChurch(EuroSite s)
        {
            var l = s.L; float yaw = s.Yaw(0); s.Solid(-6, 0, 6, 27); s.Solid(-3.6f, -7, 3.6f, 0);
            EuroThing(l, s.P(0, 10), 20, 36, (k, p0) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); var p = p0 - q * V(0, 0, 10); Vector3 A(float x, float y, float z) => p + q * V(x, y, z); void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, A(x, y, z), V(sx, sy, sz), q, Vector2.one * 0.5f, true, true);
                var wall = EuroTex.Stucco("#F3F0E8"); var stone = EuroTex.Stone("#A8A298"); var black = Surf.Get("shingle", "#26272A") ?? Pt("#26272A", 0.2f); var pane = Pt("#4E5F68", 0.85f); var white = Pt("#F6F4EE", 0.3f); var gold = Pt("#D9B24A", 0.85f); var oak = Look.Wood("#5A3A26"); var up = Vector3.up;
                B(stone, 0, 0.3f, 13.5f, 12.5f, 0.6f, 27.4f); B(wall, 0, 4.2f, 13.5f, 12, 7.4f, 27); k.Gable(black, wall, A(0, 7.9f, 13.5f), 27, 12, 6.4f, yaw + 90, 0.5f);
                B(stone, 0, 0.3f, -3.4f, 7.6f, 0.6f, 7.6f); B(wall, 0, 8.6f, -3.4f, 7, 16, 7); B(white, 0, 16.8f, -3.4f, 7.5f, 0.35f, 7.5f); B(white, 0, 11.6f, -3.4f, 7.16f, 0.22f, 7.16f);
                // The spire in three steps, then the ball and the rooster.
                k.Hip(black, A(0, 17, -3.4f), 7.6f, 7.6f, 3, yaw, 0.15f, 1); B(black, 0, 19.6f, -3.4f, 3.4f, 1.6f, 3.4f); k.Cyl(black, A(0, 20.2f, -3.4f), 2.1f, 9.5f, 8, false, 0.5f, 0.08f); k.Dome(gold, A(0, 29.6f, -3.4f), 0.3f, 0.3f, 10, 3); k.Dome(gold, A(0, 29.6f, -3.4f), 0.3f, -0.3f, 10, 3); B(gold, 0, 30.8f, -3.4f, 0.08f, 1.9f, 0.08f); B(gold, 0, 31, -3.4f, 0.8f, 0.08f, 0.08f); B(gold, 0.1f, 31.9f, -3.4f, 0.7f, 0.34f, 0.04f);
                void Tall(float x, float y, float z, float w, float h, float side) { var r = q * Quaternion.Euler(0, side, 0); Vector3 C(float cx, float cy, float o) => A(x, y, z) + r * V(cx, cy, -o); k.Box(white, C(0, h / 2, 0), V(w + 0.34f, h + 0.2f, 0.12f), r, Vector2.one, true, true); k.Tube(white, C(0, h, 0.06f), C(0, h, -0.06f), w / 2 + 0.17f, 18); k.Box(pane, C(0, h / 2, 0.05f), V(w, h, 0.06f), r, Vector2.one, true, true); k.Tube(pane, C(0, h, 0.08f), C(0, h, -0.02f), w / 2, 18); k.Box(white, C(0, h / 2 + 0.2f, 0.09f), V(0.06f, h + 0.5f, 0.03f), r, Vector2.one, true, true); for (float t = 0.6f; t < h; t += 0.6f) k.Box(white, C(0, t, 0.09f), V(w, 0.045f, 0.03f), r, Vector2.one, true, true); }
                for (int i = 0; i < 5; i++) { Tall(-6.02f, 2.6f, 3.2f + i * 5.1f, 1.5f, 3, 90); Tall(6.02f, 2.6f, 3.2f + i * 5.1f, 1.5f, 3, -90); } foreach (var (x, z, g) in new[] { (0f, -6.92f, 0f), (-3.52f, -3.4f, 90f), (3.52f, -3.4f, -90f) }) { Tall(x, 12.6f, z, 1.3f, 2.2f, g); var r = q * Quaternion.Euler(0, g, 0); var c = A(x, 10, z); k.Tube(Pt("#1C1D20", 0.3f), c, c + r * V(0, 0, -0.08f), 1.05f, 24); for (int h = 0; h < 12; h++) { float t = h * Mathf.PI / 6; k.Box(gold, c + r * V(Mathf.Sin(t) * 0.86f, Mathf.Cos(t) * 0.86f, -0.1f), V(0.06f, 0.18f, 0.03f), r * Quaternion.Euler(0, 0, t * Mathf.Rad2Deg), Vector2.one, true, true); } k.Box(gold, c + r * V(0.18f, 0.12f, -0.11f), V(0.07f, 0.5f, 0.02f), r * Quaternion.Euler(0, 0, 56), Vector2.one, true, true); k.Box(gold, c + r * V(0, 0.32f, -0.12f), V(0.05f, 0.72f, 0.02f), r, Vector2.one, true, true); }
                B(white, 0, 1.9f, -6.95f, 2.5f, 3.2f, 0.16f); foreach (int e in new[] { -1, 1 }) { B(oak, e * 0.5f, 1.75f, -7.02f, 0.96f, 2.7f, 0.12f); for (int i = 0; i < 3; i++) B(Pt("#3A2519", 0.3f), e * 0.5f, 0.95f + i * 0.85f, -7.09f, 0.66f, 0.62f, 0.03f); B(gold, e * 0.1f, 1.6f, -7.12f, 0.05f, 0.24f, 0.06f); } for (int i = 0; i < 3; i++) B(stone, 0, 0.1f + i * 0.18f, -8.3f + i * 0.4f, 3.4f - i * 0.2f, 0.2f, 0.8f + i * 0.2f);
            });
            // The churchyard: a dry stone wall with a gate, gravel paths, rows of stones with flowers, old lindens.
            var rock = EuroTex.Stone("#9A948A");
            void Wall(float ax, float az, float bx, float bz) { var a = s.P(ax, az); var b = s.P(bx, bz); var d = b - a; float len = d.magnitude; var turn = Quaternion.LookRotation(d); EuroSwap(l, (a + b) / 2, len / 2, 1.1f, (k, p) => k.Box(rock, p + V(0, 0.48f, 0), V(0.7f, 0.96f, len), turn, Vector2.one * 0.5f), (k, p) => { for (int r = 0; r < 3; r++) for (float t = r % 2 * 0.3f; t < len; t += 0.62f) { int h = (int)(t * 11) + r * 5; k.Box(h % 3 == 0 ? rock : EuroTex.Stone(h % 3 == 1 ? "#8A857C" : "#A8A298"), p + turn * V((h % 5 - 2) * 0.02f, 0.17f + r * 0.32f, t - len / 2 + 0.3f), V(0.74f - r * 0.05f, 0.33f, 0.6f), turn * Quaternion.Euler(h % 7 - 3, h % 9 - 4, h % 5 - 2), Vector2.one * 0.5f, true, true); } }); s.Solid(Mathf.Min(ax, bx) - 0.4f, Mathf.Min(az, bz) - 0.4f, Mathf.Max(ax, bx) + 0.4f, Mathf.Max(az, bz) + 0.4f); }
            foreach (int e in new[] { -1, 1 }) { Wall(e * 2.2f, -16, e * 12, -16); Wall(e * 12, -16, e * 24, -16); for (float z = -16; z < 36; z += 13) Wall(e * 24, z, e * 24, z + 13); Wall(e * 24, 36, e * 12, 36); Wall(e * 12, 36, 0, 36); for (int i = 0; i < 4; i++) EuroTree(l, s.P(e * 21, -11 + i * 13), EuroPlant.Linden, 12 + i % 2 * 2); }
            s.Ground(YardStone, -1.6f, -16, 1.6f, -8.6f, 0.035f, 0.5f); foreach (int e in new[] { -1, 1 }) s.Ground(YardStone, e > 0 ? 9 : -10.4f, -12, e > 0 ? 10.4f : -9, 32, 0.035f, 0.5f);
            for (int i = 0; i < 26; i++)
            {
                int e = i % 2 == 0 ? 1 : -1; float x = e * (13 + i / 2 % 2 * 4), z = -9 + i / 4 * 5.6f; int h = i; float face = s.Yaw(90 * e); s.Solid(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f);
                EuroThing(l, s.P(x, z), 1, 1.2f, (k, p) => { var q = Quaternion.Euler(0, face, 0); var m = EuroTex.Stone(new[] { "#8C8884", "#6E6C6A", "#A79F93" }[h % 3]); float w = 0.62f + h % 3 * 0.1f, t = 0.8f + h % 4 * 0.12f; k.Box(m, p + V(0, t / 2, 0), V(w, t, 0.16f), q, Vector2.one * 0.5f, true, true); if (h % 2 == 0) k.Tube(m, p + V(0, t, 0) - q * V(0, 0, 0.08f), p + V(0, t, 0) + q * V(0, 0, 0.08f), w / 2, 14); k.Box(Pt("#4A3A2C", 0.03f), p + q * V(0, 0.02f, 0.6f), V(0.7f, 0.05f, 0.9f), q, Vector2.one); for (int f = 0; f < 5; f++) k.Dome(Pt(new[] { "#D9705E", "#E3C4D0", "#F2D13A", "#F2F0EA" }[(f + h) % 4], 0.15f), p + q * V(-0.24f + f * 0.12f, 0.06f, 0.5f + f % 2 * 0.2f), 0.09f, 0.16f, 6, 2); });
            }
        }
    }
}
