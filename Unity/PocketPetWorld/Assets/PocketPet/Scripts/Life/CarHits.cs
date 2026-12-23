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

        Vector3 recoil;            // the little roll back after a crash, fading out
        Vector2 jolt, joltV;       // the body rocking on its springs: x nose down, y roll
        float scrape;
        float touching; Vector3 touchWall;   // still rubbing along something, and which way is out

        /// Rubbing along a wall, steering into it does nothing (the wall holds the nose straight);
        /// steering away peels off as normal.
        float AlongWall(float turnRate)
        {
            if (touching <= 0 || Speed < 1) return turnRate;
            bool inward = turnRate * Vector3.Dot(transform.right, touchWall) < 0;
            return inward && Vector3.Dot(transform.forward, touchWall) < 0.03f ? 0 : turnRate;
        }


        struct Block { public Vector2 C, U; public float Hw, Hl; public Car Other; }
        readonly List<Block> near = new List<Block>();

        const float LetGo = 0.9f;  // sunk in deeper than this, the car was put there: let it drive out

        /// The solid things close enough to touch this frame.
        void GatherNear(float dt)
        {
            near.Clear();
            var p = transform.position;
            float reach = Length * 0.6f + (Mathf.Abs(Speed) + 6) * dt + 1;
            bool abroad = Abroad.Here != null && Abroad.Here.Area.Contains(new Vector2(p.x, p.z));
            if (!Spec.Boat && !abroad && !(Town.I != null && Town.I.UpOnDeck(p)))     // up on a deck, nothing on the ground is in the way
                foreach (var r in Solids)
                {
                    if (r.xMin > p.x + reach || r.xMax < p.x - reach || r.yMin > p.z + reach || r.yMax < p.z - reach) continue;
                    near.Add(new Block { C = r.center, U = Vector2.up, Hw = r.width / 2, Hl = r.height / 2 });
                }
            foreach (var o in All)
            {
                // Cars switched off (garages, the vault) and cars on a deck above or below don't count.
                if (o == this || o == null || !o.isActiveAndEnabled || o.Ghost) continue;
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
            // The highways' center barriers: the side of the car stays clear of them, turned nose included.
            if (Town.I != null && !Spec.Boat)
            {
                float a = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Round(transform.eulerAngles.y / 90) * 90)) * Mathf.Deg2Rad;
                float half = Width * 0.46f * Mathf.Cos(a) + Length * 0.47f * Mathf.Sin(a);
                if (Town.I.MedianKeep(transform.position, ref next, half, out var rail)) Contact(rail, Vector3.zero, dt);
                // The blunt end of one stops the nose, not the middle of the car.
                var nose = Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * (Speed < 0 ? -1 : 1) * Length * 0.47f;
                var tip = next + nose;
                if (Town.I.MedianKeep(transform.position + nose, ref tip, Width * 0.35f, out rail) && Vector3.Dot(rail, nose) < -0.7f * nose.magnitude)
                {
                    Contact(rail, Vector3.zero, dt);
                    next = transform.position + recoil * dt;
                }
            }
            if (Blocked(next)) Glance(next, dt);
            else transform.position = next;
            touching = Mathf.Max(0, touching - dt);
            recoil = Vector3.Lerp(recoil, Vector3.zero, 1 - Mathf.Exp(-dt * 5));
            foreach (var b in near)
            {
                var f = transform.forward; var p = transform.position;
                var u = new Vector2(f.x, f.z).normalized;
                // A lone post or sign only counts near the middle of the car, so street furniture doesn't snag you.
                bool post = b.Other == null && Mathf.Max(b.Hw, b.Hl) < 0.4f;
                if (!Overlap(new Vector2(p.x, p.z), u, Width * (post ? 0.28f : 0.46f), Length * 0.47f, b.C, b.U, b.Hw, b.Hl, out var way, out float depth) || depth > LetGo) continue;
                var n = new Vector3(way.x, 0, way.y);
                var theirs = b.Other == null ? Vector3.zero : b.Other.transform.forward * b.Other.Speed;
                float into = Contact(n, theirs, dt);
                // Out of the wall only as fast as you went in, so nothing ever pops sideways.
                transform.position += n * Mathf.Min(depth, Mathf.Max(3 * dt, into * dt + 0.02f));
            }
        }

        /// Touching something whose way out is n: takes away the speed going into it, keeps the rest.
        /// Returns how fast you went in.
        float Contact(Vector3 n, Vector3 theirs, float dt)
        {
            float sign = Speed < 0 ? -1 : 1;
            var vel = Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * Speed;
            float into = -Vector3.Dot(vel - theirs, n);
            if (into <= 0) return 0;
            float before = Mathf.Abs(Speed);
            bool fresh = touching <= 0;
            touching = 0.2f; touchWall = n;
            vel += n * into;                                                        // what's left runs along it
            vel = Vector3.MoveTowards(vel, Vector3.zero, Mathf.Min(into, 3 * dt + (fresh ? into * 0.18f : 0)));   // and rubs
            float after = vel.magnitude;
            bool square = into > before * 0.82f && theirs.sqrMagnitude < 0.25f;
            if (square) { Speed = 0; Drifting = false; }
            else if (after > 0.2f)
            {
                sign = Vector3.Dot(vel, transform.forward) < -0.3f * after ? -1 : 1;
                Speed = sign * after;
                moveYaw = Quaternion.LookRotation(vel * sign).eulerAngles.y;
                // The nose comes round to run along the wall.
                float turn = Mathf.DeltaAngle(transform.eulerAngles.y, moveYaw);
                if (Mathf.Abs(turn) < 70) transform.Rotate(0, Mathf.Clamp(turn, -170 * dt, 170 * dt), 0);
            }
            else Speed = 0;
            if (into > 2.5f && (fresh || square))
            {
                if (square) recoil += n * Mathf.Min(into * 0.16f, 3f);
                float ahead = Vector3.Dot(n, transform.forward), side = Vector3.Dot(n, transform.right);
                joltV += new Vector2(-ahead, -side) * Mathf.Min(into * 5f, 75f);
                if (into > 4) { scrape = 0; Bumped?.Invoke(into); }
            }
            else
            {
                scrape += dt;
                if (scrape > 0.35f && before > 6 && theirs.sqrMagnitude < 0.25f) { scrape = 0; Bumped?.Invoke(before * 0.3f); }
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

        bool Edge(Vector3 front, Vector3 p, Vector3 go)
        {
            if (Abroad.Here != null && Abroad.Here.Area.Contains(new Vector2(p.x, p.z))) return Abroad.CarBlocked(new Vector2(front.x, front.z), Spec.Boat);
            if (Town.I == null) return Spec.Boat;
            if (Spec.Boat) return !Town.I.BoatWater(front);
            var at = transform.position;
            if (ParkingGarage.Wall(at, front, true)) return true;
            if (Manor.Blocked(new Vector2(front.x, front.z))) return true;
            if (Town.I.DeckWall(at, front)) return true;
            if (!Town.I.UpOnDeck(at)) return false;
            // Up on a deck the front corners stop at the rail too.
            var side = new Vector3(go.z, 0, -go.x) * Width * 0.42f; var tip = front - p;
            for (int i = -1; i <= 1; i += 2)
            {
                var was = at + tip + side * i;
                if (Town.I.UpOnDeck(was) && !Town.I.DeckWall(was, was) && Town.I.DeckWall(was, front + side * i)) return true;
            }
            return false;
        }

        /// Hits an edge: the roads and rails run straight along x or z, so slide along whichever is free.
        void Glance(Vector3 next, float dt)
        {
            var p0 = transform.position;
            var move = next - p0; move.y = 0;
            if (move.sqrMagnitude < 1e-10f) return;
            var mx = new Vector3(move.x, 0, 0); var mz = new Vector3(0, 0, move.z);
            bool xFirst = Mathf.Abs(move.x) > Mathf.Abs(move.z);
            var big = xFirst ? mx : mz; var small = xFirst ? mz : mx;
            bool Free(Vector3 m) => m.sqrMagnitude > 1e-9f && !Edge(p0 + m + m.normalized * Length * 0.45f, p0 + m, m.normalized);
            if (Free(big)) { transform.position = p0 + big; Contact(-small.normalized, Vector3.zero, dt); }
            else if (Free(small)) { transform.position = p0 + small; Contact(-big.normalized, Vector3.zero, dt); }
            else { recoil = Vector3.zero; Contact(-(Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * Mathf.Sign(Speed)), Vector3.zero, dt); }
        }
    }
}
