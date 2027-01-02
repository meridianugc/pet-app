using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Santa Monica goes on south: Pico and Ocean Park Boulevard, Main Street and 4th Street down Ocean Park's hill, Marine Street's
    /// houses halfway, then Venice as far as Lincoln Boulevard, and Marina del Rey with its basin full of yachts.
    /// Down the hill everything stands at the sea's height (Cell.Y = 0), up on it at the town's.
    public static partial class West
    {
        public const float PicoX = 140, ParkX = 290, MarineX = 381, HillTop = 312, HillFoot = 450, MainZ = 138, SixthZ = 390, WashX = 1075, MindX = 1290, ViaZ = 110, MarinaX1 = 1302, MarinaZ1 = 586;
        /// The water of the marina, its edges on the land's own grid.
        public static readonly Rect Basin = Rect.MinMaxRect(1112, 143, 1256, 353);
        public static Road Main, FourthHill, LincolnHill, Marine; static int marinaCells = 1 << 30;

        /// How high the streets down the hill lie at x: a steady grade with a rounded top and foot.
        public static float DownY(float x)
        {
            float t = (x - HillTop) / (HillFoot - HillTop); const float E = 0.1f; if (t <= -E) return TownY; if (t >= 1 + E) return 0;
            float u = t < E ? (t + E) * (t + E) / (4 * E) : t > 1 - E ? 1 - (1 + E - t) * (1 + E - t) / (4 * E) : t; return TownY * (1 - u);
        }
        /// Level steps down the hill between its streets: gardens at the top, Marine Street's row halfway, Venice at the bottom.
        static float Terrace(float x) => x < 348 ? Mathf.Lerp(TownY, TownY / 2, Smooth(335, 349, x)) : x < 434 ? Mathf.Lerp(TownY / 2, 0, Smooth(421, 434, x)) : 0;

        /// The land south of Pico: the town's level, the hill, and the flats.
        static float OceanPark(float x, float z, float h)
        {
            if (x < 104 || x > 480 || z < 78 || z > 548) return h; if (x < HillTop && z > 385) return h; float on = Smooth(78, 126, z) * (1 - Smooth(502, 548, z)); if (on <= 0) return h;
            float y = z < 147 ? DownY(x) : Terrace(x); return x < 180 ? h : Mathf.Lerp(h, y, on);
        }
        /// Streets and blocks laid right over the land, which lies a little lower under them.
        public static bool InOceanPark(float x, float z) => x > (z < 147 ? 109 : 107) && x < 301 && z > 116 && z < 478 || x > 454 && x < MarinaX1 - 3 && z > 172 && z < MarinaZ1 - 1 && !(x > 908 && x < 1063 && z < 243) || x > 1064 && x < MarinaX1 - 3 && z > 16 && z < 173;
        public static bool OnOceanHill(float x, float z) => x >= 290 && x < 482 && z > 78 && z < 505;
        public static bool InBasin(float x, float z) => x > Basin.xMin && x < Basin.xMax && z > Basin.yMin && z < Basin.yMax;

        static Road FlatStreet(string name, float half, float walk, bool main, bool inland, float at, float from, float to, float y, params float[] cross)
        {
            var r = new Road { Name = name, Half = half, Walk = walk, Lanes = half >= 8 ? 4 : 2, Main = main, Flat = true, City = true, Rise = inland ? 0.03f : 0.018f }; var l = new List<float> { from, to }; foreach (float q in cross) if (q > Mathf.Min(from, to) + 0.5f && q < Mathf.Max(from, to) - 0.5f) l.Add(q);
            l.Sort(); if (to < from) l.Reverse(); foreach (float q in l) r.P.Add(inland ? new Vector3(at, y, q) : new Vector3(q, y, at)); Close(r); LaRoads.Add(r); return r;
        }
        /// A street down the hill, from its foot at x = 480 up to x1.
        static Road HillStreet(string name, float half, float walk, int lanes, bool main, float x1, System.Func<float, float> z)
        {
            var k = new List<Vector3>(); for (float x = 480; x > x1 + 1; x -= 10) k.Add(new Vector3(x, DownY(x), z(x))); k.Add(new Vector3(x1, DownY(x1), z(x1))); var r = Lay(name, half, walk, lanes, main, k.ToArray()); r.City = true; return r;
        }

        static void PlanMarinaRoads()
        {
            const float T = TownY; var vx = new List<float> { WashX, MindX }; foreach (var (_, x, _) in VeniceStreets) vx.Add(x); var ux = new[] { PicoX, ParkX }; var hz = new[] { MainZ, ThirdZ, 292f, 370 }; var fz = new[] { 21.5f, 64, ViaZ, 144, 292, SixthZ, LincolnZ };
            void Join(Road a, Road b) { a.Next = b; b.Prev = a; }
            // Up on the hill. The streets of the town go on to Ocean Park Boulevard.
            var pico = FlatStreet("Pico Blvd", 8, 4, true, true, PicoX, MainZ, LincolnZ, T, hz); Join(pico, Roads.Find(r => r.Name == "Pico Blvd" && r != pico && Mathf.Abs(r.P[0].x - PicoX) < 1)); var park = FlatStreet("Ocean Park Blvd", 8, 4, true, true, ParkX, MainZ, LincolnZ, T, hz); var wash = Roads.Find(r => r.Name == "Washington Blvd" && Mathf.Abs(r.P[0].x - ParkX) < 1); if (wash != null) Join(park, wash);
            Join(FlatStreet("3rd St", 6, 3, false, false, ThirdZ, ParkX, 100, T, ux), ThirdSouth); Join(FlatStreet("5th St", 6, 3, false, false, 370, ParkX, 100, T, ux), Fifth);
            // Down it: Main Street into Abbot Kinney, 4th Street, Lincoln.
            Main = HillStreet("Main St", 6, 3, 2, true, 100, x => Mathf.Lerp(MainZ, 144, Smooth(320, 440, x))); Join(Abbot, Main); Join(Main, Second);
            FourthHill = HillStreet("4th St", 7, 3, 2, false, 100, x => 292); var fourth = FlatStreet("4th Ave", 7, 3, false, false, 292, WashX, 480, 0, vx.ToArray()); Join(fourth, FourthHill); Join(FourthHill, Fourth);
            LincolnHill = HillStreet("Lincoln Blvd", 8, 3, 4, true, ParkX, x => LincolnZ); var lincoln = FlatStreet("Lincoln Blvd", 8, 3, true, false, LincolnZ, MindX, 480, 0, vx.ToArray()); Join(lincoln, LincolnHill); var old = LaRoads.Find(r => r.Name == "Lincoln Blvd" && r != lincoln); if (old != null) Join(LincolnHill, old);
            Marine = Lay("Marine St", 5, 2, 2, false, new Vector3(MarineX, T / 2, 141), new Vector3(MarineX, T / 2, 300), new Vector3(MarineX, T / 2, LincolnZ)); Marine.City = true; Marine.Onto = new[] { Main, FourthHill, LincolnHill };
            // Venice's own streets run on to Lincoln.
            foreach (var (name, x, half) in VeniceStreets) { var r = Roads.Find(q => q.Name == name && Mathf.Abs(q.P[0].x - x) < 1 && q.Flat); r.P.Clear(); foreach (float z in new[] { 21.5f, 64, 144, VeniceBack, 292, SixthZ, LincolnZ }) r.P.Add(new Vector3(x, 0, z)); Close(r); r.City = true; r.Rise = 0.03f; LaRoads.Add(r); }
            FlatStreet("6th Ave", 6, 3, false, false, SixthZ, WashX, 520, 0, vx.ToArray()); var dell = Dell; dell.P.Add(new Vector3(DellX, 0, 266)); dell.P.Add(new Vector3(DellX, 0, 292)); Close(dell);
            // The marina: Washington Boulevard from the beach, and the loop round the water.
            FlatStreet("Washington Blvd", 8, 4, true, true, WashX, 9, LincolnZ, 0, fz); var admiral = FlatStreet("Admiralty Way", 8, 4, true, false, SixthZ, MindX, WashX, 0, vx.ToArray()); FlatStreet("Via Marina", 6, 3, false, false, ViaZ, MindX, WashX, 0, vx.ToArray()); FlatStreet("Mindanao Way", 6, 3, false, true, MindX, ViaZ, LincolnZ, 0, fz);
            // Pacific Avenue and Speedway end at it.
            foreach (var r in new[] { Pacific, Speedway }) { r.P.Insert(0, new Vector3(WashX, 0, r.P[0].z)); Close(r); }
        }

        /// The blocks, after all the others so that those keep their numbers.
        static void PlanMarinaCells()
        {
            southCells = 1 << 30; marinaCells = Cells.Count; const float T = TownY;
            Cell Add(float x0, float z0, float x1, float z1, float y, Lot kind, int least, int most, bool busy, float wx0, float wx1, float wz0, float wz1) { var c = new Cell { N = Cells.Count, R = Rect.MinMaxRect(x0, z0, x1, z1), Kind = kind, Least = least, Most = most, Busy = busy, Y = y, X0 = wx0, X1 = wx1, Z0 = wz0, Z1 = wz1, Late = true }; Cells.Add(c); return c; }
            void Strip(float x0, float z0, float x1, float z1, float y, int side, int most, float walk, bool low, bool high) { var c = Add(x0, z0, x1, z1, y, Lot.Strip, 1, most, true, side == 4 ? walk : 0, side == 8 ? walk : 0, side == 1 ? walk : 0, side == 2 ? walk : 0); c.Side = side | (side > 2 ? (low ? 1 : 0) | (high ? 2 : 0) : (low ? 4 : 0) | (high ? 8 : 0)); }
            // Along Pico, behind the last blocks of the town, and the shops on Main Street over the highway's tunnel.
            foreach (var (a, b) in new[] { (147f, 205f), (223, 282), (302, 361), (379, 479) }) Strip(106, a, 128, b, T, 8, 3, 4, true, true); Strip(108, 115, 278, 129, T, 2, 3, 3, false, true);
            // Between Pico and Ocean Park Boulevard.
            foreach (var (a, b, kind, most) in new[] { (147f, 205f, Lot.Shops, 3), (223, 282, Lot.Homes, 1), (302, 361, Lot.Flats, 3), (379, 479, Lot.Shops, 3) }) Add(152, a, 278, b, T, kind, kind == Lot.Flats ? 2 : 1, most, kind != Lot.Homes, 4, 4, 3, 3);
            // Venice, from Abbot Kinney's back gardens to Lincoln and the row beyond it.
            Add(453, 171, 511, 282, 0, Lot.Flats, 2, 3, true, 0, 3, 0, 3); Add(453, 302, 511, 479, 0, Lot.Arts, 1, 3, true, 0, 3, 3, 3); Add(453, 501, 511, MarinaZ1, 0, Lot.Shops, 1, 2, false, 0, 3, 3, 0);
            var v = VeniceStreets; for (int i = 0; i < 5; i++)
            {
                float a = v[i].x + v[i].half + 3, b = i < 4 ? v[i + 1].x - v[i + 1].half - 3 : WashX - 12, w1 = i < 4 ? 3 : 4; bool canals = i == 4;
                if (!canals) Add(a, 171, b, 282, 0, i == 0 ? Lot.Arts : i == 2 ? Lot.Mid : Lot.Flats, i == 0 ? 1 : 2, i == 2 ? 4 : 3, true, 3, w1, 0, 3); else { Strip(a + 1, 242, DellX - 5, 282, 0, 2, 3, 3, true, true); Strip(DellX + 5, 242, b, 282, 0, 2, 3, 3, true, true); }
                Add(a, 302, b, 381, 0, i == 1 || i == 3 ? Lot.Homes : canals ? Lot.Shops : Lot.Flats, i == 1 || i == 3 ? 1 : 2, i == 1 || i == 3 ? 1 : 3, i != 1 && i != 3, 3, w1, 3, 3);
                Add(a, 399, b, 479, 0, i == 2 ? Lot.Mid : Lot.Shops, i == 2 ? 2 : 1, i == 2 ? 5 : 3, true, 3, w1, 3, 3); Add(a, 501, b, MarinaZ1, 0, i % 2 == 0 ? Lot.Mid : Lot.Shops, i % 2 == 0 ? 2 : 1, i % 2 == 0 ? 4 : 2, i % 2 == 1, 3, 3, 3, 0);
            }
            Add(WashX + 10.5f, 501, MarinaX1 - 1, MarinaZ1, 0, Lot.Mid, 2, 5, true, 0, 0, 3, 0);
            // Marina del Rey: apartments toward the beach, the basin, shops and offices behind.
            float m = (WashX + 12 + MindX - 9) / 2; foreach (var (a, b, w0, w1) in new[] { (WashX + 12, m - 6, 4f, 0f), (m + 6, MarinaX1 - 1, 0, 0) }) Add(a, 15, b, ViaZ - 9, 0, Lot.Mid, 4, 9, true, w0, w1, 0, 3);
            var basin = Add(WashX + 12, ViaZ + 9, MindX - 9, SixthZ - 12, 0, Lot.Keep, 2, 5, true, 4, 3, 3, 4); basin.Name = "Marina del Rey";
            Add(WashX + 12, SixthZ + 12, m - 5, LincolnZ - 11, 0, Lot.Shops, 1, 3, true, 4, 0, 4, 3); Add(m + 5, SixthZ + 12, MindX - 9, LincolnZ - 11, 0, Lot.Tall, 12, 18, true, 0, 3, 4, 3);
        }

        /// The houses: on Ocean Park Boulevard's low side and on Marine Street, each on its level step, and the cottages of Venice.
        static void PlanMarinaHomes()
        {
            const float Gap = 4.4f; int n = 0; foreach (var h in Homes) n = Mathf.Max(n, h.N); void Add(float x, float z, float turn, float y) => Homes.Add(new Home { At = new Vector3(x, y, z), Turn = turn, Gap = Gap, N = ++n, Village = true, City = true });
            foreach (var (z0, z1, m) in new[] { (157f, 274f, 4), (311, 471, 6) }) for (int i = 0; i < m; i++) { float z = Mathf.Lerp(z0, z1, (i + 0.5f) / m); Add(ParkX + 12 + Gap, z, -90, TownY); Add(MarineX + 7 + Gap, z, -90, TownY / 2); }
            for (int i = marinaCells; i < Mathf.Min(southCells, Cells.Count); i++) { var c = Cells[i]; if (c.Kind != Lot.Homes) continue; bool two = c.R.height > 66; int m = Mathf.FloorToInt(c.R.width / 23.4f); float u = c.R.width / m; for (int j = 0; j < m; j++) { float x = c.R.xMin + (j + 0.5f) * u; if (two && c.Z0 > 0) Add(x, c.R.yMin + Gap, 180, c.Y); Add(x, c.R.yMax - Gap, 0, c.Y); } }
        }

        static void PlanMarinaEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float X = MarinaX1, Z = MarinaZ1 + 1;
            // Behind Main Street's shops, over the tunnel's mouth, and the top of the park.
            add(Rim.Wall, null, V(106, 78), V(106, 114), V(279, 114), V(279, 77.6f)); add(Rim.Wall, null, V(478, 77.6f), V(478, 133));
            // East of Lincoln, from the back gardens of Ocean Park round the marina to the sand.
            add(Rim.Wall, null, V(341, 504), V(452, 504), V(452, Z), V(WashX - 10, Z)); add(Rim.Wall, null, V(WashX + 10, Z), V(X, Z), V(X, 0)); add(Rim.Low, null, V(X, 0), V(X, -14.5f)); add(Rim.Rocks, null, V(X, -14.5f), V(X, -152));
        }
        static void PlanMarina(Abroad.Land l)
        {
            l.Water.Add(W(Basin)); foreach (var d in Docks()) l.Dry.Add(W(d)); PlanFishPier(l);
        }
        /// The docks: three long ones out from the south quay... with fingers between the boats.
        public static IEnumerable<Rect> Docks()
        {
            for (int i = 0; i < 4; i++) { float x = Basin.xMin + 22 + i * 33.4f; yield return Rect.MinMaxRect(x - 1.3f, Basin.yMin - 1, x + 1.3f, Basin.yMax - 34); for (float z = Basin.yMin + 17; z < Basin.yMax - 36; z += 15) yield return Rect.MinMaxRect(x - 11, z - 0.6f, x + 11, z + 0.6f); }
        }

        static void PlanMarinaMap(System.Action<string, int, float, float, float, float> M)
        {
            PlanFishMap(M); M("#C9CFA8", 0, 1190, -900, 1500, 4100); M("#6FA8BC", 0, 1190, -1900, 1500, SeaEdge); M("#EFDDB0", 1, 1190, SeaEdge, 1500, -13); M("#D9D3C6", 1, 104, 114, 341, 500); M("#9BB77C", 1, 302, 78, 452, 500); M("#D9D3C6", 1, 452, -14, MarinaX1, MarinaZ1); M("#6FA8BC", 3, Basin.xMin, Basin.yMin, Basin.xMax, Basin.yMax); foreach (var d in Docks()) if (d.width < 3) M("#E4DCCB", 4, d.xMin, d.yMin, d.xMax, d.yMax);
        }
    }

    public partial class Town
    {
        void PlanMarinaSights()
        {
            var r = West.Cells.Find(c => c.Name == "Marina del Rey").R; Put("Marina del Rey", r.xMin, r.yMin, r.xMax, r.yMax, 900, 0, t => t.MarinaSteps(r)).Hi = 1e5f;
            for (int i = 0; i < 3; i++) { float x0 = West.WashX - 13 + i * 80; int n = 9 + i; Put("Ocean Front Walk " + n, x0, -15, x0 + 80, 15, 300, 0, t => t.VeniceWalkSteps(n, x0, x0 + 80)).Hi = 1e5f; }
            { var p = Put("Venice Fishing Pier", West.FishX - West.FishR, West.FishZ - West.FishR, West.FishX + West.FishR, West.FishMouth, 800, 0, t => t.FishPierSteps()); p.Hi = 1e5f; p.Lo = -3; }
            Put("Ocean View Park", 302, 76, 478, 132, 320, 0, t => t.OceanViewParkSteps()).Hi = 1e5f; Put("Ocean Park hill", 302, 147, 452, 480, 300, 0, t => t.OceanHillSteps()).Hi = 1e5f;
        }

        /// The basin: quays, docks with a hundred yachts, a promenade under palms, and the fishing village with its lighthouse.
        IEnumerator MarinaSteps(Rect r)
        {
            const float Low = -0.9f; var b = West.Basin; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = WestPick; var quay = Sf("concrete", "#B9AF9C"); var cap = Sf("concrete", "#DDD4C2"); var walk = Sf("slabs", "#D2C8B4"); var plank = Sf("timber", "#B49A78"); var white = Pt("#F4F6F7", 0.5f); var lawn = Sf("grass", "#7B9E4B");
            k.Quad(WestCanal, V(b.xMin, Low, b.yMin), V(b.xMin, Low, b.yMax), V(b.xMax, Low, b.yMax), V(b.xMax, Low, b.yMin), new Vector2(b.xMin, b.yMin) / 6, new Vector2(b.xMin, b.yMax) / 6, new Vector2(b.xMax, b.yMax) / 6, new Vector2(b.xMax, b.yMin) / 6);
            // Lawn all round, the promenade along the water, the quay's wall and its cap.
            void Frame(Material m, Rect o, Rect i, float y) { k.Ground(m, Rect.MinMaxRect(o.xMin, o.yMin, o.xMax, i.yMin), y); k.Ground(m, Rect.MinMaxRect(o.xMin, i.yMax, o.xMax, o.yMax), y); k.Ground(m, Rect.MinMaxRect(o.xMin, i.yMin, i.xMin, i.yMax), y); k.Ground(m, Rect.MinMaxRect(i.xMax, i.yMin, o.xMax, i.yMax), y); } Rect Out(Rect q, float d) => Rect.MinMaxRect(q.xMin - d, q.yMin - d, q.xMax + d, q.yMax + d);
            float m = r.center.x; foreach (var g in new[] { Rect.MinMaxRect(m - 6.5f, 15, m + 6.5f, 101), Rect.MinMaxRect(m - 5.5f, 402, m + 5.5f, 479) }) k.Ground(walk, g, 0.02f); Frame(lawn, r, b, 0.01f); Frame(walk, Out(b, 6), b, 0.03f); yield return null;
            foreach (var (x, z, w, d) in new[] { (b.center.x, b.yMin - 0.2f, b.width + 0.8f, 0.4f), (b.center.x, b.yMax + 0.2f, b.width + 0.8f, 0.4f), (b.xMin - 0.2f, b.center.y, 0.4f, b.height), (b.xMax + 0.2f, b.center.y, 0.4f, b.height) }) { k.Box(quay, V(x, -0.95f, z), V(w, 1.96f, d)); k.Box(cap, V(x, 0.07f, z), V(w + 0.1f, 0.1f, d + 0.1f)); }
            // Docks level with the quay, on white piles; a gate post and a lamp at each.
            int n = 0; foreach (var d in West.Docks()) { k.Box(plank, V(d.center.x, -0.06f, d.center.y), V(d.width, 0.14f, d.height)); k.Box(white, V(d.center.x, -0.2f, d.center.y), V(d.width * 0.96f, 0.16f, d.height * 0.98f)); if (d.width > 5) foreach (int e in new[] { -1, 1 }) k.Cyl(white, V(d.center.x + e * 10.6f, -2, d.center.y + 0.85f), 0.2f, 4, 8); else for (float z = d.yMin + 12; z < d.yMax; z += 30) GlobeLamp(k, V(d.center.x + 1, 0, z), 2.6f); if (++n % 6 == 0) yield return null; }
            // A boat in most berths: sailing yachts and white motor yachts, bows to the dock.
            int s = 0; for (int i = 0; i < 4; i++) { var one = new Kit { Chart = true }; float x = b.xMin + 22 + i * 33.4f; for (float z = b.yMin + 9; z < b.yMax - 38; z += 15) foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 2; j++) { s++; if ((s * 7 + i) % 9 == 0) continue; var at = V(x + e * 6.4f, Low, z + (j == 0 ? -2.9f : 2.9f)); bool motor = (s * 5 + i) % 3 == 0; if (motor) EuroMotorYacht(one, at, -e * 90, 9 + s % 2, s % 5 == 0 ? "#2B3E5C" : "#F4F6F7"); else EuroYacht(one, at, -e * 90, false); if (Pace.Long) yield return null; } var moored = one.BuildSteps(root, "Yachts", true, true); while (moored.MoveNext()) yield return null; }
            // Two big ones along the east quay, past the docks.
            EuroMotorYacht(k, V(b.center.x - 32, Low, b.yMax - 9), 90, 30); EuroMotorYacht(k, V(b.center.x + 28, Low, b.yMax - 9), 90, 36, "#E9EDF0"); yield return null;
            // Palms, lamps and benches along the water.
            var pen = PenAt(k, Vector3.zero); var ring = Out(b, 7.2f); for (int e = 0; e < 4; e++) { bool along = e < 2; float a = along ? ring.xMin : ring.yMin, c = along ? ring.xMax : ring.yMax; int q = 0; for (float t = a + 5; t < c - 3; t += 9, q++) { var at = along ? V(t, 0, e == 0 ? ring.yMin : ring.yMax) : V(e == 2 ? ring.xMin : ring.xMax, 0, t); if (q % 3 == 0) Palm(at, 10 + q % 4); else if (q % 3 == 1) GlobeLamp(k, at, 3.6f); else Bench(pen, at.x, at.z, along ? e == 0 ? 0 : 180 : e == 2 ? 90 : 270); } yield return null; }
            // The fishing village: cottages in shore colors round a red and white lighthouse, on the north bank.
            string[] tint = { "#A9C7CF", "#E9D9A8", "#D98B72", "#F2F0E8", "#9DB59A", "#C9B4D0" }; for (int i = 0; i < 9; i++) { float z = r.yMin + 30 + i * 24; if (i == 4) continue; CityBuilding(k, fronts, new Rect(r.xMin, z - 9, 13, 18), 9 + i % 3, 1 + i % 2, 4, 0, 7400 + i * 7); yield return null; }
            { var at = V(r.xMin + 10, 0, r.yMin + 126); var red = Pt("#C8382C", 0.4f); k.Cyl(Sf("stone", "#B7A68A"), at, 3.6f, 1, 20); for (int i = 0; i < 6; i++) k.Cyl(i % 2 == 0 ? white : red, at + Vector3.up * (1 + i * 2.2f), 2.6f - i * 0.2f, 2.2f, 20, true, 0.5f, 2.4f - i * 0.2f); k.Cyl(Pt("#26282B", 0.4f), at + Vector3.up * 14.2f, 2, 0.25f, 20); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE6A8")), at + Vector3.up * 14.5f, 0.9f, 1.5f, 12); k.Cyl(FarPane, at + Vector3.up * 14.45f, 1.15f, 1.6f, 12); k.Cyl(red, at + Vector3.up * 16, 1.5f, 1.3f, 16, true, 0.5f, 0.1f); Spot(at, 3.6f); }
            var fill = Dress(k, lit, fronts, Rect.MinMaxRect(b.xMax + 8, r.yMin + 2, r.xMax - 1, r.yMax - 2), Fill.Garden, 23, "#2F5E8A", 10, 2.2f, p => false); while (fill.MoveNext()) yield return null;
            var done = Done(k, lit, fronts, "Marina"); while (done.MoveNext()) yield return null;
        }

        /// Ocean View Park: the green hillside between Neilson Way and Main Street.
        IEnumerator OceanViewParkSteps()
        {
            var k = new Kit { Chart = true }; var path = Sf("gravel", "#CDBB98"); Vector3 G(float x, float z, float up = 0) => V(x, West.Ground(x, z) + up, z);
            // A path winding down through it.
            float Mid(float x) => 103 + Mathf.Sin(x * 0.05f) * 9; for (float x = 306; x < 470; x += 2) { float z0 = Mid(x), z1 = Mid(x + 2); k.Quad(path, G(x, z0 - 1.3f, 0.05f), G(x, z0 + 1.3f, 0.05f), G(x + 2, z1 + 1.3f, 0.05f), G(x + 2, z1 - 1.3f, 0.05f), new Vector2(x, 0) / 2, new Vector2(x, 2.6f) / 2, new Vector2(x + 2, 2.6f) / 2, new Vector2(x + 2, 0) / 2); if (Pace.Long) yield return null; }
            for (int i = 0; i < 16; i++) { float x = 312 + i * 10, z = Mid(x) + (i % 2 == 0 ? 8 + i % 3 * 2 : -8 - i % 3 * 2); if (i % 4 == 3) { Palm(G(x, z), 11 + i % 3); } else StreetTree(G(x, z), 900 + i); if (i % 4 == 1) { var g = G(x + 4, Mid(x + 4) + 2.3f); Bench(PenAt(k, V(0, g.y, 0)), g.x, g.z, 180); }; if (i % 4 == 2) GlobeLamp(k, G(x + 3, Mid(x + 3) - 2.2f), 3.4f); yield return null; }
            var steps = k.BuildSteps(root, "Ocean View Park", true, true); while (steps.MoveNext()) yield return null;
        }

        /// What grows on the banks between the houses of the hill.
        IEnumerator OceanHillSteps()
        {
            var k = new Kit { Chart = true }; var pen = PenAt(k, Vector3.zero); Vector3 G(float x, float z) => V(x, West.Ground(x, z), z); int n = 0;
            foreach (var (z0, z1) in new[] { (154f, 278f), (308, 474) }) foreach (float x in new[] { 342f, 360, 428, 443 }) for (float z = z0 + (n % 3) * 3; z < z1; z += 13, n++) { if (n % 3 == 0) Palm(G(x, z), 9 + n % 4); else StreetTree(G(x + n % 2, z), 700 + n); var g = G(x + 3, z + 5); Shrub(pen, g.x, g.z, 0.7f, n % 2 == 0 ? "4C7D3A" : "5B8B45", new[] { "#C2567E", "#E3A13C", "#F4F1E8" }[n % 3], n, 0.9f); yield return null; }
            var steps = k.BuildSteps(root, "Ocean Park hill", true, true); while (steps.MoveNext()) yield return null;
        }
    }
}
