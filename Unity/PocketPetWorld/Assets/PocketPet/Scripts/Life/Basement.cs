using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Anywhere one of your cars can be left in a numbered bay: the city's parking garages and the
    /// garages under your homes. The number is kept in the save.
    public interface IBays
    {
        int Id { get; }
        string Name { get; }
        bool Valid(int bay);
        Vector3 BaySpot(int bay);
        float BayYaw(int bay);
        int BayAt(Vector3 p);
        string BayName(int bay);
        int BayNumber(int bay);
    }

    public static class CarBays
    {
        public static IBays ById(int id) => id >= Trailer.FirstId ? Trailer.ById(id) : id >= Basement.FirstId ? (IBays)Basement.ById(id) : ParkingGarage.ById(id);
        /// The garage a car at p (its real height) stands in.
        public static IBays At(Vector3 p) => Basement.At(p) ?? (IBays)ParkingGarage.At(p);
    }

    /// A garage under a building: a ramp in an open cut down from the street, a doorway at the bottom,
    /// the hall with its bays, and an elevator up into the building. This is only its shape (where the
    /// floor is, what stops you, where the bays are and how the camera fits), so cars, feet and the
    /// camera agree. The looks are in TownBasement.cs. Like the cargo tunnel, everything in here is
    /// lower than the ground: heights are negative.
    ///
    /// Local plan: z 0 is the edge of the lot at the street, z grows into the lot, x is to the right.
    public partial class Basement : IBays
    {
        public const int FirstId = 100;
        /// How far down the floor is, the room over it, and half the ramp's width (between its curbs, between its walls).
        public float Deep = 5f, Clear = 3.6f, Half = 3.4f, Wall = 3.7f;
        public float Ceiling => Clear - Deep;      // like every height in here, counted from the street outside (Origin.y)

        public static readonly List<Basement> All = new List<Basement>();
        /// The one you're down in, on foot or in your car. Null up on the street.
        public static Basement Here;
        /// The elevator is carrying you (the walls and the floor rules are off, the camera stays in the cab).
        public static bool Riding;
        /// Your own cars standing down here (walkers go round them).
        public static readonly List<(Vector3 at, float yaw)> OwnCars = new List<(Vector3, float)>();

        public struct Bay { public Vector2 At; public float Yaw; public bool Mine; }

        public int Id { get; set; }
        public string Name { get; set; }
        public Vector3 Origin; public float Yaw;
        public float RampX, RampA, RampB, Roof;             // the ramp's middle, where it starts and ends, and where its roof begins
        public Rect[] Rooms;                                // the floor of the hall: together one open space
        public Rect Cab, Lobby;                             // the elevator (behind the hall's wall, open to it) and the walk-only floor in front
        public Rect[] Posts;
        public Bay[] Bays;
        public int Busy = 45;                               // how many in a hundred bays have a neighbor's car in them

        /// How it's dressed: the wall stone, the building's color, the names on its signs, and the arrows on the floor.
        public string Style = "tower", Stone = "#D8CFBC", Accent = "#8A6A3C", Sign, Plate = "RESIDENT", LiftSign = "ELEVATOR";
        public (float x, float z, Vector2 d)[] Arrows = new (float, float, Vector2)[0];
        public float Street = -3.4f;                        // where its driveway meets the road
        public string[] Homes = { "tower" };                // the keys of the homes its elevator goes up to (LifeHomes.cs)

        public string[] Shops = { };                        // and of the businesses: "biz:" or "shop:" and their id
        public int Tower = -1;                              // the office tower or apartments it's under, whose own elevator comes down here

        /// The garage under this home or business. Null when it has none.
        public static Basement For(string key) => key == null ? null : All.Find(b => System.Array.IndexOf(b.Homes, key) >= 0 || System.Array.IndexOf(b.Shops, key) >= 0);
        public static Basement UnderTower(int kind) => All.Find(b => b.Tower == kind);

        Rect ramp, bounds, around;

        /// Quick no for the many that are nowhere near: (x, z) is more than `pad` from all of it.
        bool Away(float x, float z, float pad = 1) => x < around.xMin - pad || x > around.xMax + pad || z < around.yMin - pad || z > around.yMax + pad;

        public Basement Ready()
        {
            ramp = Rect.MinMaxRect(RampX - Wall, RampA - 5, RampX + Wall, RampB + 0.5f);
            bounds = ramp; foreach (var r in Rooms) bounds = Join(bounds, r); bounds = Join(bounds, Cab);
            around = OnMap(bounds);
            Cut = OnMap(Rect.MinMaxRect(RampX - Wall, RampA, RampX + Wall, Roof));
            Whole = OnMap(Rect.MinMaxRect(bounds.xMin - 0.4f, RampA, bounds.xMax + 0.4f, bounds.yMax + 0.4f));
            return this;
        }
        static Rect Join(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        public static Basement ById(int id) => All.Find(b => b.Id == id);

        // ---------- Where things are ----------

        public Quaternion Turn => Quaternion.Euler(0, Yaw, 0);
        public Vector3 World(float x, float y, float z) { var p = Origin + Turn * new Vector3(x, 0, z); p.y = Origin.y + y; return p; }
        public Vector2 Local(float x, float z) { var p = Quaternion.Euler(0, -Yaw, 0) * new Vector3(x - Origin.x, 0, z - Origin.z); return new Vector2(p.x, p.z); }
        Vector2 Local(Vector3 p) => Local(p.x, p.z);
        /// A local rectangle on the map (homes stand square to it).
        public Rect OnMap(Rect r)
        {
            Vector3 a = World(r.xMin, 0, r.yMin), b = World(r.xMax, 0, r.yMax);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
        }
        /// The open cut the ramp runs in: a hole in every sheet of ground above it.
        public Rect Cut { get; private set; }

        /// The whole of it, ramp and hall: nothing that lies lower than the street (the sea under a quay) may run through.
        public Rect Whole { get; private set; }

        public Vector3 LiftStand => Level(World(Cab.center.x, 0, Cab.yMax + 1.5f));
        public Vector3 LiftCab => Level(World(Cab.center.x, 0, Cab.center.y));
        static Vector3 Level(Vector3 p) { p.y = 0; return p; }
        /// The height you walk at when you are down here, or so high that no garage is under you.
        public static float Feet => Here != null ? ParkingGarage.FootY : 9999;
        /// Which way you face coming out of the elevator.
        public float LiftOut => Yaw;

        /// Could you see in under the roof from here? Three lines to the top of the doorway: each has to clear the crest of the
        /// ramp, and the wall round the cut if it comes in over the side. A step of leeway, so it's there before you see it.
        public bool LooksIn(Vector3 eye)
        {
            var q = Local(eye); float h = eye.y - Origin.y;
            if (h < -0.6f) return true;                                 // on the ramp or in the hall
            if (q.y > Roof + 1) return false;                           // behind the doorway
            h += 0.4f; float x = q.x - RampX, side = Mathf.Abs(x), z = Mathf.Min(q.y, Roof - 0.1f);
            for (int i = -1; i <= 1; i++)
            {
                float to = i * (Wall - 0.1f);
                // How far along the line it crosses the ramp's start, and the wall on your side.
                float crest = z < RampA ? (RampA - z) / (Roof - z) : 0, wall = side > Wall ? (side - Wall) / Mathf.Abs(x - to) : 0;
                if (crest > 0 && Mathf.Lerp(h, Ceiling, crest) < 0) continue;
                if (wall > crest && Mathf.Lerp(h, Ceiling, wall) < 0.6f) continue;
                return true;
            }
            return false;
        }

        /// How high the ramp is at z.
        public float Floor(float z) => z <= RampA ? 0 : z >= RampB ? -Deep : -Deep * Town.WayEase((z - RampA) / (RampB - RampA));
        float FloorAt(Vector2 q) => ramp.Contains(q) ? Floor(q.y) : -Deep;

        bool Contains(Vector2 q)
        {
            if (!bounds.Contains(q)) return false;
            if (ramp.Contains(q) || Cab.Contains(q)) return true;
            foreach (var r in Rooms) if (r.Contains(q)) return true;
            return false;
        }
        bool Roofed(Vector2 q) => !ramp.Contains(q) || q.y > Roof;

        /// The floor down here under (x, z) for something at height fromY. False where the ground is just the ground.
        public static bool GroundY(float x, float z, float fromY, out float y)
        {
            y = 0;
            foreach (var b in All)
            {
                if (b.Away(x, z)) continue;
                var q = b.Local(x, z);
                if (!b.Contains(q)) continue;
                y = b.FloorAt(q);
                if (y < -0.001f && (!b.Roofed(q) || fromY - b.Origin.y < -2.1f)) { y += b.Origin.y; return true; }
            }
            y = 0; return false;
        }

        /// The garage around p, p's height included. Null at street level.
        public static Basement At(Vector3 p)
        {
            foreach (var b in All) { if (b.Away(p.x, p.z)) continue; float y = p.y - b.Origin.y; if (y < -0.25f && y > -b.Deep - 2 && b.Contains(b.Local(p))) return b; }
            return null;
        }
        public static bool In(Vector3 p) => At(p) != null;

        /// Rain and birdsong don't reach in here.
        public static bool Under(Vector3 p) { var b = At(p); return b != null && b.Roofed(b.Local(p)); }

        // ---------- Walls ----------

        static readonly Vector2[] Around = { Vector2.right, Vector2.left, Vector2.up, Vector2.down, new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f) };

        /// How much room there is round q, out of 24: every way, near and a little further.
        int Room(Vector2 q, float margin)
        {
            int n = 0;
            foreach (var d in Around) for (int i = 1; i <= 3; i++) if (Contains(q + d * (margin * i / 3))) n++;
            return n;
        }

        /// Does something down here (or the wall round the cut, from up on the street) stop a move? 'from' has its
        /// real height. For a car, 'to' is its nose or its side. Already squeezed against a wall, you can move away.
        public static bool Stops(Vector3 from, Vector3 to, bool car)
        {
            foreach (var b in All)
            {
                if (b.Away(from.x, from.z) && b.Away(to.x, to.z)) continue;
                Vector2 t = b.Local(to); if (!b.bounds.Contains(t) && !b.bounds.Contains(b.Local(from))) continue;
                Vector2 f = b.Local(from);
                float y = from.y - b.Origin.y;
                if (y < -0.25f && b.Contains(f)) { if (b.Inside(f, t, car)) return true; continue; }
                // On the street: over the wall into the cut, or through the ground at the bottom of it.
                if (y < -0.25f || t.y < b.RampA + 1.5f || t.y > b.Roof + 0.5f || Mathf.Abs(t.x - b.RampX) > b.Wall + 0.5f) continue;
                if (Mathf.Abs(f.x - b.RampX) > b.Half - 0.1f || f.y > b.Roof) return true;
            }
            return false;
        }

        bool Inside(Vector2 f, Vector2 t, bool car)
        {
            if (!Contains(t)) return true;
            float m = car ? 0.2f : 0.42f; int now = Room(t, m); if (now < 24 && now < Room(f, m)) return true;
            if (car && (Enters(f, t, Lobby) || Cab.Contains(t))) return true;
            foreach (var p in Posts) if (Enters(f, t, Grow(p, car ? 0.25f : 0.35f))) return true;
            for (int i = 0; i < Bays.Length; i++) if (Visitor(i) && Enters(f, t, Stall(Bays[i].At, Bays[i].Yaw, car))) return true;
            if (!car) foreach (var (at, yaw) in OwnCars) if (Enters(f, t, Stall(Local(at), yaw - Yaw, false))) return true;
            return false;
        }

        static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);
        static bool Enters(Vector2 f, Vector2 t, Rect r) => r.Contains(t) && !r.Contains(f);
        static Rect Stall(Vector2 c, float yaw, bool car)
        {
            float w = car ? 1.15f : 1.05f, l = car ? 2.4f : 2.35f;
            if (Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f) (w, l) = (l, w);
            return new Rect(c.x - w, c.y - l, w * 2, l * 2);
        }

        /// Up on the street nobody walks into the open cut (you can, down the ramp: see Town.StepOk).
        public static bool StopsWalk(float x, float z)
        {
            foreach (var b in All) { if (b.Away(x, z)) continue; var q = b.Local(x, z); if (q.y > b.RampA + 1 && q.y < b.Roof + 0.5f && Mathf.Abs(q.x - b.RampX) < b.Wall + 0.6f) return true; }
            return false;
        }

        /// Rolling ground abroad is leveled off round a ramp, and never dips into the hall. h is how high it would be.
        public static float Leveled(float x, float z, float h)
        {
            foreach (var b in All)
            {
                if (!b.Far || b.Away(x, z, 60)) continue;
                var q = b.Local(x, z); if (Mathf.Abs(q.x) > 45 || q.y < -30 || q.y > 60) continue;
                float Off(Rect r) => new Vector2(PocketPet.Num.Max(r.xMin - q.x, 0, q.x - r.xMax), PocketPet.Num.Max(r.yMin - q.y, 0, q.y - r.yMax)).magnitude;
                float level = 1 - Mathf.SmoothStep(0, 1, Off(Rect.MinMaxRect(b.RampX - b.Wall - 2, -5, b.RampX + b.Wall + 2, b.Roof + 2)) / 11);
                h = Mathf.Lerp(h, b.Origin.y, level);
                float over = 1 - Mathf.SmoothStep(0, 1, Off(b.Rooms[0]) / 9); if (over > 0) h = Mathf.Max(h, Mathf.Lerp(h, b.Origin.y - 0.4f, over));
            }
            return h;
        }

        /// Within this far of an open ramp.
        public static bool Near(float x, float z, float pad)
        {
            foreach (var b in All) { var r = Grow(b.Cut, pad); if (r.Contains(new Vector2(x, z))) return true; }
            return false;
        }

        /// The way from a ramp to its street, and a car's width to each side.
        public static bool Driveway(float x, float z, float side = 3.5f)
        {
            foreach (var b in All) { if (b.Away(x, z, 40)) continue; var q = b.Local(x, z); if (Mathf.Abs(q.x - b.RampX) < b.Wall + side && q.y > Mathf.Min(b.Street, 0) - 6 && q.y < b.Roof) return true; }
            return false;
        }

        /// Is (x, z) on a ramp or in a hall, whatever your height?
        public static Basement Over(float x, float z) { foreach (var b in All) if (!b.Away(x, z) && b.Contains(b.Local(x, z))) return b; return null; }

        // ---------- Walking to where you tap ----------

        bool FreeWay(Vector3 a, Vector3 b, float y)
        {
            a.y = b.y = 0; int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.3f)); var at = a; at.y = y;
            for (int i = 1; i <= n; i++)
            {
                var next = Vector3.Lerp(a, b, i / (float)n);
                if (Stops(at, next, false)) return false;
                next.y = GroundY(next.x, next.z, at.y, out float g) ? g : Origin.y; at = next;
            }
            return true;
        }

        /// A way to walk from a to b round the parked cars. Null when you're not down here (walk as usual);
        /// empty when you can't get there.
        public static List<Vector3> Route(Vector3 a, Vector3 b, float y)
        {
            var g = At(new Vector3(a.x, y, a.z)); if (g == null) return null;
            var way = new List<Vector3>(); a.y = b.y = 0;
            var goal = g.Local(b); Vector3 end = b; bool leave = !g.Contains(goal) || goal.y < g.RampA + 1 && g.ramp.Contains(goal);
            if (leave) end = g.World(g.RampX, 0, g.RampA + 1.2f);           // back up the ramp first
            if (g.FreeWay(a, end, y)) { way.Add(end); if (leave) way.Add(b); return way; }
            int nx = Mathf.CeilToInt(g.bounds.width), nz = Mathf.CeilToInt(g.bounds.height); var came = new int[nx * nz]; for (int i = 0; i < came.Length; i++) came[i] = -1;
            Vector2 Spot(int i) => new Vector2(g.bounds.xMin + i % nx + 0.5f, g.bounds.yMin + i / nx + 0.5f);
            Vector3 P(int i) { var q = Spot(i); return g.World(q.x, 0, q.y); }
            bool Hop(Vector2 f, Vector2 t) { var m = (f + t) / 2; return !g.Inside(f, m, false) && !g.Inside(m, t, false); }
            var open = new Queue<int>(); var s = g.Local(a); int sx = Mathf.FloorToInt(s.x - g.bounds.xMin), sz = Mathf.FloorToInt(s.y - g.bounds.yMin);
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    int x = sx + dx, z = sz + dz, c = z * nx + x; if (x < 0 || z < 0 || x >= nx || z >= nz || came[c] >= 0 || !g.Contains(Spot(c)) || !g.FreeWay(a, P(c), y)) continue;
                    came[c] = c; open.Enqueue(c);
                }
            int found = -1; var aim = g.Local(end);
            while (open.Count > 0)
            {
                int c = open.Dequeue(); var q = Spot(c);
                if ((q - aim).sqrMagnitude < 2.6f && g.FreeWay(P(c), end, g.Origin.y + g.FloorAt(q) - 0.3f)) { found = c; break; }
                for (int k = 0; k < 4; k++)
                {
                    int x = c % nx + (k == 0 ? 1 : k == 1 ? -1 : 0), z = c / nx + (k == 2 ? 1 : k == 3 ? -1 : 0), n = z * nx + x;
                    if (x < 0 || z < 0 || x >= nx || z >= nz || came[n] >= 0 || !Hop(q, Spot(n))) continue;
                    came[n] = c; open.Enqueue(n);
                }
            }
            if (found < 0) return way;
            way.Add(end); for (int c = found; ; c = came[c]) { way.Insert(0, P(c)); if (came[c] == c) break; }
            var at = a; float h = y;
            for (int k = 0; k < way.Count - 1;) { if (g.FreeWay(at, way[k + 1], h)) way.RemoveAt(k); else { at = way[k++]; h = GroundY(at.x, at.z, g.Origin.y - g.Deep, out float f) ? Mathf.Min(f, g.Origin.y - 0.3f) : g.Origin.y - 0.3f; } }
            if (leave) way.Add(b);
            return way;
        }

        // ---------- The camera ----------

        /// Between the walls, over the floor and under the ceiling. 'feet' is your own floor point, or the car's.
        public static Vector3 CameraFit(Vector3 feet, Vector3 cam)
        {
            var b = At(feet);
            if (b == null) return cam;
            Vector2 f = b.Local(feet), c = b.Local(cam);
            if (Riding)
            {
                var r = Grow(b.Cab, -0.22f); c = new Vector2(Mathf.Clamp(c.x, r.xMin, r.xMax), Mathf.Clamp(c.y, r.yMin, r.yMax));
                return b.World(c.x, Mathf.Clamp(cam.y, feet.y + 0.5f, feet.y + 2.35f) - b.Origin.y, c.y);
            }
            // Stepping out of the elevator: the camera comes out with you, it doesn't look at the wall over the doors.
            if (b.Cab.Contains(c) && !b.Cab.Contains(f)) c.y = b.Cab.yMax + 0.32f;
            // Back along its own line until there's room round it.
            const float m = 0.3f;
            if (b.Room(c, m) < 24)
                for (int i = 1; i <= 24; i++) { var q = Vector2.Lerp(c, f, i / 24f); if (i < 24 && b.Room(q, m) < 24) continue; c = q; break; }
            float lo = b.FloorAt(c) + 0.5f, hi = b.Roofed(c) || b.Roofed(f) ? b.Ceiling - 0.35f : float.MaxValue;
            // Behind a car on its way in: low enough to see in past the edge of the roof.
            if (!b.Roofed(c)) hi = Mathf.Max(hi, lo + 0.8f);
            return b.World(c.x, Mathf.Clamp(cam.y - b.Origin.y, lo, Mathf.Max(lo, hi)), c.y);
        }

        // ---------- Bays ----------

        public bool Visitor(int i)
        {
            if (i < 0 || i >= Bays.Length || Bays[i].Mine) return false;
            uint h = (uint)(i * 73 + Id * 977 + 13); h ^= h << 13; h ^= h >> 17; h ^= h << 5; h *= 2654435761; h ^= h >> 15;
            return h % 100 < Busy;
        }
        public bool Valid(int bay) => bay >= 0 && bay < Bays.Length && !Visitor(bay);
        public Vector3 BaySpot(int bay) => World(Bays[bay].At.x, -Deep, Bays[bay].At.y);
        public float BayYaw(int bay) => Bays[bay].Yaw + Yaw;
        public int BayAt(Vector3 p)
        {
            if (Mathf.Abs(p.y - Origin.y + Deep) > 1) return -1;
            var q = Local(p);
            for (int i = 0; i < Bays.Length; i++)
            {
                var d = q - Bays[i].At; if (Mathf.Abs(Mathf.Sin(Bays[i].Yaw * Mathf.Deg2Rad)) > 0.7f) d = new Vector2(d.y, d.x);
                if (Mathf.Abs(d.x) < 1.45f && Mathf.Abs(d.y) < 2.4f) return i;
            }
            return -1;
        }
        public int BayNumber(int bay) => bay + 1;
        public string BayName(int bay) => (Bays[bay].Mine ? "your own bay " : "bay ") + (bay + 1);

        // ---------- Plans ----------

        /// What's left of some sheets of ground with a hole cut out of them.
        public static List<Rect> Without(List<Rect> sheets, Rect c)
        {
            var left = new List<Rect>();
            foreach (var a in sheets)
            {
                if (!a.Overlaps(c)) { left.Add(a); continue; }
                float z0 = Mathf.Max(a.yMin, c.yMin), z1 = Mathf.Min(a.yMax, c.yMax);
                if (c.yMin > a.yMin) left.Add(Rect.MinMaxRect(a.xMin, a.yMin, a.xMax, c.yMin));
                if (c.yMax < a.yMax) left.Add(Rect.MinMaxRect(a.xMin, c.yMax, a.xMax, a.yMax));
                if (c.xMin > a.xMin) left.Add(Rect.MinMaxRect(a.xMin, z0, c.xMin, z1));
                if (c.xMax < a.xMax) left.Add(Rect.MinMaxRect(c.xMax, z0, a.xMax, z1));
            }
            return left;
        }

        /// The residents' garage under The Vantage. Its lot is 46 x 56 m; the tower stands over the elevator.
        public static readonly Vector3 VantageLot = new Vector3(537, 0, 297);
        public static Basement Vantage()
        {
            var bays = new List<Bay>();
            // By the elevator, two of them yours; then two rows nose to nose down the middle.
            foreach (float x in new[] { 29.4f, 32.3f }) bays.Add(new Bay { At = new Vector2(x, 26.8f), Yaw = 180, Mine = true });
            for (int i = 0; i < 5; i++) bays.Add(new Bay { At = new Vector2(3.6f + i * 2.9f, 26.8f), Yaw = 180 });
            for (int i = 0; i < 8; i++) bays.Add(new Bay { At = new Vector2(9.95f + i * 2.9f, 39.0f), Yaw = 0 });
            for (int i = 0; i < 8; i++) bays.Add(new Bay { At = new Vector2(9.95f + i * 2.9f, 44.2f), Yaw = 180 });
            var posts = new List<Rect>();
            foreach (float x in new[] { 8.5f, 17.2f, 25.9f, 31.7f }) posts.Add(new Rect(x - 0.3f, 41.6f - 0.3f, 0.6f, 0.6f));
            foreach (float x in new[] { 17.55f, 27.6f }) posts.Add(new Rect(x - 0.3f, 29.2f, 0.6f, 0.6f));
            return new Basement
            {
                Id = FirstId, Tower = 1, Name = "The Vantage garage", Sign = "THE VANTAGE  ·  RESIDENTS", Plate = "PENTHOUSE", LiftSign = "ELEVATOR TO ALL FLOORS", Origin = VantageLot, RampX = 41.2f, RampA = 1.5f, RampB = 39f, Roof = 33f,
                Rooms = new[] { Rect.MinMaxRect(1.5f, 24, 36.9f, 54), Rect.MinMaxRect(36.8f, 38.9f, 44.9f, 54) },
                Cab = Rect.MinMaxRect(21.4f, 20.9f, 24.6f, 24.1f), Lobby = Rect.MinMaxRect(18, 24, 27.2f, 29.4f),
                Posts = posts.ToArray(), Bays = bays.ToArray(),
                // Keep right: in on the right of the ramp, west along the back, east along the front, and back the same way.
                Arrows = new[] { (42.9f, 44f, Vector2.up), (28f, 52.2f, Vector2.left), (14f, 52.2f, Vector2.left), (3.4f, 42f, Vector2.down), (10f, 31.3f, Vector2.right), (15f, 31.3f, Vector2.right), (25f, 34.6f, Vector2.left), (12f, 34.6f, Vector2.left), (6.6f, 42f, Vector2.up), (14f, 48.2f, Vector2.right), (28f, 48.2f, Vector2.right), (39.5f, 44f, Vector2.down) },
            }.Ready();
        }

        public bool Far => Origin.z < -5000;              // in Italy or Sweden, or out west
        /// In California, Texas or Colorado: put up and taken down with the pieces of that land (WestRamps.cs).
        public bool West => Id >= FirstWest && Id < FirstBuilt;
        public const int FirstWest = 180;

        /// Every garage under a home. The spots are open, level ground with a clear way to the street (tour "rampsites").
        public static void Plan()
        {
            All.Clear(); Here = null; Riding = false; All.Add(Vantage());
            const string blue = "#1F8FB2", pine = "#5B3C26", brick = "#9A5A44", white = "#F4EFE3", field = "#8B867C";
            All.Add(Under(101, "maple", "Maple Lane", 34.9f, -38.5f, 270, 3, 0, "lane", brick, "#2E6FBF"));
            All.Add(Under(102, "villa", "Willow Circle", 47.5f, -243, 90, 3.5f, 0, "lane", "#A8705A", "#6A5ACD"));
            All.Add(Under(103, "cottage", "Cedar Cottage", -35.5f, 173.1f, 90, 3, 0, "cottage", "#8D8A82", "#3F5A4A"));
            // Two homes to a garage where the beach houses stand wall to wall.
            All.Add(Under(104, "beach0", "Bluff House", -465.5f, -633.6f, 270, 3, 0, "shore", white, blue));
            All.Add(Under(105, "beach1 beach2", "Sea Glass  ·  Sunset Point", -370, -658.1f, 180, 15, 3, "shore", white, blue));
            All.Add(Under(106, "beach3 beach4", "The Overlook  ·  Casa Marea", -271, -656.6f, 180, 13, 3, "shore", white, blue));
            All.Add(Under(107, "beach5", "Cliffside Manor", -202, -645.4f, 180, 1, 3, "city", "#C9CBCA", "#2B3A48"));
            float[] frames = { -1440.5f, -1390.5f, -1346.5f, -1302.5f }; string[] names = { "Snowberry", "Fir Hollow", "Aspen Ridge", "The Lookout" };
            for (int i = 0; i < 4; i++) All.Add(Under(108 + i, "cabin" + i, names[i], frames[i], 444, 0, 1, 0, "pine", field, pine));
            All.Add(Under(112, "cabin4", "Bear Creek Lodge", -1381.5f, 433.8f, 180, 3, 0, "pine", field, pine));
            All.Add(Under(113, "cabin5", "Elk Ridge Lodge", -1306.5f, 433.8f, 180, 3, 0, "pine", field, pine));
            // Abroad: known from the start, so the country leaves its ground open there. Built with the country (Town.LandBasements).
            // In a row of houses the row leaves a gap for the ramp (Town.EuroBuilding). Cars can't get into the canal city, so
            // its garage is where the causeway ends.
            All.Add(Under(114, "italy0", "Attico Navona", -94.5f, -9108.8f, 90, 3, 0, "roma", "#DCCFB4", "#B8664A"));
            All.Add(Under(117, "italy3", "Torre Montecielo", 2296.4f, -8043.8f, 0, 21, 0, "toscana", "#B9A58A", "#8A5A3C", 50.27f));
            All.Add(Under(115, "italy1", "Casa Oltrefiume", 650, -9292.7f, 0, 3, 0, "toscana", "#CDB48E", "#6B4A32"));
            All.Add(Under(116, "italy2", "Villa Limonaia", -2360, -8040.3f, 0, 3, 0, "toscana", "#E4DAC4", "#8A6A1E", 55.69f));
            All.Add(Under(118, "italy4", "Podere Val d'Oro", 2067, -8290.8f, 0, 3, 0, "toscana", "#C7A878", "#8A5A3C", 26.06f));
            var causeway = Under(119, "italy5", "Palazzo sul Canale", 1802.2f, -9300, 90, 2.2f, 0, "roma", "#E8DDC8", "#9E3B2E"); causeway.Shops = new[] { "biz:gondole" }; All.Add(causeway);
            All.Add(Under(120, "sweden0", "Våning på Gamla Öya", 160, -21157.8f, 0, 3, 0, "stan", "#9A948A", "#8A5A1E"));
            All.Add(Under(121, "sweden1", "Söderloftet", -242.9f, -21660, 90, 3, 0, "stan", "#A39E98", "#24405E", 18));
            All.Add(Under(122, "sweden2", "Villa Djurö", 650, -20916.5f, 180, 2, 0, "stuga", field, "#3A5A3A"));
            All.Add(Under(123, "sweden3", "Stugan vid sjön", -2698.5f, -21847.2f, 270, 3, 0, "stuga", field, "#8E2A20"));
            All.Add(Under(124, "sweden4", "Skärgårdsvillan", 2712.5f, -21661.7f, 0, 3, 0, "stuga", field, "#2D5DA8"));
            All.Add(Under(125, "sweden5", "Fjällstugan", 444.7f, -27224.9f, 180, 1, 0, "stuga", field, "#9E3529"));

            // The businesses. Neighbors share one, and its elevator lists them all. A new business needs a line here:
            // open ground, or a gap in a row of houses abroad, with a clear way to its street (tour "bizsites").
            // Silver Bay.
            All.Add(Shop(130, "biz:karts biz:hawks", "Thunder Alley  ·  Hawks", 1492.5f, -285.5f, 0, "city", "#C4C6C8", "#C62F2F"));
            All.Add(Shop(131, "biz:casino", "Golden Ace", 1331.5f, -304.5f, 180, "city", "#D9CDB2", "#B8892B"));
            All.Add(Shop(132, "biz:golf", "Fairway Club", 1221.5f, 343.5f, 270, "cottage", "#A79F8E", "#2E6B45"));
            All.Add(Shop(133, "biz:coffee", "Daily Grind", 1132.5f, 48.5f, 0, "main", "#9A5A44", "#6B4630"));
            All.Add(Shop(134, "biz:pets", "Paws & Claws", 1470.5f, 48.5f, 0, "main", "#A8705A", "#2F8F83"));
            All.Add(Shop(135, "biz:flowers biz:spa", "Bloom & Co.  ·  Serenity Spa", 1469.5f, -42.5f, 0, "main", "#B08A7A", "#B0527A"));
            All.Add(Shop(136, "biz:storage biz:logistics", "Lockbox  ·  Brightline", 966.5f, -285.5f, 0, "port", "#9DA3A6", "#E07B24"));
            All.Add(Shop(137, "biz:news", "Channel 9", 1390.5f, 157.5f, 0, "city", "#C9CBCA", "#1F5FA8"));
            All.Add(Shop(138, "biz:lumen", "Lumen Labs", 1217.5f, 157.5f, 0, "city", "#D2D3DA", "#7A5AD0"));
            All.Add(Shop(139, "biz:bank", "Maple Trust", 1302.5f, 157.5f, 0, "city", "#D8CFBC", "#2B4A3C"));
            All.Add(Shop(140, "biz:pizza", "Slice Society", 1302.5f, -217.5f, 0, "main", "#9A5A44", "#C2402C"));
            All.Add(Shop(141, "biz:gym", "Ironworks Gym", 1306.5f, -115.5f, 270, "port", "#A6A9AB", "#34506E"));
            All.Add(Shop(142, "biz:brewery", "Two Barrels", 1130.5f, -217.5f, 0, "main", "#8E4F3A", "#B5752A"));
            All.Add(Shop(143, "biz:bolt", "Bolt Burger", 1207.5f, -217.5f, 0, "main", "#D9D2C2", "#E0A21E"));
            All.Add(Shop(144, "biz:greenleaf", "Greenleaf", 1132.5f, -42.5f, 0, "main", "#A39C8A", "#3F8F4A"));
            All.Add(Shop(145, "biz:records", "Neon Records", 1047.5f, -42.5f, 0, "main", "#8A7F94", "#7A4FC0"));
            All.Add(Shop(146, "biz:pawn", "Gold Coast Pawn", 1047.5f, -131.5f, 0, "main", "#B39A6A", "#A8841E"));
            All.Add(Shop(147, "biz:autobody biz:keystone", "Ironside  ·  Keystone", 1094.5f, -305.5f, 180, "port", "#9A9A96", "#E0A21E"));
            All.Add(Shop(148, "biz:eastgate", "Eastgate Field", 1658.5f, 658.5f, 0, "port", "#B4B8BA", "#2D5DA8"));
            // Maple City, the Flats, Main Street and Downtown.
            All.Add(Shop(149, "biz:starlite", "Starlite Motel", 296.5f, -174.5f, 90, "desert", "#C9A27A", "#D2553A"));
            All.Add(Shop(150, "biz:pinline", "Pinline Lanes", 422.5f, -167.5f, 180, "city", "#C9CBCA", "#1E8E96"));
            All.Add(Shop(151, "biz:threadhem", "Thread & Hem", 103.5f, -84.5f, 270, "main", "#9A5A44", "#2F4A66"));
            All.Add(Shop(152, "biz:nestnook", "Nest & Nook", -38.5f, -82.5f, 90, "main", "#A8705A", "#4E7A5A"));
            All.Add(Shop(153, "shop:carwash shop:laundromat shop:drycleaners shop:diner shop:barber shop:tattoo", "Summit Street Shops", 401.5f, 327.5f, 270, "main", "#8E8A82", "#2E6FBF"));
            var halden = Shop(154, "shop:halden", "Halden Tower", 459.5f, 298.5f, 0, "tower", "#C9CBCA", "#1F5F50"); halden.Tower = 0; halden.LiftSign = "ELEVATOR TO ALL FLOORS"; All.Add(halden);
            // Palm Shores: the shacks on the sand and the pier share one across the beach road with a neighbor, or have it one street in.
            All.Add(Shop(155, "biz:resort", "Shoreline Resort", 220.5f, -478.5f, 180, "shore", white, blue));
            All.Add(Shop(156, "biz:pier biz:tiki", "Sunset Pier  ·  Tiki Tide", 312.5f, -606.5f, 270, "shore", white, "#E0703A"));
            All.Add(Shop(157, "biz:surf", "Swell Surf", 52.5f, -605.5f, 270, "shore", white, "#19A0A0"));
            All.Add(Shop(158, "biz:rideroll", "Ride and Roll", 192.5f, -613.5f, 270, "shore", white, "#E0A21E"));
            All.Add(Shop(159, "biz:harborfish biz:reeldeal", "Harbor Fish  ·  Reel Deal", 587.5f, -605.5f, 90, "shore", "#E6E2D6", "#2B4F7A"));
            All.Add(Shop(160, "biz:yachts biz:air", "Bayside Yachts  ·  Coastal Air", 712.5f, -605.5f, 270, "shore", white, "#1F3F66"));
            // Pinecrest.
            All.Add(Shop(161, "biz:cinema", "Silver Screen", -1108.5f, 341.5f, 270, "pine", field, "#9E2F2F"));
            All.Add(Shop(162, "biz:glamp", "Glamp Hollow", -1243.5f, 72.5f, 90, "pine", field, pine));
            All.Add(Shop(163, "biz:ridgeline", "Ridgeline Lumber", -1257.5f, -55.5f, 270, "pine", field, "#8A4A1E"));
            All.Add(Shop(164, "biz:blackbear", "Black Bear Brewing", -1432.5f, 272.5f, 90, "pine", field, "#2E2A26"));
            All.Add(Shop(165, "biz:skiresort", "Summit Ski Resort", -1432.5f, 334.5f, 90, "pine", field, "#2D5DA8"));
            All.Add(Shop(166, "biz:outfit", "Pinecrest Outfitters", -1261.5f, 341.5f, 90, "pine", field, "#3F5A3A"));
            All.Add(Shop(167, "biz:timber", "Timber Lodge", -1208.5f, 141.5f, 180, "pine", field, pine));
            // Italy: on the edge of the big square, or through a gap in the row of houses.
            All.Add(Shop(168, "biz:moda", "Moda Aurelia", -12.5f, -9326.5f, 270, "roma", "#E8DDC8", "#1E1E22"));
            All.Add(Shop(169, "biz:trattoria", "Trattoria da Nonna Rosa", -92.5f, -9287.5f, 90, "roma", "#DCCFB4", "#9E3B2E"));
            All.Add(Shop(170, "biz:gelato", "Gelateria del Ponte", 346, -8826, 270, "roma", "#E2C9A8", "#D9708A"));
            All.Add(Shop(171, "biz:hotelf", "Hotel Fontana", -292, -8451, 90, "roma", "#E8DDC8", "#8A6A1E"));
            All.Add(Shop(172, "biz:cantina", "Cantina Val d'Oro", 1910.5f, -8407.5f, 180, "toscana", "#C7A878", "#6E1F33", 7.43f));
            // Sweden.
            All.Add(Shop(173, "biz:skargard", "Skärgårdsbåtar", 893, -20809.5f, 270, "stan", "#9A948A", "#2D5DA8"));
            All.Add(Shop(174, "biz:fika", "Fikabaren Kanel", 291.5f, -20823.5f, 270, "stan", "#A39E98", "#9E5A2A"));
            All.Add(Shop(175, "biz:nordstjarna", "Hotell Nordstjärnan", 291.5f, -20715.5f, 270, "stan", "#A8A49C", "#24405E"));
            All.Add(Shop(176, "biz:norrsken", "Norrsken Design", 409.5f, -20783, 90, "stan", "#9A948A", "#2F7F7A"));
            All.Add(Shop(177, "biz:bryggeri", "Bryggeri Söder", 9, -21481, 90, "stan", "#A39E98", "#8A5A1E", 18));
            All.Add(Shop(178, "biz:krogen", "Gamla Krogen", -82, -21034, 0, "stan", "#9A948A", "#8E2A20"));
            // Auto World's customer garage: down from the lot, the elevator comes up in the showroom ("show:", LifeAutoWorld.cs).
            var world = Shop(179, "show:autoworld", "Auto World", -200.5f, 84.5f, 270, "port", "#2E3238", "#E8692A"); world.Plate = "CUSTOMER"; world.LiftSign = "SHOWROOM ELEVATOR"; All.Add(world);
            WestPlan(); BuiltPlan();
        }

        /// The garage of a business, or of a few that stand together: the same shape, your own bays.
        static Basement Shop(int id, string shops, string name, float x, float z, float yaw, string style, string stone, string accent, float height = 0)
        {
            var b = Under(id, "", name, x, z, yaw, 3, 0, style, stone, accent, height);
            b.Shops = shops.Split(' '); b.Plate = "OWNER"; b.LiftSign = b.Shops.Length > 1 ? "ELEVATOR TO THE SHOPS" : "ELEVATOR";
            return b;
        }

        /// The private garage under a house: one lane down, five bays (all yours) along the back wall, and the
        /// elevator beside the ramp. 'at' is the middle of the ramp's mouth and yaw the way it goes down.
        /// The hall spreads to the right of the ramp. 'style' is how it's dressed (GarageStyle), 'shorter' brings it closer where the sea is behind it.
        static Basement Under(int id, string homes, string name, float x, float z, float yaw, float street, float shorter, string style, string stone, string accent, float height = 0)
        {
            Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0, z0 - shorter, x1, z1 - shorter);
            var bays = new Bay[5]; for (int i = 0; i < 5; i++) bays[i] = new Bay { At = new Vector2(12.3f - i * 2.9f, 35.8f - shorter), Yaw = 0, Mine = true };
            return new Basement
            {
                Id = id, Homes = homes == "" ? new string[0] : homes.Split(' '), Name = name + " garage", Origin = new Vector3(x, height, z), Yaw = yaw, Street = -street, Style = style, Stone = stone, Accent = accent, Sign = name.ToUpperInvariant(), Plate = "PRIVATE", LiftSign = "HOME  ·  VAULT",
                Deep = 4.4f, Clear = 3.4f, Half = 2.4f, Wall = 2.6f, RampX = 0, RampA = 0.5f, RampB = 23.5f - shorter, Roof = 18.4f - shorter * 0.78f, Busy = 0,
                Rooms = new[] { R(-3.6f, 23.4f, 19.4f, 38.8f) }, Cab = R(6.4f, 20.3f, 9.6f, 23.5f), Lobby = R(4.6f, 23.4f, 11.6f, 26.6f),
                Posts = new Rect[0], Bays = bays, Arrows = new[] { (0f, 28.4f - shorter, Vector2.up), (6f, 30.2f - shorter, Vector2.left) },
            }.Ready();
        }
    }
}
