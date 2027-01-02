using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Los Angeles goes on south of Adams Boulevard: the oil pumps on La Cienega, Westchester and Inglewood with the round Forum and the
    /// big stadium, Century Boulevard with its hotels, and the airport, with its runway beyond Imperial Highway. Washington Boulevard climbs
    /// up to it from the marina as Jefferson Boulevard. Everything stands at the town's height. This file says where everything goes; the
    /// landmarks are in WestSouthBaySights.cs and WestLax.cs. Every avenue passes through a gap between the last gardens of Adams, so no
    /// house or block there has a new number.
    public static partial class West
    {
        public const float SlausonX = 570, FlorenceX = 700, ManchesterX = 850, ArborX = 990, CenturyX = 1130, ImperialX = 1276, SoBackX = 481, SoEndX = 1290, LaxZ0 = 772, CrenshawZ = 2500, PrairieZ = 2360, RunwayX = 1344;
        public static readonly Rect SoFlat = Rect.MinMaxRect(SoBackX, 1017, SoEndX, 2514), LaxFlat = Rect.MinMaxRect(838, LaxZ0 - 2, SoEndX, 1040), RunwayFlat = Rect.MinMaxRect(SoEndX - 2, LaxZ0 - 2, 1424, 2514);
        /// The airport's own ground, from Manchester Avenue to Imperial Highway.
        public static readonly Rect Lax = Rect.MinMaxRect(862, LaxZ0 + 1, ImperialX - 12, 1018);
        public static Road Jefferson; static int southCells = 1 << 30; public static int SouthFrom => southCells;
        public static bool InSouthBay(float x, float z, float pad = 0) => In(SoFlat, x, z, pad) || In(LaxFlat, x, z, pad);
        public static bool OnRunway(float x, float z) => In(RunwayFlat, x, z, -1);

        static float SoRise(float d) => 1 - Smooth(0, 155, d);
        static float SouthBay(float x, float z, float h)
        {
            if (x < 300 || x > 1600 || z < 588 || z > 2700) return h; float w = 0;
            foreach (var r in new[] { SoFlat, LaxFlat, RunwayFlat }) { float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0); w = Mathf.Max(w, SoRise(Mathf.Sqrt(dx * dx + dz * dz))); }
            return Mathf.Lerp(h, TownY, w);
        }

        /// The avenues that go on, and the one each of them comes from: name, z, how far.
        static readonly (string name, float z, float to)[] SoAvenues =
        {
            ("Sepulveda Blvd", LaZ0, ImperialX), ("Airport Blvd", 1140, ImperialX), ("Aviation Blvd", 1280, ImperialX), ("Hindry Ave", 1430, ImperialX), ("Inglewood Ave", 1570, ImperialX), ("Eucalyptus Ave", 1680, ImperialX), ("Fir Ave", 1800, ImperialX),
            ("La Cienega Blvd", 1940, ImperialX), ("Market St", 2080, ImperialX), ("La Brea Ave", 2220, ImperialX), ("Prairie Ave", PrairieZ, ManchesterX), ("Crenshaw Blvd", CrenshawZ, ImperialX),
        };
        static readonly float[] SoX = { SlausonX, FlorenceX, ManchesterX, ArborX, CenturyX, ImperialX }, SoZ = { LaZ0, 1140, 1280, 1430, 1570, 1680, 1800, 1940, 2080, 2220, PrairieZ, CrenshawZ };

        static void PlanSouthRoads()
        {
            const float T = TownY; void Join(Road a, Road b) { a.Next = b; b.Prev = a; }
            foreach (var (name, z, to) in SoAvenues)
            {
                var old = LaRoads.Find(r => Mathf.Abs(r.P[0].z - z) < 1 && Mathf.Abs(r.P[r.P.Count - 1].z - z) < 1 && Mathf.Abs(r.P[0].x - 430) < 1); var road = FlatStreet(name, old != null ? old.Half : 7, 3, old != null && old.Main, false, z, to, 430, T, SoX); if (old != null) Join(road, old);
            }
            foreach (var (name, x, half, to) in new[] { ("Slauson Ave", SlausonX, 7f, CrenshawZ), ("Florence Ave", FlorenceX, 7, CrenshawZ), ("Manchester Blvd", ManchesterX, 8, CrenshawZ), ("Arbor Vitae St", ArborX, 6, 2220f), ("Century Blvd", CenturyX, 9, 2220f), ("Imperial Hwy", ImperialX, 8, CrenshawZ) }) FlatStreet(name, half, half >= 8 ? 4 : 3, half >= 8, true, x, LaZ0, to, T, SoZ);
            // Up from the marina: Washington goes on as Jefferson, round the airport's corner onto Manchester.
            Vector3 P(float x, float z) => new Vector3(x, SoLift(z), z);
            Jefferson = Lay("Jefferson Blvd", 6, 1.4f, 2, true, P(WashX, LincolnZ), P(WashX, 525), P(WashX, 572), P(1050, 615), P(985, 650), P(905, 690), P(864, 724), P(ManchesterX, 770), P(ManchesterX, 812), P(ManchesterX, 860), P(ManchesterX, 940), P(ManchesterX, LaZ0));
            for (int i = 0; i < Jefferson.P.Count; i++) { var p = Jefferson.P[i]; p.y = SoLift(p.z); Jefferson.P[i] = p; } Jefferson.City = true;
            var wash = LaRoads.Find(r => r.Name == "Washington Blvd" && Mathf.Abs(r.P[0].x - WashX) < 1); if (wash != null) Join(wash, Jefferson); var man = LaRoads.Find(r => r.Name == "Manchester Blvd"); Join(Jefferson, man);
            PlanWorldWay(); Hill(Jefferson, 1e4f, -1e4f, 0, 34); Jefferson.Bank = 40; var h = HillRoads[HillRoads.Count - 1]; h.Z0 = MarinaZ1 + 1; h.Z1 = LaxZ0 + 20;
            // The 405 goes on from Adams to Imperial Highway.
            float Between(float q, params (float at, float y)[] k) { if (q <= k[0].at) return k[0].y; for (int i = 0; i + 1 < k.Length; i++) if (q <= k[i + 1].at) return Mathf.Lerp(k[i].y, k[i + 1].y, (q - k[i].at) / (k[i + 1].at - k[i].at)); return k[k.Length - 1].y; }
            var w = new List<Vector3>(); for (float x = 1261; x >= 440.9f; x -= 4) w.Add(new Vector3(x, Between(x, (441, FreeFoot), (545, FreeY), (1158, FreeY), (1261, FreeFoot)), FourOhFiveZ)); AddFreeway("I-405", w); Diamond(ManchesterX, false, FourOhFiveZ);
        }
        /// How high Jefferson lies on its way up from the marina.
        static float SoLift(float z) => z <= 588 ? 0 : TownY * SoRise(Mathf.Max(0, LaxZ0 - 2 - z));

        // ---------- The blocks ----------

        /// Whole blocks that a landmark takes up: from x (north) to x (south), from z to z.
        static readonly (string name, float x0, float z0, float x1, float z1)[] SoKeeps =
        {
            ("Inglewood Stadium", ManchesterX, 2220, CenturyX, CrenshawZ), ("The Forum", FlorenceX, PrairieZ, ManchesterX, CrenshawZ), ("Hollywood Park", CenturyX, 2220, ImperialX, CrenshawZ), ("Double Palm Burger", ArborX, 1140, CenturyX, 1280),
            ("Inglewood Oil Field", SoBackX, 1800, SlausonX, 1940), ("Baldwin Hills Oil Field", SoBackX, 1940, SlausonX, 2080), ("La Cienega pumps", SlausonX, 1800, FlorenceX, 1940),
        };

        static void PlanSouthCells(System.Action<float, float, float, float> block)
        {
            southCells = Cells.Count; bool Kept(float x, float z) { foreach (var q in SoKeeps) if (x > q.x0 && x < q.x1 && z > q.z0 && z < q.z1) return true; return false; }
            float[] xs = { SoBackX, SlausonX, FlorenceX, ManchesterX, ArborX, CenturyX, ImperialX };
            for (int j = 0; j + 1 < SoZ.Length; j++) for (int i = 0; i + 1 < xs.Length; i++) { float x = (xs[i] + xs[i + 1]) / 2, z = (SoZ[j] + SoZ[j + 1]) / 2; if (Kept(x, z)) continue; block(xs[i], SoZ[j], xs[i + 1], SoZ[j + 1]); SoKind(Cells[Cells.Count - 1], x, z); }
            foreach (var (name, x0, z0, x1, z1) in SoKeeps) { block(x0, z0, x1, z1); var c = Cells[Cells.Count - 1]; c.Kind = Lot.Keep; c.Name = name; }
            Cells.Add(new Cell { N = Cells.Count, R = Lax, Kind = Lot.Keep, Name = "Los Angeles International Airport", Z1 = 3 });
            for (int i = southCells; i < Cells.Count; i++) Cells[i].Late = true;
        }

        static void SoKind(Cell c, float x, float z)
        {
            void Is(Lot k, int least, int most, bool busy) { c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; } int dice = (c.N * 7 + 3) % 5;
            if (z < 1140) { Is(Lot.Under, 1, 2, true); return; }
            if (x > ArborX && z < 1680) { Is(z > 1280 && (z < 1430 || x > CenturyX && z < 1570) ? Lot.Tall : Lot.Mid, z > 1280 && z < 1570 ? 10 : 4, z > 1280 && z < 1570 ? 17 : 9, true); return; }   // the hotels and offices of Century Boulevard
            if (z > 1940 && z < 2220 && x > FlorenceX && x < ArborX) { Is(z < 2080 ? Lot.Shops : Lot.Mid, 1, z < 2080 ? 3 : 7, true); return; }   // downtown Inglewood, Market Street
            if (z < 1280) { Is(dice < 3 ? Lot.Shops : Lot.Arts, 1, 2, true); return; }
            if (x > ManchesterX - 1 && x < ArborX) { Is(dice < 2 ? Lot.Shops : Lot.Flats, 1, 3, true); return; }
            Is(dice < 3 ? Lot.Homes : dice == 3 ? Lot.Flats : Lot.Shops, 1, 2, dice > 2);
        }

        static void PlanSouthHomes()
        {
            const float Gap = 4.4f, U = 23.4f; int n = 0; foreach (var h in Homes) n = Mathf.Max(n, h.N);
            for (int i = southCells; i < Cells.Count; i++) { var c = Cells[i]; if (c.Kind != Lot.Homes) continue; int m = Mathf.FloorToInt(c.R.width / U); float u = c.R.width / m; for (int j = 0; j < m; j++) { float x = c.R.xMin + (j + 0.5f) * u; foreach (int e in new[] { -1, 1 }) Homes.Add(new Home { At = new Vector3(x, TownY, e < 0 ? c.R.yMin + Gap : c.R.yMax - Gap), Turn = e < 0 ? 180 : 0, Gap = Gap, N = ++n, Village = true, City = true }); } }
        }

        // ---------- Limits, names, map ----------

        static void PlanSouthEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float X = SoBackX, Top = LaZ0 - 12.5f, Off = 10;
            // Jefferson between its fences, from the marina's wall to the airport's corner on one side, all the way to Sepulveda on the other.
            foreach (int e in new[] { -1, 1 })
            {
                var l = new List<Vector2>(); for (float s = 0; s < Jefferson.Len; s += 6) { var p = Jefferson.At(s, out var d); d.y = 0; d.Normalize(); var q = V(p.x + d.z * e * Off, p.z - d.x * e * Off); if (q.y < MarinaZ1 + 6 || q.y > (e < 0 ? Top - 6 : LaxZ0 - 8)) continue; l.Add(q); }
                l.Insert(0, V(WashX + e * Off, MarinaZ1 + 1)); l.Add(e < 0 ? V(ManchesterX - Off, Top) : V(Lax.xMin - 2, LaxZ0)); add(Rim.Fence, null, l.ToArray());
            }
            add(Rim.Wall, null, V(X, Top), V(ManchesterX - Off, Top)); add(Rim.Wall, null, V(Lax.xMin - 2, LaxZ0), V(SoEndX, LaxZ0)); add(Rim.Low, null, V(SoEndX, LaxZ0), V(SoEndX, SoFlat.yMax)); add(Rim.Wall, null, V(SoEndX, SoFlat.yMax), V(X, SoFlat.yMax), V(X, LaRiver));
            // Behind the gardens of Adams, open at every avenue and under the freeway.
            for (int i = 1; i + 1 < SoZ.Length; i++) { float Half(float z) { var r = LaRoads.Find(q => q.P.Count > 1 && Mathf.Abs(q.P[0].z - z) < 1 && Mathf.Abs(q.P[1].z - z) < 1 && q.Box.xMin < 431 && q.Box.xMax > 480); return (r != null ? r.Half : 7) + 3.4f; } add(Rim.Wall, null, V(X, SoZ[i] + Half(SoZ[i])), V(X, SoZ[i + 1] - Half(SoZ[i + 1]))); }
        }

        static void PlanSouthMap(System.Action<string, int, float, float, float, float> M)
        {
            M("#D9D3C6", 1, SoFlat.xMin, SoFlat.yMin, SoFlat.xMax, SoFlat.yMax); M("#D9D3C6", 1, LaxFlat.xMin, LaxFlat.yMin, LaxFlat.xMax, LaxFlat.yMax); M("#9BB77C", 1, RunwayFlat.xMin + 2, RunwayFlat.yMin, RunwayFlat.xMax, RunwayFlat.yMax); M("#8E8D8A", 2, RunwayX - 23, LaxZ0 + 20, RunwayX + 23, SoFlat.yMax - 20); M("#BDB8AC", 2, Lax.xMin, Lax.yMin, Lax.xMax, Lax.yMax);
            // What you find your way by: the stadium with its field, the Forum, the lake and the casino, the terminals round their loop, the arches.
            void Oval(string hex, int layer, float x, float z, float rx, float rz) { for (int i = 0; i < 9; i++) { float a = -1 + i * 2f / 9, b = a + 2f / 9, w = rz * Mathf.Sqrt(1 - Mathf.Pow((a + b) / 2, 2)); M(hex, layer, x + a * rx, z - w, x + b * rx, z + w); } }
            Oval("#F1F3F4", 3, 996, 2360.5f, 92, 88); M("#5C9A48", 4, 972, 2310, 1020, 2410); Oval("#B4432F", 3, 774, 2430.5f, 47, 47); Oval("#6FB3C8", 3, 1197, 2303, 34, 46); M("#D9C7AE", 3, 1152, 2398, 1242, 2456); foreach (var (x, z) in new[] { (1058f, 942f), (1058, 874), (1058, 806), (1181, 806), (1181, 874), (1181, 942) }) M("#F4F1E8", 3, x, z, x + 21, z + 62); M("#F4F1E8", 3, 1084, 774, 1176, 786); Oval("#F7F5EE", 3, 1130, 862, 13, 13); foreach (float z in new[] { 790f, 902 }) M("#9FB0B8", 3, 868, z, 912, z + 96);
        }

        static void SouthDistricts(System.Action<string, float, float, float, float> D)
        {
            for (int i = southCells; i < Cells.Count; i++) { var c = Cells[i]; if (c.Kind == Lot.Keep) D(c.Name.Contains("pumps") ? "Inglewood Oil Field" : c.Name, c.R.xMin, c.R.yMin, c.R.xMax, c.R.yMax); }
            D("LAX", 838, LaxZ0, SoEndX, LaZ0 + 14); D("Century Boulevard", ArborX, LaZ0, SoEndX, 1680); D("Westchester", SoBackX, LaZ0 - 14, ArborX, 1570); D("Ladera Heights", SoBackX, 1570, FlorenceX, 2220); D("Inglewood", SoBackX, 1570, SoEndX, 2514); D("Playa Vista", 838, MarinaZ1, MarinaX1, LaxZ0);
        }
    }
}
