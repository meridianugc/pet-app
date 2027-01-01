using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What fills a capital once everything big stands: patterns in the paving of its squares, the things people put on squares (flower beds, kiosks, chess tables,
    /// buskers, fountains you can run through), hedges and playgrounds on its lawns, and round the town the fields that feed it. Nothing here has a place written down:
    /// it looks for floor that's free, away from doors, sights, jobs, dance floors and where people stroll, so it fits whatever stands there already.
    public abstract partial class Capital
    {
        /// What grows round the town: 0 wheat, 1 hay and a tractor, 2 cows, 3 sunflowers, 4 fruit trees, 5 sheep, 6 vines, 7 vegetables.
        protected virtual int[] Crops => new[] { 0, 2, 3, 4, 1, 6, 5, 7, 0, 3 };

        protected Material inlayL => lime; protected Material inlayD => inlay ??= Surf.Get("slabs", "#7E7468", 1) ?? limeD; Material inlay;
        void Yarded(float x0, float z0, float x1, float z1, Material m, float y)
        {
            if (x1 - x0 < 13 || z1 - z0 < 13 || m == null || m == asph || m == asphalt || m == water || m == field || m == snowM) return; bool green = m == grass || m == lawn;
            var q = new Plaza { R = Rect.MinMaxRect(x0, z0, x1, z1), M = m, Y = y, Green = green, Stone = !green && m != gravel && m != dry && m != sand && m != oak && m != teak }; if (q.Stone) q.Inlay = m == limeD || m == granite || m == pretaP || m == slate || m == cobble || m == slabG ? inlayL : inlayD;
            q.Nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0 - 5) / 8)); q.Nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0 - 5) / 8)); q.Px = (x1 - x0 - 5) / q.Nx; q.Pz = (z1 - z0 - 5) / q.Nz; yards.Add(q);
        }

        protected override int Things => 420;
        protected override Town.EuroPlant YardPlant => Its.Yard; protected override Town.EuroPlant YardTall => Its.BankA;
        protected override void Hushed() { if (Its.Do.name != null) { quiet.Add(P(Its.Do.x, Its.Do.z)); quiet.Add(P(Its.Do.x, Its.Do.z - 3)); } }
        protected override Material BedStone => lime; protected override Material BedDark => limeD;

        /// Call it when all of the city stands and its spots are known.
        /// Hoods over the first-floor windows, flower boxes, bars on the ground floor, lanterns, rain pipes, plaques, air vents and now and then a flag.
        protected override void WallLife(Kit k, Site s, float u0, int n, float w, float high, int floors, float f, Material trim)
        {
            if (n < 2 || f < 2.2f) return; var foot = s.W(u0, 0, 0); if (foot.y - L.W(0, 0, 0).y > 30) return; int seed = Mathf.Abs(Mathf.RoundToInt(foot.x * 3 + foot.z * 7)); float half = Mathf.Min(w * 0.42f, f * 0.5f) / 2; bool bars = seed % 3 == 0, boxes = seed % 3 != 1;
            for (int i = 0; i <= n; i++)
            {
                float u = u0 + i * w; int h = seed + i * 13;
                if (i > 0 && i < n)
                {
                    if (i % 2 == 1) { var a = s.W(u, 3.1f, -0.26f); var b = s.W(u, 3.25f, -0.62f); k.Tube(iron, a, b, 0.025f, 4); k.Cyl(iron, s.W(u, 2.72f, -0.62f), 0.11f, 0.05f, 6); k.Cyl(warm, s.W(u, 2.77f, -0.62f), 0.09f, 0.3f, 6, false, 0.5f, 0.13f); k.Cyl(iron, s.W(u, 3.07f, -0.62f), 0.17f, 0.16f, 6, true, 0.5f, 0.02f); }
                    else if (i % 4 == 0) { k.Tube(leadG, s.W(u, 0.2f, -0.32f), s.W(u, high - 1.2f, -0.32f), 0.06f, 6, false); for (float y = 1.4f; y < high - 1.4f; y += 2.6f) k.Tube(iron, s.W(u, y, -0.32f), s.W(u, y + 0.08f, -0.32f), 0.085f, 6); k.Cyl(leadG, s.W(u, high - 1.7f, -0.34f), 0.08f, 0.4f, 6, true, 0.5f, 0.17f); }
                    else if (h % 3 == 0) { s.Box(k, brassy, u - 0.24f, u + 0.24f, 1.5f, 1.85f, -0.285f, -0.26f); s.Box(k, blackG, u - 0.17f, u + 0.17f, 1.6f, 1.63f, -0.29f, -0.28f); s.Box(k, blackG, u - 0.17f, u + 0.12f, 1.69f, 1.72f, -0.29f, -0.28f); }
                    if (i % 4 == 2 && n > 6 && high > 8) { var a = s.W(u, 1.5f + f + 0.6f, -0.26f); var b = s.W(u, 1.5f + f + 2.2f, -1.7f); k.Tube(white, a, b, 0.035f, 5); var c = Vector3.Lerp(a, b, 0.35f); var m = M(FlagHex(h), 0.06f); k.Quad(m, c, b, b + Vector3.down * 1.5f, c + Vector3.down * 1.5f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, b, c, c + Vector3.down * 1.5f, b + Vector3.down * 1.5f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                }
                if (i == n) break; float x = u + w / 2; if (h % 4 == 0) { s.Box(k, iron, x - 0.35f, x + 0.35f, 0.35f, 0.75f, -0.33f, -0.3f); for (int j = 0; j < 4; j++) s.Box(k, blackG, x - 0.3f, x + 0.3f, 0.41f + j * 0.08f, 0.44f + j * 0.08f, -0.34f, -0.33f); }
                if (bars && f > 2.6f) { float top = 1.5f + f * 0.62f; for (int j = 0; j < 6; j++) { float b = x - half + (j + 0.5f) * half / 3; k.Tube(iron, s.W(b, 1.5f, -0.3f), s.W(b, top, -0.3f), 0.018f, 4, false); } for (int j = 0; j < 3; j++) { float y = Mathf.Lerp(1.6f, top - 0.1f, j / 2f); s.Box(k, iron, x - half, x + half, y - 0.02f, y + 0.02f, -0.315f, -0.285f); } }
                if (floors > 1)
                {
                    float y = 1.5f + f, up = y + f * 0.7f + 0.28f; if (f > 3) { s.Box(k, trim, x - half - 0.5f, x + half + 0.5f, up, up + 0.16f, -0.42f, 0); if (seed % 2 == 0) { var a = s.W(x - half - 0.5f, up + 0.16f, -0.36f); var b = s.W(x, up + 0.16f + half * 0.55f, -0.36f); var c = s.W(x + half + 0.5f, up + 0.16f, -0.36f); k.Tri(trim, a, b, c, Vector2.zero, Vector2.up, Vector2.right); var back = s.W(0, 0, 0) - s.W(0, 0, -0.36f); k.Face(trim, a, a + back, b + back, b, 0.5f * Vector2.one); k.Face(trim, b, b + back, c + back, c, 0.5f * Vector2.one); } }
                    if (boxes && h % 5 != 0) { s.Box(k, clayPot, x - half * 0.9f, x + half * 0.9f, y - 0.02f, y + 0.24f, -0.56f, -0.26f); for (int j = 0; j < 4; j++) k.Dome(j % 2 == 0 ? green : M(BloomHex(h + j), 0.1f), s.W(x - half * 0.66f + j * half * 0.44f, y + 0.2f, -0.41f), half * 0.27f, 0.24f, 6, 2); }
                }
            }
        }
        static string FlagHex(int h) => new[] { "#B8322E", "#2A5A9E", "#E8C23A", "#2E7A4E", "#7A2E5E" }[Mathf.Abs(h) % 5];
        static string BloomHex(int h) => new[] { "#D8433A", "#E87AA8", "#F2C84A", "#F4F1E8", "#9A5AC8" }[Mathf.Abs(h) % 5];
        Material leadG => M("#6E7672", 0.4f); Material brassy => M("#B8923E", 0.7f); protected Material clayPot => M("#9A5236", 0.06f);
        protected override IEnumerator Dress() => DressYards();

        // ---------- Fields ----------

        readonly List<(Vector2 at, int crop)> farms = new List<(Vector2, int)>(); const float FarmX = 31, FarmZ = 21;
        /// Fields wherever the land is flat, dry and nobody's, close to town first. Called after the villages have their places.
        void Farms()
        {
            farms.Clear(); if (Crops.Length == 0) return; var tries = new List<(float rank, Vector2 at)>(); for (float x = -900; x <= 900; x += 38) for (float z = -800; z <= 540; z += 29) tries.Add((Mathf.Max(Mathf.Abs(x), Mathf.Abs(z + 40)) + Hash(x + Its.Z * 0.01f, z) * 260, new Vector2(x, z))); tries.Sort((a, b) => a.rank.CompareTo(b.rank));
            foreach (var (_, c) in tries)
            {
                if (farms.Count == 34) break; if (c.x > City.xMin - 46 && c.x < City.xMax + 46 && c.y > City.yMin - 36 && c.y < City.yMax + 36 || Mathf.Abs(c.x - SX) < HillReach + 46 && c.y > SZ + 60 || Kept(c.x, c.y, 34)) continue; bool ok = true; foreach (var h in hamlets) if (Mathf.Abs(h.x - c.x) < 78 && Mathf.Abs(h.y - c.y) < 66) { ok = false; break; } foreach (var (h, _) in farms) if (Mathf.Abs(h.x - c.x) < FarmX * 2 + 8 && Mathf.Abs(h.y - c.y) < FarmZ * 2 + 8) { ok = false; break; } if (!ok || IsWet(Rect.MinMaxRect(c.x - FarmX - 8, c.y - FarmZ - 8, c.x + FarmX + 8, c.y + FarmZ + 8))) continue;
                for (float x = -FarmX - 2; ok && x <= FarmX + 2; x += 11) for (float z = -FarmZ - 2; ok && z <= FarmZ + 2; z += 11.5f) if (Mathf.Abs(Height(c.x + x, c.y + z)) > 1.2f || NearWay(c.x + x, c.y + z, 4) || OnPad(c.x + x, c.y + z, 18)) ok = false; if (!ok) continue; farms.Add((c, Crops[farms.Count % Crops.Length]));
            }
            foreach (var (c, _) in farms) Level(c.x - FarmX - 1, c.y - FarmZ - 1, c.x + FarmX + 1, c.y + FarmZ + 1, 0);
        }
        IEnumerator Fields()
        {
            int n = 0; foreach (var (c, crop) in farms)
            {
                n++; bool free = true; for (float x = -FarmX; free && x <= FarmX; x += 7) for (float z = -FarmZ; free && z <= FarmZ; z += 7) if (L.Hit(new Vector2(Its.X + c.x + x, Its.Z + c.y + z))) free = false; if (!free) continue; built.Add(Rect.MinMaxRect(c.x - FarmX, c.y - FarmZ, c.x + FarmX, c.y + FarmZ)); Field(c, crop, n); yield return null;
            }
        }
        void Field(Vector2 c, int crop, int n)
        {
            float x0 = c.x - FarmX, x1 = c.x + FarmX, z0 = c.y - FarmZ, z1 = c.y + FarmZ; var soil = Surf.Get("grass", "#7A5C3C", 1.4f, false) ?? gravel; soil = PocketPet.Look.Dirt(1); Vector3 V(float a, float b, float d) => new Vector3(a, b, d);
            void Pole(float ax, float az, float bx, float bz) { float len = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(bz - az)); int m = Mathf.Max(1, Mathf.RoundToInt(len / 16)); for (int i = 0; i < m; i++) Town.EuroPoleFence(L, G(Mathf.Lerp(ax, bx, i / (float)m), Mathf.Lerp(az, bz, i / (float)m)), G(Mathf.Lerp(ax, bx, (i + 1f) / m), Mathf.Lerp(az, bz, (i + 1f) / m))); Solid(Mathf.Min(ax, bx) - 0.12f, Mathf.Min(az, bz) - 0.12f, Mathf.Max(ax, bx) + 0.12f, Mathf.Max(az, bz) + 0.12f); }
            // A strip of crop along the field, in lengths that go out of sight on their own.
            void Row(float z, float half, float high, Material m, Material ears = null) { for (int i = 0; i < 2; i++) { float a = Mathf.Lerp(x0 + 1.5f, x1 - 1.5f, i / 2f), b = Mathf.Lerp(x0 + 1.5f, x1 - 1.5f, (i + 1) / 2f); var k = K((a + b) / 2, z); k.Box(m, P((a + b) / 2, high / 2, z), V(b - a, high, half * 2), Quaternion.identity, Vector2.one * 0.8f); if (ears != null) k.Box(ears, P((a + b) / 2, high + 0.05f, z), V(b - a, 0.1f, half * 1.3f), Quaternion.identity, Vector2.one * 0.8f); } }
            switch (crop)
            {
                case 0: { Pave(x0, z0, x1, z1, soil, 0.014f); var w = Surf.Get("grass", "#D2A94A", 0.7f, true) ?? field; var w2 = Surf.Get("grass", "#E3C36A", 0.6f, true) ?? field; for (float z = z0 + 1.4f; z < z1 - 1; z += 1.35f) if (Mathf.Abs(z - c.y) > 1.2f) Row(z, 0.52f, 0.62f + Hash(z, n) * 0.12f, w, w2); break; }
                case 1:
                    { Pave(x0, z0, x1, z1, field, 0.014f); for (int i = 0; i < 9; i++) Town.EuroBale(L, G(Mathf.Lerp(x0 + 6, x1 - 6, Hash(i, n)), z0 + 4 + i * (FarmZ * 2 - 8) / 8), Hash(n, i) * 180, i % 4 == 0); for (int i = 0; i < 9; i++) { float bx = Mathf.Lerp(x0 + 6, x1 - 6, Hash(i, n)), bz = z0 + 4 + i * (FarmZ * 2 - 8) / 8; Solid(bx - 0.6f, bz - 0.6f, bx + 0.6f, bz + 0.6f); } Town.EuroTractor(L, G(c.x + 14, c.y - 9), 65, n); Solid(c.x + 12.4f, c.y - 10.4f, c.x + 15.6f, c.y - 7.6f); for (float z = z0 + 2; z < z1; z += 2.6f) Pave2(x0 + 1, z, x1 - 1, z + 0.7f, grass, 0.02f); break; }
                case 2: case 5:
                    {
                        float gate = c.x - 3; Pole(x0, z1, x1, z1); Pole(x0, z0, x0, z1); Pole(x1, z0, x1, z1); Pole(x0, z0, gate, z0); Pole(gate + 6, z0, x1, z0); for (int i = 0; i < (crop == 2 ? 7 : 12); i++) { var at = G(Mathf.Lerp(x0 + 5, x1 - 5, Hash(i, n * 2)), Mathf.Lerp(z0 + 5, z1 - 5, Hash(n * 3, i))); float yaw = Hash(i * 2, n) * 360; if (crop == 2) Town.EuroCow(L, at, yaw, i + n); else Town.EuroSheep(L, at, yaw, i + n); float h = crop == 2 ? 0.55f : 0.36f, lx = at.x - Its.X, lz = at.z - Its.Z; Solid(lx - h, lz - h, lx + h, lz + h); }
                        // A shed open to the south, a trough, a stack of hay.
                        var s = At(x1 - 8, z1 - 7, 0); var k = K(x1 - 8, z1 - 7); s.Box(k, oak, -4, 4, 0, 2.6f, 4.9f, 5.1f); s.Solid(-4, 4, 4.8f, 5.1f); foreach (int e in new[] { -1, 1 }) { s.Box(k, oak, e * 4 - 0.1f, e * 4 + 0.1f, 0, 2.6f, 0, 5); s.Solid(e * 4 - 0.15f, e * 4 + 0.15f, 0, 5); for (int i = 0; i < 4; i++) s.Box(k, wood, e * 4 - 0.13f, e * 4 + 0.13f, 0.4f + i * 0.6f, 0.46f + i * 0.6f, 0, 5); } k.Gable(shingle, oak, s.W(0, 2.6f, 2.5f), 9, 6, 1.5f, 0, 0.3f); for (int i = 0; i < 5; i++) { s.Box(k, field, -3.6f + i % 3 * 1.3f, -2.4f + i % 3 * 1.3f, i / 3 * 0.55f, i / 3 * 0.55f + 0.52f, 3.6f, 4.7f); } s.Solid(-3.6f, 0.2f, 3.6f, 4.8f); s.Box(k, steel, -2, 0.4f, 0.1f, 0.6f, -4, -3.3f); s.Box(k, water, -1.93f, 0.33f, 0.52f, 0.58f, -3.93f, -3.37f); s.Box(k, steel, -2, 0.4f, 0.58f, 0.64f, -4, -3.94f); s.Box(k, steel, -2, 0.4f, 0.58f, 0.64f, -3.36f, -3.3f); s.Solid(-2, 0.4f, -4, -3.3f); break;
                    }
                case 3:
                    { Pave(x0, z0, x1, z1, soil, 0.014f); var stem = M("#5E8A38", 0.1f); var head = M("#F0B81E", 0.25f); var eye = M("#4A3018", 0.1f); for (float z = z0 + 2; z < z1 - 1.5f; z += 2.3f) { if (Mathf.Abs(z - c.y) < 1.6f) continue; Row(z, 0.34f, 0.95f, leafy); for (float x = x0 + 5; x < x1; x += 10) { float zz = z; var at = G(x, z); Town.EuroSwap(L, at, 5, 1.9f, (k, p) => { for (int i = 0; i < 6; i++) k.Box(head, p + V(-4.2f + i * 1.7f, 1.42f + Hash(i + x, zz) * 0.25f, 0), V(0.42f, 0.42f, 0.1f), Quaternion.Euler(24, 180, 0), Vector2.one * 0.5f, true, true); }, (k, p) => { for (int i = 0; i < 12; i++) { float h = 1.4f + Hash(i + x, zz) * 0.32f; var o = p + V(-4.5f + i * 0.82f, 0, Mathf.Sin(i * 3.1f) * 0.16f); k.Tube(stem, o + V(0, 0.7f, 0), o + V(0, h, 0), 0.022f, 4, false); var t = Quaternion.Euler(24, 180 + Mathf.Sin(i + x) * 16, 0); var f = o + V(0, h, 0) + t * V(0, 0, 0.05f); k.Tube(head, f, f + t * V(0, 0, 0.02f), 0.21f, 9, true, 0.25f); k.Tube(eye, f + t * V(0, 0, 0.02f), f + t * V(0, 0, 0.04f), 0.11f, 9); } }); } } break; }
                case 4:
                    { for (int i = 0; i < 7; i++) for (int j = 0; j < 4; j++) { float x = x0 + 5 + i * 8.6f, z = z0 + 5.5f + j * 10.3f; Trees(n % 3 == 0 ? Town.EuroPlant.Cherry : n % 3 == 1 && Its.Grass != "#74994C" ? Town.EuroPlant.Olive : Town.EuroPlant.Lemon, 3.6f, x, z); if ((i + j) % 3 == 0) Crates(x + 1.7f, z + 0.4f, i + j + n); } var k = K(c.x + 1, c.y); foreach (int e in new[] { -1, 1 }) k.Tube(oak, P(c.x - 4.6f + e * 0.25f, 0, c.y - 1), P(c.x - 4.2f + e * 0.14f, 3.2f, c.y - 0.2f), 0.035f, 5); for (int i = 1; i < 9; i++) { float t = i / 9f, w = Mathf.Lerp(0.25f, 0.14f, t); var o = Vector3.Lerp(P(c.x - 4.6f, 0, c.y - 1), P(c.x - 4.2f, 3.2f, c.y - 0.2f), t); k.Tube(oak, o - V(w, 0, 0), o + V(w, 0, 0), 0.02f, 4); } Folk(c.x - 10, c.y - 5, c.x + 10, c.y + 5, 2, 9960 + n); break; }
                case 6:
                    { Pave(x0, z0, x1, z1, soil, 0.014f); for (float z = z0 + 2; z < z1 - 1.5f; z += 2.7f) { if (Mathf.Abs(z - c.y) < 1.8f) continue; for (float x = x0 + 5; x < x1; x += 10) { var at = G(x, z); float zz = z; Town.EuroSwap(L, at, 5, 1.8f, (k, p) => { k.Box(leafy, p + V(0, 1.05f, 0), V(8.6f, 0.85f, 0.42f), Quaternion.identity, Vector2.one * 0.8f, true, true); }, (k, p) => { for (int i = 0; i < 4; i++) k.Box(oak, p + V(-4.4f + i * 2.9f, 0.85f, 0), V(0.08f, 1.7f, 0.08f), Quaternion.identity, Vector2.one * 0.5f); foreach (float h in new[] { 0.7f, 1.15f, 1.6f }) k.Tube(steel, p + V(-4.4f, h, 0), p + V(4.4f, h, 0), 0.008f, 4, false); for (int i = 0; i < 11; i++) { float u = -4.2f + i * 0.84f; if (i % 2 == 0) k.Tube(wood, p + V(u, 0, 0), p + V(u + 0.1f, 0.8f, 0.03f), 0.035f, 5, false); var m = i % 3 == 0 ? leafy : i % 3 == 1 ? M("#5C8C3E", 0.1f) : M("#6E9A44", 0.1f); k.Dome(m, p + V(u, 1.05f, 0), 0.5f, 0.55f, 7, 3); k.Dome(m, p + V(u, 1.06f, 0), 0.48f, -0.38f, 7, 2); if (i % 2 == 1) for (int g = 0; g < 7; g++) k.Dome(M("#5A2A5E", 0.5f), p + V(u + 0.2f + (g % 3 - 1) * 0.05f, 0.72f - g / 3 * 0.07f, 0.36f * (i % 4 == 1 ? 1 : -1)), 0.045f, 0.05f, 6, 2); } }); Solid(x - 4.4f, z - 0.2f, x + 4.4f, z + 0.2f); } } break; }
                default:
                    {
                        Pave(x0, z0, x1, z1, soil, 0.014f); int row = 0; for (float z = z0 + 2; z < z1 - 1.5f; z += 1.9f, row++) { if (Mathf.Abs(z - c.y) < 1.5f) continue; for (float x = x0 + 5; x < x1 - 14; x += 10) { int kind = row / 3 % 4; float zz = z; Town.EuroSwap(L, G(x, z), 5, 0.7f, (k, p) => k.Box(kind == 1 ? M("#8E4A6A", 0.15f) : kind == 3 ? M("#C86A2A", 0.2f) : leafy, p + V(0, 0.16f, 0), V(9, 0.3f, 0.5f), Quaternion.identity, Vector2.one * 0.8f), (k, p) => { for (int i = 0; i < 13; i++) { var o = p + V(-4.6f + i * 0.76f, 0, Mathf.Sin(i * 2.3f) * 0.08f); if (kind == 3) { k.Dome(M("#D8782E", 0.35f), o + V(0, 0.13f, 0), 0.23f, 0.15f, 9, 3); k.Dome(M("#D8782E", 0.35f), o + V(0, 0.13f, 0), 0.23f, -0.12f, 9, 2); k.Tube(wood, o + V(0, 0.27f, 0), o + V(0.03f, 0.36f, 0), 0.02f, 4); } else { var m = kind == 1 ? M("#8E4A6A", 0.15f) : kind == 2 ? M("#86B05A", 0.12f) : M("#5E9A6A", 0.15f); k.Dome(m, o, 0.27f, 0.26f, 7, 3); for (int j = 0; j < 4; j++) k.Tri(m, o + Quaternion.Euler(0, j * 90 + i * 20, 0) * V(-0.12f, 0.03f, 0.1f), o + Quaternion.Euler(0, j * 90 + i * 20, 0) * V(0, 0.2f, 0.4f), o + Quaternion.Euler(0, j * 90 + i * 20, 0) * V(0.12f, 0.03f, 0.1f), Vector2.zero, Vector2.up, Vector2.right); } } }); } }
                        // A house of glass you can walk through, and a scarecrow.
                        var s = At(x1 - 7, z0 + 6, 0); var g = K(x1 - 7, z0 + 14); foreach (int e in new[] { -1, 1 }) { s.Box(g, glassB, e * 4 - 0.04f, e * 4 + 0.04f, 0.6f, 2.2f, 0, 18); s.Box(g, brickR, e * 4 - 0.12f, e * 4 + 0.12f, 0, 0.6f, 0, 18); s.Solid(e * 4 - 0.12f, e * 4 + 0.12f, 0, 18); foreach (float v in new[] { 0f, 18 }) { s.Box(g, glassB, e * 2.6f - 1.4f, e * 2.6f + 1.4f, 0, 2.2f, v - 0.04f, v + 0.04f); s.Solid(e * 2.6f - 1.4f, e * 2.6f + 1.4f, v - 0.08f, v + 0.08f); } for (int i = 0; i <= 9; i++) { g.Tube(white, s.W(e * 4, 0.5f, i * 2), s.W(e * 4, 2.2f, i * 2), 0.03f, 4, false); g.Tube(white, s.W(e * 4, 2.2f, i * 2), s.W(0, 3.5f, i * 2), 0.03f, 4, false); if (i < 9) { g.Tube(white, s.W(e * 4, 2.2f, i * 2), s.W(e * 4, 2.2f, i * 2 + 2), 0.03f, 4, false); Vector3 a = s.W(e * 4, 2.2f, i * 2), b = s.W(0, 3.5f, i * 2), d = s.W(0, 3.5f, i * 2 + 2), f = s.W(e * 4, 2.2f, i * 2 + 2); g.Face(glassB, a, b, d, f, Vector2.one); g.Face(glassB, f, d, b, a, Vector2.one); } } s.Box(g, oak, e * 2.6f - 0.8f, e * 2.6f + 0.8f, 0.7f, 0.78f, 1, 17); for (int i = 0; i < 5; i++) s.Box(g, oak, e * 2.6f - 0.7f, e * 2.6f + 0.7f, 0, 0.7f, 1 + i * 3.9f, 1.1f + i * 3.9f); s.Solid(e * 2.6f - 0.8f, e * 2.6f + 0.8f, 1, 17); int side = e; Town.EuroThing(L, s.W(e * 2.6f, 0, 9), 8, 1.6f, null, (k, p) => { for (int i = 0; i < 26; i++) { var o = p + V(i % 2 * 0.7f - 0.35f, 0.78f, -7.6f + i * 0.6f); k.Cyl(M("#B8623E", 0.15f), o, 0.1f, 0.18f, 8, true, 0.5f, 0.14f); if (side > 0) Town.Blooms(k, o + V(0, 0.24f, 0), i); else { k.Dome(leafy, o + V(0, 0.16f, 0), 0.17f, 0.4f, 7, 3); for (int j = 0; j < 3; j++) k.Dome(redV, o + V(Mathf.Cos(j * 2.1f) * 0.14f, 0.3f + j * 0.06f, Mathf.Sin(j * 2.1f) * 0.14f), 0.04f, 0.05f, 6, 2); } } }); }
                        var u = G(x0 + 12, c.y); Town.EuroThing(L, u, 1, 2.3f, (k, p) => { k.Tube(oak, p, p + V(0, 1.9f, 0), 0.04f, 5); k.Tube(oak, p + V(-0.75f, 1.4f, 0), p + V(0.75f, 1.4f, 0), 0.035f, 5); k.Cyl(M("#8E3A32", 0.1f), p + V(0, 0.8f, 0), 0.26f, 0.7f, 8, true, 0.5f, 0.2f); foreach (int e in new[] { -1, 1 }) k.Tube(M("#8E3A32", 0.1f), p + V(e * 0.15f, 1.42f, 0), p + V(e * 0.65f, 1.4f, 0), 0.08f, 6); k.Dome(M("#D8C08A", 0.1f), p + V(0, 1.68f, 0), 0.15f, 0.17f, 8, 3); k.Dome(M("#D8C08A", 0.1f), p + V(0, 1.68f, 0), 0.15f, -0.15f, 8, 3); k.Cyl(field, p + V(0, 1.8f, 0), 0.34f, 0.03f, 10); k.Cyl(field, p + V(0, 1.82f, 0), 0.17f, 0.2f, 8, true, 0.5f, 0.12f); }); Solid(x0 + 11.8f, c.y - 0.2f, x0 + 12.2f, c.y + 0.2f); break;
                    }
            }
        }
        protected Material leafy => M("#4E7E36", 0.08f);
        /// Ground nobody puts a bench on: grass round a ruin, a runway, the floor of a cave.
        /// The upper floors of a shopping hall, seen from the bottom of it: galleries down both sides and across the back, a lit shop in every bay, plants over the rails.
        protected void Galleries(Site s, float W, float D, float from, float each, int floors, float deep, Material slab, string[] names, string[] hues, int seed)
        {
            foreach (var (t, len, first) in new[] { (s.In(-W + 0.7f, 0, 0.7f, -90), D - 1.4f, 0), (s.In(W - 0.7f, 0, D - 0.7f, 90), D - 1.4f, 0), (s.In(-W + 0.7f, 0, D - 0.7f), W * 2 - 1.4f, 1) }) { bool back = first == 1; int n = Mathf.Max(2, Mathf.RoundToInt(len / 7)); float w = len / n; var c = t.W(back ? len / 2 : 0, 0, 0) - P(0, 0, 0); for (int f = 0; f < floors; f++) { float y = from + f * each; var kk = Ks(t, len / 2, 0); float a0 = 0; void Q(Material m, float u0, float u1, float y0, float y1, float v0, float v1) => t.Box(kk, m, a0 + u0, a0 + u1, y0, y1, -v1, -v0); Q(slab, 0, len, y - 0.4f, y, 0, deep); Q(warm, 0.4f, len - 0.4f, y - 0.43f, y - 0.4f, deep - 0.7f, deep - 0.5f); Q(glassB, 0, len, y, y + 1.05f, deep - 0.08f, deep - 0.03f); Q(steel, 0, len, y + 1.05f, y + 1.12f, deep - 0.11f, deep); for (int i = 0; i < n; i++) { float u = (i + 0.5f) * w; int q = seed + f * 5 + i * 3 + (back ? 1 : 0); var lit = Shapes.Glow(Shapes.Hex("#FFF0D0") * (0.7f + Hash(q, 3) * 0.3f)); Q(lit, u - w * 0.42f, u + w * 0.42f, y, y + 2.7f, 0, 0.06f); for (int j = 0; j < 5; j++) Q(M(hues[(q + j) % hues.Length], 0.3f), u - w * 0.36f + j * w * 0.16f, u - w * 0.27f + j * w * 0.16f, y + 0.3f, y + 0.9f + Hash(j, q) * 1.2f, 0.06f, 0.2f); Q(steel, u - 0.05f, u + 0.05f, y, y + 2.7f, 0.06f, 0.12f); Q(M(hues[q % hues.Length], 0.3f), u - w * 0.44f, u + w * 0.44f, y + 2.7f, y + 3.4f, 0, 0.3f); On(t.In(0, 0, 0), u, y + 3.05f, -0.34f, names[q % names.Length], "#FFFFFF", w * 0.7f, 0.45f); if (i % 2 == 0) for (int j = 0; j < 6; j++) { var p = t.W(u - 1 + j * 0.4f, y, -deep - 0.02f); kk.Tube(green, p, p + Vector3.down * (0.5f + Hash(j, q) * 0.8f), 0.14f, 4, true, 0.02f); } if (i % 3 == 1) Someone(t.W(u, 0, -deep + 0.6f).x - P(0, 0, 0).x, y + 0.02f, t.W(u, 0, -deep + 0.6f).z - P(0, 0, 0).z, t.Yaw); } } }
        }
        protected void Bare(float x0, float z0, float x1, float z1, Material m, float y = 0.014f) { int nx = Mathf.CeilToInt((x1 - x0) / 48), nz = Mathf.CeilToInt((z1 - z0) / 48); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float a = Mathf.Lerp(x0, x1, i / (float)nx), b = Mathf.Lerp(x0, x1, (i + 1f) / nx), c = Mathf.Lerp(z0, z1, j / (float)nz), d = Mathf.Lerp(z0, z1, (j + 1f) / nz); K((a + b) / 2, (c + d) / 2).Ground(m, L.R(a, c, b, d), y, 0.4f); } }
        /// Floors standing on something: windows and balconies on every side, plants hanging off the edge.
        protected void Upper(float x0, float z0, float x1, float z1, float Y, int floors, float F, Material wall, Material trim, Rooftops.Deck on = null)
        {
            float H = floors * F; var k = K((x0 + x1) / 2, (z0 + z1) / 2); B(k, wall, x0 + 1.2f, x1 - 1.2f, Y, Y + H, z0 + 1.2f, z1 - 1.2f, false); B(k, trim, x0, x1, Y + H, Y + H + 0.3f, z0, z1); if (on != null) Rooftops.Block(on, P((x0 + x1) / 2, 0).x, P(0, (z0 + z1) / 2).z, x1 - x0, z1 - z0);
            foreach (var (x, z, yaw, len) in new[] { (x0, z0, 0f, x1 - x0), (x1, z1, 180f, x1 - x0), (x0, z1, 90f, z1 - z0), (x1, z0, -90f, z1 - z0) }) { var s = new Site(L, P(x, Y, z), yaw); int n = Mathf.Max(2, Mathf.RoundToInt(len / 4)); float w = len / n; for (int f = 0; f < floors; f++) { float y = f * F; s.Box(k, trim, 0, len, y, y + 0.22f, 0, 1.2f); s.Box(k, glassB, 0.1f, len - 0.1f, y + 0.22f, y + 1.15f, 0.04f, 0.07f); s.Box(k, steel, 0, len, y + 1.15f, y + 1.2f, 0.02f, 0.09f); s.Box(k, (f * 3 + (int)x) % 5 == 0 ? warm : glass, 0.8f, len - 0.8f, y + 0.25f, y + 2.6f, 1.14f, 1.2f); for (int i = 0; i <= n; i++) { float u = Mathf.Clamp(i * w, 0.12f, len - 0.12f); s.Box(k, wall, u - 0.12f, u + 0.12f, y, y + F, 0.02f, 1.2f); if (i < n && (i * 5 + f * 3) % 4 == 0) { for (int j = 0; j < 4; j++) { var p = s.W(u + 0.7f + j * 0.6f, y + 0.24f, 0.02f); k.Tube(green, p, p + Vector3.down * (0.5f + Hash(i + j, f) * 0.7f), 0.13f, 4, true, 0.02f); } k.Dome(M(BloomHex2(i + f), 0.1f), s.W(u + 1.4f, y + 0.24f, 0.05f), 0.3f, 0.3f, 6, 3); } } } }
        }
        protected static string BloomHex2(int i) => new[] { "#E0287A", "#F28A1E", "#F2C230", "#C8286E", "#8E3AA8" }[(i % 5 + 5) % 5];
        protected void Pond(float x0, float z0, float x1, float z1, Material edge, int bathers = 5, string hex = "#4AD8DC") { var k = K((x0 + x1) / 2, (z0 + z1) / 2); foreach (var (a, b, c, d) in new[] { (x0, z0, x1, z0 + 0.6f), (x0, z1 - 0.6f, x1, z1), (x0, z0 + 0.6f, x0 + 0.6f, z1 - 0.6f), (x1 - 0.6f, z0 + 0.6f, x1, z1 - 0.6f) }) { B(k, edge, a, c, 0, 0.55f, b, d); Solid(a, b, c, d); } k.Ground(M(hex, 0.95f), L.R(x0 + 0.6f, z0 + 0.6f, x1 - 0.6f, z1 - 0.6f), 0.42f, 0.2f); for (int i = 0; i < bathers; i++) Someone(Mathf.Lerp(x0 + 2, x1 - 2, Hash(i, x0)), -0.75f, Mathf.Lerp(z0 + 2, z1 - 2, Hash(z0, i)), i * 77); }
        void Pave2(float x0, float z0, float x1, float z1, Material m, float y) => K((x0 + x1) / 2, (z0 + z1) / 2).Ground(m, L.R(x0, z0, x1, z1), y, 0.4f);
        void Crates(float x, float z, int n) { var k = K(x, z); for (int i = 0; i < 3; i++) { float u = i == 2 ? 0.35f : i * 0.7f, y = i == 2 ? 0.36f : 0; B(k, oak, x + u - 0.32f, x + u + 0.32f, y, y + 0.34f, z - 0.24f, z + 0.24f); for (int j = 0; j < 8; j++) k.Dome(M(n % 2 == 0 ? "#C8322E" : "#E0A02A", 0.4f), P(x + u - 0.22f + j % 4 * 0.15f, y + 0.33f, z - 0.1f + j / 4 * 0.2f), 0.075f, 0.08f, 6, 2); } Solid(x - 0.32f, z - 0.24f, x + 1.02f, z + 0.24f); }

        /// Trees down both sides of the country roads.
        void Avenues(Func<float, float, bool> open)
        {
            foreach (var w in L.Ways)
            {
                if (w.Kind != 1 || w.High) continue; float run = 9; for (int i = 0; i + 1 < w.P.Count; i++) { Vector2 a = w.P[i], d = w.P[i + 1] - a; float len = d.magnitude; if (len < 0.1f) continue; d /= len; for (; run < len; run += 17) foreach (int e in new[] { -1, 1 }) { var p = a + d * run + new Vector2(-d.y, d.x) * e * (w.Width / 2 + 3.6f); float x = p.x - Its.X, z = p.y - Its.Z; if (City.Contains(new Vector2(x, z)) || Built(x, z) || NearWay(x, z, 2.6f) || IsWet(Rect.MinMaxRect(x - 2, z - 2, x + 2, z + 2)) || !open(x, z) || Mathf.Abs(Height(x, z) - Height(a.x + d.x * run - Its.X, a.y + d.y * run - Its.Z)) > 1) continue; Trees(Its.Street, 8, x, z); } run -= len; }
            }
        }
    }
}
