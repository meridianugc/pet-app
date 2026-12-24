using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The road route to your waypoint, like a phone's map app. Built on the real road graph:
    /// it starts from the exact spot on the road you're on (not the nearest corner), ends on the
    /// road beside the place, never "turns" where one road passes over another, and follows
    /// hills and overpass decks. While driving it trims itself as you go and only re-routes when
    /// you leave it or a clearly shorter way opens up, so the line never flickers or jumps.
    public partial class Life
    {
        LineRenderer routeLine;
        float routeClock, routeCheck;
        readonly List<Vector3> routeRaw = new List<Vector3>();   // corners, flat (y = 0)
        readonly List<Vector3> routePts = new List<Vector3>();   // dense, lifted onto the ground
        Vector3 routeFor;                                        // the waypoint the route was built for

        // ---------- Road graph (built once) ----------

        class RNode { public Vector3 P; public bool Over; public readonly List<(int to, int edge)> Adj = new List<(int, int)>(); }
        class REdge { public int A, B; public Town.Road Road; public float Len, Y; public bool OneWay; }
        List<RNode> rNodes;
        List<REdge> rEdges;

        void BuildRoadGraph()
        {
            rNodes = new List<RNode>();
            rEdges = new List<REdge>();
            var T = Town;
            var skyEnds = new HashSet<int>();
            foreach (var n in T.Nodes) rNodes.Add(new RNode { P = Flat(n.P), Over = T.Overpass.Contains(n.Index) });
            // Corners in the same spot are one corner (roads built in two pieces), or the way ends at the seam.
            // Not where a road flies over, and the first one stays, so the numbers still match the town's.
            int Same(int id, bool sky)
            {
                if (sky || rNodes[id].Over) return id;
                for (int i = 0; i < id; i++) if (!rNodes[i].Over && !skyEnds.Contains(i) && (rNodes[i].P - rNodes[id].P).sqrMagnitude < 2.25f) return i;
                return id;
            }
            foreach (var r in T.Roads)
            {
                // The corners on this road, in order, plus its two ends (dead ends and stubs count).
                var along = new List<(float s, int id)>();
                foreach (var n in T.Nodes) if (n.H == r || n.V == r) along.Add((r.Horizontal ? n.P.x : n.P.z, Same(n.Index, false)));
                foreach (var end in new[] { r.From, r.To })
                {
                    if (along.Exists(a => Mathf.Abs(a.s - end) < 1.5f)) continue;
                    var p = r.Horizontal ? new Vector3(end, 0, r.At) : new Vector3(r.At, 0, end);
                    rNodes.Add(new RNode { P = p });
                    if (r.Sky) skyEnds.Add(rNodes.Count - 1);
                    along.Add((end, Same(rNodes.Count - 1, r.Sky)));
                }
                along.Sort((a, b) => a.s.CompareTo(b.s));
                for (int i = 0; i + 1 < along.Count; i++)
                {
                    int a = along[i].id, b = along[i + 1].id;
                    if (a == b) continue;
                    var e = new REdge { A = a, B = b, Road = r, Len = (rNodes[a].P - rNodes[b].P).magnitude };
                    if (e.Len < 0.05f) continue;
                    rEdges.Add(e);
                    rNodes[a].Adj.Add((b, rEdges.Count - 1));
                    rNodes[b].Adj.Add((a, rEdges.Count - 1));
                }
            }
            AddWays();
        }

        /// The curved one-way roads (Town.Ways): a corner every 15 m or so, joined to whichever way
        /// they start from and end on, or to the street end next to them.
        void AddWays()
        {
            int streets = rNodes.Count;
            var ids = new List<List<(float s, int id)>>();
            void Link(int a, int b, PocketPet.Way w, float y)
            {
                if (a == b) return;
                var e = new REdge { A = a, B = b, Road = w.Gps, OneWay = true, Y = y, Len = (rNodes[a].P - rNodes[b].P).magnitude };
                rEdges.Add(e);
                rNodes[a].Adj.Add((b, rEdges.Count - 1));
            }
            foreach (var w in Town.Ways)
            {
                var l = new List<(float s, int id)>();
                int n = Mathf.Max(1, Mathf.CeilToInt(w.Len / 15));
                for (int i = 0; i <= n; i++)
                {
                    float s = w.Len * i / n;
                    rNodes.Add(new RNode { P = Flat(w.At(s)) });
                    l.Add((s, rNodes.Count - 1));
                    if (i > 0) Link(l[i - 1].id, l[i].id, w, w.At(s - w.Len / n / 2).y);
                }
                ids.Add(l);
            }
            var hits = new List<PocketPet.Town.WayHit>();
            foreach (var w in Town.Ways)
            {
                foreach (bool start in new[] { true, false })
                {
                    var p = w.At(start ? 0 : w.Len);
                    int mine = start ? ids[w.Id][0].id : ids[w.Id][ids[w.Id].Count - 1].id;
                    bool joined = false;
                    foreach (var h in Town.WaysAt(p.x, p.z, 0, hits))
                    {
                        if (h.W == w || Mathf.Abs(h.H - p.y) > 1) continue;
                        var l = ids[h.W.Id];
                        if (start) { for (int i = l.Count - 1; i >= 0; i--) if (l[i].s <= h.S + 0.5f) { Link(l[i].id, mine, w, p.y); joined = true; break; } }
                        else { for (int i = 0; i < l.Count; i++) if (l[i].s >= h.S - 0.5f) { Link(mine, l[i].id, w, p.y); joined = true; break; } }
                    }
                    if (joined || p.y > 1) continue;
                    int best = -1; float bd = 20;
                    for (int i = 0; i < streets; i++) { float d = (rNodes[i].P - Flat(p)).magnitude; if (d < bd) { bd = d; best = i; } }
                    if (best >= 0) { if (start) Link(best, mine, w, 0); else Link(mine, best, w, 0); }
                }
            }
        }


        static Vector3 OnSegment(Vector3 a, Vector3 b, Vector3 p, out float t)
        {
            var ab = b - a; ab.y = 0;
            var ap = p - a; ap.y = 0;
            t = ab.sqrMagnitude < 1e-4f ? 0 : Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude);
            return Flat(a + ab * t);
        }

        /// The closest spot on any road. Up high on a deck, highways win; for a place, local streets win.
        int SnapToRoad(Vector3 p, bool forPlace, out Vector3 spot)
        {
            int best = -1; float bd = float.MaxValue; spot = Flat(p);
            bool high = p.y > 1.6f;
            for (int i = 0; i < rEdges.Count; i++)
            {
                var e = rEdges[i];
                var q = OnSegment(rNodes[e.A].P, rNodes[e.B].P, p, out _);
                float d = (q - Flat(p)).magnitude;
                if (high && !e.Road.Highway) d += 12;
                if (forPlace && e.Road.Highway) d += 10;
                if (e.OneWay && !forPlace && Mathf.Abs(e.Y - p.y) > 2.5f) d += 14;    // the ramp over or under you
                if (d < bd) { bd = d; best = i; spot = q; }
            }
            return best;
        }

        // A tiny binary heap for Dijkstra.
        readonly List<(float k, int s)> heap = new List<(float, int)>();
        void HPush(float k, int s)
        {
            heap.Add((k, s)); int i = heap.Count - 1;
            while (i > 0) { int p = (i - 1) / 2; if (heap[p].k <= heap[i].k) break; (heap[p], heap[i]) = (heap[i], heap[p]); i = p; }
        }
        (float k, int s) HPop()
        {
            var top = heap[0]; var last = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
            if (heap.Count > 0)
            {
                heap[0] = last; int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < heap.Count && heap[l].k < heap[m].k) m = l;
                    if (r < heap.Count && heap[r].k < heap[m].k) m = r;
                    if (m == i) break;
                    (heap[m], heap[i]) = (heap[i], heap[m]); i = m;
                }
            }
            return top;
        }

        /// Road corners from one spot to another (flat). Falls back to a straight line.
        public List<Vector3> RoadRoute(Vector3 from, Vector3 to)
        {
            if (rNodes == null) BuildRoadGraph();
            var pts = new List<Vector3> { Flat(from) };
            int e0 = SnapToRoad(from, false, out var s0), e1 = SnapToRoad(to, true, out var s1);
            if (e0 < 0 || e1 < 0) { pts.Add(Flat(to)); return pts; }
            if ((s0 - Flat(from)).magnitude > 1.5f) pts.Add(s0);
            if (e0 == e1 && !(rEdges[e0].OneWay && Vector3.Dot(s1 - s0, rNodes[rEdges[e0].B].P - rNodes[rEdges[e0].A].P) < 0))
            {
                pts.Add(s1);
            }
            else
            {
                // States: "standing at node n, having arrived along edge e" -> id = e * 2 + (n == e.B ? 1 : 0).
                int S = rEdges.Count * 2;
                var dist = new float[S]; var prev = new int[S];
                for (int i = 0; i < S; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
                heap.Clear();
                var E0 = rEdges[e0];
                int sa = e0 * 2, sb = e0 * 2 + 1;
                if (!E0.OneWay) { dist[sa] = (rNodes[E0.A].P - s0).magnitude; HPush(dist[sa], sa); }
                dist[sb] = (rNodes[E0.B].P - s0).magnitude; HPush(dist[sb], sb);
                var E1 = rEdges[e1];
                float bestTotal = float.MaxValue; int bestState = -1;
                while (heap.Count > 0)
                {
                    var (k, st) = HPop();
                    if (k > dist[st]) continue;
                    if (k >= bestTotal) break;
                    var e = rEdges[st / 2]; int at = (st & 1) == 1 ? e.B : e.A;
                    // Reached the goal edge?
                    if ((at == E1.A || (at == E1.B && !E1.OneWay)) && !(rNodes[at].Over && E1.Road != e.Road))
                    {
                        float tot = k + (rNodes[at].P - s1).magnitude;
                        if (tot < bestTotal) { bestTotal = tot; bestState = st; }
                    }
                    var node = rNodes[at];
                    foreach (var (to2, ei) in node.Adj)
                    {
                        if (ei == st / 2) continue;                                   // no instant U-turn on the same edge
                        var ne = rEdges[ei];
                        if (node.Over && ne.Road != e.Road) continue;                 // can't turn where one road flies over another
                        int ns = ei * 2 + (to2 == ne.B ? 1 : 0);
                        float nd = k + ne.Len;
                        if (nd < dist[ns]) { dist[ns] = nd; prev[ns] = st; HPush(nd, ns); }
                    }
                }
                if (bestState >= 0)
                {
                    var chain = new List<Vector3>();
                    for (int st = bestState; st >= 0; st = prev[st])
                    {
                        var e = rEdges[st / 2];
                        chain.Add(rNodes[(st & 1) == 1 ? e.B : e.A].P);
                    }
                    chain.Reverse();
                    pts.AddRange(chain);
                    pts.Add(s1);
                }
            }
            if ((s1 - Flat(to)).magnitude > 1.5f) pts.Add(Flat(to));
            // Drop repeats.
            for (int i = pts.Count - 1; i > 0; i--) if ((pts[i] - pts[i - 1]).sqrMagnitude < 0.25f) pts.RemoveAt(i);
            return pts;
        }

        static float PathLength(List<Vector3> pts)
        {
            float l = 0;
            for (int i = 1; i < pts.Count; i++) l += (pts[i] - pts[i - 1]).magnitude;
            return l;
        }

        /// How far a place sits off the road: a car can only get this close.
        float OffRoad(Vector3 p)
        {
            if (rNodes == null) BuildRoadGraph();
            SnapToRoad(p, true, out var s);
            return (s - Flat(p)).magnitude;
        }

        // ---------- The blue line while driving ----------

        void RouteTick(bool show)
        {
            if (routeLine == null)
            {
                var go = new GameObject("Route line");
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(90, 0, 0);   // lie flat on the road
                routeLine = go.AddComponent<LineRenderer>();
                routeLine.alignment = LineAlignment.TransformZ;
                routeLine.sharedMaterial = Shapes.Glow(new Color(0.2f, 0.47f, 0.92f, 1f));
                routeLine.startWidth = routeLine.endWidth = 0.55f;
                routeLine.numCornerVertices = 4;
                routeLine.numCapVertices = 4;
                routeLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                routeLine.receiveShadows = false;
            }
            if (!show || waypoint == null) { if (routeLine.enabled) routeLine.enabled = false; routeRaw.Clear(); return; }
            routeLine.enabled = true;
            var me = MePos;
            bool fresh = routeRaw.Count < 2 || (routeFor - waypoint.Value).sqrMagnitude > 0.01f;
            routeClock -= Time.unscaledDeltaTime;
            routeCheck -= Time.unscaledDeltaTime;
            if (!fresh && routeClock > 0) { if (routePts.Count > 0) { routePts[0] = Lift(me, me.y); routeLine.SetPosition(0, routePts[0]); } return; }
            routeClock = 0.2f;

            if (fresh)
            {
                SetRoute(RoadRoute(me, waypoint.Value));
            }
            else
            {
                // Where are we on the line? Look ahead a few corners only.
                int seg = -1; float off = float.MaxValue; Vector3 onLine = me;
                for (int i = 0; i + 1 < routeRaw.Count && i < 4; i++)
                {
                    var q = OnSegment(routeRaw[i], routeRaw[i + 1], me, out _);
                    float d = (q - Flat(me)).magnitude;
                    if (d < off) { off = d; seg = i; onLine = q; }
                }
                if (off > 14f)
                    SetRoute(RoadRoute(me, waypoint.Value));                 // left the route: re-route
                else
                {
                    // Trim what's behind us.
                    if (seg > 0) routeRaw.RemoveRange(0, seg);
                    routeRaw[0] = onLine;
                    if (routeCheck <= 0)
                    {
                        // Every few seconds, take a clearly shorter way if one opened up (a U-turn, a missed exit).
                        routeCheck = 2.5f;
                        var alt = RoadRoute(me, waypoint.Value);
                        float now = PathLength(routeRaw), better = PathLength(alt);
                        if (better < now - Mathf.Max(25, now * 0.12f)) { SetRoute(alt); return; }
                    }
                    BakeLine(me);
                }
            }
        }

        void SetRoute(List<Vector3> pts)
        {
            routeRaw.Clear(); routeRaw.AddRange(pts);
            routeFor = waypoint ?? Vector3.zero;
            routeCheck = 2.5f;
            BakeLine(MePos);
        }

        /// Dense points that ride over hills and up onto decks, starting at your height.
        void BakeLine(Vector3 me)
        {
            routePts.Clear();
            routePts.Add(Lift(me, me.y));
            float y = me.y;
            var start = Flat(me);
            Vector3 last = start;
            var lane = InLane(start, routeRaw);
            for (int i = 0; i < lane.Count; i++)
            {
                var b = lane[i];
                float len = (b - last).magnitude;
                int steps = Mathf.Max(1, Mathf.CeilToInt(len / 3f));
                for (int k = 1; k <= steps; k++)
                {
                    var p = Vector3.Lerp(last, b, k / (float)steps);
                    y = Town.GroundY(p.x, p.z, y);
                    routePts.Add(Lift(p, y));
                }
                last = b;
            }
            routeLine.positionCount = routePts.Count;
            routeLine.SetPositions(routePts.ToArray());
        }

        /// The route's corners run down the middle of each road (that is where the graph is). The
        /// line you follow belongs in your lane: the right-hand side for the way you're going, out
        /// in the travel lanes on a highway rather than on top of the center barrier.
        List<Vector3> InLane(Vector3 start, List<Vector3> raw)
        {
            var pts = new List<Vector3> { start };
            foreach (var q in raw) if ((q - pts[pts.Count - 1]).sqrMagnitude > 0.25f) pts.Add(q);
            if (pts.Count < 2) return pts;
            int n = pts.Count;
            var dir = new Vector3[n - 1]; var off = new float[n - 1];
            for (int i = 0; i + 1 < n; i++)
            {
                var d = pts[i + 1] - pts[i]; d.y = 0;
                dir[i] = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
                off[i] = d.magnitude > 2 ? LaneOffset(pts[i], pts[i + 1]) : 0;
            }
            // From where you are across to the middle of the road isn't a leg to drive in a lane.
            if (n > 2 && Mathf.Abs(Vector3.Dot(dir[0], dir[1])) < 0.2f && (pts[1] - pts[0]).magnitude < 14) off[0] = 0;
            // The last hop off the road to the place itself, likewise.
            if (n > 2 && Mathf.Abs(Vector3.Dot(dir[n - 2], dir[n - 3])) < 0.2f && (pts[n - 1] - pts[n - 2]).magnitude < 14) off[n - 2] = 0;
            var outp = new List<Vector3>();
            for (int i = 1; i < n; i++)
            {
                var p = pts[i];
                int a = i - 1, b = i;   // segments in and out of this corner
                if (b >= n - 1) { outp.Add(p + Right(dir[a]) * off[a]); break; }
                float dot = Vector3.Dot(dir[a], dir[b]);
                if (off[a] == 0 && off[b] == 0) outp.Add(p);
                else if (Mathf.Abs(dot) < 0.2f) outp.Add(p + Right(dir[a]) * off[a] + Right(dir[b]) * off[b]);
                else if (dot > 0.99f && Mathf.Abs(off[a] - off[b]) < 0.05f) outp.Add(p + Right(dir[a]) * off[a]);
                else { outp.Add(p + Right(dir[a]) * off[a]); outp.Add(p + Right(dir[b]) * off[b]); }
            }
            // A first leg that only crosses over to the lane would run backwards: start in the lane instead.
            if (outp.Count > 1 && off.Length > 1 && off[0] == 0 && Vector3.Dot(outp[0] - start, outp[1] - outp[0]) < 0) outp.RemoveAt(0);
            return outp;
        }

        static Vector3 Right(Vector3 d) => new Vector3(d.z, 0, -d.x);

        /// How far right of a road's middle its lane runs, for a straight leg from a to b (0 = not along a road).
        float LaneOffset(Vector3 a, Vector3 b)
        {
            bool horiz = Mathf.Abs(b.z - a.z) < 0.3f, vert = Mathf.Abs(b.x - a.x) < 0.3f;
            if (horiz == vert) return 0;
            var mid = (a + b) / 2;
            foreach (var r in Town.Roads)
            {
                if (r.Horizontal != horiz) continue;
                float s = horiz ? mid.x : mid.z, lat = horiz ? mid.z - r.At : mid.x - r.At;
                if (Mathf.Abs(lat) > 1 || s < r.From - 1 || s > r.To + 1) continue;
                if (r.Wide) return r.Width * 0.3f;
                if (r.Highway) return r.Width * 0.3f;
                return PocketPet.Town.Lane;
            }
            return 0;
        }

        static Vector3 Lift(Vector3 p, float ground) { p.y = ground + 0.08f; return p; }
    }
}
