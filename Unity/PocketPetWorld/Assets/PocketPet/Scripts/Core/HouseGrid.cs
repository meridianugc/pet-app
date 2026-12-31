using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The lot as a grid of 1 m tiles. Tracks which tiles are floor, which are blocked by
    /// furniture, and which edges between tiles have a wall. Finds walking paths with A*.
    public class HouseGrid
    {
        public readonly int MinX, MinZ, Width, Depth;
        readonly bool[,] floor;
        readonly int[,] blocked;
        readonly HashSet<Vector2Int> open;      // never blocked: see OpenSquares
        readonly HashSet<long> walls = new HashSet<long>();

        /// The grid covers cells MinX..MinX+Width-1 by MinZ..MinZ+Depth-1, in world meters.
        public HouseGrid(int minX, int minZ, int width, int depth)
        {
            MinX = minX;
            MinZ = minZ;
            Width = width;
            Depth = depth;
            floor = new bool[width, depth];
            blocked = new int[width, depth];
            foreach (var c in OpenSquares.In(new RectInt(minX, minZ, width, depth))) (open ??= new HashSet<Vector2Int>()).Add(c);
        }

        public bool InBounds(Vector2Int c) => c.x >= MinX && c.y >= MinZ && c.x < MinX + Width && c.y < MinZ + Depth;
        public void SetFloor(Vector2Int c, bool on) { if (InBounds(c)) floor[c.x - MinX, c.y - MinZ] = on; }
        public bool IsFloor(Vector2Int c) => InBounds(c) && floor[c.x - MinX, c.y - MinZ];
        /// Blocking is counted, so two things on one tile both have to go before it frees up.
        public void Block(Vector2Int c, bool on = true) { if (InBounds(c)) blocked[c.x - MinX, c.y - MinZ] = Mathf.Max(0, blocked[c.x - MinX, c.y - MinZ] + (on ? 1 : -1)); }
        /// Nothing on this tile after all.
        public void Free(Vector2Int c) { if (InBounds(c)) blocked[c.x - MinX, c.y - MinZ] = 0; }
        /// How many times each tile of a room is blocked, to put it back the way it was before the furniture came.
        public int[] Remember(RectInt r) { var n = new int[r.width * r.height]; for (int i = 0; i < n.Length; i++) { var c = new Vector2Int(r.xMin + i % r.width, r.yMin + i / r.width); if (InBounds(c)) n[i] = blocked[c.x - MinX, c.y - MinZ]; } return n; }
        public void Restore(RectInt r, int[] n) { for (int i = 0; i < n.Length; i++) { var c = new Vector2Int(r.xMin + i % r.width, r.yMin + i / r.width); if (InBounds(c)) blocked[c.x - MinX, c.y - MinZ] = n[i]; } }
        public bool IsBlocked(Vector2Int c) => !InBounds(c) || blocked[c.x - MinX, c.y - MinZ] > 0 && (open == null || !open.Contains(c));
        public void ClearWalls() => walls.Clear();
        /// Where things really end, for a place whose walls don't follow the tiles (a ruined street). Walking and bullets go by
        /// these; the tiles only find the way.
        public List<Rect> Edges { get; private set; }
        readonly Dictionary<Vector2Int, List<Rect>> edgesAt = new Dictionary<Vector2Int, List<Rect>>();
        public void SetEdges(List<Rect> rects)
        {
            Edges = rects; edgesAt.Clear();
            foreach (var r in rects)
                for (int x = Mathf.FloorToInt(r.xMin - 0.5f); x <= Mathf.FloorToInt(r.xMax + 0.5f); x++) for (int z = Mathf.FloorToInt(r.yMin - 0.5f); z <= Mathf.FloorToInt(r.yMax + 0.5f); z++)
                    { var c = new Vector2Int(x, z); if (!edgesAt.TryGetValue(c, out var l)) edgesAt[c] = l = new List<Rect>(); l.Add(r); }
        }
        /// The way from one tile to the next is shut where one of these lies across it, however thin it is.
        public void ShutAcross(IEnumerable<Rect> rects, float room)
        {
            foreach (var r in rects)
            {
                float x0 = r.xMin - room, x1 = r.xMax + room, z0 = r.yMin - room, z1 = r.yMax + room;
                for (int x = Mathf.CeilToInt(x0 - 1.5f); x + 0.5f <= x1; x++) for (int z = Mathf.CeilToInt(z0 - 1.5f); z + 0.5f <= z1; z++)
                {
                    float cx = x + 0.5f, cz = z + 0.5f; var c = new Vector2Int(x, z);
                    if (cz >= z0 && cx + 1 >= x0) SetWall(c, new Vector2Int(x + 1, z), true);
                    if (cx >= x0 && cz + 1 >= z0) SetWall(c, new Vector2Int(x, z + 1), true);
                }
            }
        }

        /// Room for somebody this wide to stand here.
        public bool Stand(Vector3 p, float room = 0)
        {
            var c = ToCell(p); if (Edges == null) return Walkable(c); if (!IsFloor(c)) return false;
            if (edgesAt.TryGetValue(c, out var l)) foreach (var r in l) if (p.x > r.xMin - room && p.x < r.xMax + room && p.z > r.yMin - room && p.z < r.yMax + room) return false;
            return true;
        }

        public Vector2Int RandomCell() => new Vector2Int(Random.Range(MinX, MinX + Width), Random.Range(MinZ, MinZ + Depth));
        public bool Walkable(Vector2Int c) => IsFloor(c) && !IsBlocked(c);

        static long EdgeKey(Vector2Int a, Vector2Int b)
        {
            if (a.x > b.x || (a.x == b.x && a.y > b.y)) { var t = a; a = b; b = t; }
            long k = ((long)(a.x + 512) << 48) | ((long)(a.y + 512) << 32) | ((long)(b.x + 512) << 16) | (long)(b.y + 512);
            // Stirred, or every wall in a city lands in the same twenty drawers of the set and each look goes through thousands.
            return unchecked(k * (long)0x9E3779B97F4A7C15UL);
        }

        public void SetWall(Vector2Int a, Vector2Int b, bool on)
        {
            if (on) walls.Add(EdgeKey(a, b)); else walls.Remove(EdgeKey(a, b));
        }

        public bool HasWall(Vector2Int a, Vector2Int b) => walls.Contains(EdgeKey(a, b));

        public static Vector3 ToWorld(Vector2Int c) => new Vector3(c.x + 0.5f, 0, c.y + 0.5f);
        public static Vector2Int ToCell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));

        static readonly Vector2Int[] Steps =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        bool CanStep(Vector2Int from, Vector2Int step)
        {
            var to = from + step;
            if (!Walkable(to)) return false;
            if (step.x != 0 && step.y != 0)
            {
                // Diagonal moves may not cut corners through walls or furniture.
                var side1 = from + new Vector2Int(step.x, 0);
                var side2 = from + new Vector2Int(0, step.y);
                if (!Walkable(side1) || !Walkable(side2)) return false;
                if (HasWall(from, side1) || HasWall(from, side2) || HasWall(side1, to) || HasWall(side2, to)) return false;
                return true;
            }
            return !HasWall(from, to);
        }

        /// A* path from one tile to another, or to the nearest reachable tile if the goal is blocked. Near: where the goal is a
        /// pocket nobody can get into (a valve between its pipes), the way to the tile beside it instead of no way at all.
        public List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, bool near = false)
        {
            if (!Walkable(goal)) goal = NearestWalkable(goal, start);
            if (Width * Depth > 40000) return FindFar(start, goal, near);
            var open = new List<Vector2Int> { start };
            var came = new Dictionary<Vector2Int, Vector2Int>();
            var g = new Dictionary<Vector2Int, float> { [start] = 0 };
            var f = new Dictionary<Vector2Int, float> { [start] = Heuristic(start, goal) };
            var closed = new HashSet<Vector2Int>();
            int guard = 0;
            while (open.Count > 0 && guard++ < 20000)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++) if (f[open[i]] < f[open[best]]) best = i;
                var current = open[best];
                if (current == goal) return Rebuild(came, current);
                open.RemoveAt(best);
                closed.Add(current);
                foreach (var step in Steps)
                {
                    if (!CanStep(current, step)) continue;
                    var next = current + step;
                    if (closed.Contains(next)) continue;
                    float cost = g[current] + (step.x != 0 && step.y != 0 ? 1.414f : 1f);
                    if (g.TryGetValue(next, out var known) && cost >= known) continue;
                    came[next] = current;
                    g[next] = cost;
                    f[next] = cost + Heuristic(next, goal);
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            return new List<Vector2Int> { start };
        }

        // The same search for a whole city: every tile's numbers in plain arrays, and the best one kept on top of a heap.
        float[] farG; int[] farFrom, farSeen; int farTurn; readonly List<Vector2Int> pocket = new List<Vector2Int>(); readonly List<(float f, int c)> heap = new List<(float, int)>();
        readonly HashSet<Vector2Int> shut = new HashSet<Vector2Int>();
        /// Fewer tiles than this to walk to from here. They're in `pocket` afterwards.
        bool Pocket(Vector2Int c, int most)
        {
            pocket.Clear(); pocket.Add(c); for (int i = 0; i < pocket.Count && pocket.Count < most; i++) foreach (var step in Steps) if (CanStep(pocket[i], step) && !pocket.Contains(pocket[i] + step)) pocket.Add(pocket[i] + step);
            return pocket.Count < most;
        }
        List<Vector2Int> FindFar(Vector2Int start, Vector2Int goal, bool near)
        {
            int n = Width * Depth; if (farG == null) { farG = new float[n]; farFrom = new int[n]; farSeen = new int[n]; }
            int Of(Vector2Int c) => (c.y - MinZ) * Width + c.x - MinX; Vector2Int At(int i) => new Vector2Int(i % Width + MinX, i / Width + MinZ);
            if (!InBounds(start)) return new List<Vector2Int> { start };
            // A pocket around the goal: known after a few tiles, instead of after the whole city.
            if (Pocket(goal, 160) && !pocket.Contains(start))
            {
                if (!near) return new List<Vector2Int> { start }; shut.Clear(); shut.UnionWith(pocket);
                // The nearest tile that isn't in a pocket of its own (the other side of the same pipe).
                for (int tries = 0; ; tries++)
                {
                    int best = int.MaxValue; var to = goal; for (int x = -14; x <= 14; x++) for (int z = -14; z <= 14; z++) { var c = goal + new Vector2Int(x, z); int d = x * x + z * z; if (d < best && Walkable(c) && !shut.Contains(c)) { best = d; to = c; } }
                    if (best == int.MaxValue || tries > 24) return new List<Vector2Int> { start }; if (!Pocket(to, 160) || pocket.Contains(start)) { goal = to; break; } shut.UnionWith(pocket);
                }
            }
            // Somebody up against a wall, on a tile the map calls shut: out onto the nearest open one they can really step to, and on from there.
            var from = start; bool out_ = false;
            if (Edges != null && Pocket(start, 40) && !pocket.Contains(goal))
            {
                shut.Clear(); shut.UnionWith(pocket); var a = ToWorld(start); int best = int.MaxValue;
                for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++)
                {
                    var c = from + new Vector2Int(x, z); int d = x * x + z * z; if (d >= best || !Walkable(c) || shut.Contains(c)) continue;
                    var b = ToWorld(c) - a; int k = Mathf.CeilToInt(b.magnitude / 0.15f); bool free = true; for (int i = 1; i <= k && free; i++) { var q = a + b * (i / (float)k); var qc = ToCell(q); free = Stand(q) && (qc == from || !IsBlocked(qc)); } if (!free || Pocket(c, 40)) continue; best = d; start = c;
                }
                out_ = start != from; if (!out_) return new List<Vector2Int> { from };
            }
            farTurn += 2; heap.Clear(); int s = Of(start), g = InBounds(goal) ? Of(goal) : -1; farG[s] = 0; farFrom[s] = -1; farSeen[s] = farTurn; Push(Heuristic(start, goal), s);
            for (int guard = 0; heap.Count > 0 && guard < n; guard++)
            {
                int c = Pop(); if (farSeen[c] == farTurn + 1) continue; farSeen[c] = farTurn + 1; var at = At(c);
                if (c == g) { var path = new List<Vector2Int>(); for (int i = c; i >= 0; i = farFrom[i]) path.Add(At(i)); if (out_) path.Add(from); path.Reverse(); return path; }
                foreach (var step in Steps)
                {
                    if (!CanStep(at, step)) continue; var next = at + step; int i = Of(next); if (farSeen[i] == farTurn + 1) continue;
                    float cost = farG[c] + (step.x != 0 && step.y != 0 ? 1.414f : 1); if (farSeen[i] == farTurn && cost >= farG[i]) continue;
                    farSeen[i] = farTurn; farG[i] = cost; farFrom[i] = c; Push(cost + Heuristic(next, goal), i);
                }
            }
            return new List<Vector2Int> { from };
        }
        void Push(float f, int c) { heap.Add((f, c)); int i = heap.Count - 1; while (i > 0 && heap[(i - 1) / 2].f > heap[i].f) { int p = (i - 1) / 2; (heap[p], heap[i]) = (heap[i], heap[p]); i = p; } }
        int Pop()
        {
            int top = heap[0].c, last = heap.Count - 1; heap[0] = heap[last]; heap.RemoveAt(last);
            for (int i = 0; ;) { int a = i * 2 + 1; if (a >= last) break; if (a + 1 < last && heap[a + 1].f < heap[a].f) a++; if (heap[i].f <= heap[a].f) break; (heap[a], heap[i]) = (heap[i], heap[a]); i = a; }
            return top;
        }

        public Vector2Int NearestWalkable(Vector2Int target, Vector2Int towards)
        {
            Vector2Int best = towards;
            float bestScore = float.MaxValue;
            for (int r = 1; r < 6; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dy = -r; dy <= r; dy++)
                    {
                        var c = target + new Vector2Int(dx, dy);
                        if (!Walkable(c)) continue;
                        float score = (c - target).sqrMagnitude * 10 + (c - towards).sqrMagnitude * 0.01f;
                        if (score < bestScore) { bestScore = score; best = c; }
                    }
                }
                if (bestScore < float.MaxValue) break;
            }
            return best;
        }

        static float Heuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y);
            return Mathf.Max(dx, dy) + 0.414f * Mathf.Min(dx, dy);
        }

        static List<Vector2Int> Rebuild(Dictionary<Vector2Int, Vector2Int> came, Vector2Int current)
        {
            var path = new List<Vector2Int> { current };
            while (came.TryGetValue(current, out var previous)) { current = previous; path.Add(current); }
            path.Reverse();
            return path;
        }
    }
}
