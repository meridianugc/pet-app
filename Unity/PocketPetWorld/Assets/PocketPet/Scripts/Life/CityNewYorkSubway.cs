using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The subway under Broadway: five stops, white tile, steel columns, two tracks and the dark between them. The trains that run in it
    /// are drawn here too; they are driven from LifeNewYork.cs.
    public partial class NewYork
    {
        /// Where each station's stairs start (z). They go down northward for 16 meters, and the platform starts where they end.
        public static readonly float[] Stops = { -440, -56, 232, 384, 632 };
        public static readonly string[] StopNames = { "South Ferry", "Washington Square", "Times Square", "59 St, Central Park", "125 St, Harlem" };
        static readonly string[] StopInk = { "#1F6E8E", "#6E3A8E", "#C8202E", "#2E7A4E", "#C87A1E" };
        public const float LineX = -68, PlatY = -8.5f, TrackE = -62.45f, TrackW = -73.55f, BedY = -9.6f, CeilY = -4.7f, LineS = -444, LineN = 752, PlatLong = 72, CarLong = 17, Cars = 4;
        public static readonly Rooftops.Deck[] Plats = new Rooftops.Deck[5];
        public static float StopZ(int i) => Stops[i] + 16 + PlatLong / 2;

        IEnumerator Tube()
        {
            var tile = Surf.Get("tile", "#E9EAE4", 1) ?? M("#E9EAE4", 0.5f); var grime = Surf.Get("concrete", "#4A4846", 1) ?? concrete; var bed = Surf.Get("gravel", "#3A3836", 1) ?? gravel; var steelG = M("#2F4A3E", 0.4f); var lamp = Shapes.Glow(Shapes.Hex("#F4F6E8")); var blue = Shapes.Glow(Shapes.Hex("#3A6AFF"));
            // The line itself, sixteen meters at a time.
            for (float z = LineS; z < LineN - 0.1f; z += 16)
            {
                float zb = Mathf.Min(LineN, z + 16), m = (z + zb) / 2; var k = K(LineX, m); int at = -1; bool stairs = false; for (int i = 0; i < 5; i++) { if (m > Stops[i] + 16 && m < Stops[i] + 16 + PlatLong) at = i; if (zb > Stops[i] + 0.1f && z < Stops[i] + 15.9f) stairs = true; } var wall = at >= 0 ? tile : grime;
                k.Ground(bed, L.R(-75.6f, z, -60.4f, zb), BedY, 0.4f); foreach (var (x, o) in new[] { (-75.6f, 1), (-60.4f, -1) }) { if (o > 0) k.Face(wall, P(x, BedY, z), P(x, CeilY, z), P(x, CeilY, zb), P(x, BedY, zb), Vector2.one * 0.4f); else k.Face(wall, P(x, BedY, zb), P(x, CeilY, zb), P(x, CeilY, z), P(x, BedY, z), Vector2.one * 0.4f); foreach (float y in new[] { -6.1f, -5.8f, -5.5f }) k.Tube(iron, P(x + o * 0.12f, y, z), P(x + o * 0.12f, y, zb), 0.05f, 4, false); if (at < 0) { k.Box(((int)(z / 16) & 3) == 0 ? blue : lamp, P(x + o * 0.14f, -6.8f, m), new Vector3(0.12f, 0.2f, 0.9f)); } }
                void Roof(float x0, float x1, float za, float zc) => k.Face(at >= 0 ? cream : grime, P(x0, CeilY, za), P(x1, CeilY, za), P(x1, CeilY, zc), P(x0, CeilY, zc), Vector2.one * 0.3f);
                if (!stairs) Roof(-75.6f, -60.4f, z, zb); else { int i = 0; for (int j = 0; j < 5; j++) if (zb > Stops[j] && z < Stops[j] + 16) i = j; Roof(-75.6f, -70, z, zb); Roof(-66, -60.4f, z, zb); if (z < Stops[i] - 0.1f) Roof(-70, -66, z, Stops[i]); if (zb > Stops[i] + 16.1f) Roof(-70, -66, Stops[i] + 16, zb); }
                foreach (float x in new[] { TrackE, TrackW }) { foreach (int e in new[] { -1, 1 }) B(k, steel, x + e * 0.72f - 0.04f, x + e * 0.72f + 0.04f, BedY + 0.12f, BedY + 0.27f, z, zb, false); for (float t = z + 0.4f; t < zb; t += 1.6f) B(k, wood, x - 1.2f, x + 1.2f, BedY, BedY + 0.13f, t, t + 0.26f, false); float third = x + (x > LineX ? 1.15f : -1.15f); B(k, M("#C9A24A", 0.3f), third - 0.09f, third + 0.09f, BedY + 0.16f, BedY + 0.3f, z, zb, false); }
                if (at < 0) for (float t = z + 2; t < zb; t += 4) { bool open = false; for (int i = 0; i < 5; i++) if (t > Stops[i] - 0.5f && t < Stops[i] + 16.5f) open = true; if (open) continue; k.Box(steelG, P(LineX, (BedY + CeilY) / 2, t), new Vector3(0.4f, CeilY - BedY, 0.4f), 0, 0.5f); k.Box(steelG, P(LineX, CeilY - 0.25f, t), new Vector3(14.8f, 0.5f, 0.26f), 0, 0.5f, true, true); }
                if (((int)((z - LineS) / 16) & 7) == 7) yield return null;
            }
            foreach (float z in new[] { LineS, LineN }) { var k = K(LineX, z); int o = z < 0 ? 1 : -1; if (o > 0) k.Face(grime, P(-60.4f, BedY, z), P(-60.4f, CeilY, z), P(-75.6f, CeilY, z), P(-75.6f, BedY, z), Vector2.one * 0.3f); else k.Face(grime, P(-75.6f, BedY, z), P(-75.6f, CeilY, z), P(-60.4f, CeilY, z), P(-60.4f, BedY, z), Vector2.one * 0.3f); }
            for (int i = 0; i < 5; i++) { Station(i, tile, steelG, lamp); yield return null; }
        }

        void Station(int i, Material tile, Material steelG, Material lamp)
        {
            float S = Stops[i], A0 = S + 16, A1 = A0 + PlatLong; string ink = StopInk[i]; var band = M(ink, 0.5f); var edge = M("#F2C230", 0.2f); var slab = Surf.Get("terrazzo", "#8E8A84", 1) ?? concrete;
            var deck = Plats[i] = High(-72, A0, -64, A1, PlatY, 99); void Stop(float x0, float z0, float x1, float z1) => Rooftops.Block(deck, OX + (x0 + x1) / 2, OZ + (z0 + z1) / 2, x1 - x0, z1 - z0);
            // The platform, its edges, columns, lights and names.
            for (float z = A0; z < A1 - 0.1f; z += 12)
            {
                var k = K(LineX, z + 6); k.Ground(slab, L.R(-72, z, -64, z + 12), PlatY, 0.4f); foreach (int e in new[] { -1, 1 }) { float x = LineX + e * 4; k.Ground(edge, L.R(Mathf.Min(x, x - e * 0.5f), z, Mathf.Max(x, x - e * 0.5f), z + 12), PlatY + 0.012f, 1); if (e > 0) k.Face(concrete, P(x, BedY, z), P(x, PlatY, z), P(x, PlatY, z + 12), P(x, BedY, z + 12), Vector2.one * 0.4f); else k.Face(concrete, P(x, BedY, z + 12), P(x, PlatY, z + 12), P(x, PlatY, z), P(x, BedY, z), Vector2.one * 0.4f);
                    B(k, lamp, LineX + e * 3.1f - 0.12f, LineX + e * 3.1f + 0.12f, CeilY - 0.32f, CeilY - 0.24f, z + 1, z + 11); B(k, steel, LineX + e * 3.1f - 0.2f, LineX + e * 3.1f + 0.2f, CeilY - 0.24f, CeilY, z + 0.9f, z + 11.1f);
                    foreach (float t in new[] { z + 3, z + 9 }) { float c = LineX + e * 2.6f; k.Box(steelG, P(c, (PlatY + CeilY) / 2, t), new Vector3(0.12f, CeilY - PlatY, 0.36f)); foreach (int f in new[] { -1, 1 }) k.Box(steelG, P(c + f * 0.15f, (PlatY + CeilY) / 2, t), new Vector3(0.06f, CeilY - PlatY, 0.36f)); Stop(c - 0.2f, t - 0.2f, c + 0.2f, t + 0.2f); if (t < z + 4) foreach (int f in new[] { -1, 1 }) { k.Box(black, P(c + f * 0.2f, PlatY + 2.2f, t), new Vector3(0.03f, 0.3f, 0.9f), 0, 1, true, true); Letters(P(c + f * 0.225f, PlatY + 2.2f, t), f * 90, StopNames[i].Split(',')[0], "#F4F1E8", 0.8f, 0.16f); } }
                    // On the far walls: a mosaic band, and the name in tile.
                    float w = e > 0 ? -60.42f : -75.58f, d = -e * 0.03f; B(k, band, Mathf.Min(w, w + d), Mathf.Max(w, w + d), -6.75f, -6.55f, z, z + 12); B(k, band, Mathf.Min(w, w + d), Mathf.Max(w, w + d), -5.55f, -5.35f, z, z + 12); if ((int)((z - A0) / 12) % 2 == 0) { B(k, band, Mathf.Min(w, w + d * 2), Mathf.Max(w, w + d * 2), -6.55f, -5.55f, z + 2.4f, z + 9.6f); Letters(P(w + d * 2.4f, -6.05f, z + 6), e > 0 ? -90 : 90, StopNames[i].Split(',')[0].ToUpperInvariant(), "#F6F2E4", 6.6f, 0.62f); } else { int h = i * 3 + (int)(z - A0) + (e > 0 ? 5 : 0); var q = new Site(L, P(w, PlatY, z + 6), e > 0 ? 90 : -90); string[] ad = { "SLEEP? LATER.", "GOTHAM AIR", "LAWYER? CALL SAL", "24 HOUR DENTIST", "MOCHI ON ICE", "RENT IS DUE", "SEE SOMETHING" }; foreach (float u in new[] { -3f, 0, 3 }) { q.Box(k, M(new[] { "#C8322E", "#1F4E9E", "#F2B21E", "#2E7A5E", "#7A2A6E" }[(h + (int)u + 9) % 5], 0.3f), u - 1.2f, u + 1.2f, 0.7f, 1.9f, -0.05f, 0); On(q, u, 1.3f, -0.06f, ad[(h + (int)u + 9) % 7], "#FFFDF4", 2.2f, 0.3f); } } }
            }
            { var k = K(LineX, S + 50); for (int b = 0; b < 4; b++) { float z = A0 + 14 + b * 15; B(k, oak2, LineX - 0.3f, LineX + 0.3f, PlatY + 0.42f, PlatY + 0.5f, z - 1.5f, z + 1.5f); for (int j = 0; j <= 4; j++) { B(k, oak2, LineX - 0.3f, LineX + 0.3f, PlatY + 0.5f, PlatY + 0.74f, z - 1.5f + j * 0.75f - 0.03f, z - 1.5f + j * 0.75f + 0.03f); } B(k, oak2, LineX - 0.03f, LineX + 0.03f, PlatY + 0.5f, PlatY + 1, z - 1.5f, z + 1.5f); foreach (float u in new[] { -1.3f, 1.3f }) B(k, iron, LineX - 0.25f, LineX + 0.25f, PlatY, PlatY + 0.42f, z + u - 0.05f, z + u + 0.05f); Stop(LineX - 0.3f, z - 1.5f, LineX + 0.3f, z + 1.5f); if (b % 2 == 0) { k.Cyl(steelG, P(LineX, PlatY, z + 4), 0.3f, 0.9f, 12, false); k.Cyl(dark, P(LineX, PlatY + 0.86f, z + 4), 0.28f, 0.02f, 12); Stop(LineX - 0.3f, z + 3.7f, LineX + 0.3f, z + 4.3f); } }
              // The map of the line, with a dot for where you are.
              { var q = new Site(L, P(LineX, PlatY, A0 + 9), 0); q.Box(k, steelG, -1.7f, 1.7f, 0.5f, 2.3f, -0.05f, 0.05f); foreach (float u in new[] { -1.6f, 1.6f }) q.Box(k, steelG, u - 0.05f, u + 0.05f, 0, 0.5f, -0.05f, 0.05f); Stop(LineX - 1.7f, A0 + 8.9f, LineX + 1.7f, A0 + 9.1f); foreach (var r in new[] { q, q.In(0, 0, 0, 180) }) { r.Box(k, white, -1.6f, 1.6f, 0.6f, 2.2f, -0.07f, -0.05f); r.Box(k, M("#5FA8E0", 0.3f), -1.45f, -0.95f, 0.65f, 2.15f, -0.08f, -0.07f); r.Box(k, M("#5FA8E0", 0.3f), 0.75f, 1, 0.65f, 2.15f, -0.08f, -0.07f); r.Box(k, M("#8FC07A", 0.3f), -0.4f, 0.3f, 1.55f, 1.85f, -0.08f, -0.07f); r.Box(k, M("#C8202E", 0.3f), -0.13f, -0.05f, 0.75f, 2.08f, -0.09f, -0.08f); for (int j = 0; j < 5; j++) { float y = 0.75f + (Stops[j] + 440) / 1072 * 1.3f; r.Box(k, j == i ? neon : black, -0.09f - (j == i ? 0.07f : 0.05f), -0.09f + (j == i ? 0.07f : 0.05f), y - (j == i ? 0.07f : 0.05f), y + (j == i ? 0.07f : 0.05f), -0.1f, -0.09f); On(r, 0.4f, y, -0.1f, StopNames[j].Split(',')[0], "#17191C", 0.7f, 0.11f); } } } }
            // End walls of the platform, and the pit under them.
            { var k = K(LineX, A1); B(k, tile, -72, -64, BedY, CeilY, A1, A1 + 0.4f); B(k, steelG, -68.6f, -67.4f, PlatY, PlatY + 2.2f, A1 - 0.06f, A1); Letters(P(LineX, PlatY + 1.7f, A1 - 0.08f), 180, "CREW ONLY", "#F4F1E8", 0.9f, 0.2f); }
            // The stairs: down out of the daylight between two tiled walls.
            {
                var k = K(LineX, S + 8); const int N = 40; float run = 15.2f / N, fall = -PlatY / N; for (int j = 0; j < N; j++) { float y = -(j + 1) * fall, z = S + 0.8f + j * run; B(k, j % 1 == 0 ? granite : concrete, -70, -66, y - 0.3f, y, z, z + run + 0.02f, false); k.Box(edge, P(LineX, y + 0.004f, z + 0.04f), new Vector3(3.9f, 0.01f, 0.06f)); } B(k, granite, -70, -66, -0.4f, 0.03f, S, S + 0.8f);
                foreach (int e in new[] { -1, 1 }) { float x = LineX + e * 2; if (e < 0) k.Face(tile, P(x, BedY, S), P(x, 0, S), P(x, 0, S + 16), P(x, BedY, S + 16), Vector2.one * 0.4f); else k.Face(tile, P(x, BedY, S + 16), P(x, 0, S + 16), P(x, 0, S), P(x, BedY, S), Vector2.one * 0.4f); B(k, band, Mathf.Min(x, x - e * 0.03f), Mathf.Max(x, x - e * 0.03f), -0.9f, -0.7f, S, S + 16); k.Tube(chrome, P(x - e * 0.12f, 0.95f, S + 0.4f), P(x - e * 0.12f, PlatY + 0.95f, S + 16), 0.035f, 6); for (int j = 0; j < 5; j++) k.Box(lamp, P(x - e * 0.06f, -1.4f - j * 1.45f, S + 5.5f + j * 2.6f), new Vector3(0.1f, 0.12f, 1.2f));
                    // From the tunnel's side the stair is a concrete box; on the street the hole is paved round.
                    float o = LineX + e * 2.15f; if (e > 0) k.Face(concrete, P(o, BedY, S), P(o, CeilY, S), P(o, CeilY, S + 16), P(o, BedY, S + 16), Vector2.one * 0.4f); else k.Face(concrete, P(o, BedY, S + 16), P(o, CeilY, S + 16), P(o, CeilY, S), P(o, BedY, S), Vector2.one * 0.4f);
                    B(k, slabs, e < 0 ? -72 : -66, e < 0 ? -70 : -64, -0.3f, 0.05f, S, S + 16); }
                B(k, tile, -70, -66, CeilY - 0.4f, 0, S + 16, S + 16.3f); B(k, tile, -70, -66, BedY, 0, S - 0.3f, S, false); B(k, band, -70, -66, -4.9f, -4.7f, S + 15.96f, S + 16); Letters(P(LineX, -4.3f, S + 15.9f), 180, StopNames[i].ToUpperInvariant(), "#1C1D20", 3.6f, 0.34f);
                // The green railing, the two globes, the sign everybody meets under.
                var g = M("#1F4A34", 0.45f); void Rail(float ax, float az, float bx, float bz) { var a = P(ax, 0.05f, az); var b = P(bx, 0.05f, bz); foreach (float y in new[] { 0.15f, 0.6f, 1.1f }) k.Tube(g, a + Vector3.up * y, b + Vector3.up * y, 0.035f, 5, false); int n = Mathf.CeilToInt((b - a).magnitude / 0.22f); for (int j = 0; j <= n; j++) k.Tube(g, Vector3.Lerp(a, b, j / (float)n), Vector3.Lerp(a, b, j / (float)n) + Vector3.up * 1.1f, j % 9 == 0 ? 0.05f : 0.016f, 4, false); } Rail(-70.15f, S, -70.15f, S + 16.2f); Rail(-65.85f, S, -65.85f, S + 16.2f); Rail(-70.15f, S + 16.2f, -65.85f, S + 16.2f); Solid(-70.3f, S, -70, S + 16.3f); Solid(-66, S, -65.7f, S + 16.3f); Solid(-70, S + 0.7f, -66, S + 16.3f);
                foreach (int e in new[] { -1, 1 }) { var p = P(LineX + e * 2.15f, 0.05f, S); k.Cyl(g, p, 0.09f, 2.5f, 8); Ball(k, Shapes.Glow(Shapes.Hex("#5FE08A")), p + Vector3.up * 2.72f, 0.24f, 12, 4); Solid(LineX + e * 2.15f - 0.15f, S - 0.15f, LineX + e * 2.15f + 0.15f, S + 0.15f); } var q = new Site(L, P(LineX, 0.05f, S + 16.2f), 180); foreach (var r in new[] { q, q.In(0, 0, 0, 180) }) { r.Box(k, black, -2.1f, 2.1f, 1.25f, 2, -0.06f, 0); On(r, 0.3f, 1.72f, -0.08f, StopNames[i].Split(',')[0], "#F4F1E8", 3, 0.34f); On(r, 0.3f, 1.42f, -0.08f, "SUBWAY   1", "#F4F1E8", 1.7f, 0.2f); r.Box(k, M(ink, 0.4f), -1.95f, -1.5f, 1.4f, 1.85f, -0.08f, -0.06f); }
                Rooftops.Add(new Rooftops.Climb { A = P(LineX, PlatY, S + 15.8f), B = P(LineX, 0.03f, S + 0.7f), Foot = P(LineX, PlatY, S + 16.9f), Land = P(LineX, 0, S - 0.9f), Yaw = 180, Low = deck, High = null, Stairs = true, Owner = L.Tile(P(LineX, S + 8)).gameObject });
                // Turnstiles.
                float T = A0 + 4.4f; for (int j = 0; j < 5; j++) { float x = -71.6f + j * 1.8f; B(k, chrome, x - 0.16f, x + 0.16f, PlatY, PlatY + 1.05f, T - 0.7f, T + 0.7f); k.Box(glow, P(x, PlatY + 1.08f, T - 0.4f), new Vector3(0.2f, 0.05f, 0.2f)); Stop(x - 0.12f, T - 0.7f, x + 0.12f, T + 0.7f); if (j < 4) k.Tube(chrome, P(x + 0.16f, PlatY + 0.85f, T), P(x + 0.62f, PlatY + 0.72f, T), 0.03f, 5); }
            }
        }

        // ---------- The train ----------

        /// One train, its middle at zero, its floor at zero height, doors on the side toward the platform (plat 1: +x). Two sets of door leaves slide apart.
        public static void Train(Transform root, int plat, out Transform leafA, out Transform leafB)
        {
            Material M(string h, float s) => Shapes.Mat(Shapes.Hex(h), s); var shell = Surf.Get("brushed", "#C9CED2", 1) ?? M("#C9CED2", 0.8f); var ribs = M("#AEB4BA", 0.8f); var inside = M("#E9E6DC", 0.3f); var floor = Surf.Get("terrazzo", "#5E5A56", 1) ?? M("#5E5A56", 0.2f); var seat = M("#E07A2E", 0.4f); var seat2 = M("#E8B23A", 0.4f); var pole = M("#E3E7EA", 0.95f); var glass = Town.Fit.HouseGlass; var blackM = M("#17191C", 0.5f); var light = Shapes.Glow(Shapes.Hex("#FFFBEA")); var red = M("#C8202E", 0.4f);
            const float W = 1.42f, H = 2.35f; var lA = new Kit(); var lB = new Kit(); for (int c = 0; c < Cars; c++)
            {
                float z0 = (c - Cars / 2f) * CarLong, z1 = z0 + CarLong; var k = new Kit(); void B(Kit q, Material m, float x0, float x1, float y0, float y1, float a, float b) => q.Box(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (a + b) / 2), new Vector3(x1 - x0, y1 - y0, b - a), 0, 0.5f, true, true);
                B(k, floor, -W, W, -0.16f, 0, z0 + 0.15f, z1 - 0.15f); B(k, inside, -W + 0.1f, W - 0.1f, H, H + 0.06f, z0 + 0.15f, z1 - 0.15f); B(k, shell, -W, W, H + 0.06f, H + 0.3f, z0 + 0.15f, z1 - 0.15f); foreach (int e in new[] { -1, 1 }) B(k, light, e * 0.62f - 0.1f, e * 0.62f + 0.1f, H - 0.03f, H, z0 + 0.8f, z1 - 0.8f); B(k, blackM, -W + 0.2f, W - 0.2f, -0.75f, -0.16f, z0 + 1, z1 - 1);
                // Two long sides: windows between doors. Only the platform's side has doors that open.
                foreach (int e in new[] { -1, 1 })
                {
                    float a = e * W, b = e * (W - 0.1f), lo = Mathf.Min(a, b), hi = Mathf.Max(a, b), from = z0 + 0.15f; for (int d = 0; d <= 3; d++)
                    {
                        float dz = d < 3 ? DoorZ(c, d) : z1 - 0.15f + 0.65f, to = dz - 0.65f; B(k, shell, lo, hi, 0, 0.95f, from, to); B(k, shell, lo, hi, 1.85f, H + 0.06f, from, to); B(k, shell, lo, hi, 0.95f, 1.85f, from, from + 0.25f); B(k, shell, lo, hi, 0.95f, 1.85f, to - 0.25f, to); B(k, glass, e > 0 ? W - 0.06f : -W + 0.02f, e > 0 ? W - 0.02f : -W + 0.06f, 0.95f, 1.85f, from + 0.25f, to - 0.25f); for (int r = 0; r < 4; r++) B(k, ribs, e > 0 ? W : -W - 0.02f, e > 0 ? W + 0.02f : -W, 0.12f + r * 0.2f, 0.18f + r * 0.2f, from, to); if (to - from > 2.2f) { var m = (from + to) / 2; float wide = to - from - 0.5f; B(k, d % 2 == 0 ? seat : seat2, Mathf.Min(e * (W - 0.12f), e * (W - 0.6f)), Mathf.Max(e * (W - 0.12f), e * (W - 0.6f)), 0.38f, 0.46f, m - wide / 2, m + wide / 2); B(k, d % 2 == 0 ? seat : seat2, Mathf.Min(e * (W - 0.12f), e * (W - 0.18f)), Mathf.Max(e * (W - 0.12f), e * (W - 0.18f)), 0.46f, 0.9f, m - wide / 2, m + wide / 2); B(k, blackM, Mathf.Min(e * (W - 0.2f), e * (W - 0.5f)), Mathf.Max(e * (W - 0.2f), e * (W - 0.5f)), 0, 0.38f, m - wide / 2 + 0.2f, m + wide / 2 - 0.2f); }
                        if (d == 3) break; B(k, shell, lo, hi, 2, H + 0.06f, dz - 0.65f, dz + 0.65f); foreach (int f in new[] { -1, 1 }) { var q = e == plat ? f < 0 ? lA : lB : k; float p0 = f < 0 ? dz - 0.65f : dz, x0 = e > 0 ? W - 0.08f : -W + 0.03f, x1 = e > 0 ? W - 0.03f : -W + 0.08f; B(q, shell, x0, x1, 0, 0.9f, p0, p0 + 0.65f); B(q, shell, x0, x1, 1.8f, 2, p0, p0 + 0.65f); B(q, shell, x0, x1, 0.9f, 1.8f, p0, p0 + 0.1f); B(q, shell, x0, x1, 0.9f, 1.8f, p0 + 0.55f, p0 + 0.65f); B(q, glass, x0 + 0.01f, x1 - 0.01f, 0.9f, 1.8f, p0 + 0.1f, p0 + 0.55f); } from = dz + 0.65f;
                    }
                    k.Tube(pole, new Vector3(e * 0.72f, 1.95f, z0 + 0.8f), new Vector3(e * 0.72f, 1.95f, z1 - 0.8f), 0.02f, 6); for (float z = z0 + 1.4f; z < z1 - 1; z += 0.9f) k.Tube(blackM, new Vector3(e * 0.72f, 1.93f, z), new Vector3(e * 0.72f, 1.74f, z), 0.012f, 4); for (float z = z0 + 1.2f; z < z1 - 1; z += 1.1f) B(k, M(new[] { "#C8322E", "#1F4E9E", "#F2B21E", "#2E7A5E" }[(int)(z * 7 + 400) % 4], 0.3f), e > 0 ? W - 0.13f : -W + 0.1f, e > 0 ? W - 0.1f : -W + 0.13f, 2.05f, 2.28f, z, z + 0.9f);
                }
                for (int d = 0; d < 3; d++) k.Tube(pole, new Vector3(0, 0, DoorZ(c, d) + 1.6f), new Vector3(0, H, DoorZ(c, d) + 1.6f), 0.022f, 7);
                // Between the cars the end doors stand open; the first and the last have a face.
                foreach (int e in new[] { -1, 1 }) { float z = e < 0 ? z0 + 0.2f : z1 - 0.2f; bool nose = e < 0 ? c == 0 : c == Cars - 1; float a = Mathf.Min(z, z - e * 0.1f), b = Mathf.Max(z, z - e * 0.1f); foreach (int f in new[] { -1, 1 }) { B(k, shell, Mathf.Min(f * 0.5f, f * W), Mathf.Max(f * 0.5f, f * W), 0, nose ? 1 : H, a, b); if (nose) { B(k, glass, Mathf.Min(f * 0.55f, f * 1.25f), Mathf.Max(f * 0.55f, f * 1.25f), 1, 1.8f, a + 0.03f, b - 0.03f); B(k, shell, Mathf.Min(f * 1.25f, f * W), Mathf.Max(f * 1.25f, f * W), 1, 1.8f, a, b); B(k, shell, Mathf.Min(f * 0.5f, f * W), Mathf.Max(f * 0.5f, f * W), 1.8f, H, a, b); float o = z + e * 0.02f; k.Dome(light, new Vector3(f * 0.95f, 0.45f, o), 0.13f, 0.13f, 10, 3); B(k, light, f * 0.95f - 0.12f, f * 0.95f + 0.12f, 0.4f, 0.55f, Mathf.Min(o, o + e * 0.03f), Mathf.Max(o, o + e * 0.03f)); } } B(k, shell, -0.5f, 0.5f, 2, H, a, b); if (nose) { B(k, shell, -0.5f, 0.5f, 0, 1, a, b); B(k, glass, -0.42f, 0.42f, 1, 1.9f, a + 0.03f, b - 0.03f); B(k, red, -W, W, 0.62f, 0.78f, Mathf.Min(z, z + e * 0.02f), Mathf.Max(z, z + e * 0.02f)); k.Tube(red, new Vector3(0, 2.18f, z), new Vector3(0, 2.18f, z + e * 0.03f), 0.16f, 16); B(k, light, -0.02f, 0.03f, 2.08f, 2.28f, Mathf.Min(z, z + e * 0.045f), Mathf.Max(z, z + e * 0.045f)); } else { B(k, floor, -0.5f, 0.5f, -0.1f, 0, Mathf.Min(z, z + e * 0.2f), Mathf.Max(z, z + e * 0.2f)); foreach (int f in new[] { -1, 1 }) B(k, blackM, f * 0.56f - 0.05f, f * 0.56f + 0.05f, 0, 2.1f, Mathf.Min(z, z + e * 0.2f), Mathf.Max(z, z + e * 0.2f)); } }
                k.Build(root, "Car", false, true);
            }
            leafA = new GameObject("Doors").transform; leafA.SetParent(root, false); lA.Build(leafA, "Leaves", false, true); leafB = new GameObject("Doors").transform; leafB.SetParent(root, false); lB.Build(leafB, "Leaves", false, true);
        }
        public static float DoorZ(int car, int door) => (car - Cars / 2f) * CarLong + 2.6f + door * 5.9f;
    }
}
