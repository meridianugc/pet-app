using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A ship or boat you can walk about on: up the gangway, round the decks, down the stairs, through every room.
    /// This is only its shape (floors, stairs, what stops you), so feet, taps and the camera agree. The looks are put up
    /// by the same calls that fill this in (Town.ShipYard in TownYard.cs), so what you see is what you can stand on.
    ///
    /// Its own meters: x to starboard, z to the bow, y up from the waterline. Like in a garage, your transform stays at
    /// y 0 and your body is lifted to ParkingGarage.FootY.
    public class Vessel
    {
        public static readonly List<Vessel> All = new List<Vessel>();
        /// The one you're aboard, on foot. Null ashore.
        public static Vessel Here;
        /// You're on a chair or in a bunk aboard: your transform itself is up at the seat then.
        public static bool Seated;
        /// What you can use aboard. From the quay none of it can be reached.
        public static readonly HashSet<Thing> Things = new HashSet<Thing>();

        /// The most you step up, and the most you step down, in one go.
        const float Up = 0.56f, Down = 0.8f;

        public class Floor
        {
            public Rect R; public float Y0, Y1; public int Along;      // 0 level, 1 rises along z, 2 rises along x: Y0 at the low corner, Y1 at the high one
            public Func<float, float> Half;                            // how far from the middle the deck reaches at z (null: all of R)
            public float Y(float x, float z) => Along == 0 ? Y0 : Along == 1 ? Mathf.Lerp(Y0, Y1, (z - R.yMin) / R.height) : Mathf.Lerp(Y0, Y1, (x - R.xMin) / R.width);
            public bool Has(float x, float z) => x >= R.xMin && x <= R.xMax && z >= R.yMin && z <= R.yMax && (Half == null || Mathf.Abs(x) <= Half(z));
        }
        public struct Block { public Rect R; public float Y0, Y1; }

        public string Id, Name;
        /// Its middle at the waterline.
        public Vector3 Origin;
        public float Yaw { get; private set; }
        /// How high the quay is that it lies at.
        public float Shore, Quay;      // Quay: how far off the quay begins, if that is known
        /// Cast off: nobody walks on until she's back.
        public bool Out;
        /// You're down in the garage under it.
        bool Below => House && ParkingGarage.FootY < Shore - 0.2f;
        /// A house you built, not a ship: its windows show the street as sharply as ever.
        public bool House;
        public readonly List<Floor> Floors = new List<Floor>();
        /// Walls and what's bolted down; and the furniture, which is only there while the rooms are.
        public readonly List<Block> Blocks = new List<Block>(), Deckside = new List<Block>(), Loose = new List<Block>();
        /// Where you step on and off: the foot of the gangway, with a little of the quay.
        public readonly List<Rect> Gates = new List<Rect>();
        /// The part under the waterline that the sea mustn't show in (none when it has no width).
        public Rect Dry;

        Rect bounds; float cos = 1, sin, reach;

        public Vessel(string id, string name, Vector3 at, float yaw, float shore = 0) { Id = id; Name = name; Shore = shore; Move(at, yaw); }
        public void Move(Vector3 at, float yaw) { Origin = at; Yaw = yaw; cos = Mathf.Cos(yaw * Mathf.Deg2Rad); sin = Mathf.Sin(yaw * Mathf.Deg2Rad); }

        /// Once every floor is in.
        public Vessel Ready()
        {
            NoLedges();
            bounds = Floors.Count > 0 ? Floors[0].R : default;
            foreach (var f in Floors) bounds = Join(bounds, f.R); foreach (var g in Gates) bounds = Join(bounds, g);
            reach = new Vector2(Mathf.Max(-bounds.xMin, bounds.xMax), Mathf.Max(-bounds.yMin, bounds.yMax)).magnitude + 1;
            if (!All.Contains(this)) All.Add(this);
            return this;
        }
        /// The strip of deck between an open stair and its railing is no place to stand: hugging the edge on the way up you'd
        /// hop onto it, behind the rail with nowhere to go. The deck starts at the rail there.
        void NoLedges()
        {
            foreach (var s in Floors)
            {
                if (s.Along == 0) continue; int x = s.Along == 1 ? 0 : 1, u = 1 - x;      // across it, and along it
                foreach (var f in Floors)
                {
                    if (f.Along != 0 || f.Y0 < Mathf.Min(s.Y0, s.Y1) - 0.05f || f.Y0 > Mathf.Max(s.Y0, s.Y1) + 0.05f || f.R.min[u] < s.R.min[u] - 0.35f || f.R.max[u] > s.R.max[u] + 0.35f) continue;
                    foreach (var b in Blocks)
                    {
                        if (Mathf.Abs(b.Y0 - f.Y0) > 0.1f || b.Y1 < f.Y0 + 0.7f || b.R.min[u] > f.R.min[u] + 0.3f || b.R.max[u] < f.R.max[u] - 0.3f) continue;
                        Vector2 lo = f.R.min, hi = f.R.max; float low = b.R.min[x] - s.R.max[x], high = s.R.min[x] - b.R.max[x];
                        if (Mathf.Abs(lo[x] - s.R.max[x]) < 0.03f && low > 0 && low < 0.15f) lo[x] = b.R.center[x]; else if (Mathf.Abs(hi[x] - s.R.min[x]) < 0.03f && high > 0 && high < 0.15f) hi[x] = b.R.center[x]; else continue;
                        if (hi[x] > lo[x]) f.R = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
                    }
                }
            }
        }
        static Rect Join(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        // ---------- Where things are ----------

        public Vector3 World(float x, float y, float z) => new Vector3(Origin.x + x * cos + z * sin, Origin.y + y, Origin.z - x * sin + z * cos);
        public Vector2 Local(float x, float z) { float dx = x - Origin.x, dz = z - Origin.z; return new Vector2(dx * cos - dz * sin, dx * sin + dz * cos); }
        public Vector2 Local(Vector3 p) => Local(p.x, p.z);
        bool Away(float x, float z) => Mathf.Abs(x - Origin.x) > reach || Mathf.Abs(z - Origin.z) > reach;
        public float Far(Vector3 p) { if (Away(p.x, p.z) && Mathf.Max(Mathf.Abs(p.x - Origin.x), Mathf.Abs(p.z - Origin.z)) > reach + 200) return 999; var q = Local(p); return new Vector2(PocketPet.Num.Max(bounds.xMin - q.x, 0, q.x - bounds.xMax), PocketPet.Num.Max(bounds.yMin - q.y, 0, q.y - bounds.yMax)).magnitude; }
        public Rect Bounds => bounds;

        /// The deck you'd stand on at q (its own meters) coming from height `from`: the highest one that isn't over your knee.
        public bool Deck(Vector2 q, float from, out float y)
        {
            y = float.MinValue;
            foreach (var f in Floors) { if (!f.Has(q.x, q.y)) continue; float h = f.Y(q.x, q.y); if (h <= from + Up && h > y) y = h; }
            return y > float.MinValue;
        }

        bool Gate(Vector2 q, float pad = 0) { foreach (var g in Gates) if (q.x > g.xMin - pad && q.x < g.xMax + pad && q.y > g.yMin - pad && q.y < g.yMax + pad) return true; return false; }

        const float Body = 0.13f;
        /// Does a step from f to t go into the thing itself? Too close to a rail you may step away from it, never over it.
        static bool Through(Rect r, Vector2 f, Vector2 t)
        {
            if (f.x > r.xMin && f.x < r.xMax && f.y > r.yMin && f.y < r.yMax) return false;
            float u0 = 0, u1 = 1; Vector2 d = t - f;
            for (int i = 0; i < 2; i++)
            {
                float lo = r.min[i], hi = r.max[i]; if (Mathf.Abs(d[i]) < 1e-6f) { if (f[i] <= lo || f[i] >= hi) return false; continue; }
                float a = (lo - f[i]) / d[i], b = (hi - f[i]) / d[i]; if (a > b) (a, b) = (b, a); u0 = Mathf.Max(u0, a); u1 = Mathf.Min(u1, b); if (u0 >= u1) return false;
            }
            return true;
        }
        static bool Hits(List<Block> list, Vector2 f, Vector2 t, float feet)
        {
            foreach (var b in list)
            {
                if (b.Y1 < feet + 0.4f || b.Y0 > feet + 1.6f) continue;
                if (t.x > b.R.xMin - Body && t.x < b.R.xMax + Body && t.y > b.R.yMin - Body && t.y < b.R.yMax + Body
                    && (Through(b.R, f, t) || !(f.x > b.R.xMin - Body && f.x < b.R.xMax + Body && f.y > b.R.yMin - Body && f.y < b.R.yMax + Body))) return true;
            }
            return false;
        }

        // ---------- Walking ----------

        public enum Step { Ashore, Fine, No }

        /// One step from here to there. Ashore: not about a ship, the ground's own rules count.
        public static Step Walk(Vector3 from, Vector3 to)
        {
            if (Here != null) return Here.Aboard(Here.Local(from), Here.Local(to), ParkingGarage.FootY - Here.Origin.y);
            foreach (var v in All)
            {
                if (v.Out || v.Away(to.x, to.z) || v.Below) continue;
                var t = v.Local(to); if (!v.Gate(t)) continue;
                if (v.Deck(t, v.Shore - v.Origin.y, out float y) && y > v.Shore - v.Origin.y - Down && !Hits(v.Blocks, v.Local(from), t, y)) return Step.Fine;
            }
            return Step.Ashore;
        }

        Step Aboard(Vector2 f, Vector2 t, float feet)
        {
            if (Hits(Blocks, f, t, feet) || Hits(Loose, f, t, feet) || Hits(Deckside, f, t, feet)) return Step.No;
            if (Deck(t, feet, out float y) && y > feet - Down)
            {
                // A long stride up or down (planning a way) may not skip the gap beside a stair that short steps would fall in.
                float d = (t - f).magnitude; if (Mathf.Abs(y - feet) > 0.3f && d > 0.06f) for (float u = 0.05f; u < d; u += 0.05f) if (!Deck(Vector2.Lerp(f, t, u / d), feet, out float m) || m <= feet - Down) return Step.No;
                return Step.Fine;
            }
            return Gate(f, 0.3f) && Mathf.Abs(feet + Origin.y - Shore) < 0.6f + (Shore - Origin.y < 1.4f ? 0.4f : 0) ? Step.Ashore : Step.No;
        }

        /// Called every frame with where you are: finds the deck under you. False ashore.
        public static bool Feel(Vector3 p, out float feet)
        {
            feet = 0;
            if (Here != null)
            {
                if (!Here.Out && Here.Deck(Here.Local(p), ParkingGarage.FootY - Here.Origin.y, out float y)) { feet = y + Here.Origin.y; return true; }
                Here = null; return false;
            }
            foreach (var v in All)
            {
                if (v.Out || v.Away(p.x, p.z) || v.Below) continue;
                var q = v.Local(p); float from = v.Shore - v.Origin.y;
                if (!v.Gate(q) || !v.Deck(q, from, out float y) || y < from - Down) continue;
                Here = v; feet = y + v.Origin.y; return true;
            }
            return false;
        }

        /// Put you aboard at a spot in her own meters (a tour, a boat coming alongside, waking up in a bunk).
        public Vector3 Board(Vector2 q, float feet)
        {
            Here = this; Deck(q, feet, out float y); ParkingGarage.FootY = y + Origin.y; var p = World(q.x, 0, q.y); p.y = 0; return p;
        }

        /// The deck near your own height for whoever is with you (Mochi, a friend). False when p isn't over it.
        public static bool With(Vector3 p, out float y)
        {
            y = 0; if (Here == null || Here.Away(p.x, p.z)) return false;
            if (!Here.Deck(Here.Local(p), ParkingGarage.FootY - Here.Origin.y, out y)) return false;
            y += Here.Origin.y; return true;
        }

        /// Is there a deck over this point (no rain, no birds)?
        public static bool Under(Vector3 p)
        {
            var v = Here; if (v == null) return false; var q = v.Local(p); float h = p.y - v.Origin.y;
            foreach (var f in v.Floors) if (f.Along == 0 && f.Y0 > h + 0.05f && f.Y0 < h + 3 && f.Has(q.x, q.y)) return true;
            foreach (var r in v.Roofs) if (r.Y0 > h && r.Y0 < h + 3 && r.R.Contains(q)) return true;
            return false;
        }
        /// Ceilings nobody walks on.
        public readonly List<Block> Roofs = new List<Block>();

        /// Can this be used from where you stand? Only on your own deck.
        public static bool Reaches(Thing t)
        {
            if (Here == null) return !Things.Contains(t);
            return Mathf.Abs(t.transform.position.y - ParkingGarage.FootY - 0.8f) < 1.5f;
        }

        // ---------- Walking to where you tap ----------

        bool Free(Vector2 a, Vector2 b, ref float feet)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.2f)); var at = a; float y = feet;
            for (int i = 1; i <= n; i++) { var next = Vector2.Lerp(a, b, i / (float)n); if (Aboard(at, next, y) != Step.Fine) return false; Deck(next, y, out y); at = next; }
            feet = y; return true;
        }

        /// A way from a to b up and down her stairs. Null when neither end is aboard; empty when you can't get there.
        public static List<Vector3> Route(Vector3 a, Vector3 b)
        {
            var v = Here; bool on = v != null;
            if (!on) foreach (var o in All) { if (o.Out || o.Away(b.x, b.z)) continue; var q = o.Local(b); foreach (var f in o.Floors) if (f.Has(q.x, q.y)) { v = o; break; } if (v != null) break; }
            if (v == null) return null;
            var way = new List<Vector3>(); a.y = b.y = 0; Vector3 W(Vector2 q) { var p = v.World(q.x, 0, q.y); p.y = 0; return p; }
            Vector2 start = v.Local(a), goal = v.Local(b); float feet = on ? ParkingGarage.FootY - v.Origin.y : v.Shore - v.Origin.y;
            // From the quay: to the nearest gangway first.
            if (!on)
            {
                float best = float.MaxValue; Vector2 foot = default; bool any = false;
                foreach (var g in v.Gates) { var c = g.center; if (!v.Deck(c, feet, out _)) continue; float d = (c - start).magnitude; if (d < best) { best = d; foot = c; any = true; } }
                if (!any) return way; way.Add(W(foot)); start = foot; v.Deck(foot, feet, out feet);
            }
            bool leave = on; foreach (var f in v.Floors) if (f.Has(goal.x, goal.y)) { leave = false; break; }
            if (leave) { float best = float.MaxValue; Vector2 to = goal; foreach (var g in v.Gates) { float d = (g.center - goal).magnitude; if (d < best) { best = d; to = g.center; } } goal = to; }
            float y = feet; if (v.Free(start, goal, ref y)) { way.Add(W(goal)); if (leave) way.Add(b); return way; }
            const float C = 0.4f; int nx = Mathf.CeilToInt(v.bounds.width / C) + 1; Vector2 At(int x, int z) => new Vector2(v.bounds.xMin + x * C, v.bounds.yMin + z * C);
            int Key(int x, int z, float h) => (z * nx + x) * 64 + Mathf.Clamp(Mathf.RoundToInt((h + 6) * 1.6f), 0, 63);
            var came = new Dictionary<int, int>(); var high = new Dictionary<int, float>(); var open = new Queue<int>(); int sx = Mathf.RoundToInt((start.x - v.bounds.xMin) / C), sz = Mathf.RoundToInt((start.y - v.bounds.yMin) / C);
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) { float h = feet; if (sx + dx < 0 || sx + dx >= nx || sz + dz < 0 || !v.Free(start, At(sx + dx, sz + dz), ref h)) continue; int k = Key(sx + dx, sz + dz, h); if (came.ContainsKey(k)) continue; came[k] = k; high[k] = h; open.Enqueue(k); }
            int found = -1, tries = 0;
            while (open.Count > 0 && tries++ < 30000)
            {
                int c = open.Dequeue(), x = c / 64 % nx, z = c / 64 / nx; var q = At(x, z); float h = high[c];
                if ((q - goal).sqrMagnitude < 0.7f) { float e = h; if (v.Free(q, goal, ref e)) { found = c; break; } }
                for (int s = 0; s < 4; s++)
                {
                    int tx = x + (s == 0 ? 1 : s == 1 ? -1 : 0), tz = z + (s == 2 ? 1 : s == 3 ? -1 : 0); if (tx < 0 || tx >= nx || tz < 0) continue;
                    float e = h; if (!v.Free(q, At(tx, tz), ref e)) continue; int k = Key(tx, tz, e); if (came.ContainsKey(k)) continue; came[k] = c; high[k] = e; open.Enqueue(k);
                }
            }
            if (found < 0) return way;
            var pts = new List<(Vector2 q, float h)>(); for (int c = found; ; c = came[c]) { pts.Insert(0, (At(c / 64 % nx, c / 64 / nx), high[c])); if (came[c] == c) break; }
            pts.Add((goal, 0)); var from = start; float at = feet;
            for (int i = 0; i < pts.Count;) { int j = i; float h = at, last = at; for (int t = i; t < pts.Count && t < i + 30; t++) { h = at; if (v.Free(from, pts[t].q, ref h)) { j = t; last = h; } } way.Add(W(pts[j].q)); from = pts[j].q; at = last; i = j + 1; }
            if (leave) way.Add(b);
            return way;
        }

        // ---------- The camera ----------

        /// In front of her walls, over the deck and under the one above.
        public Vector3 CameraFit(Vector3 look, Vector3 cam)
        {
            // In its elevator: between the walls of the cab.
            if (HomeLift.Aboard != null) { var r = HomeLift.Aboard.Area; return new Vector3(Mathf.Clamp(cam.x, r.xMin + 0.2f, r.xMax - 0.2f), Mathf.Clamp(cam.y, look.y - 0.9f, look.y + 0.75f), Mathf.Clamp(cam.z, r.yMin + 0.2f, r.yMax - 0.2f)); }
            float len = (cam - look).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.12f)); var was = look; float before = look.y - Origin.y;
            for (int i = 1; i <= n; i++)
            {
                var p = Vector3.Lerp(look, cam, i / (float)n); var q = Local(p); float h = p.y - Origin.y;
                if (Solid(q, h, before)) return was;
                was = p; before = h;
            }
            return cam;
        }

        bool Solid(Vector2 q, float h, float was)
        {
            const float pad = 0.16f; float lo = Mathf.Min(h, was) - 0.16f, hi = Mathf.Max(h, was) + 0.16f;
            foreach (var b in Blocks) if (h > b.Y0 - pad && h < b.Y1 + pad && q.x > b.R.xMin - pad && q.x < b.R.xMax + pad && q.y > b.R.yMin - pad && q.y < b.R.yMax + pad) return true;
            foreach (var f in Floors) if (f.Has(q.x, q.y)) { float y = f.Y(q.x, q.y); if (y > lo && y - 0.12f < hi) return true; }
            foreach (var r in Roofs) if (r.R.Contains(q) && r.Y1 > lo && r.Y0 < hi) return true;
            return false;
        }

        public static void Clear(Predicate<Vessel> which) { if (Here != null && which(Here)) { Here = null; ParkingGarage.FootY = 0; } All.RemoveAll(which); }
    }
}
