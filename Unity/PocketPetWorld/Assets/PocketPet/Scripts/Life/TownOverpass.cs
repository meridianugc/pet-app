using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Elevated roads. The whole I-5 ring stands on piers about 7.5 m up and sweeps up to 14 m
    /// in the middle of three of its sides; Loop 1 jumps a few avenues; and the five-level stack
    /// (TownStack.cs) piles four freeways over a street. Each deck is a thick concrete slab on
    /// girders and hammerhead piers, with parapets and steel rails, a center barrier, lights and
    /// expansion joints. Cars (yours and traffic) drive up, over and under at every level.
    public partial class Town
    {
        public const float DeckH = 7f;         // Loop 1 overpasses
        public const float RampLen = 48f;      // longest ramp on Loop 1
        public const float FreewayH = 7.5f;    // the I-5 everywhere (and where the stack joins it)
        public const float SkyH = 14f;         // the I-5 sweeping up mid-side
        const float FillBelow = 3.6f;          // lower than this, the deck is a solid ramp (no headroom)

        /// A raised stretch of road: flat top from A to B along the road at height H, ramps of length
        /// L before A and LB after B (LB < 0 = same as L) down to heights HA / HB (0 = the ground).
        /// Hill = a solid grassy hump (for air), otherwise a bridge on piers.
        public class Span
        {
            public Road R; public float A, B, H = DeckH, L = RampLen, E = 0.2f; public bool Hill;
            public float LB = -1, HA, HB;
            public float Lo => A - L;
            public float Hi => B + (LB >= 0 ? LB : L);
            /// Height at distance s along the road, or -1 off this span.
            public float At(float s)
            {
                if (s < A) { float d = A - s; return d >= L ? -1 : HA + (H - HA) * Ease(1 - d / L, E); }
                if (s > B) { float lb = LB >= 0 ? LB : L, d = s - B; return d >= lb ? -1 : HB + (H - HB) * Ease(1 - d / lb, E); }
                return H;
            }
        }
        public readonly List<Span> Spans = new List<Span>();
        /// Crossings an elevated road flies over (no exit there: both roads go straight, or the street ends under it).
        public readonly HashSet<int> Overpass = new HashSet<int>();
        readonly List<Rect> pierRects = new List<Rect>();
        readonly List<Road> deckRoads = new List<Road>();

        /// Where two decks meet at the same height (the I-5 corners, the stack's on-ramps): the
        /// barrier and the rails on the side the other road comes in are left out there.
        class Join { public float A, B; public bool Neg, Pos; }
        readonly Dictionary<Road, List<Join>> joins = new Dictionary<Road, List<Join>>();

        static readonly Material DeckSide = Surf.Get("concrete", "#C9C4BA");
        static readonly Material DeckUnder = Surf.Get("concrete", "#9A958C");
        static readonly Material Fascia = Surf.Get("concrete", "#DDD8CE");
        static readonly Material Footing = Surf.Get("concrete", "#8A867E");
        static readonly Material Joint = Shapes.Mat(Shapes.Hex("#3A3D44"), 0.5f);

        static float Lat(Road r, Vector3 p) => r.Horizontal ? p.z - r.At : p.x - r.At;
        static bool InRoad(Road r, float s) => s >= r.From - r.Width / 2 - 0.01f && s <= r.To + r.Width / 2 + 0.01f;

        /// Picks every raised road. Called after the road graph is built and before roads are drawn.
        void PlanOverpasses()
        {
            // Loop 1 north jumps a few avenues.
            foreach (var r in Roads)
            {
                if (!r.Highway || !r.Horizontal || r.Wide || r.Sky || Mathf.Abs(r.At - LoopN) > 0.1f) continue;
                Span cur = null; float last = -999;
                foreach (var x in new[] { 410f, 470f, 590f })
                {
                    var n = Nodes.Find(o => o.H == r && Mathf.Abs(o.P.x - x) < 0.2f);
                    if (n == null || n.V.Highway) continue;
                    if (!(n.P.z > n.V.From + 0.1f && n.P.z < n.V.To - 0.1f)) continue;
                    Overpass.Add(n.Index);
                    float half = n.V.Width / 2 + 2.5f;
                    if (cur != null && x - last < 70) cur.B = x + half;
                    else { cur = new Span { R = r, A = x - half, B = x + half }; Spans.Add(cur); }
                    last = x;
                }
                foreach (var sp in Spans) if (sp.R == r) sp.L = RampRoom(r, sp.A, sp.B, RampLen);
            }
            PlanRing();
            PlanStack();
            PlanHills();
            PlanJoins();
        }

        /// The I-5 ring, all of it up on piers. Every street that meets it passes (or ends) under it;
        /// the west and east sides climb up from Loop 1 as the connectors.
        void PlanRing()
        {
            foreach (var r in Roads)
            {
                if (!r.Wide) continue;
                foreach (var n in Nodes)
                {
                    if ((r.Horizontal ? n.H : n.V) != r) continue;
                    if (!(r.Horizontal ? n.V : n.H).Highway) Overpass.Add(n.Index);
                }
                if (r.Horizontal) Spans.Add(new Span { R = r, A = r.From - 40, B = r.To + 40, H = FreewayH, L = 1 });
                else
                {
                    var j = Nodes.Find(n => n.V == r && Mathf.Abs(n.P.z - r.From) < 0.5f);
                    float foot = r.From + (j != null ? j.H.Width / 2 + 4 : 4), a = RingS - RingWidth / 2 - 3;
                    Spans.Add(new Span { R = r, A = a, B = r.To + 40, H = FreewayH, L = a - foot, E = 0.25f });
                }
                // The middle of each side sweeps up high (not the west side, where the stack's freeways join).
                if (!r.Horizontal && r.At < (RingW + RingE) / 2) continue;
                float mid = r.Horizontal ? (RingW + RingE) / 2 : (RingS + RingN) / 2, half = r.Horizontal ? 90 : 40;
                Spans.Add(new Span { R = r, A = mid - half, B = mid + half, H = SkyH, L = 100, E = 0.3f });
            }
        }

        /// How long a ramp can be before it would reach the next crossing on road r.
        float RampRoom(Road r, float a, float b, float max)
        {
            float l = max;
            foreach (var n in Nodes)
            {
                if ((r.Horizontal ? n.H : n.V) != r) continue;
                float at = r.Horizontal ? n.P.x : n.P.z;
                if (at >= a && at <= b) continue;
                float clear = (r.Horizontal ? n.V : n.H).Width / 2 + 4;
                l = Mathf.Min(l, at < a ? a - at - clear : at - b - clear);
            }
            return Mathf.Max(l, 12);
        }

        void PlanJoins()
        {
            foreach (var sp in Spans) if (!deckRoads.Contains(sp.R)) deckRoads.Add(sp.R);
            foreach (var n in Nodes)
            {
                if (DeckOn(n.H, n.P.x) < 0.5f || DeckOn(n.V, n.P.z) < 0.5f) continue;
                AddJoin(n.H, n.P.x, n.V);
                AddJoin(n.V, n.P.z, n.H);
            }
        }

        void AddJoin(Road r, float s, Road c)
        {
            if (!joins.TryGetValue(r, out var l)) joins[r] = l = new List<Join>();
            l.Add(new Join { A = s - c.Width / 2, B = s + c.Width / 2, Neg = c.From < r.At - 0.1f, Pos = c.To > r.At + 0.1f });
        }

        bool Cut(Road r, float s)
        {
            if (joins.TryGetValue(r, out var l)) foreach (var j in l) if (s > j.A && s < j.B) return true;
            return false;
        }

        /// A hill on road r centred at c (top flat for 'top' metres), height h, ramps len each side.
        /// Shrinks the ramps (or skips the hill) so its feet stay clear of every crossing.
        void Hill(Road r, float c, float h, float len, float top = 0, float ease = 0.12f)
        {
            if (r == null) return;
            float a = c - top / 2, b = c + top / 2;
            float lo = r.From + 2, hi = r.To - 2;
            foreach (var n in Nodes)
            {
                if ((r.Horizontal ? n.H : n.V) != r) continue;
                float at = r.Horizontal ? n.P.x : n.P.z;
                float clear = (r.Horizontal ? n.V : n.H).Width / 2 + 4;
                if (at <= c) lo = Mathf.Max(lo, at + clear); else hi = Mathf.Min(hi, at - clear);
            }
            foreach (var o in Spans)
                if (o.R == r) { if (o.B < c) lo = Mathf.Max(lo, o.Hi + 2); else if (o.A > c) hi = Mathf.Min(hi, o.Lo - 2); else return; }
            // Squeezed between crossings: shorten the ramps and slide the hill to the middle of the
            // gap rather than make it a wall (a road joining Loop 1 had left a 6 m hill with 17 m ramps).
            float room = hi - lo;
            if (room < top + 2 * 9) return;
            len = Mathf.Min(len, (room - top) / 2);
            if (a - len < lo || b + len > hi) { float mid = (lo + hi) / 2; a = mid - top / 2; b = mid + top / 2; }
            // Never steeper than a real road: about 1 in 4.5 on average.
            h = Mathf.Min(h, len * 0.22f);
            Spans.Add(new Span { R = r, A = a, B = b, H = h, L = len, E = ease, Hill = true });
        }

        public bool HasSpans(Road r) { foreach (var sp in Spans) if (sp.R == r) return true; return false; }

        /// A few jumps on the quiet stretches: crest one fast and the car flies.
        void PlanHills()
        {
            Road H(float at) => Roads.Find(o => o.Horizontal && o.Highway && !o.Sky && Mathf.Abs(o.At - at) < 0.1f);
            Road Vt(float at) => Roads.Find(o => !o.Horizontal && o.Highway && !o.Sky && Mathf.Abs(o.At - at) < 0.1f);
            var s = H(LoopS);
            Hill(s, -63, 7, 50, 40); Hill(s, 261, 6, 45, 20); Hill(s, 500, 2.4f, 18);
            Hill(H(LoopN), 66, 7, 50, 40);
            // (Loop 1 West's hill made way for I-10's ramps beside it.)
            var e = Vt(LoopE);
            Hill(e, 27, 2.6f, 22); Hill(e, -295, 2.6f, 22);
            Hill(Roads.Find(o => o.Name == "Route 9"), -305, 6, 45, 20);
        }

        public bool IsOverpass(Node n) => Overpass.Contains(n.Index);

        /// 0..1 up a ramp: eased at both ends, straight in the middle.
        static float Ease(float t, float e = 0.2f)
        {
            t = Mathf.Clamp01(t);
            float v = 1 / (1 - e);
            if (t < e) return v * t * t / (2 * e);
            if (t > 1 - e) return 1 - v * (1 - t) * (1 - t) / (2 * e);
            return v * (t - e / 2);
        }

        /// The road surface height of road r at distance s along it (0 where it's on the ground).
        public float DeckOn(Road r, float s)
        {
            float h = 0;
            foreach (var sp in Spans) if (sp.R == r) h = Mathf.Max(h, sp.At(s));
            return h;
        }

        /// The highest deck right above (x, z), whatever is there; 0 if not over a deck.
        /// Standing on a deck itself. A hillside under a highway doesn't count.
        public bool HighUp(Vector3 p) => p.y > 1.2f && DeckBelow(p.x, p.z, p.y + 0.6f) > Mathf.Max(1.2f, p.y - 1.5f);

        public float RawDeck(float x, float z, float pad = 0.05f) => DeckBelow(x, z, 9999, pad);

        /// The highest deck at (x, z) no higher than 'limit' (0 if none).
        public float DeckBelow(float x, float z, float limit, float pad = 0.05f)
        {
            float best = 0; var p = new Vector3(x, 0, z);
            foreach (var r in deckRoads)
            {
                float s = S(r, p);
                if (Mathf.Abs(Lat(r, p)) > r.Width / 2 + pad || !InRoad(r, s)) continue;
                float h = DeckOn(r, s);
                if (h > best && h <= limit) best = h;
            }
            return Mathf.Max(best, WayBelow(x, z, limit, pad));
        }

        /// The deck under a road marking at (x, z), counting only roads running the same way as it.
        public float DeckAlong(float x, float z, bool alongX)
        {
            float best = 0; var p = new Vector3(x, 0, z);
            foreach (var r in deckRoads)
            {
                if (r.Horizontal != alongX) continue;
                float s = S(r, p);
                if (Mathf.Abs(Lat(r, p)) > r.Width / 2 + 0.3f || !InRoad(r, s)) continue;
                best = Mathf.Max(best, DeckOn(r, s));
            }
            return best;
        }

        /// The lowest deck at (x, z) higher than y (9999 if none): the ceiling over you.
        public float DeckAbove(float x, float z, float y, float pad = 0.05f)
        {
            float best = 9999; var p = new Vector3(x, 0, z);
            foreach (var r in deckRoads)
            {
                float s = S(r, p);
                if (Mathf.Abs(Lat(r, p)) > r.Width / 2 + pad || !InRoad(r, s)) continue;
                float h = DeckOn(r, s);
                if (h > y && h < best) best = h;
            }
            foreach (var h in WaysAt(x, z, pad, hitsA)) if (h.H > y && h.H < best) best = h.H;
            return best;
        }

        /// Is this the steep grass bank of a road that goes over a hump (as HillLook draws it)?
        bool HillBank(Vector2 q)
        {
            var p = new Vector3(q.x, 0, q.y);
            foreach (var o in Spans)
            {
                if (!o.Hill) continue; float s = S(o.R, p); if (!InRoad(o.R, s) || s < o.Lo || s > o.Hi) continue;
                float h = DeckOn(o.R, s); if (h > 0.6f && Mathf.Abs(Lat(o.R, p)) < o.R.Width / 2 + h * 0.9f) return true;
            }
            return false;
        }

        /// The deck you'd be standing on at (x, z) coming from height fromY (or 0 if you're under it).
        public float DeckY(float x, float z, float fromY) => DeckBelow(x, z, fromY + 1.3f);

        /// Ground height for cars: dunes and decks.
        public static float GroundY(float x, float z, float fromY)
        {
            if (z < -5000) return Basement.GroundY(x, z, fromY, out float deep) ? deep : Abroad.Level(x, z, fromY);
            var garage = ParkingGarage.At(x, z);
            if (garage != null) return garage.GroundY(x, z, fromY);
            if (CargoTunnel.GroundY(x, z, fromY, out float below) || Basement.GroundY(x, z, fromY, out below)) return below;
            if (WestDive.Floor(x, z, fromY, out below)) return below;
            float g = x < Mtn.East ? (Mtn.TubeFloor(x, z, fromY, out float tube) ? tube : Mtn.H(x, z)) : Dunes.H(x, z);   // in a tunnel the hill above isn't the ground
            if (I != null && I.Spans.Count > 0) g = Mathf.Max(g, I.DeckY(x, z, fromY));
            return g;
        }

        /// Is p riding on a deck (not under it, not flying high over it)?
        bool OnDeck(Vector3 p)
        {
            foreach (var r in deckRoads)
            {
                float s = S(r, p);
                if (Mathf.Abs(Lat(r, p)) > r.Width / 2 + 0.05f || !InRoad(r, s)) continue;
                float h = DeckOn(r, s);
                if (h > 0.05f && p.y >= h - 0.6f && p.y <= h + 5f) return true;
            }
            return OnWayDeck(p);
        }

        /// Up on a deck (or down in the cargo tunnel), clear of everything on the ground (trees, signs and lamps below don't count).
        public bool UpOnDeck(Vector3 p) => p.y > 1.1f && Spans.Count > 0 && OnDeck(p) || CargoTunnel.In(p) || Basement.In(p);   // low on a ramp, the barriers and rails below were invisible walls

        static bool HasBarrier(Road r) => r.Highway || r.Width >= 12;

        /// For the car you drive: rails along the deck edges, the center barrier on top, the
        /// solid sides of the ramps and the piers underneath all stop you.
        public bool DeckWall(Vector3 from, Vector3 to)
        {
            if (CargoTunnel.Blocks(from, to) || Basement.Stops(from, to, true)) return true;
            if (to.y < 4 && OnRailBody(to.x, to.z, 0.7f) && !OnRailBody(from.x, from.z, 0.7f)) return true;
            if (Spans.Count == 0 || CargoTunnel.In(from) || Basement.In(from)) return false;
            if (OnDeck(from))
            {
                // Which decks would carry the car at 'to', at about the height it's at now?
                int count = 0; Road only = null;
                foreach (var r in deckRoads)
                {
                    float s = S(r, to);
                    if (!InRoad(r, s) || Mathf.Abs(Lat(r, to)) > r.Width / 2 - 0.5f) continue;
                    float h = DeckOn(r, s);
                    if (h < 0.05f || Mathf.Abs(h - from.y) > 1.6f) continue;
                    count++; only = r;
                }
                if (WayRail(from, to, count > 0)) return true;
                if (count == 0)
                {
                    // Off the end of a ramp onto the road is fine; over the side is the rail.
                    foreach (var r in deckRoads)
                    {
                        float s = S(r, from), lf = Lat(r, from);
                        if (!InRoad(r, s) || Mathf.Abs(lf) > r.Width / 2 + 0.05f) continue;
                        float h = DeckOn(r, s);
                        // At the foot of a deck, where another street crosses it at grade, there is no rail to hit.
                        if (h < 0.8f || Mathf.Abs(h - from.y) > 1.6f) continue;
                        float lt = Lat(r, to);
                        if (Mathf.Abs(lt) > r.Width / 2 - 0.5f && Mathf.Abs(lt) >= Mathf.Abs(lf) - 0.01f) return true;
                    }
                    return false;
                }
                return false;   // the center barrier is MedianKeep's job (TownMedian.cs)
            }
            foreach (var o in Spans)
            {
                var r = o.R;
                float s = S(r, to), lat = Lat(r, to);
                if (!InRoad(r, s) || s < o.Lo || s > o.Hi) continue;
                float hh = DeckOn(r, s);
                if (hh <= 0 || Mathf.Abs(lat) > r.Width / 2 + (o.Hill ? hh * 0.8f : 0.05f)) continue;
                // Coming along the road itself you just drive up it; only its sides are walls.
                if (Mathf.Abs(Lat(r, from)) <= r.Width / 2 - 0.3f) continue;
                if (o.Hill ? hh > from.y + 0.6f : hh > from.y + 0.6f && hh < from.y + FillBelow) return true;   // a hillside / the solid end of a ramp
            }
            if (WaySide(from, to)) return true;
            if (from.y < 2)
                foreach (var p in pierRects) if (p.Contains(new Vector2(to.x, to.z))) return true;
            return false;
        }

        /// For the road check: how high the road itself lies here, whatever crosses over it.
        public float OwnHeight(Road r, float x, float z) { float s = S(r, new Vector3(x, 0, z)); return GroundY(x, z, r.Sky || r.Mountain || InRoad(r, s) && DeckOn(r, s) > 0.05f ? 30 : 1); }

        /// For the road check: which of DeckWall's street-level tests stops a car going from 'from' to 'to'.
        public string DeckWallWhy(Vector3 from, Vector3 to)
        {
            if (CargoTunnel.Blocks(from, to)) return "cargo tunnel";
            if (OnDeck(from))
            {
                if (WayRail(from, to, false)) return "rail of a curved deck";
                return "rail of a deck (" + from.y.ToString("0.00") + " m up)";
            }
            foreach (var o in Spans)
            {
                var r = o.R;
                float s = S(r, to), lat = Lat(r, to);
                if (!InRoad(r, s) || s < o.Lo || s > o.Hi) continue;
                float hh = DeckOn(r, s);
                if (hh <= 0 || Mathf.Abs(lat) > r.Width / 2 + (o.Hill ? hh * 0.8f : 0.05f)) continue;
                if (Mathf.Abs(Lat(r, from)) <= r.Width / 2 - 0.3f) continue;
                if (o.Hill ? hh > from.y + 0.6f : hh > from.y + 0.6f && hh < from.y + FillBelow) return "side of " + r.Name + (o.Hill ? " hill" : " deck") + " at " + hh.ToString("0.0") + " m";
            }
            WaysAt(to.x, to.z, 0.3f, hitsB);
            WaysAt(from.x, from.z, -0.3f, hitsC);
            foreach (var h in hitsB)
            {
                if (h.H <= from.y + 0.6f || h.H >= from.y + FillBelow) continue;
                bool along = false;
                foreach (var f in hitsC) if (f.W == h.W && Mathf.Abs(f.H - from.y) < 1) along = true;
                if (!along) return "side of way " + h.W.Name + " at " + h.H.ToString("0.0") + " m";
            }
            if (from.y < 2)
                foreach (var p in pierRects) if (p.Contains(new Vector2(to.x, to.z))) return "pier x " + p.xMin.ToString("0.0") + ".." + p.xMax.ToString("0.0") + " z " + p.yMin.ToString("0.0") + ".." + p.yMax.ToString("0.0");
            return "?";
        }

        /// The parts of [s0, s1] along road r that are on the ground.
        List<(float a, float b)> FlatParts(Road r, float s0, float s1)
        {
            var parts = new List<(float, float)> { (s0, s1) };
            foreach (var sp in Spans)
            {
                if (sp.R != r) continue;
                float e0 = sp.Lo, e1 = sp.Hi;
                var next = new List<(float, float)>();
                foreach (var (a, b) in parts)
                {
                    if (b <= e0 || a >= e1) { next.Add((a, b)); continue; }
                    if (a < e0) next.Add((a, e0));
                    if (b > e1) next.Add((e1, b));
                }
                parts = next;
            }
            return parts;
        }

        bool Elevated(Road r, float s)
        {
            foreach (var sp in Spans) if (sp.R == r && s > sp.Lo && s < sp.Hi) return true;
            return false;
        }

        /// The stretches of road r that are bridges (hills not counted), merged and kept on the road.
        List<(float a, float b)> DeckRuns(Road r)
        {
            var runs = new List<(float a, float b)>();
            foreach (var sp in Spans) if (sp.R == r && !sp.Hill) runs.Add((Mathf.Max(sp.Lo, r.From - r.Width / 2), Mathf.Min(sp.Hi, r.To + r.Width / 2)));
            runs.Sort((x, y) => x.a.CompareTo(y.a));
            var merged = new List<(float a, float b)>();
            foreach (var (a, b) in runs)
            {
                if (b - a < 0.5f) continue;
                if (merged.Count > 0 && a <= merged[merged.Count - 1].b) merged[merged.Count - 1] = (merged[merged.Count - 1].a, Mathf.Max(merged[merged.Count - 1].b, b));
                else merged.Add((a, b));
            }
            return merged;
        }

        static List<(float a, float b)> Minus(float a, float b, List<(float a, float b)> cuts)
        {
            var parts = new List<(float a, float b)> { (a, b) };
            foreach (var (c0, c1) in cuts)
            {
                var next = new List<(float a, float b)>();
                foreach (var (p0, p1) in parts)
                {
                    if (p1 <= c0 || p0 >= c1) { next.Add((p0, p1)); continue; }
                    if (p0 < c0) next.Add((p0, c0));
                    if (p1 > c1) next.Add((c1, p1));
                }
                parts = next;
            }
            parts.RemoveAll(p => p.b - p.a < 0.3f);
            return parts;
        }

        // ---------- Building the decks ----------

        /// The ground under a raised highway: asphalt where it's on the ground, plain concrete under
        /// the I-5 and Loop 1 decks (the stack's freeways fly over grass).
        void DrawHighwayGround(Road r)
        {
            foreach (var (a, b) in FlatParts(r, r.From - r.Width / 2, r.To + r.Width / 2))
                Look.Ground(root, r.Horizontal ? new Rect(a, r.At - r.Width / 2, b - a, r.Width) : new Rect(r.At - r.Width / 2, a, r.Width, b - a), r.Horizontal ? 0.010f : 0.012f, Look.Asphalt(), r.Name);
            if (r.Sky) return;
            foreach (var (a, b) in DeckRuns(r))
                Look.Ground(root, r.Horizontal ? new Rect(a, r.At - r.Width / 2 - 1, b - a, r.Width + 2) : new Rect(r.At - r.Width / 2 - 1, a, r.Width + 2, b - a), 0.006f, Look.Concrete(0.4f), "Under the overpass");
        }

        void Overpasses()
        {
            foreach (var sp in Spans)
            {
                if (!sp.Hill) continue;
                var g = new GameObject("Hill " + sp.R.Name).transform;
                g.SetParent(root, false);
                HillLook(g, sp, s => DeckOn(sp.R, s));
            }
            foreach (var r in deckRoads)
                foreach (var (a, b) in DeckRuns(r)) Bridge(r, a, b);
        }

        /// How deep the girders hang: none on a low ramp, full depth once there's headroom.
        static float Girder(float h) => Mathf.Clamp(h - 4.5f, 0, 1.6f);

        void Bridge(Road r, float e0, float e1)
        {
            var g = new GameObject((r.Sky ? "Skyway " : "Overpass ") + r.Name).transform;
            g.SetParent(root, false);
            float w = r.Width / 2;
            System.Func<float, float> h = s => DeckOn(r, s);
            var js = joins.TryGetValue(r, out var jl) ? jl : new List<Join>();
            var all = js.ConvertAll(j => (j.A, j.B));
            // A horizontal road leaves the junction squares to the road it meets.
            var deck = r.Horizontal ? Minus(e0, e1, all) : new List<(float a, float b)> { (e0, e1) };
            var barrier = Minus(e0, e1, all);
            var rails = new[] { Minus(e0, e1, js.FindAll(j => j.Neg).ConvertAll(j => (j.A, j.B))), Minus(e0, e1, js.FindAll(j => j.Pos).ConvertAll(j => (j.A, j.B))) };
            var small = new Batch(); var steel = new Batch();

            float[] girders = r.Width > 20 ? new[] { -0.66f * w, -0.22f * w, 0.22f * w, 0.66f * w } : new[] { -0.55f * w, 0, 0.55f * w };
            foreach (var (a, b) in deck)
            {
                Extrude(g, r, a, b, -w, w, s => h(s) + 0.03f, s => h(s) + 0.03f, Look.Asphalt(), "Deck road", true);
                // A thick slab: solid down to the ground where the ramp is low.
                Extrude(g, r, a, b, -w - 0.3f, w + 0.3f, s => h(s) + 0.01f, s => h(s) < FillBelow ? -0.02f : h(s) - 0.55f, DeckSide, "Deck");
                foreach (var gl in girders)
                    Extrude(g, r, a, b, gl - 0.85f, gl + 0.85f, s => h(s) - 0.5f, s => h(s) - 0.5f - Girder(h(s)), DeckUnder, "Girder");
                // Expansion joints across the road.
                for (float s = a + 15; s < b - 4; s += 32)
                    if (h(s) > 1) small.Box(P(r, s, 0, h(s) + 0.04f), Size(r, 0.35f, w * 2 - 0.4f, 0.03f));
            }
            for (int k = 0; k < 2; k++)
            {
                int side = k == 0 ? -1 : 1;
                foreach (var (a, b) in rails[k])
                {
                    float i0 = side > 0 ? w - 0.45f : -w - 0.3f, i1 = side > 0 ? w + 0.3f : -w + 0.45f;
                    Extrude(g, r, a, b, i0, i1, s => h(s) + 0.95f, s => h(s), DeckSide, "Parapet");
                    // The deep edge beam that catches the light along the outside.
                    float f0 = side > 0 ? w + 0.3f : -w - 0.52f, f1 = side > 0 ? w + 0.52f : -w - 0.3f;
                    Extrude(g, r, a, b, f0, f1, s => h(s) + 0.22f, s => h(s) < FillBelow ? -0.02f : h(s) - 1.15f, Fascia, "Edge beam");
                    // A steel rail on posts on top of the parapet.
                    float rl = side * (w - 0.08f);
                    Extrude(g, r, a, b, rl - 0.07f, rl + 0.07f, s => h(s) + 1.45f, s => h(s) + 1.33f, Rail, "Top rail");
                    for (float s = a + 1.2f; s < b - 0.6f; s += 2.5f) steel.Box(P(r, s, rl, h(s) + 1.14f), V(0.1f, 0.4f, 0.1f));
                }
            }
            foreach (var (a, b) in barrier)
            {
                Extrude(g, r, a, b, -0.35f, 0.35f, s => h(s) + 0.85f, s => h(s), Jersey, "Center barrier");
                AddMedian(r, a, b, 0.35f, true);
                for (float s = a + 14; s < b - 8; s += 44) if (h(s) > 2) OverpassLight(g, r, s);
            }
            small.Build(g, Joint, "Expansion joints");
            steel.Build(g, Rail, "Rail posts");
            Piers(g, r, e0, e1, h);
            Map.Add((r.Horizontal ? new Rect(e0, r.At - w, e1 - e0, w * 2) : new Rect(r.At - w, e0, w * 2, e1 - e0), Shapes.Hex(r.Sky ? "#E7D9B8" : "#D9DEE8"), 2));
        }

        /// Hammerhead piers on footings every 18 m where there's headroom, plus a pair hugging
        /// both sides of each street that passes (or ends) underneath. None stand in a road below.
        void Piers(Transform g, Road r, float e0, float e1, System.Func<float, float> h)
        {
            float w = r.Width / 2;
            var crossings = Nodes.FindAll(n => (r.Horizontal ? n.H : n.V) == r && IsOverpass(n));
            var at = new List<float>();
            foreach (var n in crossings) { float c = (r.Horizontal ? n.V : n.H).Width / 2 + Sidewalk + 1.8f, s = S(r, n.P); at.Add(s - c); at.Add(s + c); }
            for (float s = e0 + 6; s < e1; s += 18f)
            {
                if (crossings.Exists(n => Mathf.Abs(s - S(r, n.P)) < (r.Horizontal ? n.V : n.H).Width / 2 + Sidewalk + 5f)) continue;
                if (at.Exists(o => Mathf.Abs(o - s) < 7)) continue;
                at.Add(s);
            }
            var cols = new Batch(); var caps = new Batch(); var feet = new Batch();
            float[] lats = r.Width > 20 ? new[] { -w * 0.5f, w * 0.5f } : new[] { 0f };
            foreach (var s in at)
            {
                if (s < e0 || s > e1) continue;
                if (r.Horizontal && Cut(r, s)) continue;          // the road it meets holds up the junction
                float hs = h(s);
                if (hs < FillBelow + 0.6f) continue;
                float top = hs - 0.5f - Girder(hs);
                bool any = false;
                foreach (var l in lats)
                {
                    var p = P(r, s, l, 0);
                    if (UnderRoad(p, r, hs)) continue;
                    float along = 1.5f, across = r.Width > 20 ? 2.4f : 2.0f;
                    cols.Box(p + V(0, top / 2, 0), Size(r, along, across, top));
                    feet.Box(p + V(0, 0.1f, 0), Size(r, along + 1.6f, across + 1.6f, 0.2f));
                    var fr = r.Horizontal ? new Rect(p.x - along / 2 - 0.3f, p.z - across / 2 - 0.3f, along + 0.6f, across + 0.6f) : new Rect(p.x - across / 2 - 0.3f, p.z - along / 2 - 0.3f, across + 0.6f, along + 0.6f);
                    pierRects.Add(fr);
                    any = true;
                }
                if (!any) continue;
                // The hammerhead: a wide cap under the girders, tapering into the column.
                caps.Box(P(r, s, 0, top - 0.55f), Size(r, 1.9f, w * 2 - 0.4f, 1.1f));
                caps.Box(P(r, s, 0, top - 1.4f), Size(r, 1.6f, r.Width > 20 ? w * 1.5f : w * 0.9f, 0.6f));
            }
            cols.Build(g, DeckSide, "Pier columns");
            caps.Build(g, DeckSide, "Pier caps");
            feet.Build(g, Footing, "Footings");
        }

        /// Is p inside another road that runs lower than height top (a street, or a lower deck)?
        bool UnderRoad(Vector3 p, Road r, float top)
        {
            var q = new Vector2(p.x, p.z);
            foreach (var o in Roads)
            {
                if (o == r) continue;
                var a = o.Area;
                if (!Rect.MinMaxRect(a.xMin - 1.2f, a.yMin - 1.2f, a.xMax + 1.2f, a.yMax + 1.2f).Contains(q)) continue;
                if (DeckOn(o, S(o, p)) < top - 1) return true;
            }
            return false;
        }

        static readonly Material Rail = Shapes.Mat(Shapes.Hex("#AEB4BE"), 0.7f);

        /// A grassy hump with the road over the top, a steel guardrail each side and the center barrier.
        void HillLook(Transform g, Span sp, System.Func<float, float> h)
        {
            var r = sp.R;
            float e0 = sp.Lo, e1 = sp.Hi, w = r.Width / 2;
            Extrude(g, r, e0, e1, -w, w, s => h(s) + 0.03f, s => h(s) + 0.03f, Look.Asphalt(), "Hill road", true);
            Extrude(g, r, e0, e1, -w - 0.05f, w + 0.05f, s => h(s) + 0.01f, s => -0.02f, Look.Lawn(0.35f), "Hill", false, s => h(s) * 0.9f);
            Extrude(g, r, e0, e1, w - 0.3f, w - 0.1f, s => h(s) + 0.8f, s => h(s) + 0.45f, Rail, "Guardrail");
            Extrude(g, r, e0, e1, -w + 0.1f, -w + 0.3f, s => h(s) + 0.8f, s => h(s) + 0.45f, Rail, "Guardrail");
            if (HasBarrier(r)) { Extrude(g, r, e0, e1, -0.3f, 0.3f, s => h(s) + 0.8f, s => h(s), Jersey, "Center barrier"); AddMedian(r, e0, e1, 0.3f, true); }
            var posts = new Batch();
            for (float s = e0 + 2; s < e1 - 1; s += 4)
                foreach (int side in new[] { -1, 1 })
                    posts.Box(P(r, s, side * (w - 0.2f), h(s) + 0.3f), V(0.14f, 0.6f, 0.14f));
            posts.Build(g, Pole, "Rail posts");
            var lines = new List<Rect>();
            foreach (int side in new[] { -1, 1 }) lines.Add(Strip(r, e0, e1, side * (w - 0.6f), 0.18f));
            Stripes(lines, 0.024f, White, "Hill lines");
        }

        void OverpassLight(Transform g, Road r, float s)
        {
            var at = P(r, s, 0, DeckOn(r, s) + 0.85f);
            Shapes.Cylinder(g, at + V(0, 4.2f, 0), V(0.2f, 4.2f, 0.2f), Pole, "Deck light");
            var arm = r.Horizontal ? V(0, 0, 1) : V(1, 0, 0);
            foreach (int side in new[] { -1, 1 })
            {
                Shapes.Box(g, at + V(0, 8.3f, 0) + arm * side * 1.5f, r.Horizontal ? V(0.16f, 0.16f, 3f) : V(3f, 0.16f, 0.16f), Pole, "Arm");
                var glow = Shapes.Box(g, at + V(0, 8.15f, 0) + arm * side * 2.9f, V(0.7f, 0.12f, 0.7f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Glow");
                LampGlows.Add(glow.GetComponent<Renderer>());
            }
        }

        /// Many plain boxes in one mesh, so the phone draws them in one go.
        class Batch
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<int> t = new List<int>();
            public void Box(Vector3 c, Vector3 size)
            {
                var e = size / 2;
                void F(Vector3 n, Vector3 u, Vector3 w)
                {
                    int i = v.Count;
                    var o = c + Vector3.Scale(n, e); var uu = Vector3.Scale(u, e); var ww = Vector3.Scale(w, e);
                    v.Add(o - uu - ww); v.Add(o - uu + ww); v.Add(o + uu + ww); v.Add(o + uu - ww);
                    t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
                }
                // Each face wound so it faces out (normal = w x u).
                F(Vector3.up, Vector3.right, Vector3.forward);
                F(Vector3.down, Vector3.forward, Vector3.right);
                F(Vector3.right, Vector3.forward, Vector3.up);
                F(Vector3.left, Vector3.up, Vector3.forward);
                F(Vector3.forward, Vector3.up, Vector3.right);
                F(Vector3.back, Vector3.right, Vector3.up);
            }
            public void Build(Transform parent, Material m, string name)
            {
                if (v.Count == 0) return;
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.UploadMeshData(!MeshDiet.Off);
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = m;
            }
        }

        /// A long box that follows the deck: lateral offsets l0..l1 from the road center, with its
        /// top and bottom heights changing along the road. Built as one mesh, sampled every 2 m.
        void Extrude(Transform parent, Road r, float s0, float s1, float l0, float l1, System.Func<float, float> top, System.Func<float, float> bottom, Material m, string name, bool topOnly = false, System.Func<float, float> spread = null)
        {
            System.Func<float, float> sp = spread ?? (s => 0f);
            var ss = new List<float>();
            for (float s = s0; s < s1; s += 2f) ss.Add(s);
            ss.Add(s1);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            // Winding so faces point outward for both road directions.
            bool flip = !r.Horizontal;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                if (flip) Quad(a, d, c, b, ua, ud, uc, ub); else Quad(a, b, c, d, ua, ub, uc, ud);
            }
            for (int i = 0; i + 1 < ss.Count; i++)
            {
                float a = ss[i], b = ss[i + 1];
                float ta = top(a), tb = top(b), ba = bottom(a), bb = bottom(b);
                Face(P(r, a, l0, ta), P(r, a, l1, ta), P(r, b, l1, tb), P(r, b, l0, tb), new Vector2(a, l0) / 2, new Vector2(a, l1) / 2, new Vector2(b, l1) / 2, new Vector2(b, l0) / 2);
                if (topOnly) continue;
                float pa = sp(a), pb = sp(b);
                Face(P(r, a, l1 + pa, ba), P(r, b, l1 + pb, bb), P(r, b, l1, tb), P(r, a, l1, ta), new Vector2(a, ba) / 2, new Vector2(b, bb) / 2, new Vector2(b, tb) / 2, new Vector2(a, ta) / 2);
                Face(P(r, a, l0 - pa, ba), P(r, a, l0, ta), P(r, b, l0, tb), P(r, b, l0 - pb, bb), new Vector2(a, ba) / 2, new Vector2(a, ta) / 2, new Vector2(b, tb) / 2, new Vector2(b, bb) / 2);
                if (ba > 0.05f || bb > 0.05f)
                    Face(P(r, a, l0 - pa, ba), P(r, b, l0 - pb, bb), P(r, b, l1 + pb, bb), P(r, a, l1 + pa, ba), new Vector2(a, l0) / 2, new Vector2(b, l0) / 2, new Vector2(b, l1) / 2, new Vector2(a, l1) / 2);
            }
            if (!topOnly)
            {
                foreach (var (s, sign) in new[] { (s0, -1), (s1, 1) })
                {
                    float t = top(s), bo = bottom(s), q = sp(s);
                    if (t - bo < 0.02f) continue;
                    var c0 = P(r, s, l0 - q, bo); var c1 = P(r, s, l1 + q, bo); var c2 = P(r, s, l1, t); var c3 = P(r, s, l0, t);
                    if ((sign > 0) == flip) Quad(c0, c1, c2, c3, new Vector2(l0, bo) / 2, new Vector2(l1, bo) / 2, new Vector2(l1, t) / 2, new Vector2(l0, t) / 2);
                    else Quad(c0, c3, c2, c1, new Vector2(l0, bo) / 2, new Vector2(l0, t) / 2, new Vector2(l1, t) / 2, new Vector2(l1, bo) / 2);
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents(); mesh.UploadMeshData(!MeshDiet.Off);   // only the graphics copy is kept
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
    }
}
