using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The dug-up city: streets of black stone with the cart ruts still in them, blocks of houses without roofs that you can wander through
    /// (shop, hall with its rain pool, painted rooms, garden), the Forum with the mountain behind it, the theatre, the amphitheatre, the
    /// red room of the Mysteries, and the store where they keep what they found.
    public partial class Vesuvius
    {
        static readonly float[] Sx = { -446, -350, -256, -160, -64, 20 }, Sz = { -430, -484, -538, -590, -644 };
        Kit Kv(Site s, float u, float v) { var c = s.W(u, 0, v) - P(0, 0, 0); return K(c.x, c.z); }
        Vector2 Lo(Site s, float u, float v) { var c = s.W(u, 0, v) - P(0, 0, 0); return new Vector2(c.x, c.z); }
        static int Mix(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; h *= 1274126177; return (h ^ h >> 16) & 0x7fffffff; } }

        /// A wall that lost its top: pieces of different heights, here stone, there brick, with what is left of the paint on it. Runs along u (v0 = v1) or along v.
        void Ruin(Site s, float u0, float v0, float u1, float v1, float high, int seed, Material paint = null, bool whole = false)
        {
            bool along = Mathf.Abs(u1 - u0) > Mathf.Abs(v1 - v0); float len = along ? u1 - u0 : v1 - v0; if (len < 0.4f) return; const float T = 0.24f; int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.6f)); float last = high;
            for (int i = 0; i < n; i++)
            {
                float a = i * len / n, b = (i + 1) * len / n; int r = Mix(seed, i); float h = whole ? high : Mathf.Max(1.5f, high * (0.56f + r % 45 / 100f)); var k = along ? Kv(s, u0 + (a + b) / 2, v0) : Kv(s, u0, v0 + (a + b) / 2); var m = r / 50 % 4 == 0 ? opus : r / 50 % 4 == 1 ? tuffD : tuff;
                void Bx(Material w, float a0, float b0, float y0, float y1, float t) { if (along) s.Box(k, w, u0 + a0, u0 + b0, y0, y1, v0 - t, v0 + t); else s.Box(k, w, u0 - t, u0 + t, y0, y1, v0 + a0, v0 + b0); }
                Bx(m, a, b, 0, h, T); if (!whole) { float c = Mathf.Lerp(a, b, 0.3f + r / 7 % 40 / 100f); if (r / 3 % 2 == 0) Bx(m, a, c, h, h + 0.2f + r / 11 % 5 * 0.08f, T - 0.01f); else Bx(m, c, b, h, h + 0.2f + r / 11 % 5 * 0.08f, T - 0.01f); Bx(limeD, a, b, h - 0.04f, h + 0.015f, T + 0.015f); }
                if (paint == null || h < 1.9f || r / 13 % 5 == 0) continue; float top = Mathf.Min(h - 0.25f, 2.9f); Bx(blackF, a, b, 0.02f, 0.55f, T + 0.012f); Bx(paint, a, b, 0.55f, top, T + 0.012f); Bx(mosaicW, a, b, 0.53f, 0.58f, T + 0.018f); if (top > 2.2f) Bx(mosaicW, a, b, top - 0.28f, top - 0.24f, T + 0.018f);
                float q0 = Mathf.Lerp(a, b, 0.22f), q1 = Mathf.Lerp(a, b, 0.78f); foreach (float q in new[] { q0, q1 }) Bx(yellowW, q - 0.03f, q + 0.03f, 0.6f, top - 0.3f, T + 0.018f); if (r / 17 % 3 == 0) Bx(r / 19 % 2 == 0 ? M("#5E8E9A", 0.1f) : plasterF, Mathf.Lerp(a, b, 0.38f), Mathf.Lerp(a, b, 0.62f), 1.05f, 1.75f, T + 0.016f);
            }
            if (along) s.Solid(u0, u1, v0 - T, v0 + T); else s.Solid(u0 - T, u0 + T, v0, v1);
        }
        /// The same with doorways left out: each gap is its middle and half its width.
        void Gapped(Site s, bool along, float at, float from, float to, float high, int seed, Material paint, params (float mid, float half)[] gaps)
        {
            float a = from; int n = 0; foreach (var (mid, half) in gaps) { if (along) Ruin(s, a, at, mid - half, at, high, seed + n++ * 7, paint); else Ruin(s, at, a, at, mid - half, high, seed + n++ * 7, paint); a = mid + half; if (Mix(seed, n) % 3 == 0) { var k = along ? Kv(s, mid, at) : Kv(s, at, mid); if (along) { foreach (int e in new[] { -1, 1 }) s.Box(k, tuffD, mid + e * half - 0.3f, mid + e * half + 0.3f, 0, 2.5f, at - 0.27f, at + 0.27f); s.Box(k, wood, mid - half - 0.3f, mid + half + 0.3f, 2.5f, 2.75f, at - 0.26f, at + 0.26f); } } }
            if (along) Ruin(s, a, at, to, at, high, seed + n * 7, paint); else Ruin(s, at, a, at, to, high, seed + n * 7, paint);
        }
        void Stump(Site s, float u, float v, float r, float h, int seed, Material m) { bool whole = Mix(seed, 3) % 3 == 0; float y = whole ? h : 0.8f + Mix(seed, 5) % 100 / 100f * h * 0.8f; var k = Kv(s, u, v); if (whole) Town.EuroColumn(k, m, s.W(u, 0, v), r, h, false, 10); else { k.Cyl(m, s.W(u, 0, v), r * 1.35f, 0.16f, 10); k.Cyl(m, s.W(u, 0.16f, v), r, y, 10, true, 0.5f, r * 0.94f); } var c = Lo(s, u, v); SolidPoly(c.x, c.y, r * 1.1f, 7, 0); }

        /// One house from its front step to its garden: W wide, D deep, s at its left corner on the street.
        void Domus(Site s, float W, float D, int seed, bool right, bool faun = false)
        {
            int r = Mix(seed, 1); float c = W / 2 + (r % 3 - 1) * 1.2f, H = 3.6f + r % 4 * 0.35f; var paint = new[] { redF, yellowW, redF, blackF, plasterF }[r / 5 % 5]; var second = r / 7 % 2 == 0 ? yellowW : redF; float hall = Mathf.Min(14.2f, D - 8), back = D - 0.24f;
            void Floor2(Material m, float u0, float u1, float v0, float v1, float y = 0.022f) => Kv(s, (u0 + u1) / 2, (v0 + v1) / 2).Ground(m, Bounds(s, u0, u1, v0, v1), y, 0.5f);
            Floor2(M("#A89878", 0.03f), 0.2f, W - 0.2f, 0.2f, back);
            // The street side: a door between two shops, each with its counter and the jars sunk into it.
            bool shopL = r / 11 % 3 != 0, shopR = r / 13 % 3 != 0; float sl = (c - 1.5f) / 2, sr = (c + 1.5f + W) / 2; var gaps = new List<(float, float)>(); if (shopL) gaps.Add((sl, 1.6f)); gaps.Add((c, 1.05f)); if (shopR) gaps.Add((sr, 1.6f)); Gapped(s, true, 0.24f, 0, W, H, seed + 11, null, gaps.ToArray());
            foreach (var (has, u) in new[] { (shopL, sl), (shopR, sr) }) if (has) { var k = Kv(s, u, 1.6f); var red2 = Mix(seed, (int)u) % 2 == 0 ? redF : mosaicW; s.Box(k, red2, u - 1.7f, u - 0.1f, 0, 0.95f, 1.1f, 1.75f); s.Box(k, red2, u - 1.7f, u - 1.05f, 0, 0.95f, 1.75f, 3.4f); s.Box(k, marble, u - 1.74f, u - 0.06f, 0.95f, 1, 1.06f, 1.79f); s.Box(k, marble, u - 1.74f, u - 1.01f, 0.95f, 1, 1.79f, 3.44f); foreach (var (a, b) in new[] { (-1.38f, 1.42f), (-0.6f, 1.42f), (-1.38f, 2.2f), (-1.38f, 2.95f) }) { k.Cyl(M("#9A5A3A", 0.1f), s.W(u + a, 1, b), 0.25f, 0.035f, 12); k.Cyl(dark, s.W(u + a, 1.035f, b), 0.19f, 0.006f, 12); } s.Solid(u - 1.7f, u - 0.1f, 1.1f, 1.75f); s.Solid(u - 1.7f, u - 1.05f, 1.75f, 3.4f); }
            Ruin(s, 0.5f, 5, c - 1.3f, 5, H, seed + 21, second); Ruin(s, c + 1.3f, 5, W - 0.3f, 5, H, seed + 22, second); Ruin(s, c - 1.3f, 0.5f, c - 1.3f, 5, H, seed + 23, paint); Ruin(s, c + 1.3f, 0.5f, c + 1.3f, 5, H, seed + 24, paint); Floor2(mosaicB, c - 1, c + 1, 0.5f, 5, 0.03f); Floor2(mosaicW, c - 0.8f, c + 0.8f, 0.7f, 4.8f, 0.036f); { var k = Kv(s, c, 2.5f); for (int i = 0; i < 5; i++) Floor2(mosaicB, c - 0.5f + i % 2 * 0.5f, c + i % 2 * 0.5f, 1.2f + i * 0.7f, 1.55f + i * 0.7f, 0.042f); if (r / 23 % 4 == 0) { k.Tube(mosaicB, s.W(c - 0.35f, 0.05f, 2.2f), s.W(c + 0.25f, 0.05f, 2.9f), 0.1f, 6); k.Dome(mosaicB, s.W(c + 0.4f, 0.03f, 3.1f), 0.17f, 0.06f, 8, 2); } }
            // The hall: rooms left and right, the pool under where the roof was open, four columns.
            float L0 = c - 5, R1 = c + 5; if (L0 > 2.6f) { Gapped(s, false, L0, 5, hall, H, seed + 31, paint, (7.2f, 0.75f), (11.6f, 0.75f)); Ruin(s, 0.5f, 9.5f, L0, 9.5f, H, seed + 32, second); } if (W - R1 > 2.6f) { Gapped(s, false, R1, 5, hall, H, seed + 33, paint, (7.2f, 0.75f), (11.6f, 0.75f)); Ruin(s, R1, 9.5f, W - 0.3f, 9.5f, H, seed + 34, second); }
            Floor2(mosaicW, c - 4.6f, c + 4.6f, 5.3f, hall - 0.3f, 0.03f); for (int i = 0; i < 4; i++) { float g = 0.3f + i * 0.28f; foreach (var (a, b, e, f) in new[] { (c - 4.6f + g, c + 4.6f - g, 5.3f + g, 5.38f + g), (c - 4.6f + g, c + 4.6f - g, hall - 0.38f - g, hall - 0.3f - g), (c - 4.6f + g, c - 4.52f + g, 5.3f + g, hall - 0.3f - g), (c + 4.52f - g, c + 4.6f - g, 5.3f + g, hall - 0.3f - g) }) if (i % 2 == 0) Floor2(mosaicB, a, b, e, f, 0.036f); }
            { float v = 9.6f; var k = Kv(s, c, v); foreach (var (a, b, e, f) in new[] { (-1.9f, 1.9f, -1.5f, -1.2f), (-1.9f, 1.9f, 1.2f, 1.5f), (-1.9f, -1.6f, -1.2f, 1.2f), (1.6f, 1.9f, -1.2f, 1.2f) }) s.Box(k, marble, c + a, c + b, 0, 0.16f, v + e, v + f); Floor2(water, c - 1.6f, c + 1.6f, v - 1.2f, v + 1.2f, 0.09f); if (r / 29 % 2 == 0) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Stump(s, c + a * 2.3f, v + b * 1.9f, 0.24f, H, seed + a * 3 + b, r / 31 % 2 == 0 ? opus : plasterF); if (faun) { s.Box(k, marble, c - 0.5f, c + 0.5f, 0.1f, 0.6f, v - 0.5f, v + 0.5f); Town.EuroStatue(k, bronzeG, s.W(c, 0.6f, v), 1.5f, s.Yaw + 180, 3); foreach (int e in new[] { -1, 1 }) k.Tube(bronzeG, s.W(c + e * 0.08f, 2.02f, v), s.W(c + e * 0.13f, 2.2f, v), 0.03f, 5, true, 0.008f); On(s, c, 0.36f, v - 0.52f, "FAVNVS", "#4A3A2A", 0.8f, 0.2f); Letters(s.W(c, 0.11f, -0.9f), s.Yaw, "HAVE", "#2B2826", 1.5f, 0.02f); FaunAt = Lo(s, c, v); FaunDoor = Lo(s, c, -1.6f); } else if (r / 37 % 3 == 0) { s.Box(k, marble, c - 0.14f, c + 0.14f, 0.1f, 0.7f, v - 0.14f, v + 0.14f); Town.EuroStatue(k, bronzeG, s.W(c, 0.7f, v), 0.9f, s.Yaw + 180, r % 5); } else { s.Box(k, marble, c - 0.7f, c + 0.7f, 0.72f, 0.8f, v + 2, v + 2.6f); foreach (int e in new[] { -1, 1 }) s.Box(k, marble, c + e * 0.55f - 0.07f, c + e * 0.55f + 0.07f, 0, 0.72f, v + 2.06f, v + 2.54f); s.Solid(c - 0.7f, c + 0.7f, v + 2, v + 2.6f); } }
            // The garden behind it, with its walk of columns and what the gardeners planted back.
            Ruin(s, 0.5f, hall, c - 2.4f, hall, H, seed + 41, second); Ruin(s, c + 2.4f, hall, W - 0.3f, hall, H, seed + 42, second); float g0 = hall + 2.2f, g1 = back - 1.9f; if (g1 - g0 > 3) { Floor2(lawn, 3, W - 3, g0, g1, 0.028f); int nx = Mathf.Max(2, Mathf.RoundToInt((W - 6) / 3.4f)); for (int i = 0; i <= nx; i++) foreach (float v in new[] { g0, g1 }) { float u = 3 + i * (W - 6) / nx; if (Mathf.Abs(u - c) < 1.3f && v == g0) continue; Stump(s, u, v, 0.26f, 3.1f, seed + i * 5 + (int)v, r / 41 % 2 == 0 ? plasterF : opus); } var q = Lo(s, c + (r % 2 == 0 ? -4 : 4), (g0 + g1) / 2); Trees(r % 2 == 0 ? Town.EuroPlant.Lemon : Town.EuroPlant.Cypress, r % 2 == 0 ? 3.4f : 7, q.x, q.y); for (int i = 0; i < 6; i++) { var w = Lo(s, 4.2f + i * (W - 8.4f) / 5, i % 2 == 0 ? g0 + 1 : g1 - 1); Town.EuroTree(L, G(w.x, w.y), i % 3 == 0 ? Town.EuroPlant.Flowers : Town.EuroPlant.Bush, 0.9f); } }
            Ruin(s, 0.24f, 0.5f, 0.24f, back, H, seed + 51, paint); if (right) Ruin(s, W - 0.24f, 0.5f, W - 0.24f, back, H, seed + 52, paint);
        }
        public static Vector2 FaunAt, FaunDoor;
        Material bronzeG => M("#4E7A66", 0.5f);

        /// A block between four streets: two rows of houses, back to back.
        void Insula(float x0, float z0, float x1, float z1, int seed)
        {
            Town.EuroBegin(L, Rect.MinMaxRect(x0, z0, x1, z1), 0.06f); Town.EuroWalk(L, Rect.MinMaxRect(x0 - 1.9f, z0 - 1.9f, x1 + 1.9f, z1 + 1.9f), 1.9f, 0, false, seed, true); K((x0 + x1) / 2, (z0 + z1) / 2).Ground(M("#A89878", 0.03f), L.R(x0 - 0.1f, z0 - 0.1f, x1 + 0.1f, z1 + 0.1f), 0.016f, 0.5f); int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 20)); float w = (x1 - x0) / n, d = (z1 - z0) / 2; for (int i = 0; i < n; i++) { Domus(At(x0 + i * w, z0, 0), w, d, Mix(seed, i * 2), i == n - 1); Domus(At(x1 - i * w, z1, 180), w, d, Mix(seed, i * 2 + 1), i == n - 1, x0 < -430 && z1 > -500 && z1 < -480 && i == 1); }
            var s = At(x0, z0, 0); Ruin(s, 0.3f, d, x1 - x0 - 0.3f, d, 3.4f, seed + 5, null);
        }

        /// Black stones polished by carts, two ruts a cart's width apart, and stepping stones so nobody had to walk in what ran down the street.
        void Basalt(float x0, float z0, float x1, float z1, string name)
        {
            bool along = x1 - x0 > z1 - z0; float len = along ? x1 - x0 : z1 - z0, mid = along ? (z0 + z1) / 2 : (x0 + x1) / 2; for (float a = 0; a < len - 0.1f; a += 40) { float b = Mathf.Min(len, a + 40); var r = along ? L.R(x0 + a, z0, x0 + b, z1) : L.R(x0, z0 + a, x1, z0 + b); var k = along ? K(x0 + (a + b) / 2, mid) : K(mid, z0 + (a + b) / 2); k.Ground(lava, r, 0.016f + (along ? 0.002f : 0), 0.7f); foreach (int e in new[] { -1, 1 }) k.Ground(rut, along ? L.R(x0 + a, mid + e * 0.72f - 0.09f, x0 + b, mid + e * 0.72f + 0.09f) : L.R(mid + e * 0.72f - 0.09f, z0 + a, mid + e * 0.72f + 0.09f, z0 + b), 0.022f, 1); }
            L.Roads.Add(L.R(x0, z0, x1, z1)); L.Map.Add((L.R(x0, z0, x1, z1), Shapes.Hex("#8E8A84"), 3)); if (along) Stroll(x0 + 6, mid, x1 - 6, mid); else Stroll(mid, z0 + 6, mid, z1 - 6);
        }
        Material rut => M("#34312F", 0.3f);
        void Steps3(float x, float z, bool along) { for (int i = -1; i <= 1; i++) { float a = x + (along ? 0 : i * 1.45f), b = z + (along ? i * 1.45f : 0); K(a, b).Box(tuffD, P(a, 0.09f, b), along ? new Vector3(0.9f, 0.18f, 0.5f) : new Vector3(0.5f, 0.18f, 0.9f), i * 4, 1, true, true); } }

        IEnumerator Scavi1()
        {
            // The blocks, then the streets between them.
            int seed = 700; for (int i = 0; i + 1 < Sx.Length; i++) for (int j = 0; j + 1 < Sz.Length; j++) { float x0 = Sx[i] + 5.4f, x1 = Sx[i + 1] - 5.4f, z0 = Sz[j + 1] + 5.4f, z1 = Sz[j] - 5.4f; Insula(x0, z0, x1, z1, seed += 13); yield return null; }
            foreach (float z in Sz) Basalt(-452, z - 3.4f, 26, z + 3.4f, null); foreach (float x in Sx) Basalt(x - 3.4f, -650, x + 3.4f, -424, null); foreach (float x in Sx) foreach (float z in Sz) { if (z > Sz[0] - 1 || z < Sz[4] + 1) continue; Steps3(x + 5, z, true); Steps3(x, z + 5, false); } yield return null;
            // Fountains at the corners, with a face that spat water.
            foreach (var (x, z) in new[] { (-350f, -484f), (-160f, -538f), (-64f, -484f), (-256f, -590f) }) { float a = x + 4.6f, b = z + 4.7f; var k = K(a, b); foreach (var (c, d, e, f) in new[] { (-0.9f, 0.9f, -0.9f, -0.7f), (-0.9f, 0.9f, 0.7f, 0.9f), (-0.9f, -0.7f, -0.7f, 0.7f), (0.7f, 0.9f, -0.7f, 0.7f) }) B(k, tuffD, a + c, a + d, 0, 0.8f, b + e, b + f); k.Ground(water, L.R(a - 0.7f, b - 0.7f, a + 0.7f, b + 0.7f), 0.62f, 0.4f); B(k, tuffD, a - 0.25f, a + 0.25f, 0.8f, 1.5f, b + 0.68f, b + 0.95f); k.Dome(tuff, P(a, 1.05f, b + 0.64f), 0.15f, 0.25f, 8, 4); k.Tube(water, P(a, 1.12f, b + 0.5f), P(a, 0.64f, b + 0.25f), 0.03f, 5); Solid(a - 0.9f, b - 0.9f, a + 0.9f, b + 0.95f); }
            Forum(); yield return null; yield return Arena(84, -672, 54, 25, 12.4f); Theatre(); yield return null; Mysteries(); yield return null; Entrance(); yield return null;
        }

        // ---------- The Forum ----------

        void Forum()
        {
            const float x0 = -522, x1 = -460, z0 = -612, z1 = -478; for (float z = z0; z < z1; z += 33.5f) K(-491, z + 16).Ground(slabs, L.R(x0, z, x1, z + 33.5f), 0.018f, 0.3f); L.Roads.Add(L.R(x0, z0, x1, z1)); K(-456, -538).Ground(slabs, L.R(x1, -542, -449, -534), 0.018f, 0.3f);
            foreach (var (a, b, c, d) in new[] { (-584f, -620f, x0, z1 + 8), (x0, -620f, -449, z0), (x0, z1, -449, z1 + 12), (x1, z0, -449, -543.4f), (x1, -532.6f, -449, z1) }) for (float x = a; x < c - 0.1f; x += 40) for (float z = b; z < d - 0.1f; z += 40) K(Mathf.Min(x + 20, c), Mathf.Min(z + 20, d)).Ground(sandP, L.R(x, z, Mathf.Min(c, x + 40), Mathf.Min(d, z + 40)), 0.012f, 0.2f);
            // Jupiter's temple at the far end, on its high foot, and the mountain over it.
            Temple(At(-491, -498, 0), 9, 26, 8.4f, 0.62f, 6, 7, 1.5f, tuff, false, true, (side, i) => side == 0 ? i != 3 : side == 2 ? i is > 0 and < 4 : side == 3 && i is 1 or 2, null, limeD); { var s = At(-491, -498, 0).In(0, 1.5f, 0); Ruin2(s, -6.4f, 12, -6.4f, 24, 5.4f); Ruin2(s, 6.4f, 12, 6.4f, 24, 4.2f); Ruin2(s, -6.4f, 24, 6.4f, 24, 4.8f); Town.EuroStatue(Kv(s, 0, 21), marble, s.W(0, 0, 21), 3.4f, 180, 2); var c = Lo(s, 0, 21); SolidPoly(c.x, c.y, 0.8f, 8, 0); }
            // Arches either side of it.
            foreach (int e in new[] { -1, 1 }) { var s = At(-491 + e * 18, -496, 0); var k = K(-491 + e * 18, -496); foreach (int f in new[] { -1, 1 }) { s.Box(k, opus, f * 3.3f - 1.1f, f * 3.3f + 1.1f, 0, 6, 0, 3); s.Solid(f * 3.3f - 1.1f, f * 3.3f + 1.1f, 0, 3); } ArchCut(k, s, 0, 3.2f, 2.2f, 6, 0, 3, opus, 2); s.Box(k, opus, -4.4f, 4.4f, 6, 8, 0, 3); s.Box(k, marble, -4.6f, 4.6f, 7.6f, 7.9f, -0.2f, 3.2f); }
            // Two floors of columns down both long sides, most of them short now.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 27; i++) { float z = z0 + 5 + i * 3.9f, x = -491 + e * 26; var s = At(x, z, 0); Stump(s, 0, 0, 0.42f, 5.2f, 900 + i * 3 + e, i % 5 == 0 ? marble : tuff); int a = Mix(900 + i * 3 + e, 3) % 3, b = Mix(900 + i * 3 + 3 + e, 3) % 3; if (a == 0 && b == 0) { s.Box(K(x, z + 2), marble, -0.45f, 0.45f, 5.2f, 6, -0.45f, 4.35f); } }
            // Bases that lost their statues, one that found a modern one: a bronze centaur with a spear.
            for (int i = 0; i < 7; i++) { float z = -596 + i * 12; if (i == 3) continue; foreach (int e in new[] { -1, 1 }) { float x = -491 + e * 19; B(K(x, z), e * i % 2 == 0 ? marble : tuffD, x - 1, x + 1, 0, 1.5f, z - 1.5f, z + 1.5f); B(K(x, z), marble, x - 1.1f, x + 1.1f, 1.5f, 1.65f, z - 1.6f, z + 1.6f); Solid(x - 1, z - 1.5f, x + 1, z + 1.5f); if ((i + e) % 3 == 0) Town.EuroStatue(K(x, z), marble, P(x, 1.65f, z), 2.2f, e * -90, i); } }
            { var s = At(-491, -566, 0); var k = K(-491, -566); s.Box(k, tuffD, -1.6f, 1.6f, 0, 1.8f, -2.6f, 2.6f); s.Solid(-1.6f, 1.6f, -2.6f, 2.6f); var m = bronzeG; Vector3 A(float u, float y, float v) => s.W(u, 1.8f + y, v); k.Tube(m, A(0, 2, 1.4f), A(0, 2.2f, -1), 0.62f, 12, true, 0.5f); foreach (var (u, v, du, dv) in new[] { (0.34f, 1.5f, 0f, 0.3f), (-0.34f, 1.5f, 0, -0.1f), (0.3f, -1, 0, -0.1f), (-0.3f, -1, 0.05f, -0.7f) }) { k.Tube(m, A(u, 1.8f, v), A(u + du, 0.9f, v + dv), 0.2f, 8, true, 0.13f); k.Tube(m, A(u + du, 0.9f, v + dv), A(u + du, 0, v + dv * 0.6f), 0.13f, 8, true, 0.1f); } k.Tube(m, A(0, 2.2f, -1.1f), A(0, 3.7f, -1.25f), 0.42f, 12, true, 0.5f); k.Dome(m, A(0, 3.95f, -1.28f), 0.26f, 0.46f, 10, 5); k.Cyl(m, A(0, 3.68f, -1.26f), 0.14f, 0.3f, 8); foreach (int e in new[] { -1, 1 }) { k.Tube(m, A(e * 0.48f, 3.55f, -1.25f), A(e * 0.85f, 2.9f, -1.4f), 0.14f, 8); k.Tube(m, A(e * 0.85f, 2.9f, -1.4f), A(e * 0.8f, 2.7f, -2), 0.11f, 8); } k.Tube(m, A(0.8f, 0.3f, -2.05f), A(0.8f, 5.2f, -2.05f), 0.05f, 6); k.Tube(m, A(0, 2.1f, 1.9f), A(0, 0.9f, 2.5f), 0.13f, 7, true, 0.03f); On(s, 0, 1.1f, -2.62f, "CENTAVRVS", "#E9DFC8", 2.4f, 0.4f); }
            // The law court on the west side: twenty-eight brick columns cut off at the same height.
            for (int i = 0; i < 2; i++) for (int j = 0; j < 9; j++) { var s = At(-566 + j * 4.6f, -596 + i * 15, 0); var k = K(-566 + j * 4.6f, -596 + i * 15); k.Cyl(opus, s.W(0, 0, 0), 0.62f, 2.4f + (i * 9 + j) * 7 % 5 * 0.25f, 12); var c = Lo(s, 0, 0); SolidPoly(c.x, c.y, 0.66f, 8, 0); } { var s = At(-574, -606, 0); K(-548, -588).Ground(mosaicW, L.R(-573, -605, -524, -572), 0.016f, 0.3f); Ruin(s, 0, 0, 49, 0, 4.6f, 1201, plasterF); Ruin(s, 0, 34, 49, 34, 4.2f, 1202, plasterF); Ruin(s, 0, 0.3f, 0, 34, 5.4f, 1203, redF); Site q = At(-571, -589, 90); var kq = K(-571, -589); q.Box(kq, tuff, -7, 7, 0, 1.8f, -2, 2); q.Solid(-7, 7, -2, 2); for (int i = 0; i < 5; i++) Town.EuroColumn(kq, marble, q.W(-6 + i * 3, 1.8f, -1.2f), 0.28f, 4.2f, true, 10); q.Box(kq, marble, -6.6f, 6.6f, 6, 6.6f, -1.6f, -0.8f); }
            Store();
            Stroll(-506, -606, -506, -504); Stroll(-476, -504, -476, -606); Someone(-494, 0.02f, -574, 20); Someone(-484, 0.02f, -520, 340); Someone(-497, 0.02f, -530, 10);
        }
        void Ruin2(Site s, float u0, float v0, float u1, float v1, float h) => Ruin(s, u0, v0, u1, v1, h, (int)(u0 * 7 + v1), redF);

        /// The store on the Forum: shelves of jars behind bars, carts, tables, and the three everybody goes quiet in front of.
        void Store()
        {
            var s = At(-533, -560, 90).In(0, 0, 0); var b = s; var k = Kv(s, 0, 3); // front faces the Forum (east): yaw -90
            s = At(-530, -560, -90); const float W = 40, D = 9; for (int i = 0; i <= 8; i++) { float u = i * W / 8; var kk = Kv(s, u, 0); s.Box(kk, opus, Mathf.Max(0, u - 0.5f), Mathf.Min(W, u + 0.5f), 0, 4.2f, 0, 1); s.Solid(Mathf.Max(0, u - 0.5f), Mathf.Min(W, u + 0.5f), 0, 1); if (i == 8) break; float c = u + W / 16; s.Box(kk, wood, u + 0.5f, u + W / 8 - 0.5f, 3.9f, 4.2f, 0.2f, 0.8f); bool open = i == 3 || i == 4; if (!open) { for (int j = 0; j < 14; j++) kk.Tube(iron, s.W(u + 0.6f + j * 0.29f, 0, 0.5f), s.W(u + 0.6f + j * 0.29f, 3.9f, 0.5f), 0.02f, 4, false); s.Box(kk, iron, u + 0.5f, u + W / 8 - 0.5f, 1.9f, 1.96f, 0.46f, 0.54f); s.Solid(u + 0.5f, u + W / 8 - 0.5f, 0.4f, 0.6f); } }
            foreach (float u in new[] { 0f, W }) { s.Box(Kv(s, u, 5), opus, u - 0.25f, u + 0.25f, 0, 4.2f, 1, D); s.Solid(u - 0.25f, u + 0.25f, 1, D); } s.Box(Kv(s, 20, D), opus, 0, W, 0, 4.2f, D - 0.4f, D); s.Solid(0, W, D - 0.4f, D); for (int i = 0; i < 2; i++) { var kk = Kv(s, 10 + i * 20, 4); kk.Ground(slabG, Bounds(s, i * 20, 20 + i * 20, 0.2f, D), 0.03f, 0.3f); s.Box(kk, telha, i * 20 - 0.3f * (1 - i), 20 + i * 20 + 0.3f * i, 4.2f, 4.4f, -0.6f, D + 0.3f); s.Box(kk, wood, i * 20 + 0.3f, 19.7f + i * 20, 4.05f, 4.2f, 1, D - 0.4f); }
            var clay = M("#A86A44", 0.06f); for (int rack = 0; rack < 6; rack++) { float u = rack < 3 ? 1 + rack * 4.6f : 25.5f + (rack - 3) * 4.6f; var kk = Kv(s, u + 2, D - 1.2f); for (int y = 0; y < 3; y++) { s.Box(kk, wood, u, u + 4, 0.5f + y * 1.15f, 0.56f + y * 1.15f, D - 1.9f, D - 0.5f); for (int i = 0; i < 9; i++) { int h = Mix(rack * 31 + y, i); float a = u + 0.25f + i * 0.44f; var o = s.W(a, 0.56f + y * 1.15f, D - 1.2f + h % 3 * 0.12f); if (h % 4 == 0) { kk.Cyl(clay, o, 0.1f, 0.2f, 8, true, 0.5f, 0.17f); kk.Cyl(clay, o + Vector3.up * 0.2f, 0.17f, 0.2f, 8, true, 0.5f, 0.07f); } else { kk.Cyl(clay, o, 0.04f, 0.3f, 8, false, 0.5f, 0.16f); kk.Cyl(clay, o + Vector3.up * 0.3f, 0.16f, 0.3f, 8, true, 0.5f, 0.07f); kk.Cyl(clay, o + Vector3.up * 0.6f, 0.06f, 0.2f, 8); foreach (int e in new[] { -1, 1 }) kk.Tube(clay, o + new Vector3(e * 0.06f, 0.75f, 0), o + new Vector3(e * 0.15f, 0.55f, 0), 0.02f, 4); } } } s.Solid(u, u + 4, D - 1.9f, D - 0.5f); foreach (float a in new[] { u + 0.05f, u + 3.95f }) s.Box(kk, wood, a - 0.05f, a + 0.05f, 0, 3.4f, D - 1.85f, D - 0.6f); }
            // Plaster poured into the hollows they left: curled up, hands at the face. Under glass, with the year.
            for (int i = 0; i < 3; i++)
            {
                float u = 16.5f + i * 3.5f, v = 5.4f; var kk = Kv(s, u, v); var m = M("#CFC8B8", 0.04f); s.Box(kk, tuffD, u - 1.3f, u + 1.3f, 0, 0.6f, v - 0.7f, v + 0.7f); Vector3 A(float a, float y, float c) => s.W(u + a, 0.6f + y, v + c); kk.Tube(m, A(-0.3f, 0.2f, 0), A(0.35f, 0.24f, 0.1f), 0.2f, 9, true, 0.24f); kk.Dome(m, A(0.62f, 0.08f, 0.02f), 0.15f, 0.3f, 9, 4); kk.Tube(m, A(-0.3f, 0.18f, 0), A(-0.2f, 0.2f, -0.42f), 0.14f, 8, true, 0.11f); kk.Tube(m, A(-0.2f, 0.2f, -0.42f), A(-0.7f, 0.12f, -0.3f), 0.1f, 7, true, 0.07f); kk.Tube(m, A(0.35f, 0.3f, 0), A(0.45f, 0.24f, -0.34f), 0.08f, 7); kk.Tube(m, A(0.45f, 0.24f, -0.34f), A(0.64f, 0.26f, -0.16f), 0.06f, 7);
                foreach (var (a, b2, c, d) in new[] { (-1.25f, 1.25f, -0.66f, -0.64f), (-1.25f, 1.25f, 0.64f, 0.66f), (-1.26f, -1.24f, -0.65f, 0.65f), (1.24f, 1.26f, -0.65f, 0.65f) }) foreach (float e in new[] { 0.62f, 1.38f }) s.Box(kk, steel, u + a, u + b2, e, e + 0.04f, v + c, v + d); foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) s.Box(kk, steel, u + a * 1.25f - 0.02f, u + a * 1.25f + 0.02f, 0.6f, 1.42f, v + c * 0.65f - 0.02f, v + c * 0.65f + 0.02f); s.Solid(u - 1.3f, u + 1.3f, v - 0.7f, v + 0.7f); On(s, u, 0.3f, v - 0.72f, "79 D.C.", "#E9DFC8", 1, 0.24f);
            }
            Someone(-536, 0.05f, -540, 90);
        }

        // ---------- Where they sat ----------

        /// Rings of stone seats cut out of a circle: from angle a0 to a1 (degrees), r0 to r1, rising from low to high. Gaps are gates on the long axis. The seats are one slope to walk on.
        void Seats(float cx, float cz, float r0, float r1, float low, float high, float a0, float a1, int sectors, int rows, bool gates)
        {
            float each = (a1 - a0) / sectors; Vector3 R(float deg, float r, float y) => P(cx + Mathf.Cos(deg * Mathf.Deg2Rad) * r, y, cz + Mathf.Sin(deg * Mathf.Deg2Rad) * r); float deep = (r1 - r0) / rows, up = (high - low) / rows; const float Gate = 2.3f;
            bool AtGate(int i) => gates && (i == 0 || i == sectors / 2);
            for (int i = 0; i < sectors; i++)
            {
                // Sector i has its middle on the gate's axis, so a gate is cut out of the middle of one.
                float m = a0 + (gates ? i : i + 0.5f) * each, lo = m - each / 2, hi = m + each / 2; var mid = R(m, (r0 + r1) / 2, 0) - P(0, 0, 0); var k = K(mid.x, mid.z); bool gate = AtGate(i);
                void Wedge(System.Func<float, Vector2> from, System.Func<float, Vector2> to)
                {
                    Vector3 F(System.Func<float, Vector2> f, float r, float y) { var q = f(r); return P(cx + q.x, y, cz + q.y); } for (int j = 0; j < rows; j++) { float ra = r0 + j * deep, rb = ra + deep, ya = j == 0 ? 0 : low + j * up, yb = low + (j + 1) * up; var mt = Mix(i, j) % 7 == 0 ? grass : Mix(i, j) % 5 == 0 ? tuffD : tuff; k.Face(tuff, F(to, ra, ya), F(to, ra, yb), F(from, ra, yb), F(from, ra, ya), Vector2.one * 0.3f); k.Face(mt, F(to, ra, yb), F(to, rb, yb), F(from, rb, yb), F(from, ra, yb), Vector2.one * 0.3f); }
                    k.Face(opus, F(from, r1, 0), F(from, r1, high), F(to, r1, high), F(to, r1, 0), Vector2.one * 0.3f);
                }
                Vector2 Ray(float deg, float r) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;
                if (!gate) Wedge(r => Ray(lo, r), r => Ray(hi, r));
                else foreach (int e in new[] { -1, 1 })
                {
                    Vector2 Side(float r) { var d = Ray(m, 1); var o = new Vector2(-d.y, d.x) * e * Gate; return d * Mathf.Sqrt(r * r - Gate * Gate) + o; } if (e < 0) Wedge(r => Ray(lo, r), Side); else Wedge(Side, r => Ray(hi, r));
                    for (int j = 0; j < rows; j++) { Vector2 p = Side(r0 + j * deep), q = Side(r0 + (j + 1) * deep); float y = low + (j + 1) * up; Vector3 A(Vector2 v, float h) => P(cx + v.x, h, cz + v.y); if (e < 0) k.Face(opus, A(p, 0), A(p, y), A(q, y), A(q, 0), Vector2.one * 0.3f); else k.Face(opus, A(q, 0), A(q, y), A(p, y), A(p, 0), Vector2.one * 0.3f); }
                }
                // Nobody walks in under the seats.
                { float from = gates ? r0 : r0 + 4.5f; Vector2 C2(Vector2 v) => new Vector2(cx + v.x, cz + v.y); if (!gate) SolidShape(new[] { C2(Ray(lo, from)), C2(Ray(lo, r1)), C2(Ray(hi, r1)), C2(Ray(hi, from)) }, 0.5f, 1.2f); else foreach (int e in new[] { -1, 1 }) { var d = Ray(m, 1); var o = new Vector2(-d.y, d.x) * e * Gate; float g = e < 0 ? lo : hi; SolidShape(new[] { C2(d * from + o), C2(d * r1 + o), C2(Ray(g, r1)), C2(Ray(g, from)) }, 0.5f, 1.2f); } }
                // What carries you: a sloping deck per sector.
                float half = r1 * Mathf.Sin(each / 2 * Mathf.Deg2Rad) + 0.1f, start = r0, off = gates ? Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(m, a0)), Mathf.Abs(Mathf.DeltaAngle(m, a0 + 180))) : 90; if (!gate) { float s1 = Mathf.Sin(off * Mathf.Deg2Rad); if (off < 80) start = Mathf.Max(r0, (Gate + half * Mathf.Cos(off * Mathf.Deg2Rad)) / s1); if (start < r1 - 2) Slope(R(m, start, Mathf.Lerp(low, high, (start - r0) / (r1 - r0))), R(m, r1, high), half); }
                else foreach (int e in new[] { -1, 1 }) { var d = Ray(m, 1); var o = new Vector2(-d.y, d.x) * e * (Gate + 4); Slope(P(cx + d.x * r0 + o.x, low, cz + d.y * r0 + o.y), P(cx + d.x * (r1 - 0.6f) + o.x, high, cz + d.y * (r1 - 0.6f) + o.y), 4); }
            }
            void Slope(Vector3 a, Vector3 b, float half) { var d = new Abroad.Deck { Name = "Seats", Half = half, Fill = true }; d.P.Add(a); d.P.Add(b); L.Decks.Add(d.Close()); }
        }

        /// The oldest arena there is: twenty thousand seats, two gates, and the stairs outside where the crowd went up.
        IEnumerator Arena(float cx, float cz, float r1, float r0, float high)
        {
            K(cx, cz).Cyl(sandP, P(cx, 0, cz), r0 - 0.05f, 0.03f, 40); Seats(cx, cz, r0, r1, 2.1f, high, 0, 360, 32, 16, true); yield return null;
            // The painted wall round the sand, and blind arches round the outside.
            for (int i = 0; i < 64; i++) { float a = (i + 0.5f) * Mathf.PI / 32; if (Mathf.Abs(Mathf.Sin(a)) * r0 < 3.4f) continue; var q = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); var at = P(cx + Mathf.Cos(a) * (r0 - 0.16f), 1.05f, cz + Mathf.Sin(a) * (r0 - 0.16f)); K(cx + Mathf.Cos(a) * r0, cz + Mathf.Sin(a) * r0).Box(i % 4 == 0 ? yellowW : redF, at, new Vector3(0.1f, 1.9f, r0 * 0.099f), q, Vector2.one, true, true); }
            for (int i = 0; i < 64; i++) { float a = (i + 0.5f) * Mathf.PI / 32, d = a * Mathf.Rad2Deg; if (Mathf.Abs(Mathf.Sin(a)) * r1 < 5) continue; bool stair = Mathf.Abs(Mathf.DeltaAngle(d, 270)) < 34; var c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var q = Quaternion.LookRotation(c); var k = K(cx + c.x * r1, cz + c.z * r1); var f = P(cx + c.x * (r1 + 0.05f), 0, cz + c.z * (r1 + 0.05f)); if (Mathf.Abs(Mathf.DeltaAngle(d, 270)) > 3) k.Box(tuffD, P(cx + c.x * r1, high + 0.45f, cz + c.z * r1), new Vector3(r1 * 0.099f, 0.9f, 0.4f), q, Vector2.one, true, true); if (stair) continue; foreach (int e in new[] { -1, 1 }) k.Box(tuff, f + q * new Vector3(e * r1 * 0.041f, 5, 0.25f), new Vector3(r1 * 0.018f, 10, 0.6f), q, Vector2.one * 0.5f, true, true); k.Box(tuff, f + q * new Vector3(0, 10.4f, 0.25f), new Vector3(r1 * 0.1f, 0.9f, 0.7f), q, Vector2.one * 0.5f, true, true); if (i % 2 == 0) k.Box(shade, f + q * new Vector3(0, 3, 0.02f), new Vector3(r1 * 0.05f, 6, 0.06f), q, Vector2.one, true, true); }
            yield return null;
            // The double stair on the south side: up from both ends to one landing and over the rim.
            float y0 = cz - r1 - 3.4f; foreach (int e in new[] { -1, 1 }) Flight("Arena stairs", 1.7f, tuff, 14, true, cx + e * 28, 0, y0, cx + e * 1.5f, high, y0); for (float x = 3; x < 26; x += 2) { float y = high * (28 - x - 2) / 26.5f; if (y < 1.2f) break; foreach (int e in new[] { -1, 1 }) SolidShape(new[] { new Vector2(cx + e * x, y0 - 1.7f), new Vector2(cx + e * (x + 2), y0 - 1.7f), new Vector2(cx + e * (x + 2), y0 + 1.7f), new Vector2(cx + e * x, y0 + 1.7f) }, 1, y - 0.7f); } SolidShape(new[] { new Vector2(cx - 3, y0 - 1.6f), new Vector2(cx + 3, y0 - 1.6f), new Vector2(cx + 3, cz - r1), new Vector2(cx - 3, cz - r1) }, 1, high - 2); Flight("Arena landing", 2.4f, tuff, 14, false, cx, high, y0 - 1.6f, cx, high, cz - r1 + 0.5f);
            L.Roads.Add(L.R(cx - r0, cz - r0, cx + r0, cz + r0)); K(20, -672).Ground(sandP, L.R(cx - r1 - 12, cz - 2.2f, cx - r0 + 0.4f, cz + 2.2f), 0.024f, 0.2f); K(cx + r1, cz).Ground(sandP, L.R(cx + r0 - 0.4f, cz - 2.2f, cx + r1 + 10, cz + 2.2f), 0.024f, 0.2f); K(24, -660).Ground(sandP, L.R(17, -676, 24, -640), 0.02f, 0.2f);
            for (int i = 0; i < 9; i++) Trees(Town.EuroPlant.Umbrella, 12, cx - 62 + i * 15, cz + r1 + 9 + i % 2 * 4); Someone(cx - 6, 0.04f, cz + 3, 60); Someone(cx + 4, 0.04f, cz - 5, 300); Stroll(cx - 14, cz - 8, cx + 14, cz - 8); Stroll(cx - 12, cz + 9, cx + 12, cz + 9);
        }
        Material sandP => sandy ??= Surf.Get("sand", "#D9C7A0", 1) ?? M("#D6C29A", 0.03f); Material sandy;

        /// The Great Theatre: half a circle in the slope, and a stage of brick and marble with three doors for kings, strangers and messengers.
        void Theatre()
        {
            const float X = -300, Z = -700; K(X, Z).Cyl(mosaicW, P(X, 0, Z), 9.8f, 0.03f, 30); Seats(X, Z, 10, 32, 0.45f, 9.2f, 0, 180, 16, 15, false); for (int i = 0; i < 32; i++) { float a = (i + 0.5f) * Mathf.PI / 32; var c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var q = Quaternion.LookRotation(c); var k = K(X + c.x * 32, Z + c.z * 32); k.Box(tuffD, P(X + c.x * 32, 9.7f, Z + c.z * 32), new Vector3(3.2f, 1, 0.5f), q, Vector2.one, true, true); if (i % 2 == 0) k.Box(tuff, P(X + c.x * 32.2f, 4.6f, Z + c.z * 32.2f), new Vector3(0.8f, 9.2f, 0.5f), q, Vector2.one * 0.5f, true, true); }
            // The ends of the half circle.
            foreach (int e in new[] { -1, 1 }) { var k = K(X + e * 21, Z - 1); for (int j = 0; j < 15; j++) { float a = 10 + j * 22 / 15f, b = a + 22 / 15f, y = 0.45f + (j + 1) * 8.75f / 15; B(k, tuff, X + Mathf.Min(e * a, e * b), X + Mathf.Max(e * a, e * b), 0, y, Z - 0.5f, Z); Solid(X + Mathf.Min(e * a, e * b), Z - 0.5f, X + Mathf.Max(e * a, e * b), Z); } }
            var s = At(X, Z - 9, 180); var ks = Kv(s, 0, 3); // you look at it from the seats: the front faces north
            s.Box(ks, tuff, -17, 17, 0, 1.1f, 0, 7); s.Box(ks, wood, -17, 17, 1.1f, 1.16f, 0, 7); { var d = new Abroad.Deck { Name = "Stage", Half = 3.4f, Fill = true }; d.P.Add(s.W(-17, 1.16f, 3.5f)); d.P.Add(s.W(17, 1.16f, 3.5f)); L.Decks.Add(d.Close()); } foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) s.Box(ks, tuffD, e * 12 - 1.2f, e * 12 + 1.2f, 0, 1.1f - i * 0.27f, -(i + 1) * 0.35f, -i * 0.35f); foreach (int e in new[] { -1, 1 }) { var d = new Abroad.Deck { Name = "Stage steps", Half = 1.2f }; d.P.Add(s.W(e * 12, 0, -1.6f)); d.P.Add(s.W(e * 12, 1.16f, 0.1f)); L.Decks.Add(d.Close()); }
            var gaps = new[] { (-10f, 1.1f), (0f, 1.5f), (10f, 1.1f) }; float u = -17; var wall = s.In(0, 1.16f, 7.4f); foreach (var (m, h) in gaps) { Tall(u, m - h); wall.Box(ks, opus, m - h, m + h, 3.2f, 7.4f, 0, 1); u = m + h; } Tall(u, 17); void Tall(float a, float b) { wall.Box(ks, opus, a, b, -1.16f, 7.4f, 0, 1); wall.Solid(a, b, 0, 1); }
            for (int i = 0; i < 10; i++) { float a = -15.4f + i * 3.42f; if (Mathf.Abs(a) < 2 || Mathf.Abs(Mathf.Abs(a) - 10) < 1.5f) continue; Town.EuroColumn(ks, i % 3 == 0 ? marble : M("#D9C2A0", 0.3f), wall.W(a, 0, -0.7f), 0.24f, 4, true, 10); var c = Lo(wall, a, -0.7f); SolidPoly(c.x, c.y, 0.32f, 6, 0); wall.Box(ks, marble, a - 0.5f, a + 0.5f, 4, 4.5f, -1.1f, 0); if (i % 2 == 0) Town.EuroStatue(ks, marble, wall.W(a, 4.5f, -0.6f), 1.7f, 0, i); }
            K(X, Z - 30).Ground(gravel, L.R(-344, -744, -256, -708.5f), 0.014f, 0.2f); K(X, -657).Ground(gravel, L.R(-262, -720, -250, -647), 0.015f, 0.2f); L.Roads.Add(L.R(-344, -744, -256, -712));
            // The gladiators' yard behind it: a lawn with a walk of red-footed columns round it.
            K(X, -762).Ground(lawn, L.R(-326, -768, -274, -736), 0.018f, 0.1f); for (int i = 0; i < 14; i++) foreach (float z in new[] { -768.5f, -735.5f }) { if (z > -740 && Mathf.Abs(i - 6.5f) < 1) continue; float x = -326 + i * 4; var k = K(x, z); k.Cyl(redF, P(x, 0, z), 0.32f, 1.1f, 10); k.Cyl(plasterF, P(x, 1.1f, z), 0.3f, 2.2f, 10); SolidPoly(x, z, 0.34f, 7, 0); } Trees(Town.EuroPlant.Umbrella, 11, -318, -744, -282, -744, -318, -760, -282, -760); Someone(X, 0.05f, -703, 0); Stroll(-334, -726, -266, -726); Benches(-312, -731, -288, -731, 3, 180);
        }

        // ---------- The Villa of the Mysteries ----------

        /// The one that kept its roof, and in it the red room: life-size people on all three walls, doing something nobody has explained since.
        void Mysteries()
        {
            var s = At(-650, -408, 180); var back = s.In(0, 0, 0); const float W = 13, D = 19, H = 4.6f; float door = 1.4f; var ko = Kv(s, 0, 1); var ki = Kv(s, 0, 10);
            Ruin(s, -W, 0.24f, -door, 0.24f, H, 3001, plasterF, true); Ruin(s, door, 0.24f, W, 0.24f, H, 3002, plasterF, true); s.Box(ko, plasterF, -door, door, 3, H, 0, 0.48f); Ruin(s, -W + 0.24f, 0.5f, -W + 0.24f, D, H, 3003, yellowW, true); Ruin(s, W - 0.24f, 0.5f, W - 0.24f, D, H, 3004, yellowW, true); Ruin(s, -W, D - 0.24f, W, D - 0.24f, H, 3005, redF, true); Ruin(s, -W + 0.5f, 8, -1.6f, 8, H, 3006, blackF, true); Ruin(s, 1.6f, 8, W - 0.5f, 8, H, 3007, blackF, true); Ruin(s, -5.2f, 8.3f, -5.2f, D - 0.5f, H, 3008, redF, true); Ruin(s, 5.2f, 8.3f, 5.2f, D - 0.5f, H, 3009, redF, true);
            ki.Ground(mosaicW, Bounds(s, -W, W, 0.3f, D), 0.03f, 0.4f); for (int i = 0; i < 9; i++) for (int j = 0; j < 8; j++) if ((i + j) % 2 == 0) ki.Ground(mosaicB, Bounds(s, -4.5f + i, -3.5f + i, 9 + j, 10 + j), 0.036f, 0.4f); s.Box(ki, wood, -W, W, H, H + 0.2f, 0, D); ki.Hip(telha, s.W(0, H + 0.2f, D / 2), W * 2 + 1.6f, D + 1.6f, 2.6f, s.Yaw, 0.3f); for (int i = 0; i < 6; i++) { float u = -10 + i * 4; Town.EuroColumn(ko, plasterF, s.W(u, 0, -2.6f), 0.26f, 3.6f, false, 10); var c = Lo(s, u, -2.6f); SolidPoly(c.x, c.y, 0.3f, 6, 0); } s.Box(ko, wood, -11, 11, 3.6f, 3.8f, -2.9f, 0); ko.Ground(slabG, Bounds(s, -12, 12, -3.6f, 0), 0.026f, 0.4f); On(s, 0, 3.7f, -2.93f, "VILLA DEI MISTERI", "#F6EBD2", 5, 0.24f);
            // The people of the red room, painted on red between dark bands.
            string[] skin2 = { "#D9A679", "#C98E62", "#E3B88E" }, cloth2 = { "#E9DDC0", "#7A4A6E", "#D8A23C", "#5E7A5A", "#C9B49A", "#8E6A3E" }, fold2 = { "#BBA982", "#57304C", "#A4761F", "#40583E", "#9A8464", "#624522" };
            void Person(Site q, float u, int n)
            {
                float y = 0.74f, h = 2.3f + n % 3 * 0.06f; int e = n % 2 == 0 ? 1 : -1, pose = n % 4; var cl = M(cloth2[n % 6], 0.08f); var fo = M(fold2[n % 6], 0.08f); var sk = M(skin2[n % 3], 0.1f); var hair = M("#4A2E22", 0.1f);
                // Flat shapes a hair in front of the plaster; points go round clockwise as you look at them, x counted toward where the figure faces.
                void Poly(Material m, float o, params float[] p) { Vector3 A(int i) => q.W(u + e * p[i * 2] * h, y + p[i * 2 + 1] * h, -0.03f - o); for (int i = 1; i + 1 < p.Length / 2; i++) if (e > 0) ki.Tri(m, A(0), A(i), A(i + 1), Vector2.zero, Vector2.up, Vector2.one); else ki.Tri(m, A(0), A(i + 1), A(i), Vector2.zero, Vector2.up, Vector2.one); }
                void Oval(Material m, float o, float cx, float cy, float rx, float ry) { var p = new float[28]; for (int i = 0; i < 14; i++) { float a = -i * Mathf.PI / 7; p[i * 2] = cx + Mathf.Cos(a) * rx; p[i * 2 + 1] = cy + Mathf.Sin(a) * ry; } Poly(m, o, p); }
                void Limb(Material m, float o, float x0, float y0, float x1, float y1, float w0, float w1) { var d = new Vector2(x1 - x0, y1 - y0).normalized; var p = new Vector2(-d.y, d.x); Poly(m, o, x0 + p.x * w0, y0 + p.y * w0, x1 + p.x * w1, y1 + p.y * w1, x1 - p.x * w1, y1 - p.y * w1, x0 - p.x * w0, y0 - p.y * w0); Oval(m, o, x1, y1, w1 * 1.1f, w1 * 1.2f); }
                foreach (float f in new[] { -0.05f, 0.05f }) Oval(sk, 0.001f, f + 0.02f, 0.012f, 0.035f, 0.014f); Poly(cl, 0.002f, -0.1f, 0.02f, -0.085f, 0.28f, -0.055f, 0.5f, 0.05f, 0.5f, 0.075f, 0.3f, 0.12f, 0.025f, 0.05f, 0.04f, 0, 0.015f, -0.05f, 0.035f); foreach (float f in new[] { -0.06f, -0.015f, 0.04f, 0.075f }) Limb(fo, 0.004f, f * 0.5f, 0.46f, f, 0.05f, 0.002f, 0.005f);
                Poly(cl, 0.003f, -0.055f, 0.48f, -0.075f, 0.7f, -0.03f, 0.745f, 0.035f, 0.745f, 0.07f, 0.69f, 0.05f, 0.48f); Limb(fo, 0.005f, -0.05f, 0.7f, 0.05f, 0.5f, 0.004f, 0.006f); Limb(fo, 0.005f, -0.056f, 0.5f, 0.052f, 0.5f, 0.006f, 0.006f); Limb(sk, 0.006f, 0, 0.74f, 0.008f, 0.79f, 0.02f, 0.018f); Oval(hair, 0.005f, -0.016f, 0.865f, 0.05f, 0.052f); Oval(sk, 0.007f, 0.01f, 0.852f, 0.037f, 0.05f); Poly(sk, 0.007f, 0.043f, 0.866f, 0.06f, 0.843f, 0.043f, 0.838f); Oval(hair, 0.008f, -0.048f, 0.85f, 0.024f, 0.022f); Oval(hair, 0.008f, -0.004f, 0.9f, 0.038f, 0.018f); Oval(hair, 0.009f, 0.028f, 0.862f, 0.005f, 0.004f);
                if (pose == 0) { Limb(sk, 0.008f, 0.05f, 0.7f, 0.12f, 0.6f, 0.018f, 0.014f); Limb(sk, 0.008f, 0.12f, 0.6f, 0.19f, 0.68f, 0.014f, 0.011f); } else if (pose == 1) { Limb(sk, 0.008f, 0.05f, 0.7f, 0.13f, 0.63f, 0.018f, 0.014f); Limb(sk, 0.008f, 0.13f, 0.63f, 0.2f, 0.65f, 0.014f, 0.011f); Oval(M("#C9A227", 0.4f), 0.01f, 0.2f, 0.672f, 0.07f, 0.014f); Oval(M("#7E9A4A", 0.1f), 0.011f, 0.19f, 0.69f, 0.03f, 0.014f); } else if (pose == 2) { Limb(sk, 0.008f, 0.05f, 0.71f, 0.11f, 0.8f, 0.018f, 0.014f); Limb(sk, 0.008f, 0.11f, 0.8f, 0.09f, 0.92f, 0.014f, 0.011f); Poly(cl, 0.004f, -0.09f, 0.66f, -0.13f, 0.86f, -0.04f, 0.96f, 0.08f, 0.94f, 0.1f, 0.92f, -0.03f, 0.93f, -0.1f, 0.84f, -0.06f, 0.68f); } else { Limb(cl, 0.008f, 0.05f, 0.7f, 0.08f, 0.58f, 0.024f, 0.022f); Limb(sk, 0.009f, 0.08f, 0.58f, 0.02f, 0.62f, 0.014f, 0.011f); Limb(M("#8E6A3E", 0.1f), 0.01f, 0.1f, 0.3f, 0.1f, 0.96f, 0.004f, 0.004f); Oval(M("#5E7A3A", 0.1f), 0.011f, 0.1f, 0.97f, 0.018f, 0.032f); }
            }
            foreach (var (q, len) in new[] { (s.In(-5.2f + 0.26f, 0, 8.4f, -90).In(0, 0, 0), 9.8f), (s.In(5.2f - 0.26f, 0, D - 0.6f, 90), 9.8f) }) { q.Box(ki, redF, 0, len, 0.7f, 3.2f, -0.02f, 0); q.Box(ki, M("#3E5A4A", 0.1f), 0, len, 0.5f, 0.72f, -0.03f, 0); for (int i = 0; i < 9; i++) Person(q, 0.7f + i * (len - 1.4f) / 8, i * 5 + (int)len + 2); for (int i = 0; i < 5; i++) q.Box(ki, blackF, i * len / 4 - 0.05f, i * len / 4 + 0.05f, 0.7f, 3.2f, -0.024f, 0); q.Box(ki, yellowW, 0, len, 3.2f, 3.34f, -0.03f, 0); } { var q = s.In(-4.9f, 0, D - 0.5f); q.Box(ki, redF, 0, 9.8f, 0.7f, 3.2f, -0.02f, 0); for (int i = 0; i < 9; i++) Person(q, 0.7f + i * 1.05f, i * 7 + 1); q.Box(ki, yellowW, 0, 9.8f, 3.2f, 3.34f, -0.03f, 0); q.Box(ki, M("#3E5A4A", 0.1f), 0, 9.8f, 0.5f, 0.72f, -0.03f, 0); }
            foreach (float u in new[] { -3f, 3 }) { ki.Cyl(iron, s.W(u, H - 0.5f, 13), 0.16f, 0.14f, 8); ki.Cyl(warm, s.W(u, H - 0.56f, 13), 0.13f, 0.06f, 8); ki.Tube(iron, s.W(u, H - 0.4f, 13), s.W(u, H, 13), 0.01f, 4); } var me = Lo(s, 1.4f, 11); Someone(me.x, 0.04f, me.y, 90); Trees(Town.EuroPlant.Cypress, 9, -668, -404, -632, -404, -672, -414, -628, -414); Trees(Town.EuroPlant.Olive, 5, -676, -426, -624, -426);
            built.Add(Rect.MinMaxRect(-664, -428, -636, -402));
        }

        // ---------- The gate ----------

        /// Where the buses stop: tickets, hats, lemons as big as your head, and the wall with the way in.
        void Entrance()
        {
            K(-24, -408).Ground(slabs, L.R(-70, -422, 24, -398), 0.014f, 0.4f); L.Roads.Add(L.R(-70, -422, 24, -398)); foreach (int e in new[] { -1, 1 }) { var s = At(-64 + 0, -423, 0); }
            // The old city wall along the north, with a gate where each street comes out.
            float a = -462; foreach (float x in new[] { -446f, -350, -256, -160, -64, 20 }) { Wall2(a, x - 3.6f); a = x + 3.6f; } Wall2(a, 34); void Wall2(float x0, float x1) { if (x1 - x0 < 1) return; for (float x = x0; x < x1 - 0.1f; x += 8) { float b = Mathf.Min(x1, x + 8); float h = 3.6f + Mix((int)x, 9) % 20 * 0.08f; B(K(x + 4, -423), Mix((int)x, 2) % 3 == 0 ? tuffD : tuff, x, b, 0, h, -423.6f, -422.2f); B(K(x + 4, -423), tuffD, x + 1, x + 3, h, h + 0.5f, -423.6f, -422.2f); } Solid(x0, -423.6f, x1, -422.2f); }
            { var s = At(-64, -421.6f, 180); var k = K(-64, -421); foreach (int e in new[] { -1, 1 }) { s.Box(k, tuff, e * 4.6f - 1.2f, e * 4.6f + 1.2f, 0, 6, -0.6f, 2.2f); s.Solid(e * 4.6f - 1.2f, e * 4.6f + 1.2f, -0.6f, 2.2f); } s.Box(k, tuff, -5.8f, 5.8f, 5, 7.4f, -0.6f, 2.2f); s.Box(k, marble, -6, 6, 7.4f, 7.7f, -0.8f, 2.4f); On(s, 0, 6.2f, -0.64f, "POMPEI · SCAVI", "#8E2A20", 7, 0.8f); }
            { var s = At(-36, -404, 0); var k = K(-36, -402); s.Box(k, redF, -6, 6, 0, 3.4f, 0, 4); s.Box(k, telha, -6.5f, 6.5f, 3.4f, 3.6f, -1.4f, 4.4f); for (int i = 0; i < 4; i++) { float u = -4.2f + i * 2.8f; Opening(k, s, u, 1, 1.5f, 1.3f, false, white, warm, 0.1f); s.Box(k, marble, u - 0.9f, u + 0.9f, 0.9f, 0.98f, -0.35f, 0); } s.Solid(-6, 6, -0.1f, 4); On(s, 0, 2.95f, -0.06f, "BIGLIETTERIA · TICKETS", "#F6EBD2", 8, 0.44f); foreach (float x in new[] { -42f, -38.5f, -33 }) Someone(x, 0.02f, -406.5f, 0); }
            string[] c = { "#F2C230", "#8E2A22", "#2F6B9A", "#4E6E52", "#F2C230" }; for (int i = 0; i < 5; i++) { float x = -14 + i * 7; if (i == 0 || i == 4) { Stand(x, -418, 0, c[i], 1459 + i); for (int j = 0; j < 12; j++) K(x, -418).Dome(M("#F2D43A", 0.3f), P(x - 1.3f + j % 6 * 0.5f, 0.82f + j / 6 * 0.14f, -418.3f + j / 6 * 0.25f), 0.13f, 0.28f, 7, 4); } else Stand(x, -418, 0, c[i], 1459 + i); } Lamps(-66, -400, 20, -400, 6); Trees(Town.EuroPlant.Umbrella, 11, -74, -404, 30, -404, 30, -418); Benches(-60, -400.6f, -48, -400.6f, 2, 180); foreach (var (x, h) in new[] { (-90f, "#E9E4DA"), (-104f, "#C8322E") }) Coach(x, -399.4f, h); Stroll(-68, -410, 20, -410);
            Woods(-240, -720, 10, 300, 130, 708, (x, z) => z < -660 && z > -790 && (x < -360 || x > -236 && x < 14), Town.EuroPlant.Umbrella, Town.EuroPlant.Cypress, Town.EuroPlant.Olive); Woods(-600, -560, 20, 150, 60, 709, (x, z) => x < -580 && x > -700, Town.EuroPlant.Umbrella, Town.EuroPlant.Cypress, Town.EuroPlant.Olive); Woods(60, -520, 12, 110, 60, 710, (x, z) => x > 32 && z > -604 && z < -400, Town.EuroPlant.Umbrella, Town.EuroPlant.Cypress, Town.EuroPlant.Olive);
        }
        /// A tour bus, asleep with its door open.
        void Coach(float x, float z, string hex)
        {
            var s = At(x, z, 0); var k = K(x, z); var m = M(hex, 0.6f); s.Box(k, m, -5.6f, 5.6f, 0.45f, 3.3f, -1.25f, 1.25f); s.Box(k, dark, -5.3f, 5.3f, 1.6f, 2.7f, -1.28f, 1.28f); s.Box(k, glass, 5.5f, 5.64f, 1.3f, 2.9f, -1.15f, 1.15f); s.Box(k, white, -5.62f, 5.62f, 3.3f, 3.4f, -1.2f, 1.2f); foreach (float u in new[] { -3.4f, 3.6f }) foreach (int e in new[] { -1, 1 }) k.Tube(dark, s.W(u, 0.5f, e * 1.0f), s.W(u, 0.5f, e * 1.3f), 0.5f, 14); On(s, 0, 1.1f, -1.3f, "VESUVIO EXPRESS", hex == "#C8322E" ? "#F6EBD2" : "#C8322E", 5, 0.5f); s.Solid(-5.6f, 5.6f, -1.28f, 1.28f);
        }
    }
}
