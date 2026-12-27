using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Something in the lane: a dug-up patch with cones round it, a moving truck, two cars that just met. The cars on
    /// that side swing out round it, a direction at a time, and nobody drives through anybody.
    public partial class Traffic
    {
        public class Block
        {
            public Vector3 A, Dir;          // where it starts, on the middle of the blocked lane, and the way that lane goes
            public float Long, Out = 3.7f;  // how much of the lane, and how far over they swing
            public int Turn;                // whose go it is: 0 the blocked lane, 1 the cars coming the other way
            internal float Clock; internal readonly int[] In = new int[2], Waits = new int[2], In0 = new int[2], Waits0 = new int[2];
            /// Nobody may come through right now while the last ones clear out.
            public bool Clearing => In0[1 - Turn] > 0;
            /// Cars standing at the line, by side.
            public int Waiting(int side) => Waits0[side];
        }

        public readonly List<Block> Blocks = new List<Block>();
        const float Before = 9, After = 9;

        void BlocksTick(float dt)
        {
            foreach (var b in Blocks)
            {
                for (int i = 0; i < 2; i++) { b.In0[i] = b.In[i]; b.Waits0[i] = b.Waits[i]; b.In[i] = b.Waits[i] = 0; }
                b.Clock += dt; int other = 1 - b.Turn;
                if (b.Waits0[other] > 0 && (b.Clock > 13 || b.Waits0[b.Turn] == 0 && b.In0[b.Turn] == 0 && b.Clock > 1.5f)) { b.Turn = other; b.Clock = 0; }
            }
        }

        /// The block this car has to deal with, which side of it they're on, and how far along it they are (0 where it starts, going the car's way).
        Block BlockFor(Driver d, Vector3 pos, out int side, out float s)
        {
            side = 0; s = 0;
            foreach (var b in Blocks)
            {
                float with = Vector3.Dot(d.Dir, b.Dir); if (Mathf.Abs(with) < 0.98f || Mathf.Abs(pos.y - b.A.y) > 3) continue;
                var q = d.A - b.A; q.y = 0; float off = Vector3.Dot(q, new Vector3(b.Dir.z, 0, -b.Dir.x));      // + is to the right of the blocked lane
                if (with > 0 ? Mathf.Abs(off) > 0.8f : off > -1.5f || off < -5.2f) continue;
                float at = Vector3.Dot(pos - b.A, b.Dir); side = with > 0 ? 0 : 1; s = side == 0 ? at : b.Long - at;
                if (s > -60 && s < b.Long + After + 4) return b;
            }
            return null;
        }

        /// How fast they may go because of it.
        float MindBlock(Driver d, Block b, int side, float s, float target)
        {
            float line = -Before - d.Car.Length / 2 - 1;
            if (s < line + 0.6f)
            {
                if (s > line - 16) b.Waits[side]++;
                d.Stuck = 0;                                // waiting your turn isn't being stuck
                if (b.Turn != side || b.In0[1 - side] > 0) target = Mathf.Min(target, Mathf.Sqrt(2 * 4.5f * Mathf.Max(line - s, 0)));
                else target = Mathf.Min(target, 5 + Mathf.Max(0, line - s) * 0.4f);
            }
            else { b.In[side]++; target = Mathf.Min(target, 5.5f); d.Stuck = 0; }
            return target;
        }

        static float Swing(Block b, float s) => b.Out * Mathf.SmoothStep(0, 1, (s + Before) / (Before - 2.5f)) * Mathf.SmoothStep(0, 1, (b.Long + After - s) / (After - 2.5f));

        // ---------- Two cars that just met ----------

        public class Bump { public Car Front, Back; public Block Where; public bool Hit; public float T; internal Driver F, B; public Vector3 Dir; }
        /// The one going on right now, if any.
        public Bump Crash { get; private set; }

        /// Finds one car close behind another near `near` and has the one in back look at a phone for a second too long.
        public Bump StartBump(Vector3 near, float from = 22, float to = 85, float gap = 34)
        {
            if (Crash != null) return null;
            foreach (var f in drivers)
            {
                if (!Plain(f)) continue; float d0 = Flat2(f.Car.transform.position - near); if (d0 < from || d0 > to) continue;
                foreach (var b in drivers)
                {
                    if (b == f || !Plain(b) || b.From != f.From || b.To != f.To || f.S - b.S < 5 || f.S - b.S > gap || b.S < 16 || f.Len - f.S < 30) continue;
                    if (Blocks.Exists(x => (x.A - f.Car.transform.position).sqrMagnitude < 90 * 90) || drivers.Exists(o => o != b && o != f && o.From == f.From && o.To == f.To && o.S > b.S && o.S < f.S)) continue;
                    f.Bumped = b.Bumped = true; f.Ghost = b.Ghost = 0;
                    return Crash = new Bump { Front = f.Car, Back = b.Car, F = f, B = b, Dir = f.Dir };
                }
            }
            return null;
        }

        bool Plain(Driver d) => !d.Asleep && !d.Turning && !d.Fast && !d.Bumped && !d.Car.Upset && d.Car.gameObject.activeInHierarchy && d.Car.transform.position.x > Mtn.East && d.Car.transform.position.y < 0.3f && town.Nodes[d.From].P.y < 0.3f && d.Car.name != "police";
        static float Flat2(Vector3 v) { v.y = 0; return v.magnitude; }

        /// The front one stops short; the back one doesn't.
        float MindBump(Driver d, float dt, float target)
        {
            var c = Crash; if (c == null) { d.Bumped = false; return target; }
            if (d == c.F) { if (!c.Hit) c.T += dt; return 0; }
            if (c.Hit) return 0;
            float gap = c.F.S - d.S - (c.Front.Length + c.Back.Length) / 2 + 0.06f;
            if (gap <= 0.02f)
            {
                c.Hit = c.Front.InTheWay = c.Back.InTheWay = true; c.T = 0; d.Speed = 0; Car.Crunch(c.Front.transform.position - c.Dir * c.Front.Length / 2, 5.5f); c.F.Shift += c.Dir * 0.35f;
                c.Where = new Block { A = c.Back.transform.position - c.Dir * (c.Back.Length / 2), Dir = c.Dir, Long = c.Front.Length + c.Back.Length }; Blocks.Add(c.Where); return 0;
            }
            if (c.T > 14) { EndBump(); return target; }         // never got there
            return Mathf.Clamp(gap * 1.6f, 3.2f, 8);
        }

        /// Everybody's back in their car.
        public void EndBump()
        {
            var c = Crash; if (c == null) return; Crash = null; c.Front.InTheWay = c.Back.InTheWay = false; c.F.Bumped = c.B.Bumped = false; if (c.Where != null) Blocks.Remove(c.Where);
            c.B.Hold = 2.5f;        // the one in front goes first
        }

        // ---------- A spot in the road ----------

        /// A straight bit of lane, `room` long, as near to `want` as there is but at least `least` away from `from`: where it starts, and the way it goes.
        public bool LaneSpot(Vector3 want, float room, float least, Vector3 from, out Vector3 at, out Vector3 dir, float most = 400)
        {
            at = dir = default; float best = most;
            foreach (var n in town.Nodes)
                foreach (int l in n.Links)
                {
                    var o = town.Nodes[l]; var way = (o.P - n.P).normalized; bool flat = Mathf.Abs(way.x) > 0.5f; var road = flat ? n.H : n.V;
                    if (road == null || road.Highway || road.Wide || road.Sky || road.Mountain || road.Width > 11 || n.P.x < Mtn.East || o.P.x < Mtn.East || town.HasSpans(road) || n.P.y > 0.3f || o.P.y > 0.3f) continue;
                    var a = Exit(n, way); var b = Entry(o, way); float len = (b - a).magnitude; if (len < room + 44) continue;
                    float s = Mathf.Clamp(Vector3.Dot(want - a, way) - room / 2, 22, len - 22 - room); var p = a + way * s; float d = Flat2(p + way * room / 2 - want);
                    if (d >= best || Flat2(p - from) < least || Blocks.Exists(x => (x.A - p).sqrMagnitude < 80 * 80)) continue;
                    best = d; at = p; dir = way;
                }
            return best < most;
        }
    }
}
