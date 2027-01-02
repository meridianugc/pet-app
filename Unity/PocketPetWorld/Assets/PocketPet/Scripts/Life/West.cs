using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The West: the big land past the I-10 tunnel, first of the four real places the new map is made of.
    /// This is its first mile: Santa Monica Pier, the coast highway under the bluffs, and Pacific Palisades.
    ///
    /// Everything on this coast is planned in "shore" metres, the way Palm Shores is laid out: x runs down the coast
    /// (the pier is 0, the Palisades are at about -1600), z runs inland (the coast highway is 0, the sea is at -150
    /// and below). In the world the sea lies west, so the shore frame is turned a quarter: W() and S() go across.
    public static partial class West
    {
        public static readonly Vector2 O = new Vector2(6500, -14600);
        public const float Yaw = 90, TownY = 18, BluffY = 36, SeaY = -0.9f, SeaEdge = -149;
        public const float NorthEnd = -6240, SouthEnd = 1062, InlandEnd = 396;

        public static Vector3 W(float x, float y, float z) => new Vector3(O.x + z, y, O.y - x);
        public static Vector3 W(Vector3 s) => W(s.x, s.y, s.z);
        /// From the world back to the shore: x along the coast, y inland.
        public static Vector2 S(float wx, float wz) => new Vector2(O.y - wz, wx - O.x);
        public static Rect W(Rect r) => Rect.MinMaxRect(O.x + r.yMin, O.y - r.xMax, O.x + r.yMax, O.y - r.xMin);

        // ---------- Roads ----------

        public class Road
        {
            public string Name; public float Half, Walk; public int Lanes; public bool Main, Tube, Bare, Flat, City, Country; public float Rise = -1;    // Flat: a street of the town, whose ground is level anyway
            public readonly List<Vector3> P = new List<Vector3>();     // shore metres, every 4 m or so
            public readonly List<float> L = new List<float>();
            public Rect Box; public float Len => L[L.Count - 1];
            public Road Prev, Next;             // the same street under another name: no corner where they meet
            public float Stop = 1e9f;           // metres to the gate it's closed at
            public Road[] Onto = { };           // the bigger roads it opens onto: it lies level with them there
            public float Bank = 34;            // how far out its cut banks and fills can reach
            public bool Verge;                  // country road: grass runs along its sidewalks
            /// How much further out than the asphalt the land is laid lower: under the sidewalks too where grass comes up to them.
            public float Bed(float x) => Verge && (this != Ocean || x < -755) && !Townlike(x) ? Walk + 0.2f : 0.5f;
            /// Sunset along the village: shops and gardens come right up to its sidewalks, no grass between.
            public bool Townlike(float x) => this == Sunset && x > VillageX0;

            /// Which way it runs at s, on into the street it becomes at its ends.
            public Vector3 Dir(float s) { Vector3 d; if (s < 0 && Prev != null) Prev.At(Prev.Len + s, out d); else if (s > Len && Next != null) Next.At(s - Len, out d); else At(Mathf.Clamp(s, 0, Len - 0.01f), out d); return d; }

            public Vector3 At(float s, out Vector3 dir)
            {
                int lo = 0, hi = P.Count - 2; while (lo < hi) { int m = (lo + hi + 1) / 2; if (L[m] <= s) lo = m; else hi = m - 1; }
                var d = P[lo + 1] - P[lo]; float len = L[lo + 1] - L[lo]; float t = Mathf.Clamp01((s - L[lo]) / Mathf.Max(len, 1e-4f)); dir = d / Mathf.Max(d.magnitude, 1e-4f);
                return Vector3.Lerp(P[lo], P[lo + 1], t);
            }

            /// The road's surface at (x, z), its own height being y: where it opens onto a bigger road it takes on that one's.
            public float Lie(float x, float z, float y)
            {
                foreach (var o in Onto)
                {
                    float reach = o.Half + 14; if (x < o.Box.xMin - reach || x > o.Box.xMax + reach || z < o.Box.yMin - reach || z > o.Box.yMax + reach) continue;
                    float d = o.Off(x, z, out float at, out _); if (d < reach) y = Mathf.Lerp(at, y, Smooth(o.Half + 1, reach, d));
                }
                return y;
            }

            /// Could (x, z) lie within reach of it? Quick, and never no when it does.
            public bool Near(float x, float z, float reach) => x >= Box.xMin - reach && x <= Box.xMax + reach && z >= Box.yMin - reach && z <= Box.yMax + reach;

            /// Set once every road lies for good: then each is measured by its bits, a box round every eight of its pieces.
            public static bool Quick; const int Bit = 8; Rect[] bits; int bitsOf;
            void Cut() { bitsOf = P.Count; bits = new Rect[(P.Count - 1 + Bit - 1) / Bit]; for (int k = 0; k < bits.Length; k++) { float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; for (int i = k * Bit; i <= Mathf.Min(k * Bit + Bit, P.Count - 1); i++) { x0 = Mathf.Min(x0, P[i].x); x1 = Mathf.Max(x1, P[i].x); z0 = Mathf.Min(z0, P[i].z); z1 = Mathf.Max(z1, P[i].z); } bits[k] = Rect.MinMaxRect(x0, z0, x1, z1); } }

            /// How far (x, z) is from the middle line, and the road's height beside it.
            public float Off(float x, float z, out float y, out float s)
            {
                y = s = 0; float best = 1e12f, most = 1e12f;
                // Bits of the road that are farther off, whole, than another bit's nearest corner can't be the nearest: only the rest is measured.
                if (Quick && P.Count > Bit * 2) { if (bits == null || bitsOf != P.Count) Cut(); foreach (var b in bits) { float bx = Mathf.Max(Mathf.Abs(x - b.xMin), Mathf.Abs(x - b.xMax)), bz = Mathf.Max(Mathf.Abs(z - b.yMin), Mathf.Abs(z - b.yMax)); most = Mathf.Min(most, bx * bx + bz * bz); } most = most * 1.0001f + 0.01f; }
                for (int i = 0; i + 1 < P.Count; i++)
                {
                    if (most < 1e12f && i % Bit == 0) { var b = bits[i / Bit]; float bx = Mathf.Max(0, Mathf.Max(b.xMin - x, x - b.xMax)), bz = Mathf.Max(0, Mathf.Max(b.yMin - z, z - b.yMax)); if (bx * bx + bz * bz > most) { i += Bit - 1; continue; } }
                    float ax = P[i + 1].x - P[i].x, az = P[i + 1].z - P[i].z, t = Mathf.Clamp01(((x - P[i].x) * ax + (z - P[i].z) * az) / Mathf.Max(ax * ax + az * az, 1e-6f));
                    float dx = x - P[i].x - ax * t, dz = z - P[i].z - az * t, d = dx * dx + dz * dz;
                    if (d < best) { best = d; y = Mathf.Lerp(P[i].y, P[i + 1].y, t); s = Mathf.Lerp(L[i], L[i + 1], t); }
                }
                return Mathf.Sqrt(best);
            }
        }

        public static readonly List<Road> Roads = new List<Road>();
        public static Road Pch, Incline, Canyon, Chautauqua, Bluffs, Sunset, Ocean, Second, Third, ThirdSouth, Fourth, Fifth, Neilson, Pacific, Speedway, Abbot, Dell, Swarthmore, Paz, Haverford, Monument, Temescal, Albright, Antioch, Topanga, CrossCreek, Webb, Civic, MalibuCanyon, Tyler, Westward;
        public const float ArcR = 95, ArcX = 120, PortalZ = 104, TubeEnd = 564, TubeX = ArcX + ArcR;

        /// The tunnel dips under the ground and comes up again. Both ends of it (at home and here) are the same for the
        /// first two hundred metres, so nobody sees the change between them. s = metres in from the home mouth.
        public static float TubeY(float s) => -14 * Smooth(12, 200, s) + 14 * Smooth(250, 450, s);

        /// The middle of the coast highway: straight past the pier, then the coast bends to the west.
        public static float C(float x)
        {
            float t = -800 - x; if (t <= 0) return 0; if (t <= 1900) return -t * t / 7000;
            // Then round the bay it bends back, and from Carbon Beach on it runs straight.
            float u = Mathf.Min(t - 1900, 700); return -1900f * 1900 / 7000 - 3800f / 7000 * (u - u * u / 1400);
        }
        static Vector3 OnPch(float x, float off, float y) => new Vector3(x, y, C(x) + off);

        static Road Lay(string name, float half, float walk, int lanes, bool main, params Vector3[] knots)
        {
            var r = new Road { Name = name, Half = half, Walk = walk, Lanes = lanes, Main = main }; Curve(r.P, knots); return Close(r);
        }

        /// A smooth line through the knots (heights too, so no kinks you'd feel at speed).
        static void Curve(List<Vector3> line, Vector3[] knots)
        {
            for (int i = 0; i + 1 < knots.Length; i++)
            {
                Vector3 a = knots[Mathf.Max(i - 1, 0)], b = knots[i], c = knots[i + 1], d = knots[Mathf.Min(i + 2, knots.Length - 1)];
                int n = Mathf.Max(1, Mathf.RoundToInt((c - b).magnitude / 4));
                Vector3 m0 = (c - a) * 0.5f, m1 = (d - b) * 0.5f; float len = (c - b).magnitude;
                m0 = Vector3.ClampMagnitude(m0, len * 1.2f); m1 = Vector3.ClampMagnitude(m1, len * 1.2f);
                // Level from knot to knot stays level: swinging through the knots, a long street rose ten centimetres over the ones that cross it.
                if (Mathf.Abs(b.y - c.y) < 0.001f) m0.y = m1.y = 0;
                for (int j = 0; j < n; j++)
                {
                    float t = j / (float)n, t2 = t * t, t3 = t2 * t;
                    line.Add((2 * t3 - 3 * t2 + 1) * b + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * c + (t3 - t2) * m1);
                }
            }
            line.Add(knots[knots.Length - 1]);
        }

        static Road Close(Road r)
        {
            float s = 0, x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; r.L.Clear();
            for (int i = 0; i < r.P.Count; i++)
            {
                if (i > 0) { var d = r.P[i] - r.P[i - 1]; d.y = 0; s += d.magnitude; }
                r.L.Add(s); x0 = Mathf.Min(x0, r.P[i].x); x1 = Mathf.Max(x1, r.P[i].x); z0 = Mathf.Min(z0, r.P[i].z); z1 = Mathf.Max(z1, r.P[i].z);
            }
            r.Box = Rect.MinMaxRect(x0, z0, x1, z1); Roads.Add(r); return r;
        }

        static readonly string[] Streets = { "Colorado Ave", "Broadway", "Santa Monica Blvd", "Arizona Ave", "Wilshire Blvd", "California Ave", "Washington Ave", "Idaho Ave" };
        public static float StreetX(int i) => -100 * i;

        static West()
        {
            // The Pacific Coast Highway, from the tunnel to where it's closed past Sunset.
            Pch = new Road { Name = "Pacific Coast Hwy", Half = 11, Walk = 3, Lanes = 4, Main = true };
            for (float z = TubeEnd; z > ArcR; z -= 3.4f) Pch.P.Add(new Vector3(TubeX, z > PortalZ ? TubeY(TubeEnd - z) : 0, z));
            for (int i = 0; i <= 38; i++) { float a = i / 38f * Mathf.PI / 2; Pch.P.Add(new Vector3(ArcX + ArcR * Mathf.Cos(a), 0, ArcR - ArcR * Mathf.Sin(a))); }
            for (float x = ArcX - 4; x > NorthEnd - 80; x -= 4) Pch.P.Add(new Vector3(x, 0, C(x)));
            Close(Pch);
            Incline = Lay("California Incline", 4.6f, 1.8f, 2, false, new Vector3(-500, TownY, 56), new Vector3(-512, 17.95f, 45), new Vector3(-540, 16, 37), new Vector3(-600, 11, 31), new Vector3(-650, 5.2f, 27.5f), new Vector3(-690, 1.5f, 23.5f), new Vector3(-715, 0.15f, 19), new Vector3(-745, 0, 12), new Vector3(-775, 0, 6.5f));
            Canyon = Lay("West Channel Rd", 5, 2, 2, false, new Vector3(-900, 0, 11), new Vector3(-900, 0.4f, 40), new Vector3(-896, 2.6f, 100), new Vector3(-884, 6, 190), new Vector3(-862, 10, 290), new Vector3(-850, 15, 385), new Vector3(-856, 19, 430), new Vector3(-880, 24, 474));
            // Up from the canyon and along the top: one street that changes its name on the bluff.
            var top = new List<Vector3>(); Curve(top, new[] { new Vector3(-898, 1.0f, 56), new Vector3(-922, 4, 84), new Vector3(-960, 13, 122), new Vector3(-1010, 24, 142), new Vector3(-1060, 33, 132), new Vector3(-1100, BluffY, 96), new Vector3(-1140, BluffY, 76),
                new Vector3(-1200, BluffY, C(-1200) + 90), new Vector3(-1300, BluffY, C(-1300) + 84), new Vector3(-1400, BluffY, C(-1400) + 84), new Vector3(-1500, BluffY, C(-1500) + 84), new Vector3(-1570, BluffY - 1, C(-1570) + 92),
                new Vector3(-1625, 26.5f, C(-1625) + 122), new Vector3(-1670, 16, C(-1670) + 165), new Vector3(-1693, 12.3f, C(-1693) + 187), new Vector3(-1706, 12, C(-1706) + 200) });
            int turn = top.FindIndex(p => p.x <= -1099.9f); Chautauqua = new Road { Name = "Chautauqua Blvd", Half = 5, Walk = 2, Lanes = 2 }; Chautauqua.P.AddRange(top.GetRange(0, turn + 1)); Close(Chautauqua);
            Bluffs = new Road { Name = "Via De Las Olas", Half = 5, Walk = 2, Lanes = 2 }; Bluffs.P.AddRange(top.GetRange(turn, top.Count - turn)); Close(Bluffs); Chautauqua.Next = Bluffs; Bluffs.Prev = Chautauqua;
            Sunset = Lay("Sunset Blvd", 7, 2.4f, 4, true, new Vector3(-1720, 0, C(-1720) + 11), new Vector3(-1720, 0.5f, C(-1720) + 40), new Vector3(-1716, 5, C(-1716) + 110), new Vector3(-1706, 12, C(-1706) + 200), new Vector3(-1680, 20, C(-1680) + 300), new Vector3(-1648, 27.5f, 268), new Vector3(-1612, 34, 318), new Vector3(-1585, BluffY, 334), new Vector3(-1560, BluffY, 339), new Vector3(-1530, BluffY, SunsetZ), new Vector3(-1300, BluffY, SunsetZ), new Vector3(-1100, BluffY, SunsetZ));
            // Past its last hotels Ocean Avenue drops into the canyon, the way the real one does.
            Ocean = Lay("Ocean Ave", 8, 4, 4, true, new Vector3(100, TownY, 64), new Vector3(-745, TownY, 64), new Vector3(-775, 16.6f, 64), new Vector3(-805, 13, 65.5f), new Vector3(-835, 8.5f, 71), new Vector3(-858, 4.9f, 79.5f), new Vector3(-873, 3, 87), new Vector3(-884, 2.6f, 94), new Vector3(-896, 2.75f, 104));
            Second = Lay("2nd St", 6, 3, 2, false, new Vector3(100, TownY, 138), new Vector3(-790, TownY, 138));
            // 3rd Street stops for the Promenade between Wilshire and Broadway, and for Santa Monica Place below it (WestDowntown.cs).
            Third = Lay("3rd St", 6, 3, 2, false, new Vector3(-400, TownY, ThirdZ), new Vector3(-790, TownY, ThirdZ)); ThirdSouth = Lay("3rd St", 6, 3, 2, false, new Vector3(100, TownY, ThirdZ), new Vector3(0, TownY, ThirdZ));
            Fourth = Lay("4th St", 7, 3, 2, false, new Vector3(100, TownY, 292), new Vector3(-790, TownY, 292)); Fifth = Lay("5th St", 6, 3, 2, false, new Vector3(100, TownY, 370), new Vector3(-790, TownY, 370));
            foreach (var r in new[] { Second, Third, ThirdSouth, Fourth, Fifth }) r.Flat = true;
            for (int i = 0; i < Streets.Length; i++) Lay(Streets[i], i == 4 || i == 2 ? 7 : 6, 3, 2, false, new Vector3(StreetX(i), TownY, 64), new Vector3(StreetX(i), TownY, LincolnZ));
            PlanVeniceRoads(); PlanVillageRoads(); PlanMalibuRoads(); PlanLaRoads(); PlanDesertRoads(); PlanTexasRoads(); PlanMountainRoads(); PlanValleyRoads(); PlanArlingtonRoads(); PlanSplits(); PlanOverHills(); PlanMarinaRoads(); PlanHighway(); PlanGetty(); PlanGriffith(); PlanSouthRoads(); PlanEastRoads(); PlanVilla(); PlanNorthRoads(); PlanPasadenaRoads(); PlanHung(); PlanLaCells(); PlanGas();
            foreach (var r in new[] { Incline, Canyon, Chautauqua, Bluffs, Sunset, Ocean, Topanga, MalibuCanyon, Tyler, Westward }) r.Verge = true;
            Canyon.Onto = Sunset.Onto = new[] { Pch }; Chautauqua.Onto = Ocean.Onto = new[] { Canyon }; Bluffs.Onto = new[] { Sunset };
            PlanHomes();
        }

        // ---------- The land ----------

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float N(float x, float z) => Mathf.PerlinNoise(x + 400.3f, z + 200.7f);

        /// How high the bluffs stand at x: the town's level, the canyon, the Palisades, Sunset's canyon, and on.
        public static float Top(float x)
        {
            float t = Mathf.Lerp(TownY, 0, Smooth(250, 470, x));      // Ocean Park's hill, then Venice, as flat as the sea
            t = Mathf.Lerp(t, 1.5f, 1 - Smooth(-868, -792, x)); t = Mathf.Lerp(t, BluffY, 1 - Smooth(-1040, -930, x));
            t = Mathf.Lerp(t, 1.5f, 1 - Smooth(-1700, -1630, x)); return x < -1840 ? MalibuTop(x) : Mathf.Lerp(t, 46, 1 - Smooth(-1840, -1740, x));
        }

        /// The land as nature made it, before anyone cut roads into it.
        static float Wild(float x, float z)
        {
            float d = z - C(x); if (x < -5100 && d < 0) return Dume(x, d);
            if (d < 12) return d > -122 ? 0 : d > -300 ? Mathf.Lerp(0, -5.5f, (-122 - d) / 178) - 0.35f * Smooth(-122, -135, d) : -5.85f - (-300 - d) * 0.01f;
            float top = Top(x);
            // The face: gullies cut by rain, ledges, a foot of fallen sand.
            float g = (N(x * 0.045f, 1.3f) - 0.5f) * 11 + (N(x * 0.16f, 7.7f) - 0.5f) * 4.5f, wide = Mathf.Lerp(7, 21, top / 36);
            g *= Mathf.Clamp01((top - 4) / 10);
            float f = Mathf.Clamp01((d - 17.5f - Mathf.Max(0, g)) / wide), ledge = (N(x * 0.03f, d * 0.22f) - 0.5f) * 3.2f * Mathf.Sin(f * Mathf.PI) * Mathf.Clamp01(top / 8);
            float h = f <= 0 ? 0 : (top + ledge) * Mathf.Pow(f, 0.72f);
            // Inland: the canyons climb, and behind the Palisades the Santa Monica Mountains begin.
            if (d > 40)
            {
                float north = (1 - Smooth(-1000, -760, x)) * Smooth(-794, -812, x), rise = Smooth(230, 1500, d) * north; 
                float can = x > 0 ? 0 : 1 - Mathf.Clamp01(top / 18); h += Mathf.Max(0, d - 40) * 0.032f * can;
                float hills = 60 + 330 * N(x * 0.0021f, z * 0.0021f) + 90 * (N(x * 0.008f, z * 0.008f) - 0.5f) + 26 * (N(x * 0.026f, z * 0.026f) - 0.5f);
                h += rise * hills;
                // The first hills begin right behind the last gardens of the Palisades.
                h += (1 - Smooth(-1060, -960, x)) * Smooth(128, 340, d) * (8 + 30 * N(x * 0.012f, z * 0.012f));
                // The mesa the village stands on is as level as the bluff.
                h = Mathf.Lerp(h, BluffY, Mesa(x, z) * Smooth(60, 95, d));
                if (d > 1700) h += Smooth(1700, 3000, d) * (1 - north) * Smooth(900, -500, x) * hills * 0.8f;
            }
            if (x < -2100) foreach (var p in Pads0) { float w = PadIn(p, x, d); if (w > 0) h = Mathf.Lerp(h, p.At(d), w); }
            return DzGround(x, z, VaGround(x, z, SouthBay(x, z, OceanPark(x, z, LaGround(x, z, h)))));
        }

        /// Metres from the middle of the highway where it runs in its cut, from the last bend to the tunnel; far away anywhere else.
        public static float CutSide(float x, float z) => x < ArcX - 20 || x > 300 || z < -20 || z > PortalZ + 24 ? 1e3f : z > ArcR ? Mathf.Abs(x - TubeX) : x < ArcX ? Mathf.Abs(z) : Mathf.Abs(new Vector2(x - ArcX, z - ArcR).magnitude - ArcR);

        /// The highway's cut from the last bend to the tunnel.
        static float PchCut(float x, float z, float h, bool under)
        {
            if (x < ArcX - 20 || x > 300 || z < -20) return h;
            float lat = z > ArcR ? Mathf.Abs(x - TubeX) : x < ArcX ? Mathf.Abs(z) : Mathf.Abs(new Vector2(x - ArcX, z - ArcR).magnitude - ArcR);
            if (z >= PortalZ && !under) { float over = 12.3f + (z - PortalZ) * 0.8f; return lat < 34 ? Mathf.Min(h, Mathf.Max(over, Mathf.Lerp(0, 1.4f, (lat - 15) / 19) * 20)) : h; }
            return Mathf.Min(h, Mathf.Max(0, (lat - 15) * 1.3f));
        }

        /// The ground at a spot on the shore. `under` reads the front side of the tunnel's headwall, where two heights meet.
        public static float Ground(float x, float z, bool under = false)
        {
            if (z >= TxFrom) return MtRoadside(x, z, East(x, z)); if (x > 900 && VeniceHump(x, z, out float hump)) return hump;
            float h = PchCut(x, z, Wild(x, z), under); bool on = false;
            foreach (var r in Roads)
            {
                if (r == Pch || r.Flat || r.Lanes == 0 || r == Neilson && x < 252 && CutSide(x, z) < 34) continue;
                float reach = r.Half + r.Walk + r.Bank; if (x < r.Box.xMin - reach || x > r.Box.xMax + reach || z < r.Box.yMin - reach || z > r.Box.yMax + reach) continue;
                // Behind the spot where a road takes over from another one, that other one says how high the ground is.
                if (r.Prev != null && r.Country) { Vector3 p0 = r.P[0], p1 = r.P[1]; if ((x - p0.x) * (p1.x - p0.x) + (z - p0.z) * (p1.z - p0.z) < 0 && (x - p0.x) * (x - p0.x) + (z - p0.z) * (z - p0.z) < 400) continue; }
                float lat = r.Off(x, z, out float y, out _), edge = lat - r.Half - r.Walk - 0.4f;
                if (edge <= 0) { h = r.Lie(x, z, y); on = true; continue; } if (on) continue; y = r.Lie(x, z, y);
                // A flat strip beside the sidewalk, so no bank ever leans over it. Then steep cut banks above the road, a little less steep below it.
                h = Mathf.Clamp(h, y - Mathf.Max(0, edge - 3) * 0.85f, y + Mathf.Max(0, edge - 4.5f) * 1.25f);
            }
            // Level ground for the canyon's homes.
            if (!on && x < -780 && x > -960) foreach (var (r, y) in Pads)
            {
                float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0), e = Mathf.Sqrt(dx * dx + dz * dz); if (e < 30) h = Mathf.Clamp(h, y - Mathf.Max(0, e - 1) * 0.85f, y + Mathf.Max(0, e - 1) * 1.25f);
            }
            if (!on) h = OnShelf(x, z, h); if (x > -860 && x < -800 && z > 280 && z < 308) h = UnderSteps(x, z, h);
            // Nothing on the slopes falls onto the highway itself.
            if (!on && x < ArcX && Mathf.Abs(z - C(x)) < 15) h = 0;
            return h;
        }

        /// The same for the game: walking and driving. In the world's metres from O.
        public static float Height(float lx, float lz) => Ground(-lz, lx);

        /// On (or beside) any road? For planting and for the land under the asphalt.
        public static Road RoadAt(float x, float z, float pad)
        {
            foreach (var r in Roads)
            {
                float reach = r.Half + pad; if (x < r.Box.xMin - reach || x > r.Box.xMax + reach || z < r.Box.yMin - reach || z > r.Box.yMax + reach) continue;
                if (r.Off(x, z, out _, out _) < reach) return r;
            }
            return null;
        }

        /// Where the land is laid lower: under asphalt everywhere, and under the sidewalks of the country roads.
        public static bool Bedded(float x, float z)
        {
            foreach (var r in Roads)
            {
                float reach = r.Half + r.Bed(x); if (x < r.Box.xMin - reach || x > r.Box.xMax + reach || z < r.Box.yMin - reach || z > r.Box.yMax + reach) continue;
                if (r.Off(x, z, out _, out _) < reach) return true;
            }
            return false;
        }

        // ---------- The pier and the bridges ----------

        public const float PierY = 7, PierHalf = 11, PierFoot = -34, PierTip = -312, WheelX = 28.5f, WheelZ = -200;
        /// The walk from Ocean Avenue over the highway, down to the pier.
        public static readonly Vector3[] PierRamp = { new Vector3(0, TownY, 54), new Vector3(0, TownY - 0.6f, 44), new Vector3(0, 13.2f, 14), new Vector3(0, 12.2f, 4), new Vector3(0, 10.9f, -12), new Vector3(0, PierY, PierFoot) };
        /// The pier itself: the long deck, the amusement park on the north side, the big wheel's own deck, the head.
        public static readonly Rect[] PierDecks = { Rect.MinMaxRect(-PierHalf, PierTip, PierHalf, PierFoot), Rect.MinMaxRect(-86, -262, -PierHalf, -104), Rect.MinMaxRect(PierHalf, -236, 46, -164), Rect.MinMaxRect(-42, PierTip, 42, -262), Rect.MinMaxRect(PierHalf, -96, 37, -44), Rect.MinMaxRect(-37, -96, -PierHalf, -44) };
        static bool OnDecks(float x, float z) { foreach (var r in PierDecks) if (r.Contains(new Vector2(x, z))) return true; return false; }

        /// Where the pier needs a rail: every edge with no deck on the other side, as straight runs (from, to).
        public static List<(Vector2 a, Vector2 b)> PierRails()
        {
            var runs = new List<(Vector2, Vector2)>();
            foreach (var r in PierDecks)
                for (int side = 0; side < 4; side++)
                {
                    Vector2 a = side == 0 ? new Vector2(r.xMin, r.yMin) : side == 1 ? new Vector2(r.xMin, r.yMax) : side == 2 ? new Vector2(r.xMin, r.yMin) : new Vector2(r.xMax, r.yMin);
                    Vector2 b = side == 0 ? new Vector2(r.xMax, r.yMin) : side == 1 ? new Vector2(r.xMax, r.yMax) : side == 2 ? new Vector2(r.xMin, r.yMax) : new Vector2(r.xMax, r.yMax);
                    Vector2 n = side == 0 ? Vector2.down : side == 1 ? Vector2.up : side == 2 ? Vector2.left : Vector2.right, d = (b - a).normalized; float len = (b - a).magnitude, from = -1;
                    for (float s = 0; s < len + 0.5f; s += 1)
                    {
                        var q = a + d * (s + 0.5f) + n * 0.5f; bool open = s + 0.5f < len && !OnDecks(q.x, q.y) && !StairMouth(q.x, q.y) && !(side == 1 && r.yMax >= PierFoot - 1 && Mathf.Abs(q.x) < 6);
                        if (open && from < 0) from = s;
                        if (!open && from >= 0) { runs.Add((a + d * from, a + d * Mathf.Min(s, len))); from = -1; }
                    }
                }
            return runs;
        }

        /// A footbridge from the park at Arizona Avenue down to the beach.
        public static readonly Vector3[] FootBridge = { new Vector3(-300, TownY, 46), new Vector3(-300, 16.2f, 30), new Vector3(-300, 8.2f, 13), new Vector3(-300, 7.6f, -14), new Vector3(-300, 0, -44) };
        public const float BridgeHalf = 1.9f;

        static Abroad.Deck Deck(string name, float half, float roof, IEnumerable<Vector3> p)
        {
            var d = new Abroad.Deck { Name = name, Half = half, Roof = roof }; foreach (var q in p) d.P.Add(W(q)); return d.Close();
        }

        public static Abroad.Deck Tube;
        static List<Vector3> TubeLine() { var l = new List<Vector3>(); for (float z = PortalZ; z <= TubeEnd + 0.1f; z += 5) l.Add(new Vector3(TubeX, TubeY(TubeEnd - z), z)); return l; }

        /// Everything about the land that costs nothing to keep: its roads, decks, walls, names and water.
        public static void Plan(Abroad.Land l) { var all = PlanSteps(l); while (all.MoveNext()) { } }
        public static System.Collections.IEnumerator PlanSteps(Abroad.Land l)
        {
            l.Decks.Add(Deck("Pier bridge", 6, 0, PierRamp));
            foreach (var r in PierDecks) l.Decks.Add(Deck("Santa Monica Pier", r.width / 2, 0, new[] { new Vector3(r.center.x, PierY, r.yMax + (r.yMax < -40 ? 0.4f : 0)), new Vector3(r.center.x, PierY, r.yMin) }));
            l.Decks.Add(Deck("Footbridge", BridgeHalf, 0, FootBridge)); PlanPlace(l); PlanPierStairs(l); l.Decks.Add(Deck("Santa Monica Stairs", LongHalf, 0, LongStairs)); if (Pace.Long) yield return null; PlanVenice(l); PlanMarina(l); PlanRiver(l); PlanPasadena(l); if (Pace.Long) yield return null; var part = PlanFreewayDecks(l); while (part.MoveNext()) yield return null; if (Pace.Long) yield return null; PlanTexas(l); if (Pace.Long) yield return null; part = PlanMountains(l); while (part.MoveNext()) yield return null; if (Pace.Long) yield return null;
            Tube = Deck("I-10 tunnel", Town.WestTubeHalf, 8.2f, TubeLine()); l.Decks.Add(Tube);
            foreach (var r in Roads)
            {
                // The freeways have their own ways, up high: down here a route would run along under them, through their ramps.
                if (FreeRoads.Contains(r) || Freeways.Exists(f => f.Mid == r)) continue;
                var w = new Abroad.Way { Name = r.Name, Width = r.Half * 2, Main = r.Main };
                for (int i = 0; i < r.P.Count; i++) { var p = r.P[i]; if (r == Pch && p.x < NorthEnd + 8 || r.L[i] > r.Stop - 1) break; var q = W(p); w.P.Add(new Vector2(q.x, q.z)); }
                w.Close(); l.Ways.Add(w); if (Pace.Long) yield return null;
            }
            // The sea stops you, so it's only ever where you see it: farther up, the shore and its highway bend out to the west.
            l.Water.Add(W(Rect.MinMaxRect(-800, -1000, 1500, SeaEdge)));
            for (float x = -800; x > -6700; x -= 20) l.Water.Add(W(Rect.MinMaxRect(x - 20, -1900, x, (x < DumeX1 + 40 && x > DumeX0 - 20 ? -248 : SeaEdge) + C(x - 10)))); if (Pace.Long) yield return null; PlanMalibu(l); PlanDumeShore(l); if (Pace.Long) yield return null;
            void D(string n, float x0, float z0, float x1, float z1) => l.Districts.Add((W(Rect.MinMaxRect(x0, z0, x1, z1)), n));
            MalibuDistricts(D); LaDistricts(D); ValleyDistricts(D); if (Pace.Long) yield return null; DesertDistricts(D); TexasDistricts(D); MountainDistricts(D); if (Pace.Long) yield return null; D("Marina del Rey", WashX, 15, MarinaX1, 900); D("Santa Monica Pier", -40, -900, 40, 30); D("Venice Beach", 480, -900, 1190, -14); D("Ocean Front Walk", 480, -14, 1190, 16); D("Venice Canals", 911, 78, 1190, 900); D("Abbot Kinney", 480, 118, 911, 900); D("Venice", 480, 16, 1190, 900); D("Santa Monica State Beach", -860, -900, 480, -30); D("Ocean Park", 180, 15, 480, 900); D("Will Rogers State Beach", -2600, -900, -860, 15); D("Palisades Park", -790, 17, 60, 55);
            D("Will Rogers Ranch", -1160, 588, -1020, 696); D("Rustic Canyon", -960, 450, -745, 900); D("Santa Monica Canyon", -1000, 15, -800, 900); D("Palisades Village", -1565, 205, -1130, 335); D("Pacific Palisades", -1700, 15, -1000, 900); D("Third Street Promenade", -392, 203, -108, 225); D("Santa Monica Place", -90, 147, -10, 282); D("Santa Monica", -800, 17, 900, 900); D("Pacific Coast Highway", -2600, -900, 900, 17); D("Sunset", -2600, 15, -1700, 900);
            void M(string hex, int layer, float x0, float z0, float x1, float z1) => l.Map.Add((W(Rect.MinMaxRect(x0, z0, x1, z1)), Shapes.Hex(hex), layer));
            M("#C9CFA8", 0, -6400, -900, 1190, 4100); PlanLaMap(M); PlanValleyMap(M); if (Pace.Long) yield return null; PlanDesertMap(M); if (Pace.Long) yield return null; PlanTexasMap(M); if (Pace.Long) yield return null; PlanMountainMap(M); if (Pace.Long) yield return null; for (float x = -800; x > -6400; x -= 40) M("#6FA8BC", 0, x - 40, -1900, x, SeaEdge + C(x - 20)); M("#B08B5E", 4, MalibuPierX - 5, MalibuK - 300, MalibuPierX + 5, MalibuK - 13); M("#6FA8BC", 0, -800, -1900, 1190, SeaEdge); M("#9BB77C", 1, -6400, 260, -790, 900); M("#D9D3C6", 1, -780, 74, 330, 900); M("#D9D3C6", 1, 478, -14, 1190, 900); M("#8FB36B", 1, -780, 26, 60, 54);
            M("#D9D3C6", 2, -1556, 205, -1137, 331); M("#8FB36B", 3, -1556, 245, -1469, 331); M("#8FB36B", 3, -1322, 262, -1268, 314); M("#8FB36B", 3, -1231, 245, -1137, 314);
            foreach (var r in Canals) M("#6FA8BC", 2, r.xMin, r.yMin, r.xMax, r.yMax);
            for (float x = 1190; x > -6300; x -= 40) M("#EFDDB0", 1, x - 40, SeaEdge + C(x - 20), x, C(x - 20) - 13);
            foreach (var r in PierDecks) M("#B08B5E", 4, r.xMin, r.yMin, r.xMax, r.yMax); M("#B08B5E", 4, -6, PierFoot, 6, 50); M("#B08B5E", 4, -302, -44, -298, 46); foreach (int e in new[] { -1, 1 }) M("#B08B5E", 4, e < 0 ? -27 : PierHalf, -41, e < 0 ? -PierHalf : 27, -38); M("#B08B5E", 4, PierHalf, -115, 14, -98);
            // Where the mile ends for now is up to WestEdge.cs: every limit is a wall, fence, gate or heap of rock you can see, and the
            // piece that draws it is what stops you. Never add a wall here: nobody would see it.
            // The pier's rails: over the beach you can walk under them.
            foreach (var (p, q) in PierRails()) l.Solid(W(Rect.MinMaxRect(p.x - 0.2f, p.y - 0.2f, q.x + 0.2f, q.y + 0.2f)), 5.5f, 40);
        }
    }
}
