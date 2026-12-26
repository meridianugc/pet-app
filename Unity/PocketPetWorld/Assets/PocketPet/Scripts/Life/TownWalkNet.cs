using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Every sidewalk and crosswalk in town joined up, and every door, bench and bus stop along them,
    /// so people can walk from any one of them to any other the way a person would.
    public class WalkNet
    {
        public class Corner { public Vector3 P; public readonly List<int> Edges = new List<int>(); }
        public class Edge
        {
            public int A, B; public float Len;
            public bool Crossing;           // over the road rather than along it
            public Town.Node Light;         // the lights that cover it, if there are any
            public bool AlongX;
            public bool Bad;                // something stands in the way
        }
        public enum Kind { Home, Shop, Food, Office, Bench, Stop }
        public class Place
        {
            public Kind K; public string Name, Trade;
            public Vector3 Door;            // where they go in, or the middle of the bench
            public Vector3 Into;            // the way they face going in (on a bench: the way they look)
            public Vector3? Step, Top;      // the foot of the steps up to it, and the edge of the porch
            public int Edge = -1; public float At; public Vector3 Walk;     // where it meets the sidewalk
            public bool Ok; public int Taken;
        }
        /// One leg of a walk: to P, over edge Via (-1: off the sidewalk, up to a door).
        public struct Leg { public Vector3 P; public int Via; }

        public readonly List<Corner> Corners = new List<Corner>();
        public readonly List<Edge> Edges = new List<Edge>();
        public readonly List<Place> Places = new List<Place>();
        readonly Dictionary<Vector2Int, int> byspot = new Dictionary<Vector2Int, int>();
        readonly Dictionary<Vector2Int, List<int>> cells = new Dictionary<Vector2Int, List<int>>();
        const float Cell = 60;

        public System.Func<Vector3, bool> Clear;            // can a person stand here?
        public int Snapped { get; private set; }
        public int Checked { get; private set; }
        public bool Ready => Snapped >= Places.Count && Checked >= Edges.Count;

        // ---------- Putting it together ----------

        public int AddCorner(Vector3 p)
        {
            var key = new Vector2Int(Mathf.RoundToInt(p.x * 2), Mathf.RoundToInt(p.z * 2));
            if (byspot.TryGetValue(key, out int i)) return i;
            Corners.Add(new Corner { P = p }); return byspot[key] = Corners.Count - 1;
        }

        public Edge Join(int a, int b)
        {
            if (a == b) return null;
            foreach (int e in Corners[a].Edges) if (Edges[e].A == b || Edges[e].B == b) return Edges[e];
            var d = Corners[b].P - Corners[a].P;
            var made = new Edge { A = a, B = b, Len = d.magnitude, AlongX = Mathf.Abs(d.x) > Mathf.Abs(d.z) };
            Edges.Add(made); Corners[a].Edges.Add(Edges.Count - 1); Corners[b].Edges.Add(Edges.Count - 1);
            int n = Mathf.Max(1, Mathf.CeilToInt(made.Len / (Cell / 2)));
            for (int i = 0; i <= n; i++)
            {
                var key = CellOf(Vector3.Lerp(Corners[a].P, Corners[b].P, i / (float)n));
                if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<int>();
                if (l.Count == 0 || l[l.Count - 1] != Edges.Count - 1) l.Add(Edges.Count - 1);
            }
            return made;
        }

        static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));

        /// The edges with any part within about `reach` of p.
        public void Near(Vector3 p, float reach, List<int> into)
        {
            into.Clear(); int r = Mathf.CeilToInt(reach / Cell); var c = CellOf(p);
            for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++)
                if (cells.TryGetValue(new Vector2Int(c.x + x, c.y + z), out var l)) foreach (int e in l) if (!into.Contains(e)) into.Add(e);
        }

        public Vector3 On(int edge, float t) { var e = Edges[edge]; return Vector3.Lerp(Corners[e.A].P, Corners[e.B].P, t); }

        readonly List<int> found = new List<int>();

        /// The nearest spot on a sidewalk.
        public int Nearest(Vector3 p, float reach, out float t)
        {
            t = 0; int best = -1; float near = reach * reach; Near(p, reach, found);
            foreach (int i in found)
            {
                var e = Edges[i]; if (e.Bad || e.Crossing) continue;
                Vector3 a = Corners[e.A].P, d = Corners[e.B].P - a; float k = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 0.01f));
                var q = a + d * k - p; q.y = 0;
                if (q.sqrMagnitude < near) { near = q.sqrMagnitude; best = i; t = k; }
            }
            return best;
        }

        /// A little of the checking at a time: is each sidewalk free to walk, and where does each door meet one.
        public void Tick()
        {
            if (Checked < Edges.Count)
            {
                var e = Edges[Checked++]; Vector3 a = Corners[e.A].P, b = Corners[e.B].P;
                int n = Mathf.Max(2, Mathf.CeilToInt(e.Len / 2.5f));
                var side = Vector3.Cross(Vector3.up, (b - a).normalized) * 0.75f;
                for (int i = 0; i <= n && !e.Bad; i++) if (!Room(Vector3.Lerp(a, b, i / (float)n), side)) e.Bad = true;
                return;
            }
            for (int k = 0; k < 2 && Snapped < Places.Count; k++)
            {
                var p = Places[Snapped++]; var foot = p.Step ?? p.Door;
                p.Edge = Nearest(foot, 26, out p.At);
                if (p.Edge < 0) continue;
                p.Walk = On(p.Edge, p.At); p.Ok = true;
                float far = (foot - p.Walk).magnitude; if (p.K == Kind.Bench || p.K == Kind.Stop) far -= 0.7f; else if (p.Step == null) far -= 0.8f;
                var side = Vector3.Cross(Vector3.up, (foot - p.Walk).normalized) * 0.7f;
                for (float s = 0.5f; s < far && p.Ok; s += 0.7f) if (!Room(Vector3.MoveTowards(p.Walk, foot, s), side)) p.Ok = false;
            }
        }

        /// Free here, or a step to either side: people walk round a lamp post.
        bool Room(Vector3 p, Vector3 side) => Clear(p) || Clear(p + side) || Clear(p - side);

        // ---------- Finding the way ----------

        float[] cost; int[] via, from, stamp; int run;
        readonly List<(float f, int c)> heap = new List<(float, int)>();

        void Push(float f, int c)
        {
            heap.Add((f, c)); int i = heap.Count - 1;
            while (i > 0 && heap[(i - 1) / 2].f > heap[i].f) { (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]); i = (i - 1) / 2; }
        }

        int Pop()
        {
            int top = heap[0].c; heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
            for (int i = 0; ;)
            {
                int l = i * 2 + 1; if (l >= heap.Count) break;
                if (l + 1 < heap.Count && heap[l + 1].f < heap[l].f) l++;
                if (heap[i].f <= heap[l].f) break;
                (heap[i], heap[l]) = (heap[l], heap[i]); i = l;
            }
            return top;
        }

        /// The way from one spot on a sidewalk to another. False if there isn't one within reach.
        public bool Route(int edge0, float t0, int edge1, float t1, List<Leg> legs)
        {
            legs.Clear(); if (edge0 < 0 || edge1 < 0) return false;
            var goal = On(edge1, t1);
            if (edge0 == edge1) { legs.Add(new Leg { P = goal, Via = edge0 }); return true; }
            if (cost == null || cost.Length < Corners.Count) { cost = new float[Corners.Count]; via = new int[Corners.Count]; from = new int[Corners.Count]; stamp = new int[Corners.Count]; }
            run++; heap.Clear(); var e0 = Edges[edge0]; var e1 = Edges[edge1];
            void Reach(int c, float g, int e, int f)
            {
                if (stamp[c] == run && cost[c] <= g) return;
                stamp[c] = run; cost[c] = g; via[c] = e; from[c] = f; Push(g + (Corners[c].P - goal).magnitude, c);
            }
            Reach(e0.A, e0.Len * t0, edge0, -1); Reach(e0.B, e0.Len * (1 - t0), edge0, -1);
            float best = 1e9f; int last = -1;
            for (int n = 0; n < 900 && heap.Count > 0; n++)
            {
                float f = heap[0].f; int c = Pop(); if (f >= best) break;
                if (f > cost[c] + (Corners[c].P - goal).magnitude + 0.01f) continue;
                if (c == e1.A || c == e1.B) { float whole = cost[c] + e1.Len * (c == e1.A ? t1 : 1 - t1); if (whole < best) { best = whole; last = c; } }
                foreach (int i in Corners[c].Edges)
                {
                    var e = Edges[i]; if (e.Bad) continue;
                    Reach(e.A == c ? e.B : e.A, cost[c] + e.Len + (e.Crossing ? 7 : 0), i, c);
                }
            }
            if (last < 0) return false;
            legs.Add(new Leg { P = goal, Via = edge1 });
            for (int c = last; c >= 0; c = from[c]) legs.Add(new Leg { P = Corners[c].P, Via = via[c] });
            legs.Reverse(); return true;
        }

        /// May somebody step off the curb here now, with time to get across?
        public static bool MayCross(Edge e)
        {
            if (e.Light == null) return true;
            float t = (Time.time + e.Light.Offset) % Town.Cycle;            // the same beat the cars go by (Town.Light)
            return e.AlongX ? t < 7 || t > 29.3f : t > 15.3f && t < 21;
        }
    }

    public partial class Town
    {
        public WalkNet Net { get; private set; }
        /// Doors of the houses, put here as the houses are built: the door, the foot of its steps, and the way in.
        readonly List<(Vector3 door, Vector3 foot, Vector3 top, Vector3 into)> homeDoors = new List<(Vector3, Vector3, Vector3, Vector3)>();
        /// Benches and bus shelters: the middle of the seat, and the way it faces.
        readonly List<(Vector3 at, Vector3 face, bool stop)> streetSeats = new List<(Vector3, Vector3, bool)>();
        /// Doors of buildings that aren't in a city block or a row of houses, put here as they're built.
        readonly List<WalkNet.Place> loneDoors = new List<WalkNet.Place>();
        int netHomes, netFronts; float netLook;
        readonly List<Rect> bigSolids = new List<Rect>();

        /// Is there room to stand here? Quick enough to ask for everybody on the street.
        public bool FreeStep(Vector3 p)
        {
            foreach (var r in bigSolids) if (r.Contains(new Vector2(p.x, p.z))) return false;
            return !Crowded(p, 0.16f);
        }

        static float WalkY(float x, float z) => x < Mtn.East ? Mtn.H(x, z) + 0.03f : 0.03f;

        static bool WalkRoad(Road r)
        {
            if (r.Highway || r.Sky || r.Mountain || r.Wide) return false;
            foreach (var no in new[] { "Exit", "SR ", "US ", "I-", "Bay Bridge", "Tunnel Road", "Coast Highway", "Airport Boulevard", "Loop 1", "Cargo", "Route 9" }) if (r.Name.StartsWith(no)) return false;
            return true;
        }

        /// The sidewalks as a net: four corners at every crossing, the walks between them, and the crosswalks.
        void MakeNet()
        {
            var net = Net = new WalkNet();
            IndexSolids(); bigSolids.Clear(); foreach (var r in Solids) if (r.width > 400 || r.height > 400) bigSolids.Add(r);
            net.Clear = p =>
            {
                if (!Walkable(p)) return false;
                foreach (var sp in Spans) { float s = sp.R.Horizontal ? p.x : p.z, o = sp.R.Horizontal ? p.z : p.x; if (WalkRoad(sp.R) && Mathf.Abs(o - sp.R.At) < sp.R.Width / 2 + 2 && sp.At(s) > 0.05f) return false; }
                return true;
            };
            const float Off = Sidewalk * 0.55f;
            int C(float x, float z) => net.AddCorner(new Vector3(x, WalkY(x, z), z));
            void Cross(int a, int b, bool road, Node light) { var e = net.Join(a, b); if (e != null && road) { e.Crossing = true; e.Light = light; } }

            foreach (var n in Nodes)
            {
                if (n.H == null || n.V == null || !WalkRoad(n.H) || !WalkRoad(n.V)) continue;
                float x = n.V.Width / 2 + Off, z = n.H.Width / 2 + Off; var p = n.P;
                int sw = C(p.x - x, p.z - z), se = C(p.x + x, p.z - z), nw = C(p.x - x, p.z + z), ne = C(p.x + x, p.z + z);
                var light = n.Signal ? n : null;
                Cross(nw, ne, Continues(n, n.H, 1), light); Cross(sw, se, Continues(n, n.H, -1), light);
                Cross(sw, nw, Continues(n, n.V, -1), light); Cross(se, ne, Continues(n, n.V, 1), light);
            }
            foreach (var r in Roads)
            {
                if (!WalkRoad(r)) continue;
                var along = Nodes.FindAll(n => (r.Horizontal ? n.H : n.V) == r && !IsOverpass(n));
                along.Sort((a, b) => (r.Horizontal ? a.P.x : a.P.z).CompareTo(r.Horizontal ? b.P.x : b.P.z));
                float side = r.Width / 2 + Off;
                int At(float s, int e) => r.Horizontal ? C(s, r.At + e * side) : C(r.At + e * side, s);
                // Where the walk stops short of node n, coming from `dir` (+1: from below).
                float Edge(Node n, int dir) { var o = r.Horizontal ? n.V : n.H; return (r.Horizontal ? n.P.x : n.P.z) - dir * (o.Width / 2 + (WalkRoad(o) ? Off : 1.5f)); }
                float first = along.Count > 0 ? Edge(along[0], 1) : r.To - 1, last = along.Count > 0 ? Edge(along[along.Count - 1], -1) : 0;
                // Past the last crossing, down to where the street ends.
                if (first - r.From > 9) { foreach (int e in new[] { -1, 1 }) net.Join(At(r.From + 1, e), At(first, e)); Cross(At(r.From + 1, -1), At(r.From + 1, 1), true, null); }
                if (along.Count > 0 && r.To - last > 9) { foreach (int e in new[] { -1, 1 }) net.Join(At(last, e), At(r.To - 1, e)); Cross(At(r.To - 1, -1), At(r.To - 1, 1), true, null); }
                for (int i = 0; i + 1 < along.Count; i++)
                {
                    float a = Edge(along[i], -1), b = Edge(along[i + 1], 1);
                    if (b - a < 1) continue;
                    foreach (int e in new[] { -1, 1 }) net.Join(At(a, e), At(b, e));
                }
            }
            // The boardwalk, the pier and the lake path aren't beside a road.
            foreach (var loop in ExtraWalks)
                for (int i = 0; i < loop.Count; i++)
                {
                    Vector3 a = loop[i], b = loop[(i + 1) % loop.Count];
                    if ((b - a).magnitude < 3 || net.Nearest((a + b) / 2, 4, out _) >= 0) continue;
                    int ca = C(a.x, a.z), cb = C(b.x, b.z); net.Join(ca, cb);
                    foreach (int c in new[] { ca, cb })
                    {
                        int near = -1; float best = 45;
                        for (int k = 0; k < net.Corners.Count; k++) { if (k == ca || k == cb) continue; float d = (net.Corners[k].P - net.Corners[c].P).magnitude; if (d < best) { best = d; near = k; } }
                        if (near >= 0) net.Join(c, near);
                    }
                }
            foreach (var s in MainShops)
            {
                if (s.Open) continue;       // you can see right through these; they have people of their own
                var into = s.North ? Vector3.forward : Vector3.back;
                net.Places.Add(new WalkNet.Place { K = TradeOf(s.Kind), Name = s.Name, Trade = s.Kind, Door = V(s.X, 0.03f, s.Front) - into * 0.12f, Into = into });
            }
            foreach (var (at, face, stop) in streetSeats) net.Places.Add(new WalkNet.Place { K = stop ? WalkNet.Kind.Stop : WalkNet.Kind.Bench, Name = stop ? "the bus stop" : "a bench", Door = at, Into = face });
            net.Places.AddRange(loneDoors); netHomes = netFronts = 0; MorePlaces();
        }

        static WalkNet.Kind TradeOf(string kind) => kind == "cafe" || kind == "diner" || kind == "bakery" || kind == "deli" ? WalkNet.Kind.Food : kind == "desk" || kind == "clinic" ? WalkNet.Kind.Office : WalkNet.Kind.Shop;

        /// Some blocks are built later than others: their doors join in when they're there.
        void MorePlaces()
        {
            for (; netHomes < homeDoors.Count; netHomes++)
            {
                var (door, foot, top, into) = homeDoors[netHomes];
                Net.Places.Add(new WalkNet.Place { K = WalkNet.Kind.Home, Name = "home", Door = door, Step = foot, Top = top, Into = into });
            }
            for (; netFronts < cityFronts.Count; netFronts++)
                foreach (var (unit, at, turn) in cityFronts[netFronts].Shops)
                {
                    bool lobby = unit >= LobbyUnit && unit < LobbyUnit + 100; var into = turn * Vector3.forward;
                    var door = at + turn * V(lobby ? 0 : UnitDoor(unit), 0, -0.12f); door.y = WalkY(door.x, door.z);
                    var s = lobby ? null : ShopOf(unit);
                    Net.Places.Add(new WalkNet.Place { K = lobby ? WalkNet.Kind.Home : TradeOf(s.Kind), Name = lobby ? "home" : s.Name, Trade = lobby ? "lobby" : s.Kind, Door = door, Into = into });
                }
        }

        /// Called every frame while you're in town.
        public void NetTick()
        {
            if (Net == null) { MakeNet(); return; }
            if (Time.unscaledTime > netLook) { netLook = Time.unscaledTime + 3; if (netHomes < homeDoors.Count || netFronts < cityFronts.Count) MorePlaces(); }
            for (int i = 0; i < 2 && !Net.Ready; i++) Net.Tick();
        }
    }
}
