using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What fills the edges of Santa Monica: the flower beds and picnic lawns of Palisades Park, the beach side and the hill side
    /// of the highway, the sand between the camps, and the banners and flower baskets on the city's lamps.
    public partial class Town
    {
        void PlanShoreLife()
        {
            for (int i = 0; i < 7; i++) { int n = i; float x1 = West.StreetX(i), x0 = x1 - 100; Put("Park garden " + n, x0, 28, x1, 56, 190, West.TownY, t => t.ParkGardenSteps(n)); }
            for (int i = -1; i < 88; i++) { int n = i; float x1 = -70 * i, x0 = x1 - 70, c = West.C(x0 + 35); Put("Highway life " + n, x0, c - 17, x1, c + 17, 260, 0, t => t.HighwayLifeSteps(n)); }
            for (int i = -1; i < 104; i++) { int n = i; float x1 = -60 * i, x0 = x1 - 60; if (x1 > West.DumeX0 - 30 && x0 < West.DumeX1 + 30) continue; float c = West.C(x0 + 30); Put("Sand life " + n, x0, c - 122, x1, c - 48, 170, 0, t => t.SandLifeSteps(n)); }
        }

        // ---------- Lamps of the city ----------

        /// A globe lamp with the city's banner on one side and a basket of flowers on each.
        void CityLamp(Kit k, Vector3 at, float high, bool alongX, int seed)
        {
            GlobeLamp(k, at, high); var iron = Pt("#2F4A52", 0.5f); seed = Mathf.Abs(seed); var along = alongX ? V(1, 0, 0) : V(0, 0, 1); string[] cloth = { "#1F7FA8", "#E8843A", "#2F8F7F", "#C8452F" }; var a = Pt(cloth[seed % 4], 0.15f); var cream = Pt("#FBF3E0", 0.15f); var sun = Pt("#F5C242", 0.2f);
            // The banner: a sun over two waves.
            float top = high - 0.55f; foreach (float y in new[] { top, top - 1.3f }) k.Tube(iron, at + V(0, y, 0), at + V(0, y, 0) + along * 0.72f, 0.018f, 5, false); var o = at + V(0, top - 0.65f, 0) + along * 0.41f; k.Box(a, o, alongX ? V(0.56f, 1.26f, 0.012f) : V(0.012f, 1.26f, 0.56f), 0, 0.5f, true, true); var face = alongX ? V(0, 0, 1) : V(1, 0, 0);
            foreach (int e in new[] { -1, 1 }) { var f = o + face * e * 0.012f; for (int i = 0; i < 10; i++) { float u = i * Mathf.PI / 5, w = u + Mathf.PI / 5; Vector3 P(float t) => f + V(0, 0.24f, 0) + (along * Mathf.Cos(t) + V(0, Mathf.Sin(t), 0)) * 0.15f; k.Tri(sun, f + V(0, 0.24f, 0), P(u), P(w), Vector2.zero, Vector2.up, Vector2.right); k.Tri(sun, f + V(0, 0.24f, 0), P(w), P(u), Vector2.zero, Vector2.right, Vector2.up); } for (int r = 0; r < 2; r++) for (int i = 0; i < 6; i++) { float s0 = -0.27f + i * 0.09f, s1 = s0 + 0.09f, y0 = -0.12f - r * 0.2f + Mathf.Sin(i * 1.05f) * 0.035f, y1 = -0.12f - r * 0.2f + Mathf.Sin((i + 1) * 1.05f) * 0.035f; Sheet(k, cream, f + along * s0 + V(0, y0 - 0.04f, 0), f + along * s1 + V(0, y1 - 0.04f, 0), f + along * s1 + V(0, y1 + 0.04f, 0), f + along * s0 + V(0, y0 + 0.04f, 0)); } }
            // The baskets: moss, petunias that hang over the edge.
            var side = alongX ? V(0, 0, 1) : V(1, 0, 0); string[] bloom = { "#D85A9A", "#F2E9F4", "#7A4FB0", "#E8452F" }; var leaf = LeafMat("5B8B45"); foreach (int e in new[] { -1, 1 }) { var c = at + side * e * 0.42f + V(0, high - 1.75f, 0); k.Tube(iron, at + V(0, high - 1.2f, 0), c + V(0, 0.5f, 0), 0.014f, 4, false); k.Tube(iron, c + V(0, 0.5f, 0), c, 0.008f, 3, false); k.Dome(leaf, c, 0.27f, 0.2f, 8, 3); k.Dome(Pt("#6B5138", 0.1f), c, 0.22f, -0.2f, 8, 2); for (int i = 0; i < 12; i++) { float t = i * 2.4f, r = 0.12f + i % 3 * 0.08f; k.Dome(Pt(bloom[(seed + i % 2) % 4], 0.15f), c + V(Mathf.Cos(t) * r, 0.17f - r * 0.75f + (i % 4 == 0 ? -0.08f : 0), Mathf.Sin(t) * r), 0.06f, 0.05f, 5, 2); } }
        }

        // ---------- Palisades Park ----------

        /// A picnic table with its two benches; someone may sit there.
        static void PicnicTable(Kit k, Vector3 at, float yaw, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); var wood = Sf("timber", seed % 2 == 0 ? "#A8794C" : "#8F6B48"); var iron = Pt("#3A4448", 0.5f); for (int i = 0; i < 4; i++) k.Box(wood, at + q * V(0, 0.76f, -0.3f + i * 0.2f), V(1.9f, 0.05f, 0.18f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 2; i++) k.Box(wood, at + q * V(0, 0.45f, e * (0.68f + i * 0.17f)), V(1.9f, 0.05f, 0.15f), yaw, 0.5f, true, true); foreach (float x in new[] { -0.7f, 0.7f }) { k.Tube(iron, at + q * V(x, 0, e * 0.72f), at + q * V(x, 0.74f, e * 0.2f), 0.035f, 5, false); if (e > 0) k.Tube(iron, at + q * V(x, 0.42f, -0.85f), at + q * V(x, 0.42f, 0.85f), 0.03f, 5, false); } SeatAt(at + q * V(e * 0.4f, 0.47f, e * 0.76f), yaw + (e > 0 ? 180 : 0), Rest.Chair); }
        }
        /// Coin glasses that look out over the water.
        static void CoinGlass(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); var steel = Pt("#8E979C", 0.7f); k.Cyl(steel, at, 0.2f, 0.06f, 12); k.Cyl(steel, at, 0.055f, 1.25f, 9); k.Box(steel, at + V(0, 1.42f, 0), V(0.34f, 0.3f, 0.3f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(steel, at + q * V(e * 0.1f, 1.44f, -0.2f), at + q * V(e * 0.1f, 1.46f, 0.34f), 0.075f, 10); k.Box(Pt("#C8322E", 0.4f), at + q * V(0.18f, 1.36f, 0), V(0.02f, 0.14f, 0.1f), yaw, 0.5f, true, true);
        }

        IEnumerator ParkGardenSteps(int i)
        {
            float x1 = West.StreetX(i), x0 = x1 - 100; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, 28, x1, 56)); float Y(float x, float z) => West.Ground(x, z) - West.TownY; bool Free(float x, float z, float r) { foreach (var (a, b) in new[] { (0f, 0f), (r, 0), (-r, 0), (0, r), (0, -r) }) if (Mathf.Abs(Y(x + a, z + b)) > 0.22f) return false; return West.RoadAt(x, z, r + 1.2f) == null && Mathf.Abs(x + 300) > 3 + r && Mathf.Abs(x) > 7.5f + r && !(i == 1 && x < -135 && x > -154); }
            string[] bloom = { "#D85A9A", "#F0B03C", "#E8452F", "#F4EFE2", "#8A62C8" }; var soil = Sf("dirt", "#5A4634"); var edge = Sf("ashlar", "#CFC6B6");
            // Along the sidewalk: long beds of roses and lavender behind a stone kerb, gaps where the crossings are.
            for (float x = x0 + 13; x < x1 - 14; x += 15.5f) { if (!Free(x, 54.9f, 0.6f) || !Free(x - 4, 54.9f, 0.6f) || !Free(x + 4, 54.9f, 0.6f)) continue; k.Box(edge, V(x, 0.1f, 54.95f), V(9.4f, 0.2f, 1.1f), 0, 0.5f, true, true); k.Box(soil, V(x, 0.205f, 54.95f), V(9.1f, 0.01f, 0.85f), 0, 0.5f, true, true); float at = x; int n = (int)(x * 0.2f); fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int j = 0; j < 13; j++) Shrub(p, at - 4.2f + j * 0.7f, 54.95f, 0.3f, j % 2 == 0 ? "6F9444" : "7F9A72", bloom[(Mathf.Abs(n) + j / 4) % 5], j * 3 + n, 0.18f); }); if (Pace.Long) yield return null; }
            yield return null;
            // Round beds on the lawn with an aloe in the middle, picnic tables, the coin glasses, bins, a tap to drink from.
            for (int j = 0; j < 4; j++) { float x = x0 + 14 + j * 24; var c = V(x, 0, 41.5f - j % 2 * 2.5f); if (!Free(c.x, c.z, 2.4f)) continue; k.Ring(edge, c, 1.95f, 0.22f, 24); k.Disc(soil, c + V(0, 0.12f, 0), 1.85f, 22); Solids.Add(new Rect(c.x - 1.3f, c.z - 1.3f, 2.6f, 2.6f)); int n = j + i * 4; fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); Agave(p, c.x, c.z, 1.5f, n, 0.1f); for (int m = 0; m < 14; m++) { float a = m * Mathf.PI / 7; Shrub(p, c.x + Mathf.Cos(a) * 1.4f, c.z + Mathf.Sin(a) * 1.4f, 0.27f, "6F9444", bloom[(n + m % 2) % 5], m + n, 0.1f); } }); if (Pace.Long) yield return null; }
            for (int j = 0; j < 4; j++) { float x = x0 + 25 + j * 21; var c = V(x, 0, 39.5f - j % 2 * 3); if (!Free(c.x, c.z, 1.9f)) continue; Solids.Add(new Rect(c.x - 0.95f, c.z - 0.85f, 1.9f, 1.7f)); int n = j; fronts.Details.Add(d => { PicnicTable(d, c, n * 7 - 8, n); if (n % 2 == 0) { d.Box(Sf("weave", bloom[n % 5]), c + V(-0.2f, 0.79f, 0), V(0.9f, 0.012f, 0.8f), n * 7 - 8, 0.5f, true, true); d.Box(Sf("weave", "#B08B5E"), c + V(0.55f, 0.9f, 0.05f), V(0.42f, 0.24f, 0.3f), 14, 0.5f, true, true); d.Cyl(Pt("#C8452F", 0.6f), c + V(-0.3f, 0.79f, 0.1f), 0.04f, 0.11f, 8); d.Cyl(Pt("#F4EFE2", 0.5f), c + V(-0.05f, 0.79f, -0.15f), 0.12f, 0.02f, 12); } }); }
            for (float x = x0 + 17; x < x1; x += 33) { float z = 45.5f; while (z > 29 && Y(x, z - 0.8f) > -0.25f) z -= 0.4f; z += 1.6f; if (!Free(x, z, 0.5f)) continue; var c = V(x, 0, z); CoinGlass(k, c, 180); Solids.Add(new Rect(c.x - 0.18f, c.z - 0.18f, 0.36f, 0.36f)); }
            fronts.Details.Add(d => { for (float x = x0 + 20; x < x1; x += 28) { if (Free(x, 46.2f, 0.6f)) { Bin(d, V(x, 0, 46.2f)); Bin(d, V(x + 0.7f, 0, 46.2f)); } if (Free(x + 9, 51.6f, 0.5f)) { var c = V(x + 9, 0, 51.6f); d.Cyl(edge, c, 0.2f, 0.85f, 12, true, 0.5f, 0.26f); d.Cyl(Pt("#9AA4A8", 0.8f), c + V(0, 0.85f, 0), 0.27f, 0.05f, 14); d.Tube(Pt("#9AA4A8", 0.8f), c + V(0.14f, 0.9f, 0), c + V(0.08f, 1.0f, 0), 0.02f, 6); } } });
            yield return null;
            // One bigger thing in each stretch: bars to train on, shuffleboard, the old cannon, a sundial, the painted totem.
            var spot = V(x0 + 50, 0, 40); if (i == 3) spot.x += 14; for (int t = 0; t < 8 && !Free(spot.x, spot.z, 4.2f); t++) spot.x += t % 2 == 0 ? 6 * (t + 1) : -6 * (t + 1); if (Free(spot.x, spot.z, 4.2f)) { var steel = Pt("#2F6FA8", 0.5f); var pad = Sf("gravel", "#D9CBAE"); var stone = Sf("ashlar", "#C9C0AE"); switch (i % 5)
                {
                    case 0: k.Ground(pad, new Rect(spot.x - 5, spot.z - 2.4f, 10, 4.8f), 0.028f); for (int j = 0; j < 4; j++) { float x = spot.x - 4 + j * 2.4f, h = j == 3 ? 1.1f : 2 + j * 0.25f; foreach (float u in new[] { 0f, 1.7f }) { k.Tube(steel, V(x + u, 0, spot.z), V(x + u, h, spot.z), 0.045f, 7); Solids.Add(new Rect(x + u - 0.08f, spot.z - 0.08f, 0.16f, 0.16f)); } k.Tube(Pt("#C9CDD0", 0.8f), V(x, h, spot.z), V(x + 1.7f, h, spot.z), 0.025f, 7); } k.Box(Sf("timber", "#A8794C"), spot + V(-2, 0.42f, -1.6f), V(1.7f, 0.07f, 0.4f), 0, 0.5f, true, true); break;
                    case 1: foreach (int e in new[] { -1, 1 }) { var g = new Rect(spot.x - 4.2f, spot.z + e * 1.5f - 0.95f, 8.4f, 1.9f); k.Ground(Sf("concrete", "#5E8F86"), g, 0.03f); foreach (int f in new[] { -1, 1 }) for (int m = 0; m < 3; m++) k.Ground(Pt("#F4EFE2", 0.2f), new Rect(spot.x + f * (2.2f + m * 0.6f) - 0.03f, g.yMin + 0.2f, 0.06f, 1.5f), 0.036f); for (int m = 0; m < 4; m++) k.Cyl(Pt(m % 2 == 0 ? "#E8452F" : "#F0B03C", 0.5f), V(spot.x + 2 + m * 0.4f, 0.03f, spot.z + e * 1.5f - 0.4f + m * 0.27f), 0.11f, 0.04f, 12); } break;
                    case 2: { k.Block(stone, spot, V(3.4f, 0.55f, 2)); Solids.Add(new Rect(spot.x - 1.7f, spot.z - 1, 3.4f, 2)); var iron = Pt("#2A3230", 0.5f); k.Tube(iron, spot + V(0.9f, 1.15f, 0), spot + V(-1.7f, 1.45f, 0), 0.24f, 14, true, 0.15f); foreach (int e in new[] { -1, 1 }) { k.Tube(Sf("timber", "#6B4A30"), spot + V(0.4f, 1.0f, e * 0.42f), spot + V(0.4f, 1.0f, e * 0.52f), 0.46f, 16); k.Box(Sf("timber", "#6B4A30"), spot + V(1, 0.85f, e * 0.28f), V(1.8f, 0.2f, 0.12f), 0, 0.5f, true, true); } for (int m = 0; m < 6; m++) k.Dome(iron, spot + V(-1 + m % 3 * 0.26f, 0.55f + m / 3 * 0.18f, 0.7f), 0.12f, 0.22f, 9, 4); break; }
                    case 3: { k.Cyl(stone, spot, 1.7f, 0.18f, 24); k.Cyl(stone, spot, 0.5f, 0.95f, 14, true, 0.5f, 0.36f); k.Cyl(Pt("#B08A3E", 0.8f), spot + V(0, 0.95f, 0), 0.55f, 0.05f, 24); k.Tri(Pt("#B08A3E", 0.8f), spot + V(0, 1, -0.4f), spot + V(0, 1.42f, 0.3f), spot + V(0, 1, 0.3f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(Pt("#B08A3E", 0.8f), spot + V(0, 1, 0.3f), spot + V(0, 1.42f, 0.3f), spot + V(0, 1, -0.4f), Vector2.right, Vector2.up, Vector2.zero); Solids.Add(new Rect(spot.x - 0.5f, spot.z - 0.5f, 1, 1)); break; }
                    default: { k.Cyl(stone, spot, 1.2f, 0.4f, 16); string[] coat = { "#B5382E", "#2F6B8A", "#E2A83A", "#2F7A4A", "#F1E6D0" }; for (int m = 0; m < 6; m++) { float y = 0.4f + m * 1.05f; k.Cyl(Pt(coat[m % 5], 0.2f), spot + V(0, y, 0), 0.42f - m * 0.02f, 1.02f, 12); foreach (int e in new[] { -1, 1 }) { k.Dome(Pt("#F6F2E6", 0.3f), spot + V(e * 0.17f, y + 0.62f, -0.36f), 0.11f, 0.1f, 8, 3); k.Dome(Pt("#1C1D1F", 0.4f), spot + V(e * 0.17f, y + 0.64f, -0.45f), 0.05f, 0.05f, 6, 2); } k.Box(Pt(coat[(m + 2) % 5], 0.2f), spot + V(0, y + 0.42f, -0.5f), V(0.16f, 0.16f, 0.4f), 0, 0.5f, true, true); k.Box(Pt(coat[(m + 3) % 5], 0.2f), spot + V(0, y + 0.2f, -0.41f), V(0.5f, 0.09f, 0.06f), 0, 0.5f, true, true); } k.Box(Pt(coat[0], 0.2f), spot + V(0, 5.4f, 0), V(3, 0.4f, 0.14f), 0, 0.5f, true, true); Solids.Add(new Rect(spot.x - 0.9f, spot.z - 0.9f, 1.8f, 1.8f)); break; }
                } }
            var close = CloseFrontsSteps(fronts, k, lit, "Park garden"); while (close.MoveNext()) yield return null;
        }

        // ---------- Beside the highway ----------

        static bool AnyShoreHome(float x, float pad) { for (int i = 0; i < WestHomes; i++) if (Mathf.Abs(x - HomeX(i)) < 9.75f + pad) return true; return false; }

        /// Seventy metres of the Coast Highway: poles and wires along the foot of the hill, ice plant and signs, and in front of the
        /// houses what people put out there: bins, mailboxes, pots, a bike, boards against the fence.
        IEnumerator HighwayLifeSteps(int i)
        {
            float x1 = -70 * i, x0 = x1 - 70; if (x0 < West.NorthEnd + 30) yield break; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, West.C(x0 + 35) - 17, x1, West.C(x0 + 35) + 17)); float C(float x) => West.C(x); bool Open(float x, float d, float r) { var road = West.RoadAt(x, C(x) + d, r); return (road == null || road == West.Pch) && Mathf.Abs(West.Ground(x, C(x) + d)) < 0.3f && !West.AtMouth(x, C(x) + d, 2) && Mathf.Abs(x + 300) > 5 && x < 84; }
            string[] pink = { "#E0559A", "#F08AB8", "#F0B03C", "#E8452F" }; var wall = Sf("stucco", "#EFE6D6");
            // Poles on the hill side with their wires.
            const float U = 35, High = 9.4f; bool At(int j, out Vector3 at, out Quaternion q) { float x = j * U - 17; at = V(x, -0.2f, C(x) + 14.6f); q = Quaternion.Euler(0, 90 - Mathf.Atan2(C(x + 2) - C(x - 2), 4) * Mathf.Rad2Deg, 0); return x < 60 && x > West.NorthEnd + 40 && Open(x, 14.6f, 1.2f); }
            var wood = Sf("timber", "#6E5540"); var wire = Pt("#1B1D1F", 0.2f); for (int j = Mathf.CeilToInt((x0 + 17) / U); j * U - 17 < x1; j++)
            {
                if (!At(j, out var at, out var q)) continue; k.Beside(t => PocketPet.Pole.Stand(t, "power", at, q, High + 0.6f, Vector3.forward, null, (post, bulb, glare) => { post.Cyl(wood, -Vector3.up, 0.17f, High + 1.6f, 9, true, 0.5f, 0.12f); foreach (float y in new[] { High, High - 1.1f }) post.Box(wood, V(0, y, 0.13f), V(y == High ? 2.5f : 1.8f, 0.14f, 0.11f), 0, 0.5f, true, true); foreach (float x in new[] { -1.12f, 0.35f, 1.12f }) post.Cyl(Pt("#7C95A0", 0.7f), V(x, High + 0.07f, 0.13f), 0.055f, 0.17f, 6); post.Cyl(Pt("#8E959A", 0.5f), V(0.32f, High - 2.6f, 0), 0.24f, 0.95f, 9); }));
                if (At(j + 1, out var to, out var q2)) foreach (var (x, y) in new[] { (-1.12f, 0.25f), (0.35f, 0.25f), (1.12f, 0.25f), (-0.7f, -0.95f), (0.7f, -0.95f) }) { Vector3 a = at + q * V(x, High + y, 0.13f), b = to + q2 * V(x, High + y, 0.13f); var last = a; for (int n = 1; n <= 6; n++) { float u = n / 6f; var p = Vector3.Lerp(a, b, u) - Vector3.up * (4 * u * (1 - u) * 0.75f); k.Tube(wire, last, p, 0.02f, 3, false); last = p; } } if (Pace.Long) yield return null;
            }
            yield return null;
            for (float x = x0 + 2; x < x1; x += 4.875f)
            {
                if (Pace.Long) yield return null; int n = Mathf.Abs(Mathf.RoundToInt(x * 3.1f)); float px = x, z = C(x) - 14.9f; if (!Open(x, -14.9f, 0.6f)) continue; bool home = AnyShoreHome(x, 0); if (home)
                {
                    float gap = 99; for (int h = 0; h < WestHomes; h++) gap = Mathf.Min(gap, Mathf.Abs(Mathf.Abs(x - HomeX(h)) - 9.75f)); if (gap > 2.5f) continue;     // only between two houses: their garages stay clear
                    int kind = n % 5; fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); if (kind == 0) foreach (int e in new[] { 0, 1, 2 }) { var c = V(px - 0.8f + e * 0.75f, 0.12f, z); var m = Pt(new[] { "#2B2F33", "#2F5FA8", "#3F7A4C" }[e], 0.35f); d.Box(m, c + V(0, 0.55f, 0), V(0.58f, 0.95f, 0.62f), 0, 0.5f, true, true); d.Box(m, c + V(0, 1.06f, 0.02f), V(0.62f, 0.07f, 0.7f), 0, 0.5f, true, true); d.Tube(Pt("#17181A"), c + V(-0.28f, 0.12f, -0.26f), c + V(0.28f, 0.12f, -0.26f), 0.11f, 9); } else { d.Box(wall, V(px, 0.32f, z - 0.3f), V(1.5f, 0.5f, 0.5f), 0, 0.5f, true, true); for (int m = 0; m < 3; m++) Shrub(p, px - 0.5f + m * 0.5f, z - 0.3f, 0.3f, "5B8B45", pink[(n + m) % 4], n + m, 0.5f); if (kind == 1 || kind == 3) Mailbox(PenAt(d, V(px + 1, 0.12f, z)), 0, 0, kind == 1 ? "#2F6FA8" : "#C8452F"); if (kind == 2) Bike(d, V(px + 0.2f, 0.12f, z + 0.35f), 90, pink[n % 4]); if (kind == 4) for (int m = 0; m < 3; m++) Surfboard(p, V(px + 0.9f + m * 0.55f, 0.12f, z - 0.2f), Quaternion.Euler(-9, 0, 0), 2.1f + m * 0.2f, n + m); } }); continue;
                }
                // Open shore: ice plant and agaves behind the sidewalk, now and then a sign, a bench or bikes on a rack.
                if (x > -190 && x < -88 || x < -868 && x > -964 || !Open(x, -16, 0.5f)) continue; int what = n % 7; fronts.Details.Add(d =>
                {
                    var p = PenAt(d, Vector3.zero); if (what == 0) { foreach (int e in new[] { -1, 0, 1 }) { var c = V(px + e * 0.8f, 0.05f, z - 0.4f); d.Tube(Pt("#9AA4A8", 0.7f), c + V(0, 0, -0.35f), c + V(0, 0.8f, -0.35f), 0.03f, 6); d.Tube(Pt("#9AA4A8", 0.7f), c + V(0, 0.8f, -0.35f), c + V(0, 0.8f, 0.35f), 0.03f, 6); d.Tube(Pt("#9AA4A8", 0.7f), c + V(0, 0.8f, 0.35f), c + V(0, 0, 0.35f), 0.03f, 6); } Bike(d, V(px - 0.4f, 0.05f, z - 0.4f), 8, "#C8452F"); Bike(d, V(px + 0.45f, 0.05f, z - 0.4f), 186, "#2F7F86"); }
                    else { Agave(p, px, z - 0.6f, 0.95f, n); for (int m = 0; m < 5; m++) { float sx = px - 2 + m, sz = z - 0.4f - m % 2 * 0.8f; d.Dome(LeafMat(m % 2 == 0 ? "8FA05A" : "6F8F4A"), V(sx, 0, sz), 0.55f, 0.2f, 8, 2); for (int f = 0; f < 5; f++) d.Dome(Pt(pink[(n + m) % 2], 0.15f), V(sx + Mathf.Cos(f * 2.4f) * 0.32f, 0.13f, sz + Mathf.Sin(f * 2.4f) * 0.32f), 0.05f, 0.05f, 5, 2); } if (what == 3) Shrub(p, px + 1.4f, z - 1.2f, 0.7f, "6F8F4A", pink[n % 4], n); }
                });
                if (what == 5) { var post = Pt("#A9B0B4", 0.6f); var c = V(px + 1.8f, 0, z); k.Tube(post, c, c + V(0, 2.7f, 0), 0.04f, 7); Sign(c + V(0.05f, 2.35f, 0), 90, new[] { "BEACH ACCESS", "TSUNAMI ROUTE", "NO PARKING 10PM-5AM", "BIKE PATH" }[n / 7 % 4], n / 7 % 4 == 2 ? "#B5281E" : "#1F5FA8", 1.3f, 0.42f, root); }
            }
            // At the foot of the hill: brush over the wall, a drain, an orange cone or two where rock came down, and the big signs of the coast.
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (float x = x0 + 1; x < x1; x += 3.1f) { int n = Mathf.Abs(Mathf.RoundToInt(x * 7)); if (!Open(x, 14.7f, 0.4f) || n % 3 == 0) continue; float z = C(x) + 14.75f; if (n % 11 == 5) { foreach (int e in new[] { 0, 1 }) { var c = V(x + e * 0.9f, 0.12f, z - 0.1f); d.Box(Pt("#E8622A", 0.3f), c + V(0, 0.02f, 0), V(0.36f, 0.04f, 0.36f), 0, 0.5f, true, true); d.Cyl(Pt("#E8622A", 0.3f), c, 0.14f, 0.68f, 9, true, 0.5f, 0.03f); d.Cyl(Pt("#F4F1E8", 0.6f), c + V(0, 0.32f, 0), 0.1f, 0.13f, 9, true, 0.5f, 0.075f); } } else { for (int b = 0; b < 9; b++) { float a = b * 0.7f + n; var tip = V(x + Mathf.Cos(a) * 0.35f, 0.5f + b % 3 * 0.13f, z + Mathf.Sin(a) * 0.2f); var s = V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.03f; var o = V(x, 0.05f, z); var m = LeafMat(n % 2 == 0 ? "A9AE6A" : "8FA05A"); d.Tri(m, o - s, tip, o + s, Vector2.zero, Vector2.up, Vector2.right); d.Tri(m, o + s, tip, o - s, Vector2.right, Vector2.up, Vector2.zero); } } } });
            if (i % 9 == 4 && Open(x0 + 30, 14.4f, 1)) { float x = x0 + 30, z = C(x) + 14.4f; var post = Pt("#8E959A", 0.6f); foreach (int e in new[] { -1, 1 }) k.Tube(post, V(x, 0, z - 0.2f + e * 1.2f), V(x, 4.4f, z - 0.2f + e * 1.2f), 0.07f, 8); Sign(V(x + 0.09f, 3.7f, z - 0.2f), 90, "MALIBU   " + Mathf.Max(1, Mathf.RoundToInt((x + 4300) / 320)) + "\nOXNARD   " + Mathf.Max(20, Mathf.RoundToInt((x + 17000) / 320)), "#1F6B45", 3.4f, 1.3f, root); }
            var close = CloseFrontsSteps(fronts, k, lit, "Highway life"); while (close.MoveNext()) yield return null;
        }

        // ---------- The sand between the camps ----------

        static Material wetSand, tread;
        IEnumerator SandLifeSteps(int i)
        {
            float x1 = -60 * i, x0 = x1 - 60; var k = new Kit { Chart = true }; var lit = new Kit(); var rng = new System.Random(i * 57 + 9000); float R() => (float)rng.NextDouble(); float C(float x) => West.C(x); var fronts = OpenFronts(Rect.MinMaxRect(x0, C(x0 + 30) - 122, x1, C(x0 + 30) - 48)); bool Pier(float x, float z) => x < 60 && x > -100 && z < -30; bool Dry(float x, float z) { float y = West.Ground(x, z); return y > -0.55f && y < 0.6f && !Pier(x, z) && !(x > 764 && x < 836 && z < -60); }
            tread ??= Pt("#C2A877", 0.05f); var kelp = Pt("#4E4A26", 0.35f); var bulb = Pt("#7A6A2E", 0.45f);
            // Where people walked: two lines of footprints that wander to the water, and the lifeguards' truck along the path.
            for (int line = 0; line < 4; line++) { if (Pace.Long) yield return null; float x = x0 + 6 + R() * 48, z = C(x) - 53 - R() * 6, a = -90 + (R() - 0.5f) * 50; int seed = rng.Next(99); fronts.Details.Add(d => { float px = x, pz = z, t = a; for (int n = 0; n < 62; n++) { t += Mathf.Sin(n * 0.21f + seed) * 3.2f; var dir = V(Mathf.Cos(t * Mathf.Deg2Rad), 0, Mathf.Sin(t * Mathf.Deg2Rad)); px += dir.x * 0.68f; pz += dir.z * 0.68f; if (!Dry(px, pz)) break; float y = West.Ground(px, pz) + 0.035f; if (Mathf.Abs(West.Ground(px + 0.3f, pz) - y + 0.035f) > 0.06f) continue; var side = V(-dir.z, 0, dir.x); var c = V(px, y, pz) + side * (n % 2 == 0 ? 0.12f : -0.12f); var f = dir * 0.14f; var w = side * 0.05f; d.Quad(tread, c - f - w * 0.7f, c + f - w, c + f + w, c - f + w * 0.7f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); d.Quad(tread, c - f + w * 0.7f, c + f + w, c + f - w, c - f - w * 0.7f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }); }
            fronts.Details.Add(d => { foreach (float u in new[] { 0f, 1.7f }) for (float x = x0; x < x1; x += 2) { float z0 = C(x) - 55.4f - u + Mathf.Sin(x * 0.07f) * 0.7f, z1 = C(x + 2) - 55.4f - u + Mathf.Sin((x + 2) * 0.07f) * 0.7f; if (!Dry(x, z0) || !Dry(x + 2, z1)) continue; float y0 = West.Ground(x, z0) + 0.03f, y1 = West.Ground(x + 2, z1) + 0.03f; d.Quad(tread, V(x, y0, z0 - 0.13f), V(x, y0, z0 + 0.13f), V(x + 2, y1, z1 + 0.13f), V(x + 2, y1, z1 - 0.13f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }); yield return null;
            yield return null;
            // What the sea left: kelp with its bulbs, a grey log, shells; and gulls that wait for lunch.
            float Tide(float x) { float z = C(x) - 70; while (z > C(x) - 122 && West.Ground(x, z) > -0.25f) z -= 1; return z; }
            for (int n = 0; n < 6; n++) { if (Pace.Long) yield return null; float x = x0 + 5 + R() * 50, z = Tide(x) + 1 + R() * 3; if (!Dry(x, z)) continue; float y = West.Ground(x, z); int seed = rng.Next(999); fronts.Details.Add(d => { for (int s = 0; s < 5; s++) { float a = seed + s * 1.3f; var last = V(x, y + 0.04f, z); for (int m = 0; m < 6; m++) { a += Mathf.Sin(m * 1.7f + s) * 0.8f; var to = last + V(Mathf.Cos(a) * 0.32f, 0, Mathf.Sin(a) * 0.32f); d.Tube(kelp, last, to, 0.022f, 4, false); var w = V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.13f; Sheet(d, kelp, last, last + w + V(0, 0.03f, 0), to + w * 1.3f, to); if (m % 2 == 0) d.Dome(bulb, to, 0.045f, 0.07f, 6, 3); last = to; } } }); }
            if (i % 3 != 0) { float x = x0 + 12 + R() * 36, z = Tide(x) + 5; if (Dry(x, z)) { float y = West.Ground(x, z) + 0.16f, a = R() * 3; var g = Sf("timber", "#A79A86"); var d = V(Mathf.Cos(a), 0, Mathf.Sin(a) * 0.5f).normalized; k.Tube(g, V(x, y, z) - d * 1.7f, V(x, y + 0.06f, z) + d * 1.7f, 0.2f, 9, true, 0.13f); k.Tube(g, V(x, y, z) + d * 0.5f, V(x, y + 0.75f, z) + d * 1.1f + V(0, 0, 0.3f), 0.07f, 6, true, 0.03f); } }
            for (int n = 0; n < 9; n++) { if (Pace.Long) yield return null; float x = x0 + 4 + R() * 52, z = n < 6 ? Tide(x) + R() * 5 : C(x) - 56 - R() * 20; if (!Dry(x, z)) continue; float yaw = R() * 360, y = West.Ground(x, z); fronts.Details.Add(d => Gull(d, V(x, y, z), yaw)); }
            yield return null;
            // Every few hundred metres the lifeguards' red truck by the path.
            if (i % 7 == 2) { float x = x0 + 30, z = C(x) - 54.6f; if (Dry(x - 3, z) && Dry(x + 3, z)) { var p = PenAt(k, V(x, West.Ground(x, z), z), 90); var red = Pt("#C8281E", 0.7f); var dark = Pt("#1B1F22", 0.7f); p.Box(red, 0, 0.78f, 0, 1.8f, 0.62f, 4.8f, true); p.Box(red, 0, 1.32f, 0.35f, 1.66f, 0.5f, 1.9f, true); p.Box(dark, 0, 1.33f, 0.35f, 1.7f, 0.36f, 1.7f, true); p.Box(red, 0, 1.6f, 0.35f, 1.6f, 0.08f, 1.8f, true); p.Box(Pt("#F4F1E8", 0.5f), 0, 0.86f, 0, 1.83f, 0.14f, 4.82f, true); p.Box(Pt("#2A2D31", 0.3f), 0, 1.1f, -1.5f, 1.5f, 0.05f, 1.6f, true); foreach (int e in new[] { -1, 1 }) { p.Box(Pt("#9AA4A8", 0.7f), e * 0.78f, 1.95f, -0.2f, 0.05f, 0.05f, 3.6f, true); foreach (float u in new[] { -1.9f, 1.4f }) p.Box(Pt("#9AA4A8", 0.7f), e * 0.78f, 1.5f, u, 0.05f, 0.9f, 0.05f); foreach (float u in new[] { -1.5f, 1.5f }) p.Tube(Pt("#17181A", 0.3f), V(e * 0.72f, 0.4f, u), V(e * 0.95f, 0.4f, u), 0.4f, 14); p.Box(Pt("#FBF3D8", 0.8f), e * 0.65f, 0.86f, 2.41f, 0.32f, 0.18f, 0.03f, true); } foreach (int e in new[] { 0, 1 }) Surfboard(p, V(-0.3f + e * 0.6f, 2.02f, -2), Quaternion.Euler(90, 0, 0), 3.1f, e * 2 + 1); p.Box(Pt("#F2B91D", 0.6f), 0, 1.72f, 0.7f, 1.1f, 0.14f, 0.24f, true); Solids.Add(new Rect(x - 2.4f, z - 0.95f, 4.8f, 1.9f)); } }
            var close = CloseFrontsSteps(fronts, k, lit, "Sand life"); while (close.MoveNext()) yield return null;
        }
    }
}
