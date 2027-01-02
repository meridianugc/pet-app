using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Topanga Canyon Boulevard past where it used to be shut: up the canyon from the beach, over the mountains at the top of Topanga, and down
    /// in two long bends to the west end of the Valley at Balboa Boulevard. Runs after every other road, so that all of those keep their places.
    public static partial class West
    {
        public static Road TopangaOn;
        static readonly Rect topangaBox = Rect.MinMaxRect(-2700, 66, -1990, 980);

        /// Found with the lay/Ridge4.cs tool, like those on Mulholland Drive.
        static readonly (float x0, float z0, float x1, float z1, float y, int ox, int oz, bool view)[] topangaAt =
        {
            (-2460.6f, 185.8f, -2427.6f, 210.2f, 22.3f, -1, 0, false), (-2279.1f, 314.5f, -2246.1f, 338.9f, 50.7f, 1, 0, false), (-2278.1f, 346.0f, -2245.1f, 370.4f, 54.8f, 1, 0, false), (-2441.8f, 447.1f, -2408.8f, 471.5f, 63.2f, -1, 0, true), (-2442.3f, 477.8f, -2409.3f, 502.2f, 59.9f, -1, 0, false),
            (-2379.1f, 535.0f, -2354.7f, 568.0f, 54.0f, 0, 1, false), (-2359.6f, 486.5f, -2335.2f, 519.5f, 51.2f, 0, -1, false), (-2347.7f, 538.7f, -2323.3f, 571.7f, 49.4f, 0, 1, false), (-2327.9f, 490.3f, -2303.5f, 523.3f, 46.4f, 0, -1, false), (-2414.2f, 655.8f, -2381.2f, 680.2f, 10.4f, -1, 0, false), (-2336.7f, 712.8f, -2312.3f, 745.8f, 2.3f, 0, 1, false),
        };

        static void PlanTopanga()
        {
            int a = Topanga.P.FindLastIndex(p => p.z <= 58); Vector3 P(float x, float y, float z) => new Vector3(x, y, z); Topanga.Stop = 1e9f;
            TopangaOn = Close(Rest(Topanga, "Topanga Canyon Blvd", a, Topanga.P[a], P(-2300, 24, 104), P(-2332, 32, 140), P(-2385, 41, 165), P(-2420, 49, 207), P(-2398, 57, 250), P(-2345, 65, 275), P(-2297, 72, 312), P(-2287, 79, 362), P(-2322, 84, 407), P(-2375, 86, 432), P(-2402, 84, 477), P(-2372, 78, 522),
                P(-2312, 70, 534), P(-2264, 61, 560), P(-2262, 53, 600), P(-2302, 44, 626), P(-2352, 34, 646), P(-2374, 26, 684), P(-2343, 20, 706), P(-2304, TownY, 692), P(-2284, TownY, 690), P(RoscoeX, TownY, 690)));
            float y0 = TopangaOn.P[0].y; Even(TopangaOn, (Topanga.P[a].x, y0, Topanga.P[a].z), (-2375, 84, 432), (-2304, TownY + 0.6f, 692), (-2284, TownY, 690), (RoscoeX, TownY, 690)); Flat(TopangaOn, -2409, 234);
            Hill(TopangaOn, 1e4f, -1e4f, 0, 40); TopangaOn.Bank = 150; var h = HillRoads[HillRoads.Count - 1]; h.Z0 = 70;
            fits.Add(new Fit(new[] { TopangaOn }, topangaBox, (x, z) => Mathf.Min((z - 66) * 0.5f, Mathf.Max(-2286 - x, 666 - z)), 260));
        }

        /// From an old gate's posts to where the new fences begin, so nobody slips through between the two.
        static void Posts(EdgeAdd add, Road r, Vector2 east, Vector2 west)
        {
            var p = r.At(2, out _); var d = r.Dir(2); d.y = 0; d.Normalize(); foreach (var (post, e) in new[] { (east, 1), (west, -1) }) { var q = new Vector2(p.x + d.z * e * (r.Half + 4), p.z - d.x * e * (r.Half + 4)); if ((q - post).magnitude > 12) q = new Vector2(p.x - d.z * e * (r.Half + 4), p.z + d.x * e * (r.Half + 4)); add(Rim.Fence, null, new[] { post, q }); }
        }

        static void PlanTopangaEdges(EdgeAdd add, Vector2 east, Vector2 west)
        {
            Posts(add, TopangaOn, east, west);
            var p = TopangaOn.At(2, out _); var d = TopangaOn.Dir(2); d.y = 0; d.Normalize(); foreach (var (post, e) in new[] { (east, 1), (west, -1) }) { var q = new Vector2(p.x + d.z * e * (TopangaOn.Half + 4), p.z - d.x * e * (TopangaOn.Half + 4)); if ((q - post).magnitude > 12) q = new Vector2(p.x - d.z * e * (TopangaOn.Half + 4), p.z + d.x * e * (TopangaOn.Half + 4)); add(Rim.Fence, null, new[] { post, q }); }
            Rims(add, new[] { TopangaOn, MulHwy }, Shelves.FindAll(s => s.R.xMax < -2200), q => q.x < -4400 ? q.y - MulHwy.P[0].z - 0.2f : q.x < -2480 ? 1 : Mathf.Min(q.y - topangaFrom, Mathf.Max(-2284 - q.x, 677.5f - q.y)));
        }
        /// For the test that walks the edge: between the fences of the roads laid over the hills, or on a level place beside one.
        public static bool OnHillRoad(float x, float z)
        {
            foreach (var r in new[] { Mulholland, Laurel, Coldwater, Glen, Entrada, SunsetOn, TopangaOn, MulHwy, GettyDrive, VermontCanyon, Jefferson, VillaDrive, ArroyoDrive }) if (r.Near(x, z, r.Half + 6) && r.Off(x, z, out _, out _) < r.Half + 5.5f) return true;
            return AtShelf(x, z, 1.5f);
        }
        static float topangaFrom => TopangaOn.P[0].z + 0.2f;
    }
}
