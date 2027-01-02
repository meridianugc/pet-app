using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pasadena, over the canyon from Glendale: the Arroyo Seco twelve metres deep with the Rose Bowl on its floor, the long arches of the Colorado
    /// Street Bridge over it, and the town behind: City Hall with its dome, Old Pasadena's shops, wooden bungalows, the Japanese garden. Its
    /// blocks and houses are the very last, so nobody else's number changes. This half says where everything is.
    public static partial class West
    {
        public const float ArroyoDeep = 12, PaBridgeX = VictoryX, PaBridgeSide = 12, PaZ0 = 3730, PaZ1 = 4095, PaX0 = -2230, PaX1 = -1890, ArroyoZ0 = 3504, ArroyoZ1 = 3704;
        /// Canyon and town together, the canyon alone, and what is paved.
        public static readonly Rect PasFlat = Rect.MinMaxRect(-2262, 3500, -1862, 4120), Arroyo = Rect.MinMaxRect(-2262, ArroyoZ0, -1862, ArroyoZ1), PasTown = Rect.MinMaxRect(-2239.5f, 3719.5f, -1880.5f, 4105.5f), RoseBowl = Rect.MinMaxRect(-2230, 3546, -2090, 3666);
        public static readonly Vector2 BowlAt = new Vector2(-2160, 3606);
        public static Road ArroyoDrive;
        public static bool InArroyo(float x, float z, float pad = 0) => In(Arroyo, x, z, pad);
        public static bool InPasadena(float x, float z, float pad = 0) => In(PasTown, x, z, pad);
        /// How far the canyon's floor lies under the town here.
        public static float ArroyoCut(float x, float z) => !Arroyo.Contains(new Vector2(x, z)) ? 0 : ArroyoDeep * Smooth(3506, 3532, z) * (1 - Smooth(3678, 3702, z)) * Smooth(-2260, -2234, x) * (1 - Smooth(-1890, -1864, x));
        /// Where the bridge's big piers stand, by z.
        public static readonly float[] PaPiers = { 3512, 3552, 3594, 3640, 3688 };

        static void PlanPasadenaRoads()
        {
            const float T = TownY; float[] zs = { PaZ0, 3850, 3975, PaZ1 }, xs = { PaX1, VictoryX, ShermanX, PaX0 }; var old = LaRoads.Find(r => r.Name == "Colorado St" && Mathf.Abs(r.P[0].x - VictoryX) < 1);
            var bridge = FlatStreet("Colorado Blvd", 8, 4, true, true, VictoryX, 3480, PaZ1, T, zs); if (old != null) { old.Next = bridge; bridge.Prev = old; }
            FlatStreet("California Blvd", 7, 3, false, true, PaX1, PaZ0, PaZ1, T, zs); FlatStreet("Walnut St", 7, 3, false, true, ShermanX, PaZ0, PaZ1, T, zs); FlatStreet("Mountain St", 6, 3, false, true, PaX0, PaZ0, PaZ1, T, zs);
            FlatStreet("Orange Grove Blvd", 7, 3, false, false, PaZ0, PaX1, PaX0, T, xs); FlatStreet("Fair Oaks Ave", 7, 3, false, false, 3850, PaX1, PaX0, T, xs); FlatStreet("Los Robles Ave", 6, 3, false, false, 3975, PaX1, PaX0, T, xs); FlatStreet("Lake Ave", 7, 3, false, false, PaZ1, PaX1, PaX0, T, xs);
            // Down into the canyon from the corner of California, along its bank, under the bridge, to the Rose Bowl's gate.
            Vector3 P(float x, float y, float z) => new Vector3(x, T + y, z); ArroyoDrive = Lay("Arroyo Dr", 4.5f, 1.5f, 2, false, P(PaX1, 0, PaZ0 - 7), P(-1890, -0.5f, 3706), P(-1893, -1.7f, 3692), P(-1903, -3.1f, 3679), P(-1922, -4.9f, 3669), P(-1948, -7.2f, 3664), P(-1976, -9.7f, 3664), P(-2000, -11.5f, 3664), P(-2022, -12, 3662), P(-2040, -12, 3655), P(-2050, -12, 3642));
            ArroyoDrive.Onto = new[] { LaRoads.Find(r => r.Name == "Orange Grove Blvd") }; Hill(ArroyoDrive, 1e4f, -1e4f, 0, 15); HillRoads[HillRoads.Count - 1].Only = (x, z) => z < 3702 && x > -2044; ArroyoDrive.Bank = 14;
        }

        static void PlanPasadenaCells(System.Action<float, float, float, float> block)
        {
            int from = Cells.Count; void Is(Lot k, int least, int most, bool busy, string name = null) { var c = Cells[Cells.Count - 1]; c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; c.Name = name; }
            block(PaX0, PaZ0, ShermanX, 3850); Is(Lot.Homes, 1, 1, false); block(ShermanX, PaZ0, VictoryX, 3850); Is(Lot.Shops, 1, 3, true); block(VictoryX, PaZ0, PaX1, 3850); Is(Lot.Keep, 1, 1, false, "Craftsman house");
            block(PaX0, 3850, ShermanX, 3975); Is(Lot.Keep, 1, 1, true, "Pasadena City Hall"); block(ShermanX, 3850, VictoryX, 3975); Is(Lot.Shops, 2, 3, true); block(VictoryX, 3850, PaX1, 3975); Is(Lot.Shops, 1, 2, true);
            block(PaX0, 3975, ShermanX, PaZ1); Is(Lot.Homes, 1, 1, false); block(ShermanX, 3975, VictoryX, PaZ1); Is(Lot.Mid, 3, 7, true); block(VictoryX, 3975, PaX1, PaZ1); Is(Lot.Keep, 1, 1, false, "Japanese garden");
            for (int i = from; i < Cells.Count; i++) Cells[i].Late = true;
        }

        static void PlanPasadenaEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float S = -1874, N = -2246, E = 3492.5f, A = VictoryX + 12.3f, B = VictoryX - 12.3f, R = 3706;
            // The end of Colorado in Glendale runs out to the bridge; along both rims you look down into the canyon.
            add(Rim.Low, null, V(A, E), V(A, 3507), V(S, 3507)); add(Rim.Low, null, V(B, E), V(B, 3507), V(N, 3507)); add(Rim.Fence, null, V(S, 3507), V(S, R)); add(Rim.Fence, null, V(N, 3507), V(N, R));
            add(Rim.Low, null, V(S, R), V(PaX1 + 7, R)); add(Rim.Low, null, V(PaX1 - 7, R), V(A, R)); add(Rim.Low, null, V(B, R), V(N, R)); add(Rim.Wall, null, V(S, R), V(S, 4110), V(N, 4110), V(N, R));
        }

        static void PlanPasadena(Abroad.Land l)
        {
            l.Decks.Add(Deck("Colorado Street Bridge", PaBridgeSide, 0, new[] { new Vector3(PaBridgeX, TownY, ArroyoZ0 - 1), new Vector3(PaBridgeX, TownY, ArroyoZ1 + 1) }));
            foreach (int e in new[] { -1, 1 }) l.Solid(W(Rect.MinMaxRect(PaBridgeX + e * PaBridgeSide - 0.3f, ArroyoZ0 + 3, PaBridgeX + e * PaBridgeSide + 0.3f, ArroyoZ1 + 2)), TownY - 1.2f, TownY + 30);
            foreach (float z in PaPiers) foreach (int e in new[] { -1, 1 }) l.Solid(W(Rect.MinMaxRect(PaBridgeX + e * 7.6f - 2.3f, z - 1.9f, PaBridgeX + e * 7.6f + 2.3f, z + 1.9f)), TownY - 16, TownY - 1.9f);
        }

        static void PlanPasadenaMap(System.Action<string, int, float, float, float, float> M) { M("#D9D3C6", 1, PasTown.xMin, PasTown.yMin, PasTown.xMax, PasTown.yMax); M("#A9BC7C", 1, -2246, 3506, -1874, 3706); M("#F4F1E8", 3, BowlAt.x - 64, BowlAt.y - 50, BowlAt.x + 64, BowlAt.y + 50); M("#8FBF6A", 4, BowlAt.x - 42, BowlAt.y - 22, BowlAt.x + 42, BowlAt.y + 22); M("#B9B5AA", 2, -2086, 3562, -2030, 3648); M("#9BB77C", 2, -1994, 3985, -1900, 4085); }
        static void PasadenaDistricts(System.Action<string, float, float, float, float> D) { D("Rose Bowl", -2240, 3520, -2026, 3690); D("Arroyo Seco", -2262, 3506, -1862, 3706); D("Old Pasadena", ShermanX, PaZ0, PaX1, 3975); D("Pasadena", -2262, 3700, -1862, 4140); }
    }

    public partial class Town
    {
        void PlanPasadenaSights()
        {
            const float T = West.TownY, D = T - West.ArroyoDeep, X = West.PaBridgeX; var bridge = Put("Colorado Street Bridge", X - 15, 3496, X + 15, 3712, 1500, T, t => t.PaBridgeSteps()); bridge.Lo = -16;
            var b = West.RoseBowl; Put("Rose Bowl", b.xMin, b.yMin, b.xMax, b.yMax, 1500, D, t => t.RoseBowlSteps()); Put("Rose Bowl parking", -2088, 3540, -2026, 3672, 420, D, t => t.BowlParkingSteps()); Put("Arroyo trail", -1990, 3530, -1884, 3660, 320, D, t => t.ArroyoSteps());
        }
        bool PlanPasadenaKeep(West.Cell c)
        {
            var r = c.R; const float T = West.TownY; switch (c.Name)
            {
                case "Pasadena City Hall": Put(c.Name, r.xMin, r.yMin, r.xMax, r.yMax, 1500, T, t => t.PaHallSteps(r)); return true;
                case "Craftsman house": Put(c.Name, r.xMin, r.yMin, r.xMax, r.yMax, 700, T, t => t.GreeneHouseSteps(r)); return true;
                case "Japanese garden": Put(c.Name, r.xMin, r.yMin, r.xMax, r.yMax, 500, T, t => t.MoonGardenSteps(r)); return true;
            }
            return false;
        }

        // ---------- The bridge ----------

        /// Nine tall arches they built in 1913: two ribs of concrete to each, thin posts from the ribs to the deck, a balustrade with lookouts over every pier, lamps in clusters of five.
        IEnumerator PaBridgeSteps()
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); var conc = Sf("concrete", "#DCCFB4"); var pale = Sf("concrete", "#EADFC8"); var iron = Pt("#2E4A42", 0.5f); const float X = West.PaBridgeX, S = West.PaBridgeSide, Z0 = West.ArroyoZ0, Z1 = West.ArroyoZ1; float Floor(float z) => West.Ground(X, z) - West.TownY;
            k.Box(conc, V(X, -0.55f, (Z0 + Z1) / 2), V(S * 2 + 0.9f, 1, Z1 - Z0 + 2), 0, 0.5f, false, true); foreach (int e in new[] { -1, 1 }) { k.Box(pale, V(X + e * (S + 0.5f), -0.35f, (Z0 + Z1) / 2), V(0.5f, 0.5f, Z1 - Z0 + 2), 0, 0.5f, true, true); for (float z = Z0 + 1; z < Z1; z += 1.6f) k.Box(pale, V(X + e * (S + 0.45f), -0.85f, z), V(0.55f, 0.5f, 0.5f), 0, 0.5f, false, true); } yield return null;
            // The ribs, post after post.
            var at = new List<float>(West.PaPiers) { 3703 }; for (int i = 0; i + 1 < at.Count; i++)
            {
                float a = at[i] + 1.9f, b = at[i + 1] - (i + 2 == at.Count ? 0 : 1.9f); bool stub = b - a < 20; if (stub) continue; float foot = -10.2f, top = -2.5f; foreach (int e in new[] { -1, 1 })
                {
                    Vector3 A(float t) => V(X + e * 7.6f, Mathf.Lerp(foot, top, Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(t * 2 - 1), 2.1f)))), Mathf.Lerp(a, b, t)); const int N = 22; for (int j = 0; j < N; j++) { float u = (1 - Mathf.Cos(j * Mathf.PI / N)) / 2, v = (1 - Mathf.Cos((j + 1) * Mathf.PI / N)) / 2; SouthSights.Beam(k, conc, A(u), A(v), Vector3.right, 3.2f, 1.1f); }
                    int m = Mathf.RoundToInt((b - a) / 3.6f); for (int j = 1; j < m; j++) { var p = A(j / (float)m); if (p.y > -2.8f) continue; k.Box(conc, V(p.x, (p.y - 1) / 2, p.z), V(2.7f, -p.y - 1, 0.55f)); k.Box(pale, V(p.x, -1.25f, p.z), V(3, 0.4f, 0.95f), 0, 0.5f, false, true); } if (Pace.Long) yield return null;
                    for (int j = 0; j < m; j++) { float z = Mathf.Lerp(a, b, (j + 0.5f) / m), w = (b - a) / m / 2 - 0.28f; if (A((j + 0.5f) / m).y > -3.4f) continue; for (int q = 0; q < 6; q++) { float s = q * Mathf.PI / 6, t = s + Mathf.PI / 6; foreach (int f in new[] { -1, 1 }) SouthSights.Facing(k, conc, V(X + e * 7.6f + f * 1.35f, -1.05f - w + Mathf.Sin(s) * w, z - Mathf.Cos(s) * w), V(X + e * 7.6f + f * 1.35f, -1.05f - w + Mathf.Sin(t) * w, z - Mathf.Cos(t) * w), V(X + e * 7.6f + f * 1.35f, -1, z - Mathf.Cos(t) * w), V(X + e * 7.6f + f * 1.35f, -1, z - Mathf.Cos(s) * w), V(f, 0, 0)); } } yield return null;
                }
                for (int j = 1; j < 5; j++) { float t = j / 5f, y = Mathf.Lerp(foot, top, Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(t * 2 - 1), 2.1f)))); k.Box(conc, V(X, y, Mathf.Lerp(a, b, t)), V(12.2f, 0.8f, 0.8f), 0, 0.5f, true, true); }
            }
            // The piers, a lookout with a bench over each.
            foreach (float z in West.PaPiers)
            {
                float lo = Floor(z) - 1.5f; foreach (int e in new[] { -1, 1 }) { k.Box(conc, V(X + e * 7.6f, (lo - 1) / 2, z), V(4.2f, -lo - 1, 3.4f)); k.Box(pale, V(X + e * 7.6f, lo + 2.1f, z), V(4.9f, 1.2f, 4), 0, 0.5f, true, false); foreach (int f in new[] { -1, 1 }) k.Box(pale, V(X + e * 9.75f, (lo - 1) / 2, z + f * 1), V(0.3f, -lo - 1, 0.6f)); k.Box(pale, V(X + e * 7.6f, -9.7f, z), V(4.7f, 0.6f, 3.9f), 0, 0.5f, true, true); }
                k.Box(conc, V(X, -5.5f, z), V(11.4f, 1.2f, 2), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { var c = V(X + e * (S + 0.6f), 0, z); k.Cyl(conc, c - Vector3.up * 2.6f, 0.7f, 2.5f, 14, false, 0.5f, 2.1f); k.Cyl(pale, c - Vector3.up * 0.15f, 2.15f, 0.2f, 18); }
            } yield return null;
            // The balustrade and its lamps.
            foreach (int e in new[] { -1, 1 })
            {
                float x = X + e * (S + 0.05f); k.Box(pale, V(x, 0.18f, (Z0 + Z1) / 2), V(0.5f, 0.3f, Z1 - Z0 + 2), 0, 0.5f, true, true); k.Box(pale, V(x, 1.16f, (Z0 + Z1) / 2), V(0.48f, 0.18f, Z1 - Z0 + 2), 0, 0.5f, true, true); for (float z = Z0 - 0.5f; z < Z1 + 1; z += 0.72f) { k.Box(conc, V(x, 0.7f, z), V(0.2f, 0.78f, 0.3f), 0, 0.5f, false); if (Pace.Long) yield return null; }
                for (int i = 0; i <= 12; i++)
                {
                    float z = Mathf.Lerp(Z0, Z1, i / 12f); k.Box(pale, V(x, 0.72f, z), V(0.72f, 1.5f, 0.8f), 0, 0.5f, true, true); k.Cyl(iron, V(x, 1.45f, z), 0.16f, 0.4f, 10); k.Cyl(iron, V(x, 1.8f, z), 0.07f, 2.1f, 8); foreach (var (dx, dz, y) in new[] { (0f, 0f, 4.05f), (0.42f, 0f, 3.35f), (-0.42f, 0, 3.35f), (0, 0.42f, 3.35f), (0, -0.42f, 3.35f) }) { if (dx != 0 || dz != 0) k.Tube(iron, V(x, 3.1f, z), V(x + dx, y - 0.1f, z + dz), 0.03f, 5, false); var g = V(x + dx, y - 0.16f, z + dz); k.Dome(Pt("#F2EEDF", 0.5f), g, 0.2f, 0.34f, 10, 4); HillHouses.After(lit).Dome(HillHouses.Lamp(), g - V(0, 0.01f, 0), 0.215f, 0.36f, 10, 4); }
                } yield return null;
            }
            foreach (float z in new[] { Z0 - 3f, Z1 + 3.2f }) { var c = V(X + (z < 3600 ? -1 : 1) * 11.2f, 0, z); k.Block(conc, c, V(1.2f, 1.7f, 0.5f)); Spot(c, 0.6f); Sign(c + V(0, 1.1f, z < 3600 ? -0.28f : 0.28f), z < 3600 ? 180 : 0, "COLORADO ST BRIDGE", "#4A5A48", 1.1f, 0.3f, root); }
            lit.Build(root, "Bridge lights", false, true); LitAfterDark(HillHouses.After(lit), root, "Bridge lamps after dark"); var up = Steps(k, root, "Colorado Street Bridge"); while (up.MoveNext()) yield return null;
        }

        // ---------- The canyon ----------

        IEnumerator BowlParkingSteps()
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); var r = Rect.MinMaxRect(-2088, 3560, -2030, 3650); var fronts = OpenFronts(r); k.Ground(Sf("asphalt", "#5A5C60"), r, 0.03f); var line = Pt("#F1EFE8", 0.2f); var rng = new System.Random(77); string[] hex = { "#E9E8E4", "#8E1F24", "#23426B", "#1F2226", "#5C6369", "#2F4A3C", "#C9A227" };
            foreach (float x in new[] { -2083.5f, -2068.5f, -2063.5f, -2048.5f, -2035 }) for (int i = 0; i < 23; i++) { float z = 3564 + i * 2.8f; if (x > -2040 && z > 3620 || x < -2080 && Mathf.Abs(z - 3606) < 9) continue; k.Ground(line, Rect.MinMaxRect(x - 2.4f, z - 0.06f, x + 2.4f, z + 0.06f), 0.05f); if (i < 22 && rng.NextDouble() < 0.5) { var p = V(x, 0.04f, z + 1.4f); ParkedCars.Put(ParkedCars.Any(i * 7 + (int)-x), p, i % 2 == 0 ? 90 : 270, hex[rng.Next(7)]); Solids.Add(new Rect(p.x - 2.35f, p.z - 0.95f, 4.7f, 1.9f)); } if (Pace.Long) yield return null; }
            foreach (float z in new[] { 3575f, 3598, 3626 }) foreach (float x in new[] { -2066f, -2051 }) { GlobeLamp(k, V(x, 0, z + 0.1f), 6); Spot(V(x, 0, z + 0.1f), 0.2f); } for (int i = 0; i < 8; i++) { StreetTree(V(-2029 + i % 2 * 1.4f, 0, 3562 + i * 7.4f), i); if (Pace.Long) yield return null; } StreetCart(k, fronts, V(-2085, 0, 3588), 90, 0); StreetCart(k, fronts, V(-2085, 0, 3625), 90, 2);
            foreach (var (x, z, y) in new[] { (-2086f, 3600f, 90f), (-2084.5f, 3602, 210), (-2086, 3612, 80), (-2081, 3590, 250), (-2082, 3622, 300) }) SeatAt(V(x, 0.05f, z), y, Rest.Stand); var done = Done(k, lit, fronts, "Bowl parking"); while (done.MoveNext()) yield return null;
        }

        /// The canyon's south end: the stream over its stones, sycamores, a path, boulders, people out walking.
        IEnumerator ArroyoSteps()
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); var r = Rect.MinMaxRect(-1990, 3534, -1894, 3652); var fronts = OpenFronts(r); var bed = Sf("gravel", "#B8AC92"); var path = Sf("gravel", "#DCC9A2"); float G(float x, float z) => West.Ground(x, z) - West.TownY + West.ArroyoDeep; float S(float x) => 3556 + Mathf.Sin(x * 0.07f) * 6; float W(float x) => 3600 + Mathf.Sin(x * 0.045f + 1) * 12; bool Dry(float x, float z, float q) => Mathf.Abs(z - S(x)) > 3.4f + q && Mathf.Abs(z - W(x)) > 1.6f + q && G(x, z) < 0.6f;
            void Strip(Material m, System.Func<float, float> c, float half, float y) { for (float x = -2026; x < -1897; x += 3) { float a = c(x), b = c(x + 3), ya = Mathf.Max(0, G(x, a)) + y, yb = Mathf.Max(0, G(x + 3, b)) + y; SouthSights.Lay(k, m, V(x, ya, a - half), V(x + 3, yb, b - half), V(x + 3, yb, b + half), V(x, ya, a + half)); } } Strip(bed, S, 3.2f, 0.05f); Strip(WestPool, S, 1.5f, 0.1f); Strip(path, W, 1.3f, 0.06f); yield return null;
            var rng = new System.Random(19); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); for (int i = 0; i < 46; i++) { float x = R(-1988, -1906), z = S(x) + (i % 2 * 2 - 1) * R(1.3f, 3); Boulder(k, V(x, G(x, z) - 0.1f, z), R(0.25f, 0.8f), 0.6f, i, i % 2 == 0 ? "#A89C88" : "#BDB29C"); if (Pace.Long) yield return null; } yield return null;
            for (int i = 0, n = 0; i < 90 && n < 22; i++) { float x = R(-1984, -1904), z = R(3538, 3648); if (!Dry(x, z, 1.6f)) continue; n++; if (n % 3 == 0) LiveOak(k, V(x, G(x, z), z), R(6, 8), i); else StreetTree(V(x, G(x, z), z), i); Firm(V(x, 0, z), 0.5f); if (Pace.Long) yield return null; }
            LawnLife(k, fronts, r, 0.02f, (x, z, q) => Dry(x, z, q), 91); foreach (var (x, y) in new[] { (-1975f, 90f), (-1940, 270), (-1938.5f, 265), (-1915, 100) }) SeatAt(V(x, G(x, W(x)) + 0.07f, W(x)), y, Rest.Stand); yield return null; var close = CloseFrontsSteps(fronts, k, lit, "Arroyo"); while (close.MoveNext()) yield return null;
        }

        IEnumerator RoseBowlSteps()
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); var c = V(West.BowlAt.x, 0, West.BowlAt.y); k.Ground(Sf("slabs", "#D3CDBF"), West.RoseBowl, 0.03f); foreach (int _ in SouthSights.RoseBowl(k, lit, c)) yield return null; Map.Add((new Rect(c.x - 64, c.z - 50, 128, 100), Shapes.Hex("#F4F1E8"), 3));
            Sign(c + V(67.4f, 12.1f, 0), 90, "ROSE BOWL", "#1F5A3A", 19, 3.4f, root); foreach (float z in new[] { -40f, -28, -16, 16, 28, 40 }) { var p = c + V(66.5f, 0, z); if (Mathf.Abs(z) < 30) Palm(p, 13 + (int)Mathf.Abs(z) % 3); } yield return null; lit.Build(root, "Bowl lights", false, true); LitAfterDark(HillHouses.After(lit), root, "Bowl after dark"); var up = Steps(k, root, "Rose Bowl"); while (up.MoveNext()) yield return null;
        }

        // ---------- City Hall ----------

        static void ArchRing(Kit k, Material m, Vector3 c, Vector3 right, float r, float wide, float deep) { var side = Vector3.Cross(Vector3.up, right); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 10, b = a + Mathf.PI / 10; SouthSights.Beam(k, m, c + right * Mathf.Cos(a) * r + Vector3.up * Mathf.Sin(a) * r, c + right * Mathf.Cos(b) * r + Vector3.up * Mathf.Sin(b) * r, side, deep, wide); } }
        /// Cream walls with a red tile roof round a garden court, open arches, and over the front door a tower of arches with its ribbed dome and a lantern on top.
        IEnumerator PaHallSteps(Rect r)
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); var wall = Sf("stucco", "#EBDCBB"); var trim = Sf("ashlar", "#F3E9D2"); var tile = Sf("rooftile", "#B8603C"); var dome = Sf("rooftile", "#C0694A"); var glass = Pt("#33444C", 0.85f); var frame = Pt("#4A5A50", 0.4f); var dark = Pt("#3A3027", 0.2f); float cx = r.center.x, z0 = r.yMin + 14, z1 = r.yMax - 8; const float H = 11.5f, W = 38; k.Ground(Sf("slabs", "#DDD0B6"), r, 0.02f); k.Ground(Sf("grass", "#6F9A45"), Rect.MinMaxRect(cx - W + 13, z0 + 20, cx + W - 13, z1 - 8), 0.035f); yield return null;
            // Three wings: the front with a way through under the tower, one on each side of the court.
            void Wing(float xa, float za, float xb, float zb, bool along) { Mass(k, wall, xa, za, xb, zb, 0, H); foreach (float y in new[] { 0.5f, 5.3f, H - 0.3f }) k.Box(trim, V((xa + xb) / 2, y, (za + zb) / 2), V(xb - xa + 0.5f, y < 1 ? 1 : 0.4f, zb - za + 0.5f), 0, 0.5f, true, true); k.Gable(tile, wall, V((xa + xb) / 2, H, (za + zb) / 2), along ? zb - za : xb - xa, along ? xb - xa : zb - za, 3, along ? 90 : 0, 0.9f); }
            foreach (int e in new[] { -1, 1 }) { float a = cx + e * 9, b = cx + e * W; Wing(Mathf.Min(a, b), z0, Mathf.Max(a, b), z0 + 13, false); a = cx + e * (W - 11); Wing(Mathf.Min(a, b), z0 + 13, Mathf.Max(a, b), z1, true); } yield return null;
            foreach (int e in new[] { -1, 1 }) { float a = Mathf.Min(cx + e * 10.5f, cx + e * (W - 1)), b = Mathf.Max(cx + e * 10.5f, cx + e * (W - 1)); foreach (float y in new[] { 3.1f, 8.1f }) { Panes(k, glass, frame, false, -1, z0, a, b, y, 7, 1.7f, 2.6f); Panes(k, glass, frame, true, e, cx + e * W, z0 + 1, z1 - 1, y, 17, 1.7f, 2.6f); if (Pace.Long) yield return null; Panes(k, glass, frame, true, -e, cx + e * (W - 11), z0 + 15, z1 - 1, y + 0.2f, 12, 1.6f, 2.4f); Panes(k, glass, frame, false, 1, z1, Mathf.Min(cx + e * W, cx + e * (W - 11)) + 1, Mathf.Max(cx + e * W, cx + e * (W - 11)) - 1, y, 3, 1.7f, 2.6f); } for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(a, b, (i + 0.5f) / 7); ArchRing(k, trim, V(x, 9.45f, z0 - 0.05f), Vector3.right, 1, 0.22f, 0.25f); } yield return null; }
            // The covered walk along the court: columns and arches, lanterns.
            foreach (int e in new[] { -1, 1 }) { float x = cx + e * (W - 15); for (int i = 0; i < 13; i++) { float z = z0 + 17 + i * 4.1f; if (z > z1 - 1) break; k.Cyl(trim, V(x, 0, z), 0.3f, 3, 12); Solids.Add(new Rect(x - 0.51f, z - 0.51f, 1.02f, 1.02f)); k.Box(trim, V(x, 3.1f, z), V(0.8f, 0.25f, 0.8f), 0, 0.5f, true, true); if (z + 4.1f < z1 - 1) ArchRing(k, trim, V(x, 3.2f, z + 2.05f), Vector3.forward, 1.85f, 0.35f, 0.6f); if (i % 3 == 1) { k.Tube(dark, V(x + e * 2, 5, z), V(x + e * 2, 3.9f, z), 0.02f, 4, false); lit.Box(Shapes.Glow(Shapes.Hex("#FFE0A8")), V(x + e * 2, 3.7f, z), V(0.24f, 0.4f, 0.24f), 0, 0.5f, true, true); } if (Pace.Long) yield return null; } SouthSights.Tiles(k, tile, V(x - e * 0.6f, 5.1f, z0 + 14), V(x - e * 0.6f, 5.1f, z1), V(x + e * 4.1f, 6.1f, z1), V(x + e * 4.1f, 6.1f, z0 + 14)); k.Box(wall, V(x, 5, (z0 + 14 + z1) / 2), V(0.5f, 0.5f, z1 - z0 - 14), 0, 0.5f, true, true); } yield return null;
            // The tower: four legs with the tall arch between them, a row of arches over it, the drum, the dome, the lantern.
            foreach (int e in new[] { -1, 1 }) { Mass(k, wall, Mathf.Min(cx + e * 4, cx + e * 9.6f), z0 - 3, Mathf.Max(cx + e * 4, cx + e * 9.6f), z0 + 16, 0, 10); foreach (float z in new[] { z0 - 3.2f, z0 + 16.2f }) { k.Box(trim, V(cx + e * 4.6f, 5, z), V(0.9f, 10, 0.5f)); k.Box(trim, V(cx + e * 9.2f, 9, z), V(0.9f, 18, 0.5f)); } } k.Box(wall, V(cx, 14, z0 + 6.5f), V(19.2f, 8, 19), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) { float z = f < 0 ? z0 - 3.1f : z0 + 16.1f; ArchRing(k, trim, V(cx, 6.2f, z), Vector3.right, 4.1f, 0.7f, 0.5f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8; SouthSights.Facing(k, wall, V(cx - Mathf.Cos(a) * 4, 6.2f + Mathf.Sin(a) * 4, z - f * 0.05f), V(cx - Mathf.Cos(b) * 4, 6.2f + Mathf.Sin(b) * 4, z - f * 0.05f), V(cx - Mathf.Cos(b) * 4, 10.3f, z - f * 0.05f), V(cx - Mathf.Cos(a) * 4, 10.3f, z - f * 0.05f), V(0, 0, f)); } } yield return null;
            foreach (float y in new[] { 10.3f, 18 }) k.Box(trim, V(cx, y, z0 + 6.5f), V(20.6f, 0.7f, 20.4f), 0, 0.5f, true, true); for (int s = 0; s < 4; s++) { var q = Quaternion.Euler(0, s * 90, 0); var m = V(cx, 0, z0 + 6.5f); for (int i = -1; i <= 1; i++) { float off = s % 2 == 0 ? 9.55f : 9.65f; k.Box(dark, m + q * V(i * 5.2f, 13.6f, off), V(2.6f, 4, 0.12f), s * 90, 0.5f, true, true); ArchRing(k, trim, m + q * V(i * 5.2f, 15.6f, off + 0.05f), q * Vector3.right, 1.35f, 0.3f, 0.3f); HillHouses.After(lit).Box(HillHouses.Lamp(), m + q * V(i * 5.2f, 13.6f, off + 0.16f), V(2.3f, 3.7f, 0.03f), s * 90, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Cyl(trim, m + q * V(i * 5.2f + e * 1.6f, 11.4f, off + 0.2f), 0.2f, 4, 8); } foreach (int e in new[] { -1, 1 }) { var p = m + q * V(8.4f, 18.3f, 8.4f); if (e > 0) { k.Cyl(wall, p, 1.5f, 3.4f, 10); k.Cyl(trim, p + Vector3.up * 3.4f, 1.7f, 0.3f, 12); k.Dome(dome, p + Vector3.up * 3.7f, 1.5f, 1.7f, 14, 5); k.Cyl(trim, p + Vector3.up * 5.3f, 0.2f, 0.9f, 8, true, 0.5f, 0.05f); } } if (Pace.Long) yield return null; }
            { var m = V(cx, 18.3f, z0 + 6.5f); k.Cyl(wall, m, 8.1f, 1.6f, 32); k.Cyl(wall, m + Vector3.up * 1.6f, 6.4f, 8, 32); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Cyl(trim, m + o * 7.3f + Vector3.up * 1.6f, 0.36f, 6.4f, 10); float b = a + Mathf.PI / 16; var w = V(Mathf.Cos(b), 0, Mathf.Sin(b)); k.Box(dark, m + w * 6.4f + Vector3.up * 4.6f, V(1.5f, 4.6f, 0.2f), 90 - b * Mathf.Rad2Deg, 0.5f, true, true); HillHouses.After(lit).Box(HillHouses.Lamp(), m + w * 6.62f + Vector3.up * 4.6f, V(1.3f, 4.3f, 0.03f), 90 - b * Mathf.Rad2Deg, 0.5f, true, true); } yield return null; k.Cyl(trim, m + Vector3.up * 8, 8, 0.9f, 32); k.Cyl(trim, m + Vector3.up * 8.9f, 7.6f, 0.5f, 32); k.Dome(dome, m + Vector3.up * 9.4f, 7.3f, 8, 32, 10); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; Vector3 D(float t) => m + Vector3.up * (9.4f + Mathf.Sin(t) * 8.1f) + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * Mathf.Cos(t) * 7.4f; for (int j = 0; j < 7; j++) k.Tube(trim, D(j * 0.2f), D((j + 1) * 0.2f), 0.13f, 5, false); } var t0 = m + Vector3.up * 17; k.Cyl(trim, t0, 2.4f, 0.6f, 18); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(trim, t0 + V(Mathf.Cos(a) * 1.8f, 0.6f, Mathf.Sin(a) * 1.8f), 0.22f, 3.6f, 8); } lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE6B4")), t0 + Vector3.up * 0.6f, 0.9f, 3.4f, 12); k.Cyl(trim, t0 + Vector3.up * 4.2f, 2.3f, 0.5f, 18); k.Dome(dome, t0 + Vector3.up * 4.7f, 2, 2.2f, 18, 6); k.Cyl(trim, t0 + Vector3.up * 6.8f, 0.5f, 1.3f, 10, true, 0.5f, 0.2f); k.Dome(Pt("#D9B24A", 0.9f), t0 + Vector3.up * 8.1f, 0.42f, 0.8f, 12, 5); k.Cyl(Pt("#D9B24A", 0.9f), t0 + Vector3.up * 8.8f, 0.05f, 1.6f, 6); } yield return null;
            Sign(V(cx, 11, z0 - 3.25f), 180, "PASADENA CITY HALL", "#7A6648", 11, 0.9f, root); for (int i = 0; i < 3; i++) k.Box(trim, V(cx, 0.05f + i * 0.04f, z0 - 3.9f - i * 0.0f), V(20 - i * 1.2f, 0.06f, 3.2f - i * 0.9f), 0, 0.5f, true, false);
            // The court: a fountain with three bowls, roses in beds, lemon trees in pots, benches. Out front lawns, palms and flags.
            var f0 = V(cx, 0, (z0 + 20 + z1 - 8) / 2); Basin(k, f0, 4.4f, "#E4D6B8"); k.Cyl(trim, f0, 0.5f, 2.4f, 14); k.Cyl(trim, f0 + Vector3.up * 1.6f, 0.5f, 0.5f, 20, true, 0.5f, 2); k.Cyl(trim, f0 + Vector3.up * 2.1f, 0.35f, 1.6f, 12); k.Cyl(trim, f0 + Vector3.up * 3.3f, 0.3f, 0.35f, 18, true, 0.5f, 1.1f); VaJets(k, f0 + Vector3.up * 0.4f, 3, 2, 12); VaJets(k, f0 + Vector3.up * 3.4f, 0.4f, 1.4f, 6); k.Ring(Sf("slabs", "#E6DAC0"), f0 + Vector3.up * 0.045f, 7.4f, 0.01f, 30); foreach (var (a, b, x, z) in new[] { (cx - 1.5f, z0 + 16, cx + 1.5f, f0.z - 4), (cx - 1.5f, f0.z + 4, cx + 1.5f, z1), (cx - W + 13, f0.z - 1.5f, f0.x - 4, f0.z + 1.5f), (f0.x + 4, f0.z - 1.5f, cx + W - 13, f0.z + 1.5f) }) k.Ground(Sf("slabs", "#E6DAC0"), Rect.MinMaxRect(a, b, x, z), 0.05f);
            for (int i = 0; i < 4; i++) FlowerRound(k, fronts, f0 + V(i % 2 == 0 ? -12 : 12, 0, i < 2 ? -10 : 10), 2.4f, i + 2); foreach (var (x, z) in new[] { (-16f, -15f), (16, -15), (-16, 15), (16, 15) }) { StreetTree(f0 + V(x, 0, z), (int)(x + z * 3)); Spot(f0 + V(x, 0, z), 0.4f); } fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Mathf.PI / 4; Bench(p, f0.x + Mathf.Cos(a) * 7.6f, f0.z + Mathf.Sin(a) * 7.6f, 270 - a * Mathf.Rad2Deg); } }); yield return null;
            foreach (int e in new[] { -1, 1 }) { k.Ground(Sf("grass", "#6F9A45"), Rect.MinMaxRect(Mathf.Min(cx + e * 12, cx + e * 42), r.yMin + 3, Mathf.Max(cx + e * 12, cx + e * 42), z0 - 2), 0.035f); foreach (float x in new[] { 15f, 26, 37 }) { Palm(V(cx + e * x, 0, r.yMin + 5), 14 + (int)x % 4); Spot(V(cx + e * x, 0, r.yMin + 5), 0.4f); } GlobeLamp(k, V(cx + e * 10, 0, r.yMin + 5), 4.2f); var p = V(cx + e * 8, 0, r.yMin + 7); k.Cyl(Pt("#C9CDD0", 0.6f), p, 0.09f, 10, 8); Spot(p, 0.15f); FairFlag(k, p + Vector3.up * 7.8f, 2, e > 0 ? "#22408A" : "#F4F1E8", e > 0 ? "#F4F1E8" : "#B8321E"); FlowerRound(k, fronts, V(cx + e * 20, 0, z0 - 4), 1.5f, 5 + e); } foreach (var (x, z, y) in new[] { (cx - 2f, r.yMin + 6, 20f), (cx + 3, r.yMin + 8, 200), (f0.x - 5.6f, f0.z - 5, 45), (f0.x + 6, f0.z + 4.6f, 230), (f0.x + 2, f0.z - 12, 0) }) SeatAt(V(x, 0.05f, z), y, Rest.Stand);
            LitAfterDark(HillHouses.After(lit), root, "City Hall after dark"); var done = Done(k, lit, fronts, "Pasadena City Hall"); while (done.MoveNext()) yield return null;
        }
    }
}
