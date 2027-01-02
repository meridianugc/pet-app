using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Mulholland Highway: Malibu Canyon goes on past where it used to be shut, up into the Santa Monica Mountains, along the ridge with the
    /// ocean on one side and the desert on the other, and down to Topanga. Runs after every other road, so that all of those keep their places.
    public static partial class West
    {
        public static Road MulHwy;
        static readonly Rect highwayBox = Rect.MinMaxRect(-4760, -560, -2380, 560);
        static float HighwayIn(float x, float z) => PocketPet.Num.Min(Mathf.Min((z - C(x) - 150) * 0.5f, z - C(x) - 330 + Mathf.Max(0, x + 4140) * 2), 548 - z, -2392 - x, x + 4750);      // never on the level ground round the Country Mart

        /// Found with the lay/Hwy.cs tool: thirteen homes and three places to stop over the ocean.
        static readonly (float x0, float z0, float x1, float z1, float y, int ox, int oz, bool view)[] highwayAt =
        {
            (-4536.8f, -168.8f, -4512.4f, -135.8f, 11.5f, 0, 1, false), (-4420.4f, -275.3f, -4396.0f, -242.3f, 29.6f, 0, -1, false), (-4286.1f, -132.2f, -4261.7f, -99.2f, 54.2f, 0, 1, false), (-4155.2f, -244.9f, -4130.8f, -211.9f, 72.2f, 0, -1, true), (-4006.0f, -86.6f, -3981.6f, -53.6f, 81.3f, 0, 1, false), (-3873.5f, -204.9f, -3849.1f, -171.9f, 86.1f, 0, -1, false),
            (-3730.4f, -51.9f, -3706.0f, -18.9f, 93.2f, 0, 1, false), (-3602.5f, -164.9f, -3578.1f, -131.9f, 98.8f, 0, -1, true), (-3455.2f, -7.4f, -3430.8f, 25.6f, 104.6f, 0, 1, false), (-3327.1f, -118.3f, -3302.7f, -85.3f, 103.0f, 0, -1, false), (-3177.1f, 42.2f, -3152.7f, 75.2f, 91.7f, 0, 1, false), (-3045.6f, -70.8f, -3021.2f, -37.8f, 80.6f, 0, -1, true),
            (-2903.6f, 92.9f, -2879.2f, 125.9f, 64.9f, 0, 1, false), (-2796.7f, -2.4f, -2772.3f, 30.6f, 55.4f, 0, -1, false), (-2652.7f, 172.1f, -2628.3f, 205.1f, 40.6f, 0, 1, false), (-2594.7f, 113.9f, -2570.3f, 146.9f, 37.0f, 0, -1, false),
        };
        static bool OnHighway(Shelf s) => s.R.xMax < -2480;

        static void PlanHighway()
        {
            int a = MalibuCanyon.P.FindLastIndex(p => p.z <= C(-4600) + 372); Vector3 P(float x, float y, float z) => new Vector3(x, y, z); MalibuCanyon.Stop = 1e9f;
            MulHwy = Close(Rest(MalibuCanyon, "Mulholland Hwy", a, MalibuCanyon.P[a], P(-4590, 18, -266), P(-4572, 25, -215), P(-4535, 33, -180), P(-4485, 41, -182), P(-4440, 49, -215), P(-4390, 57, -235), P(-4340, 64, -215), P(-4308, 71, -170), P(-4262, 78, -140), P(-4208, 84, -150), P(-4165, 89, -190), P(-4115, 94, -205),
                P(-4062, 98, -180), P(-4030, 101, -130), P(-3985, 104, -95), P(-3930, 107, -105), P(-3890, 109, -145), P(-3838, 111, -165), P(-3785, 113, -140), P(-3755, 115, -90), P(-3708, 117, -60), P(-3655, 118, -72), P(-3610, 119, -112), P(-3556, 120, -125),
                P(-3505, 121, -95), P(-3478, 122, -45), P(-3430, 123, -15), P(-3375, 124, -28), P(-3330, 124, -68), P(-3275, 124, -78), P(-3228, 123, -45), P(-3200, 122, 5), P(-3150, 120, 35), P(-3095, 117, 20), P(-3050, 114, -20), P(-2996, 111, -30),
                P(-2950, 107, 5), P(-2925, 103, 55), P(-2880, 99, 85), P(-2825, 95, 72), P(-2780, 91, 40), P(-2728, 87, 45), P(-2695, 83, 90), P(-2672, 79, 140), P(-2625, 75, 165), P(-2572, 70, 155), P(-2530, 66, 180), P(-2495, 62, 225),
                P(-2455, 57, 240), P(-2409, 54, 234)));
            var q = MalibuCanyon.P[a]; MulHwy.Lanes = 2; float y = TopangaOn.P[0].y, best = 1e9f; foreach (var p in TopangaOn.P) { float d = (p.x + 2409) * (p.x + 2409) + (p.z - 234) * (p.z - 234); if (d < best) { best = d; y = p.y; } }
            Even(MulHwy, (q.x, q.y, q.z), (-4062, 97, -180), (-3375, 124, -28), (-2450, y + 1.2f, 240), (-2409, y, 234)); Flat(MulHwy, q.x, q.z); Flat(MulHwy, -2409, 234);
            MulHwy.Onto = new[] { TopangaOn }; Hill(MulHwy, 1e4f, -1e4f, 0, 40); MulHwy.Bank = 150; float from = q.z + 12; HillRoads[HillRoads.Count - 1].Only = (x, z) => x > -4400 || z > from; fits.Add(new Fit(new[] { MulHwy }, highwayBox, HighwayIn, 260));
        }
        /// Last of all, so every other home keeps its number.
        static void PlanHighwayHomes() { foreach (var s in Shelves) if (OnHighway(s)) HillHome(s); }
        static void PlanHighwayEdges(EdgeAdd add, Vector2 east, Vector2 west) => Posts(add, MulHwy, east, west);      // its own fences go up with Topanga's
    }
}
