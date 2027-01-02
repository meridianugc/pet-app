using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The San Fernando Valley, over the hills from Los Angeles: up the 405 through Sepulveda Pass into Sherman Oaks and Van Nuys, or up
    /// Highland and Cahuenga past the Hollywood sign into North Hollywood; Burbank and Glendale to the east along the Ventura Freeway;
    /// over the Verdugo Mountains San Fernando, Sunland, Tujunga, La Crescenta and Montrose along Foothill Boulevard. The way on to the
    /// desert leaves at Roscoe Boulevard, over Newhall Pass. Everything stands at the town's height between its mountains. This file
    /// says where everything goes; the blocks are built like the city's (WestLABlocks.cs), the landmarks in WestValleySights.cs.
    public static partial class West
    {
        /// The boulevards by x, from the south (Ventura) to the north (Roscoe), and the avenues by z, from the west (Balboa) to the east (Chevy Chase).
        public const float VenturaX = -1720, MagnoliaX = -1866, VictoryX = -2006, ShermanX = -2120, RoscoeX = -2230, FootX0 = -2545, FootX1 = -2665, BurbankZ = 2050, GlendaleZ = 2830, VaFreeX = -1936, CahuengaZ = 2050, SunlandZ = 1920, VerdugoZ = 3220;
        public static readonly float[] VaX = { VenturaX, MagnoliaX, VictoryX, ShermanX, RoscoeX }, VaZ = { 690, 810, 920, 1030, 1140, 1270, 1400, 1530, 1660, 1790, SunlandZ, BurbankZ }, BuZ = { BurbankZ, 2180, 2310, 2440, 2570, 2700, GlendaleZ, 2960, 3090, VerdugoZ, 3350, 3480 };
        public static readonly float[] FootX = { FootX0, FootX1 }, FootZ = { 1640, 1780, SunlandZ, 2050, 2180, 2310, 2440, 2570, 2700, 2830, 2960, 3090, VerdugoZ, 3350 };
        /// The level ground: the west Valley, Burbank with Glendale, and the shelf under the San Gabriels.
        public static readonly Rect VaFlat = Rect.MinMaxRect(-2284, 668, -1666, 2072), BuFlat = Rect.MinMaxRect(-2284, 2040, -1812, 3502), FootFlat = Rect.MinMaxRect(-2719, 1618, -2491, 3372);
        public static bool InValleyLA(float x, float z, float pad = 0) => In(VaFlat, x, z, pad) || In(BuFlat, x, z, pad) || In(FootFlat, x, z, pad) || InPasadena(x, z, pad);
        static bool In(Rect r, float x, float z, float pad) => x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad;

        /// A road over the hills with land of its own made to fit it: from where to where along the coast, how wide the valley it lies in,
        /// how far to each side the land is cut to its shape.
        public class HillRoad { public Road R; public float X0, X1, Wide, Cut, Z0 = -1e9f, Z1 = 1e9f; public System.Func<float, float, bool> Only; public bool Has(float x, float z) => x <= X0 && x >= X1 && z >= Z0 && z <= Z1 && (Only == null || Only(x, z)); }
        public static readonly List<HillRoad> HillRoads = new List<HillRoad>();
        public static Road Newhall, Cahuenga, SunlandRoad, VerdugoRoad;
        static void Hill(Road r, float x0, float x1, float wide, float cut) { r.City = r.Country = true; HillRoads.Add(new HillRoad { R = r, X0 = x0, X1 = x1, Wide = wide, Cut = cut }); }

        /// Metres to the middle of the nearest road over the hills; far away anywhere none of them runs.
        public static float PassSide(float x, float z) { float best = 1e3f; foreach (var h in HillRoads) if (h.Has(x, z) && h.R.Near(x, z, 130)) best = Mathf.Min(best, h.R.Off(x, z, out _, out _)); return best; }
        public static bool ByHill(float x, float z, float pad) { foreach (var h in HillRoads) if (h.R.Near(x, z, pad) && h.R.Off(x, z, out _, out _) < pad) return true; return false; }
        /// Is this land made by the road that runs here?
        /// (planted: only where nothing grows, in the cuts of the big passes.)
        public static bool PassCut(float x, float z, bool planted = false) { foreach (var h in HillRoads) if ((!planted || h.Wide > 0) && h.Has(x, z) && h.R.Near(x, z, h.Cut) && h.R.Off(x, z, out _, out _) < h.Cut) return true; return false; }

        /// The Valley lies level between its mountains; they rise steeply right behind its last gardens.
        static float VaGround(float x, float z, float h)
        {
            if (x > -1380 || x < -3000 || z < 380 || z > 4460) return h; float near = 1e9f;
            foreach (var r in new[] { VaFlat, BuFlat, FootFlat, PasFlat }) { float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0); near = Mathf.Min(near, Mathf.Sqrt(dx * dx + dz * dz)); }
            if (near <= 0) return TownY - ArroyoCut(x, z); if (near > 330) return h;
            // Between two towns stands a whole ridge, with spurs and gullies running down it.
            float ridge = TownY + 62 + 70 * N(x * 0.0045f, z * 0.0045f) + 26 * (N(x * 0.021f, z * 0.021f) - 0.5f), spur = 0.8f + 0.45f * N(x * 0.013f + 7, z * 0.013f); if (x < -2284 && z > 1500 && z < 3700) h = Mathf.Max(h * 0.55f, ridge);
            return Mathf.Lerp(Mathf.Min(h, TownY + near * spur), h, Smooth(120, 330, near));
        }

        static void PlanValleyRoads()
        {
            const float T = TownY; Vector3 P(float x, float y, float z) => new Vector3(x, T + y, z);
            // Each boulevard changes its name from town to town.
            void Inland(float x, float half, bool main, float z, params (string name, float to)[] legs) { Road last = null; foreach (var (name, to) in legs) { var r = LaStreet(name, half, half >= 8 ? 4 : 3, half >= 8 ? 4 : 2, main, true, P(x, 0, z), P(x, 0, to)); if (last != null) { last.Next = r; r.Prev = last; } last = r; z = to; } }
            Inland(VenturaX, 8, true, 690, ("Ventura Blvd", BurbankZ)); Inland(MagnoliaX, 7, true, 690, ("Burbank Blvd", BurbankZ), ("Riverside Dr", 3480)); Inland(VictoryX, 8, true, 690, ("Victory Blvd", BurbankZ), ("Alameda Ave", GlendaleZ), ("Colorado St", 3480));
            Inland(ShermanX, 7, false, 690, ("Sherman Way", BurbankZ), ("Magnolia Blvd", GlendaleZ), ("Broadway", 3480)); Inland(RoscoeX, 8, true, 690, ("Roscoe Blvd", BurbankZ), ("Glenoaks Blvd", 3480));
            Inland(FootX0, 6, false, 1640, ("Fenwick St", 2440), ("Honolulu Ave", 3350)); Inland(FootX1, 8, true, 1640, ("Foothill Blvd", 3350));
            foreach (var (name, z, x0, x1, half) in new[]
            {
                ("Balboa Blvd", 690f, VenturaX, RoscoeX, 7f), ("Woodley Ave", 810, VenturaX, VictoryX, 6), ("Haskell Ave", 920, VenturaX, ShermanX, 6), ("Orion Ave", 1030, VenturaX, RoscoeX, 6), ("Sepulveda Blvd", 1140, VenturaX, RoscoeX, 8), ("Kester Ave", 1270, VenturaX, RoscoeX, 6), ("Van Nuys Blvd", 1400, VenturaX, RoscoeX, 8), ("Woodman Ave", 1530, VenturaX, RoscoeX, 7),
                ("Coldwater Canyon Ave", 1660, VenturaX, RoscoeX, 6), ("Laurel Canyon Blvd", 1790, VenturaX, RoscoeX, 7), ("Lankershim Blvd", SunlandZ, MagnoliaX, RoscoeX, 8), ("Cahuenga Blvd", CahuengaZ, VenturaX, RoscoeX, 7),
                ("Hollywood Way", 2180, MagnoliaX, ShermanX, 7), ("Buena Vista St", 2310, MagnoliaX, VictoryX, 6), ("Buena Vista St", 2310, ShermanX, RoscoeX, 6), ("Olive Ave", 2440, MagnoliaX, RoscoeX, 8), ("San Fernando Blvd", 2570, MagnoliaX, RoscoeX, 7), ("1st St", 2700, MagnoliaX, RoscoeX, 6),
                ("Western Ave", GlendaleZ, MagnoliaX, RoscoeX, 6), ("Central Ave", 2960, MagnoliaX, RoscoeX, 7), ("Brand Blvd", 3090, MagnoliaX, RoscoeX, 8), ("Glendale Ave", VerdugoZ, MagnoliaX, RoscoeX, 7), ("Verdugo Rd", 3350, MagnoliaX, RoscoeX, 6), ("Chevy Chase Dr", 3480, MagnoliaX, RoscoeX, 6),
                ("Maclay Ave", 1640, FootX0, FootX1, 6), ("Osborne St", 1780, FootX0, FootX1, 6), ("Sunland Blvd", SunlandZ, FootX0, FootX1, 7), ("Mt Gleason Ave", 2050, FootX0, FootX1, 6), ("Oro Vista Ave", 2180, FootX0, FootX1, 6), ("Commerce Ave", 2310, FootX0, FootX1, 6), ("Tujunga Canyon Blvd", 2440, FootX0, FootX1, 6),
                ("Lowell Ave", 2570, FootX0, FootX1, 6), ("Pennsylvania Ave", 2700, FootX0, FootX1, 6), ("La Crescenta Ave", 2830, FootX0, FootX1, 7), ("Ramsdell Ave", 2960, FootX0, FootX1, 6), ("Briggs Ave", 3090, FootX0, FootX1, 6), ("Ocean View Blvd", VerdugoZ, FootX0, FootX1, 7), ("Verdugo Blvd", 3350, FootX0, FootX1, 6),
            }) LaStreet(name, half, 3, half >= 8 ? 4 : 2, half >= 8, false, P(x0, 0, z), P(x1, 0, z));

            // Over the hills: from Highland Avenue past the sign, on to the desert, and to Foothill Boulevard at both ends of the Verdugos.
            Cahuenga = Lay("Cahuenga Blvd", 8, 1.4f, 4, true, P(-1290, 0, 2360), P(-1366, 1, 2360), P(-1430, 6.5f, 2326), P(-1488, 12.6f, 2258), P(-1536, 15, 2178), P(-1586, 9.6f, 2098), P(-1632, 3.6f, 2057), P(-1672, 0.8f, CahuengaZ), P(VenturaX, 0, CahuengaZ));
            Newhall = Lay("Antelope Valley Fwy", PassHalf, 1.4f, 4, true, P(RoscoeX, 0, FourOhFiveZ), P(-2312, 1, FourOhFiveZ), P(-2420, 10, 1110), P(-2540, 21, 1170), P(-2660, 25, 1232), P(-2790, 14, 1284), P(-2920, 1, HighwayZ), P(-3000, 0, HighwayZ));
            SunlandRoad = Lay("Sunland Blvd", 7, 1.4f, 2, true, P(RoscoeX, 0, SunlandZ), P(-2300, 0.8f, SunlandZ), P(-2348, 5.5f, SunlandZ + 8), P(-2388, 8.5f, SunlandZ + 11), P(-2428, 5.5f, SunlandZ + 8), P(-2476, 0.8f, SunlandZ), P(FootX0, 0, SunlandZ));
            VerdugoRoad = Lay("Verdugo Blvd", 7, 1.4f, 2, true, P(RoscoeX, 0, VerdugoZ), P(-2300, 0.8f, VerdugoZ), P(-2348, 5.5f, VerdugoZ - 9), P(-2388, 8.5f, VerdugoZ - 12), P(-2428, 5.5f, VerdugoZ - 9), P(-2476, 0.8f, VerdugoZ), P(FootX0, 0, VerdugoZ));
            Newhall.Next = Highway; Highway.Prev = Newhall; Hill(Newhall, VaFlat.xMin + 1 - 8, -3000, 420, 70); Hill(Cahuenga, LaTop - 8, VaFlat.xMax - 14, 190, 40); Hill(SunlandRoad, BuFlat.xMin - 7, FootFlat.xMax + 7, 90, 40); Hill(VerdugoRoad, BuFlat.xMin - 7, FootFlat.xMax + 7, 90, 40);

            // The Ventura Freeway the whole way along, the 405 over it from Ventura Boulevard to Roscoe.
            float Between(float q, params (float at, float y)[] k) { if (q <= k[0].at) return k[0].y; for (int i = 0; i + 1 < k.Length; i++) if (q <= k[i + 1].at) return Mathf.Lerp(k[i].y, k[i + 1].y, (q - k[i].at) / (k[i + 1].at - k[i].at)); return k[k.Length - 1].y; }
            var w = new List<Vector3>(); for (float z = 712; z <= 3468.1f; z += 4) w.Add(new Vector3(VaFreeX, Between(z, (712, FreeFoot), (810, FreeY), (3370, FreeY), (3468, FreeFoot)), z)); AddFreeway("Ventura Fwy", w);
            var n = new List<Vector3>(); for (float x = -1733; x >= -2217.1f; x -= 4) n.Add(new Vector3(x, Between(-x, (1733, FreeFoot), (1918, OverY), (1956, OverY), (2044, FreeY), (2112, FreeY), (2217, FreeFoot)), FourOhFiveZ)); AddFreeway("San Diego Fwy", n);
            Cloverleaf(VaFreeX, FourOhFiveZ); foreach (float z in new[] { 1660f, 2440, 3090 }) Diamond(z, true, VaFreeX);
        }

        // ---------- The blocks ----------

        /// Whole blocks that a landmark takes up: from x (north) to x (south), from z to z.
        static readonly (string name, float x0, float z0, float x1, float z1)[] VaKeeps =
        {
            ("Balboa Park", ShermanX, 690, VictoryX, 920), ("Van Nuys Airport", RoscoeX, 690, ShermanX, 1030), ("Valley City Hall", ShermanX, 1400, VictoryX, 1530), ("Galleria", MagnoliaX, 1270, VenturaX, 1400), ("Brewery", RoscoeX, 1270, ShermanX, 1400), ("Drive-in", RoscoeX, 1530, ShermanX, 1660), ("Big Bo's", RoscoeX, 2310, ShermanX, 2440), ("Universe Studios", MagnoliaX, 1790, VenturaX, 2050), ("NoHo playhouse", ShermanX, 1920, VictoryX, 2050),
            ("Burbank Airport", RoscoeX, 2050, ShermanX, 2310), ("Burbank studios", ShermanX, 2180, VictoryX, 2440), ("Burbank City Hall", RoscoeX, 2570, ShermanX, 2700), ("Fountain Court", ShermanX, 2960, VictoryX, 3090), ("Brand theater", RoscoeX, 3090, ShermanX, 3220),
            ("Sunland Park", FootX1, 2050, FootX0, 2180), ("Stone clubhouse", FootX1, 2310, FootX0, 2440), ("Stone church", FootX1, 2830, FootX0, 2960),
        };

        static void PlanValleyCells(System.Action<float, float, float, float> block)
        {
            int from = Cells.Count; bool Kept(float x, float z) { foreach (var q in VaKeeps) if (x > q.x0 && x < q.x1 && z > q.z0 && z < q.z1) return true; return false; }
            void Grid(float[] xs, float[] zs) { for (int j = 0; j + 1 < zs.Length; j++) for (int i = 0; i + 1 < xs.Length; i++) if (!Kept((xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2)) block(xs[i + 1], zs[j], xs[i], zs[j + 1]); }
            Grid(VaX, VaZ); Grid(new[] { MagnoliaX, VictoryX, ShermanX, RoscoeX }, BuZ); Grid(FootX, FootZ);
            foreach (var (name, x0, z0, x1, z1) in VaKeeps) { block(x0, z0, x1, z1); var c = Cells[Cells.Count - 1]; c.Kind = Lot.Keep; c.Name = name; }
            for (int i = from; i < Cells.Count; i++) Cells[i].Valley = true;
        }

        static void VaKind(Cell c, float x, float z)
        {
            void Is(Lot k, int least, int most, bool busy) { c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; } int dice = (c.N * 7 + 3) % 5;
            if (x < FootFlat.xMax)
            {
                // San Fernando's mall, Sunland and Tujunga with their old shops on Foothill, La Crescenta's homes, Montrose under its oaks.
                if (z < 1780) Is(Lot.Shops, 1, 2, true); else if (z < SunlandZ) Is(Lot.Flats, 1, 2, true); else if (z > 3090) Is(Lot.Shops, 1, 2, true); else if (z > 2180 && z < 2440) Is(Lot.Shops, 1, 2, true); else Is(dice == 0 ? Lot.Flats : Lot.Homes, 1, 2, true); return;
            }
            if (x > VictoryX && x < MagnoliaX) { Is(Lot.Under, 1, 3, true); return; } if (z > 1030 && z < 1140) { Is(Lot.Under, 1, 2, false); return; }
            if (x > MagnoliaX) { if (z > 1140 && z < 1530) Is(Lot.Mid, 3, 12, true); else Is(z > 1660 || dice < 3 ? Lot.Shops : Lot.Flats, 1, 3, true); return; }   // Ventura Boulevard: Encino, Sherman Oaks, Studio City
            if (z < BurbankZ)
            {
                if (z < 1030) { Is(dice < 3 ? Lot.Homes : Lot.Flats, 1, 2, x > ShermanX); return; } if (z < 1270) { Is(dice < 3 ? Lot.Arts : Lot.Shops, 1, 2, true); return; } if (z < 1530) { Is(x > ShermanX ? Lot.Mid : Lot.Shops, 1, x > ShermanX ? 7 : 2, true); return; }   // Van Nuys and its boulevard
                if (z > 1790) { Is(x > ShermanX ? Lot.Mid : dice < 2 ? Lot.Arts : Lot.Shops, 1, x > ShermanX ? 9 : 3, true); return; }   // the NoHo arts district
                Is(dice < 3 ? Lot.Homes : dice == 3 ? Lot.Flats : Lot.Shops, 1, 2, dice != 1); return;
            }
            if (z < GlendaleZ) { if (z > 2440 && z < 2700) Is(x > ShermanX ? Lot.Shops : Lot.Mid, 1, x > ShermanX ? 3 : 8, true); else if (x > ShermanX && z < 2310) Is(Lot.Mid, 3, 11, true); else Is(dice < 3 ? Lot.Homes : Lot.Flats, 1, 2, dice != 0); return; }
            if (z > 2960 && z < VerdugoZ) { Is(x > ShermanX ? Lot.Mid : Lot.Tall, x > ShermanX ? 3 : 10, x > ShermanX ? 10 : 22, true); return; } Is(z > 3350 || dice < 2 ? Lot.Homes : dice < 4 ? Lot.Flats : Lot.Shops, 1, 3, dice != 1);
        }

        /// The last rows of gardens round the edge, looking at their street.
        static void PlanValleyHomes(System.Action<float, float, bool, float, float, float[]> rows)
        {
            rows(VenturaX, 12, true, 704, 2036, new[] { 810f, 920, 1030, FourOhFiveZ - 6, FourOhFiveZ + 6, 1140, 1270, 1400, 1530, 1660, 1790 }); rows(RoscoeX, 12, false, 704, 3468, new[] { 1030f, FourOhFiveZ - 6, FourOhFiveZ + 6, 1140, 1270, 1400, 1530, 1660, 1790, SunlandZ, 2050, 2310, 2440, 2570, 2700, 2830, 2960, 3090, VerdugoZ, 3350 });
            rows(MagnoliaX, 11, true, 2066, 3468, new[] { 2180f, 2310, 2440, 2570, 2700, 2830, 2960, 3090, VerdugoZ, 3350 }); float[] foot = { 1780, SunlandZ, 2050, 2180, 2310, 2440, 2570, 2700, 2830, 2960, 3090, VerdugoZ }; rows(FootX0, 9, true, 1654, 3338, foot); rows(FootX1, 12, false, 1654, 3338, foot);
        }

        // ---------- Limits, names, map ----------

        /// The fence along a road over the hills, a step from its shoulder on both sides, from one town's edge to the next one's.
        static void HillFence(EdgeAdd add, Road r, float x0, float z0, float x1, float z1)
        {
            float off = r.Half + 4; foreach (int e in new[] { -1, 1 })
            {
                // Going north the inland side is on the right.
                var l = new List<Vector2> { new Vector2(x0, z0 + e * off) }; for (float s = 0; s < r.Len; s += 24) { var p = r.At(s, out var d); if (p.x > x0 - 14 || p.x < x1 + 14) continue; d.y = 0; d.Normalize(); l.Add(new Vector2(p.x + d.z * e * off, p.z - d.x * e * off)); } l.Add(new Vector2(x1, z1 + e * off)); add(Rim.Fence, null, l.ToArray());
            }
        }

        static void PlanValleyEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float S = -1666, M = -1812, N = -2284, W = 677.5f, C = 2062.5f, E = 3492.5f, F0 = -2491, F1 = -2719, A = 1627.5f, B = 3362.5f, Big = PassHalf + 4, Small = 11;
            // Round the Valley's floor, open where the roads leave it, then round the shelf under the mountains.
            add(Rim.Wall, null, V(S, W), V(N, W)); Gapped(add, S, W, FourOhFiveZ - Big, (810, Mulholland.Half)); Gapped(add, S, FourOhFiveZ + Big, CahuengaZ - 12, (1270, Glen.Half), (1660, Coldwater.Half), (1790, Laurel.Half)); add(Rim.Wall, null, V(S, C), V(M, C), V(M, E), V(VictoryX + 12.3f, E)); add(Rim.Wall, null, V(VictoryX - 12.3f, E), V(N, E)); PlanPasadenaEdges(add);
            add(Rim.Fence, null, V(N, W), V(N, 690 - TopangaOn.Half - 4)); add(Rim.Fence, null, V(N, 690 + TopangaOn.Half + 4), V(N, FourOhFiveZ - Big)); add(Rim.Fence, null, V(N, FourOhFiveZ + Big), V(N, SunlandZ - Small)); add(Rim.Fence, null, V(N, SunlandZ + Small), V(N, VerdugoZ - Small)); add(Rim.Fence, null, V(N, VerdugoZ + Small), V(N, E));
            add(Rim.Fence, null, V(F0, SunlandZ - Small), V(F0, A), V(F1, A), V(F1, B), V(F0, B), V(F0, VerdugoZ + Small)); add(Rim.Fence, null, V(F0, VerdugoZ - Small), V(F0, SunlandZ + Small));
            PlanHillRims(add); HillFence(add, SunlandRoad, N, SunlandZ, F0, SunlandZ); HillFence(add, VerdugoRoad, N, VerdugoZ, F0, VerdugoZ); HillFence(add, Newhall, N, FourOhFiveZ, DzX1, HighwayZ);
        }

        static void ValleyDistricts(System.Action<string, float, float, float, float> D)
        {
            foreach (var (name, x0, z0, x1, z1) in VaKeeps) D(name, x0, z0, x1, z1);
            D("Encino", -1990, 640, -1640, 1030); D("Sherman Oaks", -1936, 1030, -1640, 1595); D("Studio City", -1936, 1595, -1640, 2072); D("Van Nuys", -2300, 640, -1936, 1595); D("North Hollywood", -2300, 1595, -1936, 2050); D("Burbank", -2300, 2050, -1800, 2830); D("Glendale", -2300, 2830, -1800, 3510);
            D("San Fernando", -2730, 1600, -2480, 1910); D("Sunland", -2730, 1910, -2480, 2245); D("Tujunga", -2730, 2245, -2480, 2570); D("La Crescenta", -2730, 2570, -2480, 3080); D("Montrose", -2730, 3080, -2480, 3380);
            D("Sepulveda Pass", -1666, 900, -1104, 1300); D("Cahuenga Pass", -1666, 1990, -1344, 2400); D("Newhall Pass", -3092, 900, -2284, 1420); D("Verdugo Mountains", -2491, 1500, -2284, 3600); D("San Fernando Valley", -2730, 640, -1640, 3600);
        }

        static void PlanValleyMap(System.Action<string, int, float, float, float, float> M)
        {
            foreach (var r in new[] { VaFlat, BuFlat, FootFlat }) M("#D9D3C6", 1, r.xMin, r.yMin, r.xMax, r.yMax);
        }
    }
}
