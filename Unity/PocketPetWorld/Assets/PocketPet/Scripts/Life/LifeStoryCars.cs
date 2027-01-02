using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The story's cars. A Wheel drives itself along the streets to somewhere, in its lane, and pulls round whatever is in
    /// the way: you follow it, chase it or watch it leave. A Pursuer comes after you and somebody in it shoots.
    public partial class Life
    {
        class Wheel
        {
            public Car Car; public List<Vector3> Path = new List<Vector3>(); public float[] Limit; public float S, V, Top = 13, Side, SideTo, SideUntil, Gas, Held, RamAt; public bool Go = true, Fleeing, Hurt;
            public float Left => Mathf.Max(0, (Path.Count - 1) * PathStep - S); public bool There => Path.Count < 2 || Left < 0.6f; public Vector3 Pos => Car.transform.position;
            public float Health = 100;          // its nerve: rammed and shot down to nothing, it gives up
        }

        class Pursuer { public Car Car; public float V, ShotAt, PlanAt, Slow; public List<Vector3> Way; public int At; public bool Out; public Vector3 Pos => Car.transform.position; }

        readonly List<Wheel> wheels = new List<Wheel>(); readonly List<Pursuer> hounds = new List<Pursuer>();
        bool Hounded => hounds.Exists(h => h.Car != null && !h.Out);

        Car StoryCar(string kit, string paint, Vector3 at, float yaw)
        {
            var from = Array.Find(Car.Lineup, m => m.Kit == kit); var spec = new Car.Model { Brand = from?.Brand ?? "", Name = from?.Name ?? kit, Kit = kit, Width = from?.Width ?? 2.1f, TopSpeed = from?.StreetSpeed ?? 28, Accel = from?.Accel ?? 8, Paint = paint };
            var c = Mine_(Car.Spawn(Town.transform, spec, Footing(at), yaw, kit, spec.Width > 0 ? spec.Width : 2.1f)); c.Ai = true; return c;
        }

        Wheel DriveTo(Car car, Vector3 to, float top, bool fleeing = false)
        {
            var w = wheels.Find(x => x.Car == car); if (w == null) { w = new Wheel { Car = car }; wheels.Add(w); }
            var raw = RoadRoute(car.transform.position, to, null, car.transform.forward); for (int i = raw.Count - 1; i > 0; i--) if ((raw[i] - raw[i - 1]).sqrMagnitude < 0.25f) raw.RemoveAt(i);
            var c = new List<Vector3> { Flat(car.transform.position) }; if (raw.Count > 1) c.AddRange(InLane(raw[0], raw.GetRange(1, raw.Count - 1))); if (c.Count > 2 && Vector3.Dot(c[1] - c[0], c[2] - c[1]) < 0 && (c[1] - c[0]).magnitude < 12) c.RemoveAt(1); if (c.Count < 2) c.Add(c[0] + car.transform.forward * 3);
            return Sets(w, c, top, fleeing);
        }

        /// The same along a line of your own: a freeway's lane and its ramps, that the streets' map doesn't know.
        Wheel DriveAlong(Car car, List<Vector3> line, float top, bool fleeing = false)
        {
            var w = wheels.Find(x => x.Car == car); if (w == null) { w = new Wheel { Car = car }; wheels.Add(w); } var c = new List<Vector3> { Flat(car.transform.position) }; foreach (var p in line) if ((Flat(p) - c[c.Count - 1]).sqrMagnitude > 4) c.Add(Flat(p)); return Sets(w, c, top, fleeing);
        }

        static Wheel Sets(Wheel w, List<Vector3> c, float top, bool fleeing)
        {
            w.Path = Rounded(c); w.S = 0; w.Top = top; w.Fleeing = fleeing; w.Go = true; int n = w.Path.Count; w.Limit = new float[n]; float grip = fleeing ? 9 : 4.2f;
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 3), b = Mathf.Min(n - 1, i + 3); float bend = i - a < 1 || b - i < 1 ? 0 : Vector3.Angle(w.Path[i] - w.Path[a], w.Path[b] - w.Path[i]) * Mathf.Deg2Rad / ((b - a) * PathStep / 2); w.Limit[i] = Mathf.Clamp(bend > 1e-3f ? Mathf.Sqrt(grip / bend) : 99, fleeing ? 7 : 4, 60);
            }
            w.Limit[n - 1] = 0; for (int i = n - 2; i >= 0; i--) w.Limit[i] = Mathf.Min(w.Limit[i], Mathf.Sqrt(w.Limit[i + 1] * w.Limit[i + 1] + 2 * grip * PathStep));
            w.Car.Running = true; w.Car.SetLights(true); return w;
        }

        static Vector3 OnPath(Wheel w, float s) { s = Mathf.Clamp(s / PathStep, 0, w.Path.Count - 1.001f); int i = (int)s; return Vector3.Lerp(w.Path[i], w.Path[i + 1], s - i); }

        void StoryCarsTick(float dt)
        {
            if (dt <= 0) return; if (storyFail == null) { for (int i = wheels.Count - 1; i >= 0; i--) if (wheels[i].Car == null) wheels.RemoveAt(i); else WheelTick(wheels[i], dt); for (int i = hounds.Count - 1; i >= 0; i--) if (hounds[i].Car == null || !hounds[i].Car.gameObject.activeSelf) hounds.RemoveAt(i); else HoundTick(hounds[i], dt); }
        }

        void WheelTick(Wheel w, float dt)
        {
            if (w.Path.Count < 2) return; float before = w.V, want = Mathf.Min(w.Top, w.Limit[Mathf.Clamp((int)(w.S / PathStep) + 1, 0, w.Limit.Length - 1)]); if (!w.Go || w.Car.gameObject.activeSelf == false) want = 0;
            if (hurtCars.TryGetValue(w.Car, out var h) && h.Flat != 0) want = Mathf.Min(want, 12);
            // Whatever is ahead of it: wait behind it a moment, then go round.
            float gap = 99; Car block = null; var p0 = w.Pos;
            foreach (var o in Car.All)
            {
                if (o == null || o == w.Car || !o.gameObject.activeInHierarchy) continue; var q = o.transform.position; if ((Flat(q) - Flat(p0)).sqrMagnitude > 34 * 34 || Mathf.Abs(q.y - p0.y) > 2.5f) continue;
                for (float s = 2; s < 30; s += 1.5f) { var on = OnPath(w, w.S + s); var side = Right(Flat(OnPath(w, w.S + s + 1) - on).normalized) * w.Side; if ((Flat(on) + side - Flat(q)).sqrMagnitude > 2.4f) continue; float g = s - w.Car.Length / 2 - o.Length / 2; if (g < gap) { gap = g; block = o; } break; }
            }
            if (block != null) { float ahead = Mathf.Max(0, Vector3.Dot(block.transform.forward, w.Car.transform.forward) * block.Speed); if (gap < 14) want = Mathf.Min(want, Mathf.Sqrt(ahead * ahead + 2 * 6 * Mathf.Max(gap - 1.5f, 0))); }
            if (block != null && gap < (w.Fleeing ? 16 : 7)) w.Held += dt * (w.Fleeing ? 6 : 1); else w.Held = Mathf.Max(0, w.Held - dt);
            if (w.Held > 2.2f && Time.time > w.SideUntil) { w.SideTo = w.SideTo < -1 ? 0 : -3.3f; w.SideUntil = Time.time + (w.Fleeing ? 1.6f : 3.4f); w.Held = 0; } else if (Time.time > w.SideUntil) w.SideTo = 0;
            w.Side = Mathf.MoveTowards(w.Side, w.SideTo, dt * Mathf.Clamp(w.V * 0.35f, 0.4f, 5));
            w.V = Mathf.MoveTowards(w.V, want, (want < w.V ? w.Fleeing ? 14 : 8 : w.Fleeing ? 9 : 4.5f) * dt); w.S = Mathf.Min((w.Path.Count - 1) * PathStep, w.S + w.V * dt);
            var p = OnPath(w, w.S); var dir = Flat(OnPath(w, w.S + 1.4f) - OnPath(w, w.S - 1.2f)); if (dir.sqrMagnitude < 1e-4f) dir = w.Car.transform.forward; dir.Normalize(); p += Right(dir) * w.Side; p.y = PocketPet.Town.GroundY(p.x, p.z, w.Pos.y);
            var rot = Quaternion.LookRotation(dir) * Quaternion.Euler(0, (w.SideTo - w.Side) * 2.2f, 0); if (Mathf.Abs(p.y - w.Pos.y) < 1 && w.V > 1) { float rise = PocketPet.Town.GroundY(p.x + dir.x * 1.5f, p.z + dir.z * 1.5f, p.y) - p.y; rot *= Quaternion.Euler(-Mathf.Clamp(Mathf.Atan2(rise, 1.5f) * Mathf.Rad2Deg, -14, 14), 0, 0); }
            w.Gas = Mathf.MoveTowards(w.Gas, w.V > before + 0.001f ? 0.7f : 0.2f, dt * 3); w.Car.AiGas = w.Gas; w.Car.Heard = Mathf.Clamp01(1.15f - (p - Rig.Cam.transform.position).magnitude / 60) * 0.8f; w.Car.Drive(p, rot, w.V, w.V < before - 0.001f);

            if (!w.Fleeing || MyCar == null) return; if (h != null) { float lost = 100 - h.Hp; if (lost > 0) { w.Health = Mathf.Min(w.Health, 100 - lost * 1.6f); h.Hp = Mathf.Max(h.Hp, 30); h.BlowAt = -1; } if (h.Flat != 0) w.Health = Mathf.Min(w.Health, 45); }
            // You, into the back or the side of it.
            if (!InCar || Time.time < w.RamAt) return; var to = Flat(w.Pos - MyCar.transform.position); float close = MyCar.Speed * Vector3.Dot(MyCar.transform.forward, to.normalized) - w.V * Vector3.Dot(dir, to.normalized);
            if (to.magnitude < 5.4f && Mathf.Abs(w.Pos.y - MyCar.transform.position.y) < 2 && close > 0.6f) { w.RamAt = Time.time + 0.9f; w.Health -= 12 + Mathf.Clamp(close, 0, 14) * 1.6f; w.V *= 0.82f; w.S += 0.6f; Bullets.Burst((w.Pos + MyCar.transform.position) / 2 + Vector3.up * 0.6f, Vector3.up, dir, Bullets.Kind.Metal, 1.2f); Rig.KickBy(0.7f, UnityEngine.Random.Range(-0.6f, 0.6f)); Buzz(); }
        }

        /// Keeps a chase a chase: they pull away from a fast car and wait, a little, for a slow one.
        float ChaseSpeed(Wheel w, float top)
        {
            float d = Flat(w.Pos - MePos).magnitude, mine = MyCar != null ? Mathf.Max(18, MyCar.Spec.StreetSpeed) : 24; return Mathf.Min(top, mine * (d < 22 ? 0.97f : d < 55 ? 0.86f : d < 95 ? 0.7f : d < 150 ? 0.52f : 0.3f));
        }

        Pursuer Chaser(string kit, string paint, float back)
        {
            EnsureRoadGraph(); var me = MePos; Vector3 at = me; float best = float.MaxValue; var fwd = InCar ? MyCar.transform.forward : You.transform.forward;
            foreach (var e in rEdges) { if (!Street(e) && !(e.Road.Highway && !e.Road.Sky)) continue; for (float t = 0.1f; t < 1; t += 0.2f) { var p = Vector3.Lerp(rNodes[e.A].P, rNodes[e.B].P, t); var d = p - Flat(me); float m = d.magnitude; if (m < back * 0.7f || m > back * 2.2f) continue; p.y = me.y; float s = Mathf.Abs(m - back) + (Vector3.Dot(d, fwd) > 0 ? 40 : 0) + (InView(p) ? 60 : 0); if (s < best) { best = s; at = p; } } }
            var h = new Pursuer { Car = StoryCar(kit, paint, at, Yaw(at, me)), V = 9, ShotAt = Time.time + 3 }; h.Car.Running = true; h.Car.SetLights(true); hounds.Add(h); return h;
        }

        void HoundTick(Pursuer h, float dt)
        {
            var pos = h.Pos; var me = MePos; var to = Flat(me - pos); float d = to.magnitude; hurtCars.TryGetValue(h.Car, out var hurt);
            if (!h.Out && hurt != null && hurt.Hp < 34) { h.Out = true; Hud.Say("That's one off your back!", Hud.Mint, 1.6f); }
            var goal = me; bool sees = d < 45 && Clear(pos, me);
            if (!sees || d > 30)
            {
                if (Time.time > h.PlanAt || h.Way == null) { h.PlanAt = Time.time + 1.6f; h.Way = RoadRoute(pos, me, null, h.Car.transform.forward); h.At = 1; }
                while (h.At < h.Way.Count - 1 && Flat(h.Way[h.At] - pos).magnitude < 8) h.At++; if (h.At < h.Way.Count) goal = h.Way[h.At];
            }
            else if (InCar) goal = me - MyCar.transform.forward * 5 + Right(MyCar.transform.forward) * (h.Car.GetInstanceID() % 2 == 0 ? 2.6f : -2.6f) + MyCar.transform.forward * MyCar.Speed * 0.35f;
            var dir = Flat(goal - pos); if (dir.sqrMagnitude < 0.5f) dir = h.Car.transform.forward; dir.Normalize(); float mine = InCar ? Mathf.Abs(MyCar.Speed) : 0, top = h.Out ? 0 : d < 9 ? Mathf.Max(0, mine - 1) : Mathf.Min(31, mine + Mathf.Lerp(3, 13, Mathf.InverseLerp(9, 60, d))); if (!InCar && d < 14) top = 0;
            float yaw = h.Car.transform.eulerAngles.y, want = Quaternion.LookRotation(dir).eulerAngles.y, off = Mathf.Abs(Mathf.DeltaAngle(yaw, want)); if (off > 40) top = Mathf.Min(top, 9); if (hurt != null && hurt.Flat != 0) top *= 0.55f; h.V = Mathf.MoveTowards(h.V, top, (top > h.V ? 9 : 15) * dt); yaw = Mathf.MoveTowardsAngle(yaw, want, Mathf.Lerp(150, 60, Mathf.InverseLerp(5, 25, h.V)) * dt);
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var next = pos + f * h.V * dt; bool open(Vector3 q) => pos.z > -5000 && PocketPet.Town.GroundY(q.x, q.z, pos.y) > 1.1f || Town.Walkable(q);
            if (!open(next + f * 2.2f)) { foreach (var a in new[] { 40f, -40f, 80f, -80f }) if (open(pos + Quaternion.Euler(0, yaw + a, 0) * Vector3.forward * 3.4f)) { yaw = Mathf.MoveTowardsAngle(yaw, yaw + a, 170 * dt); break; } h.V *= 0.94f; f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; next = pos + f * h.V * dt; if (!open(next + f * 1.4f)) next = pos; }
            foreach (var o in Car.All) if (o != null && o != h.Car && o.gameObject.activeInHierarchy && Flat(o.transform.position - next).magnitude < 3.6f && Vector3.Dot(o.transform.position - pos, f) > 0) { next = pos + f * Mathf.Min(h.V, Mathf.Max(0, o.Speed)) * dt; h.V *= 0.9f; break; }
            next.y = PocketPet.Town.GroundY(next.x, next.z, pos.y); h.Car.AiGas = 0.6f; h.Car.Heard = Mathf.Clamp01(1.1f - d / 60) * 0.8f; h.Car.Drive(next, Quaternion.Euler(0, yaw, 0), h.V, top < h.V - 1);
            // Stuck or left far behind, out of your sight: it comes in again behind you.
            h.Slow = !h.Out && (h.V < 1.5f && d > 24 || d > 150) ? h.Slow + dt : 0;
            if (h.Slow > 3.5f && !InView(pos)) { h.Slow = 0; if (StreetPoint(me - (InCar ? MyCar.transform.forward : You.transform.forward) * 55, me.y, out var n) && !InView(n) && Flat(n - me).magnitude > 28) { h.Car.transform.SetPositionAndRotation(Footing(n), Quaternion.Euler(0, Yaw(n, me), 0)); h.Way = null; h.V = 12; } }

            if (h.Out || !sees || d > 38 || Time.time < h.ShotAt || sceneOn || dying) return; h.ShotAt = Time.time + UnityEngine.Random.Range(0.45f, 1.2f);
            var gun = Arms.Guns[Arms.OfType(Arms.Pistol, true)[0]]; var start = pos + Vector3.up * 1.25f + Right(f) * 0.95f + f * 0.3f; bool hit = UnityEngine.Random.value < Mathf.Lerp(0.42f, 0.14f, d / 38) * (ducked ? 0.4f : 1); var aim = me + Vector3.up * 0.95f; if (!hit) aim += UnityEngine.Random.insideUnitSphere * 1.6f; Shot(start, aim, gun, false);
            if (!hit) return; if (InCar) HurtInCar(11, aim); else Hurt(7, aim);
        }
    }
}
