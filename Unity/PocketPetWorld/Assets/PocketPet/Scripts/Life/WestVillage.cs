using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The village of the Pacific Palisades: Sunset Boulevard climbs out of its canyon and runs along the mesa behind the bluffs,
    /// past shops, a green with a fountain, the recreation center and Temescal Canyon Park, with streets of homes on both sides.
    public static partial class West
    {
        public const float SunsetZ = 340, AntiochZ = 236, AlbrightZ = 152, VillageX0 = -1590, VillageBack = 385;
        /// The streets that run inland, from the canyon side to the south: middle, half the asphalt, sidewalk.
        public static readonly (string name, float x, float half, float walk, bool sea)[] VillageStreets = { ("Monument St", -1130, 5, 2, false), ("Swarthmore Ave", -1240, 5.5f, 3, true), ("Via De La Paz", -1350, 5.5f, 3, true), ("Haverford Ave", -1460, 5.5f, 3, true), ("Temescal Canyon Rd", -1565, 5, 2, false) };
        /// A block between two of them, from sidewalk to sidewalk.
        public static (float x0, float x1) VillageX(int b) { var r = VillageStreets[b]; var l = VillageStreets[b + 1]; return (l.x + l.half + l.walk, r.x - r.half - r.walk); }

        static float Mesa(float x, float z) => x > -1060 || x < -1640 ? 0 : Smooth(-1640, -1585, x) * (1 - Smooth(-1112, -1060, x)) * (1 - Smooth(VillageBack, 470, z));
        public static bool InVillage(float x, float z, float pad = 0) => x > -1572 - pad && x < -1121 + pad && z > C(x) + 126 - pad && z < VillageBack + 1 + pad;
        /// Where its shops stand, right up to the sidewalks.
        public static bool Built(float x, float z) => x > -1470 && x < -1130 && z > 191 && z < 331 && !(x > -1232 && z > 260 && z < 316);

        static void PlanVillageRoads()
        {
            Road Street(int i) { var (name, x, half, walk, sea) = VillageStreets[i]; float z0 = sea ? AtX(Bluffs, x).z : AlbrightZ; var r = Lay(name, half, walk, 2, false, new Vector3(x, BluffY, z0), new Vector3(x, BluffY, SunsetZ - (i == 4 ? 1.2f : 0))); r.Flat = true; return r; }
            Monument = Street(0); Swarthmore = Street(1); Paz = Street(2); Haverford = Street(3); Temescal = Street(4);
            Antioch = Lay("Antioch St", 5.5f, 3, 2, false, new Vector3(-1130, BluffY, AntiochZ), new Vector3(-1460, BluffY, AntiochZ)); Albright = Lay("Albright St", 5, 2, 2, false, new Vector3(-1130, BluffY, AlbrightZ), new Vector3(-1565, BluffY, AlbrightZ)); Antioch.Flat = Albright.Flat = true;
        }
        static Vector3 AtX(Road r, float x) { for (int i = 0; i + 1 < r.P.Count; i++) { var a = r.P[i]; var b = r.P[i + 1]; if (a.x >= x && x >= b.x) return Vector3.Lerp(a, b, (a.x - x) / Mathf.Max(a.x - b.x, 1e-4f)); } return r.P[r.P.Count - 1]; }

        static void PlanVillageHomes()
        {
            int n = 0; const float Gap = 4.4f; void Add(float x, float z, float turn, int k) => Homes.Add(new Home { At = new Vector3(x, BluffY, z), Turn = turn, Gap = Gap, N = k, Village = true });
            for (int b = 0; b < 4; b++)
            {
                var (x0, x1) = VillageX(b); float u = (x1 - x0) / 4;
                for (int j = 0; j < 4; j++, n++) { float x = x1 - (j + 0.5f) * u; Add(x, AlbrightZ - 7 - Gap, 0, n + 2); Add(x, AlbrightZ + 7 + Gap, 180, n + 7); }
            }
            for (int j = 0; j < 18; j++) Add(-1140 - j * 23.4f, SunsetZ + 9.4f + Gap, 180, j + 4);
        }
    }

    public partial class Town
    {
        // Rows of shops: 0 this side of Antioch Street, 1 across it, 2 on Sunset.
        static readonly (float z0, float z1)[] VillageZ = { (190.6f, 227.5f), (244.5f, 316), (316, 330.6f) };

        static List<(Rect foot, int look, int floors, int streets, int joined, int seed)> VillageBlock(int b, int row)
        {
            var l = new List<(Rect, int, int, int, int, int)>(); var (x0, x1) = West.VillageX(b); int k = 700 + b * 17 + row * 31;
            void Run(float a, float c, float z, float deep, int street, int n, int s) { float u = (c - a) / n; for (int j = 0; j < n; j++) l.Add((new Rect(a + j * u, z, u, deep), new[] { 9, 11, 1, 9, 2, 8 }[(s + j) % 6], 1 + (s + j * 3) % 2, street | (j == 0 ? 4 : 0) | (j == n - 1 ? 8 : 0), (j == 0 ? 0 : 4) | (j == n - 1 ? 0 : 8), s + j * 5)); }
            void Side(float x, float a, float c, int street, int n, int s) { float u = (c - a) / n; for (int j = 0; j < n; j++) l.Add((new Rect(x, a + j * u, 14, u), new[] { 11, 9, 1 }[(s + j) % 3], 1 + (s + j) % 2, street | (j == 0 ? 1 : 0) | (j == n - 1 ? 2 : 0), (j == 0 ? 0 : 1) | (j == n - 1 ? 0 : 2), s + j * 5)); }
            if (b == 3) { if (row == 0) return l; return l; }
            if (row == 0) Run(x0, x1, 213.5f, 14, 2, 6, k);
            if (row == 2) { if (b == 2) Run(x0, x1 - 29, 316.6f, 14, 2, 4, k); else Run(x0, x1, 316.6f, 14, 2, 6, k); }      // the gas station stands at the end of the row
            if (row == 1 && b == 1) { float m = (x0 + x1) / 2; Run(x0, m - 5.5f, 244.5f, 14, 1, 3, k); Run(m + 5.5f, x1, 244.5f, 14, 1, 3, k + 4); Side(x0, 262, 312, 4, 3, k + 8); Side(x1 - 14, 262, 312, 8, 3, k + 11); }
            if (row == 1 && b == 2) { Run(x0, x1, 244.5f, 14, 1, 6, k); l.Add((new Rect(x0 + 22, 291, 48, 22), 10, 1, 1 | 2 | 4 | 8, 0, k + 40)); }
            return l;
        }

        readonly Dictionary<string, int> villageUp = new Dictionary<string, int>();
        static string VillageHomeRow(West.Home h) => "village homes " + (h.At.z > 300 ? 9 : h.Turn == 0 ? 0 : 1) + "-" + Mathf.FloorToInt((-1130 - h.At.x) / 110);
        static int VillageRowOf(string row) { int n = 0; foreach (var h in West.Homes) if (h.Village && !h.City && VillageHomeRow(h) == row) n++; return n; }
        /// The simple shapes of a row of homes go once every real one in it stands.
        void VillageTwin(Parcel p, West.Home h)
        {
            string row = VillageHomeRow(h); int all = VillageRowOf(row); villageUp[row] = 0; bool was = false;
            p.Shown = (q, up) => { if (up == was) return; was = up; villageUp[row] += up ? 1 : -1; FarStands(row, villageUp[row] >= all); };
        }

        void PlanWestVillage()
        {
            for (int b = 0; b < 3; b++)
                for (int row = 0; row < 3; row++)
                {
                    int n = b, w = row; var (x0, x1) = West.VillageX(b); string far = "village" + b + "-" + row; if (row == 1 && b == 0) { Put("Palisades recreation center", x0, 244.5f, x1, 316, 330, West.BluffY, t => t.VillageCourtSteps()); continue; }
                    Put("Palisades village " + b + " row " + row, x0, VillageZ[row].z0, x1, VillageZ[row].z1, 280, West.BluffY, t => t.VillageBlockSteps(n, w)).Shown = (q, up) => { FarStands(far, up); };
                }
            { var (x0, x1) = West.VillageX(1); Put("Village green", x0 + 14, 258.5f, x1 - 14, 316, 260, West.BluffY, t => t.VillageGreenSteps()); }
            { var (x0, x1) = West.VillageX(3); Put("Temescal Canyon Park", x0, 191, x1, 330.6f, 340, West.BluffY, t => t.VillageParkSteps(Rect.MinMaxRect(x0, 191, x1, 330.6f), "TEMESCAL CANYON PARK")); }
            for (int b = 0; b < 4; b++) { int n = b; var (x0, x1) = West.VillageX(b); Put("Village streets " + b, x0 - 12, 100, x1, 352, 260, West.BluffY, t => t.VillageStreetSteps(n)); }
        }

        IEnumerator VillageFar(Transform holder)
        {
            WestStage = "far village"; string[] wall = { "#EFE9DD", "#D9CDB9", "#C9D3D6", "#E9D3B4" }, tile = { "#8A4F3A", "#5E6468", "#6B5F52" };
            for (int b = 0; b < 3; b++) for (int row = 0; row < 3; row++)
                {
                    var list = VillageBlock(b, row); if (list.Count == 0) continue; var k = new Kit { Chart = true }; var town = FarTownFor("village", "village" + b + "-" + row); foreach (var (foot, look, floors, _, joined, seed) in list) { FarHouse(k, foot, look, floors, joined, seed); FarHouse(town, foot, look, floors, joined, seed, West.BluffY); }
                    var steps = k.BuildSteps(holder, "Far village", true, true); while (steps.MoveNext()) yield return null; k.Built.transform.localPosition = V(0, West.BluffY, 0); westFar["village" + b + "-" + row] = k.Built;
                }
            var kits = new Dictionary<string, Kit>(); var level = new Dictionary<string, float>(); foreach (var h in West.Homes)
            {
                if (!h.Village || h.City || WestEstate.CourtAt(h.At) != null) continue; string row = VillageHomeRow(h); if (!kits.TryGetValue(row, out var k)) kits[row] = k = new Kit { Chart = true }; level[row] = h.At.y; int s = h.N; float back = h.Turn == 0 ? -1 : 1, high = 4.6f + s % 3 * 0.8f; float deep = FarSetBack(h) ? 14.5f - FarBehind : 11; var c = V(h.At.x, 0, h.At.z + back * (14.5f - deep / 2));
                var town = FarTownFor("homes" + Mathf.FloorToInt(h.At.x / 500), row); FarGrow(town, new Rect(c.x - 7, c.z - 6, 14, 12));
                foreach (var (q, o) in new[] { (k, c), (town.Kit, c + Vector3.up * h.At.y) }) { q.Block(Pt(wall[s % 4], 0.2f), o, V(13, high, deep), 0, 0.5f, false); q.Block(Pt(tile[s % 3], 0.15f), o + Vector3.up * high, V(13.8f, 0.6f, deep + 0.8f)); q.Box(FarPane, o + Vector3.up * 2.4f, V(9, 1.5f, deep + 0.06f)); }
            }
            { var hills = HillFar(holder); while (hills.MoveNext()) yield return null; } foreach (var kv in kits) { var steps = kv.Value.BuildSteps(holder, "Far village homes", true, true); while (steps.MoveNext()) yield return null; kv.Value.Built.transform.localPosition = V(0, level[kv.Key], 0); westFar[kv.Key] = kv.Value.Built; }
        }

        IEnumerator VillageBlockSteps(int b, int row)
        {
            var (x0, x1) = West.VillageX(b); var kit = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, VillageZ[row].z0, x1, VillageZ[row].z1)); fronts.Pick = VillagePick; int i = 0;
            foreach (var (foot, look, floors, streets, joined, seed) in VillageBlock(b, row))
            {
                // The picture house on Antioch Street.
                if (b == 1 && row == 1 && i == 1) { CityBuilding(kit, fronts, foot, 11, 2, streets, joined, seed, lobby: "Bayside", shops: false); WestMarquee(kit, lit, fronts, V(foot.center.x, 0, foot.yMin), "BAYSIDE"); }
                else CityBuilding(kit, fronts, foot, look, floors, streets, joined, seed);
                ShadeFoot(kit, foot); WestFooting(kit, foot, West.BluffY); i++; yield return null;
            }
            ShopsPutOut(fronts);
            if (row == 0) { CoastLot(kit, lit, fronts, Rect.MinMaxRect(x0 + 2, 193, x1 - 2, 212.5f)); yield return null; }
            if (row == 1 && b == 2) { CoastLot(kit, lit, fronts, Rect.MinMaxRect(x0 + 2, 262, x1 - 2, 288)); kit.Ground(Sf("concrete", "#D2CABB"), Rect.MinMaxRect(x0 + 2, 288, x1 - 2, 291), 0.04f); yield return null; }
            if (row == 2) { kit.Ground(Sf("concrete", "#CFC7B8"), Rect.MinMaxRect(x0, 313, x1, 316.6f), 0.03f); }
            var close = CloseFrontsSteps(fronts, kit, lit, "Village block"); while (close.MoveNext()) yield return null;
        }

        /// What stands along the sidewalks: ficus and jacaranda on the shop streets, lamps, benches, bicycles.
        IEnumerator VillageStreetSteps(int b)
        {
            var (x0, x1) = West.VillageX(b); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0 - 12, 100, x1, 352)); fronts.Pick = VillagePick; var iron = Pt("#2B3A33", 0.5f); bool shops = b < 3;
            if (shops) foreach (float z in new[] { 229.2f, 242.8f }) for (float x = x0 + 6; x < x1 - 2; x += 14) { StreetTree(V(x, 0, z), (int)(-x + z)); CityLamp(k, V(x + 7, 0, z), 4.2f, true, (int)(x / 14)); }
            if (shops) for (float x = x0 + 8; x < x1 - 2; x += 16) { if (!West.AtGas(x, 332.1f)) Palm(V(x, 0, 332.1f), 10 + (int)-x % 4); if (!West.AtGas(x + 8, 332.1f)) CityLamp(k, V(x + 8, 0, 332.1f), 4.6f, true, (int)(x / 16)); }
            yield return null;
            // The street on this block's canyon side, both sidewalks.
            var s = West.VillageStreets[b + 1]; for (float z = 198; z < 326; z += 13) foreach (int e in new[] { -1, 1 }) { if (Mathf.Abs(z - West.AntiochZ) < 12 || b == 3 && e < 0) continue; float x = s.x + e * (s.half + 0.8f); if (((int)(z / 13) + e) % 2 == 0) StreetTree(V(x, 0, z), (int)z + b); else GlobeLamp(k, V(x, 0, z), 4.2f); }
            // Banners on two of the lamps, a clock on its post where Swarthmore meets Antioch.
            if (b == 0)
            {
                var at = V(s.x - 7.4f, 0, 243.4f); k.Cyl(iron, at, 0.2f, 0.7f, 12, true, 0.5f, 0.12f); k.Cyl(iron, at + Vector3.up * 0.7f, 0.08f, 2.9f, 10); k.Box(iron, at + Vector3.up * 4, V(0.95f, 0.95f, 0.34f), 0, 0.5f, true, true); k.Dome(iron, at + Vector3.up * 4.47f, 0.3f, 0.3f, 10, 3);
                foreach (int e in new[] { -1, 1 }) { var f = at + V(0, 4, e * 0.18f); k.Tube(Pt("#F7F3E6", 0.6f), f, f + V(0, 0, e * 0.02f), 0.4f, 24); k.Box(iron, f + V(0, 0.13f, e * 0.03f), V(0.03f, 0.26f, 0.01f)); k.Box(iron, f + V(0.09f, 0, e * 0.03f), V(0.18f, 0.03f, 0.01f)); }
            }
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); if (!shops) return; int i = 0;
                for (float x = x0 + 10; x < x1 - 5; x += 21) { Bench(p, x, 229.9f, 0); Bin(d, V(x + 1.9f, 0.1f, 229.8f)); Bench(p, x + 6, 242.1f, 180); if (!West.AtGas(x + 3, 332.8f, 1.5f)) { Bench(p, x + 3, 332.8f, 0); Bin(d, V(x + 4.9f, 0.1f, 332.7f)); } if (i++ % 2 == 0) { Bike(d, V(x + 4.4f, 0.13f, 229.4f), 90, "#4E7A5E"); Bike(d, V(x + 9.4f, 0.13f, 242.6f), 90, "#D9572F"); } }
                Hydrant(d, V(x0 + 2.5f, 0.13f, 228.9f), 1); Hydrant(d, V(x1 - 2.5f, 0.13f, 332.4f), 1);
            });
            // Old trees on Albright Street, between the drives.
            float u = (x1 - x0) / 4; for (int j = 0; j <= 4; j++) foreach (int e in new[] { -1, 1 }) { float x = x1 - j * u; if (x < x0 + 1 || x > x1 - 1) continue; StreetTree(V(x, 0, West.AlbrightZ + e * 6.3f), j * 3 + e + b); }
            var close = CloseFrontsSteps(fronts, k, lit, "Village street"); while (close.MoveNext()) yield return null;
        }

        /// The green in the middle of the village: lawn and a round fountain, brick paths, tables under strings of bulbs.
        IEnumerator VillageGreenSteps()
        {
            var (bx0, bx1) = West.VillageX(1); float x0 = bx0 + 14, x1 = bx1 - 14, mx = (x0 + x1) / 2; const float Z0 = 258.5f, Z1 = 316, MZ = 288; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, Z0, x1, Z1)); fronts.Pick = VillagePick;
            var brick = Sf("brick", "#B07A5C"); var pale = Sf("slabs", "#DDD4C4"); var lawn = Sf("grass", "#6F9A45"); var curb = Sf("concrete", "#E2DACB"); var white = Pt("#F4F1E8", 0.4f);
            k.Ground(brick, Rect.MinMaxRect(x0, Z0 - 0.2f, x1, Z1), 0.025f); foreach (float z in new[] { Z0 + 1.7f, 314 }) foreach (int e in new[] { -1, 1 }) k.Ground(brick, Rect.MinMaxRect(e < 0 ? bx0 : x1, z - 1.7f, e < 0 ? x0 : bx1, z + 1.7f), 0.024f); k.Ground(brick, Rect.MinMaxRect(mx - 5.5f, 244.4f, mx + 5.5f, Z0), 0.024f);
            // Four lawns round the middle, each inside a low curb.
            foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) { var r = Rect.MinMaxRect(a < 0 ? x0 + 9 : mx + 3, c < 0 ? Z0 + 8 : MZ + 3, a < 0 ? mx - 3 : x1 - 9, c < 0 ? MZ - 3 : Z1 - 7); k.Ground(lawn, r, 0.1f); foreach (float x in new[] { r.xMin, r.xMax }) k.Block(curb, V(x, 0, r.center.y), V(0.22f, 0.14f, r.height + 0.22f)); foreach (float z in new[] { r.yMin, r.yMax }) k.Block(curb, V(r.center.x, 0, z), V(r.width + 0.22f, 0.14f, 0.22f)); StreetTree(V(r.center.x + a * 5, 0.05f, r.center.y + c * 3), a * 3 + c + 9); }
            foreach (var (r, m, y) in new[] { (7.4f, pale, 0.115f), (6.2f, brick, 0.12f), (4.6f, pale, 0.125f) }) k.Disc(m, V(mx, y, MZ), r, 40); WestFountain(k, V(mx, 0.12f, MZ)); yield return null; foreach (int e in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) LawnLife(k, fronts, Rect.MinMaxRect(e < 0 ? x0 + 9 : mx + 3, c < 0 ? Z0 + 8 : MZ + 3, e < 0 ? mx - 3 : x1 - 9, c < 0 ? MZ - 3 : Z1 - 7), 0.1f, (x, z, q) => (x - mx) * (x - mx) + (z - MZ) * (z - MZ) > (8.2f + q) * (8.2f + q), 20 + e * 2 + c);
            // A long white arbor over the tables on the north side, with bougainvillea on it.
            { float ax = x0 + 4; for (float z = Z0 + 6; z <= Z1 - 6; z += 4.5f) { foreach (int e in new[] { -1, 1 }) k.Block(white, V(ax + e * 2, 0, z), V(0.28f, 3, 0.28f)); k.Box(white, V(ax, 3.2f, z), V(5.4f, 0.2f, 0.14f), 0, 0.5f, true, true); } foreach (int e in new[] { -1, 1 }) k.Box(white, V(ax + e * 2, 3.05f, MZ - 0.75f), V(0.16f, 0.22f, Z1 - Z0 - 11), 0, 0.5f, true, true); for (float o = -2.3f; o <= 2.4f; o += 0.57f) k.Box(white, V(ax + o, 3.34f, MZ - 0.75f), V(0.07f, 0.1f, Z1 - Z0 - 10.4f), 0, 0.5f, true, true); }
            foreach (float z in new[] { Z0 + 5, MZ, Z1 - 5 }) foreach (float x in new[] { x0 + 8, x1 - 8 }) GlobeLamp(k, V(x, 0, z), 3.9f);
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); for (int i = 0; i < 6; i++) { float z = Z0 + 8 + i * 7.4f; BayTable(d, V(x0 + 4, 0.03f, z), i * 31, i % 2 == 0 ? "#4E7A5E" : "#F0B03C", "#F1EFE8"); BayTable(d, V(x1 - 4, 0.03f, z + 1.5f), i * 17 + 8, i % 2 == 0 ? "#8FA9BD" : "#DFA0BB", "#2B2E33"); }
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; float x = mx + Mathf.Cos(a) * 5.6f, z = MZ + Mathf.Sin(a) * 5.6f; if (i % 2 == 0) Bench(PenAt(d, V(0, 0.12f, 0)), x, z, 90 - a * Mathf.Rad2Deg + 180); else { d.Cyl(Sf("rooftile", "#B8633F"), V(x, 0.12f, z), 0.32f, 0.55f, 14, true, 0.5f, 0.42f); Shrub(p, x, z, 0.44f, "5B8B45", i % 4 == 1 ? "#E07FA0" : "#F0B03C", i, 0.64f); } }
                for (int i = 0; i < 9; i++) foreach (int e in new[] { -1, 1 }) Shrub(p, x0 + 4 + e * 2.1f, Z0 + 6 + i * 4.5f, 0.42f, "4C7D3A", "#C2387E", i * 2 + e, i % 2 == 0 ? 2.5f : 0.05f);
                for (int i = 0; i < 3; i++) { float z = Z0 + 5 + i * 23.8f; BulbString(d, V(x0 + 8, 3.8f, z), V(mx, 4.6f, MZ), 0.7f, 0.8f); BulbString(d, V(x1 - 8, 3.8f, z), V(mx, 4.6f, MZ), 0.7f, 0.8f); }
            });
            k.Cyl(Pt("#2B3A33", 0.5f), V(mx, 0.3f, MZ), 0.09f, 4.5f, 10); k.Dome(Pt("#C9A45C", 0.7f), V(mx, 4.8f, MZ), 0.16f, 0.22f, 10, 3); foreach (int e in new[] { -1, 1 }) { k.Block(Sf("stucco", "#EFE6D3"), V(mx + e * 4.6f, 0, 245.4f), V(0.8f, 4.4f, 0.8f)); } k.Box(Pt("#2B3A33", 0.5f), V(mx, 4.1f, 245.4f), V(9.4f, 0.9f, 0.3f), 0, 0.5f, true, true); Sign(V(mx, 4.12f, 245.23f), 180, "PALISADES VILLAGE", "#2B3A33", 8, 0.7f, root); Sign(V(mx, 4.12f, 245.57f), 0, "PALISADES VILLAGE", "#2B3A33", 8, 0.7f, root);
            var close = CloseFrontsSteps(fronts, k, lit, "Village green"); while (close.MoveNext()) yield return null;
        }

        /// The recreation center: two tennis courts, a basketball court, a playground on sand and lawns with trees.
        IEnumerator VillageCourtSteps()
        {
            var (x0, x1) = West.VillageX(0); const float Z0 = 244.5f, Z1 = 316; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, Z0, x1, Z1)); fronts.Pick = VillagePick; var line = Pt("#F4F4F0", 0.2f); var green = Sf("concrete", "#3F7A58"); var blue = Sf("concrete", "#2F6A96"); var steel = Pt("#6E777B", 0.5f); var mesh = Pt("#22402F", 0.3f);
            k.Ground(Sf("grass", "#739F48"), Rect.MinMaxRect(x0, Z0, x1, Z1), 0.012f); var path = Sf("concrete", "#D2CABB"); k.Ground(path, Rect.MinMaxRect(x0, 252, x1, 254.4f), 0.03f); k.Ground(path, Rect.MinMaxRect(x0 + 45, Z0, x0 + 47.4f, Z1), 0.031f);
            for (int c = 0; c < 2; c++)
            {
                float cx = x0 + 12 + c * 18.6f; const float CZ = 284; k.Ground(green, Rect.MinMaxRect(cx - 9.3f, CZ - 18, cx + 9.3f, CZ + 18), 0.035f); k.Ground(blue, Rect.MinMaxRect(cx - 5.5f, CZ - 11.9f, cx + 5.5f, CZ + 11.9f), 0.04f);
                foreach (float o in new[] { -5.48f, -4.11f, 4.11f, 5.48f }) k.Ground(line, Rect.MinMaxRect(cx + o - 0.04f, CZ - 11.9f, cx + o + 0.04f, CZ + 11.9f), 0.046f); foreach (float o in new[] { -11.88f, -6.4f, 6.4f, 11.88f }) { float w = Mathf.Abs(o) > 8 ? 5.5f : 4.11f; k.Ground(line, Rect.MinMaxRect(cx - w, CZ + o - 0.04f, cx + w, CZ + o + 0.04f), 0.047f); } k.Ground(line, Rect.MinMaxRect(cx - 0.04f, CZ - 6.4f, cx + 0.04f, CZ + 6.4f), 0.047f);
                foreach (int e in new[] { -1, 1 }) k.Cyl(mesh, V(cx + e * 6.4f, 0, CZ), 0.05f, 1.1f, 8); for (int i = 0; i <= 5; i++) k.Tube(i == 5 ? line : mesh, V(cx - 6.4f, 0.12f + i * 0.17f, CZ), V(cx + 6.4f, 0.12f + i * 0.17f, CZ), i == 5 ? 0.03f : 0.008f, 4, false); for (float x = -6.2f; x < 6.3f; x += 0.4f) k.Tube(mesh, V(cx + x, 0.05f, CZ), V(cx + x, 0.98f, CZ), 0.006f, 3, false); Solids.Add(new Rect(cx - 6.4f, CZ - 0.1f, 12.8f, 0.2f));
            }
            // A tall fence round them, its gate on the path.
            { float a = x0 + 2.4f, b = x0 + 40.2f, c = 265.6f, d0 = 302.4f; void Fence(float ax, float az, float bx, float bz) { float len = Mathf.Abs(bx - ax) + Mathf.Abs(bz - az); int n = Mathf.Max(1, Mathf.RoundToInt(len / 3)); for (int i = 0; i <= n; i++) k.Cyl(steel, V(Mathf.Lerp(ax, bx, i / (float)n), 0, Mathf.Lerp(az, bz, i / (float)n)), 0.045f, 3.1f, 7); for (int i = 0; i <= 10; i++) k.Tube(i % 10 == 0 ? steel : mesh, V(ax, 0.08f + i * 0.3f, az), V(bx, 0.08f + i * 0.3f, bz), i % 10 == 0 ? 0.035f : 0.012f, 4, false); int m = Mathf.RoundToInt(len / 0.5f); for (int i = 0; i <= m; i++) { float t = i / (float)m; k.Tube(mesh, V(Mathf.Lerp(ax, bx, t), 0.08f, Mathf.Lerp(az, bz, t)), V(Mathf.Lerp(ax, bx, t), 3.08f, Mathf.Lerp(az, bz, t)), 0.01f, 3, false); } Solids.Add(Rect.MinMaxRect(Mathf.Min(ax, bx) - 0.08f, Mathf.Min(az, bz) - 0.08f, Mathf.Max(ax, bx) + 0.08f, Mathf.Max(az, bz) + 0.08f)); } Fence(a, d0, b, d0); Fence(a, c, a, d0); Fence(b, c, b, d0); Fence(a, c, x0 + 19, c); Fence(x0 + 23, c, b, c); k.Ground(path, Rect.MinMaxRect(x0 + 19.4f, 254.4f, x0 + 22.6f, 266), 0.03f); }
            yield return null; HoopCourt(k, fronts, V(x0 + 64, 0, 300)); yield return null;
            // The playground: slide tower, swings and a climbing dome.
            {
                float px = x0 + 72, pz = 271; k.Ground(Sf("sand", "#E6D2A6"), Rect.MinMaxRect(px - 13, pz - 8.5f, px + 13, pz + 8.5f), 0.04f); var red = Pt("#D9472F", 0.5f); var yellow = Pt("#F0B03C", 0.5f); var sky = Pt("#3E8FC0", 0.5f); var wood = Sf("timber", "#B98A58");
                foreach (float z in new[] { pz - 8.6f, pz + 8.6f }) k.Block(wood, V(px, 0, z), V(26.4f, 0.2f, 0.25f)); foreach (float x in new[] { px - 13.1f, px + 13.1f }) k.Block(wood, V(x, 0, pz), V(0.25f, 0.2f, 17.4f));
                float tx = px - 7; foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) k.Cyl(sky, V(tx + a * 0.9f, 0, pz + c * 0.9f), 0.07f, 3.4f, 9); k.Box(wood, V(tx, 1.65f, pz), V(1.95f, 0.1f, 1.95f), 0, 0.5f, true, true); k.Cyl(red, V(tx, 3.35f, pz), 1.6f, 1.05f, 4, true, 0.5f, 0.03f); for (int i = 0; i < 6; i++) k.Tube(yellow, V(tx - 0.95f - (5 - i) * 0.1f, 0.25f + i * 0.27f, pz - 0.5f), V(tx - 0.95f - (5 - i) * 0.1f, 0.25f + i * 0.27f, pz + 0.5f), 0.035f, 7); foreach (int c in new[] { -1, 1 }) k.Tube(sky, V(tx - 1.5f, 0, pz + c * 0.5f), V(tx - 0.92f, 1.7f, pz + c * 0.5f), 0.045f, 7);
                for (int i = 0; i < 8; i++) { float a = i / 8f, b = (i + 1) / 8f; Vector3 S(float t, float o) => V(tx + 0.95f + t * 3.4f, 1.72f - 1.5f * (t * 0.8f + 0.2f * Mathf.Sin(t * Mathf.PI / 2)), pz + o); foreach (bool under in new[] { false, true }) if (under) k.Quad(yellow, S(a, 0.4f), S(a, -0.4f), S(b, -0.4f), S(b, 0.4f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(yellow, S(a, -0.4f), S(a, 0.4f), S(b, 0.4f), S(b, -0.4f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (int c in new[] { -1, 1 }) k.Tube(red, S(a, c * 0.4f) + Vector3.up * 0.1f, S(b, c * 0.4f) + Vector3.up * 0.1f, 0.06f, 7, false); } Solids.Add(new Rect(tx - 1, pz - 1, 2, 2)); Solids.Add(new Rect(tx + 1, pz - 0.45f, 3.4f, 0.9f));
                float sx = px + 6.5f; foreach (float x in new[] { sx - 3, sx + 3 }) foreach (int c in new[] { -1, 1 }) k.Tube(red, V(x, 0, pz - 3 + c * 1.1f), V(x, 2.6f, pz - 3), 0.055f, 8); k.Tube(red, V(sx - 3, 2.6f, pz - 3), V(sx + 3, 2.6f, pz - 3), 0.06f, 8); for (int i = 0; i < 4; i++) { float x = sx - 2.1f + i * 1.4f; foreach (int c in new[] { -1, 1 }) k.Tube(steel, V(x + c * 0.22f, 2.58f, pz - 3), V(x + c * 0.22f, 0.52f, pz - 3), 0.012f, 4, false); k.Box(Pt("#1D2024", 0.4f), V(x, 0.5f, pz - 3), V(0.5f, 0.04f, 0.2f), 0, 0.5f, true, true); }
                var dc = V(sx, 0, pz + 4); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Vector3 D(float q, float h) => dc + V(Mathf.Cos(q) * Mathf.Cos(h) * 1.9f, Mathf.Sin(h) * 1.7f, Mathf.Sin(q) * Mathf.Cos(h) * 1.9f); for (int j = 0; j < 4; j++) { float h0 = j * 0.393f, h1 = h0 + 0.393f; k.Tube(sky, D(a, h0), D(a, h1), 0.03f, 6, false); if (j > 0) k.Tube(yellow, D(a, h0), D(a + Mathf.PI / 4, h0), 0.03f, 6, false); } } Solids.Add(new Rect(dc.x - 1.5f, dc.z - 1.5f, 3, 3));
            }
            yield return null; for (int i = 0; i < 9; i++) { float x = x0 + 5 + i * 10.4f; if (Mathf.Abs(x - x0 - 46) < 3) continue; StreetTree(V(x, 0, 248.2f), i * 3 + 1); if (i > 4) StreetTree(V(x, 0, 257.5f), i * 5); } foreach (float x in new[] { x0 + 10, x0 + 34, x0 + 58, x0 + 82 }) GlobeLamp(k, V(x, 0, 251.2f), 3.9f);
            Sign(V(x0 + 70, 1.15f, 245.9f), 180, "PALISADES RECREATION CENTER", "#2B4F3A", 6.4f, 0.7f, root); k.Block(Sf("stone", "#B7A68A"), V(x0 + 70, 0, 246.1f), V(7, 1.7f, 0.36f)); Solids.Add(new Rect(x0 + 66.5f, 245.9f, 7, 0.4f));
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 6; i++) { float x = x0 + 8 + i * 15; Bench(p, x, 251.3f, 180); Bin(d, V(x + 1.8f, 0, 251.4f)); } for (int i = 0; i < 7; i++) Shrub(p, x0 + 67 + i, 245.5f, 0.32f, "5B8B45", i % 2 == 0 ? "#F0B03C" : "#E07FA0", i); });
            var close = CloseFrontsSteps(fronts, k, lit, "Recreation center"); while (close.MoveNext()) yield return null;
        }

        /// The park at the mouth of Temescal Canyon: live oaks and sycamores over a winding path, picnic tables, a trail sign.
        IEnumerator VillageParkSteps(Rect r, string name)
        {
            float x0 = r.xMin, x1 = r.xMax, Z0 = r.yMin, Z1 = r.yMax; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, Z0, x1, Z1)); var rng = new System.Random(9); var gravel = Sf("gravel", "#D4C4A4"); var wood = Sf("timber", "#7E5B3B"); float mx = (x0 + x1) / 2;
            k.Ground(Sf("grass", "#7E9C4C"), Rect.MinMaxRect(x0, Z0, x1, Z1), 0.012f); Vector3 P(float t) => V(mx + Mathf.Sin(t * 8.4f) * 22, 0.03f, Mathf.Lerp(Z0 + 2, Z1, t)); const int N = 70; for (int i = 0; i < N; i++) { Vector3 a = P(i / (float)N), b = P((i + 1f) / N), d = (b - a).normalized, w = V(d.z, 0, -d.x) * 1.15f; var c = (P((i + 1.6f) / N) - P((i + 0.6f) / N)).normalized; var v = V(c.z, 0, -c.x) * 1.15f; k.Quad(gravel, a - w, b - v, b + v, a + w, new Vector2(0, i), new Vector2(0, i + 1), new Vector2(1, i + 1), new Vector2(1, i)); }
            bool Free(float x, float z, float r) { for (int i = 0; i <= N; i++) { var q = P(i / (float)N); if ((q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < r * r) return false; } return true; }
            int wide = r.width * r.height > 25000 ? 2 : 1; var trunks = new List<Vector2>(); for (int i = 0; i < 90 * wide && trunks.Count < 26 * wide; i++) { float x = Mathf.Lerp(x0 + 4, x1 - 4, (float)rng.NextDouble()), z = Mathf.Lerp(Z0 + 4, Z1 - 5, (float)rng.NextDouble()); if (!Free(x, z, 3.2f) || wide == 2 && LegacyTaken(r, x, z)) continue; bool ok = true; foreach (var t in trunks) if ((t - new Vector2(x, z)).sqrMagnitude < 90) ok = false; if (!ok) continue; trunks.Add(new Vector2(x, z)); var go = new GameObject("Oak").transform; go.SetParent(root, false); go.localPosition = V(x, -0.2f, z); go.localRotation = Quaternion.Euler(0, rng.Next(360), 0); float size = 6 + (float)rng.NextDouble() * 3; Trees.Grow(go, trunks.Count % 4 == 0 ? Trees.Kind.Linden : Trees.Kind.Oak, V(size, size, size), rng.Next(99)); if (trunks.Count % 6 == 5) yield return null; }
            // Picnic tables beside the path, boulders and logs to sit on.
            var spots = new List<Vector3>(); for (int i = 0; i < 9; i++) { var q = P(0.08f + i * 0.1f); float side = i % 2 == 0 ? 4 : -4; var at = V(q.x + side, 0, q.z + 1); bool ok = Free(at.x, at.z, 2.4f); foreach (var t in trunks) if ((t - new Vector2(at.x, at.z)).sqrMagnitude < 5) ok = false; if (ok) spots.Add(at); }
            foreach (var at in spots) { k.Box(wood, at + Vector3.up * 0.75f, V(1.9f, 0.07f, 0.8f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(wood, at + V(0, 0.44f, e * 0.72f), V(1.9f, 0.06f, 0.28f), 0, 0.5f, true, true); foreach (int c in new[] { -1, 1 }) k.Tube(wood, at + V(c * 0.65f, 0, e * 0.75f), at + V(c * 0.65f, 0.74f, e * 0.2f), 0.045f, 6); k.Box(wood, at + V(e * 0.65f, 0.4f, 0), V(0.07f, 0.09f, 1.6f), 0, 0.5f, true, true); } Solids.Add(new Rect(at.x - 0.95f, at.z - 0.86f, 1.9f, 1.72f)); }
            for (int i = 0; i < 12; i++) { float x = Mathf.Lerp(x0 + 5, x1 - 5, (float)rng.NextDouble()), z = Mathf.Lerp(Z0 + 5, Z1 - 9, (float)rng.NextDouble()); if (Free(x, z, 2.6f) && !(wide == 2 && LegacyTaken(r, x, z))) Boulder(k, V(x, -0.1f, z), 0.6f + (float)rng.NextDouble() * 0.6f, 0.6f, i, "#A8977C"); }
            { var at = P(1); foreach (int e in new[] { -1, 1 }) k.Tube(wood, V(at.x + 4 + e * 2, 0, Z1 - 2), V(at.x + 4 + e * 2, 2.2f, Z1 - 2), 0.13f, 10); k.Box(wood, V(at.x + 4, 1.6f, Z1 - 2), V(4.4f, 0.95f, 0.14f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Sign(V(at.x + 4, 1.6f, Z1 - 2 + e * 0.08f), e > 0 ? 0 : 180, name, "#4A3524", 4.1f, 0.75f, root); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 40; i++) { var q = P(i / 40f); float e = i % 2 == 0 ? 1.9f : -1.9f; if (i % 5 == 0) Bench(p, q.x + e * 1.2f, q.z, e > 0 ? 270 : 90); else Shrub(p, q.x + e * (1 + i % 3 * 0.3f), q.z, 0.35f + i % 4 * 0.08f, i % 3 == 0 ? "7E9A56" : "6F8F4A", i % 4 == 0 ? "#F0B03C" : null, i); } });
            LawnLife(k, fronts, Rect.MinMaxRect(x0 + 2, Z0 + 2, x1 - 2, Z1 - 5), 0.02f, (x, z, q) => { if (!Free(x, z, 1.2f + q) || wide == 2 && LegacyTaken(r, x, z)) return false; foreach (var t in trunks) if ((t - new Vector2(x, z)).sqrMagnitude < (q + 0.5f) * (q + 0.5f)) return false; foreach (var t in spots) if ((t - V(x, 0, z)).sqrMagnitude < (q + 1) * (q + 1)) return false; return true; }, 40 + wide); yield return null;
            var close = CloseFrontsSteps(fronts, k, lit, "Canyon park"); while (close.MoveNext()) yield return null;
        }
    }

    public partial class Life
    {
        static void VillageWalks(System.Action<float, float, Vector3[]> walk)
        {
            const float Y = West.BluffY; Vector3 V(float x, float z) => new Vector3(x, Y, z); foreach (float z in new[] { 228.8f, 243.2f }) walk(0.5f, 3, new[] { V(-1140, z), V(-1450, z) }); walk(0.5f, 2, new[] { V(-1140, 332), V(-1450, 332) }); foreach (float z in new[] { 145.8f, 158.2f }) walk(0.2f, 0.7f, new[] { V(-1140, z), V(-1556, z) });
            foreach (float x in new[] { -1240f, -1350, -1460 }) foreach (int e in new[] { -1, 1 }) walk(0.4f, 1, new[] { V(x + e * 7, 100), V(x + e * 7, 326) }); walk(1.2f, 2, new[] { V(-1295, 246), V(-1295, 278) });
        }

        static (string name, float hour, bool up, Vector3 eye, Vector3 target, float fov)[] VillageViews() => new[]
        {
            ("1850-sunset-climb", 13f, false, V3(-1655, 1.7f, 246), V3(-1600, 6, 330), 66f), ("1851-sunset-village", 13f, false, V3(-1450, 1.7f, 336), V3(-1340, 4, 332), 66f), ("1852-antioch-street", 13f, false, V3(-1225, 1.7f, 240), V3(-1330, 5, 238), 66f), ("1853-swarthmore", 13f, false, V3(-1236, 1.7f, 196), V3(-1246, 5, 270), 68f),
            ("1854-village-gate", 13f, false, V3(-1295, 1.7f, 232), V3(-1295, 3.4f, 258), 68f), ("1855-village-green", 13f, false, V3(-1312, 1.7f, 264), V3(-1290, 2, 292), 72f), ("1856-green-arbor", 13f, false, V3(-1318, 1.7f, 262), V3(-1323, 2.2f, 290), 68f), ("1857-picture-house", 13f, false, V3(-1312, 1.7f, 233), V3(-1321, 6, 246), 72f),
            ("1858-recreation-center", 13f, false, V3(-1150, 1.7f, 249), V3(-1185, 1.5f, 285), 70f), ("1859-playground", 13f, false, V3(-1150, 1.7f, 258), V3(-1166, 1.2f, 272), 70f), ("1860-temescal-park", 13f, false, V3(-1512, 1.7f, 322), V3(-1520, 2, 280), 70f), ("1861-albright-homes", 13f, false, V3(-1270, 1.7f, 154), V3(-1310, 3, 146), 68f),
            ("1862-sunset-homes", 13f, false, V3(-1300, 1.7f, 334), V3(-1330, 3, 354), 68f), ("1863-market-lot", 13f, false, V3(-1440, 1.7f, 266), V3(-1405, 3, 292), 70f), ("1864-via-paz-to-sea", 13f, false, V3(-1350, 1.7f, 140), V3(-1350, 2, 40), 66f), ("1865-sunset-gate", 13f, false, V3(-1150, 1.7f, 342), V3(-1118, 2, 340), 68f),
            ("1866-village-from-above", 13f, true, V3(-1180, 120, 110), V3(-1330, 36, 260), 62f), ("1867-mesa-from-the-sea", 13f, true, V3(-1340, 95, -260), V3(-1340, 36, 200), 62f), ("1868-village-dusk", 19.3f, false, V3(-1225, 1.7f, 240), V3(-1330, 5, 238), 66f), ("1869-green-night", 21.5f, false, V3(-1312, 1.7f, 264), V3(-1290, 2, 292), 72f),
        };

        void VillageChecks(WestWalkTest walk)
        {
            const float Y = West.BluffY; WestRush(West.W(-1295, Y, 250)); walk("Antioch Street", 1, V3(-1140, Y, 229), V3(-1450, Y, 229)); walk("onto the green and round the fountain", 1, V3(-1295, Y, 240), V3(-1295, Y, 277), V3(-1286, Y, 288), V3(-1295, Y, 299)); walk("through to Sunset", 1, V3(-1295, Y, 299), V3(-1295, Y, 314), V3(-1246, Y, 314), V3(-1246, Y, 333));
            walk("Swarthmore to the bluffs", 1, V3(-1233, Y, 326), V3(-1233, Y, 74)); walk("recreation center", 1, V3(-1190, Y, 243), V3(-1185.3f, Y, 253), V3(-1160, Y, 253)); walk("onto the tennis courts", 1, V3(-1210.5f, Y, 253), V3(-1210.5f, Y, 270)); WestRush(West.W(-1512, Y, 260)); walk("Temescal park", 1, V3(-1513.2f, Y, 193.6f), V3(-1513.2f, Y, 196)); walk("Sunset sidewalk", 1, V3(-1550, Y, 331.6f), V3(-1140, Y, 331.6f));
        }
    }
}
