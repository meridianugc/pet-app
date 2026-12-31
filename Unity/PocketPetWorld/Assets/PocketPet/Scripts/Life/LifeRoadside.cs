using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Roadside assistance. Run dry anywhere and a fuel truck drives out to you: it comes up the road behind you,
    /// pulls past and stops in front, the driver walks the hose back to your car, fills it up, and drives off.
    /// Off the road it crosses open ground to you; where no truck fits (a parking garage), the driver walks in with a can.
    public partial class Life
    {
        const int CallOut = 45, TowPrice = 60;
        const float TruckWide = 2.2f, HelpReach = 95;

        class Roadside
        {
            public Car For;                  // the car that needs gas
            public Vector3 Stood;            // where it was when you called
            public Arrival Truck;            // null: they come on foot
            public float[] Up;               // the height of the road at every spot on the way
            public int Stop;                 // the spot on the way where it stops for you
            public bool Behind;              // no room to get past: it waits for you to pull away
            public bool Leaving, Paid;
            public Avatar Man; public GameObject Nozzle, Can; public LineRenderer Hose; public Vector3 Reel;
            public Renderer[] Beacons; public float Idle, Gone;
            public string Says;
        }

        Roadside help;
        static readonly Car.Model FuelTruck = new Car.Model { Brand = "Maple", Name = "Fuel truck", Kit = "bl-hauler", TopSpeed = 20, Paint = "#F4F1EA" };
        static readonly Car.Model TowTruck = new Car.Model { Brand = "Maple", Name = "Tow truck", Kit = "bl-hauler", TopSpeed = 20, Paint = "#F2B705" };

        int HelpCost => CallOut + FuelCost();

        // ---------- Asking for it ----------

        /// Why nobody can come out right now, or null.
        string RoadsideBlocked()
        {
            if (help != null && !help.Leaving) return "Already on the way";
            if (InCar && riding) return "This one never runs dry";
            if (MyCar == null || boating || riding || !Save.carClaimed && !renting) return "You don't have a car out";
            if (GpOn || StripOn || SlideOn || NightRacing || crewRide || liftBusy || filling) return "Not right now";
            if (InFight) return "Nobody drives into a police chase or a shootout";
            if (!InCar && (MyCar.transform.position - You.transform.position).magnitude > 60) return "Go back to your car first";
            if (MyCar.Fuel > 97) return "Your tank is full";
            if (Mathf.Abs(MyCar.Speed) > 0.6f) return "Stop the car first";
            return null;
        }

        /// Out of gas: a fuel-up right here, or a tow to the pumps.
        void OpenHelp()
        {
            string why = RoadsideBlocked();
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Fuel-up right here", Sub = why ?? "A truck drives out and fills your tank", Tag = "$" + HelpCost, Enabled = why == null, ModelKey = "help-fuel", Model = r => HelpPhoto(r, FuelTruck, c => DressFuelTruck(c)), Pick = CallFuel },
                new RadialDial.Item { Label = "Tow to the pumps", Sub = Away ? "No tow trucks out here" : "Drops you at the nearest Pump & Go. Gas is extra", Tag = "$" + TowPrice, Enabled = !Away, ModelKey = "help-tow", Model = r => HelpPhoto(r, TowTruck, DressTowTruck), Pick = Tow },
            };
            Hud.OpenDial("Out of gas", items, new RadialDial.Options { Icon = "fuel-pump" });
        }

        static GameObject HelpPhoto(Transform parent, Car.Model spec, Action<Car> dress)
        {
            var c = Car.Spawn(parent, spec, parent.position, 0, "bl-hauler", TruckWide); dress(c);
            c.Running = false; c.enabled = false; Car.All.Remove(c);
            return c.gameObject;
        }

        /// What the big button by the wheel says while help is on its way, or when you need some.
        bool RoadsideAction(out string text, out Action act)
        {
            text = null; act = null;
            if (help != null && !help.Leaving) { text = help.Says; return true; }
            if (MyCar.Fuel > 0.01f || Town.AtPump(Flat2(MyCar.transform.position)) && Mathf.Abs(MyCar.Speed) < 0.6f) return false;
            if (Mathf.Abs(MyCar.Speed) > 0.6f) { text = "Out of gas"; return true; }
            if (boating)
            {
                // No truck and no tow out on the water: the harbor patrol comes alongside.
                text = "Out of gas  ·  Radio for fuel $" + HelpCost;
                act = () => { int cost = HelpCost; if (CanBuy(Save, cost)) Spend(cost, "Harbor patrol fuel"); else Save.billsDue += cost; MyCar.Fuel = 100; Sfx("ui_confirmation_002", 0.5f); Toast("The harbor patrol filled you up. That was $" + cost + "."); };
                return true;
            }
            text = "Out of gas  ·  Get help"; act = OpenHelp; return true;
        }

        void CallFuel()
        {
            string why = RoadsideBlocked(); if (why != null) { Toast(why + ".", true); return; }
            if (help != null) EndHelp();
            var h = new Roadside { For = MyCar, Stood = MyCar.transform.position };
            if (TruckWay(h, out var way))
            {
                var car = Car.Spawn(transform, FuelTruck, way[0], 0, "bl-hauler", TruckWide);
                h.Beacons = DressFuelTruck(car); car.SetUpSound(); car.Ai = true; car.Running = true; car.SetLights(true);
                h.Truck = new Arrival { Car = car, Path = way, Limit = Speeds(way, h.Stop), V = 0 };
                h.Truck.V = Mathf.Min(12, h.Truck.Limit[0]);
                PlaceTruck(h, 0.001f, false);
                h.Says = "Fuel truck is on the way"; Toast("Roadside assistance is on the way with gas.");
            }
            else { h.Says = "Somebody is walking in with gas"; Toast("No way in for a truck, so they're walking the gas in."); }
            help = h; Sfx("ui_pluck_001", 0.4f);
            if (h.Truck == null) StartCoroutine(FuelUp(h));
        }

        // ---------- The way to you ----------

        /// The truck's way: up the road from behind, round your car and on. Off the road, straight over open ground.
        bool TruckWay(Roadside h, out List<Vector3> way)
        {
            way = null; var car = h.For; var at = car.transform.position;
            if (ParkingGarage.At(at) != null || Basement.In(at) || CarBays.At(at) != null) return false;
            int e = SnapToRoad(at, false, Flat(car.transform.forward).normalized, out var spot, out float t);
            float off = (spot - Flat(at)).magnitude, y = e < 0 ? float.NaN : EdgeY(e, t);
            if (e >= 0 && off < rEdges[e].Road.Width / 2 + 6 && (float.IsNaN(y) || Mathf.Abs(y - at.y) < 3) && AlongRoad(h, e, spot, out way)) return true;
            return OverGround(h, out way);
        }

        /// Half of how much room the car takes across the road and along it, however it's standing.
        static void Room(Car c, Vector3 dir, out float wide, out float lon)
        {
            float k = Mathf.Abs(Vector3.Dot(Flat(c.transform.forward).normalized, dir)), s = Mathf.Sqrt(Mathf.Max(0, 1 - k * k));
            wide = k * c.Width / 2 + s * c.Length / 2; lon = k * c.Length / 2 + s * c.Width / 2;
        }

        bool AlongRoad(Roadside h, int e, Vector3 spot, out List<Vector3> way)
        {
            way = null; var edge = rEdges[e]; var car = h.For; var at = Flat(car.transform.position);
            int a = edge.A, b = edge.B; var dir = Flat(rNodes[b].P - rNodes[a].P).normalized; if (dir.sqrMagnitude < 0.5f) return false;
            if (!edge.OneWay)
            {
                // The side of the road you're on says which way the traffic there goes.
                float side = Vector3.Dot(Right(dir), at - spot);
                if (edge.Road.Width >= 6 && Mathf.Abs(side) > 0.5f ? side < 0 : Vector3.Dot(dir, car.transform.forward) < 0) { (a, b) = (b, a); dir = -dir; }
            }
            var back = Onward(e, a, spot, -dir, true); var on = Onward(e, b, spot, dir, false);
            back.Reverse(); back.Add(spot); back.AddRange(on);
            for (int i = back.Count - 1; i > 0; i--) if ((back[i] - back[i - 1]).sqrMagnitude < 0.25f) back.RemoveAt(i);
            if (back.Count < 2) return false;
            var mid = Rounded(back); int n = mid.Count, here = 0; float near = float.MaxValue;
            for (int i = 0; i < n; i++) { float d = (mid[i] - spot).sqrMagnitude; if (d < near) { near = d; here = i; } }

            // Which way the road runs right here: in a bend that isn't the way from corner to corner.
            near = float.MaxValue; for (int i = 0; i < n; i++) { float d = (mid[i] - at).sqrMagnitude; if (d < near) { near = d; here = i; } }
            var bend = mid[Mathf.Min(n - 1, here + 2)] - mid[Mathf.Max(0, here - 2)]; if (bend.sqrMagnitude > 0.01f) dir = bend.normalized;
            Room(car, dir, out float wide, out float lon);
            const float long2 = 2.8f; float half = edge.Road.Width / 2, mine = Vector3.Dot(Right(dir), at - mid[here]), edgeAt = half - TruckWide / 2 - 0.1f;
            float leftEnd = edge.OneWay ? -edgeAt : -edgeAt - 0.6f, stay = Mathf.Clamp(mine, -edgeAt, Mathf.Max(edgeAt, -edgeAt)), end = 0;
            // Wider round you until it really clears your car, bends and crooked parking included. No room for that: it stops behind you.
            for (float more = 0; ; more += 0.3f)
            {
                float gapSide = wide + TruckWide / 2 + 0.65f + more, leftward = mine - gapSide, rightward = mine + gapSide;
                float pass = leftward >= leftEnd ? leftward : rightward <= edgeAt ? rightward : float.NaN;
                h.Behind = float.IsNaN(pass); if (h.Behind) pass = stay;
                float lane = edge.OneWay ? pass : Mathf.Min(LaneOffset(rNodes[a].P, rNodes[b].P), Mathf.Max(0, edgeAt));

                // Past you and in front, with room between for the hose; beside you if something stands there or the road ends.
                float ahead = lon + 6.5f + long2; end = ahead; bool beside = false;
                if (h.Behind) end = -(lon + 3 + long2);
                else if ((n - 1 - here) * PathStep < ahead + long2 || Standing(mid, here + Mathf.RoundToInt(ahead / PathStep), stay, car)) { beside = true; end = Mathf.Min(1.5f, (n - 1 - here) * PathStep); }

                way = new List<Vector3>(n);
                for (int i = 0; i < n; i++)
                {
                    float d = (i - here) * PathStep, x;
                    if (h.Behind) x = d < end ? Mathf.Lerp(lane, stay, Mathf.InverseLerp(end - 14, end - 3, d)) : stay;
                    else if (d < 0 || beside) x = Mathf.Lerp(lane, pass, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-26, -11, d)));
                    else x = Mathf.Lerp(pass, stay, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ahead - 6.2f, ahead - 0.5f, d)));      // only once its tail is past your nose
                    if (d > end + 4) x = Mathf.Lerp(h.Behind || beside ? pass : stay, lane, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(end + 4, end + 18, d)));
                    var go = mid[Mathf.Min(n - 1, i + 1)] - mid[Mathf.Max(0, i - 1)]; go = go.sqrMagnitude > 1e-4f ? go.normalized : dir;
                    way.Add(mid[i] + Right(go) * x);
                }
                if (h.Behind || TruckGap(way, here, car) > 0.4f) break;
            }
            return Finish(h, way, here, here + Mathf.RoundToInt(end / PathStep), car.transform.position.y);
        }

        /// The nearest the truck's sides come to your car anywhere on this way (below 0: through it).
        static float TruckGap(List<Vector3> way, int here, Car car)
        {
            float best = 99; var t = car.transform; var f = Flat(t.forward).normalized; var r = Right(f); var c = Flat(t.position);
            for (int i = Mathf.Max(0, here - 30); i <= Mathf.Min(way.Count - 1, here + 30); i++)
            {
                var d = way[Mathf.Min(way.Count - 1, i + 3)] - way[Mathf.Max(0, i - 3)]; if (d.sqrMagnitude < 0.01f) continue; d.Normalize(); var side = Right(d);
                for (int k = 0; k <= 8; k++) foreach (int e in new[] { -1, 1 })
                {
                    var q = way[i] + d * Mathf.Lerp(-2.8f, 2.8f, k / 8f) + side * (e * TruckWide / 2) - c;
                    best = Mathf.Min(best, Mathf.Max(Mathf.Abs(Vector3.Dot(q, r)) - car.Width / 2, Mathf.Abs(Vector3.Dot(q, f)) - car.Length / 2));
                }
            }
            return best;
        }

        /// Is another car standing where the truck wants to stop?
        bool Standing(List<Vector3> mid, int i, float x, Car mine)
        {
            i = Mathf.Clamp(i, 1, mid.Count - 1); var p = mid[i] + Right((mid[i] - mid[i - 1]).normalized) * x;
            foreach (var c in Car.All) if (c != null && c != mine && c.isActiveAndEnabled && Mathf.Abs(c.Speed) < 0.5f && Mathf.Abs(c.transform.position.y - mine.transform.position.y) < 2.5f && (Flat(c.transform.position) - p).magnitude < c.Length / 2 + 3.4f) return true;
            return false;
        }

        /// The road on from a corner, as straight as it goes, for about as far as you can see a truck come. Backwards: the way traffic got here.
        List<Vector3> Onward(int e, int node, Vector3 from, Vector3 dir, bool backwards)
        {
            var pts = new List<Vector3>(); float left = HelpReach; int via = e;
            for (int hops = 0; hops < 40; hops++)
            {
                var p = rNodes[node].P; float len = (p - from).magnitude;
                if (len >= left) { pts.Add(Vector3.MoveTowards(from, p, left)); break; }
                pts.Add(p); left -= len; if (len > 0.3f) dir = (p - from).normalized; from = p;
                int best = -1, to = -1; float turn = 100;
                for (int i = 0; i < rEdges.Count; i++)
                {
                    var o = rEdges[i]; if (i == via || o.A != node && o.B != node) continue;
                    if (o.OneWay && (backwards ? o.B != node : o.A != node)) continue;
                    if (rNodes[node].Over && o.Road != rEdges[via].Road) continue;
                    int far = o.A == node ? o.B : o.A; var d = rNodes[far].P - p; float ang = d.sqrMagnitude < 0.1f ? 0 : Vector3.Angle(dir, d);
                    if (ang < turn) { turn = ang; best = i; to = far; }
                }
                if (best < 0) break; via = best; node = to;
            }
            return pts;
        }

        /// The heights along the way, worked out from your car outward so the truck is on your level, not on the bridge above.
        /// The way is cut short where the ground jumps.
        bool Finish(Roadside h, List<Vector3> way, int here, int stop, float y)
        {
            int n = way.Count, lo = here, hi = here; var up = new float[n]; stop = Mathf.Clamp(stop, 0, n - 1);
            float Ground(int i, float from) => PocketPet.Town.GroundY(way[i].x, way[i].z, from + 0.25f);
            up[here] = Ground(here, y);
            for (int i = here - 1; i >= 0; i--) { up[i] = Ground(i, up[i + 1]); if (Mathf.Abs(up[i] - up[i + 1]) > 0.7f) break; lo = i; }
            for (int i = here + 1; i < n; i++) { up[i] = Ground(i, up[i - 1]); if (Mathf.Abs(up[i] - up[i - 1]) > 0.7f) break; hi = i; }
            if (stop > hi || stop - lo < 16) return false;
            h.Up = new float[hi - lo + 1]; Array.Copy(up, lo, h.Up, 0, h.Up.Length);
            if (hi < n - 1) way.RemoveRange(hi + 1, n - 1 - hi); way.RemoveRange(0, lo); h.Stop = stop - lo;
            return true;
        }

        /// Out in the dunes or a field: the longest clear line to your car, and back out the same way.
        bool OverGround(Roadside h, out List<Vector3> way)
        {
            way = null; var at = Flat(h.For.transform.position); float y = h.For.transform.position.y, best = 24; Vector3 pick = Vector3.zero;
            for (int k = 0; k < 24; k++)
            {
                var dir = Quaternion.Euler(0, k * 15, 0) * Vector3.forward; Room(h.For, dir, out _, out float lon); float clear = 0, was = y;
                for (float s = lon + 1; s <= 80; s += 1)
                {
                    var p = at + dir * s; float g = PocketPet.Town.GroundY(p.x, p.z, was + 0.4f);
                    if (Mathf.Abs(g - was) > 0.5f || !Away && PocketPet.Town.SeaFloor(p.x, p.z) < -0.12f) break;
                    bool ok = true; foreach (float e in new[] { -1.4f, 0, 1.4f }) { var q = p + Right(dir) * e; q.y = g; if (!Town.Walkable(q)) ok = false; } if (!ok) break;
                    foreach (var c in Car.All) if (c != null && c != h.For && c.isActiveAndEnabled && (Flat(c.transform.position) - p).sqrMagnitude < 14) ok = false; if (!ok) break;
                    was = g; clear = s;
                }
                // From behind you or the side if it can, so you see it pull up.
                float score = clear - (Vector3.Dot(dir, h.For.transform.forward) > 0.5f ? 0 : 6);
                if (clear > 24 && score > best) { best = score; pick = dir * clear; }
            }
            if (pick == Vector3.zero) return false;
            var d0 = pick.normalized; Room(h.For, d0, out _, out float mine); float far = pick.magnitude, stop = mine + 3 + 2.8f;
            way = new List<Vector3>(); for (float s = far; s >= stop; s -= PathStep) way.Add(at + d0 * s);
            h.Up = new float[way.Count]; float up = y;
            for (int i = way.Count - 1; i >= 0; i--) h.Up[i] = up = PocketPet.Town.GroundY(way[i].x, way[i].z, up + 0.4f);
            h.Stop = way.Count - 1; h.Behind = true; return way.Count > 20;
        }

        /// How fast it can take every spot: easy in the bends, and stopping where it should (stop &lt; 0: nowhere).
        static float[] Speeds(List<Vector3> path, int stop)
        {
            int n = path.Count; var limit = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 3), b = Mathf.Min(n - 1, i + 3);
                float bend = i - a < 1 || b - i < 1 ? 0 : Vector3.Angle(path[i] - path[a], path[b] - path[i]) * Mathf.Deg2Rad / ((b - a) * PathStep / 2);
                limit[i] = Mathf.Clamp(bend > 1e-3f ? Mathf.Sqrt(4.2f / bend) : 99, 4, 17);
            }
            if (stop >= 0) for (int i = stop; i < n; i++) limit[i] = 0;
            for (int i = n - 2; i >= 0; i--) limit[i] = Mathf.Min(limit[i], Mathf.Sqrt(limit[i + 1] * limit[i + 1] + 2 * 3.6f * PathStep));
            return limit;
        }

        // ---------- Every frame ----------

        void PlaceTruck(Roadside h, float dt, bool braking)
        {
            var c = h.Truck; int n = c.Path.Count;
            Vector3 On(float s) { s = Mathf.Clamp(s, 0, n - 1.001f); int i = (int)s; var p = Vector3.Lerp(c.Path[i], c.Path[i + 1], s - i); p.y = Mathf.Lerp(h.Up[i], h.Up[i + 1], s - i); return p; }
            float at = c.S / PathStep; var dir = On(at + 3.4f) - On(at - 3.4f);
            c.Car.AiGas = c.Gas; c.Car.Heard = Mathf.Clamp01(1.15f - (c.Car.transform.position - Rig.Cam.transform.position).magnitude / 60) * 0.8f;
            c.Car.Drive(On(at), dir.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(dir) : c.Car.transform.rotation, c.V, braking);
        }

        void RoadsideTick(float dt)
        {
            var h = help; if (h == null || dt <= 0) return;
            if (h.Beacons != null) { bool lit = Mathf.Repeat(Time.time, 0.7f) < 0.35f; for (int i = 0; i < h.Beacons.Length; i++) if (h.Beacons[i] != null) h.Beacons[i].enabled = i % 2 == 0 == lit; }
            // Sold, swapped, wrecked or driven away before they got to it: they turn back, and it costs nothing.
            if (!h.Leaving && !h.Paid && (h.For == null || h.For != MyCar || (h.For.transform.position - h.Stood).magnitude > 6))
            {
                Toast("You moved on, so roadside assistance turned back.");
                if (h.Truck == null) { EndHelp(); return; }
                PackUp(h); h.Leaving = true; h.Truck.Limit = Speeds(h.Truck.Path, -1); if (h.Behind) StartCoroutine(BackOut(h));
            }
            var c = h.Truck; if (c == null) return;
            if (c.Car == null) { EndHelp(); return; }
            float end = (c.Path.Count - 1) * PathStep, stop = h.Leaving ? end : h.Stop * PathStep, left = stop - c.S;
            if (h.Man != null) { c.V = 0; c.Gas = 0; PlaceTruck(h, dt, false); return; }
            float want = c.Limit[Mathf.Clamp((int)(c.S / PathStep) + 1, 0, c.Limit.Length - 1)];
            float gap = Ahead(c, out bool you);
            if (gap < 40 && (you || c.Waited < 4)) want = Mathf.Min(want, Mathf.Sqrt(2 * 4.5f * Mathf.Max(gap - 1.5f, 0)));
            if (c.V < 0.5f && gap < 4) c.Waited += dt; else if (c.V > 4) c.Waited = 0;
            // Stuck behind you: it goes when you do.
            if (h.Leaving && h.Behind) want = 0;
            float before = c.V; c.V = Mathf.MoveTowards(c.V, want, (want < c.V ? 7 : 3.4f) * dt);
            if (!h.Leaving && left > 0.4f && gap > 3) c.V = Mathf.Max(c.V, 0.6f);
            c.Gas = Mathf.MoveTowards(c.Gas, c.V > before + 0.001f ? 0.6f : c.V >= before && c.V > 3 ? 0.2f : 0, dt * 3);
            c.S = Mathf.Min(stop, c.S + c.V * dt);
            PlaceTruck(h, dt, c.V < before - 0.001f);
            if (!h.Leaving) { if (left < 0.5f || you && c.Waited > 1.2f && left < 14) { c.V = 0; c.Car.Honk(); StartCoroutine(FuelUp(h)); } return; }
            // Gone once it's out of sight or at the end of its way.
            h.Gone += dt; float away = (Flat(c.Car.transform.position) - Flat(MePos)).magnitude;
            if (away > 130 || left < 0.6f && !h.Behind || h.Gone > 6 && !InShot(c.Car.transform.position) && away > 12 || h.Gone > 120) EndHelp();
        }

        bool InShot(Vector3 p) { var v = Rig.Cam.WorldToViewportPoint(p + Vector3.up); return v.z > 0 && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f; }

        void EndHelp()
        {
            var h = help; help = null; if (h == null) return;
            if (h.Truck != null && h.Truck.Car != null) Destroy(h.Truck.Car.gameObject);
            PackUp(h);
        }

        /// The driver, the hose and the can put away.
        void PackUp(Roadside h)
        {
            foreach (var go in new[] { h.Man != null ? h.Man.gameObject : null, h.Nozzle, h.Can, h.Hose != null ? h.Hose.gameObject : null }) if (go != null) Destroy(go);
            h.Man = null; h.Nozzle = h.Can = null; h.Hose = null; hoseIn = false;
        }

        // ---------- The driver ----------

        /// They walk in a straight line, at a brisk pace, on whatever level the car is on.
        IEnumerator HelpWalk(Roadside h, Vector3 to, float speed = 2.0f)
        {
            var a = h.Man; if (a == null) yield break; a.Play("walk", false, true); a.SetRate(speed / 1.4f);
            while (help == h && a != null)
            {
                var d = Flat(to - a.transform.position); if (d.magnitude < 0.08f) break;
                var p = a.transform.position + Vector3.ClampMagnitude(d, speed * Time.deltaTime); p.y = PocketPet.Town.GroundY(p.x, p.z, a.transform.position.y + 0.25f);
                a.transform.position = p; a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 9); HoseTick(h); yield return null;
            }
            if (help == h && a != null) { a.SetRate(1); a.Play("idle", false, true); }
        }

        IEnumerator HelpWait(Roadside h, float seconds) { for (float t = 0; t < seconds && help == h; t += Time.deltaTime) { HoseTick(h); yield return null; } }

        /// Called off, or the driver is already back in the truck.
        bool Quit(Roadside h) => help != h || h.Man == null;

        IEnumerator FuelUp(Roadside h)
        {
            var car = h.For; var t = car.transform; bool ride = h.Truck != null;
            Vector3 start, reelStand = default; float side;
            if (ride)
            {
                // Out on the side away from the traffic, back along the truck to the reel.
                var tr = h.Truck.Car.transform; float len = h.Truck.Car.Length / 2, wide = TruckWide / 2;
                float s = Vector3.Dot(tr.position - t.position, tr.right) > 1.2f ? -1 : 1;      // standing beside you: the side facing you
                start = tr.TransformPoint(V3(s * (wide + 0.45f), 0, len * 0.25f)); h.Reel = V3(0, 1.12f, -len - 0.02f);
                reelStand = tr.TransformPoint(V3(s * 0.45f, 0, -len - 0.55f)); side = Vector3.Dot(start - t.position, t.right) > 0 ? 1 : -1;
                if (Vector3.Dot(tr.forward, t.forward) > 0.7f && s > 0) side = 1;
            }
            else { start = FootStart(car); side = Vector3.Dot(start - t.position, t.right) > 0 ? 1 : -1; }
            Vector3 Cap() => t.TransformPoint(V3(side * Fender(car, side, 0.86f, -car.Length * 0.31f), 0.86f, -car.Length * 0.31f));
            Vector3 Stand() => t.TransformPoint(V3(side * (car.Width / 2 + 0.42f), 0, -car.Length * 0.31f - 0.22f));
            start.y = PocketPet.Town.GroundY(start.x, start.z, t.position.y + 0.25f);
            bool mick = !Away;
            h.Man = mick ? Avatar.Spawn(transform, "Casual_Bald", 0, 0, 107, 4, "Mick") : Avatar.Spawn(transform, "Casual3_Female", 3, 1, 107, 1, "Roadside driver");
            h.Man.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Flat(t.position - start).normalized)); h.Man.Play("idle", true, true);
            Sfx("car_door", 0.5f); h.Says = ride ? "The driver is bringing the hose" : "Somebody is walking in with gas";
            NpcLine(h.Man, mick ? OneOf("Mick, roadside. Ran her dry, huh?", "Don't get up. I got it.", "You know they put a gauge in these, right?") : OneOf("Roadside! Let's get you moving.", "Out of gas? Happens to everybody.", "Sit tight, two minutes."), 3);

            if (ride)
            {
                var tr = h.Truck.Car.transform; float len = h.Truck.Car.Length / 2; float s = Vector3.Dot(start - tr.position, tr.right) > 0 ? 1 : -1;
                yield return HelpWalk(h, tr.TransformPoint(V3(s * (TruckWide / 2 + 0.45f), 0, -len - 0.5f))); if (Quit(h)) yield break;
                yield return HelpWalk(h, reelStand); if (Quit(h)) yield break;
                h.Man.transform.rotation = Quaternion.LookRotation(Flat(tr.forward)); h.Man.Play("pickup", true); yield return HelpWait(h, 0.8f); if (Quit(h)) yield break;
                h.Hose = NewHose(); h.Nozzle = NewNozzle(); HoseTick(h);
            }
            else if (h.Man.Hand != null) { h.Can = NewCan(); IntoHand(h.Can, h.Man.Hand); }
            // Round the corner of your car, not through it.
            float front = Vector3.Dot(h.Man.transform.position - t.position, t.forward);
            if (front > car.Length / 2) yield return HelpWalk(h, t.TransformPoint(V3(side * (car.Width / 2 + 0.6f), 0, car.Length / 2 + 0.3f)));
            else if (front < -car.Length / 2) yield return HelpWalk(h, t.TransformPoint(V3(side * (car.Width / 2 + 0.6f), 0, -car.Length / 2 - 0.3f)));
            if (Quit(h)) yield break;
            // Something bumped your car on the way: they go to where it is now, and that's where it gets filled.
            for (int i = 0; i < 4; i++) { var spot = t.position; yield return HelpWalk(h, Stand()); if (Quit(h) || car == null) yield break; if ((t.position - spot).sqrMagnitude < 0.01f) break; }
            h.Stood = t.position; var cap = Cap(); var outward = t.right * side;
            h.Man.transform.rotation = Quaternion.LookRotation(Flat(cap - h.Man.transform.position)); h.Man.Play("pickup", true); yield return HelpWait(h, 0.5f); if (Quit(h)) yield break;

            // In it goes.
            h.Man.Play("idle", false, true); var arm = h.Man.gameObject.AddComponent<FillArm>();
            if (h.Nozzle != null) { h.Nozzle.transform.SetPositionAndRotation(cap, Quaternion.LookRotation(-outward + Vector3.down * 0.25f)); hoseIn = true; arm.Grip = h.Nozzle.transform.TransformPoint(V3(0, 0, -0.17f)); HoseTick(h); }
            else if (h.Can != null) { arm.Tool = h.Can.transform; arm.Turn = Quaternion.LookRotation(-outward) * Quaternion.Euler(38, 0, 0); arm.Grip = cap - arm.Turn * V3(0, 0.05f, 0.22f); }
            int cost = HelpCost; h.Paid = true;
            if (CanBuy(Save, cost)) Spend(cost, "Roadside fuel-up"); else { Save.billsDue += cost; Toast("You're short, so the $" + cost + " went on your bills."); }
            float from = car.Fuel, gallons = (100 - from) / 100 * TankGallons; bool stayed = true;
            for (float k = 0; k < 1 && help == h; k += Time.deltaTime / 3.4f)
            {
                if (car == null || (car.transform.position - h.Stood).sqrMagnitude > 0.8f) { stayed = false; break; }
                car.Fuel = Mathf.Lerp(from, 100, Mathf.SmoothStep(0, 1, k)); h.Says = (gallons * Mathf.SmoothStep(0, 1, k)).ToString("0.0") + " gal  ·  $" + cost; HoseTick(h);
                yield return null;
            }
            if (car != null) { car.Fuel = 100; if (car == MyCar) SaveCar(); }
            hoseIn = false; if (arm != null) arm.Off(); if (Quit(h)) yield break;
            h.Says = "You're good to go"; Toast("Tank's full. That was $" + cost + "."); Sfx("ui_confirmation_002", 0.5f);
            NpcLine(h.Man, mick ? OneOf("There you go. Full to the brim.", "All set. Next time, look at the little needle.", "Drive safe. Or don't, I need the work.") : OneOf("All full. Safe travels!", "You're good to go."), 3);

            if (ride)
            {
                var tr = h.Truck.Car.transform; if (stayed) { yield return HelpWalk(h, t.TransformPoint(V3(side * (car.Width / 2 + 0.6f), 0, h.Behind ? -car.Length / 2 - 0.3f : car.Length / 2 + 0.3f))); if (Quit(h)) yield break; }
                yield return HelpWalk(h, reelStand); if (Quit(h)) yield break;
                Destroy(h.Nozzle); Destroy(h.Hose.gameObject); h.Nozzle = null; h.Hose = null;
                float s = Vector3.Dot(start - tr.position, tr.right) > 0 ? 1 : -1;
                yield return HelpWalk(h, tr.TransformPoint(V3(s * (TruckWide / 2 + 0.45f), 0, -h.Truck.Car.Length / 2 - 0.5f))); if (Quit(h)) yield break;
                yield return HelpWalk(h, start); if (Quit(h)) yield break;
                Destroy(h.Man.gameObject); h.Man = null; Sfx("car_door", 0.5f);
                h.Truck.Waited = 0; h.Truck.Limit = Speeds(h.Truck.Path, -1); h.Leaving = true; h.Truck.Car.Honk();
                if (h.Behind) StartCoroutine(BackOut(h));
            }
            else { h.Leaving = true; yield return HelpWalk(h, start); if (help == h) EndHelp(); }
        }

        /// How far out the car's side really is at the filler: found on its own shape, since the fenders lean in.
        static float Fender(Car car, float side, float y, float z)
        {
            float far = car.Width / 2, best = -1; var t = car.transform; Vector3 from = t.TransformPoint(V3(side * (far + 0.5f), y, z)), dir = -t.right * side;
            foreach (var mf in car.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; var r = mf.GetComponent<Renderer>(); if (m == null || !m.isReadable || r == null || !r.enabled || !r.bounds.IntersectRay(new Ray(from, dir))) continue;
                Vector3 o = mf.transform.InverseTransformPoint(from), d = mf.transform.InverseTransformVector(dir); var v = m.vertices;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    if (m.GetTopology(s) != MeshTopology.Triangles) continue; var tri = m.GetTriangles(s);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 a = v[tri[i]], e1 = v[tri[i + 1]] - a, e2 = v[tri[i + 2]] - a, p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-12f) continue;
                        var w = o - a; float u = Vector3.Dot(w, p) / det; if (u < 0 || u > 1) continue; var q = Vector3.Cross(w, e1); float g = Vector3.Dot(d, q) / det; if (g < 0 || u + g > 1) continue;
                        float at = Vector3.Dot(e2, q) / det; if (at > 0 && at < 1) best = Mathf.Max(best, far + 0.5f - at);
                    }
                }
            }
            return best > far * 0.5f ? Mathf.Min(best, far + 0.1f) : far * 0.88f;
        }

        /// The driver's right arm, out to the nozzle or the can while the gas goes in.
        [DefaultExecutionOrder(70)]
        class FillArm : MonoBehaviour
        {
            public Vector3 Grip; public Transform Tool; public Quaternion Turn;
            readonly RiderRig rig = new RiderRig(); Avatar who; float k; bool off; Vector3 held; Quaternion heldTurn;

            public void Off() { off = true; if (who != null) who.Grip(1, 0); if (Tool != null) Tool.SetLocalPositionAndRotation(held, heldTurn); Destroy(this); }

            void LateUpdate()
            {
                if (off) return;
                if (who == null) { who = GetComponent<Avatar>(); rig.Find(who); who.Grip(1, 1); if (Tool != null) { held = Tool.localPosition; heldTurn = Tool.localRotation; } }
                k = Mathf.MoveTowards(k, 1, Time.deltaTime * 4); if (who.Hand == null || !rig.Ready) return;
                rig.Hand(1, transform, Vector3.Lerp(who.Hand.position, Grip, Mathf.SmoothStep(0, 1, k)));
                if (Tool != null) Tool.SetPositionAndRotation(Grip, Turn);
            }
        }

        bool hoseIn;       // the nozzle is in the car, not in the driver's hand

        /// Nose in behind you, it backs out the way it came.
        IEnumerator BackOut(Roadside h)
        {
            float v = 0; var c = h.Truck;
            while (help == h && c.Car != null)
            {
                float dt = Time.deltaTime; v = Mathf.MoveTowards(v, 5, dt * 2); c.S = Mathf.Max(0, c.S - v * dt); PlaceTruck(h, dt, false);
                if (c.S <= 0.1f) { EndHelp(); yield break; }
                yield return null;
            }
        }

        /// Where somebody on foot comes from: a clear walk to the car, out of your view if there is one.
        Vector3 FootStart(Car car)
        {
            var at = car.transform.position; Vector3 best = at + car.transform.right * (car.Width / 2 + 1.5f); float score = 0;
            var garage = ParkingGarage.At(at);
            for (int k = 0; k < 16; k++)
            {
                var dir = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; var was = at + dir * (car.Length / 2 + 0.6f); was.y = PocketPet.Town.GroundY(was.x, was.z, at.y + 0.25f); float far = 0; var p = was;
                for (float s = car.Length / 2 + 1; s < 16; s += 0.5f)
                {
                    var q = at + dir * s; q.y = PocketPet.Town.GroundY(q.x, q.z, was.y + 0.25f); if (Mathf.Abs(q.y - was.y) > 0.5f) break;
                    if (garage != null ? ParkingGarage.At(q) != garage : !Town.Walkable(q)) break; bool hit = false;
                    foreach (var o in Car.All) if (o != null && o != car && o.isActiveAndEnabled && Mathf.Abs(o.transform.position.y - q.y) < 2 && (Flat(o.transform.position) - Flat(q)).sqrMagnitude < 5.3f) hit = true; if (hit) break;
                    was = q; far = s; p = q;
                }
                float sc = far + (InShot(p) ? 0 : 6); if (far > 3.5f && sc > score) { score = sc; best = p; }
            }
            return best;
        }

        // ---------- The things they use ----------

        LineRenderer NewHose()
        {
            var l = new GameObject("Roadside hose").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = Mt("#17181A", 0.35f);
            l.startWidth = l.endWidth = 0.05f; l.positionCount = 24; l.numCornerVertices = 2; l.useWorldSpace = true; return l;
        }

        static GameObject NewNozzle() => FolkKit(null, "Roadside nozzle", k =>
        {
            // The spout points along +z, into the car.
            k.Tube(Mt("#2F8F4E", 0.45f), V3(0, 0, -0.26f), V3(0, 0, -0.06f), 0.04f, 12); k.Tube(Mt("#C9CDD2", 0.8f), V3(0, 0, -0.07f), V3(0, 0, 0.05f), 0.016f, 10); k.Tube(Mt("#1D2025", 0.5f), V3(0, -0.08f, -0.24f), V3(0, -0.06f, -0.08f), 0.012f, 6);
        });

        static GameObject NewCan() => FolkKit(null, "Gas can", k =>
        {
            var red = Mt("#C3231C", 0.45f); k.Box(red, V3(0, -0.2f, 0), V3(0.17f, 0.3f, 0.3f), 0, 0.5f, true, true); k.Tube(red, V3(0, -0.02f, -0.1f), V3(0, -0.02f, 0.08f), 0.014f, 8);
            foreach (float z in new[] { -0.1f, 0.08f }) k.Tube(red, V3(0, -0.06f, z), V3(0, -0.02f, z), 0.014f, 8); k.Tube(Mt("#F2C21A", 0.4f), V3(0, -0.06f, 0.12f), V3(0, 0.05f, 0.24f), 0.018f, 10);
        });

        /// The hose hangs from the reel to the driver's hand (or the car), and lies on the road between.
        void HoseTick(Roadside h)
        {
            if (h.Hose == null || h.Nozzle == null || h.Truck == null || h.Truck.Car == null) return;
            if (!hoseIn && h.Man != null)
            {
                var hand = h.Man.Hand != null ? h.Man.Hand.position : h.Man.transform.TransformPoint(V3(0.25f, 0.95f, 0.15f));
                h.Nozzle.transform.SetPositionAndRotation(hand, h.Man.transform.rotation * Quaternion.Euler(35, 0, 0));
            }
            Vector3 a = h.Truck.Car.transform.TransformPoint(h.Reel), d = h.Nozzle.transform.TransformPoint(V3(0, 0, -0.26f)); float far = (d - a).magnitude, drop = Mathf.Min(1.4f, 0.35f + far * 0.4f);
            Vector3 b = a - h.Truck.Car.transform.forward * Mathf.Min(0.8f, far * 0.3f) + Vector3.down * drop, c = d - h.Nozzle.transform.forward * Mathf.Min(0.6f, far * 0.25f) + Vector3.down * drop;
            float ya = h.Truck.Car.transform.position.y + 0.04f, yd = h.For.transform.position.y + 0.04f;
            for (int i = 0; i < 24; i++)
            {
                float q = i / 23f, p = 1 - q; var at = p * p * p * a + 3 * p * p * q * b + 3 * p * q * q * c + q * q * q * d; at.y = Mathf.Max(at.y, Mathf.Lerp(ya, yd, q)); h.Hose.SetPosition(i, at);
            }
        }

        /// A white hauler with a red stripe: a tank in the bed, the pump and the hose reel at the back, amber lights on the roof.
        static Renderer[] DressFuelTruck(Car c)
        {
            float len = c.Length / 2; var white = Mt("#F4F1EA", 0.55f); var red = Mt("#C3231C", 0.5f); var steel = Mt("#B9BEC3", 0.8f); var black = Mt("#1B1C1E", 0.3f);
            FolkKit(c.Body, "Fuel tank", k =>
            {
                float z0 = -len + 0.75f, z1 = -0.45f; k.Tube(white, V3(0, 1.42f, z0), V3(0, 1.42f, z1), 0.5f, 24); foreach (float z in new[] { z0 + 0.12f, z1 - 0.18f }) k.Tube(red, V3(0, 1.42f, z), V3(0, 1.42f, z + 0.07f), 0.512f, 24);
                k.Box(black, V3(0, 0.96f, (z0 + z1) / 2), V3(0.8f, 0.14f, z1 - z0)); k.Tube(steel, V3(0, 1.9f, (z0 + z1) / 2), V3(0, 2.0f, (z0 + z1) / 2), 0.13f, 14);
                // The pump and the reel.
                k.Box(red, V3(-0.55f, 1.2f, -len + 0.38f), V3(0.5f, 0.62f, 0.4f)); k.Box(black, V3(-0.55f, 1.32f, -len + 0.175f), V3(0.36f, 0.2f, 0.01f)); 
                k.Tube(black, V3(-0.16f, 1.2f, -len + 0.38f), V3(0.56f, 1.2f, -len + 0.38f), 0.24f, 20); foreach (float x in new[] { -0.2f, 0.58f }) k.Tube(red, V3(x, 1.2f, -len + 0.38f), V3(x + 0.03f, 1.2f, -len + 0.38f), 0.33f, 22);
            });
            foreach (int e in new[] { -1, 1 }) FolkText(c.Body, V3(e * 0.515f, 1.42f, (-len + 0.3f) / 2), "FUEL", "#C3231C", 1.1f, 0.34f, e < 0 ? 90 : 270);
            return Beacon(c);
        }

        static void DressTowTruck(Car c)
        {
            float len = c.Length / 2; var steel = Mt("#3A3D40", 0.5f); var black = Mt("#1B1C1E", 0.3f);
            FolkKit(c.Body, "Tow boom", k =>
            {
                k.Box(steel, V3(0, 1.1f, -0.9f), V3(1.1f, 0.35f, 0.6f)); foreach (int e in new[] { -1, 1 }) k.Tube(steel, V3(e * 0.4f, 1.2f, -0.9f), V3(e * 0.12f, 2.25f, -len - 0.5f), 0.07f, 10); k.Tube(steel, V3(-0.14f, 2.25f, -len - 0.5f), V3(0.14f, 2.25f, -len - 0.5f), 0.1f, 12);
                k.Tube(black, V3(0, 2.2f, -len - 0.55f), V3(0, 1.0f, -len - 0.6f), 0.018f, 6); k.Tube(steel, V3(0, 1.0f, -len - 0.6f), V3(0, 0.86f, -len - 0.52f), 0.035f, 8); k.Box(black, V3(0, 0.7f, -len - 0.35f), V3(1.3f, 0.12f, 0.12f));
            });
            Beacon(c);
        }

        static Renderer[] Beacon(Car c)
        {
            // On the roof of the cab: the highest point of the body over the front seats.
            float top = 0; foreach (var r in c.Body.GetComponentsInChildren<MeshFilter>())
            {
                if (r.sharedMesh == null || r.name == "Tow boom" || r.transform.parent != null && (r.transform.parent.name == "Fuel tank" || r.transform.parent.name == "Tow boom")) continue;
                var b = r.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = c.Body.InverseTransformPoint(r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, V3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); top = Mathf.Max(top, p.y); }
            }
            top = Mathf.Clamp(top, 1.6f, 2.3f); FolkKit(c.Body, "Light bar", k => k.Box(Mt("#1B1C1E", 0.3f), V3(0, top + 0.03f, 0.35f), V3(1.1f, 0.06f, 0.2f)));
            var lamps = new Renderer[2]; for (int i = 0; i < 2; i++) { var g = Shapes.RoundedBox(c.Body, V3(i == 0 ? -0.3f : 0.3f, top + 0.11f, 0.35f), V3(0.44f, 0.1f, 0.16f), Shapes.Glow(Shapes.Hex("#FFA21A")), "Beacon", false, 0.03f); lamps[i] = g.GetComponent<Renderer>(); }
            return lamps;
        }
    }
}
