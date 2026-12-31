using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The high desert north of the mountains: the Antelope Valley Freeway climbs out of Los Angeles over the pass and comes down to
    /// Palmdale and Lancaster. Two small towns on their own grids, long straight roads between them, and everything that lies out
    /// there: the plant with its black jets, the plane graveyard, the dry lake, the poppies, the aqueduct. All of it flat, at the
    /// town's height. This file says where everything goes; WestDesertBuild.cs and WestDesertSights.cs make it.
    public static partial class West
    {
        public const float DzX0 = -6250, DzX1 = -3092, DzZ0 = 930, DzZ1 = 4040, DzFrom = -2900, AqueductX = -3070, PassHalf = 10.5f, HighwayZ = 1300;
        static readonly Rect dzFlat = Rect.MinMaxRect(-6330, 880, -3000, 4110);
        /// The two towns' streets: x of those that run inland, z of those that run north.
        public static readonly float[] PalmX = { -3150, -3270, -3390, -3510, -3630, -3750 }, PalmZ = { HighwayZ, 1460, 1620, 1780, 1930, 2090, 2240 }, LancX = { -5100, -5225, -5350, -5480, -5610 }, LancZ = { HighwayZ, 1460, 1620, 1780, 1930, 2090 };
        /// Where the towns stand, with the last gardens round them.
        public static readonly Rect PalmTown = Rect.MinMaxRect(-3795, 1285, -3112, 2285), LancTown = Rect.MinMaxRect(-5655, 1285, -5062, 2135);
        /// Places with something of their own on them: nothing grows there by itself.
        public static readonly (string name, Rect r)[] DzPlaces =
        {
            ("Blackbird Airpark", Rect.MinMaxRect(-4244, 1850, -4163, 2010)), ("Plant 42", Rect.MinMaxRect(-4540, 1860, -4252, 3230)), ("Plane graveyard", Rect.MinMaxRect(-6170, 2200, -5760, 3180)), ("Poppy reserve", Rect.MinMaxRect(-5560, 940, -4840, 1270)),
            ("Dry lake", Rect.MinMaxRect(-6200, 3370, -4420, 4032)), ("Devil's Punchbowl", Rect.MinMaxRect(-3440, 3400, -3110, 4020)), ("Solar farm", Rect.MinMaxRect(-4110, 2760, -3850, 3230)), ("Joshua Tree Inn", Rect.MinMaxRect(-4700, 1318, -4612, 1448)),
        };
        public static Rect DzPlace(string name) { foreach (var (n, r) in DzPlaces) if (n == name) return r; return default; }

        /// The road over the mountains, from Sunset Boulevard where the 405 ends to the edge of the desert.
        public static Road Pass, Highway;
        public static bool InDesert(float x, float z, float pad = 0) => x > dzFlat.xMin - pad && x < dzFlat.xMax + pad && z > dzFlat.yMin - pad && z < dzFlat.yMax + pad;
        /// Which part of the land a road belongs to: 0 the coast, 1 Los Angeles, 2 the desert with its pass.
        public static int Region(Road r) => !r.City ? 0 : InMountains(r.P[0].x, r.P[r.P.Count - 1].z) ? 4 : r.P[r.P.Count - 1].z > TxFrom ? 3 : r == Pass || r.P[0].x < DzFrom ? 2 : 1;

        /// The desert lies level, and the pass is a valley through the mountains with the road at its bottom.
        static float DzGround(float x, float z, float h)
        {
            if (x > -1050 || z > 4700) return h;
            if (x < -2400)
            {
                float dx = Mathf.Max(dzFlat.xMin - x, x - dzFlat.xMax, 0), dz = Mathf.Max(dzFlat.yMin - z, z - dzFlat.yMax, 0); if (dx <= 0 && dz <= 0) return TownY;
                h = Mathf.Lerp(h, TownY, 1 - Smooth(0, 460, Mathf.Sqrt(dx * dx + dz * dz))); if (z > dzFlat.yMax) h = Mathf.Lerp(TownY, h, Smooth(20, 300, Mathf.Abs(x + 4150)));     // where US 40 leaves for the mountains
            }
            if (Pass != null && x > -3100 && z > Pass.Box.yMin - 430 && z < Pass.Box.yMax + 430) { float lat = Pass.Off(x, z, out float y, out _); if (lat < 420) h = Mathf.Lerp(y, h, Smooth(15, 420, lat)); }
            return h;
        }
        /// Metres to the middle of the pass road; far away anywhere it doesn't run.
        public static float PassSide(float x, float z) => x > -1112 || x < -3000 || z < Pass.Box.yMin - 130 || z > Pass.Box.yMax + 130 ? 1e3f : Pass.Off(x, z, out _, out _);

        static void PlanDesertRoads()
        {
            const float T = TownY; Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            Pass = Lay("Antelope Valley Fwy", PassHalf, 1.4f, 4, true, P(-1050, T, FourOhFiveZ), P(-1130, T + 1, FourOhFiveZ), P(-1330, T + 13, 1108), P(-1580, T + 32, 1172), P(-1850, T + 52, 1132), P(-2030, T + 58, 1064), P(-2220, T + 52, 1040), P(-2500, T + 31, 1130), P(-2760, T + 10, 1262), P(-2920, T + 1, HighwayZ), P(-3000, T, HighwayZ));
            Pass.City = Pass.Country = true;
            Road Go(string name, float half, bool main, bool country, Vector3 a, Vector3 b) { var r = LaStreet(name, half, country ? 1.4f : 3, half >= 8 ? 4 : 2, main, Mathf.Abs(a.x - b.x) < 0.1f, a, b); r.Country = country; return r; }
            // Out of town a street loses its sidewalks and goes on between the Joshua trees.
            Road Inland(string name, float x, float half, bool main, params (float to, bool country)[] legs) { Road first = null, last = null; float z = HighwayZ; foreach (var (to, country) in legs) { var r = Go(name, half, main, country, P(x, T, z), P(x, T, to)); if (last != null) { last.Next = r; r.Prev = last; } first ??= r; last = r; z = to; } return first; }
            Road North(string name, float z, float half, bool main, float x, params (float to, bool country)[] legs) { Road first = null, last = null; foreach (var (to, country) in legs) { var r = Go(name, half, main, country, P(x, T, z), P(to, T, z)); if (last != null) { last.Next = r; r.Prev = last; } first ??= r; last = r; x = to; } return first; }
            Highway = North("Antelope Valley Fwy", HighwayZ, PassHalf, true, -3000, (-5610, true)); Pass.Next = Highway; Highway.Prev = Pass;
            Inland("Avenue S", -3150, 7, true, (2240, false), (3300, true)); Inland("Avenue R-8", -3270, 6, false, (2240, false)); Inland("Avenue R", -3390, 7, false, (2240, false)); Inland("Palmdale Blvd", -3510, 8, true, (2240, false), (3300, true)); Inland("Avenue Q", -3630, 6, false, (2240, false)); Inland("Technology Dr", -3750, 7, false, (2240, false));
            Inland("Avenue P", -4150, 7, true, (3300, true)); Inland("Avenue M", -4600, 7, true, (3300, true));
            Inland("Avenue K", -5100, 7, true, (2090, false), (3300, true)); Inland("Avenue J-8", -5225, 6, false, (2090, false)); Inland("Avenue J", -5350, 7, true, (2090, false), (3300, true)); Inland("Lancaster Blvd", -5480, 7, true, (2090, false)); Inland("Avenue I", -5610, 7, true, (2090, false), (3300, true));
            North("10th St W", 1460, 7, false, -3150, (-3750, false), (-5100, true), (-5610, false)); North("Division St", 1620, 6, false, -3150, (-3750, false)); North("Division St", 1620, 6, false, -5100, (-5610, false));
            North("Sierra Hwy", 1780, 8, true, -3150, (-3750, false), (-5100, true), (-5610, false)); North("10th St E", 1930, 6, false, -3150, (-3750, false)); North("10th St E", 1930, 6, false, -5100, (-5610, false));
            North("20th St E", 2090, 7, false, -3150, (-3750, false), (-4150, true)); North("20th St E", 2090, 7, false, -4600, (-5100, true), (-5610, false)); North("25th St E", 2240, 6, false, -3150, (-3750, false)); North("47th St E", 2700, 6, false, -3150, (-4150, true)); North("90th St E", 3300, 7, true, -3150, (-5610, true));
        }

        /// The blocks of both towns, and the open desert in squares.
        static void PlanDesertCells(System.Action<float, float, float, float> block)
        {
            foreach (var (xs, zs) in new[] { (PalmX, PalmZ), (LancX, LancZ) }) for (int j = 0; j + 1 < zs.Length; j++) for (int i = 0; i + 1 < xs.Length; i++) block(xs[i + 1], zs[j], xs[i], zs[j + 1]);
            const int A = 20, B = 20; float u = (DzX1 - DzX0) / A, v = (DzZ1 - DzZ0) / B;
            for (int i = 0; i < A; i++) for (int j = 0; j < B; j++)
                {
                    var r = new Rect(DzX0 + i * u, DzZ0 + j * v, u, v); if (Within(PalmTown, r) || Within(LancTown, r)) continue; bool taken = false; foreach (var (n, q) in DzPlaces) taken |= Within(q, r); if (taken) continue; Cells.Add(new Cell { N = Cells.Count, R = r, Kind = Lot.Desert });
                }
            static bool Within(Rect big, Rect r) => r.xMin >= big.xMin - 1 && r.xMax <= big.xMax + 1 && r.yMin >= big.yMin - 1 && r.yMax <= big.yMax + 1;
        }

        static void DzKind(Cell c, float x, float z)
        {
            void Is(Lot k, int least, int most, bool busy) { c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; } int dice = (c.N * 7 + 3) % 5;
            if (x < -5000)
            {
                // Lancaster: its boulevard with shops on both sides, a few office blocks, homes behind.
                if (x < -5350) { Is(z < 1780 ? Lot.Shops : dice < 3 ? Lot.Shops : Lot.Flats, 1, z < 1780 ? 3 : 2, true); return; } if (x < -5225 && z < 1620) { Is(Lot.Mid, 2, 5, true); return; } Is(dice == 0 ? Lot.Flats : Lot.Homes, 1, 2, dice == 0 || x < -5225 && dice < 3); return;
            }
            if (x < -3390 && x > -3630) { Is(dice == 4 ? Lot.Flats : Lot.Shops, 1, 2, true); return; } if (x < -3630 && z < 1780) { Is(dice < 2 ? Lot.Mid : Lot.Under, 1, 3, false); return; } Is(Lot.Homes, 1, 1, z > 1780 && z < 1930);
        }

        /// The last rows of gardens round the towns, looking at their street.
        static void PlanDesertHomes(System.Action<float, float, bool, float, float, float[]> rows)
        {
            rows(-3750, 10, false, 1960, 2228, new[] { 2090f }); rows(-5100, 10, true, 1474, 2078, new[] { 1620f, 1780, 1930 });
        }

        /// Is there room for something that grows here, r metres round? The same answer for the real desert and its far twin.
        public static bool DzOpen(float x, float z, float r)
        {
            if (x < DzX0 + 3 + r || x > DzX1 - 3 - r || z < DzZ0 + 3 + r || z > DzZ1 - 3 - r) return false; var at = new Vector2(x, z);
            foreach (var t in new[] { PalmTown, LancTown }) if (Grown(t, r).Contains(at)) return false; foreach (var (_, q) in DzPlaces) if (Grown(q, r).Contains(at)) return false; if (AtDzStop(x, z, r)) return false; return RoadAt(x, z, 2.4f + r) == null;
            static Rect Grown(Rect q, float r) => Rect.MinMaxRect(q.xMin - r, q.yMin - r, q.xMax + r, q.yMax + r);
        }
        public struct Joshua { public Vector3 At; public float High; public int Seed; }
        /// The Joshua trees of a square of desert: in loose groves, thinner towards the dry lake.
        public static List<Joshua> JoshuasOf(Cell c)
        {
            var l = new List<Joshua>(); var rng = new System.Random(c.N * 31 + 7); int n = Mathf.RoundToInt(Mathf.Lerp(24, 5, Mathf.Clamp01((c.R.center.y - 1500) / 2300)) * (0.55f + 0.9f * (float)rng.NextDouble()));
            for (int i = 0; i < n; i++) { float x = c.R.xMin + (float)rng.NextDouble() * c.R.width, z = c.R.yMin + (float)rng.NextDouble() * c.R.height, h = 2.6f + (float)rng.NextDouble() * (float)rng.NextDouble() * 6; if (DzOpen(x, z, 1.6f)) l.Add(new Joshua { At = new Vector3(x, 0, z), High = h, Seed = rng.Next(1000) }); }
            return l;
        }

        // ---------- Limits, names, map ----------

        /// The fences along the pass, a step away from its shoulders, then the ranch fence round the whole desert.
        static void PlanDesertEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float Off = PassHalf + 1.4f + 2.6f;
            Vector2[] Side(int e) { var l = new List<Vector2> { V(LaHills, FourOhFiveZ + e * Off) }; for (float s = 72; s < Pass.Len - 10; s += 24) { var p = Pass.At(s, out var d); d.y = 0; d.Normalize(); l.Add(V(p.x + d.z * e * Off, p.z - d.x * e * Off)); } l.Add(V(DzX1, HighwayZ + e * Off)); l.Add(V(DzX1, e > 0 ? DzZ1 : DzZ0)); return l.ToArray(); }
            add(Rim.Fence, null, Side(1)); add(Rim.Fence, null, Side(-1)); add(Rim.Fence, null, V(DzX1, DzZ1), V(-4150 + MtRim, DzZ1)); add(Rim.Fence, null, V(-4150 - MtRim, DzZ1), V(DzX0, DzZ1), V(DzX0, DzZ0), V(DzX1, DzZ0));
        }

        static void DesertDistricts(System.Action<string, float, float, float, float> D)
        {
            foreach (var (name, r) in DzPlaces) D(name, r.xMin, r.yMin, r.xMax, r.yMax);
            D("The BLVD", -5496, 1300, -5464, 2090); D("Lancaster", LancTown.xMin, LancTown.yMin, LancTown.xMax, LancTown.yMax); D("Palmdale", PalmTown.xMin, PalmTown.yMin, PalmTown.xMax, PalmTown.yMax); D("Sepulveda Pass", -2000, 900, -1104, 1300); D("Soledad Pass", -3092, 900, -2000, 1420);
            D("Quartz Hill", -4840, 900, -3092, 1780); D("Littlerock", -3850, 2285, -3000, 4100); D("Edwards", -6330, 3230, -4420, 4100); D("Antelope Valley", -6330, 900, -3000, 4110);
        }

        static void PlanDesertMap(System.Action<string, int, float, float, float, float> M)
        {
            M("#E3D2A8", 0, dzFlat.xMin, dzFlat.yMin, dzFlat.xMax, dzFlat.yMax); foreach (var t in new[] { PalmTown, LancTown }) M("#D9D3C6", 1, t.xMin, t.yMin, t.xMax, t.yMax); foreach (var (z0, z1) in new[] { (DzZ0, 1255f), (1345, DzZ1) }) M("#6FA8BC", 2, AqueductX - 7, z0, AqueductX + 7, z1);
            void Is(string name, string hex) { var r = DzPlace(name); M(hex, 1, r.xMin, r.yMin, r.xMax, r.yMax); } Is("Dry lake", "#F0E8D2"); Is("Poppy reserve", "#EFA04A"); Is("Plant 42", "#B9B5AA"); Is("Plane graveyard", "#D3C39C"); Is("Devil's Punchbowl", "#C98F66"); Is("Solar farm", "#4E6480");
        }
    }
}
