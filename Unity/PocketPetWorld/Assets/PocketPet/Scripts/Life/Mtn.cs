using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The mountains west of Maple City around Pinecrest. One height field, shared by the
    /// roads, cars, people, trees and the camera. Pinecrest Pass climbs out of the city on
    /// the Stack Parkway line at about 8%, switches back up the face, crosses the summit
    /// through a snow shed at about 42 m and drops down into the valley where the town sits
    /// beside Crystal Lake. The Old Logging Road is the dirt back way from the dunes.
    public static partial class Mtn
    {
        public const float East = -490, West = -1700, North = 500, South = -694;
        /// The whole height field, including the backdrop peaks past the world's edge.
        public static readonly Rect Field = Rect.MinMaxRect(-2050, -694, East, NorthEnd);
        /// Where the range runs down to the plain, a little past the airport's end of the world. The heights
        /// have to reach at least as far as the ground does, or the last row gets stretched into a wall.
        public const float NorthEnd = 1560;
        /// How far north anybody gets close to them: past that they're drawn lighter.
        public const float NearN = 1420;
        /// The flat valley floor where the town is.
        public static readonly Rect Valley = Rect.MinMaxRect(-1500, -200, -1080, 470);
        public static readonly Vector2 LakeC = new Vector2(-1365, 66), LakeR = new Vector2(70, 50);
        public const float LakeY = -0.35f;

        public class Path
        {
            public string Name;
            public Vector2[] P;
            public float[] H;          // height at each corner
            public float Half;          // half the road width
            public float[] Len;         // distance along the road at each corner
            public float[] Prof;        // smoothed height every metre along the road
            public float Total;
            public bool Dirt;
            public Rect Bounds;         // the box around its middle line
            public float StartInset, EndInset;   // where the road meets a town road, its surface stops short
        }

        public static readonly List<Path> Paths = new List<Path>();
        public static readonly List<(Rect r, float h)> Pads = new List<(Rect, float)>();
        public static Path Pass => Paths[0];
        public static Path Logging => Paths[1];
        public static Path MesaRoad => Paths[3];
        /// The airstrip shelf (Pinecrest part 3) and its height.
        public static readonly Rect Mesa = Rect.MinMaxRect(-1196, -326, -1028, -294);
        public const float MesaH = 20;

        static Mtn()
        {
            // Pinecrest Pass (12 m wide, two lanes each way).
            Add("Pinecrest Pass", 6, false,
                (-150, 400, 0), (-508, 400, 0), (-640, 400, 8), (-640, 230, 17.5f), (-780, 230, 25), (-780, 430, 37.5f),
                (-920, 430, 42), (-920, 312, 42), (-920, -60, 13), (-1060, -60, 6), (-1060, 150, 0));   // level past the overlook
            // The Old Logging Road (dirt, one lane each way) from the west edge of the dunes.
            Add("Old Logging Road", 3.5f, true,
                (-490, -160, 0), (-640, -160, 9), (-820, -160, 15), (-960, -160, 9), (-1080, -160, 0), (-1250, -160, 0), (-1250, 150, 0));
            Pass.StartInset = 4.5f; Pass.EndInset = 4.5f; Logging.EndInset = 4.5f;
            // A gravel runaway-truck ramp beside the long descent, climbing away from the road.
            float r0 = RoadY(-920, 62), r1 = RoadY(-920, -8);
            Add("Runaway Truck Ramp", 3, true, (-910.5f, 62, r0), (-910.5f, -8, r1 + 4.5f));
            // Flat pull-outs: the hairpin lookout and the Pinecrest Overlook near the top.
            Pads.Add((Rect.MinMaxRect(-650, 196, -610, 223), RoadY(-640, 222)));
            Pads.Add((Rect.MinMaxRect(-952, 330, -927, 385), RoadY(-926, 357)));
            // The Mesa Airstrip: a flat shelf cut into the hills south of the valley, and the dirt road up to it.
            Add("Mesa Road", 3, true, (-1100, -160, 0), (-1100, -212, 5.3f), (-1036, -242, 14.2f), (-1036, -294, MesaH));
            Paths[Paths.Count - 1].StartInset = 4;
            AddRuns();
        }

        static void Add(string name, float half, bool dirt, params (float x, float z, float h)[] pts)
        {
            var p = new Path { Name = name, Half = half, Dirt = dirt, P = new Vector2[pts.Length], H = new float[pts.Length], Len = new float[pts.Length] };
            for (int i = 0; i < pts.Length; i++)
            {
                p.P[i] = new Vector2(pts[i].x, pts[i].z); p.H[i] = pts[i].h;
                if (i > 0) p.Len[i] = p.Len[i - 1] + (p.P[i] - p.P[i - 1]).magnitude;
            }
            p.Total = p.Len[pts.Length - 1];
            var lo = p.P[0]; var hi = lo; foreach (var q in p.P) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            p.Bounds = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            // Height every metre, then smoothed twice so the grade eases in and out. The road is dead level
            // through every bend and at both ends: the nearest leg changes as you cross a bend, so any slope
            // left there is a step across the lanes that throws the car.
            int r = p.Total < 200 ? 3 : 8;
            var level = new float[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                if (i == 0 || i == pts.Length - 1) { level[i] = half + 2.5f + r * 2; continue; }
                var d0 = (p.P[i] - p.P[i - 1]).normalized; var d1 = (p.P[i + 1] - p.P[i]).normalized;
                float cos = Vector2.Dot(d0, d1);
                if (cos < 0.99f) level[i] = (half + 1.4f) * Mathf.Sqrt((1 - cos) / (1 + cos)) + r * 2;   // tan of half the turn
            }
            int n = Mathf.CeilToInt(p.Total) + 1;
            var raw = new float[n];
            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                float s = Mathf.Min(i, p.Total);
                while (seg < pts.Length - 2 && s > p.Len[seg + 1]) seg++;
                float t = Mathf.InverseLerp(p.Len[seg] + level[seg], p.Len[seg + 1] - level[seg + 1], s);
                raw[i] = Mathf.Lerp(p.H[seg], p.H[seg + 1], t);
            }
            p.Prof = Smooth(Smooth(raw, r), r);
            Paths.Add(p);
        }

        static float[] Smooth(float[] a, int r)
        {
            var o = new float[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                float sum = 0; int c = 0;
                for (int k = -r; k <= r; k++) { int j = Mathf.Clamp(i + k, 0, a.Length - 1); sum += a[j]; c++; }
                o[i] = sum / c;
            }
            return o;
        }

        public static float ProfileAt(Path p, float s)
        {
            s = Mathf.Clamp(s, 0, p.Prof.Length - 1);
            int i = Mathf.Min((int)s, p.Prof.Length - 2);
            return Mathf.Lerp(p.Prof[i], p.Prof[i + 1], s - i);
        }

        /// The nearest point on a road: how far off its center line, and how far along it.
        public static void Project(Path p, float x, float z, out float d, out float s, out int seg)
        {
            d = float.MaxValue; s = 0; seg = 0;
            var q = new Vector2(x, z);
            for (int i = 0; i + 1 < p.P.Length; i++)
            {
                var a = p.P[i]; var ab = p.P[i + 1] - a;
                float len2 = ab.sqrMagnitude;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / len2);
                float dd = (q - (a + ab * t)).magnitude;
                if (dd < d) { d = dd; s = p.Len[i] + t * Mathf.Sqrt(len2); seg = i; }
            }
        }

        /// The road height at (x, z) on the nearest of the mountain roads.
        public static float RoadY(float x, float z)
        {
            float best = float.MaxValue, h = 0;
            foreach (var p in Paths)
            {
                Project(p, x, z, out float d, out float s, out _);
                if (d - p.Half < best) { best = d - p.Half; h = ProfileAt(p, s); }
            }
            return h;
        }

        /// Which mountain road (if any) is under (x, z), with a little margin.
        public static Path OnPath(float x, float z, float pad = 0.5f)
        {
            foreach (var p in Paths)
            {
                if (DistOut(p.Bounds, x, z) > p.Half + pad + 0.5f) continue;
                Project(p, x, z, out float d, out _, out _);
                if (d <= p.Half + pad) return p;
            }
            return null;
        }

        static float Sq(float v) => v * v;

        static float Ridged(float x, float z) { float n = 1 - Mathf.Abs(Mathf.PerlinNoise(x, z) * 2 - 1); return n * n; }

        static float DistOut(Rect r, float x, float z)
        {
            float dx = PocketPet.Num.Max(r.xMin - x, 0, x - r.xMax), dz = PocketPet.Num.Max(r.yMin - z, 0, z - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// The raw mountains before any road is cut in.
        static float Peaks(float x, float z)
        {
            float east = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(East, East - 120, x));
            float coast = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-610, -470, z));
            float valley = Mathf.SmoothStep(0, 1, Mathf.Clamp01(DistOut(Valley, x, z) / 95f));
            float north = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(NorthEnd - 10, NorthEnd - 190, z));
            float env = east * coast * valley * north;
            if (env <= 0) return 0;
            float n1 = Mathf.PerlinNoise(x / 260f + 11.3f, z / 260f + 7.1f);
            float n2 = Ridged(x / 110f + 3.7f, z / 110f + 9.2f);
            float n3 = Mathf.PerlinNoise(x / 42f + 1.1f, z / 42f + 4.4f);
            float h = 20 + 62 * n1 + 46 * n2 + 8 * n3;
            // The big wall of peaks behind town and past the edge of the world.
            float back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1560, -1820, x)) + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(430, 620, z));
            h += 120 * Mathf.Clamp01(back) * (0.6f + 0.7f * n2);
            // The ridge the pass climbs over.
            h += 24 * Mathf.Exp(-Sq((x + 830) / 170f));
            return Ski(x, z, env * h);
        }

        /// High valleys in the back range (the new places along US 287): a floor at height Y inside R,
        /// rising into the peaks over Fall metres. Register them before the grid is built.
        public static readonly List<(string name, Rect r, float y, float fall)> Basins = new List<(string, Rect, float, float)>();
        public static void AddBasin(string name, Rect r, float y, float fall)
        {
            int was = Basins.FindIndex(b => b.name == name);
            var b2 = (name, r, y, fall);
            if (was >= 0) { if (Basins[was].Equals(b2)) return; Basins[was] = b2; }
            else Basins.Add(b2);
            Stale();
        }
        static float Basin(float x, float z, float h)
        {
            foreach (var (_, r, y, fall) in Basins)
            {
                float d = DistOut(r, x, z);
                if (d <= 0) { h = y; continue; }
                // The edge wanders and the slope carries crags and ledges, so it reads as rock from far off
                // instead of one smooth stretched wall.
                d *= 0.7f + 0.6f * Mathf.PerlinNoise(x / 70 + 3.1f, z / 70 + 7.7f);
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(d / fall));
                if (t >= 1) continue;
                float crag = (7 * Ridged(x / 30 + 1.7f, z / 30 + 4.2f) + 3 * Mathf.PerlinNoise(x / 11 + 6.1f, z / 11 + 2.3f) - 4) * 4 * t * (1 - t);
                h = Mathf.Max(y, Mathf.Lerp(y, Mathf.Max(h, y), t) + crag);
            }
            return h;
        }
        public static Rect? BasinAt(float x, float z) { foreach (var b in Basins) if (b.r.Contains(new Vector2(x, z))) return b.r; return null; }

        /// The ground with the roads and pull-outs cut in and the lake dug out.
        static float Raw(float x, float z)
        {
            float peaks = Bench(x, z, Basin(x, z, Peaks(x, z)));
            float best = float.MaxValue, bh = 0;
            foreach (var p in Paths)
            {
                if (DistOut(p.Bounds, x, z) > p.Half + 47.5f) continue;      // past 47 m a road doesn't touch the hillside
                Project(p, x, z, out float d, out float s, out _);
                if (d - p.Half < best) { best = d - p.Half; bh = ProfileAt(p, s); }
            }
            foreach (var (r, h) in Pads)
            {
                float d = DistOut(r, x, z);
                if (d < best) { best = d; bh = h; }
            }
            {
                float d = DistOut(Mesa, x, z);
                if (d < best) { best = d; bh = MesaH; }
            }
            // A level shoulder first: run wide out of a bend and you roll onto flat snow, not up a bank that throws the car.
            float w = Mathf.SmoothStep(0, 1, Mathf.Clamp01((best - 7f) / 40f));
            float y = Mathf.Lerp(bh, peaks, w);
            float e = Sq((x - LakeC.x) / LakeR.x) + Sq((z - LakeC.y) / LakeR.y);
            if (e < 1) y -= 1.8f * Mathf.SmoothStep(0, 1, (1 - e) / 0.35f);
            return y;
        }

        // ---------- The height grid ----------

        const float Cell = 2.5f;
        static float[] grid;
        static int nx, nz;

        /// The heights being worked out on the other cores, and whether anything changed since they were started.
        static System.Threading.Tasks.Task<float[]> ahead;

        /// Call once every mountain road, cut and valley is planned: the heights are ready by the time they're needed.
        public static void BuildAhead()
        {
            if (grid != null) return;
            nx = Mathf.CeilToInt(Field.width / Cell) + 1; nz = Mathf.CeilToInt(Field.height / Cell) + 1;
            Raw(Field.xMin, Field.yMin);
            float[] mine = new float[nx * nz]; int wide = nx, deep = nz;
            // Every row only reads the roads, runs and valleys, so all the cores can work on it.
            ahead = System.Threading.Tasks.Task.Run(() =>
            {
                System.Threading.Tasks.Parallel.For(0, wide, i =>
                {
                    for (int j = 0; j < deep; j++) mine[i * deep + j] = Raw(Field.xMin + i * Cell, Field.yMin + j * Cell);
                });
                return mine;
            });
        }

        public static void Build()
        {
            if (grid != null) return;
            if (ahead == null) BuildAhead();
            long t = Launch.Now; grid = ahead.Result; ahead = null; Launch.Job("waiting for mountain heights", t);
            t = Launch.Now; ApplyCuts(); Launch.Job("mountain cuts", t);
        }

        /// A road, cut or valley changed: whatever was worked out is no good.
        static void Stale() { grid = null; ahead = null; }

        public static float SkiTop => Top;

        public static bool In(float x, float z) => x < East && x > Field.xMin && z > Field.yMin && z < Field.yMax;

        /// Ground height at (x, z): exact on the roads, from the grid everywhere else.
        public static float H(float x, float z)
        {
            if (!In(x, z)) return 0;
            foreach (var p in Paths)
            {
                if (DistOut(p.Bounds, x, z) > p.Half + 1.7f) continue;
                Project(p, x, z, out float d, out float s, out _);
                if (d <= p.Half + 1.2f) return ProfileAt(p, s);
            }
            return Grid(x, z);
        }

        /// The grid only (for building meshes, where the roads are drawn on their own).
        public static float Grid(float x, float z)
        {
            if (grid == null) Build();
            float fx = (x - Field.xMin) / Cell, fz = (z - Field.yMin) / Cell;
            int i = Mathf.Clamp((int)fx, 0, nx - 2), j = Mathf.Clamp((int)fz, 0, nz - 2);
            float tx = Mathf.Clamp01(fx - i), tz = Mathf.Clamp01(fz - j);
            float a = grid[i * nz + j], b = grid[(i + 1) * nz + j], c = grid[i * nz + j + 1], d = grid[(i + 1) * nz + j + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
        }

        /// How steep the ground is (rise over run).
        public static float Slope(float x, float z)
        {
            float dx = Grid(x + 2, z) - Grid(x - 2, z), dz = Grid(x, z + 2) - Grid(x, z - 2);
            return Mathf.Sqrt(dx * dx + dz * dz) / 4f;
        }

        public static bool InLake(float x, float z, float grow = 0) =>
            Sq((x - LakeC.x) / (LakeR.x + grow)) + Sq((z - LakeC.y) / (LakeR.y + grow)) < 1;

        /// Snowy, icy country: everywhere west of the city edge.
        public static bool Snowy(Vector3 p) => p.x < East - 30 && p.z > -560;

        public static string Place(Vector3 p)
        {
            var on = OnPath(p.x, p.z, 6);
            if (on != null) return on.Name;
            if (InLake(p.x, p.z, 10)) return "Crystal Lake";
            if (p.x < -1446 && p.x > -1720 && p.z > 160 && p.z < 470) return "Summit Ski Resort";
            if (Valley.Contains(new Vector2(p.x, p.z)))
            {
                if (p.z > 285 && p.z < 315) return "Main Street, Pinecrest";
                if (p.z < 135) return "Crystal Lake";
                return "Pinecrest";
            }
            return p.z < -560 ? "The Bluffs" : "The Woods";
        }
    }

    /// Lifts a walker's model onto the ground (the dunes and the mountains). The walker itself
    /// stays at y 0, so paths and arrival checks work as in town; only the visible body rises.
    public class SandFeet : MonoBehaviour
    {
        public Dog Pet;
        bool lifted; float feet; Vector3 was;
        /// Where the player's feet were last frame: tells a tunnel floor from the hill over it.
        public static float Feet;

        public static float Ground(Vector3 p)
        {
            if (Basement.Riding) return ParkingGarage.FootY;
            if (Vessel.With(p, out float deck)) return deck;
            if (Trailer.All.Count > 0 && Trailer.Feet(p, out float bed)) return bed;
            if (p.z < -5000) return Basement.GroundY(p.x, p.z, Basement.Feet, out float deep) ? deep : Abroad.Level(p.x, p.z, Abroad.Feet);
            if (Lab.GroundY(p, out float lab)) return lab;
            if (Manor.In(p)) return Manor.H(p.x, p.z);
            if (Basement.GroundY(p.x, p.z, Basement.Feet, out float under)) return under;
            if (ParkingGarage.At(p) != null) return ParkingGarage.FeetAt(p);
            if (AirHouse.At(p) is AirHouse air) return air.GroundY(p.x, p.z, ParkingGarage.FootY);
            if (Hall.At(p)) return Hall.FootY;
            if (WarCity.Low(p, out under)) return under;
            if (WestDive.Floor(p.x, p.z, 0, out under)) return under;
            if (Dunes.OnSand(p)) return Dunes.H(p.x, p.z);
            if (Mtn.In(p.x, p.z))
            {
                // Same ground as the cars: in a tunnel the hill above isn't the ground, and a road in a cut sits
                // a little above the dug-out hill under it (riders sank into I-10 and rode up over Elk Ridge).
                float hill = Mtn.H(p.x, p.z), g = Town.GroundY(p.x, p.z, Feet);
                return Mathf.Abs(g - hill) < 0.01f ? hill + Town.PorchY(p.x, p.z) : g;
            }
            return 0;
        }

        void LateUpdate()
        {
            using var part = FrameParts.In("standing on hills");
            var p = transform.position;
            bool aboard = Vessel.With(p, out _), mine = Avatar.Player == transform;
            bool on = (Dunes.OnSand(p) || Manor.In(p) || Mtn.In(p.x, p.z) || Abroad.Hilly(p) || ParkingGarage.At(p) != null || (Pet != null || Avatar.Player == transform) && AirHouse.At(p) != null || Hall.At(p) || WarCity.Low(p, out _) || Basement.Here != null && Basement.Over(p.x, p.z) != null || aboard) && (Pet == null || !Pet.Riding) && !(Rooftops.Aloft && Avatar.Player == transform) && p.y < 0.05f && !(aboard && mine && Vessel.Seated);
            if (!on && Avatar.Player == transform && !Rooftops.Aloft) Feet = 0;
            if (!on && !lifted) return;
            float h = on ? Ground(p) : 0;
            if (on && p.z < -5000 && Basement.Here == null && !aboard)
            {
                // Everyone keeps to the level they're on; you say which one that is when you're put somewhere.
                if (Avatar.Player == transform || (p - was).sqrMagnitude > 16) feet = Abroad.Feet;
                feet = h = Abroad.Level(p.x, p.z, feet); was = p;
                if (Avatar.Player == transform) Abroad.Feet = h;
            }
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                var l = c.localPosition; l.y = h; c.localPosition = l;
            }
            if (Avatar.Player == transform) Feet = h;
            lifted = on;
        }
    }
}
