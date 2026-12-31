using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public static partial class West
    {
        /// The little business row where West Channel Road meets the sea: each lot level, a step above the road beside it.
        public struct MouthLot { public Rect Foot, Pad; public float Y; public int Look, Floors, Streets, Seed; public int[] Shops; public string Sign, Hex; }
        static List<MouthLot> mouth;
        public static List<MouthLot> Mouth
        {
            get
            {
                if (mouth != null) return mouth; mouth = new List<MouthLot>(); MouthLot L(float x0, float z0, float x1, float z1, float y, int look, int floors, int streets, int seed, string sign, string hex, params int[] shops) => new MouthLot { Foot = Rect.MinMaxRect(x0, z0, x1, z1), Pad = Rect.MinMaxRect(x0 - 1.5f, z0 - 2.4f, x1 + 1.5f, z1 + 1.5f), Y = y, Look = look, Floors = floors, Streets = streets, Seed = seed, Shops = shops, Sign = sign, Hex = hex };
                mouth.Add(L(-930, 24, -912.4f, 35, 0.85f, 2, 1, 1 | 8, 71, "RODERICK'S ROADHOUSE", "#2F7A4B", 811, 808)); mouth.Add(L(-930, 39.4f, -912.4f, 57, 1.3f, 9, 1, 8, 72, null, null, 801, 804, 809)); mouth.Add(L(-926, 121, -908.6f, 137, 3.75f, 4, 2, 8, 73, null, null, 803, 806));
                mouth.Add(L(-887.6f, 24, -869, 40, 0.95f, 4, 2, 1 | 4, 74, "CHANNEL ROAD INN", "#1F5FA8", 800, 805)); mouth.Add(L(-887.6f, 44, -871, 59, 1.45f, 2, 1, 4, 75, null, null, 807, 802)); mouth.Add(L(-885.4f, 119, -868, 134, 3.75f, 9, 1, 4, 76, "CASA MARISOL", "#C8452F", 809, 817)); return mouth;
            }
        }
        public static bool AtMouth(float x, float z, float pad) { if (x < -960 || x > -830) return false; foreach (var m in Mouth) if (x > m.Pad.xMin - pad && x < m.Pad.xMax + pad && z > m.Pad.yMin - pad && z < m.Pad.yMax + pad) return true; return false; }
    }

    /// What fills the shore: the shops at the mouth of the canyon, and the wide sand between the bike path and the water.
    public partial class Town
    {
        void PlanWestShore()
        {
            int n = 0; foreach (var m in West.Mouth) { var lot = m; var a = m.Pad; Put("Canyon shops " + n++, a.xMin - 6, a.yMin - 6, a.xMax + 6, a.yMax + 4, 460, m.Y, t => t.WestMouthSteps(lot)); }
            for (int i = -2; i < 36; i++) { float x1 = -60 * i, x0 = x1 - 60, c = West.C(x0 + 30); int at = i; if (x0 < 95 && x1 > -60) continue; Put("Shore " + i, x0, c - 100, x1, c - 15, 260, 0, t => t.WestShoreSteps(at)); }
        }

        IEnumerator WestMouthSteps(West.MouthLot m)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var area = Rect.MinMaxRect(m.Pad.xMin - 6, m.Pad.yMin - 6, m.Pad.xMax + 6, m.Pad.yMax + 4); var fronts = OpenFronts(area); fronts.Pick = WestPick; var f = m.Foot; bool east = (m.Streets & 8) != 0; float y0 = m.Y;
            CityBuilding(k, fronts, f, m.Look, m.Floors, m.Streets, 0, m.Seed, named: m.Shops); ShopsPutOut(fronts); ShadeFoot(k, f); yield return null;
            // Paving that follows the ground from the door to the road, and a footing under the walls where it falls away.
            float Y(float x, float z) => West.Ground(x, z) - y0; var pave = Sf("slabs", "#D6CCB8"); float x0 = east ? f.xMax : f.xMin - 5.2f, x1 = east ? f.xMax + 5.2f : f.xMin; IEnumerator Lay(float ax, float bx, float az, float bz) { const int N = 6; int M = Mathf.CeilToInt((bz - az) / 2); for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { if (Pace.Long) yield return null; float a = Mathf.Lerp(ax, bx, i / (float)N), b = Mathf.Lerp(ax, bx, (i + 1f) / N), c = Mathf.Lerp(az, bz, j / (float)M), d = Mathf.Lerp(az, bz, (j + 1f) / M); if (West.RoadAt((a + b) / 2, (c + d) / 2, 0.2f) != null) continue; Vector3 P(float x, float z) => V(x, Mathf.Max(Y(x, z), -6) + 0.045f, z); k.Quad(pave, P(a, c), P(a, d), P(b, d), P(b, c), new Vector2(a, c) / 2, new Vector2(a, d) / 2, new Vector2(b, d) / 2, new Vector2(b, c) / 2); } }
            var lay = Lay(x0, x1, f.yMin, f.yMax); while (lay.MoveNext()) yield return null; yield return null; if ((m.Streets & 1) != 0) { lay = Lay(f.xMin, f.xMax, f.yMin - 5.4f, f.yMin); while (lay.MoveNext()) yield return null; } var foot = Sf("concrete", "#B9B1A1"); k.Box(foot, V(f.center.x, -0.8f, f.center.y), V(f.width - 0.1f, 1.5f, f.height - 0.1f), 0, 0.5f, true, true); yield return null;
            // Its name on the roof, on a frame of its own.
            if (m.Sign != null) { float h = m.Floors > 1 ? 9.6f : 5.8f, z = f.yMin + 0.5f; bool sea = (m.Streets & 1) != 0; var iron = Pt("#3A4045", 0.5f); if (sea) { foreach (int e in new[] { -1, 1 }) k.Tube(iron, V(f.center.x + e * 4.5f, h - 1.8f, z), V(f.center.x + e * 4.5f, h + 0.9f, z), 0.06f, 7); Sign(V(f.center.x, h + 0.35f, z - 0.12f), 180, m.Sign, m.Hex, 11, 1.1f, root); } float x = east ? f.xMax - 0.5f : f.xMin + 0.5f; foreach (int e in new[] { -1, 1 }) k.Tube(iron, V(x, h - 1.8f, f.center.y + e * 3.6f), V(x, h + 0.9f, f.center.y + e * 3.6f), 0.06f, 7); Sign(V(x + (east ? 0.12f : -0.12f), h + 0.35f, f.center.y), east ? 90 : 270, m.Sign, m.Hex, 9, 0.95f, root); }
            // Planters, tables under umbrellas, and bougainvillea at the corners.
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); float tx = east ? f.xMax + 3.3f : f.xMin - 3.3f; int n = Mathf.FloorToInt(f.height / 4.4f); for (int i = 0; i < n; i++) { float z = f.yMin + 2.2f + i * 4.4f; if (West.RoadAt(tx, z, 1.2f) != null) continue; if (i % 2 == 0) BayTable(d, V(tx, Y(tx, z) + 0.05f, z), i * 37, i % 4 == 0 ? "#2F7F86" : "#C8452F", "#F1EFE8"); else { d.Block(Sf("timber", "#A5835A"), V(tx, Y(tx, z), z), V(0.7f, 0.5f, 1.6f)); for (int j = 0; j < 3; j++) Shrub(p, tx, z - 0.5f + j * 0.5f, 0.3f, "5B8B45", j % 2 == 0 ? "#E07FA0" : "#F0B03C", i * 3 + j, Y(tx, z) + 0.42f); } } foreach (float z in new[] { f.yMin + 0.5f, f.yMax - 0.5f }) { float x = east ? f.xMin - 0.7f : f.xMax + 0.7f; Shrub(p, x, z, 0.8f, "4C7D3A", "#C2387E", (int)z, Y(x, z)); } });
            foreach (float z in new[] { f.yMin - 1.2f, f.yMax + 1.2f }) { float x = east ? f.xMax + 1 : f.xMin - 1; if (West.RoadAt(x, z, 1.5f) == null) Palm(V(x, Y(x, z), z), 8 + (int)z % 3); }
            var close = CloseFrontsSteps(fronts, k, lit, "Canyon shops"); while (close.MoveNext()) yield return null;
        }

        static bool ShoreHome(float x, float pad) { for (int i = 0; i < 28; i++) if (Mathf.Abs(x - HomeX(i)) < 10.5f + pad) return true; return false; }

        /// Sixty metres of the wide sand: people's camps, palms and lamps along the bike path, dunes behind a rope, boards for hire.
        IEnumerator WestShoreSteps(int i)
        {
            float x1 = -60 * i, x0 = x1 - 60; var k = new Kit { Chart = true }; var lit = new Kit(); var rng = new System.Random(i * 91 + 700); float R() => (float)rng.NextDouble(); float C(float x) => West.C(x); var fronts = OpenFronts(new Rect(x0, C(x0 + 30) - 100, 60, 85)); var s = PenAt(k, Vector3.zero); bool Wash(float x) => Mathf.Abs(x + 420) < 15 || Mathf.Abs(x + 1000) < 15 || Mathf.Abs(x + 1400) < 15; var spots = new List<(float x, float z, int kind, int seed)>();
            for (float x = x0 + 4 + R() * 3; x < x1 - 3; x += 6.5f + R() * 4) for (int row = 0; row < 3; row++) { float xx = x + row * 1.7f, z = C(xx) - 60 - row * 12.5f - R() * 7; if (R() < 0.36f || Wash(xx) && z > C(xx) - 78) continue; spots.Add((xx, z, rng.Next(7), rng.Next(1000))); }
            foreach (var c in spots) if (c.kind < 5) Parasol(s, c.x, c.z, 2.0f + c.seed % 3 * 0.12f, 1.2f, BeachCloth[c.seed % 6], c.seed % 3 == 0 ? BeachCloth[(c.seed + 2) % 6] : "#FBF8F0"); else if (c.kind == 5) BeachTent(s, c.x, c.z, c.seed % 50 - 25, BeachCloth[c.seed % 6]); yield return null;
            for (int part = 0; part < spots.Count; part += 5) { int from = part; fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int n = from; n < Mathf.Min(from + 5, spots.Count); n++) { var c = spots[n]; var q = PenOn(p, c.x, 0, c.z, c.seed % 60 + 150); if (c.kind % 2 == 0) { BeachTowel(q, -0.9f, -0.3f, c.seed); BeachTowel(q, 0.75f, -0.4f, c.seed + 3); } else { BeachChair(q, -0.8f, 0, 8, BeachCloth[(c.seed + 1) % 6]); BeachChair(q, 0.6f, 0.1f, -10, BeachCloth[(c.seed + 4) % 6]); } Bit(q, Pt(c.seed % 2 == 0 ? "#D9432E" : "#2F6FC0", 0.5f), 1.55f, 2.1f, 0, 0.34f, 0.2f, 0.58f); Bit(q, Pt("#F6F4EC", 0.4f), 1.52f, 2.13f, 0.34f, 0.42f, 0.17f, 0.61f); if (c.seed % 4 == 0) SandCastle(q, -2.2f, -1.2f); if (c.seed % 5 < 2) Surfboard(q, V(2.5f, 0.02f, -0.4f), Quaternion.Euler(4, 20, 0), 2.1f, c.seed); } }); }
            // Along the path: lamps, palms in twos and threes, barrels, benches that look at the sea, bikes left on their stands.
            for (float x = x0 + 9; x < x1; x += 30) { GlobeLamp(k, V(x, 0, C(x) - 44.4f), 4.2f); for (int j = 0; j < 3; j++) { float px = x + 7 + j * 3.4f, pz = C(px) - 42.6f + j % 2 * 2.4f; if (!Wash(px) && !ShoreHome(px, 0)) Palm(V(px, 0, pz), 9 + (int)Mathf.Abs(px) % 4); } }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (float x = x0 + 12; x < x1 - 3; x += 20) { float z = C(x) - 51.6f; if (Wash(x)) continue; Bench(p, x, z, 180); foreach (int e in new[] { 0, 1 }) { d.Cyl(Pt(e == 0 ? "#2F6FA8" : "#3F7A4C", 0.4f), V(x + 2 + e * 0.75f, 0, z), 0.3f, 0.92f, 12); d.Cyl(Pt("#22303A", 0.4f), V(x + 2 + e * 0.75f, 0.92f, z), 0.32f, 0.05f, 12); } if ((int)x % 2 == 0) Bike(d, V(x - 2, 0.03f, z), 60, "#2F7F86"); } }); yield return null;
            // Dunes behind a rope fence, where no house stands: mounds with beach grass and pink ice plant.
            bool Dune(float x) { if (ShoreHome(x, 2.5f) || Wash(x) || Mathf.Abs(x + 300) < 7 || x > -190 && x < -90 || x < -868 && x > -964) return false; return x < 60 || x > 100; } var sand = Sf("sand", "#E2CFA2"); var post = Sf("timber", "#9A8262"); var rope = Sf("weave", "#C9AE7C");
            for (float x = x0 + 2; x < x1 - 2; x += 4) { if (!Dune(x) || !Dune(x + 4)) continue; foreach (float d in new[] { -38.6f, -19.4f }) { var a = V(x, 0, C(x) + d); var b = V(x + 4, 0, C(x + 4) + d); k.Tube(post, a, a + V(0, 0.95f, 0), 0.05f, 6); if (!Dune(x + 8)) k.Tube(post, b, b + V(0, 0.95f, 0), 0.05f, 6); k.Tube(rope, a + V(0, 0.85f, 0), (a + b) / 2 + V(0, 0.7f, 0), 0.016f, 5, false); k.Tube(rope, (a + b) / 2 + V(0, 0.7f, 0), b + V(0, 0.85f, 0), 0.016f, 5, false); } }
            for (int n = 0; n < 9; n++) { float x = x0 + 5 + R() * 50, z = C(x) - 24 - R() * 10; if (!Dune(x - 4) || !Dune(x + 4)) continue; float r = 2.2f + R() * 1.6f, h = 0.35f + R() * 0.4f; k.Dome(sand, V(x, -0.05f, z), r, h, 16, 4); int seed = rng.Next(999); fronts.Details.Add(d => { var g = new System.Random(seed); float Q() => (float)g.NextDouble(); string[] blade = { "8FA05A", "A9AE6A", "748A48" }; for (int t = 0; t < 26; t++) { float a = Q() * 6.28f, q = Mathf.Sqrt(Q()) * r * 0.9f, bx = x + Mathf.Cos(a) * q, bz = z + Mathf.Sin(a) * q, by = h * Mathf.Sqrt(Mathf.Max(0, 1 - q * q / r / r)) - 0.08f; var m = LeafMat(blade[t % 3]); for (int e = 0; e < 7; e++) { float w = Q() * 6.28f, lean = 0.15f + Q() * 0.3f, tall = 0.45f + Q() * 0.45f; var u = V(Mathf.Sin(w), 0, -Mathf.Cos(w)) * 0.018f; var b = V(bx, by, bz); var tip = b + V(Mathf.Cos(w) * lean, tall, Mathf.Sin(w) * lean); d.Tri(m, b - u, tip, b + u, Vector2.zero, Vector2.up, Vector2.right); d.Tri(m, b + u, tip, b - u, Vector2.right, Vector2.up, Vector2.zero); } } for (int t = 0; t < 7; t++) { float a = Q() * 6.28f, q = r * (0.75f + Q() * 0.5f); d.Dome(Pt(t % 2 == 0 ? "#6E8A4A" : "#D9588E", 0.2f), V(x + Mathf.Cos(a) * q, 0, z + Mathf.Sin(a) * q), 0.28f, t % 2 == 0 ? 0.1f : 0.14f, 8, 2); } }); }
            yield return null;
            // Now and then: boards for hire on a rack, or swings and a climbing frame.
            float mid = x0 + 30, mz = C(mid) - 56.5f; if (i % 4 == 1) Hire(V(mid, 0, mz)); else if (i % 4 == 3) Play(V(mid, 0, mz));
            var close = CloseFrontsSteps(fronts, k, lit, "Shore"); while (close.MoveNext()) yield return null;

            void Hire(Vector3 at) { var p = PenAt(k, at); var wood = Sf("timber", "#B08B5E"); foreach (float x in new[] { -4.2f, 0, 4.2f }) { p.Tube(wood, V(x, 0, -0.5f), V(x, 1.5f, -0.5f), 0.06f, 7); p.Tube(wood, V(x, 0, 0.5f), V(x, 1.5f, 0.5f), 0.06f, 7); } foreach (float z in new[] { -0.5f, 0.5f }) p.Tube(wood, V(-4.3f, 1.45f, z), V(4.3f, 1.45f, z), 0.05f, 7); for (int j = 0; j < 12; j++) Surfboard(p, V(-3.9f + j * 0.7f, 0.02f, -0.66f), Quaternion.Euler(-6, 0, 0), 2.3f + j % 3 * 0.35f, i + j); Solids.Add(new Rect(at.x - 4.4f, at.z - 0.8f, 8.8f, 1.4f)); foreach (int e in new[] { -1, 1 }) p.Tube(wood, V(e * 2.2f, 0, 0.6f), V(e * 2.2f, 3.2f, 0.6f), 0.06f, 7); Sign(at + V(0, 2.95f, 0.7f), 0, "BOARDS & WETSUITS", "#1FA3A8", 4.6f, 0.6f, root); Sign(at + V(0, 2.95f, 0.5f), 180, "BOARDS & WETSUITS", "#1FA3A8", 4.6f, 0.6f, root); }
            void Play(Vector3 at) { var p = PenAt(k, at); var red = Pt("#D8433B", 0.5f); var blue = Pt("#2A62A8", 0.5f); var yellow = Pt("#F2B91D", 0.5f); p.Tube(blue, V(-6, 2.7f, 0), V(-0.6f, 2.7f, 0), 0.07f, 8); foreach (float x in new[] { -6, -0.6f }) foreach (int e in new[] { -1, 1 }) p.Tube(blue, V(x, -0.1f, e), V(x, 2.7f, 0), 0.06f, 8); for (int j = 0; j < 3; j++) { float x = -5 + j * 1.7f; foreach (int e in new[] { -1, 1 }) p.Tube(Pt("#B9C0C4", 0.7f), V(x + e * 0.22f, 2.7f, 0), V(x + e * 0.22f, 0.55f, j * 0.12f), 0.012f, 4); p.Box(Pt("#1D1F22", 0.3f), x, 0.53f, j * 0.12f, 0.5f, 0.05f, 0.24f, true); } p.Box(yellow, 4, 1.5f, 0, 1.5f, 0.1f, 1.5f, true); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) p.Tube(red, V(4 + e * 0.7f, -0.1f, g * 0.7f), V(4 + e * 0.7f, 3.1f, g * 0.7f), 0.07f, 8); k.Hip(blue, at + V(4, 3.05f, 0), 1.9f, 1.9f, 0.8f, 0, 0.1f); for (int j = 0; j < 8; j++) { Vector3 A(float t) => at + V(4.75f + t * 2.6f, 1.5f * (1 - t) * (1 - t * 0.25f) + 0.12f, 0); k.Quad(yellow, A(j / 8f) - V(0, 0, 0.3f), A(j / 8f) + V(0, 0, 0.3f), A((j + 1) / 8f) + V(0, 0, 0.3f), A((j + 1) / 8f) - V(0, 0, 0.3f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (int e in new[] { -1, 1 }) k.Tube(red, A(j / 8f) + V(0, 0.06f, e * 0.3f), A((j + 1) / 8f) + V(0, 0.06f, e * 0.3f), 0.05f, 6, false); } for (int j = 0; j < 5; j++) p.Tube(blue, V(3.2f - j * 0.02f, 0.3f + j * 0.3f, -0.5f), V(3.2f - j * 0.02f, 0.3f + j * 0.3f, 0.5f), 0.03f, 6); Solids.Add(new Rect(at.x + 3.2f, at.z - 0.8f, 1.6f, 1.6f)); }
        }

        /// One painted wall for a block: the first bare side wide enough for it.
        void BlockMural(Kit k, List<(Rect foot, int look, int floors, int streets, int joined, int seed)> list, int kind)
        {
            foreach (var (foot, _, floors, streets, joined, _) in list) for (int side = 2; side <= 3; side++)
            {
                int bit = side == 2 ? 4 : 8; if (((streets | joined) & bit) != 0 || foot.height < 9.5f || foot.width < 6) continue; var wall = Rect.MinMaxRect(foot.xMin - 0.04f, foot.center.y - Mathf.Min(foot.height / 2 - 0.6f, 6.5f), foot.xMax + 0.04f, foot.center.y + Mathf.Min(foot.height / 2 - 0.6f, 6.5f)); Mural(k, new Side(wall, side), floors > 1 ? 5.2f : 4.2f, kind & 1); return;
            }
        }
    }
}
