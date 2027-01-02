using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cars on the airport's curved roads. Each one drives a closed loop: in on the boulevard, round
    /// one of the terminal curbs, out, and back in on the return loop (or round by Ridge Road). They
    /// slow for curves, queue behind each other and you, and now and then pull over at the curb.
    /// They're put away whenever you're nowhere near.
    public class WayTraffic : MonoBehaviour
    {
        class Track { public readonly List<Vector3> P = new List<Vector3>(); public readonly List<float> S = new List<float>(), Half = new List<float>(), Fast = new List<float>(); public readonly List<bool> Curb = new List<bool>(); public float Len => S[S.Count - 1]; }
        class Rider { public Car Car; public Track On; public float S, Speed, Cruise, Lane, Lat, Wait, NextStop, Stuck, Ghost; public Vector3 Shift; }

        const float Reach = 420;
        readonly List<Rider> riders = new List<Rider>();
        readonly List<Track> tracks = new List<Track>();
        Town town; bool shown = true; Life life;

        /// The cargo trucks instead: Cargo Road, the tunnel and the docks (Town.CargoLoop).
        public bool Cargo; public static bool Hold;
        public IEnumerable<Car> Trucks { get { foreach (var r in riders) yield return r.Car; } }

        public void Begin(Town t) { town = t; }

        void Start()
        {
            life = FindFirstObjectByType<Life>();
            if (Cargo) { Haul(); return; }
            var T = town;
            float InX(float x) => T.AirIn.Near(x, Town.BlvdInZ);
            float OutX(float x) => T.AirOut.Near(x, Town.BlvdOutZ);
            // Where each loop starts and ends on the inbound road: the end of the return loop, or all the way out.
            foreach (bool far in new[] { false, true })
            {
                float start = far ? 0 : InX(65);
                void Loop(params (Way w, float a, float b)[] middle)
                {
                    var legs = new List<(Way, float, float)>(middle);
                    if (far) legs.Add((T.AirOut, OutX(90), T.AirOut.Len));
                    else { legs.Add((T.AirOut, OutX(90), OutX(80))); legs.Add((T.AirReturn, 0, T.AirReturn.Len)); }
                    tracks.Add(Lay(legs, far));
                }
                var end = T.AirExitW;
                Loop((T.AirIn, start, InX(130)), (T.AirWest, 0, T.AirWest.Near(246.5f, 571)), (T.AirDepartW, 0, T.AirDepartW.Near(153.5f, 658)), (end, end.Near(153.5f, 656), end.Len));
                Loop((T.AirIn, start, T.AirIn.Near(447, 572)), (T.AirDepartE, 0, T.AirDepartE.Near(140, Town.BlvdOutZ)));
                Loop((T.AirIn, start, InX(130)), (T.AirWest, 0, T.AirWest.Near(246.5f, 571)), (T.AirArriveW, 0, T.AirArriveW.Near(153.5f, 658)), (end, end.Near(153.5f, 656), end.Len));
                Loop((T.AirIn, start, T.AirIn.Near(447, 572)), (T.AirArriveE, 0, T.AirArriveE.Len), (T.AirDepartE, T.AirDepartE.Near(244, Town.BlvdOutZ), T.AirDepartE.Near(140, Town.BlvdOutZ)));
            }
            string[] kits = Traffic.Kits, paints = Traffic.TrafficPaints;
            const int Count = 14;
            for (int i = 0; i < Count; i++)
            {
                var track = tracks[i % tracks.Count];
                string kit = i % 4 == 1 ? "taxi" : kits[(i * 5 + 2) % kits.Length];
                if (kit == "police") kit = "taxi"; kit = Pickups.Mix(kit, i);
                Ride(track, i, track.Len * ((i * 0.37f + 0.1f) % 1f), kit, kit == "taxi" ? "#F2C14E" : paints[i % paints.Length], 13.5f + i % 5, i % 2 == 0 ? 1 : -1);
            }
            Show(false);
        }

        void Haul()
        {
            var t = new Track();
            foreach (var (p, dock) in town.CargoLoop())
            {
                if (t.P.Count > 0 && (t.P[t.P.Count - 1] - p).sqrMagnitude < 2.2f) continue;
                t.P.Add(p); t.Half.Add(dock ? 3.6f : 3); t.Curb.Add(dock);
            }
            Close(t, 3);
            // Under the ground between the two ends of the tunnel, so the floor is looked up from down there.
            for (int i = 0; i < t.P.Count; i++) { var p = t.P[i]; if (CargoTunnel.GroundY(p.x, p.z, -5, out float y)) { p.y = y; t.P[i] = p; } }
            tracks.Add(t);
            string[] kits = { "bl-tractor", "delivery", "bl-hauler", "delivery", "bl-tractor", "bl-hauler" }, paints = { "#5E3FA8", "#F2F2EE", "#5E3FA8", "#D9A441", "#C7CCD3", "#7A1F24" };
            for (int i = 0; i < kits.Length; i++) Ride(t, i, t.Len * ((i + 0.35f) / kits.Length), Pickups.Mix(kits[i], i), paints[i], 12 + i % 3, 0);
            Show(false);
        }

        void Ride(Track track, int i, float s, string kit, string paint, float cruise, float lane)
        {
            var r = new Rider { On = track, S = s, Cruise = cruise, Lane = lane, NextStop = i % 3 };
            r.Speed = r.Cruise * 0.6f;
            Place(r, 0, out var p, out var dir);
            r.Car = Car.Spawn(transform, new Car.Model { Brand = "", Name = kit, Kit = kit, TopSpeed = 14, Paint = paint }, p, Quaternion.LookRotation(dir).eulerAngles.y, kit, kit == "bl-tractor" ? 2.7f : kit == "delivery" || kit == "truck" || kit == "bl-hauler" ? 2.3f : 2.1f);
            r.Car.Ai = r.Car.Shovable = true;
            riders.Add(r);
        }

        /// One smooth closed line out of stretches of Ways.
        Track Lay(List<(Way w, float a, float b)> legs, bool ridge)
        {
            var t = new Track();
            void Add(Vector3 p, float half, bool curb) { if (t.P.Count > 0 && (t.P[t.P.Count - 1] - p).sqrMagnitude < 2.2f) return; t.P.Add(p); t.Half.Add(half); t.Curb.Add(curb); }
            foreach (var (w, a, b) in legs)
            {
                bool terminal = w == town.AirDepartW || w == town.AirDepartE || w == town.AirArriveW || w == town.AirArriveE;
                for (float s = a; s <= b; s += 3)
                {
                    var p = w.At(s);
                    Add(p, w.Half, terminal && p.z > Town.CurbS && p.z < Town.CurbN - 6 && Mathf.Abs(p.x - 300) < 64);
                }
            }
            if (ridge) for (int i = 1; i < 8; i++) { float a = i / 8f * Mathf.PI; Add(new Vector3(Town.BlvdX - Mathf.Cos(a) * 7, 0, 490 - Mathf.Sin(a) * 9), 5, false); }
            // Round off the little sideways steps where one way hands over to the next.
            Close(t, 8);
            return t;
        }

        /// Smooths the line, joins its ends and works out how fast each spot can be taken.
        static void Close(Track t, int smooth)
        {
            int n = t.P.Count;
            for (int pass = 0; pass < smooth; pass++)
            {
                var q = new List<Vector3>(t.P);
                for (int i = 0; i < n; i++) t.P[i] = (q[(i + n - 1) % n] + q[i] * 2 + q[(i + 1) % n]) / 4;
            }
            t.P.Add(t.P[0]); t.Half.Add(t.Half[0]); t.Curb.Add(t.Curb[0]);
            t.S.Add(0);
            for (int i = 1; i <= n; i++) t.S.Add(t.S[i - 1] + (t.P[i] - t.P[i - 1]).magnitude);
            // How fast each spot can be taken, going by how tight the curve is.
            for (int i = 0; i <= n; i++)
            {
                Vector3 a = t.P[(i + n - 2) % n], b = t.P[i % n], c = t.P[(i + 2) % n]; a.y = b.y = c.y = 0;
                float turn = Vector3.Angle(b - a, c - b) * Mathf.Deg2Rad, run = ((b - a).magnitude + (c - b).magnitude) / 2;
                t.Fast.Add(turn < 0.01f ? 40 : Mathf.Max(5, Mathf.Sqrt(3.2f * run / turn)));
            }
        }

        static int Seg(Track t, float s)
        {
            int lo = 0, hi = t.S.Count - 2;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (t.S[m] <= s) lo = m; else hi = m - 1; }
            return lo;
        }

        void Place(Rider r, float dt, out Vector3 p, out Vector3 dir)
        {
            var t = r.On; int i = Seg(t, r.S), n = t.P.Count - 1;
            float f = (r.S - t.S[i]) / Mathf.Max(t.S[i + 1] - t.S[i], 0.01f);
            p = Vector3.Lerp(t.P[i], t.P[i + 1], f);
            dir = Vector3.Lerp(t.P[i + 1] - t.P[i], t.P[(i + 2) % n] - t.P[(i + 1) % n], f).normalized;
            float want = r.Wait > 0 ? t.Half[i] - 1.5f : r.Lane * Mathf.Clamp(t.Half[i] - 3.4f, 0, 2.6f);
            r.Lat = dt <= 0 ? want : Mathf.MoveTowards(r.Lat, want, dt * Mathf.Min(1.6f, 0.2f + r.Speed * 0.25f));
            p += Way.Right(new Vector3(dir.x, 0, dir.z).normalized) * r.Lat;
        }

        void Show(bool on)
        {
            if (shown == on) return;
            shown = on;
            foreach (var r in riders) if (r.Car != null) r.Car.gameObject.SetActive(on);
        }

        void Update()
        {
            using var part = FrameParts.In("highway traffic");
            float dt = Time.deltaTime;
            if (dt <= 0 || riders.Count == 0) return;
            var cam = Camera.main;
            var at = cam != null ? cam.transform.position : Vector3.zero;
            Show(Cargo ? !Hold && at.x > 330 && at.x < 1780 && at.z > 780 && at.z < 1560 : Mathf.Abs(at.x - 220) < Reach && Mathf.Abs(at.z - 640) < Reach);
            if (!shown || (life != null && life.Traffic != null && life.Traffic.Paused)) return;
            bool night = life != null && life.Traffic != null && life.Traffic.Night;
            foreach (var r in riders) Step(r, dt, night);
        }

        /// Knocked off its line: back to the nearest bit of it, then on.
        void Recover(Rider r, float dt)
        {
            r.Speed = 0; r.Stuck = 0; r.Wait = 0;
            if (r.Car.Loose) return;
            var t = r.On; var c = r.Car.transform.position; float best = float.MaxValue, at = r.S;
            for (float d = -30; d <= 60; d += 1.5f)
            {
                float s = (r.S + d + t.Len) % t.Len; int i = Seg(t, s); var q = t.P[i] - c; q.y *= 3;
                if (q.sqrMagnitude < best) { best = q.sqrMagnitude; at = s; }
            }
            float was = r.S; r.S = (at + 6) % t.Len;
            Place(r, 0, out var spot, out var dir);
            if (!r.Car.SteerBack(spot, dir, dt)) { r.S = was; return; }
            r.S = at; Place(r, 0, out var on, out _);
            r.Shift = r.Car.transform.position - on; r.Shift.y = 0;
            r.Speed = Mathf.Max(0, r.Car.Speed);
        }

        void Step(Rider r, float dt, bool night)
        {
            var t = r.On; var car = r.Car;
            if (car.Upset) { Recover(r, dt); return; }
            float target = r.Cruise;
            // Brake for the curves coming up.
            for (float d = 0; d < 36; d += 6)
            {
                float v = t.Fast[Seg(t, (r.S + d) % t.Len)];
                target = Mathf.Min(target, Mathf.Sqrt(v * v + 2 * 3f * d));
            }
            int i = Seg(t, r.S);
            if (t.Curb[i]) target = Mathf.Min(target, 6);
            // Every other time round, stop at the curb for a few seconds.
            if (r.Wait > 0)
            {
                bool there = Mathf.Abs(r.Lat - (t.Half[i] - 1.5f)) < 0.4f;
                target = there ? 0 : Mathf.Min(target, 3.5f);
                if (there || !t.Curb[i]) r.Wait -= dt;
            }
            else if (t.Curb[i] && r.NextStop <= 0) { r.Wait = 4 + (r.Cruise * 7) % 5; r.NextStop = 2; }
            if (!t.Curb[i] && t.Curb[Seg(t, (r.S + 6) % t.Len)] && r.NextStop > 0) r.NextStop -= r.Speed * dt / 6;

            if (r.Ghost > 0) r.Ghost -= dt;
            else
            {
                var pos = car.transform.position; var fwd = car.transform.forward; var right = car.transform.right;
                float gap = float.MaxValue;
                foreach (var o in Car.All)
                {
                    if (o == car || o == null || !o.isActiveAndEnabled) continue;
                    var rel = o.transform.position - pos;
                    if (Mathf.Abs(rel.y) > 3) continue;
                    float ahead = Vector3.Dot(rel, fwd);
                    if (ahead <= 0 || ahead > 22 || Mathf.Abs(Vector3.Dot(rel, right)) > 1.7f) continue;
                    if (Vector3.Dot(o.transform.forward, fwd) < 0.2f && !o.Player && !o.Upset) continue;
                    gap = Mathf.Min(gap, ahead - (car.Length + o.Length) / 2);
                }
                // You're on foot on a zebra crossing up ahead: wait short of it.
                if (life != null && life.You != null && !life.InCar)
                {
                    var me = life.You.transform.position; var q = new Vector2(me.x, me.z);
                    if (pos.y < 2) foreach (var z in Town.Crossings)
                    {
                        if (!z.Contains(q)) continue;
                        var rel = new Vector3(z.center.x, 0, z.center.y) - pos;
                        float ahead = Vector3.Dot(rel, fwd) - Mathf.Min(z.width, z.height) / 2 - car.Length / 2;
                        if (ahead > -0.5f && ahead < 26 && Mathf.Abs(Vector3.Dot(rel, right)) < Mathf.Max(z.width, z.height) / 2 + 2) { gap = Mathf.Min(gap, ahead); r.Stuck = 0; }
                    }
                }
                if (gap < float.MaxValue) target = Mathf.Min(target, Mathf.Sqrt(2 * 5f * Mathf.Max(gap - 1.5f, 0)));
            }
            bool braking = target < r.Speed - 0.3f;
            r.Speed = Mathf.MoveTowards(r.Speed, target, (target > r.Speed ? 2.6f : 8f) * dt);
            if (r.Speed < 0.1f && target < 0.1f && r.Wait <= 0) { r.Stuck += dt; if (r.Stuck > 6) { r.Ghost = 2.5f; r.Stuck = 0; } } else r.Stuck = 0;

            r.S = (r.S + r.Speed * dt) % t.Len;
            Place(r, dt, out var p, out var dir);
            if (r.Shift.sqrMagnitude > 0) { p += r.Shift; r.Shift = Vector3.MoveTowards(r.Shift, Vector3.zero, dt * Mathf.Min(1, r.Speed * 0.3f)); }
            car.Drive(p, Quaternion.Slerp(car.transform.rotation, Quaternion.LookRotation(dir), Mathf.Min(1, dt * 10)), r.Speed, braking || r.Speed < 0.2f);
            car.SetLights(night);
        }
    }
}
