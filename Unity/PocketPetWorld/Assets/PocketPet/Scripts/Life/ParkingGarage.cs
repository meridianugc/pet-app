using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The shape of a multi-level parking garage: where the floor is at every spot and height, what
    /// stops a car or a walker on each level, and where the bays are. No visuals in here (those are
    /// in TownGarages.cs), just the rules, so cars, feet and the camera all agree.
    ///
    /// Local plan (x east, z north, the street is along z 0):
    ///   row A along the front with the elevator lobby in its middle, an aisle, rows B and C nose to
    ///   nose, a second aisle, then the ramps. Every ramp climbs from the west end to the east end;
    ///   the lanes across both ends link the aisles to the ramps. Cars and people come and go
    ///   through the two gates at street level; people can also use the two doorways by the elevator.
    public class ParkingGarage : IBays
    {
        public const float W = 44, D = 40, H = 4, Slab = 0.35f;
        public const float RampA = 9, RampB = 35, Div = 31;
        public const float BayW = 2.9f, BayL = 5.2f, RowX = 8.95f;
        public const float RowA = 3.0f, RowB = 15.2f, RowC = 20.4f, Spine = 17.8f;   // middles of the rows, and the line between B and C
        public const int PerLevel = 24;
        public static readonly Rect Lobby = Rect.MinMaxRect(17.65f, 0, 26.35f, 5.6f);
        public static readonly Rect Shaft = Rect.MinMaxRect(20.6f, 0.3f, 23.4f, 3.3f);
        public static readonly Vector2[] Gates = { new Vector2(1.0f, 8.2f), new Vector2(35.8f, 43f) };
        public static readonly Vector2[] Doorways = { new Vector2(18.0f, 20.3f), new Vector2(23.7f, 26.0f) };

        public static readonly List<ParkingGarage> All = new List<ParkingGarage>();
        /// How high up you're standing (you walk at y 0 like everywhere in town; only your body is lifted).
        public static float FootY;
        /// While the elevator carries you: its exact height. Below zero when it isn't.
        public static float RideY = -1;
        /// You're on foot in a garage right now.
        public static bool OnFoot;
        /// Your own cars standing in the bays (walkers go round them).
        public static readonly List<(Vector3 at, bool alongZ)> OwnCars = new List<(Vector3, bool)>();

        public int Id { get; set; }              // 1, 2... (kept in the save)
        public string Name { get; set; }
        public Rect Foot;           // on the ground, in the world
        public int Levels;
        /// Which end wall has the wide doorway for people on foot (1 east, -1 west, 0 neither): the airport's
        /// garages open toward the terminal.
        public int Side;
        public static readonly Vector2 SideDoor = new Vector2(12.3f, 15.7f);      // between two columns, z along the end wall
        public float Top => (Levels - 1) * H;

        /// Driveways and the way in on foot: no lamp posts, trees or benches there.
        public static readonly List<Rect> Keep = new List<Rect>();
        public static bool InKeep(Vector3 p, float pad)
        {
            foreach (var r in Keep) if (p.x > r.xMin - pad && p.x < r.xMax + pad && p.z > r.yMin - pad && p.z < r.yMax + pad) return true;
            return false;
        }

        public static ParkingGarage At(float x, float z)
        {
            foreach (var g in All) if (g.Foot.Contains(new Vector2(x, z))) return g;
            return null;
        }
        public static ParkingGarage At(Vector3 p) => At(p.x, p.z);
        public static ParkingGarage ById(int id) => All.Find(g => g.Id == id);

        public Vector3 World(float lx, float y, float lz) => new Vector3(Foot.xMin + lx, y, Foot.yMin + lz);
        Vector2 Local(Vector3 p) => new Vector2(p.x - Foot.xMin, p.z - Foot.yMin);
        static bool OnRamp(Vector2 q) => q.y > Div && q.x > RampA && q.x < RampB;

        // ---------- Floors ----------

        /// The floor you'd be on at (x, z) coming from height fromY.
        public float GroundY(float x, float z, float fromY)
        {
            var q = new Vector2(x - Foot.xMin, z - Foot.yMin);
            bool ramp = OnRamp(q);
            float first = ramp ? (q.x - RampA) / (RampB - RampA) * H : 0, best = first;
            int n = ramp ? Levels - 1 : Levels;
            for (int i = 1; i < n; i++) { float h = first + i * H; if (h <= fromY + 1.3f) best = h; }
            return best;
        }

        /// Where the feet of whoever walks with you belong at p: on your level, or in the elevator cab.
        public static float FeetAt(Vector3 p)
        {
            var g = At(p);
            if (g == null) return 0;
            return RideY >= 0 && Shaft.Contains(g.Local(p)) ? RideY : g.GroundY(p.x, p.z, FootY);
        }

        /// Which level (0 = street) a height is on; on a ramp, the nearer one.
        public int LevelAt(float y) => Mathf.Clamp(Mathf.FloorToInt(y / H + 0.5f), 0, Levels - 1);
        public string LevelName(int level) => level == 0 ? "Street level" : level == Levels - 1 ? "Roof" : "Level " + (level + 1);

        /// Keeps the camera between the floor and the ceiling of the level you're on ('feet' = the car's
        /// or your own floor point), and on your side of the wall along the ramps. The outside is open
        /// above the railings, so the camera may swing out there.
        public static Vector3 CameraFit(Vector3 feet, Vector3 cam)
        {
            if (Basement.In(feet)) return Basement.CameraFit(feet, cam);
            var g = At(feet);
            if (g == null)
            {
                // Dropping off the side: the view stays out there with you, not in the floors you pass.
                if (OffTheSide) for (int i = 1; i <= 12 && At(cam) != null; i++) cam = Vector3.Lerp(cam, new Vector3(feet.x, cam.y, feet.z), i / 12f);
                // Out on the sidewalk: under the first deck or outside, never inside a slab.
                if (feet.y < 3 && At(cam) != null) cam.y = Mathf.Min(cam.y, H - Slab - 0.3f);
                return cam;
            }
            var e = g.Local(feet);
            var q = g.Local(cam);
            if (q.x > RampA - 0.3f && q.x < RampB + 0.3f)
            {
                float z = e.y < Div ? Mathf.Min(q.y, Div - 0.4f) : Mathf.Max(q.y, Div + 0.4f);
                cam.z += z - q.y; q.y = z;
            }
            q = new Vector2(Mathf.Clamp(q.x, 0.1f, W - 0.1f), Mathf.Clamp(q.y, 0.1f, D - 0.1f));
            bool ramp = OnRamp(q);
            float first = ramp ? (q.x - RampA) / (RampB - RampA) * H : 0, floor = first;
            int n = ramp ? g.Levels - 1 : g.Levels, at = 0;
            for (int i = 1; i < n; i++) if (Mathf.Abs(first + i * H - feet.y) < Mathf.Abs(floor - feet.y)) { floor = first + i * H; at = i; }
            float lo = floor + 0.45f, hi = at < n - 1 ? floor + H - Slab - 0.3f : float.MaxValue;
            // Coming off a ramp there's a deck over your head even where the camera still has sky.
            if (!OnRamp(e) && feet.y < g.Top - 1.5f) hi = Mathf.Min(hi, Mathf.Floor(feet.y / H + 0.25f) * H + H - Slab - 0.3f);
            cam.y = Mathf.Clamp(cam.y, lo, Mathf.Max(lo, hi));
            return cam;
        }

        // ---------- Walls ----------

        static bool InAny(Vector2[] spans, float x, float inset) { foreach (var s in spans) if (x > s.x + inset && x < s.y - inset) return true; return false; }

        static bool Open(float x, float y, bool car) => y < 1.2f && (InAny(Gates, x, car ? 0.5f : 0.2f) || (!car && InAny(Doorways, x, 0.2f)));

        /// Does something stop a move from 'from' (at its height) to 'to'? For the car, 'to' is its
        /// nose, so the margins are wider. Already squeezed against a wall, you can always move away.
        public static bool Wall(Vector3 from, Vector3 to, bool car)
        {
            foreach (var g in All)
            {
                bool a = g.Foot.Contains(new Vector2(from.x, from.z)), b = g.Foot.Contains(new Vector2(to.x, to.z));
                if ((a || b) && g.Stops(g.Local(from), g.Local(to), from.y, a, b, car)) return true;
            }
            return false;
        }

        /// On your way through the doorway in the end wall.
        bool ThroughSide(Vector2 f, Vector2 t, float y, bool car)
        {
            if (Side == 0 || car || y > 1.2f) return false;
            if (Mathf.Min(f.y, t.y) < SideDoor.x + 0.3f || Mathf.Max(f.y, t.y) > SideDoor.y - 0.3f) return false;
            return Side > 0 ? Mathf.Max(f.x, t.x) > W - 1 : Mathf.Min(f.x, t.x) < 1;
        }

        bool Stops(Vector2 f, Vector2 t, float y, bool fin, bool tin, bool car)
        {
            if (ThroughSide(f, t, y, car)) return false;
            if (fin != tin)
            {
                // Through the outside line: only at street level, through a gate or a doorway.
                bool front = (fin ? t.y : f.y) < 0;
                if (!front) return true;
                float k = Mathf.Abs(t.y - f.y) < 1e-5f ? 0 : (0 - f.y) / (t.y - f.y);
                return !Open(Mathf.Lerp(f.x, t.x, k), y, car);
            }
            float side = car ? 1.1f : 0.45f, face = car ? 0.5f : 0.45f;
            if (t.x < side && t.x < f.x) return true;
            if (t.x > W - side && t.x > f.x) return true;
            if (t.y > D - side && t.y > f.y) return true;
            if (t.y < face && !Open(t.x, y, car)) { if (t.y < f.y || Open(f.x, y, car)) return true; }

            // The wall between the decks and the ramps.
            float df = f.y - Div, dt = t.y - Div;
            if (df * dt < 0)
            {
                float x = Mathf.Lerp(f.x, t.x, df / (df - dt));
                if (x > RampA - 0.2f && x < RampB + 0.2f) return true;
            }
            else if (t.x > RampA && t.x < RampB && Mathf.Abs(dt) < side && Mathf.Abs(dt) < Mathf.Abs(df)) return true;
            if (dt > 0 && df > 0)
            {
                if (f.x <= RampA && t.x > RampA && y > Top - 1) return true;    // the roof's rail over the last ramp
                if (f.x >= RampB && t.x < RampB && y < 1.5f) return true;       // the wall under the first ramp's high end
            }

            // The elevator (cars stay out of the whole lobby).
            if (Enters(f, t, car ? Grow(Lobby, 0.2f, 0.25f) : Grow(Shaft, 0.2f, 0.2f))) return true;
            for (int i = 0; i <= 9; i += 3)
                if (Enters(f, t, Around(RowX + i * BayW, Spine, car ? 0.6f : 0.45f, car ? 0.6f : 0.45f))) return true;

            // Parked cars.
            int level = LevelAt(y);
            if (Mathf.Abs(level * H - y) < 1.6f)
                for (int i = 0; i < PerLevel; i++)
                {
                    int bay = level * PerLevel + i;
                    if (!Visitor(bay)) continue;
                    var c = Spot(i);
                    if (Enters(f, t, Around(c.x, c.y, car ? 1.3f : 1.1f, car ? 2.45f : 2.3f))) return true;
                }
            if (!car)
                foreach (var (at, alongZ) in OwnCars)
                {
                    if (Mathf.Abs(at.y - y) > 1.6f) continue;
                    var c = Local(at);
                    if (Enters(f, t, Around(c.x, c.y, alongZ ? 0.98f : 2.2f, alongZ ? 2.2f : 0.98f))) return true;
                }
            return false;
        }

        /// The concrete railing round the outside, on every level.
        public const float RailTop = 1.1f;
        /// You're in the air beside the building, on your way down from an upper level.
        public static bool OffTheSide;

        /// Is what stops you between a (inside) and b (outside) just that railing? By the elevator it isn't.
        public bool Rail(Vector3 a, Vector3 b)
        {
            Vector2 p = Local(a), q = Local(b);
            if (q.x < 0 || q.x > W || q.y > D) return true;
            if (q.y >= 0) return false;
            float x = Mathf.Lerp(p.x, q.x, Mathf.InverseLerp(p.y, q.y, 0));
            return x < Shaft.xMin - 0.4f || x > Shaft.xMax + 0.4f;
        }

        static Rect Around(float x, float z, float hx, float hz) => new Rect(x - hx, z - hz, hx * 2, hz * 2);
        static Rect Grow(Rect r, float x, float z) => Rect.MinMaxRect(r.xMin - x, r.yMin - z, r.xMax + x, r.yMax + z);
        static bool Enters(Vector2 f, Vector2 t, Rect r) => r.Contains(t) && !r.Contains(f);

        /// Is the straight way across the floor from a to b clear? (For tap-to-walk.)
        public static bool Clear(Vector3 a, Vector3 b, float y)
        {
            a.y = b.y = y;
            float len = (b - a).magnitude;
            int n = Mathf.CeilToInt(len / 0.25f);
            var at = a;
            for (int i = 1; i <= n; i++)
            {
                var next = Vector3.Lerp(a, b, i / (float)n);
                if (Wall(at, next, false)) return false;
                var g = At(next);
                next.y = g != null ? g.GroundY(next.x, next.z, at.y) : 0;
                at = next;
            }
            return true;
        }

        /// A way to walk from a to b on one level, round the parked cars and columns. Null when no garage
        /// is involved (walk as usual); empty when you can't get there from here.
        public static List<Vector3> Route(Vector3 a, Vector3 b, float y)
        {
            var ship = Vessel.Route(a, b); if (ship != null) return ship;
            var under = Basement.Route(a, b, y); if (under != null) return under;
            var g = At(a) ?? At(b);
            if (g == null) return null;
            a.y = b.y = 0;
            var way = new List<Vector3>();
            if (Clear(a, b, y)) { way.Add(b); return way; }
            const int M = 6;                                   // meters of sidewalk around the building
            int nx = (int)W + M * 2, nz = (int)D + M * 2;
            Vector3 P(int i) => new Vector3(g.Foot.xMin - M + i % nx + 0.5f, 0, g.Foot.yMin - M + i / nx + 0.5f);
            int CellOf(Vector3 p)
            {
                int x = Mathf.FloorToInt(p.x - g.Foot.xMin + M), z = Mathf.FloorToInt(p.z - g.Foot.yMin + M);
                return x < 0 || z < 0 || x >= nx || z >= nz ? -1 : z * nx + x;
            }
            bool Ok(int i)
            {
                var p = P(i);
                if (!g.Foot.Contains(new Vector2(p.x, p.z))) return y < 1;
                return !OnRamp(g.Local(p));
            }
            bool Hop(Vector3 from, Vector3 to)
            {
                var m = (from + to) / 2; from.y = m.y = to.y = y;
                return !Wall(from, m, false) && !Wall(m, to, false);
            }
            var came = new int[nx * nz];
            for (int i = 0; i < came.Length; i++) came[i] = -1;
            var open = new Queue<int>();
            int start = CellOf(a);
            if (start < 0) return way;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = start % nx + dx, z = start / nx + dz, c = z * nx + x;
                    if (x < 0 || z < 0 || x >= nx || z >= nz || came[c] >= 0 || !Ok(c) || !Clear(a, P(c), y)) continue;
                    came[c] = c; open.Enqueue(c);
                }
            int end = -1;
            while (open.Count > 0)
            {
                int c = open.Dequeue();
                var p = P(c);
                if ((p - b).sqrMagnitude < 2.6f && Clear(p, b, y)) { end = c; break; }
                for (int k = 0; k < 4; k++)
                {
                    int x = c % nx + (k == 0 ? 1 : k == 1 ? -1 : 0), z = c / nx + (k == 2 ? 1 : k == 3 ? -1 : 0), n = z * nx + x;
                    if (x < 0 || z < 0 || x >= nx || z >= nz || came[n] >= 0 || !Ok(n) || !Hop(p, P(n))) continue;
                    came[n] = c; open.Enqueue(n);
                }
            }
            if (end < 0) return way;
            way.Add(b);
            for (int c = end; ; c = came[c]) { way.Insert(0, P(c)); if (came[c] == c) break; }
            // Pull it straight: skip corners you can already see past.
            var at = a;
            for (int k = 0; k < way.Count - 1;)
            {
                if (Clear(at, way[k + 1], y)) way.RemoveAt(k);
                else at = way[k++];
            }
            return way;
        }

        // ---------- Bays ----------

        /// The middle of bay i (0..23) of any level, in local meters.
        public static Vector2 Spot(int i)
        {
            if (i < 6) return new Vector2(RowX + (i < 3 ? i + 0.5f : i + 3.5f) * BayW, RowA);
            if (i < 15) return new Vector2(RowX + (i - 6 + 0.5f) * BayW, RowB);
            return new Vector2(RowX + (i - 15 + 0.5f) * BayW, RowC);
        }

        public int Bays => Levels * PerLevel;
        public Vector3 BaySpot(int bay) { var c = Spot(bay % PerLevel); return World(c.x, bay / PerLevel * H, c.y); }
        /// Nose in: rows A and C face the street, row B faces away from it.
        public float BayYaw(int bay) { int i = bay % PerLevel; return i >= 6 && i < 15 ? 0 : 180; }
        public bool Valid(int bay) => bay >= 0 && bay < Bays && !Visitor(bay);

        /// Other people's cars stand in these bays: busier near the street, always the same ones, so a
        /// bay you've used is never taken.
        public bool Visitor(int bay)
        {
            int level = bay / PerLevel;
            if (level >= Levels) return false;
            int busy = level == 0 ? 42 : level == Levels - 1 ? 22 : 38 - level * 6;
            uint h = (uint)(bay * 73 + Id * 977 + 13);
            h ^= h << 13; h ^= h >> 17; h ^= h << 5; h *= 2654435761; h ^= h >> 15;
            return h % 100 < busy;
        }

        /// The bay a car at p stands in, or -1.
        public int BayAt(Vector3 p)
        {
            var q = Local(p);
            int level = LevelAt(p.y);
            if (Mathf.Abs(level * H - p.y) > 1) return -1;
            for (int i = 0; i < PerLevel; i++)
            {
                var c = Spot(i);
                if (Mathf.Abs(q.x - c.x) < BayW * 0.5f && Mathf.Abs(q.y - c.y) < 2.4f) return level * PerLevel + i;
            }
            return -1;
        }

        /// What's painted on the ground: "Level 3, bay 14".
        public string BayName(int bay) => LevelName(bay / PerLevel) + ", bay " + (bay % PerLevel + 1);
        public int BayNumber(int bay) => bay % PerLevel + 1;
        public Vector3 LiftStand => World(22, 0, 4.5f);
        public Vector3 LiftCab => World(22, 0, 1.8f);
    }
}
