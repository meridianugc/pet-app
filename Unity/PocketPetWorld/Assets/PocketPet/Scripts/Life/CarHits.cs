using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What happens when your car touches something. The whole body counts, corners included: along a
    /// wall you scrape and slide, square on you crunch to a stop and rock back, and behind a slower
    /// car you're held to its speed instead of stopping dead.
    public partial class Car
    {
        public event System.Action<float> Bumped;
        /// What the last Bumped was against: another car, or something that stands still (null).
        public Car BumpedInto { get; private set; }
        /// Something light went under or over it.
        public void Slow(float k) => Speed *= k;
        /// How fast your own driving went into it: nothing when they ran into you.
        public float HitMine { get; private set; }
        /// Touched another car, too softly to count as a crash.
        public System.Action<Car, float> Nudged;

        Vector3 recoil;            // the little roll back after a crash, fading out
        Vector2 jolt, joltV;       // the body rocking on its springs: x nose down, y roll
        float scrape; bool rubbed;
        /// True while Bumped is only telling you that you're rubbing along something.
        public bool OnlyRubbed => rubbed;
        public bool Touching => touching > 0;
        float hug;                           // 1 against a wall, fading to 0 once you're off it
        float touching; Vector3 touchWall;   // still rubbing along something, and which way is out

        /// Rubbing along a wall, steering into it does nothing (the wall holds the nose straight);
        /// steering away peels off as normal.
        float AlongWall(float turnRate)
        {
            if (hug <= 0 || Speed < 1) return turnRate;
            bool inward = turnRate * Vector3.Dot(transform.right, touchWall) < 0;
            // Fades out as the nose comes in line with the wall, and back in after you've left it. (All or nothing
            // made the nose saw in and out, several times a second.)
            return inward ? turnRate * Mathf.Lerp(1, Mathf.Clamp01(Vector3.Dot(transform.forward, touchWall) / 0.06f), hug) : turnRate;
        }


        struct Block { public Vector2 C, U; public float Hw, Hl; public Car Other; }
        readonly List<Block> near = new List<Block>();
        float sinceGather;

        const float LetGo = 0.9f;  // sunk in deeper than this, the car was put there: let it drive out

        /// The solid things close enough to touch this frame.
        void GatherNear(float dt)
        {
            near.Clear(); sinceGather = 0;
            var p = transform.position;
            float reach = Length * 0.6f + (Mathf.Abs(Speed) + 6) * dt + 1;
            bool abroad = Abroad.Here != null && Abroad.Here.Area.Contains(new Vector2(p.x, p.z));
            if (!Spec.Boat && !abroad && !(Town.I != null && Town.I.UpOnDeck(p)))     // up on a deck, nothing on the ground is in the way
                foreach (var r in Solids)
                {
                    if (r.xMin > p.x + reach || r.xMax < p.x - reach || r.yMin > p.z + reach || r.yMax < p.z - reach || Pole.Owns(r)) continue;
                    near.Add(new Block { C = r.center, U = Vector2.up, Hw = r.width / 2, Hl = r.height / 2 });
                }
            foreach (var o in All)
            {
                // Cars switched off (garages, the vault) and cars on a deck above or below don't count.
                if (o == this || o == null || !o.isActiveAndEnabled || o.Ghost || o.Haul != null && (o.Haul == Tow || o.Haul.Takes(this)) || o.Riding != null) continue;
                var d = o.transform.position - p;
                if (Mathf.Abs(d.y) > 2.2f) continue;
                d.y = 0;
                if (d.magnitude > reach + o.Length) continue;
                var f = o.transform.forward;
                near.Add(new Block { C = new Vector2(o.transform.position.x, o.transform.position.z), U = new Vector2(f.x, f.z).normalized, Hw = o.Width * 0.46f, Hl = o.Length * 0.47f, Other = o });
            }
        }

        /// How far two boxes overlap, and the way out for the first one. U is each box's long direction.
        public static bool Overlap(Vector2 ca, Vector2 ua, float wa, float la, Vector2 cb, Vector2 ub, float wb, float lb, out Vector2 way, out float depth)
        {
            way = Vector2.zero; depth = float.MaxValue;
            var d = ca - cb;
            for (int i = 0; i < 4; i++)
            {
                var ax = i == 0 ? ub : i == 1 ? new Vector2(ub.y, -ub.x) : i == 2 ? ua : new Vector2(ua.y, -ua.x);
                float ra = la * Mathf.Abs(Vector2.Dot(ax, ua)) + wa * Mathf.Abs(ax.x * ua.y - ax.y * ua.x);
                float rb = lb * Mathf.Abs(Vector2.Dot(ax, ub)) + wb * Mathf.Abs(ax.x * ub.y - ax.y * ub.x);
                float s = Vector2.Dot(d, ax), o = ra + rb - Mathf.Abs(s);
                if (o <= 0) return false;
                if (o < depth - 0.001f) { depth = o; way = s < 0 ? -ax : ax; }
            }
            return true;
        }

        /// Moves the car, minding walls, rails and other cars.
        void Travel(Vector3 next, float dt)
        {
            if (Bank(dt)) return;
            // The highways' center barriers: the side of the car stays clear of them, turned nose included.
            if (Town.I != null && !Spec.Boat)
            {
                float a = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Round(transform.eulerAngles.y / 90) * 90)) * Mathf.Deg2Rad;
                float half = Width * 0.46f * Mathf.Cos(a) + Length * 0.47f * Mathf.Sin(a);
                var asked = next;
                if (Town.I.MedianKeep(transform.position, ref next, half, out var rail))
                {
                    if ((next - transform.position).sqrMagnitude < 1e-10f) next = asked;      // the blunt end is the nose's job
                    else Contact(rail, Vector3.zero, dt);
                }
                Nose(ref next, dt);
            }
            if (Blocked(next)) Glance(next, dt);
            else transform.position = next;
            if (!Spec.Boat && Town.I != null && Town.I.UpOnDeck(transform.position)) KeepSide(dt);
            touching = Mathf.Max(0, touching - dt);
            hug = touching > 0 ? 1 : Mathf.Max(0, hug - dt * 3);
            recoil = Vector3.Lerp(recoil, Vector3.zero, 1 - Mathf.Exp(-dt * 5));
            sinceGather += dt;
            foreach (var b in near)
            {
                var centre = b.C;
                if (b.Other != null && b.Other.Loose) centre += new Vector2(b.Other.knock.x, b.Other.knock.z) * sinceGather;     // it's already on its way
                var f = transform.forward; var p = transform.position;
                var u = new Vector2(f.x, f.z).normalized;
                // A lone post or sign only counts near the middle of the car, so street furniture doesn't snag you.
                bool post = b.Other == null && Mathf.Max(b.Hw, b.Hl) < 0.4f;
                if (!Overlap(new Vector2(p.x, p.z), u, Width * (post ? 0.28f : 0.46f), Length * 0.47f, centre, b.U, b.Hw, b.Hl, out var way, out float depth) || depth > LetGo) continue;
                var n = new Vector3(way.x, 0, way.y);
                var theirs = b.Other == null ? Vector3.zero : b.Other.Vel;
                float into = Contact(n, theirs, dt, b.Other);
                // Out of the wall only as fast as you went in, so nothing ever pops sideways.
                transform.position += n * Mathf.Min(depth, Mathf.Max(3 * dt, into * dt + 0.02f));
            }
            HitPoles(Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * Speed, dt);
        }

        float poleYaw;

        /// Lamps and signals never stop you: whichever part of the car gets there, nose, door or tail, they go flying.
        void HitPoles(Vector3 v, float dt)
        {
            float yaw = transform.eulerAngles.y, turning = Mathf.Clamp(Mathf.DeltaAngle(poleYaw, yaw) / Mathf.Max(dt, 0.001f), -200, 200) * Mathf.Deg2Rad;
            poleYaw = yaw;
            if (Spec.Boat || v.sqrMagnitude < 0.04f) return;
            var p = transform.position; var f = new Vector2(transform.forward.x, transform.forward.z).normalized; var c = new Vector2(p.x, p.z);
            foreach (var q in Pole.Around(p, Length))
            {
                if (q.Down || Mathf.Abs(q.Foot.y - p.y) > 1.5f) continue;
                if (!Overlap(c, f, Width * 0.46f, Length * 0.48f, new Vector2(q.Foot.x, q.Foot.z), Vector2.up, 0.12f, 0.12f, out _, out _)) continue;
                // How fast that corner of the car is really going: the tail of a drift swings as well.
                var at = q.Foot - p; at.y = 0;
                var hit = v + Vector3.Cross(Vector3.up, at) * turning;
                if (Vector3.Dot(hit, at) <= 0) continue;                                  // leaving it, not running into it
                float fast = hit.magnitude;
                q.Snap(hit, Aside(hit, at));
                Speed = Mathf.MoveTowards(Speed, 0, Mathf.Min(0.3f + fast * 0.035f, 1.6f));
                float ahead = Vector3.Dot(hit, transform.forward), side = Vector3.Dot(hit, transform.right);
                joltV += Vector2.ClampMagnitude(new Vector2(ahead, side) * 1.3f, 26);
                if (Player) Haptics.Hit(Mathf.Clamp(fast / 32, 0.15f, 0.85f));
                PolesHit++;
            }
            foreach (var q in Pole.Fallen)
            {
                var (foot, top) = q.Ends;
                for (int i = 0; i < 2; i++)
                {
                    var e = i == 0 ? foot : top; var at = e - p;
                    if (at.y < -0.5f || at.y > 1.2f || at.x * at.x + at.z * at.z > Length * Length) continue;
                    if (!Overlap(c, f, Width * 0.46f, Length * 0.48f, new Vector2(e.x, e.z), Vector2.up, 0.1f, 0.1f, out _, out _)) continue;
                    at.y = 0; if (Vector3.Dot(v, at) > 0) q.Kick(v, Aside(v, at), i == 0);
                }
            }
        }

        /// For the tests.
        public int PolesHit { get; private set; }

        /// Out to the side of the way you're going that the thing is on.
        static Vector3 Aside(Vector3 v, Vector3 at)
        {
            var s = new Vector3(v.z, 0, -v.x).normalized;
            return Vector3.Dot(s, at) < 0 ? -s : s;
        }

        /// The front of the car against the center barriers. Square into the blunt end is a crash; catching
        /// it with a corner knocks you aside, and the side of the nose slides along.
        void Nose(ref Vector3 next, float dt)
        {
            var go = Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * (Speed < 0 ? -1 : 1);
            var here = transform.position + go * Length * 0.47f; var side = new Vector3(go.z, 0, -go.x);
            bool Hit(Vector3 off, float half, out Vector3 n, out bool blunt, out Vector3 shift)
            {
                var from = here + off; var to = from + (nextStep - transform.position); var asked = to;
                bool hit = Town.I.MedianKeep(from, ref to, half, out n);
                shift = to - asked; blunt = hit && (to - from).sqrMagnitude < 1e-10f;
                return hit;
            }
            nextStep = next;
            if ((next - transform.position).sqrMagnitude < 1e-10f || !Hit(Vector3.zero, Width * 0.46f, out var rail, out bool end, out var push)) return;
            if (!end) { Contact(rail, Vector3.zero, dt); next += push; return; }
            if (!Hit(Vector3.zero, Width * 0.22f, out _, out _, out _))
            {
                bool right = Hit(side * Width * 0.35f, 0.1f, out _, out _, out _);
                var away = (rail + side * (right ? -1.6f : 1.6f)).normalized;
                Contact(away, Vector3.zero, dt);
                next = transform.position + away * Mathf.Min(0.03f, (nextStep - transform.position).magnitude);
                return;
            }
            Contact(rail, Vector3.zero, dt);
            next = transform.position + recoil * dt;
        }
        Vector3 nextStep;

        /// Touching something whose way out is n: takes away the speed going into it, keeps the rest.
        /// Returns how fast you went in.
        float Contact(Vector3 n, Vector3 theirs, float dt, Car other = null)
        {
            float sign = Speed < 0 ? -1 : 1;
            var vel = Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * Speed;
            float into = -Vector3.Dot(vel - theirs, n);
            if (into <= 0) return 0;
            HitMine = Mathf.Clamp(-Vector3.Dot(vel, n), 0, into);
            float before = Mathf.Abs(Speed);
            bool fresh = touching <= 0;
            touching = 0.2f; touchWall = n;
            // Another car gives: each of you takes your share of the hit by weight.
            // (Leaning on one that's stopped pushes it along.)
            bool gives = other != null && other.Shovable && (into > 0.4f || other.Upset || Mathf.Abs(other.Speed) < 0.3f);
            float took = into;
            if (gives)
            {
                float mine = Heft(Spec), its = Heft(other.Spec), hit = 1.12f * into / (1 / mine + 1 / its);
                other.Shove(-n * (hit / its), Meet(this, other));
                took = hit / mine;
            }
            vel += n * took;                                                        // what's left runs along it
            vel = Vector3.MoveTowards(vel, Vector3.zero, Mathf.Min(took, 3 * dt + (fresh && !gives ? into * 0.18f : 0)));   // and rubs
            float after = vel.magnitude;
            bool square = !gives && into > before * 0.82f && theirs.sqrMagnitude < 0.25f;
            if (square) { Speed = 0; Drifting = false; }
            else if (after > 0.2f)
            {
                sign = Vector3.Dot(vel, transform.forward) < -0.3f * after ? -1 : 1;
                Speed = sign * after;
                moveYaw = Quaternion.LookRotation(vel * sign).eulerAngles.y;
                // The nose comes round to run along the wall.
                float turn = Mathf.DeltaAngle(transform.eulerAngles.y, moveYaw);
                if (Mathf.Abs(turn) < 70) transform.Rotate(0, Mathf.Clamp(turn * (1 - Mathf.Exp(-14 * dt)), -170 * dt, 170 * dt), 0);
            }
            else Speed = 0;
            if (took > 2 && (fresh || square || took > 6))
            {
                if (square) recoil += n * Mathf.Min(took * 0.16f, 3f);
                float ahead = Vector3.Dot(n, transform.forward), side = Vector3.Dot(n, transform.right);
                joltV += new Vector2(-ahead, -side) * Mathf.Min(took * 5f, 75f);
                if (took > (gives ? 2 : 4)) { scrape = 0; BumpedInto = other; Bumped?.Invoke(took); } else if (other != null) Nudged?.Invoke(other, into);
            }
            else if (fresh && other != null && into > 1) Nudged?.Invoke(other, into);
            else
            {
                scrape += dt;
                if (scrape > 0.35f && before > 6 && theirs.sqrMagnitude < 0.25f) { scrape = 0; rubbed = true; BumpedInto = other; Bumped?.Invoke(before * 0.3f); rubbed = false; }
            }
            return into;
        }

        /// The body rocks after a hit and settles.
        void Settle(float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.01f)); float h = dt / n;
            for (int i = 0; i < n; i++) { joltV += (-jolt * 170 - joltV * 9) * h; jolt += joltV * h; }
            jolt = Vector2.ClampMagnitude(jolt, 5);
        }

        // ---------- Edges with no box: deck rails, ramp sides, the shoreline, roads abroad ----------

        /// The nose, where the car is going (mid-drift the nose itself faces the curb).
        bool Blocked(Vector3 p)
        {
            var go = Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * Mathf.Sign(Speed);
            var tip = go * Mathf.Lerp(Length * 0.45f, Mathf.Max(Width, Length * 0.3f) * 0.5f, Mathf.Clamp01(Mathf.Abs(Slip) / 60f));
            return Edge(p + tip, p, go);
        }

        bool Edge(Vector3 front, Vector3 p, Vector3 go) => EdgeAt(front, p, go, out _);

        /// 'at' is the point that ran into something: the nose, or a front corner up on a deck.
        bool EdgeAt(Vector3 front, Vector3 p, Vector3 go, out Vector3 at)
        {
            at = front;
            var here = transform.position;
            if (Solid(here, front)) return true;
            if (Spec.Boat || Town.I == null || !Town.I.UpOnDeck(here) || Abroad.Here != null) return false;
            // Up on a deck the front corners stop at the rail too.
            var side = new Vector3(go.z, 0, -go.x) * Width * 0.42f; var tip = front - p;
            for (int i = -1; i <= 1; i += 2)
            {
                var was = here + tip + side * i;
                at = front + side * i;
                if (Town.I.UpOnDeck(was) && !Town.I.DeckWall(was, was) && Town.I.DeckWall(was, at)) return true;
            }
            return false;
        }

        /// Up on a deck, the car's side stays inside the rail too. Alongside it the nose is clear, and
        /// without this the car slowly sank halfway into the parapet.
        void KeepSide(float dt)
        {
            var here = transform.position;
            var side = Quaternion.Euler(0, moveYaw, 0) * Vector3.right * Width * 0.44f;
            bool right = Solid(here, here + side), left = Solid(here, here - side);
            if (right == left) return;
            var n = (right ? -side : side).normalized;
            transform.position = here + n * 1.5f * dt;
            Speed = Mathf.MoveTowards(Speed, 0, dt);
            touching = 0.2f; touchWall = n;
            // Still nosing into it: come round to run alongside.
            float nose = Vector3.Dot(transform.forward * (Speed < 0 ? -1 : 1), n);
            if (nose < 0)
            {
                float turn = (right ? -1 : 1) * Mathf.Min(60 * dt, -nose * Mathf.Rad2Deg * (1 - Mathf.Exp(-14 * dt)));
                transform.Rotate(0, turn, 0); moveYaw += turn;
            }
        }

        /// Is there an edge between here and there?
        bool Solid(Vector3 here, Vector3 there)
        {
            if (Abroad.Here != null && Abroad.Here.Area.Contains(new Vector2(here.x, here.z))) return Basement.Stops(here, there, true) || !Basement.In(here) && Abroad.CarBlocked(here, there, Spec.Boat);
            if (Town.I == null) return Spec.Boat;
            if (Spec.Boat) return !Town.I.BoatWater(there);
            if (WestDive.Stops(here, there)) return true;
            return ParkingGarage.Wall(here, there, true) || Manor.Blocked(new Vector2(there.x, there.z)) || Town.I.DeckWall(here, there);
        }

        /// Which way an edge faces, from which spots around the point that hit it are clear. Works on
        /// curved ramps and slanted walls as well as straight ones.
        bool Facing(Vector3 hit, out Vector3 n)
        {
            const int around = 24; const float r = 0.9f;
            n = Vector3.zero;
            var here = transform.position;
            Vector3 Dir(float deg) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), 0, Mathf.Cos(deg * Mathf.Deg2Rad));
            bool Clear(float deg) => !Solid(here, hit + Dir(deg) * r);
            int clear = 0, start = -1; bool prev = Clear(-360f / around);
            for (int i = 0; i < around; i++)
            {
                bool c = Clear(i * 360f / around);
                if (c) clear++;
                if (c && !prev) start = i;
                prev = c;
            }
            if (start < 0 || clear < 4) return false;
            int run = 0; while (run < around && Clear((start + run) * 360f / around)) run++;
            // Close in on both ends of the clear part; the edge faces straight out of its middle.
            float step = 360f / around, a0 = (start - 1) * step, a1 = start * step, b0 = (start + run - 1) * step, b1 = (start + run) * step;
            for (int i = 0; i < 5; i++)
            {
                float m = (a0 + a1) / 2; if (Clear(m)) a1 = m; else a0 = m;
                m = (b0 + b1) / 2; if (Clear(m)) b0 = m; else b1 = m;
            }
            n = Dir((a1 + b0) / 2);
            return true;
        }

        /// Hits an edge: slide along it, or stop when there's no way along.
        void Glance(Vector3 next, float dt)
        {
            var p0 = transform.position;
            var move = next - p0; move.y = 0;
            if (move.sqrMagnitude < 1e-10f) return;
            var go = Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * Mathf.Sign(Speed);
            var reach = go * Mathf.Lerp(Length * 0.45f, Mathf.Max(Width, Length * 0.3f) * 0.5f, Mathf.Clamp01(Mathf.Abs(Slip) / 60f));
            EdgeAt(next + reach, next, go, out var hit);
            if (Facing(hit, out var n) && Vector3.Dot(move, n) < 0)
            {
                var along = move - n * Vector3.Dot(move, n);
                // A little away from it as well, so a rail that curves toward you doesn't catch the nose.
                var to = p0 + along + n * Mathf.Min(0.02f, move.magnitude);
                var look = (along.sqrMagnitude > 1e-9f ? along.normalized + n * 0.18f : n).normalized;
                if (!Edge(to + look * Length * 0.45f, to, look)) transform.position = new Vector3(to.x, transform.position.y, to.z);
                else { n = -go; recoil = Vector3.zero; }
                Contact(n, Vector3.zero, dt);
                return;
            }
            recoil = Vector3.zero;
            Contact(-go, Vector3.zero, dt);
        }
    }
}
