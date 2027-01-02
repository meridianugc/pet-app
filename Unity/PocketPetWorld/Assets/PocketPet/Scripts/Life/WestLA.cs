using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Los Angeles: the flat city between Santa Monica and the river, from Lincoln Boulevard to the Arts District. Its boulevards run
    /// inland (along z) in their real order from Adams up to Franklin, its avenues cross them. Santa Monica Boulevard and Sunset cut
    /// across the grid at a slant, as they do. A block (Cell) is what lies between four streets; what stands on it depends on where
    /// it is. This file says where everything goes, WestLABlocks.cs builds it, the landmarks are in files of their own.
    public static partial class West
    {
        public const float LincolnZ = 490, LaZ0 = 1030, LaZ1 = 3780, LaSouth = 481, LaBack = -748, LaHills = -1104, LaTop = -1344, LaRiver = 3796;
        /// The boulevards by x: west of Sepulveda they are Santa Monica's streets going on, east of it the city's own.
        public static readonly float[] LaWX = { 290, 140, 0, -100, -200, -300, -400, -500, -600, -700 }, LaWZ = { LincolnZ, 625, 760, 895, LaZ0 };
        public static readonly float[] LaX = { 430, 290, 140, 0, -135, -265, -400, -530, -660, -790, -920, -1050, -1180, -1290 };
        public static readonly float[] LaZ = { LaZ0, 1140, 1280, 1430, 1570, 1680, 1800, 1940, 2080, 2220, 2360, 2500, 2640, 2780, 2920, 3050, 3210, 3330, 3440, 3550, 3670, LaZ1 };
        /// Where the freeways stand over the city: the 10 along x, the 405 and the 110 along z.
        public const float TenX = 215, FourOhFiveZ = 1085, OneTenZ = 3130;

        public enum Lot { Homes, Flats, Shops, Mid, Tall, Under, Arts, Keep, Desert, Range, Vic, Alpine, Strip }
        public class Cell
        {
            public Rect R;                      // between the sidewalks
            public Lot Kind; public int N, Least, Most; public string Name;   // Name: what a Keep block is
            public bool Busy, Valley, Late;           // shops on its boulevards; over the hills
            public float Y = TownY; public int Side;      // how high it lies; Strip: the side its shops look to, and its open ends
            public float X0, X1, Z0, Z1;        // how wide the sidewalk is on each side
            public Vector2 Mid => R.center; public bool Green => Kind == Lot.Homes || Name != null && (Name.Contains("Park") || Name.Contains("golf") || Name.Contains("campus"));
        }
        public static readonly List<Cell> Cells = new List<Cell>();
        public static readonly List<Road> LaRoads = new List<Road>();
        public static Road MonicaSlant, SunsetSlant;
        static readonly List<Rect> laFlat = new List<Rect> { Rect.MinMaxRect(LaBack, 385, 341, 1040), Rect.MinMaxRect(LaHills, 1010, LaSouth, 3960), Rect.MinMaxRect(LaTop, 2060, -1000, 2940), Rect.MinMaxRect(-70, 3950, 70, 4200), Rect.MinMaxRect(EaX0 - 8, 3886, EaX1 + 8, EaEnd + 6) };

        /// Inside the city's flat ground, or within pad metres of it.
        public static bool InLA(float x, float z, float pad = 0)
        {
            if (z < InlandEnd - pad) return false; if (x > 453 - pad && x < MarinaX1 + pad) return z < MarinaZ1 + pad || InSouthBay(x, z, pad); if (x < -1600) return InValleyLA(x, z, pad); foreach (var r in laFlat) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true; return false;
        }
        /// The city lies as level as Santa Monica; the hills begin gently behind it, and the river runs in its concrete bed.
        static float LaGround(float x, float z, float h)
        {
            if (z < 385 || x < -1900 || x > 1100) return h; float w = 0;
            for (int i = 0; i < laFlat.Count; i++) { var r = laFlat[i]; float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0); w = Mathf.Max(w, 1 - Smooth(0, i == 0 ? 40 : 430, Mathf.Sqrt(dx * dx + dz * dz))); }
            h = Mathf.Lerp(h, TownY, w); if (x > -800 && z > 3806 && z < 3882) h = Mathf.Min(h, TownY - 6.5f * Mathf.Min(Smooth(3806, 3816, z), 1 - Smooth(3872, 3882, z))); return h;
        }

        static Road LaStreet(string name, float half, float walk, int lanes, bool main, bool inland, Vector3 a, Vector3 b)
        {
            var r = new Road { Name = name, Half = half, Walk = walk, Lanes = lanes, Main = main, Flat = true, City = true, Rise = inland ? 0.03f : 0.018f };
            // Straight, with a point wherever another street could cross it.
            float from = inland ? a.z : a.x, to = inland ? b.z : b.x; var at = new List<float> { from }; foreach (float q in inland ? LaZ : LaX) at.Add(q); foreach (float q in inland ? LaWZ : LaWX) at.Add(q); if (b.z > TxFrom) { foreach (float q in inland ? TxCrossZ : TxCrossX) at.Add(q); foreach (float q in inland ? MtCrossZ : MtCrossX) at.Add(q); } if (a.x < -1700 && a.x > DzFrom) { foreach (float q in inland ? VaZ : VaX) at.Add(q); foreach (float q in inland ? BuZ : FootX) at.Add(q); foreach (float q in FootZ) if (inland) at.Add(q); } if (a.x < DzFrom) { foreach (float q in inland ? PalmZ : PalmX) at.Add(q); foreach (float q in inland ? LancZ : LancX) at.Add(q); foreach (float q in inland ? new[] { 2700f, 3300 } : new[] { -4150f, -4600 }) at.Add(q); }
            bool up = to > from; at.RemoveAll(q => up ? q < from || q > to : q > from || q < to); at.Add(to); at.Sort(); if (!up) at.Reverse(); float last = float.NaN;
            foreach (float q in at) { if (!float.IsNaN(last) && Mathf.Abs(q - last) < 0.5f) continue; last = q; r.P.Add(inland ? new Vector3(a.x, TownY, q) : new Vector3(q, TownY, a.z)); }
            Close(r); LaRoads.Add(r); return r;
        }

        static void PlanLaRoads()
        {
            // name, x, from z, to z, half the asphalt, big
            foreach (var (name, x, z0, z1, half, main) in new[]
            {
                ("Adams Blvd", 430f, LaZ0, LaZ1, 7f, false), ("Washington Blvd", 290f, LincolnZ, LaZ1, 8f, true), ("Pico Blvd", 140f, LincolnZ, LaZ1, 8f, true), ("Olympic Blvd", 0f, LincolnZ, LaZ1, 9f, true), ("8th St", -135f, LaZ0, LaZ1, 6.5f, false), ("7th St", -265f, LaZ0, LaZ1, 7f, false),
                ("Broadway", -100f, LincolnZ, LaZ0, 6f, false), ("Santa Monica Blvd", -200f, LincolnZ, LaZ0, 8f, true), ("Arizona Ave", -300f, LincolnZ, LaZ0, 6f, false), ("Wilshire Blvd", -400f, LincolnZ, LaZ1, 9f, true), ("California Ave", -500f, LincolnZ, LaZ0, 6f, false), ("Washington Ave", -600f, LincolnZ, LaZ0, 6f, false), ("Idaho Ave", -700f, LincolnZ, LaZ0, 6f, false),
                ("3rd St", -530f, 1570f, LaZ1, 7f, false), ("Beverly Blvd", -660f, 1570f, 3210f, 8f, true), ("Cesar E Chavez Ave", -660f, 3210f, LaZ1, 8f, true), ("Melrose Ave", -790f, 1800f, 2920f, 7f, true), ("Santa Monica Blvd", -920f, 1800f, 2920f, 8f, true), ("Sunset Blvd", -1050f, LaZ0, 2890f, 8f, true), ("Hollywood Blvd", -1180f, 2080f, 2920f, 8.5f, true), ("Franklin Ave", -1290f, 2080f, 2920f, 6f, false),
            }) LaStreet(name, half, half >= 8 ? 4 : 3, half >= 8 ? 4 : 2, main, true, new Vector3(x, TownY, z0), new Vector3(x, TownY, z1));
            Road Named(string n, float x) => LaRoads.Find(r => r.Name == n && Mathf.Abs(r.P[0].x - x) < 1);
            var sunset = Named("Sunset Blvd", -1050); var chavez = Named("Cesar E Chavez Ave", -660); var monica = Named("Santa Monica Blvd", -920); var west = Named("Santa Monica Blvd", -200); Named("Beverly Blvd", -660).Next = chavez;
            SunsetSlant = Lay("Sunset Blvd", 8, 4, 4, true, new Vector3(-1050, TownY, 2890), new Vector3(-1040, TownY, 2925), new Vector3(-1004, TownY, 2962), new Vector3(-840, TownY, 3080), new Vector3(-706, TownY, 3176), new Vector3(-660, TownY, 3210));
            MonicaSlant = Lay("Santa Monica Blvd", 8, 4, 4, true, new Vector3(-200, TownY, LaZ0), new Vector3(-206, TownY, 1052), new Vector3(-240, TownY, 1090), new Vector3(-560, TownY, 1420), new Vector3(-880, TownY, 1752), new Vector3(-912, TownY, 1784), new Vector3(-920, TownY, 1800));
            foreach (var r in new[] { SunsetSlant, MonicaSlant }) { r.Flat = r.City = true; r.Rise = 0.036f; LaRoads.Add(r); }
            sunset.Next = SunsetSlant; SunsetSlant.Prev = sunset; west.Next = MonicaSlant; MonicaSlant.Prev = west; MonicaSlant.Next = monica; monica.Prev = MonicaSlant;
            // name, z, from x (south), to x, half
            foreach (var (name, z, x0, x1, half) in new[]
            {
                ("Lincoln Blvd", LincolnZ, 290f, -700f, 8f), ("14th St", 625f, 290f, -700f, 6f), ("20th St", 760f, 290f, -700f, 6f), ("Bundy Dr", 895f, 290f, -700f, 7f), ("Sepulveda Blvd", LaZ0, 430f, -1050f, 8f),
                ("Westwood Blvd", 1140f, 430f, -1050f, 7f), ("Beverly Glen Blvd", 1280f, 430f, -1050f, 6f), ("Avenue of the Stars", 1430f, 430f, -400f, 8f), ("Rodeo Dr", 1570f, 430f, -1050f, 7f), ("Beverly Dr", 1680f, 430f, -1050f, 7f), ("Robertson Blvd", 1800f, 430f, -1050f, 6f), ("La Cienega Blvd", 1940f, 430f, -1050f, 8f),
                ("Fairfax Ave", 2080f, 430f, -1290f, 7f), ("La Brea Ave", 2220f, 430f, -1290f, 8f), ("Highland Ave", 2360f, 430f, -1290f, 8f), ("Vine St", 2500f, 430f, -1290f, 7f), ("Western Ave", 2640f, 430f, -1290f, 7f), ("Normandie Ave", 2780f, 430f, -1290f, 6f), ("Vermont Ave", 2920f, 430f, -1290f, 8f), ("Alvarado St", 3050f, 430f, -881f, 7f),
                ("Figueroa St", 3210f, 430f, -660f, 8f), ("Grand Ave", 3330f, 430f, -660f, 7f), ("Broadway", 3440f, 430f, -660f, 7f), ("Main St", 3550f, 430f, -660f, 6f), ("Alameda St", 3670f, 430f, -660f, 8f), ("Santa Fe Ave", LaZ1, 430f, -660f, 6f),
            }) LaStreet(name, half, 3, half >= 8 ? 4 : 2, half >= 8, false, new Vector3(x0, TownY, z), new Vector3(x1, TownY, z));
            PlanFreeways();
        }

        // ---------- The blocks ----------

        /// Whole pieces of city that a landmark takes up: from x (north) to x (south), from z to z.
        static readonly (string name, float x0, float z0, float x1, float z1)[] LaKeeps =
        {
            ("Beverly Hills golf course", -1050, 1280, -400, 1570), ("Westwood campus", -1050, 1140, -530, 1280), ("Museum row", -530, 2080, -400, 2220), ("Movie studio", -790, 2360, -660, 2500), ("MacArthur Park", -400, 2920, -265, 3050), ("Exposition Park", 290, 2920, 430, 3050),
            ("Pershing Square", -265, 3330, -135, 3440), ("City Hall", -660, 3440, -530, 3550), ("Concert hall", -660, 3210, -530, 3330), ("Union Station", -660, 3670, -530, LaZ1), ("Arena", 0, 3210, 140, 3330),
            ("Chinese Theatre", -1290, 2220, -1180, 2360), ("Record tower", -1290, 2500, -1180, 2640), ("Dome cinema", -1180, 2360, -1050, 2500), ("Library Tower", -400, 3330, -265, 3440),
        };

        /// The street that bounds a block on a side: half its asphalt and its sidewalk.
        static float Verge0(bool inland, float at, float mid, out float walk)
        {
            float best = walk = 0; foreach (var r in LaRoads) { if (r == SunsetSlant || r == MonicaSlant) continue; bool along = Mathf.Abs(r.P[0].x - r.P[r.P.Count - 1].x) < 0.1f; if (along != inland || Mathf.Abs((inland ? r.P[0].x : r.P[0].z) - at) > 1) continue; float a = inland ? r.Box.yMin : r.Box.xMin, b = inland ? r.Box.yMax : r.Box.xMax; if (mid > a && mid < b) { best = r.Half + r.Walk; walk = r.Walk; } }
            return best;
        }

        static void PlanLaCells()
        {
            void Grid(float[] xs, float[] zs, bool west)
            {
                for (int j = 0; j + 1 < zs.Length; j++)
                    for (int i = 0; i + 1 < xs.Length; i++)
                    {
                        float x1 = xs[i], x0 = xs[i + 1], z0 = zs[j], z1 = zs[j + 1], mx = (x0 + x1) / 2, mz = (z0 + z1) / 2; if (!west && !(mz < 2080 ? mx > -1050 : mz < 2920 ? true : mx > -660)) continue;
                        bool taken = false; foreach (var q in LaKeeps) if (mx > q.x0 && mx < q.x1 && mz > q.z0 && mz < q.z1) taken = true; if (taken) continue; Block(x0, z0, x1, z1);
                    }
            }
            Grid(LaWX, LaWZ, true); Grid(LaX, LaZ, false);
            // Between Santa Monica's 5th Street and Lincoln Boulevard, one block to each of its streets.
            for (int i = -1; i < 7; i++)
            {
                float H(int k) => k == 4 || k == 2 ? 10 : 9; float x1 = i < 0 ? 104 : StreetX(i) - H(i), x0 = StreetX(i + 1) + H(i + 1);
                Cells.Add(new Cell { N = Cells.Count, R = Rect.MinMaxRect(x0, InlandEnd + 2, x1, LincolnZ - 11), Kind = i % 3 == 1 ? Lot.Flats : Lot.Shops, Least = 1, Most = 3, Busy = true, X0 = 3, X1 = i < 0 ? 0 : 3, Z1 = 3 });
            }
            foreach (var (name, x0, z0, x1, z1) in LaKeeps) { Block(x0, z0, x1, z1); var c = Cells[Cells.Count - 1]; c.Kind = Lot.Keep; c.Name = name; }

            // Echo Park, under the 101: gardens between Vermont, Sunset where it runs aslant, and Beverly.
            foreach (var (x0, z0, x1, z1, near) in new[] { (-1036f, 2931f, -672f, 3040f, 3f), (-881, 3060, -672, 3198, 3) }) Cells.Add(new Cell { N = Cells.Count, R = Rect.MinMaxRect(x0, z0, x1, z1), Kind = Lot.Homes, Least = 1, Most = 1, Z0 = near });
            PlanLaMore();
            PlanDesertCells(Block); PlanTexasCells(Block); PlanMountainCells(Block); PlanValleyCells(Block); PlanArlingtonCells(Block); PlanMarinaCells(); PlanSouthCells(Block); PlanEastCells(Block); PlanNorthCells(Block); PlanPasadenaCells(Block);

            void Block(float x0, float z0, float x1, float z1)
            {
                float mx = (x0 + x1) / 2, mz = (z0 + z1) / 2; var c = new Cell { N = Cells.Count }; c.R = Rect.MinMaxRect(x0 + Verge0(true, x0, mz, out c.X0), z0 + Verge0(false, z0, mx, out c.Z0), x1 - Verge0(true, x1, mz, out c.X1), z1 - Verge0(false, z1, mx, out c.Z1)); Kind(c, mx, mz); Cells.Add(c);
            }
        }

        /// What a block is made of, by where it lies.
        static void Kind(Cell c, float x, float z)
        {
            void Is(Lot k, int least, int most, bool busy) { c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; } bool On(float x0, float x1) => x > x0 && x < x1; int dice = (c.N * 7 + 3) % 5; if (InMountains(x, z)) { MtKind(c, x, z); return; } if (z > TxFrom) { TxKind(c, x, z); return; } if (x < DzFrom) { DzKind(c, x, z); return; } if (x < -1600) { VaKind(c, x, z); return; }
            if (On(140, 290)) { Is(Lot.Under, 1, 2, true); return; }
            if (z > LaZ0 && z < 1140 || z > 3050 && z < 3210) { Is(Lot.Under, 1, 3, false); return; }
            if (z < LaZ0) { if (x > 0) Is(Lot.Flats, 2, 3, true); else if (x > -100) Is(Lot.Shops, 1, 2, true); else if (x > -200) Is(Lot.Mid, 3, 6, true); else if (x > -300) Is(Lot.Flats, 2, 4, true); else if (x > -500) Is(z > 760 ? Lot.Mid : Lot.Flats, 3, z > 760 ? 9 : 4, true); else Is(Lot.Homes, 1, 1, false); return; }
            if (z > 3210)
            {
                // Downtown: the towers on Bunker Hill, the old theater district on Broadway, Little Tokyo, the warehouses by the river.
                if (x > 290) Is(dice < 2 ? Lot.Shops : Lot.Arts, 1, 2, true); else if (z < 3440) { if (x > 0) Is(Lot.Mid, 5, 14, true); else Is(Lot.Tall, x < -135 ? 26 : 16, x < -135 ? 54 : 34, true); } else if (z < 3550) Is(Lot.Mid, 7, 12, true); else if (z < 3670) Is(Lot.Shops, 2, 5, true); else Is(Lot.Arts, 1, 3, true); return;
            }
            if (z < 1280 && On(-530, -400)) { Is(Lot.Shops, 1, 3, true); return; }         // Westwood village, on the campus side of Wilshire
            if (z < 1430 && On(-400, -265)) { Is(Lot.Tall, 12, 22, false); return; }        // the Wilshire corridor
            if (z > 1280 && z < 1570 && On(-265, 0)) { Is(Lot.Tall, 20, 38, false); return; } // Century City
            if (z > 1570 && z < 1940 && On(-660, -400)) { Is(Lot.Shops, 2, 3, true); return; } // Beverly Hills
            if (z > 1570 && z < 1800 && x < -660) { Is(Lot.Homes, 1, 1, false); return; }
            if (x < -920 && z < 2080) { Is(Lot.Mid, 2, 9, true); return; }                   // the Strip
            if (z > 2080 && z < 2360 && On(-400, -265)) { Is(Lot.Mid, 6, 18, true); return; } // the Miracle Mile
            if (x < -920 && z > 2080 && z < 2640) { Is(x < -1180 ? Lot.Flats : dice < 2 ? Lot.Shops : Lot.Mid, 2, x < -1180 ? 4 : 10, true); return; }  // Hollywood
            if (z > 2640 && z < 2920 && On(-400, 0)) { Is(dice == 1 ? Lot.Shops : Lot.Mid, 4, 15, true); return; }                               // Koreatown
            if (x > 290) { Is(Lot.Homes, 1, 1, dice == 0); return; }
            Is(dice < 2 ? Lot.Homes : dice < 4 ? Lot.Flats : Lot.Shops, 2, 4, true);
        }

        // ---------- What stands on a block ----------

        public struct Shell { public Rect Foot; public int Look, Floors, Streets, Joined, Seed; }
        public class Plot { public readonly List<Shell> Shells = new List<Shell>(); public readonly List<Rect> Cars = new List<Rect>(); public readonly List<(Rect r, bool lawn)> Open = new List<(Rect, bool)>(); }

        /// Nothing stands on a slanting street, nor right under a freeway.
        static bool LaFree(Rect r)
        {
            if (Roofed(r, 1.6f)) return false;
            foreach (var o in new[] { SunsetSlant, MonicaSlant, Pass, Newhall, Cahuenga, SunlandRoad, VerdugoRoad, SunsetOn, Entrada, Mulholland, Laurel, Coldwater, Glen, TopangaOn, MulHwy, GettyDrive, VermontCanyon, Jefferson, VillaDrive, ArroyoDrive })
            {
                float pad = o.Half + o.Walk + 1.5f; if (r.xMax < o.Box.xMin - pad || r.xMin > o.Box.xMax + pad || r.yMax < o.Box.yMin - pad || r.yMin > o.Box.yMax + pad) continue; float most = pad + 0.13f * Mathf.Max(r.width, r.height); if (o.Off(r.center.x, r.center.y, out _, out _) > most + Mathf.Sqrt(r.width * r.width + r.height * r.height) / 2 + 0.05f) continue;
                for (int i = 0; i <= 4; i++) for (int j = 0; j <= 4; j++) if (o.Off(Mathf.Lerp(r.xMin, r.xMax, i / 4f), Mathf.Lerp(r.yMin, r.yMax, j / 4f), out _, out _) < most) return false;
            }
            return true;
        }

        static readonly int[] LaLow = { 9, 11, 1, 8, 9, 2, 11, 0, 9, 10 }, LaMid = { 8, 1, 11, 0, 3, 2, 8, 9, 4, 1 }, LaTall = { 4, 5, 7, 4, 6, 2, 5, 7, 8, 4 }, LaArts = { 0, 3, 10, 11, 3, 0 };
        /// The buildings, parking lots and open ground of a block. The same every time it's asked, for the real ones and their far twins.
        static Cell seenCell; static Plot seenPlot;
        /// The plot of the block asked about last, for a look at many spots of one block. Don't change what's in it.
        public static Plot PlotSeen(Cell c) { if (seenCell != c) { seenPlot = PlotOf(c); seenCell = c; } return seenPlot; }
        public static Plot PlotOf(Cell c) { var p = MakePlot(c); ClearForGas(c, p); return p; }
        static Plot MakePlot(Cell c)
        {
            var p = new Plot(); var r = c.R; int s = c.N * 13 + 830; float w = r.width, d = r.height; const float Deep = 14;
            int Pick(int[] from, int i) => from[((s + i * 7) % from.Length + from.Length) % from.Length]; int High(int i) => c.Least + (s * 3 + i * 5) % (c.Most - c.Least + 1);
            bool Stand(Rect f, int look, int floors, int streets, int joined, int seed) { if (!LaFree(f)) return false; p.Shells.Add(new Shell { Foot = f, Look = look, Floors = floors, Streets = streets, Joined = joined, Seed = seed }); return true; }
            // A closed row of shops along a boulevard: side 4 looks north (x0), 8 south (x1). One lot in it stays open for its cars.
            void Row(int side, float a, float b, int[] looks, int most, int k)
            {
                float len = b - a; int n = Mathf.Max(2, Mathf.RoundToInt(len / (15 + (s + k) % 4))); float u = len / n, x = side == 4 ? r.xMin : r.xMax - Deep; int gap = len > 80 ? 1 + (s + k) % (n - 2) : -1;
                for (int j = 0; j < n; j++)
                {
                    var f = new Rect(x, a + j * u, Deep, u); if (j == gap) { if (LaFree(f)) p.Open.Add((f, false)); continue; } bool first = j == 0 || j == gap + 1, last = j == n - 1 || j == gap - 1;
                    Stand(f, looks[(s + k + j * 3) % looks.Length], 1 + (s + k * 3 + j * 5) % most, side | (j == 0 ? 1 : 0) | (j == n - 1 ? 2 : 0), (first ? 0 : 1) | (last ? 0 : 2), s + k + j * 5);
                }
            }
            // Houses of flats on their own lawns, facing the avenues.
            void Flats(Rect q, int[] looks)
            {
                int n = Mathf.Max(1, Mathf.FloorToInt((q.width + 4) / 27)); float u = (q.width + 4) / n; for (int j = 0; j < n; j++) foreach (bool near in new[] { true, false }) Stand(new Rect(q.xMin + j * u, near ? q.yMin + 4 : q.yMax - 22, u - 4, 18), looks[(s + j * 2 + (near ? 0 : 5)) % looks.Length], High(j * 2 + (near ? 0 : 1)), near ? 1 : 2, 0, s + j * 11 + (near ? 0 : 5));
                p.Open.Add((new Rect(q.xMin, q.yMin, q.width, 24), true)); p.Open.Add((new Rect(q.xMin, q.yMax - 24, q.width, 24), true)); Cars(Rect.MinMaxRect(q.xMin, q.yMin + 26, q.xMax, q.yMax - 26));
            }
            // Shops beside a landmark, their fronts on the boulevard to the south.
            void Side(float a, float b, int k) { int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 14)); float u = (b - a) / n; for (int j = 0; j < n; j++) Stand(new Rect(r.xMax - Deep, a + j * u, Deep, u), LaLow[(s + k + j) % LaLow.Length], 1 + (k + j) % 3, 8 | (a <= r.yMin + 0.1f && j == 0 ? 1 : 0) | (b >= r.yMax - 0.1f && j == n - 1 ? 2 : 0), (j == 0 ? 0 : 1) | (j == n - 1 ? 0 : 2), 5080 + k + j); }
            void Cars(Rect q)
            {
                if (q.width < 14 || q.height < 9) return; int n = Mathf.Max(1, Mathf.RoundToInt(q.height / 20)); float u = q.height / n; for (int j = 0; j < n; j++) { var lot = new Rect(q.xMin + 1, q.yMin + j * u + 0.4f, q.width - 2, u - 0.8f); if (LaFree(lot)) p.Cars.Add(lot); else p.Open.Add((lot, true)); }
            }
            switch (c.Kind)
            {
                case Lot.Vic: VicPlot(c, p); break;
                // Round a landmark (WestLALandmarks.cs) stands what belongs there.
                case Lot.Keep: c.Least = 2; c.Most = 5; switch (c.Name)
                {
                    case "Chinese Theatre": Row(4, r.yMin, r.yMax, LaLow, 3, 0); Side(r.yMin, r.center.y - 21, 20); Side(r.center.y + 21, r.yMax, 40); break;
                    case "Record tower": Row(8, r.yMin, r.yMax, LaLow, 4, 31); Cars(Rect.MinMaxRect(r.xMin + 1, r.yMin + 1, r.xMin + 40, r.center.y - 14)); break;
                    case "Dome cinema": Row(4, r.yMin, r.yMax, LaLow, 4, 0); Cars(Rect.MinMaxRect(r.xMin + 15, r.yMin + 1, r.xMin + 44, r.yMax - 1)); break;
                    case "Movie studio": for (int i = 0; i < 5; i++) Stand(new Rect(r.xMin + 2, r.yMin + 4 + i * 16, 13, 16), new[] { 0, 3, 11, 9, 10 }[i], 2 + i % 3, 8 | (i == 0 ? 1 : 0) | (i == 4 ? 2 : 0), (i == 0 ? 0 : 1) | (i == 4 ? 0 : 2), 5000 + i); break;
                    case "Westwood campus": for (int i = 0; i < 5; i++) foreach (bool near in new[] { true, false }) if (i != 2) Stand(new Rect(r.xMin + 18 + i * 96, near ? r.yMin + 5 : r.yMax - 23, 62, 18), i % 2 == 0 ? 1 : 0, 3 + i % 2, near ? 2 : 1, 0, 5020 + i * 2 + (near ? 1 : 0)); break;
                    case "Library Tower": Stand(new Rect(r.xMin + 2, r.yMin + 2, 34, 32), 5, 34, 5, 0, 5051); Stand(new Rect(r.xMin + 2, r.yMax - 34, 34, 32), 4, 42, 6, 0, 5052); Stand(new Rect(r.xMax - 36, r.yMin + 2, 34, 32), 2, 16, 9, 0, 5053); break;
                    case "City Hall": Stand(new Rect(r.xMin + 22, r.yMin + 6, r.width - 44, 26), 12, 3, 1, 0, 5061); Stand(new Rect(r.xMin + 22, r.yMax - 32, r.width - 44, 26), 12, 3, 2, 0, 5062); break;
                    case "Exposition Park": case "Pershing Square": break;
                    case "Mariachi Plaza": Row(4, r.yMin, r.yMax - 2, LaLow, 3, 0); Stand(Rect.MinMaxRect(r.xMax - 25, r.yMin + 2, r.xMax - 1, r.yMin + 27), 1, 4, 9, 0, 8150); break;
                    case "El Mercadito": Row(8, r.yMin, r.yMax, LaLow, 2, 31); Stand(Rect.MinMaxRect(r.xMin + 6, r.yMin + 24, r.xMin + 74, r.yMax - 8), 8, 3, 3, 0, 8250); break;
                    case "Olympic Tower": Row(8, r.yMin, r.center.y - 6, LaLow, 2, 31); Stand(Rect.MinMaxRect(r.xMax - 45, r.center.y + 6, r.xMax - 3, r.center.y + 50), 12, 14, 3, 0, 8350); break;
                }
                break;
                case Lot.Homes:
                    if (c.Busy) { Row(4, r.yMin, r.yMax, LaLow, 2, 0); Row(8, r.yMin, r.yMax, LaLow, 2, 31); } p.Open.Add((c.Busy ? Rect.MinMaxRect(r.xMin + Deep, r.yMin, r.xMax - Deep, r.yMax) : r, true)); break;       // the houses are Homes (PlanLaHomes)
                case Lot.Flats:
                    if (c.Busy) { Row(4, r.yMin, r.yMax, LaLow, 3, 0); Row(8, r.yMin, r.yMax, LaLow, 2, 31); } Flats(c.Busy ? Rect.MinMaxRect(r.xMin + Deep + 3, r.yMin, r.xMax - Deep - 3, r.yMax) : r, LaMid); break;
                case Lot.Shops:
                {
                    int most = Mathf.Max(1, c.Most); Row(4, r.yMin, r.yMax, LaLow, most, 0); Row(8, r.yMin, r.yMax, LaLow, most, 31); var mid = Rect.MinMaxRect(r.xMin + Deep, r.yMin, r.xMax - Deep, r.yMax);
                    if (mid.width > 70) { for (int e = 0; e < 2; e++) { var f = new Rect(mid.center.x - 15, e == 0 ? mid.yMin : mid.yMax - 16, 30, 16); Stand(f, Pick(LaLow, e), 1 + (s + e) % most, e == 0 ? 1 : 2, 0, s + 70 + e); } Cars(Rect.MinMaxRect(mid.xMin, mid.yMin + 18, mid.xMax, mid.yMax - 18)); }
                    else Cars(Rect.MinMaxRect(mid.xMin, mid.yMin + 1, mid.xMax, mid.yMax - 1)); break;
                }
                case Lot.Mid:
                {
                    // Bigger houses with room between them on both boulevards, their cars behind.
                    float deep = Mathf.Min(22, w * 0.32f); foreach (int side in new[] { 4, 8 }) { int n = d > 105 ? 4 : 3; float u = d / n; for (int j = 0; j < n; j++) Stand(new Rect(side == 4 ? r.xMin : r.xMax - deep, r.yMin + j * u + (j == 0 ? 0 : 1.5f), deep, u - (j == 0 || j == n - 1 ? 1.5f : 3)), Pick(LaMid, j + side), High(j * 3 + side), side | (j == 0 ? 1 : 0) | (j == n - 1 ? 2 : 0), 0, s + j * 7 + side); }
                    Cars(Rect.MinMaxRect(r.xMin + deep + 1, r.yMin + 1, r.xMax - deep - 1, r.yMax - 1)); break;
                }
                case Lot.Tall:
                {
                    float tw = Mathf.Min(38, w * 0.36f), td = Mathf.Min(36, d * 0.36f); p.Open.Add((r, false)); int i = 0; foreach (bool low in new[] { true, false }) foreach (bool near in new[] { true, false }) { int k = i++; if ((s + k) % 5 == 4) continue; float inset = (s + k * 3) % 3 * 2; Stand(new Rect(low ? r.xMin + inset : r.xMax - tw - inset, near ? r.yMin + inset : r.yMax - td - inset, tw, td), Pick(LaTall, k), High(k * 3), (low ? 4 : 8) | (near ? 1 : 2), 0, s + k * 9); } break;
                }
                case Lot.Strip:
                {
                    // One closed row of shops along one side, a yard behind.
                    bool alongX = c.Z0 + c.Z1 > 0; int side = alongX ? c.Z0 > 0 ? 1 : 2 : c.X0 > 0 ? 4 : 8, ends = c.Side & (alongX ? 12 : 3); float from = alongX ? r.xMin : r.yMin, len = alongX ? w : d; int n = Mathf.Max(2, Mathf.RoundToInt(len / 15)); float u = len / n; int lo = alongX ? 4 : 1, hi = alongX ? 8 : 2;
                    for (int j = 0; j < n; j++) Stand(alongX ? new Rect(from + j * u, side == 1 ? r.yMin : r.yMax - Deep, u, Deep) : new Rect(side == 4 ? r.xMin : r.xMax - Deep, from + j * u, Deep, u), Pick(LaLow, j), High(j * 3), side | (j == 0 ? ends & lo : 0) | (j == n - 1 ? ends & hi : 0), (j == 0 ? 0 : lo) | (j == n - 1 ? 0 : hi), s + j * 5);
                    float back = (alongX ? d : w) - Deep; if (back > 1) p.Open.Add((alongX ? new Rect(r.xMin, side == 1 ? r.yMin + Deep : r.yMin, w, back) : new Rect(side == 4 ? r.xMin + Deep : r.xMin, r.yMin, back, d), back > 12)); break;
                }
                case Lot.Arts:
                {
                    // Brick warehouses: long low halls right up to the sidewalk, a yard between.
                    float deep = Mathf.Min(34, w * 0.38f); foreach (int side in new[] { 4, 8 }) { float u = d / 3; for (int j = 0; j < 3; j++) { if ((s + j + side) % 7 == 3) { p.Open.Add((new Rect(side == 4 ? r.xMin : r.xMax - deep, r.yMin + j * u, deep, u), false)); continue; } Stand(new Rect(side == 4 ? r.xMin : r.xMax - deep, r.yMin + j * u, deep, u), Pick(LaArts, j + side), High(j + side), side | (j == 0 ? 1 : 0) | (j == 2 ? 2 : 0), (j == 0 ? 0 : 1) | (j == 2 ? 0 : 2), s + j * 7 + side); } }
                    Cars(Rect.MinMaxRect(r.xMin + deep + 1, r.yMin + 1, r.xMax - deep - 1, r.yMax - 1)); break;
                }
                case Lot.Under:
                {
                    // Beside a freeway: shops or workshops along the streets, gravel and weeds under it.
                    p.Open.Add((r, false)); if (r.center.x > 140 && r.center.x < 290 || c.Valley && c.Busy) { Row(4, r.yMin, r.yMax, LaLow, 2, 0); Row(8, r.yMin, r.yMax, LaLow, 2, 31); }
                    else { int n = Mathf.Max(1, Mathf.FloorToInt(w / 24)); float u = w / n; for (int j = 0; j < n; j++) foreach (bool near in new[] { true, false }) if ((s + j * 3 + (near ? 1 : 0)) % 4 != 0) Stand(new Rect(r.xMin + j * u + 1, near ? r.yMin : r.yMax - 16, u - 2, 16), Pick(LaLow, j + (near ? 0 : 3)), High(j + (near ? 0 : 2)), near ? 1 : 2, 0, s + j * 11 + (near ? 0 : 5)); }
                    break;
                }
            }
            return p;
        }

        /// The houses of the quiet blocks, and the last rows round the edge of the city.
        static void PlanLaHomes()
        {
            int n = 0; const float Gap = 4.4f, U = 23.4f; void Add(float x, float z, float turn) { var front = new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad)); var a = new Vector2(x, z) + front * Gap; var b = new Vector2(x, z) - front * 27; var side = new Vector2(Mathf.Abs(front.y), Mathf.Abs(front.x)) * 11.4f; var lo = Vector2.Min(a, b) - side; var hi = Vector2.Max(a, b) + side; n++; if (LaFree(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y))) Homes.Add(new Home { At = new Vector3(x, TownY, z), Turn = turn, Gap = Gap, N = n, Village = true, City = true }); }
            // The Valley's come last, so that every other house keeps its number, and with it its looks.
            void Quiet(int stage) { foreach (var c in Cells)
            {
                if (c.Kind != Lot.Homes || (c.Late ? 2 : c.Valley ? 1 : 0) != stage || c.N >= marinaCells) continue; float a = c.R.xMin + (c.Busy ? 15 : 0), b = c.R.xMax - (c.Busy ? 15 : 0); int m = Mathf.Max(1, Mathf.FloorToInt((b - a) / U)); float u = (b - a) / m; for (int j = 0; j < m; j++) { float x = a + (j + 0.5f) * u; Add(x, c.R.yMin + Gap, 180); Add(x, c.R.yMax - Gap, 0); }
            } }
            Quiet(0);
            // One row behind Adams, Idaho, Sunset's hill side and Franklin, looking at the street.
            void Fringe(float street, float half, bool south, float z0, float z1) { int m = Mathf.FloorToInt((z1 - z0) / U); float u = (z1 - z0) / m, x = street + (south ? 1 : -1) * (half + Gap); for (int j = 0; j < m; j++) { float z = z0 + (j + 0.5f) * u; Add(x, z, south ? -90 : 90); } }
            void Fringes(float street, float half, bool south, float z0, float z1, float[] cross) { float a = z0; foreach (float q in cross) if (q > z0 + 1 && q < z1 - 1) { Fringe(street, half, south, a, q - 12); a = q + 12; } Fringe(street, half, south, a, z1); }
            Fringes(430, 10, true, LaZ0 + 14, LaZ1 - 12, new[] { 1140f, 1280, 1430, 1570, 1680, 1800, 1940, 2080, 2220, 2360, 2500, 2640, 2780, 2920, 3050, 3210, 3330, 3440, 3550, 3670 }); Fringes(290, 12, true, LincolnZ + 14, LaZ0 - 12, new[] { 625f, 760, 895 }); Fringes(-700, 9, false, LincolnZ + 14, LaZ0 - 12, new[] { 625f, 760, 895 });
            Fringe(-700, 9, false, 402, LincolnZ - 12); Fringes(-1050, 12, false, LaZ0 + 14, 2064, new[] { 1140f, 1280, 1570, 1680, 1800, 1940 }); Fringes(-1290, 9, false, 2094, 2904, new[] { 2220f, 2360, 2500, 2640, 2780 }); PlanDesertHomes(Fringes); PlanTexasHomes(Fringes); PlanMountainHomes(Fringes); Quiet(1); PlanValleyHomes(Fringes); Quiet(2); Fringes(-780, 11, false, 6974, 7286, new[] { 7075f, 7185 });
        }

        static void PlanLaEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float End = InlandEnd + 1;
            add(Rim.Wall, null, V(LaSouth - 140, 504), V(LaSouth - 140, LaZ0 - 12.5f), V(LaSouth, LaZ0 - 12.5f));
            add(Rim.Wall, null, V(-792, 381), V(-792, End), V(LaBack, End), V(LaBack, LaZ0 - 12.5f), V(-1050 + 11, LaZ0 - 12.5f)); add(Rim.Wall, null, V(-1050 - 11, LaZ0 - 12.5f), V(LaHills, LaZ0 - 12.5f)); add(Rim.Fence, null, V(LaHills, LaZ0 - 12.5f), V(LaHills, FourOhFiveZ - PassHalf - 4)); Gapped(add, LaHills, FourOhFiveZ + PassHalf + 4, 2067, (1280, Glen.Half), (1680, Coldwater.Half), (1940, Laurel.Half)); add(Rim.Fence, null, V(LaHills, 2067), V(LaTop, 2067), V(LaTop, 2348)); Gapped(add, LaTop, 2372, 2934, (2920, VermontCanyon.Half));
            // Down behind Sunset where it leaves the grid, then along the north side of Chavez.
            var l = new List<Vector2> { V(LaTop, 2934), V(-1070, 2934) }; for (float s = 60; s < SunsetSlant.Len - 24; s += 24) { var p = SunsetSlant.At(s, out var d); var side = new Vector3(d.z, 0, -d.x); if (side.x > 0) side = -side; p += side * 14; l.Add(V(p.x, p.z)); } l.Add(V(-706, 3224)); l.Add(V(-767, 3224)); l.Add(V(-767, 3196)); l.Add(V(-1064, 3196)); l.Add(V(-1064, 3684)); l.Add(V(-706, 3684)); l.Add(V(-706, LaRiver)); add(Rim.Wall, null, l.ToArray());
        }

        static void PlanLaMap(System.Action<string, int, float, float, float, float> M)
        {
            PlanMarinaMap(M); PlanSouthMap(M);
            M("#D9D3C6", 1, LaBack, InlandEnd, 341, LaZ0); M("#D9D3C6", 1, LaHills, LaZ0, LaSouth, LaRiver); M("#D9D3C6", 1, LaTop, 2067, LaHills, 2934); PlanEastMap(M); PlanNorthMap(M); PlanPasadenaMap(M);
            foreach (var c in Cells) if (c.Green) M("#9BB77C", 2, c.R.xMin, c.R.yMin, c.R.xMax, c.R.yMax);
        }

        static void LaDistricts(System.Action<string, float, float, float, float> D)
        {
            SouthDistricts(D); EastDistricts(D); NorthDistricts(D); PasadenaDistricts(D); foreach (var (name, x0, z0, x1, z1) in LaKeeps) D(name, x0, z0, x1, z1); LaMoreDistricts(D); D("Hollywood Hills", -1664, 1590, LaHills - 1, 2215); D("Beverly Glen", -1664, 1180, LaHills - 1, 1590); D("Bel Air Hills", -1664, 745, LaHills - 1, 1180);
            D("West Los Angeles", -760, LincolnZ, 341, LaZ0); D("Westwood", -530, LaZ0, 0, 1280); D("Bel Air", -1104, LaZ0, -530, 1280); D("Century City", -400, 1280, 0, 1570); D("Rodeo Drive", -660, 1555, -400, 1585); D("Beverly Hills", -1050, 1430, -265, 1870); D("Sunset Strip", -1104, 1570, -920, 2080); D("West Hollywood", -920, 1800, -660, 2080); D("Fairfax District", -920, 2080, -530, 2290); D("Miracle Mile", -530, 1940, -200, 2360);
            D("Hollywood", -1344, 2080, -790, 2710); D("Los Feliz", -1344, 2710, -920, 2940); D("Silver Lake", -1050, 2640, -660, 3210); D("Koreatown", -660, 2570, 0, 2920); D("Westlake", -660, 2920, 0, 3210); D("Little Tokyo", -530, 3550, -265, 3670); D("Arts District", -530, 3670, 430, 3900); D("Civic Center", -706, 3210, -530, 3780); D("Downtown Los Angeles", -530, 3210, 290, 3670); D("Culver City", 0, LaZ0, 481, 1940); D("South Los Angeles", 140, 1940, 481, 3900); D("Los Angeles", -1344, LaZ0, 481, 3900);
        }
    }
}
