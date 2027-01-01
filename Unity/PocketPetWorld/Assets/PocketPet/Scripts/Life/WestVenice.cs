using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Venice, down the coast from the pier: Ocean Avenue crosses the highway on a bridge and runs down Ocean Park's hill as
    /// Neilson Way. At the bottom everything lies flat at the sea's height: Ocean Front Walk with its shops and sellers, Muscle
    /// Beach and the skate park on the sand, Windward Avenue under the VENICE sign, Abbot Kinney Boulevard, and the canals.
    public static partial class West
    {
        /// The canals, their edges on the land's own grid so its holes fit: three along the coast, one joining them.
        public static readonly Rect[] Canals = { Rect.MinMaxRect(920, 108, 1056, 118), Rect.MinMaxRect(920, 158, 1056, 168), Rect.MinMaxRect(920, 208, 1056, 218), Rect.MinMaxRect(912, 108, 920, 218) };
        public static readonly float[] CanalZ = { 113, 163, 213 }, CanalWalks = { 950, 1026 }; public const float DellX = 990, GrandX = 916, GrandZ = 140.5f, BridgeFrom = 162, BridgeTo = 247;
        public static bool InCanal(float x, float z) { foreach (var r in Canals) if (x > r.xMin && x < r.xMax && z > r.yMin && z < r.yMax) return true; return false; }
        /// Where Venice's cross streets run.
        public static readonly (string name, float x, float half)[] VeniceStreets = { ("Rose Ave", 520, 6), ("Brooks Ave", 610, 6), ("Westminster Ave", 700, 6), ("Windward Ave", 790, 6), ("Venice Blvd", 900, 7) };
        public const float VeniceBack = 170;

        static float DellY(float z) { float y = 0; foreach (float m in CanalZ) y = Mathf.Max(y, 1.25f * Smooth(8.5f, 2, Mathf.Abs(z - m))); return y; }
        /// The humped bridges over the canals: Dell Avenue's three and the footbridges.
        static bool VeniceHump(float x, float z, out float y)
        {
            y = 0; if (z < 98 || z > 224) return false;
            if (Mathf.Abs(x - DellX) <= 4.7f) { y = DellY(z); return y > 0; }
            foreach (float b in CanalWalks) if (Mathf.Abs(x - b) <= 1.3f) { foreach (float m in CanalZ) y = Mathf.Max(y, FootY(z - m, 7.1f)); return y > 0; }
            if (Mathf.Abs(z - GrandZ) <= 1.3f) { y = FootY(x - GrandX, 6.4f); return y > 0; }
            return false;
        }
        public static float FootY(float off, float half) => 1.5f * Smooth(half, 1.4f, Mathf.Abs(off));

        static void PlanVeniceRoads()
        {
            Neilson = Lay("Neilson Way", 8, 4, 4, true, new Vector3(480, 0, 64), new Vector3(455, 0.6f, 64), new Vector3(275, 16.8f, 64), new Vector3(248, TownY, 64), new Vector3(100, TownY, 64)); Neilson.Next = Ocean; Ocean.Prev = Neilson;
            Pacific = Lay("Pacific Ave", 8, 4, 4, true, new Vector3(1060, 0, 64), new Vector3(480, 0, 64)); Pacific.Next = Neilson; Neilson.Prev = Pacific;
            Speedway = Lay("Speedway", 3.4f, 0.9f, 1, false, new Vector3(1060, 0, 21.5f), new Vector3(487, 0, 21.5f)); Abbot = Lay("Abbot Kinney Blvd", 7, 4, 2, true, new Vector3(900, 0, 144), new Vector3(480, 0, 144));
            foreach (var (name, x, half) in VeniceStreets) Lay(name, half, 3, 2, false, new Vector3(x, 0, 21.5f), new Vector3(x, 0, VeniceBack)).Flat = true;
            Dell = new Road { Name = "Dell Ave", Half = 3.5f, Walk = 1, Lanes = 1 }; for (float z = 64; z < 239; z += 2) Dell.P.Add(new Vector3(DellX, DellY(z), z)); Dell.P.Add(new Vector3(DellX, 0, 240)); Close(Dell);
            foreach (var r in new[] { Pacific, Speedway, Abbot, Dell }) r.Flat = true;
        }

        delegate void EdgeAdd(Rim kind, string sign, params Vector2[] p);
        static void PlanVeniceEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float B = VeniceBack + 1, End = SouthEnd;
            // Down Ocean Park's hill between two fences, then the first garden wall of Venice.
            add(Rim.Fence, null, V(246, 50.4f), V(478, 50.4f)); add(Rim.Fence, null, V(246, 77.6f), V(478, 77.6f)); add(Rim.Wall, null, V(478, 15.5f), V(478, 50.4f)); add(Rim.Wall, null, V(478, 77.6f), V(478, 131)); add(Rim.Works, "ROAD WORK", V(478, 131), V(478, 157)); add(Rim.Wall, null, V(478, 157), V(478, B));
            float x = 478; foreach (var (_, sx, half) in VeniceStreets) { add(Rim.Wall, null, V(x, B), V(sx - half - 4, B)); add(Rim.Works, "ROAD WORK", V(sx - half - 4, B), V(sx + half + 4, B)); x = sx + half + 4; }
            add(Rim.Wall, null, V(911, B), V(911, 241), V(984, 241)); add(Rim.Works, "DELL AVE CLOSED", V(984, 241), V(996, 241)); add(Rim.Wall, null, V(996, 241), V(End, 241), V(End, 78));
            add(Rim.Works, "PACIFIC AVE CLOSED", V(End, 78), V(End, 50)); add(Rim.Wall, null, V(End, 50), V(End, 27)); add(Rim.Works, "SPEEDWAY CLOSED", V(End, 27), V(End, 16)); add(Rim.Wall, null, V(End, 16), V(End, 0)); add(Rim.Works, "OCEAN FRONT WALK", V(End, 0), V(End, -14)); add(Rim.Rocks, null, V(End, -14.5f), V(End, -152));
        }

        static void PlanVenice(Abroad.Land l)
        {
            // The bridge over the highway. WestNeilsonBridgeSteps draws it and its rails.
            l.Decks.Add(Deck("Neilson Way bridge", 12.4f, 0, new[] { new Vector3(BridgeFrom, TownY, 64), new Vector3(BridgeTo, TownY, 64) }));
            l.Solid(W(Rect.MinMaxRect(164, 51.4f, 246.4f, 51.8f)), 16, 24); l.Solid(W(Rect.MinMaxRect(176, 76.2f, 246.4f, 76.6f)), 16, 24);
            // What closes the gap between the rails' ends and the walls either side.
            l.Solid(W(Rect.MinMaxRect(163.6f, 50.2f, 164.2f, 51.8f)), 16, 24); foreach (var (z0, z1) in new[] { (50.2f, 51.8f), (76.2f, 77.8f) }) l.Solid(W(Rect.MinMaxRect(246, z0, 246.6f, z1)), 14, 24); l.Solid(W(Rect.MinMaxRect(175.6f, 76.2f, 176.2f, 78.6f)), 16, 24);
            foreach (var r in Canals) l.Water.Add(W(r));
            foreach (float m in CanalZ) { l.Dry.Add(W(Rect.MinMaxRect(DellX - 4.5f, m - 6, DellX + 4.5f, m + 6))); foreach (float b in CanalWalks) l.Dry.Add(W(Rect.MinMaxRect(b - 1.2f, m - 6, b + 1.2f, m + 6))); }
            l.Dry.Add(W(Rect.MinMaxRect(GrandX - 5, GrandZ - 1.2f, GrandX + 5, GrandZ + 1.2f)));
        }
    }

    public partial class Town
    {
        static readonly (float x0, float x1)[] VeniceX = { (481, 510.5f), (529.5f, 600.5f), (619.5f, 690.5f), (709.5f, 780.5f), (799.5f, 889.5f), (911, 1060) };
        static readonly (float z0, float z1)[] VeniceZ = { (-1, 14), (26, 51), (77, 133), (155, 170) };

        /// The shop buildings of one row of one block (row: 0 the boardwalk, 1 this side of Pacific Avenue, 2 behind it to Abbot Kinney, 3 the far side of that).
        /// Blocks of beach shops and of cottages aren't in here: WalkRow and Cottages say which.
        static List<(Rect foot, int look, int floors, int streets, int joined, int seed)> VeniceBlock(int b, int row)
        {
            var l = new List<(Rect, int, int, int, int, int)>(); var (x0, x1) = VeniceX[b]; int k = 500 + b * 13 + row * 29;
            void Row(float a, float c, float z, float deep, int street, float unit, int most, int s)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((c - a) / unit)); float u = (c - a) / n;
                for (int j = 0; j < n; j++) l.Add((new Rect(a + j * u, z, u, deep), new[] { 9, 10, 8, 11, 9, 1 }[(s + j * 5) % 6], 1 + (s + j * 7) % most, street | (j == 0 ? 4 : 0) | (j == n - 1 ? 8 : 0), (j == 0 ? 0 : 4) | (j == n - 1 ? 0 : 8), s + j * 3));
            }
            if (row == 0 && !WalkRow(b)) Row(x0, x1, 0, 13, 1, 17.6f, 3, k);
            if (row == 1 && !Cottages(b)) Row(x0, x1, 36.3f, 14, 2, 17.6f, 3, k);
            if (row == 2) { if (b == 5) { Row(x0 + 1, 984, 77.8f, 10, 1, 18, 2, k); Row(996, x1, 77.8f, 10, 1, 16, 2, k + 9); } else { if (b != 1) Row(x0, x1, 77.8f, 14, 1, 14.4f, 3, k); else { Row(x0, 554, 77.8f, 14, 1, 24.5f, 3, k); Row(576, x1, 77.8f, 14, 1, 24.5f, 3, k + 4); } Row(x0, x1, 118.3f, 14, 2, 14.4f, 2, k + 17); } }
            if (row == 3 && b < 5) Row(x0, b == 4 ? x1 - 30 : x1, 155.8f, 13.6f, 1, 14.4f, 2, k);      // the gas station has the corner of Venice Boulevard
            return l;
        }
        static bool WalkRow(int b) => b % 2 == 0; static bool Cottages(int b) => b == 0 || b == 2 || b == 5;

        static string VeniceName(int b, int row) => "venice" + b + "-" + row;

        void PlanWestVenice()
        {
            Parcel P(string name, float x0, float z0, float x1, float z1, float up, float y, System.Func<Town, IEnumerator> make) { var p = Put(name, x0, z0, x1, z1, up, y, make); if (y < 3) p.Hi = 1e5f; return p; }
            void Twin(Parcel p, string far) => p.Shown = (q, up) => { FarStands(far, up); };
            P("Neilson bridge", West.BridgeFrom, 50, West.BridgeTo, 78, 620, West.TownY, t => t.WestNeilsonBridgeSteps()); P("Ocean Park corner", 112, 36, 176, 93, 300, West.TownY, t => t.WestOceanParkSteps());
            for (int b = 0; b < VeniceX.Length; b++) for (int row = 0; row < 4; row++) { if (b == 5 && row == 3) continue; int n = b, w = row; var (x0, x1) = VeniceX[b]; var (z0, z1) = VeniceZ[row]; Twin(P("Venice " + b + " row " + row, x0, z0, x1, b == 5 && row == 2 ? 88 : z1, 260, 0, t => t.VeniceBlockSteps(n, w)), VeniceName(b, row)); }
            for (int i = 0; i < 9; i++) { float x0 = 240 + i * 92; int n = i; P("Ocean Front Walk " + i, x0, -15, Mathf.Min(x0 + 92, 1061), 15, 300, 0, t => t.VeniceWalkSteps(n, x0, Mathf.Min(x0 + 92, 1061))); }
            P("Muscle Beach", 696, -45, 742, -16, 320, 0, t => t.VeniceMuscleSteps()); P("Venice courts", 624, -45, 684, -16, 300, 0, t => t.VeniceCourtSteps()); P("Venice skate park", 770, -97, 830, -66, 320, 0, t => t.VeniceSkateSteps()); P("Windward", 779, -40, 801, 92, 340, 0, t => t.VeniceWindwardSteps()); P("The binoculars", 554, 77, 576, 92, 340, 0, t => t.VeniceGlassesSteps());
            for (int i = 0; i < 4; i++) for (int half = 0; half < 2; half++) { int n = i, h = half; var r = CanalStrip(i, half); Twin(P("Canal homes " + i + " " + half, r.xMin, r.yMin, r.xMax, r.yMax, 240, 0, t => t.VeniceCanalHomes(n, h)), "canal" + i + "-" + half); }
            P("The canals", 911, 104, 1060, 222, 420, 0, t => t.VeniceCanalSteps());
        }

        /// The homes between two canals, either side of Dell Avenue.
        static Rect CanalStrip(int i, int half) { float x0 = half == 0 ? i == 0 ? 912.5f : 922.6f : 996, x1 = half == 0 ? 984 : 1056; return i == 0 ? Rect.MinMaxRect(x0, 88.5f, x1, 105.6f) : i == 3 ? Rect.MinMaxRect(x0, 220.4f, x1, 238) : Rect.MinMaxRect(x0, 120.4f + (i - 1) * 50, x1, 155.6f + (i - 1) * 50); }

        // ---------- From far off ----------

        IEnumerator VeniceFar(Transform holder)
        {
            WestStage = "far Venice"; string[] wall = { "#A9D3D2", "#F3D98B", "#F2B8A8", "#F4F2EB", "#B7C9E6", "#D9C08E" }, tile = { "#6B5F52", "#8A4F3A", "#5E6468" };
            void Hut(Kit one, FarTown town, float x, float z, int s) { FarGrow(town, new Rect(x - 5, z - 6, 10, 12)); foreach (var k in new[] { one, town.Kit }) Hutch(k, x, z, s); } void Hutch(Kit k, float x, float z, int s) { k.Block(Pt(wall[s % 6], 0.2f), V(x, 0, z), V(9, 4.4f + s % 3, 11), 0, 0.5f, false); k.Block(Pt(tile[s % 3], 0.15f), V(x, 4.4f + s % 3, z), V(9.8f, 0.7f, 11.8f)); k.Box(FarPane, V(x, 1.9f, z), V(6, 1.3f, 11.06f)); }
            for (int b = 0; b < VeniceX.Length; b++)
                for (int row = 0; row < 4; row++)
                {
                    if (b == 5 && row == 3) continue; var k = new Kit { Chart = true }; var (x0, x1) = VeniceX[b]; var town = FarTownFor("venice" + b / 3, VeniceName(b, row));
                    foreach (var (foot, look, floors, _, joined, seed) in VeniceBlock(b, row)) { FarHouse(k, foot, look, floors, joined, seed); FarHouse(town, foot, look, floors, joined, seed, 0); }
                    if (row == 0 && WalkRow(b)) for (float x = x0; x + 10.4f <= x1 + 0.2f; x += 10.75f) { int s = (int)(x / 10.75f); foreach (var q in new[] { k, town.Kit }) { q.Block(Pt(wall[s % 6], 0.2f), V(x + 5.2f, 0, 5.5f), V(10.4f, 5.6f + s % 2, 11)); q.Box(FarPane, V(x + 5.2f, 1.9f, 5.5f), V(8.6f, 2.4f, 11.06f)); } FarGrow(town, new Rect(x, 0, 11, 11)); }
                    if (row == 1 && Cottages(b)) for (float x = x0 + 7.3f; x < x1 - 4; x += 14.7f) Hut(k, town, x, 39.5f, (int)x);
                    var steps = k.BuildSteps(holder, "Far Venice", true, true); while (steps.MoveNext()) yield return null; westFar[VeniceName(b, row)] = k.Built;
                }
            for (int i = 0; i < 4; i++) for (int half = 0; half < 2; half++)
                {
                    var k = new Kit { Chart = true }; var town = FarTownFor("venice1", "canal" + i + "-" + half); var r = CanalStrip(i, half); for (float x = r.xMin + 7.3f; x < r.xMax - 4; x += 15) { if (i < 3) Hut(k, town, x, r.yMax - 10.8f, (int)x + i); if (i > 0) Hut(k, town, x, r.yMin + 10.8f, (int)x + i + 2); }
                    var steps = k.BuildSteps(holder, "Far canal homes", true, true); while (steps.MoveNext()) yield return null; westFar["canal" + i + "-" + half] = k.Built;
                }
            // Venice goes on inland and down to the marina, its masts over the roofs.
            var rng = new System.Random(41);
            {
                var k = new Kit { Chart = true };
                for (float x = 484; x < 1300; x += 27) for (float z = x > 1068 ? 26 : x > 900 ? 252 : 182; z < 420; z += 31) { if (rng.Next(3) == 0) FarHouse(k, new Rect(x, z, 21, 17 + rng.Next(6)), WestLow[rng.Next(6)], 1 + rng.Next(4), 0, rng.Next(400)); else { Hutch(k, x + 5, z + 7, rng.Next(99)); Hutch(k, x + 17, z + 9, rng.Next(99)); } }
                for (int i = 0; i < 40; i++) { float x = 1090 + rng.Next(200), z = -10 + rng.Next(34); k.Tube(Pt("#E8ECEE", 0.5f), V(x, 0, z), V(x, 11 + rng.Next(8), z), 0.09f, 5); k.Block(Pt("#F4F4F0", 0.5f), V(x, 0, z), V(2.6f, 1.3f, 8)); }
                var steps = k.BuildSteps(holder, "Venice behind", false, true); while (steps.MoveNext()) yield return null;
            }
        }

        // ---------- The way down ----------

        IEnumerator WestNeilsonBridgeSteps()
        {
            var k = new Kit { Chart = true }; var conc = Sf("concrete", "#C9C3B6"); var steel = Pt("#2F6C86", 0.5f); float a = West.BridgeFrom + 1, b = West.BridgeTo - 1, mid = (a + b) / 2;
            k.Box(conc, V(mid, -0.62f, 64), V(b - a, 1.1f, 24.9f), 0, 0.5f, false, true); for (int i = 0; i < 6; i++) k.Box(conc, V(mid, -1.7f, 53.5f + i * 4.2f), V(b - a, 1.3f, 0.7f), 0, 0.5f, true, true);
            // The piers stand either side of the highway, turned with it.
            foreach (float r in new[] { -17.5f, 17.5f }) foreach (float z in new[] { 55f, 64, 73 }) { float x = West.ArcX + Mathf.Sqrt((West.ArcR + r) * (West.ArcR + r) - (z - West.ArcR) * (z - West.ArcR)), g = West.Ground(x, z) - West.TownY; k.Cyl(conc, V(x, g - 0.5f, z), 0.85f, -g - 1.6f, 16); k.Block(conc, V(x, -2.7f, z), V(2.4f, 0.8f, 8.4f)); }
            foreach (var (z, x0) in new[] { (51.6f, 164f), (76.4f, 176f) })
            {
                k.Block(conc, V((x0 + 246.4f) / 2, -0.1f, z), V(246.4f - x0, 0.75f, 0.36f)); foreach (float y in new[] { 0.95f, 1.25f, 1.55f }) k.Tube(steel, V(x0, y, z), V(246.4f, y, z), 0.04f, 7); for (float x = x0; x < 246.5f; x += 2.6f) k.Tube(steel, V(x, 0.6f, z), V(x, 1.58f, z), 0.045f, 7);
                float o = z < 64 ? z - 0.7f : z + 0.8f; k.Block(conc, V(246.3f, -1, o), V(0.7f, 2.9f, 1.9f)); k.Block(conc, V(x0 - 0.1f, -1, o + (z < 64 ? 0 : 0.35f)), V(0.7f, 2.9f, z < 64 ? 1.9f : 2.6f));
            }
            for (float x = 172; x < 246; x += 24) { RoadLamp(k, V(x, 0.1f, 52.3f), Vector3.forward, 7.6f); RoadLamp(k, V(x + 12, 0.1f, 75.7f), Vector3.back, 7.6f); }
            var steps = k.BuildSteps(root, "Neilson bridge", true, true); while (steps.MoveNext()) yield return null;
        }

        /// The last corner of Santa Monica before the bridge.
        IEnumerator WestOceanParkSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(112, 36, 176, 93)); fronts.Pick = WestPick;
            CityBuilding(k, fronts, new Rect(112, 36, 28, 14), 9, 3, 2 | 4 | 8, 0, 611); yield return null; for (int j = 0; j < 4; j++) { CityBuilding(k, fronts, new Rect(112 + j * 16, 78.5f, 16, 14), new[] { 8, 11, 9, 10 }[j], new[] { 4, 2, 3, 2 }[j], 1 | (j == 0 ? 4 : 0) | (j == 3 ? 8 : 0), (j == 0 ? 0 : 4) | (j == 3 ? 0 : 8), 620 + j * 7); yield return null; }
            // The four stand wall to wall: one solid through all of them, so no hair's breadth is left between two.
            Solids.Add(Rect.MinMaxRect(113, 80, 175, 91.5f));
            for (float x = 114; x < 160; x += 15) { if (x < 140) Palm(V(x, 0, 53.2f), 10); Palm(V(x, 0, 74.8f), 11); CityLamp(k, V(x + 7, 0, 74.8f), 4.6f, true, (int)(x / 15)); }
            var close = CloseFrontsSteps(fronts, k, lit, "Ocean Park"); while (close.MoveNext()) yield return null;
        }

        // ---------- The blocks ----------

        IEnumerator VeniceBlockSteps(int b, int row)
        {
            var (x0, x1) = VeniceX[b]; var (z0, z1) = VeniceZ[row]; if (b == 5 && row == 2) z1 = 88; var kit = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, z0, x1, z1)); fronts.Pick = b % 2 == 0 ? WestPromenade : WestPick;
            foreach (var (foot, look, floors, streets, joined, seed) in VeniceBlock(b, row)) { CityBuilding(kit, fronts, foot, look, floors, streets, joined, seed); ShadeFoot(kit, foot); yield return null; }
            if (row > 0) ShopsPutOut(fronts);
            if (row == 0 && WalkRow(b))
            {
                int n = Mathf.FloorToInt((x1 - x0 + 0.35f) / 10.75f);
                for (int j = 0; j < n; j++) { WalkShop(kit, fronts, lit, new Rect(x0 + j * 10.75f, 0, 10.4f, 11), j == 0 ? 0 : j == n - 1 ? 7 : 1 + (j - 1 + b) % 6, false); yield return null; }
            }
            if (row == 1 && Cottages(b)) { CottageRow(kit, fronts, Rect.MinMaxRect(x0, 27, x1, 50.6f), true, b + 3); yield return null; kit.Ground(Sf("gravel", "#B8AD98"), Rect.MinMaxRect(x0, 26, x1, 33), 0.03f); fronts.Details.Add(d => BackLane(PenAt(d, V((x0 + x1) / 2, 0, 29.5f)), x1 - x0, 7, b)); }
            if (row == 1 && !Cottages(b)) { CoastLot(kit, lit, fronts, Rect.MinMaxRect(x0 + 1, 26.4f, x1 - 1, 35.2f)); yield return null; }
            if (row == 2 && b < 5) { CoastLot(kit, lit, fronts, Rect.MinMaxRect(x0 + 2, 96, x1 - 2, 114.5f)); yield return null; }
            // Murals on the ends of the old brick buildings, trees, lamps and benches along the streets.
            if (row == 2 && b < 5) { Mural(kit, new Side(Rect.MinMaxRect(x0 - 0.03f, 77.8f, x1 + 0.03f, 91.8f), b % 2 == 0 ? 3 : 2), 4.2f, b % 2); yield return null; }
            float street = row == 1 ? 52.7f : row == 2 ? 75.3f : row == 3 ? 153.9f : -99; if (street > 0) for (float x = x0 + 5; x < x1 - 2; x += 15) { if (b == 5 && Mathf.Abs(x - West.DellX) < 7) continue; if (!West.AtGas(x, street)) Palm(V(x, 0, street), 12 + (int)x % 4); if (!West.AtGas(x + 7.5f, street)) CityLamp(kit, V(x + 7.5f, 0, street), 4.6f, true, (int)(x / 15)); }
            if (row == 2 && b < 5) for (float x = x0 + 9; x < x1 - 2; x += 15) StreetTree(V(x, 0, 134.2f), (int)x);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); if (street > 0) for (float x = x0 + 9; x < x1 - 4; x += 22) { if (b == 5 && Mathf.Abs(x - West.DellX) < 8) continue; if (West.AtGas(x + 2, street, 4)) continue; int f = row == 1 ? -1 : 1; Bench(p, x, street + f * 0.6f, f > 0 ? 0 : 180); Bin(d, V(x + 2, 0, street + f * 0.6f)); Bike(d, V(x + 5, 0.13f, street + f * 0.3f), 90, (int)x % 2 == 0 ? "#E0762B" : "#4FB3BF"); } });
            yield return null; var close = CloseFrontsSteps(fronts, kit, lit, "Venice block"); while (close.MoveNext()) yield return null; LitAfterDark(lit, root, "Beach lights");
        }

        // ---------- Ocean Front Walk ----------

        IEnumerator VeniceWalkSteps(int i, float x0, float x1)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, -15, x1, 0)); fronts.Pick = WestPick; bool town = x0 > 470; var pave = Sf("concrete", "#D2C9B8"); var band = Sf("slabs", "#A8794C"); var curb = Sf("concrete", "#E2DACA");
            k.Ground(pave, Rect.MinMaxRect(x0, -13.6f, x1, town || x1 < 480 ? 0.4f : 0.4f), 0.03f); k.Block(curb, V((x0 + x1) / 2, -0.3f, -13.8f), V(x1 - x0, 0.42f, 0.4f)); for (float x = x0 + 4; x < x1; x += 8) k.Ground(band, Rect.MinMaxRect(x - 0.25f, -13.6f, x + 0.25f, 0.4f), 0.036f);
            for (float x = x0 + 6; x < x1; x += 17) { Palm(V(x, 0, -14.8f), 12 + (int)x % 5); GlobeLamp(k, V(x + 8, 0, -12.9f), 4.4f); }
            yield return null;
            string[] sells = { "HENNA & BEADS", "SUNGLASSES", "BOARDWALK ART", "TIE DYE", "INCENSE", "CHURROS", "VINTAGE TEES", "SKATE DECKS" }, cloth = { "#5B5FC7", "#E3A13C", "#C8452F", "#C2567E", "#4C8B3B", "#D9472F", "#2F7F86", "#1D2026" };
            if (town) for (int j = 0; j < 3; j++) { float x = x0 + 16 + j * 29; if (Mathf.Abs(x - 790) < 6 || x > x1 - 3) continue; int s = (i * 3 + j) % 8; WestStand(k, fronts, V(x, 0, -11.2f), cloth[s], sells[s], i + j); }
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero);
                for (float x = x0 + 10; x < x1 - 2; x += 17) { Bench(p, x, -13, 180); Bin(d, V(x + 1.8f, 0.03f, -12.8f)); }
                if (town) for (float x = x0 + 24; x < x1 - 4; x += 29) { BayTable(d, V(x, 0.03f, -2.6f), x * 7, "#C8452F", "#F1EFE8"); BayTable(d, V(x + 3.2f, 0.03f, -2.4f), x * 3, "#2F7F86", "#F1EFE8"); }
                // Artists' canvases leaning on their boxes, the way they line the sea side.
                if (town) for (int j = 0; j < 3; j++) { float x = x0 + 24 + j * 29; for (int c = 0; c < 4; c++) { var at = V(x + c * 1.25f, 0.55f, -11.6f); d.Box(Sf("timber", "#8E6A46"), at, V(1.06f, 1.06f, 0.05f), Quaternion.Euler(-14, 180, 0), Vector2.one * 0.5f); string[] art = { "#F0B03C", "#2F9FB8", "#E8604C", "#5B5FC7", "#4C8B3B" }; for (int q = 0; q < 4; q++) d.Box(Pt(art[(c + q + j + i) % 5], 0.3f), at + Quaternion.Euler(-14, 180, 0) * V(0, -0.36f + q * 0.24f, -0.035f), V(0.92f, 0.22f, 0.01f), Quaternion.Euler(-14, 180, 0), Vector2.one * 0.5f); } d.Block(Sf("weave", "#5B5FC7"), V(x + 1.8f, 0.03f, -10.6f), V(4.4f, 0.03f, 1.2f)); }
            });
            var close = CloseFrontsSteps(fronts, k, lit, "Ocean Front Walk"); while (close.MoveNext()) yield return null;
        }

        /// The open-air gym on the sand: a blue rail round it, benches and racks, and the stage with its barbell.
        IEnumerator VeniceMuscleSteps()
        {
            const float X0 = 699, X1 = 739, Z0 = -43, Z1 = -18; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(X0, Z0, X1, Z1)); var blue = Pt("#2A62A8", 0.5f); var steel = Pt("#B9BDC2", 0.65f); var black = Pt("#1D2024", 0.45f); var pad = Sf("leather", "#23262B"); var conc = Sf("concrete", "#C6BFB1"); var red = Pt("#C23B2C", 0.45f);
            k.Ground(conc, Rect.MinMaxRect(X0, Z0, X1, Z1), 0.04f); k.Ground(Pt("#30343A", 0.15f), Rect.MinMaxRect(X0 + 1.2f, Z0 + 1.2f, X1 - 1.2f, Z1 - 6.5f), 0.05f);
            // The rail, open in the middle of the side to the walk.
            void Rail(Vector3 a, Vector3 b) { float len = (b - a).magnitude; int n = Mathf.RoundToInt(len / 2.4f); foreach (float y in new[] { 0.35f, 0.75f, 1.15f }) k.Tube(blue, a + Vector3.up * y, b + Vector3.up * y, 0.045f, 7, false); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); k.Tube(blue, p, p + Vector3.up * 1.2f, 0.06f, 8); } Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.1f, Mathf.Min(a.z, b.z) - 0.1f, Mathf.Max(a.x, b.x) + 0.1f, Mathf.Max(a.z, b.z) + 0.1f)); }
            Rail(V(X0, 0, Z0), V(X1, 0, Z0)); Rail(V(X0, 0, Z0), V(X0, 0, Z1)); Rail(V(X1, 0, Z0), V(X1, 0, Z1)); Rail(V(X0, 0, Z1), V(716, 0, Z1)); Rail(V(722, 0, Z1), V(X1, 0, Z1)); yield return null;
            void Plates(Vector3 a, Vector3 b, float r) { k.Tube(steel, a, b, 0.02f, 8); var d = (b - a).normalized; foreach (var (p, s) in new[] { (a, 1f), (b, -1f) }) for (int i = 0; i < 3; i++) k.Tube(i == 1 ? red : black, p + d * s * (0.08f + i * 0.075f), p + d * s * (0.14f + i * 0.075f), r - i * 0.035f, 18); }
            for (int i = 0; i < 6; i++)
            {
                // A bench under its bar.
                float x = X0 + 5 + i * 6, z = -38; k.Box(pad, V(x, 0.46f, z), V(0.32f, 0.1f, 1.3f), 0, 0.5f, true, true); foreach (float e in new[] { -0.5f, 0.5f }) k.Box(steel, V(x, 0.21f, z + e), V(0.4f, 0.42f, 0.07f)); foreach (int e in new[] { -1, 1 }) k.Tube(steel, V(x + e * 0.56f, 0.04f, z + 0.62f), V(x + e * 0.56f, 1.16f, z + 0.62f), 0.035f, 8); Plates(V(x - 1.05f, 1.14f, z + 0.56f), V(x + 1.05f, 1.14f, z + 0.56f), 0.225f); Solids.Add(new Rect(x - 0.6f, z - 0.7f, 1.2f, 1.45f));
                // A rack to squat in, or bars to pull up on.
                z = -31; if (i % 2 == 0) { foreach (int e in new[] { -1, 1 }) foreach (float q in new[] { -0.6f, 0.6f }) k.Tube(blue, V(x + e * 0.62f, 0, z + q), V(x + e * 0.62f, 2.4f, z + q), 0.045f, 8); foreach (float q in new[] { -0.6f, 0.6f }) k.Tube(blue, V(x - 0.62f, 2.38f, z + q), V(x + 0.62f, 2.38f, z + q), 0.045f, 8); foreach (int e in new[] { -1, 1 }) k.Tube(blue, V(x + e * 0.62f, 2.38f, z - 0.6f), V(x + e * 0.62f, 2.38f, z + 0.6f), 0.045f, 8); Plates(V(x - 1.05f, 1.45f, z - 0.55f), V(x + 1.05f, 1.45f, z - 0.55f), 0.225f); }
                else { foreach (int e in new[] { -1, 1 }) k.Tube(blue, V(x + e * 1.3f, 0, z), V(x + e * 1.3f, 2.5f, z), 0.05f, 8); k.Tube(steel, V(x - 1.3f, 2.46f, z), V(x + 1.3f, 2.46f, z), 0.025f, 8); }
            }
            yield return null;
            // The stage facing the walk, its back wall with the name, the great barbell on top.
            k.Block(conc, V(706.5f, 0, -21.6f), V(11, 0.7f, 5)); k.Block(blue, V(706.5f, 0.7f, -23.8f), V(11, 3.1f, 0.35f)); Solids.Add(new Rect(701, -24.1f, 11, 5)); Sign(V(706.5f, 2.35f, -23.58f), 0, "MUSCLE BEACH", "#F4C23A", 9.4f, 1.5f, root); Sign(V(706.5f, 2.35f, -24.02f), 180, "MUSCLE BEACH", "#F4C23A", 9.4f, 1.5f, root);
            k.Tube(steel, V(700.9f, 4.7f, -23.8f), V(712.1f, 4.7f, -23.8f), 0.12f, 12); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Tube(i == 1 ? red : black, V(706.5f + e * (4.2f + i * 0.42f), 4.7f, -23.8f), V(706.5f + e * (4.55f + i * 0.42f), 4.7f, -23.8f), 1.05f - i * 0.2f, 26); foreach (float x in new[] { 704f, 709 }) k.Tube(blue, V(x, 3.7f, -23.8f), V(x, 4.6f, -23.8f), 0.09f, 8);
            // Bleachers for whoever's watching.
            for (int i = 0; i < 4; i++) { k.Box(Sf("timber", "#B98A58"), V(731.5f, 0.35f + i * 0.35f, -21 - i * 0.75f), V(12, 0.07f, 0.42f), 0, 0.5f, true, true); foreach (float x in new[] { 726f, 731.5f, 737 }) k.Box(steel, V(x, (0.35f + i * 0.35f) / 2, -21 - i * 0.75f), V(0.07f, 0.35f + i * 0.35f, 0.3f)); } Solids.Add(new Rect(725.5f, -23.6f, 12, 2.9f));
            fronts.Details.Add(d => { for (int t = 0; t < 2; t++) for (int i = 0; i < 9; i++) { var c = V(X1 - 1.9f, 0.34f + t * 0.42f, -40.5f + i * 0.62f); float r = 0.07f + i * 0.008f; d.Tube(steel, c - V(0.12f, 0, 0), c + V(0.12f, 0, 0), 0.017f, 6); foreach (int e in new[] { -1, 1 }) d.Tube(black, c + V(e * 0.1f, 0, 0), c + V(e * 0.22f, 0, 0), r, 10); } foreach (float y in new[] { 0.24f, 0.66f }) d.Box(blue, V(X1 - 1.9f, y, -38), V(0.5f, 0.05f, 6), 0, 0.5f, true, true); foreach (float z in new[] { -41f, -35 }) d.Box(blue, V(X1 - 1.9f, 0.42f, z), V(0.5f, 0.84f, 0.06f)); });
            var close = CloseFrontsSteps(fronts, k, lit, "Muscle Beach"); while (close.MoveNext()) yield return null;
        }

        IEnumerator VeniceCourtSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(624, -45, 684, -16)); HoopCourt(k, fronts, V(640, 0, -30)); yield return null; HoopCourt(k, fronts, V(667, 0, -30)); foreach (float x in new[] { 627f, 653.5f, 680 }) RoadLamp(k, V(x, 0, -20.5f), Vector3.back, 7.6f);
            var close = CloseFrontsSteps(fronts, k, lit, "Venice courts"); while (close.MoveNext()) yield return null;
        }

        IEnumerator VeniceSkateSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var r = Rect.MinMaxRect(773, -95.5f, 827, -68); var fronts = OpenFronts(r); SkatePark(k, fronts, r, "VENICE SKATE PARK"); for (int i = 0; i < 2; i++) Mural(k, new Side(Rect.MinMaxRect(786.1f + i * 14, -72, 799.9f + i * 14, -68.8f), 1), 2.75f, i); yield return null; k.Ground(Sf("concrete", "#CFC7B6"), Rect.MinMaxRect(798, -68, 802, -53), 0.045f);
            var close = CloseFrontsSteps(fronts, k, lit, "Venice skate park"); while (close.MoveNext()) yield return null;
        }

        // ---------- Windward Avenue ----------

        /// The arcades of Windward Avenue, the name hung across it, and the steel V at its end by the sand.
        IEnumerator VeniceWindwardSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var stone = Sf("stucco", "#E3CFA8"); var trim = Sf("stucco", "#C26B4B"); var iron = Pt("#25292C", 0.5f); const float X = 790;
            foreach (int e in new[] { -1, 1 }) foreach (var (a, b) in new[] { (36.6f, 50.2f), (77.9f, 91.6f) })
                {
                    float x = X + e * 8.6f, wall = X + e * 9.5f; int n = 4; float u = (b - a) / n;
                    for (int i = 0; i <= n; i++) { var p = V(x, 0, a + i * u); k.Block(stone, p, V(0.6f, 0.5f, 0.6f)); k.Cyl(stone, p + Vector3.up * 0.5f, 0.2f, 2.1f, 14, false, 0.5f, 0.17f); k.Cyl(trim, p + Vector3.up * 2.5f, 0.18f, 0.32f, 14, true, 0.5f, 0.34f); k.Dome(stone, p + V(-e * 0.18f, 2.62f, 0), 0.13f, 0.16f, 8, 3); k.Block(stone, p + Vector3.up * 2.82f, V(0.62f, 0.14f, 0.62f)); }
                    // Round arches between the columns, a wall over them, the roof back to the shops.
                    for (int i = 0; i < n; i++) { float m = a + (i + 0.5f) * u, r = u / 2 - 0.3f; const int N = 10; for (int j = 0; j < N; j++) { float t0 = Mathf.PI * j / N, t1 = Mathf.PI * (j + 1) / N; Vector3 A(float t, float q) => V(x + q * 0.28f, 2.95f + Mathf.Sin(t) * r * 0.8f, m - Mathf.Cos(t) * r); Vector3 T(float t, float q) => V(x + q * 0.28f, 4.55f, m - Mathf.Cos(t) * (u / 2)); foreach (int q in new[] { -1, 1 }) { if (q > 0) k.Quad(stone, A(t0, q), T(t0, q), T(t1, q), A(t1, q), Vector2.zero, Vector2.up * 0.5f, new Vector2(0.2f, 0.5f), Vector2.right * 0.2f); else k.Quad(stone, A(t1, q), T(t1, q), T(t0, q), A(t0, q), Vector2.zero, Vector2.up * 0.5f, new Vector2(0.2f, 0.5f), Vector2.right * 0.2f); } k.Quad(trim, A(t0, -1), A(t0, 1), A(t1, 1), A(t1, -1), Vector2.zero, Vector2.up * 0.2f, Vector2.one * 0.2f, Vector2.right * 0.2f); k.Quad(trim, A(t1, -1), A(t1, 1), A(t0, 1), A(t0, -1), Vector2.zero, Vector2.up * 0.2f, Vector2.one * 0.2f, Vector2.right * 0.2f); } }
                    k.Box(trim, V((x + wall) / 2 - e * 0.1f, 4.66f, (a + b) / 2), V(Mathf.Abs(wall - x) + 0.9f, 0.24f, b - a + 0.7f), 0, 0.5f, true, true); yield return null;
                }
            // VENICE, in lamps on a cable over the street.
            const float Z = 34; foreach (int e in new[] { -1, 1 }) { k.Cyl(iron, V(X + e * 9, 0, Z), 0.16f, 9.4f, 10, true, 0.5f, 0.12f); k.Dome(iron, V(X + e * 9, 9.4f, Z), 0.2f, 0.25f, 10, 3); }
            foreach (var (h, sag) in new[] { (9.1f, 0.5f), (6.9f, 0.3f) }) for (int i = 0; i < 12; i++) { Vector3 C(float t) => V(X - 9 + 18 * t, h - sag * 4 * t * (1 - t), Z); k.Tube(iron, C(i / 12f), C((i + 1) / 12f), 0.025f, 5, false); }
            foreach (int e in new[] { -1, 1 }) PocketPet.Jet.Letters(root, V(X, 7.65f, Z + e * 0.06f), e > 0 ? 0 : 180, "VENICE", "#FFFDF4", 11, 2.1f);     // each side shows from its own side only
            var bulb = Shapes.Glow(Shapes.Hex("#FFE9B8")); for (int i = 0; i <= 24; i++) { float t = i / 24f; foreach (var (h, sag) in new[] { (9.1f, 0.5f), (6.9f, 0.3f) }) lit.Dome(bulb, V(X - 9 + 18 * t, h - sag * 4 * t * (1 - t) - 0.05f, Z), 0.07f, 0.09f, 6, 2); }
            // The V: steel beams leaning on each other, sixty feet up.
            var rust = Pt("#8E4A32", 0.4f); foreach (int e in new[] { -1, 1 }) { foreach (int q in new[] { -1, 1 }) { k.Tube(rust, V(X + q * 0.55f, 0, -31 + e * 1.2f), V(X + e * 5.2f + q * 0.4f, 15.5f + e * 1.2f, -31), 0.42f, 4); } k.Tube(rust, V(X + e * 2.6f, 7.4f, -32.4f), V(X - e * 3.6f, 10.4f, -29.8f), 0.36f, 4); } k.Cyl(Sf("concrete", "#C6BFB1"), V(X, 0, -31), 2.6f, 0.35f, 24); Solids.Add(new Rect(X - 2, -33, 4, 4));
            k.Ground(Sf("concrete", "#D2C9B8"), Rect.MinMaxRect(X - 2.5f, -28.6f, X + 2.5f, -13.6f), 0.034f); k.Ground(Sf("concrete", "#D2C9B8"), Rect.MinMaxRect(X - 9, 0, X + 9, 17.4f), 0.03f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Palm(V(X + e * 7.6f, 0, 3 + i * 9), 13 + i);
            // The painted walls anyone may paint.
            string[] paint = { "#E8604C", "#F6B545", "#57B8AE", "#5B5FC7", "#F06CA0", "#8CC455", "#2F9FB8" }; var conc = Sf("concrete", "#BDB6A8");
            foreach (var (wx, yaw, s) in new[] { (781.5f, 12f, 1), (798.8f, -14f, 4) }) { var t = Quaternion.Euler(0, yaw, 0); var at = V(wx, 0, -22); k.Box(conc, at + V(0, 1.2f, 0), V(4.4f, 2.4f, 0.35f), t, Vector2.one * 0.5f); foreach (int f in new[] { -1, 1 }) for (int i = 0; i < 16; i++) { float px = -1.8f + i % 8 * 0.51f, py = 0.55f + i / 8 * 1.05f, r = 0.34f + (i * 7 + s) % 5 * 0.06f; k.Tube(Pt(paint[(i * 3 + s + f + 1) % 7], 0.3f), at + t * V(px, py, f * 0.176f), at + t * V(px, py, f * (0.18f + i * 0.0008f)), r, 5 + (i + s) % 9); } Solids.Add(new Rect(wx - 2.2f, -22.7f, 4.4f, 1.4f)); }
            yield return null; var steps = k.BuildSteps(root, "Windward", true, true); while (steps.MoveNext()) yield return null; LitAfterDark(lit, root, "Venice sign lamps");
        }

        /// The office you walk into under a pair of binoculars three floors tall.
        IEnumerator VeniceGlassesSteps()
        {
            var k = new Kit { Chart = true }; var black = Pt("#17191C", 0.5f); var ring = Pt("#2B2F34", 0.6f); var glass = Pt("#6FA3BD", 0.9f); var conc = Sf("concrete", "#D8D0C0"); const float X = 565, Z = 83.5f;
            k.Ground(conc, Rect.MinMaxRect(554, 77, 576, 92), 0.03f);
            foreach (int e in new[] { -1, 1 })
            {
                var c = V(X + e * 3.6f, 0, Z); k.Cyl(ring, c, 3.05f, 0.6f, 32, true); k.Cyl(black, c + Vector3.up * 0.6f, 2.95f, 5.2f, 32, false); k.Cyl(ring, c + Vector3.up * 5.8f, 3.05f, 0.4f, 32, true); k.Cyl(black, c + Vector3.up * 6.2f, 2.9f, 2.6f, 32, false, 0.5f, 1.85f); k.Cyl(black, c + Vector3.up * 8.8f, 1.85f, 2.4f, 28, false); k.Cyl(ring, c + Vector3.up * 11.2f, 2.05f, 0.9f, 28, true, 0.5f, 2.2f); k.Disc(glass, c + Vector3.up * 12.12f, 1.7f, 28);
                for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; k.Block(ring, c + V(Mathf.Cos(a) * 2.97f, 2.2f, Mathf.Sin(a) * 2.97f), V(0.1f, 2.2f, 0.1f), -a * Mathf.Rad2Deg); }
                k.Box(glass, c + V(0, 4.9f, -2.9f), V(1.5f, 1, 0.25f), 0, 0.5f, true, true); Solids.Add(new Rect(c.x - 2.6f, c.z - 2.6f, 5.2f, 5.2f));
            }
            k.Box(black, V(X, 7.6f, Z), V(3.6f, 1.7f, 1.6f), 0, 0.5f, true, true); k.Cyl(ring, V(X, 8.4f, Z), 0.75f, 1.3f, 20, true); k.Cyl(ring, V(X, 9.7f, Z), 0.9f, 0.5f, 20, true); yield return null;
            // The way in between them: glass doors under a lamp, the offices behind.
            k.Box(conc, V(X, 3.4f, 89.6f), V(22, 6.8f, 4.6f)); k.Box(FarPane, V(X, 3.6f, 87.27f), V(20.6f, 4.6f, 0.05f)); for (float x = -10; x <= 10.1f; x += 2) k.Box(ring, V(X + x, 3.6f, 87.24f), V(0.08f, 4.7f, 0.08f)); Solids.Add(Rect.MinMaxRect(554, 87.3f, 576, 91.9f)); Roofs.Add((Rect.MinMaxRect(554, 87.3f, 576, 91.9f), 6.8f)); Sign(V(X, 6.35f, 87.2f), 180, "BIG IDEAS AGENCY", "#17191C", 7, 0.7f, root);
            var steps = k.BuildSteps(root, "Binoculars", true, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- The canals ----------

        IEnumerator VeniceCanalHomes(int i, int half)
        {
            var r = CanalStrip(i, half); var kit = new Kit { Chart = true }; var fronts = OpenFronts(r); if (i < 3) { CottageRow(kit, fronts, r, true, i * 2 + half + 11); yield return null; } if (i > 0) { CottageRow(kit, fronts, r, false, i * 2 + half + 20); yield return null; }
            var close = CloseFrontsSteps(fronts, kit, new Kit(), "Canal homes"); while (close.MoveNext()) yield return null;
        }

        IEnumerator VeniceCanalSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(911, 104, 1060, 222)); var quay = Sf("concrete", "#B9AF9C"); var cap = Sf("concrete", "#DDD4C2"); var walk = Sf("slabs", "#D2C8B4"); var white = Pt("#F6F4EC", 0.35f); var water = WestCanal; const float Low = -0.62f; var all = West.Canals;
            // The water, a wall down to it wherever it meets land, a cap along the top.
            foreach (var r in all) k.Quad(water, V(r.xMin, Low, r.yMin), V(r.xMin, Low, r.yMax), V(r.xMax, Low, r.yMax), V(r.xMax, Low, r.yMin), new Vector2(r.xMin, r.yMin) / 4, new Vector2(r.xMin, r.yMax) / 4, new Vector2(r.xMax, r.yMax) / 4, new Vector2(r.xMax, r.yMin) / 4);
            foreach (var r in all)
                for (int s = 0; s < 4; s++)
                {
                    Vector2 a = s == 0 ? new Vector2(r.xMin, r.yMin) : s == 1 ? new Vector2(r.xMin, r.yMax) : s == 2 ? new Vector2(r.xMin, r.yMin) : new Vector2(r.xMax, r.yMin), d = s < 2 ? Vector2.right : Vector2.up; var o = s == 0 ? Vector2.down : s == 1 ? Vector2.up : s == 2 ? Vector2.left : Vector2.right; float len = s < 2 ? r.width : r.height; const float U = 2;
                    for (float t = 0; t < len - 0.01f; t += U) { var m = a + d * (t + U / 2) + o * 0.5f; if (West.InCanal(m.x, m.y)) continue; var p = a + d * (t + U / 2) + o * 0.17f; float up = West.Ground(p.x, p.y); if (up > 0.05f) up = 0; k.Box(quay, V(p.x, -0.85f, p.y), V(s < 2 ? U : 0.34f, 1.78f, s < 2 ? 0.34f : U)); k.Box(cap, V(p.x, 0.07f, p.y), V(s < 2 ? U : 0.5f, 0.1f, s < 2 ? 0.5f : U)); }
                }
            yield return null;
            // The walks along both banks.
            foreach (float m in West.CanalZ) foreach (int e in new[] { -1, 1 }) foreach (var (a, b) in new[] { (e < 0 && m < 114 ? 912f : 920f, West.DellX - 4.6f), (West.DellX + 4.6f, 1061f) }) { float z0 = m + e * 5.4f, z1 = m + e * 7.3f; k.Ground(walk, Rect.MinMaxRect(a, Mathf.Min(z0, z1), b, Mathf.Max(z0, z1)), 0.03f); }
            k.Ground(walk, Rect.MinMaxRect(920.4f, 118.4f, 922.4f, 157.6f), 0.03f); k.Ground(walk, Rect.MinMaxRect(920.4f, 168.4f, 922.4f, 207.6f), 0.03f); k.Ground(walk, Rect.MinMaxRect(1056.4f, 105.6f, 1061, 220.4f), 0.028f);
            // Arched footbridges, white rails, all alike and each reflected in the water.
            void Bridge(Vector3 mid, bool alongZ, float half)
            {
                const int N = 14; var side = alongZ ? Vector3.right : Vector3.forward; var run = alongZ ? Vector3.forward : Vector3.right; Vector3 P(float t, float w, float y) => mid + run * (t * half) + side * w + Vector3.up * (West.FootY(t * half, half) + y); var plank = Sf("timber", "#C9B79C");
                for (int i = 0; i < N; i++) { float a = -1 + 2f * i / N, b = -1 + 2f * (i + 1) / N; var c = (P(a, 0, 0.02f) + P(b, 0, 0.02f)) / 2; var turn = Quaternion.LookRotation(P(b, 0, 0) - P(a, 0, 0)); float len = (P(b, 0, 0) - P(a, 0, 0)).magnitude; k.Box(plank, c, V(2.3f, 0.12f, len + 0.02f), turn, Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(white, c + side * e * 1.2f - Vector3.up * 0.12f, V(0.14f, 0.36f, len + 0.02f), turn, Vector2.one * 0.5f, true, true); foreach (float y in new[] { 0.55f, 1 }) k.Tube(white, P(a, e * 1.2f, y), P(b, e * 1.2f, y), 0.035f, 6, false); k.Tube(white, P(a, e * 1.2f, 0), P(a, e * 1.2f, 1.03f), 0.04f, 6); if (i == N - 1) k.Tube(white, P(b, e * 1.2f, 0), P(b, e * 1.2f, 1.03f), 0.04f, 6); } }
            }
            foreach (float m in West.CanalZ) foreach (float x in West.CanalWalks) Bridge(V(x, 0, m), true, 7.1f); Bridge(V(West.GrandX, 0, West.GrandZ), false, 6.4f); yield return null;
            // Dell Avenue's own bridges: concrete sides with a rail, dark underneath.
            foreach (float m in West.CanalZ) foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float za = m - 8 + i * 2, zb = za + 2; Vector3 a = V(West.DellX + e * 4.62f, West.Ground(West.DellX, za), za), b = V(West.DellX + e * 4.62f, West.Ground(West.DellX, zb), zb), c = (a + b) / 2; var turn = Quaternion.LookRotation(b - a); k.Box(cap, c + Vector3.up * 0.12f, V(0.24f, 0.75f, (b - a).magnitude + 0.02f), turn, Vector2.one * 0.5f, true, true); k.Tube(white, a + Vector3.up * 0.95f, b + Vector3.up * 0.95f, 0.04f, 6, false); k.Tube(white, a + Vector3.up * 0.4f, a + Vector3.up * 0.97f, 0.04f, 6); if (e > 0 && Mathf.Abs(c.z - m) < 5) k.Box(quay, V(West.DellX, c.y - 0.42f, c.z), V(9.2f, 0.5f, 2.02f), 0, 0.5f, false, true); }
            foreach (float m in West.CanalZ) for (float x = 930; x < 1056; x += 21) if (Mathf.Abs(x - West.DellX) > 8) GlobeLamp(k, V(x, 0, m + 7), 3.4f);
            yield return null;
            // Rowing boats and canoes at the banks, ducks, flower pots along the caps.
            string[] hull = { "#C8452F", "#F4F1E8", "#2F7F86", "#E3A13C", "#4C8B3B" }; int n = 0;
            foreach (float m in West.CanalZ) for (float x = 927; x < 1052; x += 13.5f) { n++; if (Mathf.Abs(x - West.DellX) < 9 || Mathf.Abs(x - 950) < 5 || Mathf.Abs(x - 1026) < 5 || n % 4 == 3) continue; CanalBoat(k, V(x, Low, m + (n % 2 == 0 ? 3.7f : -3.7f)), 90 + n * 5 % 9 - 4, hull[n % 5], n % 3 == 0); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); int q = 0; foreach (float m in West.CanalZ) for (float x = 926; x < 1054; x += 7.3f) { q++; if (Mathf.Abs(x - West.DellX) < 6.5f || Mathf.Abs(x - 950) < 2.4f || Mathf.Abs(x - 1026) < 2.4f) continue; int e = q % 2 == 0 ? 1 : -1; if (q % 3 != 0) { d.Cyl(Sf("rooftile", "#B8633F"), V(x, 0.12f, m + e * 5.25f), 0.17f, 0.3f, 10, true, 0.5f, 0.22f); Shrub(p, x, m + e * 5.25f, 0.26f, "4C7D3A", hull[q % 5], q, 0.38f); } if (q % 5 == 0) Duck(d, V(x + 1.4f, Low, m + e * 1.5f), q * 67, q % 2 == 0); } });
            var close = CloseFrontsSteps(fronts, k, lit, "Canals"); while (close.MoveNext()) yield return null;
        }

        static Material westCanal; static Material WestCanal => westCanal != null ? westCanal : westCanal = Surf.Water("#2F6B62", 0.85f);

        static void CanalBoat(Kit k, Vector3 at, float yaw, string hex, bool canoe)
        {
            var t = Quaternion.Euler(0, yaw, 0); var paint = Pt(hex, 0.55f); var wood = Sf("timber", "#A67A4E"); float len = canoe ? 4.6f : 3.4f, wide = canoe ? 0.42f : 0.66f; const int N = 10; var o = Vector2.zero;
            float W(float u) => wide * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(u), canoe ? 2 : 2.8f)), 0.6f) + 0.03f; Vector3 P(float u, float s, bool top) => at + t * V(s * W(u) * (top ? 1 : 0.62f), top ? 0.36f + 0.14f * u * u : -0.05f, u * len / 2);
            for (int i = 0; i < N; i++) { float a = -1 + 2f * i / N, b = -1 + 2f * (i + 1) / N; foreach (int s in new[] { -1, 1 }) { Vector3 p = P(a, s, false), q = P(a, s, true), r = P(b, s, true), v = P(b, s, false); k.Quad(paint, p, q, r, v, o, o, o, o); k.Quad(paint, v, r, q, p, o, o, o, o); k.Tube(wood, q, r, 0.03f, 5, false); } k.Quad(wood, P(a, -1, false) + Vector3.up * 0.06f, P(b, -1, false) + Vector3.up * 0.06f, P(b, 1, false) + Vector3.up * 0.06f, P(a, 1, false) + Vector3.up * 0.06f, o, o, o, o); }
            foreach (float u in canoe ? new[] { -0.5f, 0.45f } : new[] { -0.55f, 0, 0.5f }) k.Box(wood, at + t * V(0, 0.25f, u * len / 2), V(W(u) * 1.8f, 0.04f, 0.24f), t, Vector2.one * 0.5f, true, true); k.Tube(wood, at + t * V(0.12f, 0.33f, -len * 0.3f), at + t * V(0.2f, 0.36f, len * 0.26f), 0.02f, 6);
        }

        static void Duck(Kit k, Vector3 at, float yaw, bool drake)
        {
            var t = Quaternion.Euler(0, yaw, 0); var body = Pt(drake ? "#C9C4BA" : "#8A6B4A", 0.2f); var head = Pt(drake ? "#1F5E45" : "#7A5C3E", 0.5f); Vector3 P(float y, float z) => at + t * V(0, y, z);
            k.Tube(body, P(0.05f, -0.2f), P(0.07f, 0.02f), 0.05f, 10, true, 0.12f); k.Tube(body, P(0.07f, 0.02f), P(0.07f, 0.17f), 0.12f, 10, true, 0.06f); k.Tube(head, P(0.08f, 0.13f), P(0.24f, 0.17f), 0.045f, 8, true, 0.04f); k.Dome(head, P(0.22f, 0.18f), 0.055f, 0.06f, 8, 3); k.Tube(Pt("#E0A13C", 0.4f), P(0.245f, 0.22f), P(0.235f, 0.3f), 0.022f, 6, true, 0.012f);
        }
    }

    public partial class Life
    {
        delegate void WestWalkTest(string what, float half, params Vector3[] line);

        /// Where people walk in Venice.
        static void VeniceWalks(System.Action<float, float, Vector3[]> walk)
        {
            const float T = West.TownY; Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            walk(1.4f, 6, new[] { V(484, 0, -6), V(1056, 0, -6) }); walk(1.2f, 4, new[] { V(484, 0, -8.4f), V(1056, 0, -8.4f) }); walk(1, 1.5f, new[] { V(250, 0, -7), V(480, 0, -7) });
            foreach (float z in new[] { 54.6f, 73.4f }) walk(0.6f, 1.5f, new[] { V(486, 0, z), V(1056, 0, z) }); foreach (float z in new[] { 135f, 153 }) walk(0.6f, 2, new[] { V(486, 0, z), V(888, 0, z) }); walk(0.6f, 0.8f, new[] { V(104, T, 54.6f), V(250, T, 54.6f), V(470, 0, 54.6f) });
            foreach (var (_, x, half) in West.VeniceStreets) foreach (int e in new[] { -1, 1 }) walk(0.3f, x == 790 ? 2 : 0.6f, new[] { V(x + e * (half + 1.4f), 0, 28), V(x + e * (half + 1.4f), 0, 166) });
            foreach (float m in West.CanalZ) foreach (int e in new[] { -1, 1 }) { walk(0.2f, 0.7f, new[] { V(923, 0, m + e * 6.6f), V(984, 0, m + e * 6.6f) }); walk(0.2f, 0.7f, new[] { V(996, 0, m + e * 6.6f), V(1055, 0, m + e * 6.6f) }); }
            var path = new List<Vector3>(); for (float x = 1050; x > 90; x -= 60) path.Add(V(x, 0, -47.5f)); walk(1, 4, path.ToArray());
        }

        static (string name, float hour, bool up, Vector3 eye, Vector3 target, float fov)[] VeniceViews() => new[]
        {
            ("1820-ocean-ave-south", 13f, false, V3(118, 1.7f, 74), V3(200, 1, 64), 66f), ("1821-neilson-bridge", 13f, true, V3(150, 1.7f, 4), V3(212, 14, 62), 66f), ("1822-down-the-hill", 13f, true, V3(262, 20, 66), V3(480, 0, 64), 60f), ("1823-ocean-front-walk", 13f, false, V3(536, 1.7f, -5), V3(620, 3, -5), 68f),
            ("1824-boardwalk-shops", 13f, false, V3(640, 1.7f, -9.5f), V3(652, 3.4f, 4), 72f), ("1825-sellers", 13f, false, V3(600, 1.7f, -7), V3(616, 1.4f, -12), 66f), ("1826-muscle-beach", 13f, false, V3(719, 1.7f, -14), V3(708, 2.2f, -30), 72f), ("1827-courts", 13f, false, V3(652, 1.7f, -18), V3(640, 1.5f, -32), 70f),
            ("1828-skate-park", 13f, false, V3(806, 1.9f, -62), V3(792, 1, -84), 72f), ("1829-windward", 13f, false, V3(790, 1.7f, 64), V3(790, 5.5f, 30), 66f), ("1830-arcade", 13f, false, V3(782.6f, 1.7f, 53), V3(781.4f, 2.6f, 38), 70f), ("1831-the-v", 13f, false, V3(794, 1.7f, 2), V3(789, 7, -30), 66f),
            ("1832-pacific-ave", 13f, false, V3(690, 1.7f, 74), V3(620, 5, 64), 66f), ("1833-binoculars", 13f, false, V3(558, 1.7f, 62), V3(565, 6, 84), 70f), ("1834-abbot-kinney", 13f, false, V3(660, 1.7f, 135), V3(580, 4, 146), 66f), ("1835-cottages", 13f, false, V3(660, 1.7f, 55), V3(646, 3, 44), 70f),
            ("1836-canal", 13f, false, V3(926, 1.7f, 106.4f), V3(990, 0.5f, 114), 66f), ("1837-canal-bridge", 13f, false, V3(942, 1.7f, 119.8f), V3(951, 1.2f, 112), 70f), ("1838-canal-homes", 13f, false, V3(1010, 1.7f, 156.6f), V3(1030, 2.6f, 172), 70f), ("1839-dell-ave", 13f, false, V3(990, 1.8f, 92), V3(990, 1, 130), 66f),
            ("1840-venice-from-above", 13f, true, V3(560, 85, -140), V3(790, 0, 40), 62f), ("1841-canals-from-above", 13f, true, V3(890, 60, 60), V3(1000, 0, 165), 64f), ("1842-from-the-hill", 13f, true, V3(300, 60, -80), V3(700, 0, 40), 62f), ("1843-evening-walk", 19.2f, false, V3(560, 1.7f, -7), V3(470, 2, -30), 66f), ("1844-night-windward", 21.5f, false, V3(790, 1.7f, 64), V3(790, 5.5f, 30), 66f), ("1845-night-canal", 21.5f, false, V3(926, 1.7f, 106.4f), V3(990, 0.5f, 114), 66f),
        };

        void VeniceChecks(WestWalkTest walk)
        {
            WestRush(West.W(300, 0, 64)); walk("over the bridge and down to Venice", 1, V3(110, 18, 54), V3(480, 0, 54), V3(520, 0, 54)); WestRush(West.W(700, 0, 0)); walk("Ocean Front Walk", 1, V3(250, 0, -8), V3(1056, 0, -8)); walk("Windward to the sand", 1, V3(785, 0, 100), V3(785, 0, -20)); walk("into Muscle Beach", 1, V3(719, 0, -8), V3(719, 0, -26)); walk("Abbot Kinney", 1, V3(484, 0, 135), V3(888, 0, 135));
            WestRush(West.W(980, 0, 150)); walk("along the first canal", 1, V3(914, 0, 106.6f), V3(950, 0, 106.6f), V3(950, 0, 119.4f), V3(950, 0, 119.6f)); walk("over all three canals", 1, V3(1026, 0, 106.6f), V3(1026, 0, 119.5f), V3(1057.5f, 0, 119.5f), V3(1057.5f, 0, 156.6f), V3(1026, 0, 156.6f), V3(1026, 0, 169.5f), V3(1057.5f, 0, 169.5f), V3(1057.5f, 0, 206.6f), V3(1026, 0, 206.6f), V3(1026, 0, 219.4f)); walk("over the Grand Canal", 1, V3(908, 0, 140.5f), V3(921.5f, 0, 140.5f)); walk("up Dell Avenue", 1, V3(990, 0, 80), V3(990, 0, 236));
        }
    }
}
